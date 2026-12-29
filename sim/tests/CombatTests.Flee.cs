using System.Text.Json;
using Goblins.Sim;
using Xunit;
using static Goblins.Sim.Tests.SimTestHelpers;

namespace Goblins.Sim.Tests;

// P5: Grunts flee Heroes. A Cleric alone (the others Downed, none hurt) has no one to walk after, so it stands still where Arrive puts it.
public partial class CombatTests
{
	// ---- The flee radius

	static (int X, int Y) Pos(SimState s, int g) => (s.GoblinX[g], s.GoblinY[g]);

	// The starting cluster's goblin 0 alone on an open z0, on (10, 10), with the Cleric standing at (x, y).
	static Simulation Threatened(int x, int y)
	{
		var sim = Field((10, 10));
		Arrive(sim, x, y, Cleric);
		return sim;
	}

	static void Wall(Simulation sim, params (int X, int Y)[] at)
	{
		foreach (var (x, y) in at)
			sim.State.TileKinds[At(sim.State, x, y)] = (byte)TileKind.Solid;
		sim.RecheckReachability();
	}

	static void MoveHero(Simulation sim, int hero, int x, int y, int z = 0) => sim.State.HeroTile[hero] = At(sim.State, x, y, z);

	[Theory]
	[InlineData(15, 10, true)] // 5 along a row
	[InlineData(13, 12, true)] // 3 and 2: steps are counted, not the straight line
	[InlineData(10, 5, true)]
	[InlineData(16, 10, false)]
	[InlineData(13, 13, false)] // 6 steps, though only 3 on each axis
	public void A_Grunt_flees_when_a_Hero_is_within_5_tiles_on_its_level(int x, int y, bool flees)
	{
		var sim = Threatened(x, y);

		RunTicks(sim, 1);

		Assert.Equal(flees ? GoblinTask.Fleeing : GoblinTask.Idle, TaskOf(sim.State, 0));
	}

	[Fact]
	public void A_Brute_does_not_flee()
	{
		var sim = Field((10, 10));
		sim.State.GoblinRole[0] = (byte)Role.Brute;
		Arrive(sim, 13, 10, Cleric);

		RunTicks(sim, 10);

		Assert.False(GoblinTasks.IsFleeTask(TaskOf(sim.State, 0)));
	}

	[Theory]
	[InlineData(HeroState.Downed, false)]
	[InlineData(HeroState.Gone, false)]
	[InlineData(HeroState.Leaving, true)]
	public void Only_a_Hero_still_up_is_fled_from(HeroState state, bool flees)
	{
		var sim = Threatened(13, 10);
		sim.State.HeroState[Cleric] = (byte)state;

		RunTicks(sim, 1);

		Assert.Equal(flees, GoblinTasks.IsFleeTask(TaskOf(sim.State, 0)));
	}

	[Fact]
	public void A_Hero_on_another_level_is_ignored()
	{
		var sim = Threatened(11, 10);
		var s = sim.State;
		s.TileKinds[At(s, 11, 10, 1)] = (byte)TileKind.Floor;
		MoveHero(sim, Cleric, 11, 10, 1);

		RunTicks(sim, 10);

		Assert.False(GoblinTasks.IsFleeTask(TaskOf(s, 0)));
	}

	// ---- The step

	[Theory]
	[InlineData(8, 10, 11, 10)] // Hero west: north, east and south all gain 1, and east is straight away
	[InlineData(10, 8, 10, 11)] // Hero north: south is straight away
	[InlineData(8, 8, 11, 10)] // Hero north-west: east and south are as good, and east is the lower tile index
	[InlineData(12, 12, 10, 9)] // Hero south-east: north and west are as good, and north is lower
	public void A_fleeing_Grunt_steps_farthest_from_the_Hero_straight_away_first_and_then_by_the_lowest_tile_index(int heroX, int heroY, int toX, int toY)
	{
		var sim = Threatened(heroX, heroY);

		RunTicks(sim, GoblinTasks.WalkTicksPerTile - 1);
		Assert.Equal((10, 10), Pos(sim.State, 0));
		RunTicks(sim, 1);

		Assert.Equal((toX, toY), Pos(sim.State, 0));
	}

	[Fact]
	public void Grunts_fleeing_from_one_tile_take_different_steps_away()
	{
		var sim = Field((10, 10), (10, 10), (10, 10));
		Arrive(sim, 13, 10, Cleric);

		RunTicks(sim, GoblinTasks.WalkTicksPerTile);

		// The first runs straight away, the next two to the sides, which gain as many steps.
		Assert.Equal([(9, 10), (10, 9), (10, 11)], Enumerable.Range(0, 3).Select(g => Pos(sim.State, g)));
	}

