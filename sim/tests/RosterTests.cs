using Goblins.Sim;
using Xunit;
using static Goblins.Sim.Tests.SimTestHelpers;

namespace Goblins.Sim.Tests;

public class RosterTests
{
	[Theory]
	[InlineData(1)]
	[InlineData(42)]
	[InlineData(999)]
	public void A_new_warren_starts_with_five_Grunts_and_two_Brutes_whatever_the_seed(int seed)
	{
		var s = Simulation.NewWorld(seed).State;

		var roles = Enumerable.Range(0, s.GoblinCount).Select(g => (Role)s.GoblinRole[g]);

		Assert.Equal([Role.Grunt, Role.Grunt, Role.Grunt, Role.Grunt, Role.Grunt, Role.Brute, Role.Brute], roles);
	}

	// Goblin 0 alone, made a Brute, fed to the brim on the open Surface at (16, 16, 0).
	static Simulation LoneBrute()
	{
		var sim = NewWorldWithOneGrunt(seed: 1);
		var s = sim.State;
		s.GoblinRole[0] = (byte)Role.Brute;
		(s.GoblinGrub[0], s.GoblinGrog[0], s.GoblinSleep[0]) = (100, 100, 100);
		return sim;
	}

	static void RunUntil(Simulation sim, Func<bool> done, string what)
	{
		for (var i = 0; i < 2000 && !done(); i++)
			RunTicks(sim, 1);
		Assert.True(done(), $"A Brute never {what}.");
	}

	[Theory]
	[InlineData(DesignationKind.Dig, 1, TileKind.Floor)]
	[InlineData(DesignationKind.DigStairs, 0, TileKind.Stairs)]
	public void A_Brute_digs(DesignationKind designation, int z, TileKind dug)
	{
		var sim = LoneBrute();
		var s = sim.State;
		var target = s.TileIndex(20, 20, z);
		// Floor beside the target, and Stairs down to it, so a Dig below the Surface has somewhere to be dug from.
		if (z > 0)
		{
			s.TileKinds[s.TileIndex(19, 20, 0)] = (byte)TileKind.Stairs;
			s.TileKinds[s.TileIndex(19, 20, z)] = (byte)TileKind.Stairs;
		}

		sim.Apply(new Designate(designation, z, 20, 20, 20, 20));

		RunUntil(sim, () => s.KindAt(target) == dug, "dug the tile");
	}

	[Fact]
	public void A_Brute_hauls()
	{
		var sim = LoneBrute();
		var s = sim.State;
		var pile = s.TileIndex(24, 16, 0);
		s.AddItems(s.TileIndex(20, 16, 0), Material.Dirt, 1);
		sim.Apply(new PaintPile(0, 24, 16, 24, 16));

		RunUntil(sim, () => s.StoredCount(pile, Material.Dirt) == 1, "stored the unit");
	}

	[Theory]
	[InlineData(RoomKind.GrubPit, 0, Material.Grub)]
	[InlineData(RoomKind.FungusFarm, 1, Material.Fungus)]
	public void A_Brute_tends(RoomKind room, int z, Material crop)
	{
		var sim = LoneBrute();
		var s = sim.State;
		var farm = s.TileIndex(20, 16, z);
		if (z > 0)
		{
			s.TileKinds[s.TileIndex(19, 16, 0)] = (byte)TileKind.Stairs;
			s.TileKinds[s.TileIndex(19, 16, z)] = (byte)TileKind.Stairs;
			s.TileKinds[farm] = (byte)TileKind.Floor;
		}

		sim.Apply(new PaintRoom(room, z, 20, 16, 20, 16));

		RunUntil(sim, () => s.LooseCount(farm, crop) > 0, $"raised {crop}");
	}

	[Fact]
	public void A_Brute_brews()
	{
		var sim = LoneBrute();
		var s = sim.State;
		var brewery = s.TileIndex(20, 16, 0);
		sim.Apply(new PaintRoom(RoomKind.Brewery, 0, 20, 16, 20, 16));
		sim.Apply(new PaintPile(0, 24, 16, 24, 16));
		s.AddItems(s.TileIndex(18, 16, 0), Material.Fungus, 1);
		// A full Pile of Fungus leaves the loose unit nowhere to be hauled, so only a Brew takes it.
		s.AddItems(s.TileIndex(24, 16, 0), Material.Fungus, SimState.PileCapacity);
		sim.RecheckReachability();

		RunUntil(sim, () => s.LooseCount(brewery, Material.Grog) == 1, "brewed Grog");
	}

	static readonly (int Tick, Command Command)[] Log =
	[
		(0, new PaintPile(0, 4, 4, 9, 7)),
		(0, new PaintRoom(RoomKind.GrubPit, 0, 20, 12, 23, 13)),
		(0, new PaintRoom(RoomKind.Brewery, 0, 20, 20, 21, 20)),
		(0, new PaintRoom(RoomKind.SleepingHeap, 0, 10, 20, 12, 21)),
		(1, new Designate(DesignationKind.DigStairs, 0, 14, 10, 14, 10)),
		(300, new Designate(DesignationKind.Dig, 1, 10, 6, 18, 14)),
		(900, new PaintRoom(RoomKind.FungusFarm, 1, 10, 6, 13, 9)),
	];

	// Plays the same warren twice, once with the starting Brutes made into Grunts, long enough for Needs to run low and Chaos to
	// mount. Every goblin's Jobs, Needs, Chaos and RNG draws must come out the same, so a Brute in peacetime is a Grunt.
	[Fact]
	public void The_starting_Brutes_live_exactly_as_Grunts_would()
	{
		var roster = Simulation.NewWorld(seed: 11);
		var grunts = Simulation.NewWorld(seed: 11);
		Array.Fill(grunts.State.GoblinRole, (byte)Role.Grunt);
		var acted = new bool[SimState.InitialGoblinCapacity];
		// The run's one Party comes and goes before the first tick, so these stores draw none later and every tick is peacetime.
		foreach (var sim in new[] { roster, grunts })
		{
			sim.Apply(new SummonHeroes());
			Array.Fill(sim.State.HeroState, (byte)HeroState.Gone);
		}

		var next = 0;
		for (var tick = 0; tick < 6000; tick++)
		{
			for (; next < Log.Length && Log[next].Tick == tick; next++)
			{
				roster.Apply(Log[next].Command);
				grunts.Apply(Log[next].Command);
			}
			RunTicks(roster, 1);
			RunTicks(grunts, 1);
			for (var g = 0; g < roster.State.GoblinCount; g++)
				acted[g] |= roster.State.GoblinChaos[g] >= ChaosRules.ActingOutThreshold;
		}

		// The run has to reach a Brute's Chaos for the comparison to speak to it.
		Assert.True(acted[5] || acted[6], "No Brute's Chaos ever reached the acting-out threshold.");
		Array.Fill(roster.State.GoblinRole, (byte)Role.Grunt);
		Assert.Equal(SimJson.Serialize(grunts), SimJson.Serialize(roster));
	}
}
