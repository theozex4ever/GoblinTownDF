using Goblins.Sim;
using Xunit;
using static Goblins.Sim.Tests.SimTestHelpers;

namespace Goblins.Sim.Tests;

/// <summary>P5's Hits: a Hero beside a goblin hits it on a steady timer, which hurts, kills and interrupts it, and stops it healing.</summary>
public partial class CombatTests
{
	const int Knight = 0, Rogue = 1, Cleric = 2;

	static GoblinTask TaskOf(SimState s, int g) => (GoblinTask)s.GoblinTask[g];

	static int At(SimState s, int x, int y, int z = 0) => s.TileIndex(x, y, z);

	// Grunts at the given tiles of z0: every Need full, nothing lying about, so none has anything to do for 30 ticks.
	static Simulation Field(params (int X, int Y)[] at)
	{
		var sim = NewWorldWithOneGrunt(seed: 1);
		var s = sim.State;
		s.GoblinCount = at.Length;
		for (var g = 0; g < at.Length; g++)
		{
			(s.GoblinX[g], s.GoblinY[g], s.GoblinZ[g]) = (at[g].X, at[g].Y, 0);
			(s.GoblinGrub[g], s.GoblinGrog[g], s.GoblinSleep[g]) = (100, 100, 100);
		}
		sim.RecheckReachability();
		return sim;
	}

	// Summons the Party and leaves only the given Heroes on their feet, all on one tile of z0.
	static void Arrive(Simulation sim, int x, int y, params int[] heroes)
	{
		var s = sim.State;
		sim.Apply(new SummonHeroes());
		for (var h = 0; h < s.HeroCount; h++)
			if (heroes.Contains(h))
				s.HeroTile[h] = At(s, x, y);
			else
				HeroSystem.Damage(s, h, 100);
		Steady(s, heroes);
	}

	// Clearing the field Downs allies, which would break whoever is left before the test begins.
	static void Steady(SimState s, params int[] heroes)
	{
		foreach (var h in heroes)
			(s.HeroNerve[h], s.HeroState[h]) = (NerveRules.Max, (byte)HeroState.Visiting);
	}

	[Fact]
	public void A_Hero_beside_a_goblin_hits_it_at_once_and_again_every_10_ticks()
	{
		var sim = Field((10, 10));
		var s = sim.State;
		Arrive(sim, 11, 10, Knight);

		RunTicks(sim, 1);
		Assert.Equal(6, s.GoblinHealth[0]);
		RunTicks(sim, 9);
		Assert.Equal(6, s.GoblinHealth[0]);
		RunTicks(sim, 1);
		Assert.Equal(2, s.GoblinHealth[0]);
	}

	[Theory]
	[InlineData(Knight, 4)]
	[InlineData(Rogue, 2)]
	[InlineData(Cleric, 1)]
	public void Each_class_hits_for_its_own_amount(int hero, int damage)
	{
		var sim = Field((10, 10));
		Arrive(sim, 11, 10, hero);

		RunTicks(sim, 1);

		Assert.Equal(HealthRules.GruntHealth - damage, sim.State.GoblinHealth[0]);
		var hit = Assert.Single(sim.DrainEvents().OfType<GoblinHit>());
		Assert.Equal(new GoblinHit(0, hero), hit);
	}

	[Theory]
	[InlineData(0, 0, true)] // the same tile
	[InlineData(0, -1, true)]
	[InlineData(1, 0, true)]
	[InlineData(0, 1, true)]
	[InlineData(-1, 0, true)]
	[InlineData(1, 1, false)] // diagonal
	[InlineData(-1, -1, false)]
	[InlineData(2, 0, false)]
	[InlineData(0, -2, false)]
	public void A_Hero_hits_on_its_own_tile_and_the_four_beside_it(int dx, int dy, bool hits)
	{
		var sim = Field((10, 10));
		Arrive(sim, 10 + dx, 10 + dy, Knight);

		RunTicks(sim, 1);

		Assert.Equal(hits ? 6 : 10, sim.State.GoblinHealth[0]);
	}

	[Fact]
	public void A_Hero_does_not_hit_through_the_floor()
	{
		var sim = Field((10, 10));
		var s = sim.State;
		// A dug-out tile straight below the Knight, with no Stairs to it.
		s.TileKinds[At(s, 10, 10, 1)] = (byte)TileKind.Floor;
		s.GoblinZ[0] = 1;
		sim.RecheckReachability();
		Arrive(sim, 10, 10, Knight);

		RunTicks(sim, 40);

		Assert.Equal(10, s.GoblinHealth[0]);
	}