	[Fact]
	public void Grunts_with_one_way_out_share_it()
	{
		var sim = Field((10, 10), (10, 10));
		Wall(sim, (10, 9), (10, 11), (9, 9), (9, 11));
		Arrive(sim, 13, 10, Cleric);

		RunTicks(sim, GoblinTasks.WalkTicksPerTile);

		Assert.Equal([(9, 10), (9, 10)], Enumerable.Range(0, 2).Select(g => Pos(sim.State, g)));
	}

	[Fact]
	public void It_is_the_nearest_Hero_that_a_step_has_to_get_away_from()
	{
		var sim = Field((10, 10));
		var s = sim.State;
		// The Rogue 3 west with no Pile to rob, and the Cleric standing 2 north of the Grunt with no Knight to follow.
		Arrive(sim, 10, 8, Rogue, Cleric);
		MoveHero(sim, Rogue, 7, 10);

		RunTicks(sim, GoblinTasks.WalkTicksPerTile);

		// East and south both take the nearest Hero from 2 to 3, and south leaves the nearer of the two farther in a straight line. North nears the Cleric,
		// and west leaves the nearest at 2.
		Assert.Equal((10, 11), Pos(s, 0));
	}

	[Fact]
	public void A_Starving_Grunt_flees_at_half_speed()
	{
		var sim = Threatened(8, 10);
		sim.State.GoblinGrub[0] = 0;

		RunTicks(sim, 2 * GoblinTasks.WalkTicksPerTile - 1);
		Assert.Equal((10, 10), Pos(sim.State, 0));
		RunTicks(sim, 1);

		Assert.NotEqual((10, 10), Pos(sim.State, 0));
	}

	[Fact]
	public void Stairs_lead_a_fleeing_Grunt_off_the_Heros_level_where_it_calms_down()
	{
		var sim = Threatened(8, 10);
		var s = sim.State;
		s.TileKinds[At(s, 10, 10, 0)] = (byte)TileKind.Stairs;
		s.TileKinds[At(s, 10, 10, 1)] = (byte)TileKind.Stairs;
		sim.RecheckReachability();

		RunTicks(sim, GoblinTasks.WalkTicksPerTile);
		Assert.Equal(1, s.GoblinZ[0]);
		RunTicks(sim, FleeRules.BreathTicks + 1);

		Assert.Equal(GoblinTask.Idle, TaskOf(s, 0));
		Assert.Equal(1, s.GoblinZ[0]);
	}

	// ---- Armed Spikes

	static void ArmSpikes(Simulation sim, params (int X, int Y)[] at)
	{
		foreach (var (x, y) in at)
			sim.State.Spikes[At(sim.State, x, y)] = (byte)SpikeState.Armed;
	}

	[Fact]
	public void A_fleeing_Grunt_takes_a_safe_step_over_a_farther_one_onto_an_armed_Spike()
	{
		var sim = Threatened(8, 10);
		ArmSpikes(sim, (11, 10));

		RunTicks(sim, GoblinTasks.WalkTicksPerTile);

		// East is straight away from the Hero, but north gains as many steps with nothing to tread on.
		Assert.Equal((10, 9), Pos(sim.State, 0));
		Assert.False(sim.State.IsDead(0));
	}

	[Fact]
	public void With_no_safe_step_that_gains_a_fleeing_Grunt_runs_onto_the_armed_Spike_and_dies()
	{
		var sim = Threatened(8, 10);
		var s = sim.State;
		// A Grunt at full Health survives one Spike, so this one has been hurt down to the damage.
		s.GoblinHealth[0] = SpikeRules.Damage;
		s.Rng = new SimRandom(558);
		Wall(sim, (10, 9), (10, 11));
		ArmSpikes(sim, (11, 10));

		RunTicks(sim, GoblinTasks.WalkTicksPerTile);

		Assert.True(s.IsDead(0));
		Assert.Equal((11, 10), Pos(s, 0));
		Assert.Equal(SpikeState.Spent, s.SpikeAt(At(s, 11, 10)));
	}

	// ---- Cornered

