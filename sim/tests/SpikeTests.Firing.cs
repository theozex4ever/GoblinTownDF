using Goblins.Sim;
using Xunit;
using static Goblins.Sim.Tests.SimTestHelpers;

namespace Goblins.Sim.Tests;

public partial class SpikeTests
{
	// Walls the rows above and below y, the whole width of z0, so the only way along row y is along it.
	static void Corridor(Simulation sim, int y)
	{
		var s = sim.State;
		for (var x = 0; x < s.Width; x++)
			s.TileKinds[At(s, x, y - 1)] = s.TileKinds[At(s, x, y + 1)] = (byte)TileKind.Solid;
		sim.RecheckReachability();
	}

	static void Arm(Simulation sim, int x, int y) => sim.State.Spikes[At(sim.State, x, y)] = (byte)SpikeState.Armed;

	/// <summary>A hungry goblin at (5, 10) in a corridor, with its Grub at (15, 10): the only way there is through (10, 10).</summary>
	static Simulation ForcedThrough()
	{
		var sim = OneGoblin(5, 10);
		var s = sim.State;
		Corridor(sim, 10);
		s.AddItems(At(s, 15, 10), Material.Grub, 1);
		s.GoblinGrub[0] = 10;
		s.Rng = new SimRandom(558); // The next draw produces the friendly accident.
		Arm(sim, 10, 10);
		sim.DrainEvents();
		return sim;
	}

	static List<SimEvent> RunCollecting(Simulation sim, int ticks)
	{
		var events = new List<SimEvent>();
		for (var i = 0; i < ticks; i++)
		{
			RunTicks(sim, 1);
			events.AddRange(sim.DrainEvents());
		}
		return events;
	}

	// ---- firing

	[Fact]
	public void A_goblin_usually_crosses_an_armed_Spike_without_springing_it()
	{
		var sim = ForcedThrough();
		var s = sim.State;
		s.Rng = new SimRandom(1);

		var events = RunCollecting(sim, 35);

		Assert.Equal(15, s.GoblinX[0]);
		Assert.Equal(HealthRules.GruntHealth, s.GoblinHealth[0]);
		Assert.Equal(SpikeState.Armed, s.SpikeAt(At(s, 10, 10)));
		Assert.Empty(events.OfType<GoblinSpiked>());
	}

	[Fact]
	public void A_Brute_that_steps_onto_an_armed_Spike_takes_the_Spikes_damage_and_the_Spike_is_spent()
	{
		var sim = ForcedThrough();
		var s = sim.State;
		s.GoblinRole[0] = (byte)Role.Brute;
		s.GoblinHealth[0] = HealthRules.BruteHealth;

		// Five steps to the Spike, three ticks each.
		var events = RunCollecting(sim, 14);
		Assert.Equal(SpikeState.Armed, s.SpikeAt(At(s, 10, 10)));
		events.AddRange(RunCollecting(sim, 1));

		Assert.Equal(10, s.GoblinX[0]);
		Assert.Equal(HealthRules.BruteHealth - SpikeRules.Damage, s.GoblinHealth[0]);
		Assert.Equal(SpikeState.Spent, s.SpikeAt(At(s, 10, 10)));
		Assert.Equal([new GoblinSpiked(0, At(s, 10, 10))], events.OfType<GoblinSpiked>());
		Assert.DoesNotContain(events, e => e is GoblinDied);

		// It walks on, and a Spent Spike does nothing to it.
		RunTicks(sim, 30);
		Assert.Equal(15, s.GoblinX[0]);
		Assert.Equal(HealthRules.BruteHealth - SpikeRules.Damage, s.GoblinHealth[0]);
	}

	[Fact]
	public void A_Grunt_hurt_down_to_the_damage_is_killed_by_its_own_Spike()
	{
		var sim = ForcedThrough();
		var s = sim.State;
		s.GoblinHealth[0] = SpikeRules.Damage;

		var events = RunCollecting(sim, 40);

		Assert.True(s.IsDead(0));
		Assert.Equal((10, 10), (s.GoblinX[0], s.GoblinY[0]));
		Assert.Equal(SpikeState.Spent, s.SpikeAt(At(s, 10, 10)));
		var spiked = events.FindIndex(e => e is GoblinSpiked);
		var died = events.FindIndex(e => e is GoblinDied);
		Assert.True(spiked >= 0 && spiked < died, "The Spike springs before the goblin dies.");
		Assert.Equal(new GoblinDied(0, DeathCause.Spike), events[died]);
		Assert.Equal(1, s.LooseCount(At(s, 15, 10), Material.Grub));
	}

