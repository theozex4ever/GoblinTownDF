using Goblins.Sim;
using Xunit;
using static Goblins.Sim.Tests.SimTestHelpers;

namespace Goblins.Sim.Tests;

/// <summary>
/// The Party that comes on its own, on the very tick it arrives: who has noticed it and what it lands on. The arrival is the last thing a
/// tick does, so the goblins' turn that tick has gone by; Heroes, Hits and Spikes are checked for what they do from there.
/// </summary>
public class InvasionGapTests
{
	const int Knight = 0, Rogue = 1, Cleric = 2;

	// What a Spike drains from a Hero beside a standing Cleric: half, rounded up.
	const int Steadied = (NerveRules.SpikeDrain + 1) / 2;

	static int At(SimState s, int x, int y, int z = 0) => s.TileIndex(x, y, z);

	static GoblinTask TaskOf(SimState s, int g) => (GoblinTask)s.GoblinTask[g];

	// A generator whose first draw of NextInt(4) is the given edge, so the Party comes in where the test says.
	static SimRandom EdgeDrawing(MapEdge edge)
	{
		for (var seed = 0; ; seed++)
			if (new SimRandom(seed).NextInt(4) == (int)edge)
				return new SimRandom(seed);
	}

	// A warren that stores more than enough Grub and Grog to draw the Party, on three Piles that are also full of Dirt, so that Dirt has nowhere to go.
	// The warning shows on tick 1 and the Party arrives at the end of tick 601. The given goblins are the starting cluster's first ones, each a Grunt unless made a Brute.
	static Simulation Provisioned(int goblins)
	{
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		s.GoblinCount = goblins;
		Array.Clear(s.TileItems);
		Assert.True(3 * 2 * SimState.PileCapacity >= HeroRules.LureUnits);
		foreach (var x in new[] { 4, 5, 6 })
		{
			sim.Apply(new PaintPile(0, x, 4, x, 4));
			s.AddItems(At(s, x, 4), Material.Grub, SimState.PileCapacity);
			s.AddItems(At(s, x, 4), Material.Grog, SimState.PileCapacity);
			s.AddItems(At(s, x, 4), Material.Dirt, SimState.PileCapacity);
		}
		for (var g = 0; g < goblins; g++)
		{
			(s.GoblinX[g], s.GoblinY[g], s.GoblinZ[g]) = (10 + g, 20, 0);
			(s.GoblinGrub[g], s.GoblinGrog[g], s.GoblinSleep[g]) = (100, 100, 100);
		}
		sim.RecheckReachability();
		return sim;
	}

	// ---- Brutes on the tick the Party arrives

	[Fact]
	public void Brutes_do_not_know_of_a_Party_on_the_tick_it_arrives_and_turn_on_it_the_next()
	{
		var sim = Provisioned(goblins: 3);
		var s = sim.State;
		// Goblin 0 is a Brute at (15, 1), about to be beside the Knight, holding a unit it cannot put down; goblin 1 is a Brute far off; goblin 2 a Grunt.
		foreach (var brute in new[] { 0, 1 })
			(s.GoblinRole[brute], s.GoblinHealth[brute]) = ((byte)Role.Brute, HealthRules.BruteHealth);
		RunTicks(sim, 600);
		Assert.Equal(1, s.PartyWarningTick);
		Assert.Equal(0, s.HeroCount);
		// They wandered about meanwhile: stand them where the test wants them, each holding a unit it cannot put down. That is a wait that draws nothing
		// from the Rng, so the edge the test picks is the edge that is drawn.
		(int X, int Y)[] stand = [(15, 1), (10, 25), (12, 20)];
		for (var g = 0; g < 3; g++)
		{
			GoblinTasks.Release(s, g);
			(s.GoblinX[g], s.GoblinY[g], s.GoblinChaos[g]) = (stand[g].X, stand[g].Y, 0);
			GoblinTasks.FinishPickUp(s, g, Material.Dirt);
		}
		sim.RecheckReachability();
		s.Rng = EdgeDrawing(MapEdge.North);

		RunTicks(sim, 1);

		// The Party is in, on the North edge, side by side; the Brutes' turn was before it came.
		Assert.Equal(3, s.HeroCount);
		Assert.Equal(s.Tick, s.PartyArrivalTick);
		Assert.Equal(MapEdge.North, s.PartyEdge);
		Assert.Equal(At(s, 15, 0), s.HeroTile[Knight]);
		Assert.Equal(GoblinTask.Carrying, TaskOf(s, 0));
		Assert.Equal(Material.Dirt, (Material)s.GoblinCarry[0]);
		Assert.NotEqual(GoblinTask.Attacking, TaskOf(s, 1));
		Assert.Equal(HealthRules.KnightHealth, s.HeroHealth[Knight]);
		Assert.Equal(HealthRules.BruteHealth, s.GoblinHealth[0]);

		// The next tick: both Brutes drop what they were doing and go for a Hero, the one beside the Knight hitting at once, and the Knight hitting back.
		RunTicks(sim, 1);
		Assert.Equal(GoblinTask.Attacking, TaskOf(s, 0));
		Assert.Equal(Knight, s.GoblinHeroTarget[0]);
		Assert.Equal(Material.None, (Material)s.GoblinCarry[0]);
		Assert.Equal(1, s.LooseCount(At(s, 15, 1), Material.Dirt));
		Assert.Equal(GoblinTask.Attacking, TaskOf(s, 1));
		Assert.NotEqual(GoblinTask.Attacking, TaskOf(s, 2));
		Assert.Equal(HealthRules.KnightHealth - HealthRules.BruteHit, s.HeroHealth[Knight]);
		Assert.Equal(HealthRules.BruteHealth - HealthRules.KnightHit, s.GoblinHealth[0]);
	}