	// A dead end: the Grunt on (10, 10) with rock on three sides, and the Cleric in the only way out.
	static Simulation DeadEnd(int heroX = 11)
	{
		var sim = Field((10, 10));
		Wall(sim, (9, 10), (10, 9), (10, 11));
		Arrive(sim, heroX, 10, Cleric);
		return sim;
	}

	[Fact]
	public void A_Grunt_with_no_step_that_gets_it_farther_away_is_cornered_and_stays_put()
	{
		var sim = DeadEnd(heroX: 13);
		var s = sim.State;

		RunTicks(sim, 20);

		Assert.Equal(GoblinTask.Cornered, TaskOf(s, 0));
		Assert.Equal((10, 10), Pos(s, 0));
		Assert.Equal(HealthRules.ClericHealth, s.HeroHealth[Cleric]);
	}

	[Fact]
	public void A_cornered_Grunt_hits_an_adjacent_Hero_for_1_at_once_and_every_10_ticks()
	{
		var sim = DeadEnd();
		var s = sim.State;

		RunTicks(sim, 1);
		Assert.Equal(GoblinTask.Cornered, TaskOf(s, 0));
		Assert.Equal(HealthRules.ClericHealth - 1, s.HeroHealth[Cleric]);
		RunTicks(sim, HealthRules.HitTicks - 1);
		Assert.Equal(HealthRules.ClericHealth - 1, s.HeroHealth[Cleric]);
		RunTicks(sim, 1);
		Assert.Equal(HealthRules.ClericHealth - 2, s.HeroHealth[Cleric]);
	}

	[Fact]
	public void A_cornered_Grunt_hits_the_lowest_numbered_Hero_in_reach_and_can_Down_it()
	{
		var sim = Field((10, 10));
		var s = sim.State;
		Wall(sim, (9, 10), (10, 9), (10, 11));
		Arrive(sim, 11, 10, Rogue, Cleric);
		s.HeroHealth[Rogue] = 1;

		RunTicks(sim, 1);

		Assert.Equal(HeroState.Downed, (HeroState)s.HeroState[Rogue]);
		Assert.Equal(HealthRules.ClericHealth, s.HeroHealth[Cleric]);
	}

	// The one goblin Hit rule: Brutes and cornered Grunts take one index order, and a Hero one of them Downs is out of reach for the next.
	[Theory]
	[InlineData(0, 0)] // the Brute goes first and Downs it, so the Grunt never hits
	[InlineData(1, HealthRules.HitTicks)] // the Grunt goes first, leaving the Brute enough to finish
	public void A_Brute_and_a_cornered_Grunt_hit_in_goblin_index_order(int brute, int otherTimer)
	{
		var grunt = 1 - brute;
		var sim = Field(grunt == 0 ? [(10, 10), (12, 10)] : [(12, 10), (10, 10)]);
		var s = sim.State;
		(s.GoblinRole[brute], s.GoblinHealth[brute]) = ((byte)Role.Brute, HealthRules.BruteHealth);
		Wall(sim, (9, 10), (10, 9), (10, 11));
		Arrive(sim, 11, 10, Cleric);
		s.HeroHealth[Cleric] = HealthRules.BruteHit;

		RunTicks(sim, 1);

		Assert.Equal((GoblinTask.Attacking, GoblinTask.Cornered), (TaskOf(s, brute), TaskOf(s, grunt)));
		Assert.Equal(HeroState.Downed, (HeroState)s.HeroState[Cleric]);
		Assert.Equal(HealthRules.HitTicks, s.GoblinHitTicks[0]);
		Assert.Equal(otherTimer, s.GoblinHitTicks[1]);
	}

	[Fact]
	public void A_cornered_Grunt_runs_again_once_the_Hero_leaves_it_a_way()
	{
		var sim = DeadEnd(heroX: 13);
		var s = sim.State;
		RunTicks(sim, 1);
		Assert.Equal(GoblinTask.Cornered, TaskOf(s, 0));
		s.TileKinds[At(s, 9, 10)] = (byte)TileKind.Floor;
		sim.RecheckReachability();

		RunTicks(sim, GoblinTasks.WalkTicksPerTile);

		Assert.Equal(GoblinTask.Fleeing, TaskOf(s, 0));
		Assert.Equal((9, 10), Pos(s, 0));
	}

	// ---- Calming down