	[Theory]
	[InlineData(HeroState.Downed, false)]
	[InlineData(HeroState.Gone, false)]
	[InlineData(HeroState.Leaving, true)]
	public void Only_a_Hero_still_up_hits_whatever_it_is_walking_to(HeroState state, bool hits)
	{
		var sim = Field((10, 10));
		var s = sim.State;
		Arrive(sim, 11, 10, Knight);
		s.HeroState[Knight] = (byte)state;

		RunTicks(sim, 1);

		Assert.Equal(hits ? 6 : 10, s.GoblinHealth[0]);
	}

	[Fact]
	public void The_third_Hit_of_a_Knight_kills_a_Grunt_with_the_Hero_as_its_cause()
	{
		var sim = Field((10, 10));
		var s = sim.State;
		Arrive(sim, 11, 10, Knight);

		RunTicks(sim, 20);
		sim.DrainEvents();
		Assert.False(s.IsDead(0));
		RunTicks(sim, 1);

		Assert.True(s.IsDead(0));
		Assert.Equal(new SimEvent[] { new GoblinHit(0, Knight), new GoblinDied(0, DeathCause.HeroHit) }, sim.DrainEvents());
	}

	[Fact]
	public void A_Hero_hits_one_goblin_at_a_time_the_lowest_index_in_reach_and_the_next_once_it_is_dead()
	{
		var sim = Field((10, 10), (12, 10));
		var s = sim.State;
		// Both boxed in, so neither runs, and the Rogue has no Pile to walk to.
		Wall(sim, (9, 10), (10, 9), (10, 11), (13, 10), (12, 9), (12, 11));
		s.GoblinHealth[0] = 6;
		Arrive(sim, 11, 10, Rogue);

		RunTicks(sim, 21);
		Assert.True(s.IsDead(0));
		Assert.Equal(10, s.GoblinHealth[1]);
		RunTicks(sim, 9);
		Assert.Equal(10, s.GoblinHealth[1]);
		RunTicks(sim, 1);
		Assert.Equal(8, s.GoblinHealth[1]);
	}

	[Fact]
	public void Heroes_hit_on_the_same_tick_in_index_order_and_pass_over_one_already_killed()
	{
		var sim = Field((10, 10), (12, 10));
		var s = sim.State;
		s.GoblinHealth[0] = 5;
		Arrive(sim, 11, 10, Knight, Rogue, Cleric);
		sim.DrainEvents();

		RunTicks(sim, 1);

		Assert.Equal(
			new SimEvent[]
			{
				new GoblinHit(0, Knight),
				new GoblinHit(0, Rogue),
				new GoblinDied(0, DeathCause.HeroHit),
				new GoblinHit(1, Cleric),
			},
			sim.DrainEvents());
		Assert.Equal(9, s.GoblinHealth[1]);
	}

	[Fact]
	public void The_wait_between_Hits_runs_on_while_there_is_no_one_to_hit()
	{
		var sim = Field((10, 10));
		var s = sim.State;
		Arrive(sim, 11, 10, Knight);
		RunTicks(sim, 1);

		// Out of reach and back again inside the wait.
		s.GoblinX[0] = 5;
		RunTicks(sim, 2);
		s.GoblinX[0] = s.HeroTile[Knight] % s.Width;
		RunTicks(sim, 7);
		Assert.Equal(6, s.GoblinHealth[0]);
		RunTicks(sim, 1);
		Assert.Equal(2, s.GoblinHealth[0]);
	}

	[Fact]
	public void Hits_draw_nothing_from_the_Rng()
	{
		var sim = Field((10, 10));
		var s = sim.State;
		// The idle goblin draws its pause on its first tick.
		RunTicks(sim, 1);
		Arrive(sim, 11, 10, Knight, Rogue, Cleric);
		var rng = s.Rng.State;

		RunTicks(sim, 12);

		Assert.True(s.IsDead(0));
		Assert.Equal(rng, s.Rng.State);
	}

	[Fact]
	public void A_summoned_Knight_walks_across_the_warren_and_kills_a_goblin()
	{
		var sim = Simulation.NewWorld(seed: 1);
		sim.Apply(new SummonHeroes());
		var events = new List<SimEvent>();

		for (var tick = 0; tick < 600 && !events.OfType<GoblinDied>().Any(); tick++)
		{
			RunTicks(sim, 1);
			events.AddRange(sim.DrainEvents());
		}

		var died = events.OfType<GoblinDied>().First();
		Assert.Equal(DeathCause.HeroHit, died.Cause);
		Assert.Contains(events.OfType<GoblinHit>(), hit => hit.Goblin == died.Goblin && hit.Hero == Knight);
	}
}