	[Fact]
	public void A_Brute_standing_on_the_tile_the_Party_arrives_on_is_in_reach_from_the_next_tick()
	{
		var sim = Provisioned(goblins: 1);
		var s = sim.State;
		(s.GoblinRole[0], s.GoblinHealth[0]) = ((byte)Role.Brute, HealthRules.BruteHealth);
		RunTicks(sim, 600);
		GoblinTasks.Release(s, 0);
		(s.GoblinX[0], s.GoblinY[0], s.GoblinChaos[0]) = (16, 0, 0);
		GoblinTasks.FinishPickUp(s, 0, Material.Dirt);
		sim.RecheckReachability();
		s.Rng = EdgeDrawing(MapEdge.North);

		RunTicks(sim, 1);
		Assert.Equal(At(s, 16, 0), s.HeroTile[Rogue]);
		Assert.Equal(HealthRules.RogueHealth, s.HeroHealth[Rogue]);
		Assert.Equal(HealthRules.BruteHealth, s.GoblinHealth[0]);

		RunTicks(sim, 1);
		Assert.Equal(GoblinTask.Attacking, TaskOf(s, 0));
		// On one tile with the Rogue, and one off the Knight and the Cleric: the lowest numbered Hero in reach is the one it hits.
		Assert.Equal(Knight, s.GoblinHeroTarget[0]);
		Assert.True(s.HeroHealth[Knight] < HealthRules.KnightHealth);
	}

	// ---- A Party that lands on an armed Spike

	[Theory]
	[InlineData(Knight)]
	[InlineData(Rogue)]
	[InlineData(Cleric)]
	public void A_Party_that_comes_on_its_own_springs_the_armed_Spike_it_lands_on_and_carries_on(int lands)
	{
		var sim = Provisioned(goblins: 0);
		var s = sim.State;
		RunTicks(sim, 600);
		s.Rng = EdgeDrawing(MapEdge.South);
		var tile = At(s, 15 + lands, s.Height - 1);
		s.Spikes[tile] = (byte)SpikeState.Armed;
		sim.DrainEvents();

		RunTicks(sim, 1);

		Assert.Equal(3, s.HeroCount);
		Assert.Equal(tile, s.HeroTile[lands]);
		Assert.Equal(SpikeState.Spent, s.SpikeAt(tile));
		Assert.Equal([new HeroSpiked(lands, tile)], sim.DrainEvents().OfType<HeroSpiked>());
		for (var h = 0; h < 3; h++)
		{
			var max = HealthRules.MaxOf((HeroClass)s.HeroClass[h]);
			Assert.Equal(h == lands ? max - SpikeRules.Damage : max, s.HeroHealth[h]);
			// A Spike's drain off the Nerve of the one it hit, halved by the Cleric that stands among them.
			Assert.Equal(h == lands ? NerveRules.Max - Steadied : NerveRules.Max, s.HeroNerve[h]);
			Assert.Equal(HeroState.Visiting, (HeroState)s.HeroState[h]);
		}

		// And the Party carries on, with the Spike spent and no more of them to spring.
		RunTicks(sim, 60);
		Assert.Equal(SpikeState.Spent, s.SpikeAt(tile));
		Assert.Empty(sim.DrainEvents().OfType<HeroSpiked>());
	}

	[Fact]
	public void A_Party_landing_on_three_armed_Spikes_springs_each_and_is_steadied_by_its_Cleric()
	{
		var sim = Provisioned(goblins: 0);
		var s = sim.State;
		RunTicks(sim, 600);
		s.Rng = EdgeDrawing(MapEdge.West);
		for (var h = 0; h < 3; h++)
			s.Spikes[At(s, 0, 15 + h)] = (byte)SpikeState.Armed;
		sim.DrainEvents();

		RunTicks(sim, 1);

		Assert.Equal(3, sim.DrainEvents().OfType<HeroSpiked>().Count());
		Assert.Equal([HealthRules.KnightHealth - SpikeRules.Damage, HealthRules.RogueHealth - SpikeRules.Damage, HealthRules.ClericHealth - SpikeRules.Damage], s.HeroHealth.Select(h => (int)h));
		Assert.Equal([NerveRules.Max - Steadied, NerveRules.Max - Steadied, NerveRules.Max - Steadied], s.HeroNerve.Select(n => (int)n));
		for (var h = 0; h < 3; h++)
			Assert.Equal(SpikeState.Spent, s.SpikeAt(At(s, 0, 15 + h)));
	}
}