	[Theory]
	[InlineData(8, true)]
	[InlineData(9, false)]
	public void A_fleeing_Grunt_stops_running_only_once_no_Hero_is_within_8_tiles(int distance, bool runs)
	{
		var sim = Threatened(13, 10);
		var s = sim.State;
		RunTicks(sim, 1);
		MoveHero(sim, Cleric, 10 + distance, 10);

		RunTicks(sim, GoblinTasks.WalkTicksPerTile);

		Assert.Equal(GoblinTask.Fleeing, TaskOf(s, 0));
		Assert.Equal(runs, Pos(s, 0) != (10, 10));
	}

	[Fact]
	public void Out_of_danger_a_Grunt_catches_its_breath_for_50_ticks_before_it_goes_back_to_work()
	{
		var sim = Threatened(13, 10);
		var s = sim.State;
		RunTicks(sim, 1);
		MoveHero(sim, Cleric, 25, 25);

		RunTicks(sim, FleeRules.BreathTicks);
		Assert.Equal((GoblinTask.Fleeing, (10, 10)), (TaskOf(s, 0), Pos(s, 0)));
		Assert.Null(GoblinTasks.FindViolation(s));
		RunTicks(sim, 1);

		Assert.Equal(GoblinTask.Idle, TaskOf(s, 0));
		Assert.Null(GoblinTasks.FindViolation(s));
	}

	[Fact]
	public void A_Hero_coming_back_ends_the_breath_and_the_next_one_starts_over()
	{
		var sim = Threatened(13, 10);
		var s = sim.State;
		RunTicks(sim, 1);
		MoveHero(sim, Cleric, 25, 25);
		RunTicks(sim, FleeRules.BreathTicks - 1);
		// Within 8 is near enough for one still out of breath, though it would take 5 to scare a calm one.
		MoveHero(sim, Cleric, 18, 10);
		RunTicks(sim, GoblinTasks.WalkTicksPerTile);
		Assert.NotEqual((10, 10), Pos(s, 0));
		MoveHero(sim, Cleric, 25, 25);

		RunTicks(sim, FleeRules.BreathTicks);

		Assert.Equal(GoblinTask.Fleeing, TaskOf(s, 0));
		RunTicks(sim, 1);
		Assert.Equal(GoblinTask.Idle, TaskOf(s, 0));
	}

	[Fact]
	public void A_Grunt_catching_its_breath_survives_a_save()
	{
		var sim = Threatened(13, 10);
		RunTicks(sim, 1);
		MoveHero(sim, Cleric, 25, 25);
		RunTicks(sim, 20);

		var loaded = SimJson.Deserialize(SimJson.Serialize(sim));
		RunTicks(sim, 60);
		RunTicks(loaded, 60);

		Assert.Equal(SimJson.Serialize(sim), SimJson.Serialize(loaded));
	}

	[Fact]
	public void A_Grunt_whose_work_is_up_the_Stairs_from_a_Hero_does_not_bob_in_and_out_of_danger()
	{
		var sim = Threatened(12, 10);
		var s = sim.State;
		foreach (var z in new[] { 0, 1 })
			s.TileKinds[At(s, 10, 10, z)] = (byte)TileKind.Stairs;
		sim.RecheckReachability();
		// Its only work is beside the Cleric, who stays where it is.
		sim.Apply(new Designate(DesignationKind.DigStairs, 0, 11, 11, 11, 11));
		var (starts, was) = (0, false);

		for (var tick = 0; tick < 500; tick++)
		{
			RunTicks(sim, 1);
			var flees = GoblinTasks.IsFleeTask(TaskOf(s, 0));
			starts += flees && !was ? 1 : 0;
			was = flees;
		}

		Assert.InRange(starts, 1, 500 / FleeRules.BreathTicks + 1);
	}

	[Fact]
	public void It_runs_until_the_Hero_is_9_tiles_off_and_then_stops()
	{
		var sim = Threatened(14, 10);
		var s = sim.State;

		RunTicks(sim, 40);

		Assert.Equal(GoblinTask.Fleeing, TaskOf(s, 0));
		var tile = s.HeroTile[Cleric];
		Assert.Equal(9, Math.Abs(s.GoblinX[0] - tile % s.Width) + Math.Abs(s.GoblinY[0] - tile / s.Width));
	}

	// ---- What it drops and what it keeps