	[Fact]
	public void A_goblin_killed_on_a_Spike_drops_what_it_carried_there()
	{
		var sim = OneGoblin(8, 10);
		var s = sim.State;
		s.GoblinHealth[0] = SpikeRules.Damage;
		Corridor(sim, 10);
		sim.Apply(new PaintPile(0, 12, 10, 12, 10));
		s.AddItems(At(s, 8, 10), Material.Dirt, 1);
		sim.RecheckReachability();
		Arm(sim, 10, 10);
		s.Rng = new SimRandom(558);

		RunTicks(sim, 40);

		Assert.True(s.IsDead(0));
		Assert.Equal(1, s.LooseCount(At(s, 10, 10), Material.Dirt));
	}

	[Fact]
	public void Standing_on_an_armed_Spike_or_stepping_off_it_does_not_spring_it()
	{
		var sim = OneGoblin(10, 10);
		var s = sim.State;
		Corridor(sim, 10);
		s.AddItems(At(s, 14, 10), Material.Grub, 1);
		s.GoblinGrub[0] = 10;
		s.Rng = new SimRandom(558); // The next draw produces the friendly accident.
		Arm(sim, 10, 10);
		s.Rng = new SimRandom(558);

		RunTicks(sim, 40);

		Assert.Equal(14, s.GoblinX[0]);
		Assert.Equal(SpikeState.Armed, s.SpikeAt(At(s, 10, 10)));
		Assert.Equal(HealthRules.GruntHealth, s.GoblinHealth[0]);
	}

	[Theory]
	[InlineData(HeroClass.Knight)]
	[InlineData(HeroClass.Rogue)]
	[InlineData(HeroClass.Cleric)]
	public void A_Hero_that_steps_onto_an_armed_Spike_takes_the_Spikes_damage_and_the_Spike_is_spent(HeroClass heroClass)
	{
		var sim = HeroInCorridor((int)heroClass);
		var s = sim.State;
		var hero = (int)heroClass;

		var events = RunCollecting(sim, 30);

		Assert.Equal(HealthRules.MaxOf(heroClass) - SpikeRules.Damage, s.HeroHealth[hero]);
		Assert.Equal(SpikeState.Spent, s.SpikeAt(At(s, 10, 10)));
		Assert.Equal([new HeroSpiked(hero, At(s, 10, 10))], events.OfType<HeroSpiked>());
	}

	[Fact]
	public void A_Spike_Downs_a_Hero_with_no_more_Health_than_its_damage_where_it_stands()
	{
		var sim = HeroInCorridor((int)HeroClass.Knight);
		var s = sim.State;
		HeroSystem.Damage(s, 0, HealthRules.KnightHealth - SpikeRules.Damage);

		RunTicks(sim, 40);

		Assert.Equal((byte)HeroState.Downed, s.HeroState[0]);
		Assert.Equal(At(s, 10, 10), s.HeroTile[0]);
	}

	/// <summary>
	/// A summoned Party with only the given Hero still in the warren, at (6, 10) in a corridor, walking to a goal at (14, 10) with an armed
	/// Spike between them. The goal is that Hero's own: a goblin for the Knight, a Pile of Grub for the Rogue and a hurt Hero for the Cleric.
	/// </summary>
	static Simulation HeroInCorridor(int hero)
	{
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		s.GoblinCount = 0;
		Array.Clear(s.TileItems);
		sim.RecheckReachability();
		sim.Apply(new SummonHeroes());
		Corridor(sim, 10);
		for (var h = 0; h < s.HeroCount; h++)
		{
			s.HeroTile[h] = At(s, 6, 10);
			if (h != hero)
				s.HeroState[h] = (byte)HeroState.Downed;
			if (h != hero)
				s.HeroHealth[h] = 0;
		}
		switch ((HeroClass)hero)
		{
			case HeroClass.Knight:
				s.GoblinCount = 1;
				(s.GoblinX[0], s.GoblinY[0]) = (14, 10);
				break;
			case HeroClass.Rogue:
				var pile = At(s, 14, 10);
				s.Piles[pile] = 1;
				s.AddItems(pile, Material.Grub, 1);
				break;
			default:
				// The Knight, hurt and waiting at the far end.
				(s.HeroState[0], s.HeroHealth[0]) = ((byte)HeroState.Visiting, 1);
				s.HeroTile[0] = At(s, 14, 10);
				break;
		}
		sim.RecheckReachability();
		Arm(sim, 10, 10);
		sim.DrainEvents();
		return sim;
	}
}

public partial class SpikeTests
{
	[Fact]
	public void The_Party_walking_in_onto_an_armed_Spike_springs_it()
	{
		// The same seed puts the same Hero on the same tile.
		var probe = Simulation.NewWorld(seed: 1);
		probe.Apply(new SummonHeroes());
		var arrival = probe.State.HeroTile[0];

		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		s.Spikes[arrival] = (byte)SpikeState.Armed;
		sim.Apply(new SummonHeroes());

		Assert.Equal(HealthRules.KnightHealth - SpikeRules.Damage, s.HeroHealth[0]);
		Assert.Equal(SpikeState.Spent, s.SpikeAt(arrival));
		Assert.Contains(new HeroSpiked(0, arrival), sim.DrainEvents());
	}
}