	[Fact]
	public void A_fleeing_Grunt_lets_go_of_its_dig_which_keeps_its_progress()
	{
		var sim = Field((10, 10));
		var s = sim.State;
		var job = At(s, 10, 11);
		sim.Apply(new Designate(DesignationKind.DigStairs, 0, 10, 11, 10, 11));
		RunTicks(sim, 3);
		var progress = s.DigProgress[job];
		Arrive(sim, 14, 10, Cleric);

		RunTicks(sim, 1);

		Assert.Equal(GoblinTask.Fleeing, TaskOf(s, 0));
		Assert.Equal(-1, s.GoblinJobTile[0]);
		Assert.Equal(progress, s.DigProgress[job]);
		Assert.Equal(DesignationKind.DigStairs, s.DesignationAt(job));
	}

	[Fact]
	public void A_fleeing_carrier_keeps_its_unit_and_hauls_it_once_calm()
	{
		var sim = Field((10, 10));
		var s = sim.State;
		sim.Apply(new PaintPile(0, 3, 3, 3, 3));
		GoblinTasks.FinishPickUp(s, 0, Material.Stone);
		Arrive(sim, 14, 10, Cleric);

		RunTicks(sim, 9);
		Assert.Equal(GoblinTask.Fleeing, TaskOf(s, 0));
		Assert.Equal(Material.Stone, (Material)s.GoblinCarry[0]);
		Assert.NotEqual((10, 10), Pos(s, 0));
		HeroSystem.Damage(s, Cleric, 100);
		RunTicks(sim, FleeRules.BreathTicks + 1);

		Assert.Equal(GoblinTask.Carrying, TaskOf(s, 0));
		Assert.Equal(Material.Stone, (Material)s.GoblinCarry[0]);
		Assert.Equal(0, Enumerable.Range(0, s.TileKinds.Length).Sum(tile => s.ItemCount(tile, Material.Stone)));
	}

	[Fact]
	public void A_Grunt_hit_before_it_could_run_flees_with_what_it_carries()
	{
		var sim = Field((10, 10));
		var s = sim.State;
		// A sleeper not yet slept off does not stir for the Knight, until the Hit wakes it.
		s.GoblinSleep[0] = 10;
		RunTicks(sim, 1);
		Arrive(sim, 11, 10, Knight);

		RunTicks(sim, 1);

		Assert.Equal(6, s.GoblinHealth[0]);
		Assert.Equal(GoblinTask.Fleeing, TaskOf(s, 0));
	}

	[Theory]
	[InlineData(GoblinTask.Carrying)]
	[InlineData(GoblinTask.MakingOff)]
	public void A_Hit_makes_a_loaded_Grunt_flee_without_putting_its_unit_down(GoblinTask loaded)
	{
		var sim = Field((10, 10));
		var s = sim.State;
		if (loaded == GoblinTask.Carrying)
			GoblinTasks.FinishPickUp(s, 0, Material.Grub);
		else
		{
			sim.Apply(new PaintPile(0, 10, 10, 10, 10));
			s.AddItems(At(s, 10, 10), Material.Grub, 2);
			GoblinTasks.BeginTheft(s, 0, At(s, 10, 10), Material.Grub, At(s, 14, 10), dropTile: -1, atSource: true);
			GoblinTasks.FinishPilfer(s, 0);
		}
		Arrive(sim, 11, 10, Knight);
		// The Hit lands before the goblin's own turn can see the Knight, as when a Hero comes up Stairs beside it.
		new JobSystem(new GridPathfinder()).Hit(s, 0, Knight, []);

		Assert.Equal(GoblinTask.Fleeing, TaskOf(s, 0));
		Assert.Equal(Material.Grub, (Material)s.GoblinCarry[0]);
		Assert.Null(GoblinTasks.FindViolation(s));
		if (loaded == GoblinTask.MakingOff)
			Assert.Equal(ChaosRules.CooldownTicks, s.GoblinActCooldown[0]);
	}

	[Fact]
	public void A_Grunt_at_Sleep_0_Collapses_rather_than_flee()
	{
		var sim = Threatened(14, 10);
		sim.State.GoblinSleep[0] = 0;

		RunTicks(sim, 1);

		Assert.Equal(GoblinTask.Sleeping, TaskOf(sim.State, 0));
	}

	[Fact]
	public void A_sleeper_stirs_for_a_Hero_only_once_its_Sleep_is_no_longer_a_Craving()
	{
		var sim = Field((10, 10));
		var s = sim.State;
		s.GoblinSleep[0] = NeedRules.CravingThreshold - 1;
		RunTicks(sim, 1);
		Assert.Equal(GoblinTask.Sleeping, TaskOf(s, 0));
		s.GoblinSleep[0] = NeedRules.CravingThreshold - 1;
		Arrive(sim, 14, 10, Cleric);

		RunTicks(sim, 1);
		Assert.Equal(GoblinTask.Sleeping, TaskOf(s, 0));
		s.GoblinSleep[0] = NeedRules.CravingThreshold;
		RunTicks(sim, 1);

		Assert.Equal(GoblinTask.Fleeing, TaskOf(s, 0));
	}

	[Fact]
	public void A_fleeing_Grunt_leaves_its_Cravings_and_its_Chaos_for_later()
	{
		var sim = Threatened(14, 10);
		var s = sim.State;
		s.GoblinGrub[0] = 10;
		s.GoblinChaos[0] = 90;
		s.AddItems(At(s, 9, 10), Material.Grub, 1);
		sim.RecheckReachability();

		RunTicks(sim, 2);

		Assert.Equal(GoblinTask.Fleeing, TaskOf(s, 0));
		Assert.Empty(sim.DrainEvents().OfType<ShirkStarted>());
	}

	[Fact]
	public void A_fleeing_Grunt_is_no_target_for_a_fight()
	{
		// Goblin 1, 6 tiles from the Cleric and so not running, is after goblin 0, which is 5.
		var sim = Field((10, 10), (9, 10));
		var s = sim.State;
		Arrive(sim, 15, 10, Cleric);
		GoblinTasks.BeginPursuit(s, 1, 0, dropTile: -1);

		RunTicks(sim, 1);

		Assert.Equal(GoblinTask.Fleeing, TaskOf(s, 0));
		Assert.Equal(GoblinTask.Idle, TaskOf(s, 1));
	}

	// ---- Saves and replay

	// The starting warren while the Party is among it: at least one Grunt is running.
	static Simulation MidFlight()
	{
		var sim = Simulation.NewWorld(seed: 7);
		sim.Apply(new Designate(DesignationKind.DigStairs, 0, 14, 14, 15, 14));
		sim.Apply(new SummonHeroes());
		for (var tick = 0; tick < 600 && !sim.State.GoblinTask.Contains((byte)GoblinTask.Fleeing); tick++)
			RunTicks(sim, 1);
		RunTicks(sim, 2);
		Assert.Contains((byte)GoblinTask.Fleeing, sim.State.GoblinTask);
		return sim;
	}

	[Fact]
	public void A_save_taken_mid_flight_carries_on_exactly()
	{
		var sim = MidFlight();

		var restored = SimJson.Deserialize(SimJson.Serialize(sim));

		Assert.Equal(SimJson.Serialize(sim), SimJson.Serialize(restored));
		sim.DrainEvents();
		for (var tick = 0; tick < 600; tick++)
		{
			RunTicks(sim, 1);
			RunTicks(restored, 1);
			Assert.Equal(sim.DrainEvents(), restored.DrainEvents());
		}
		Assert.Equal(SimJson.Serialize(sim), SimJson.Serialize(restored));
	}

	[Fact]
	public void The_same_Commands_at_the_same_ticks_replay_a_flight_exactly()
	{
		string Run()
		{
			var sim = Simulation.NewWorld(seed: 7);
			(long Tick, Command Command)[] log =
			[
				(0, new Designate(DesignationKind.DigStairs, 0, 14, 14, 15, 14)),
				(30, new PaintPile(0, 10, 10, 11, 11)),
				(100, new SummonHeroes()),
			];
			var next = 0;
			while (sim.State.Tick < 1200)
			{
				while (next < log.Length && log[next].Tick == sim.State.Tick)
					sim.Apply(log[next++].Command);
				RunTicks(sim, 1);
			}
			return SimJson.Serialize(sim);
		}

		Assert.Equal(Run(), Run());
	}

	[Theory]
	[InlineData("a Hit waited past its length")]
	[InlineData("a Brute that is cornered")]
	[InlineData("a cornered goblin part way through a step")]
	public void A_save_no_flight_could_have_written_is_rejected(string fault)
	{
		var sim = DeadEnd();
		var s = sim.State;
		RunTicks(sim, 1);
		SimJson.Deserialize(SimJson.Serialize(sim));
		switch (fault)
		{
			case "a Hit waited past its length": s.GoblinHitTicks[0] = HealthRules.HitTicks + 1; break;
			case "a Brute that is cornered": s.GoblinRole[0] = (byte)Role.Brute; break;
			default: s.GoblinStepTicks[0] = 1; break;
		}

		Assert.Throws<JsonException>(() => SimJson.Deserialize(SimJson.Serialize(sim)));
	}
}
