using System.Text.Json;
using System.Text.Json.Nodes;
using Goblins.Sim;
using Xunit;
using static Goblins.Sim.Tests.SimTestHelpers;

namespace Goblins.Sim.Tests;

public partial class CombatTests
{
	// ---- Brutes fight back

	// As Field, but every goblin is a Brute in full Health.
	static Simulation Brutes(params (int X, int Y)[] at)
	{
		var sim = Field(at);
		var s = sim.State;
		for (var g = 0; g < at.Length; g++)
			(s.GoblinRole[g], s.GoblinHealth[g]) = ((byte)Role.Brute, HealthRules.BruteHealth);
		return sim;
	}

	// Summons the Party with the given Heroes on their feet, each on its own tile of z0.
	static void ArriveAt(Simulation sim, params (int Hero, int X, int Y)[] heroes)
	{
		var s = sim.State;
		sim.Apply(new SummonHeroes());
		for (var h = 0; h < s.HeroCount; h++)
		{
			var placed = heroes.Where(p => p.Hero == h).ToList();
			if (placed.Count == 0)
				HeroSystem.Damage(s, h, 100);
			else
				s.HeroTile[h] = At(s, placed[0].X, placed[0].Y);
		}
	}

	[Fact]
	public void A_Brute_beside_a_Hero_hits_it_for_3_at_once_and_again_every_10_ticks()
	{
		var sim = Brutes((10, 10));
		var s = sim.State;
		Arrive(sim, 11, 10, Knight);

		RunTicks(sim, 1);
		Assert.Equal(27, s.HeroHealth[Knight]);
		RunTicks(sim, 9);
		Assert.Equal(27, s.HeroHealth[Knight]);
		RunTicks(sim, 1);
		Assert.Equal(24, s.HeroHealth[Knight]);
	}

	[Fact]
	public void A_Grunt_beside_a_Hero_does_not_hit_it()
	{
		var sim = Field((10, 10));
		Arrive(sim, 11, 10, Knight);

		RunTicks(sim, 15);

		Assert.Equal(30, sim.State.HeroHealth[Knight]);
	}

	[Fact]
	public void A_Brute_walks_to_the_Hero_at_walking_speed_and_stops_beside_it()
	{
		var sim = Brutes((10, 10));
		var s = sim.State;
		// A Cleric with no one hurt and no Knight has no one to walk after, so it stays put.
		ArriveAt(sim, (Cleric, 16, 10));

		RunTicks(sim, 1);
		Assert.Equal(GoblinTask.Attacking, TaskOf(s, 0));
		Assert.Equal(Cleric, s.GoblinHeroTarget[0]);
		RunTicks(sim, 3 * 5);

		Assert.Equal((15, 10), (s.GoblinX[0], s.GoblinY[0]));
		RunTicks(sim, 30);
		Assert.Equal((15, 10), (s.GoblinX[0], s.GoblinY[0]));
	}

	[Fact]
	public void A_Starving_Brute_walks_at_half_speed()
	{
		var sim = Brutes((10, 10));
		var s = sim.State;
		s.GoblinGrub[0] = 0;
		ArriveAt(sim, (Cleric, 16, 10));

		RunTicks(sim, 3 * 5);

		Assert.True(s.GoblinX[0] is 12 or 13, $"Walked to x {s.GoblinX[0]}.");
	}

	[Fact]
	public void A_Brute_takes_the_nearest_Hero_by_walking_distance_not_by_index()
	{
		var sim = Brutes((10, 10));
		var s = sim.State;
		ArriveAt(sim, (Rogue, 20, 10), (Cleric, 10, 14));

		RunTicks(sim, 1);

		Assert.Equal(Cleric, s.GoblinHeroTarget[0]);
	}

	[Fact]
	public void Heroes_equally_near_are_taken_lowest_index_first()
	{
		var sim = Brutes((10, 10));
		var s = sim.State;
		ArriveAt(sim, (Rogue, 14, 10), (Cleric, 6, 10));

		RunTicks(sim, 1);

		Assert.Equal(Rogue, s.GoblinHeroTarget[0]);
	}

	[Fact]
	public void A_Brute_takes_the_lowest_numbered_Hero_in_reach_and_hits_that_one()
	{
		var sim = Brutes((10, 10));
		var s = sim.State;
		// The Cleric shares the Brute's tile; the Rogue is beside it and has the lower index.
		ArriveAt(sim, (Rogue, 11, 10), (Cleric, 10, 10));

		RunTicks(sim, 1);

		Assert.Equal(Rogue, s.GoblinHeroTarget[0]);
		Assert.Equal(12, s.HeroHealth[Rogue]);
	}

	[Fact]
	public void A_Brute_retargets_when_a_nearer_Hero_appears()
	{
		var sim = Brutes((10, 10));
		var s = sim.State;
		ArriveAt(sim, (Rogue, 20, 10), (Cleric, 25, 25));
		RunTicks(sim, 1);
		Assert.Equal(Rogue, s.GoblinHeroTarget[0]);

		s.HeroTile[Cleric] = At(s, 10, 13);
		RunTicks(sim, 1);

		Assert.Equal(Cleric, s.GoblinHeroTarget[0]);
	}

	[Theory]
	[InlineData(HeroState.Downed)]
	[InlineData(HeroState.Gone)]
	public void A_Brute_retargets_when_its_Hero_goes_down_or_leaves(HeroState state)
	{
		var sim = Brutes((10, 10));
		var s = sim.State;
		ArriveAt(sim, (Rogue, 16, 10), (Cleric, 25, 25));
		RunTicks(sim, 1);
		Assert.Equal(Rogue, s.GoblinHeroTarget[0]);

		if (state == HeroState.Downed)
			HeroSystem.Damage(s, Rogue, 100);
		else
			s.HeroState[Rogue] = (byte)HeroState.Gone;
		RunTicks(sim, 1);

		Assert.Equal(Cleric, s.GoblinHeroTarget[0]);
	}

	[Fact]
	public void A_Brute_follows_a_Hero_down_the_Stairs()
	{
		var sim = Brutes((10, 10));
		var s = sim.State;
		foreach (var tile in new[] { At(s, 11, 10), At(s, 11, 10, 1), At(s, 12, 10, 1), At(s, 13, 10, 1), At(s, 14, 10, 1) })
			s.TileKinds[tile] = (byte)(tile == At(s, 11, 10) || tile == At(s, 11, 10, 1) ? TileKind.Stairs : TileKind.Floor);
		sim.RecheckReachability();
		ArriveAt(sim, (Cleric, 0, 0));
		s.HeroTile[Cleric] = At(s, 14, 10, 1);

		RunTicks(sim, 3 * 4);

		Assert.Equal((13, 10, 1), (s.GoblinX[0], s.GoblinY[0], s.GoblinZ[0]));
	}

	[Fact]
	public void A_Hit_wakes_a_sleeping_Brute_into_the_fight()
	{
		var sim = Brutes((10, 10));
		var s = sim.State;
		s.GoblinSleep[0] = 10;
		GoblinTasks.BeginSleep(s, 0, dropTile: -1, asleep: true);
		Arrive(sim, 11, 10, Knight);

		RunTicks(sim, 1);
		Assert.Equal(GoblinTask.Idle, TaskOf(s, 0));
		Assert.Equal(30, s.HeroHealth[Knight]);
		RunTicks(sim, 1);

		Assert.Equal(GoblinTask.Attacking, TaskOf(s, 0));
		Assert.Equal(27, s.HeroHealth[Knight]);
	}

	// A wall across z0 with no way round, between the Brute (west) and whatever stands east of it.
	static void Wall(Simulation sim, int x)
	{
		var s = sim.State;
		for (var y = 0; y < s.Height; y++)
			s.TileKinds[At(s, x, y)] = (byte)TileKind.Solid;
		sim.RecheckReachability();
	}

	[Fact]
	public void A_Brute_passes_over_a_Hero_it_cannot_reach_however_near()
	{
		var sim = Brutes((10, 10));
		var s = sim.State;
		Wall(sim, 12);
		ArriveAt(sim, (Rogue, 14, 10), (Cleric, 2, 2));

		RunTicks(sim, 1);

		Assert.Equal(Cleric, s.GoblinHeroTarget[0]);
	}

	[Fact]
	public void A_Brute_with_no_Hero_in_reach_keeps_to_its_Job()
	{
		var sim = Brutes((10, 10));
		var s = sim.State;
		sim.Apply(new Designate(DesignationKind.DigStairs, 0, 5, 10, 5, 10));
		RunTicks(sim, 1);
		Wall(sim, 12);
		ArriveAt(sim, (Cleric, 14, 10));

		RunTicks(sim, 100);

		Assert.Equal(TileKind.Stairs, s.KindAt(At(s, 5, 10)));
		Assert.Equal(-1, s.GoblinHeroTarget[0]);
	}

	[Fact]
	public void A_Brute_drops_its_Job_and_what_it_carries_when_a_Party_is_in()
	{
		var sim = Brutes((10, 10));
		var s = sim.State;
		s.AddItems(At(s, 10, 10), Material.Dirt, 1);
		sim.Apply(new PaintPile(0, 2, 10, 2, 10));
		RunTicks(sim, 1 + GoblinTasks.HaulActionTicks);
		Assert.Equal(GoblinTask.Carrying, TaskOf(s, 0));

		ArriveAt(sim, (Cleric, 20, 10));
		RunTicks(sim, 1);

		Assert.Equal(GoblinTask.Attacking, TaskOf(s, 0));
		Assert.Equal(Material.None, (Material)s.GoblinCarry[0]);
		Assert.Equal(1, s.LooseCount(At(s, 10, 10), Material.Dirt));
	}

	[Fact]
	public void A_Brute_leaves_a_Designation_and_its_progress_for_the_next_goblin()
	{
		var sim = Brutes((10, 10));
		var s = sim.State;
		sim.Apply(new Designate(DesignationKind.DigStairs, 0, 11, 10, 11, 10));
		s.TileKinds[At(s, 11, 10)] = (byte)TileKind.Floor;
		sim.RecheckReachability();
		RunTicks(sim, 5);
		Assert.Equal(GoblinTask.Digging, TaskOf(s, 0));
		var progress = s.DigProgress[At(s, 11, 10)];

		ArriveAt(sim, (Cleric, 20, 10));
		RunTicks(sim, 1);

		Assert.Equal(GoblinTask.Attacking, TaskOf(s, 0));
		Assert.Equal(-1, s.GoblinJobTile[0]);
		Assert.Equal(progress, s.DigProgress[At(s, 11, 10)]);
	}

	[Fact]
	public void A_Brute_with_nowhere_legal_for_its_unit_keeps_it_and_its_Task()
	{
		var sim = Brutes((10, 10));
		var s = sim.State;
		foreach (var (x, y) in new[] { (9, 10), (11, 10), (10, 9), (10, 11) })
			s.TileKinds[At(s, x, y)] = (byte)TileKind.Solid;
		// The goblin holds a unit of Dirt it has just picked up, and its own tile, the only one open, is a Pile full of Dirt.
		s.AddItems(At(s, 10, 10), Material.Dirt, 1);
		GoblinTasks.BeginFetch(s, 0, At(s, 10, 10), pickingUp: true);
		s.RemoveItems(At(s, 10, 10), Material.Dirt, 1);
		GoblinTasks.FinishPickUp(s, 0, Material.Dirt);
		sim.Apply(new PaintPile(0, 10, 10, 10, 10));
		s.AddItems(At(s, 10, 10), Material.Dirt, SimState.PileCapacity);
		sim.RecheckReachability();
		ArriveAt(sim, (Cleric, 10, 10));

		RunTicks(sim, 1);

		Assert.Equal(GoblinTask.Carrying, TaskOf(s, 0));
		Assert.Equal(20, s.HeroHealth[Cleric]);
	}

	[Theory]
	[InlineData(Need.Grub)]
	[InlineData(Need.Grog)]
	[InlineData(Need.Sleep)]
	public void A_Craving_does_not_pull_a_Brute_out_of_a_fight(Need need)
	{
		var sim = Brutes((10, 10));
		var s = sim.State;
		s.AddItems(At(s, 9, 10), Material.Grub, 2);
		s.AddItems(At(s, 9, 10), Material.Grog, 2);
		sim.RecheckReachability();
		ArriveAt(sim, (Cleric, 16, 10));
		RunTicks(sim, 1);

		s.MeterOf(need)[0] = 10;
		RunTicks(sim, 40);

		Assert.Equal(GoblinTask.Attacking, TaskOf(s, 0));
		Assert.Equal((15, 10), (s.GoblinX[0], s.GoblinY[0]));
	}

	[Fact]
	public void A_Craving_takes_a_Brute_whose_Heroes_are_out_of_reach()
	{
		var sim = Brutes((10, 10));
		var s = sim.State;
		s.AddItems(At(s, 9, 10), Material.Grub, 2);
		ArriveAt(sim, (Cleric, 16, 10));
		RunTicks(sim, 1);

		Wall(sim, 12);
		s.GoblinGrub[0] = 10;
		RunTicks(sim, 1);

		Assert.True(TaskOf(s, 0) is GoblinTask.Seeking or GoblinTask.Eating, $"The Brute is {TaskOf(s, 0)}.");
		Assert.Equal(-1, s.GoblinHeroTarget[0]);
	}

	[Theory]
	[InlineData(GoblinTask.Seeking)]
	[InlineData(GoblinTask.Eating)]
	[InlineData(GoblinTask.SeekingHeap)]
	[InlineData(GoblinTask.Shirking)]
	[InlineData(GoblinTask.Pursuing)]
	public void A_Brute_drops_a_meal_a_walk_to_bed_or_an_act_of_Chaos_for_a_Hero(GoblinTask before)
	{
		var sim = before == GoblinTask.Pursuing ? Brutes((10, 10), (4, 4)) : Brutes((10, 10));
		var s = sim.State;
		var here = At(s, 10, 10);
		switch (before)
		{
			case GoblinTask.Seeking:
				s.GoblinGrub[0] = 10;
				s.AddItems(At(s, 2, 10), Material.Grub, 1);
				GoblinTasks.BeginSeek(s, 0, dropTile: -1, eating: false);
				break;
			case GoblinTask.Eating:
				s.GoblinGrub[0] = 10;
				s.AddItems(here, Material.Grub, 1);
				GoblinTasks.BeginSeek(s, 0, dropTile: -1, eating: true);
				break;
			case GoblinTask.SeekingHeap:
				s.GoblinSleep[0] = 10;
				GoblinTasks.BeginSleep(s, 0, dropTile: -1, asleep: false);
				break;
			case GoblinTask.Shirking:
				GoblinTasks.BeginShirk(s, 0, dropTile: -1);
				break;
			default:
				GoblinTasks.BeginPursuit(s, 0, 1, dropTile: -1);
				break;
		}
		sim.RecheckReachability();
		ArriveAt(sim, (Cleric, 20, 10));

		RunTicks(sim, 1);

		Assert.Equal(GoblinTask.Attacking, TaskOf(s, 0));
	}

	[Theory]
	[InlineData(30, true)]
	[InlineData(29, false)]
	public void A_sleeping_Brute_gets_up_for_a_Hero_once_its_Sleep_is_no_Craving(int sleep, bool gets)
	{
		var sim = Brutes((10, 10));
		var s = sim.State;
		s.GoblinSleep[0] = (byte)sleep;
		GoblinTasks.BeginSleep(s, 0, dropTile: -1, asleep: true);
		ArriveAt(sim, (Cleric, 20, 10));

		RunTicks(sim, 1);

		Assert.Equal(gets ? GoblinTask.Attacking : GoblinTask.Sleeping, TaskOf(s, 0));
	}

	[Fact]
	public void A_Brute_at_Sleep_0_collapses_in_the_fight_and_is_back_once_it_has_slept_off_the_Craving()
	{
		var sim = Brutes((10, 10));
		var s = sim.State;
		ArriveAt(sim, (Cleric, 20, 10));
		RunTicks(sim, 1);

		s.GoblinSleep[0] = 0;
		RunTicks(sim, 1);
		Assert.Equal(GoblinTask.Sleeping, TaskOf(s, 0));
		Assert.Equal(-1, s.GoblinHeroTarget[0]);

		// 30 points of Sleep on bare floor, and a tick to get up.
		RunTicks(sim, 30 * NeedRules.FloorRecoveryTicks);
		Assert.Equal(GoblinTask.Attacking, TaskOf(s, 0));
	}

	[Fact]
	public void A_Brute_in_a_fight_keeps_its_Chaos_but_does_not_act_out_and_is_not_set_upon()
	{
		var sim = Brutes((10, 10), (10, 11));
		var s = sim.State;
		ArriveAt(sim, (Cleric, 20, 10));
		RunTicks(sim, 1);
		s.GoblinChaos[0] = ChaosRules.Max;
		GoblinTasks.Release(s, 1);
		s.GoblinRole[1] = (byte)Role.Grunt;
		s.GoblinHealth[1] = HealthRules.GruntHealth;
		s.GoblinChaos[1] = ChaosRules.Max;

		RunTicks(sim, 1);

		Assert.Equal(GoblinTask.Attacking, TaskOf(s, 0));
		Assert.NotEqual(GoblinTask.Pursuing, TaskOf(s, 1));
		Assert.True(s.GoblinChaos[0] >= ChaosRules.ActingOutThreshold);
	}

	[Fact]
	public void A_Hit_does_not_stop_a_Brute_that_is_attacking()
	{
		var sim = Brutes((10, 10));
		var s = sim.State;
		Arrive(sim, 11, 10, Knight);

		RunTicks(sim, 1);

		Assert.Equal(16, s.GoblinHealth[0]);
		Assert.Equal(GoblinTask.Attacking, TaskOf(s, 0));
		Assert.Equal(Knight, s.GoblinHeroTarget[0]);
	}

	// The Knight has 30 Health and takes 3 from each Brute. It hits the lower-numbered Brute, so after four rounds it is at 6 and that Brute at 4.
	// In the fifth it goes first and kills that Brute (20 = 5 × 4), and only the other one hits back, leaving 3. In the sixth the Knight
	// takes 4 off the second Brute and falls.
	[Fact]
	public void Two_Brutes_against_the_Knight_is_a_close_fight_that_the_warren_wins()
	{
		var sim = Brutes((10, 10), (12, 10));
		var s = sim.State;
		Arrive(sim, 11, 10, Knight);
		// Arrive Downs the other two to clear the field, which would cost the Knight the Nerve to see the fight through. This one is about Health.
		s.HeroNerve[Knight] = NerveRules.Max;

		RunTicks(sim, 1 + 3 * HealthRules.HitTicks);
		Assert.Equal(6, s.HeroHealth[Knight]);
		Assert.Equal(4, s.GoblinHealth[0]);
		RunTicks(sim, HealthRules.HitTicks);
		Assert.True(s.IsDead(0));
		Assert.Equal(3, s.HeroHealth[Knight]);
		RunTicks(sim, HealthRules.HitTicks);

		Assert.Equal((byte)HeroState.Downed, s.HeroState[Knight]);
		Assert.True(s.IsDead(0));
		Assert.False(s.IsDead(1));
		Assert.Equal(16, s.GoblinHealth[1]);
	}

	[Fact]
	public void Brutes_go_back_to_work_once_no_Hero_is_left_in_the_warren()
	{
		var sim = Brutes((10, 10));
		var s = sim.State;
		sim.Apply(new Designate(DesignationKind.DigStairs, 0, 5, 10, 5, 10));
		ArriveAt(sim, (Cleric, 20, 10));
		RunTicks(sim, 10);
		Assert.Equal(GoblinTask.Attacking, TaskOf(s, 0));

		HeroSystem.Damage(s, Cleric, 100);
		RunTicks(sim, 1);

		Assert.Equal(GoblinTask.Walking, TaskOf(s, 0));
		Assert.Equal(-1, s.GoblinHeroTarget[0]);
	}

	[Fact]
	public void A_Brute_takes_the_long_way_to_a_Hero_rather_than_cross_an_armed_Spike()
	{
		var sim = Brutes((10, 10));
		var s = sim.State;
		var spike = At(s, 12, 10);
		s.Spikes[spike] = (byte)SpikeState.Armed;
		ArriveAt(sim, (Cleric, 16, 10));

		RunTicks(sim, 40);

		Assert.Equal(SpikeState.Armed, s.SpikeAt(spike));
		Assert.Empty(sim.DrainEvents().OfType<GoblinSpiked>());
		Assert.True(CombatSystem.InReach(s, 0, Cleric), $"The Brute stopped at ({s.GoblinX[0]}, {s.GoblinY[0]}).");
		Assert.True(s.HeroHealth[Cleric] < HealthRules.MaxOf(HeroClass.Cleric), "The Brute never hit the Hero.");
	}

	// ---- Saves and replay

	// The starting warren mid-fight: the Party is in and a Brute has landed a Hit.
	static Simulation BruteMidFight()
	{
		var sim = Simulation.NewWorld(seed: 7);
		var s = sim.State;
		sim.Apply(new SummonHeroes());
		for (var tick = 0; tick < 600 && !s.GoblinHitTicks.Any(ticks => ticks > 0); tick++)
			RunTicks(sim, 1);
		RunTicks(sim, 2);
		Assert.Contains(s.GoblinHeroTarget, target => target >= 0);
		return sim;
	}

	[Fact]
	public void A_save_taken_while_a_Brute_fights_carries_on_exactly()
	{
		var sim = BruteMidFight();

		var restored = SimJson.Deserialize(SimJson.Serialize(sim));

		Assert.Equal(SimJson.Serialize(sim), SimJson.Serialize(restored));
		Assert.Equal(sim.State.GoblinHeroTarget, restored.State.GoblinHeroTarget);
		Assert.Equal(sim.State.GoblinHitTicks, restored.State.GoblinHitTicks);
		sim.DrainEvents();
		for (var tick = 0; tick < 400; tick++)
		{
			RunTicks(sim, 1);
			RunTicks(restored, 1);
			Assert.Equal(sim.DrainEvents(), restored.DrainEvents());
		}
		Assert.Equal(SimJson.Serialize(sim), SimJson.Serialize(restored));
	}

	[Fact]
	public void The_same_Commands_replay_a_fight_with_Brutes_exactly()
	{
		(string Save, List<SimEvent> Events, bool HeroHurt) Run()
		{
			var sim = Simulation.NewWorld(seed: 7);
			(long Tick, Command Command)[] log =
			[
				(0, new Designate(DesignationKind.DigStairs, 0, 14, 14, 15, 14)),
				(100, new SummonHeroes()),
				(300, new Designate(DesignationKind.Dig, 1, 12, 12, 18, 16)),
			];
			var next = 0;
			var events = new List<SimEvent>();
			// Watched as it goes: the Cleric may have healed every Hit by the end.
			var hurt = false;
			while (sim.State.Tick < 1200)
			{
				while (next < log.Length && log[next].Tick == sim.State.Tick)
					sim.Apply(log[next++].Command);
				RunTicks(sim, 1);
				events.AddRange(sim.DrainEvents());
				hurt |= Enumerable.Range(0, sim.State.HeroCount).Any(h => sim.State.HeroHealth[h] < HealthRules.MaxOf((HeroClass)sim.State.HeroClass[h]));
			}
			return (SimJson.Serialize(sim), events, hurt);
		}

		var first = Run();
		var second = Run();

		Assert.True(first.HeroHurt, "No Hero was hit.");
		Assert.Equal(first.Events, second.Events);
		Assert.Equal(first.Save, second.Save);
	}

	// Targets as ints, hit timers as base64 bytes. The array is edited in the save of a warren with no Party.
	[Theory]
	[InlineData("GoblinHeroTarget", 0, "0")] // an Idle goblin with a target
	[InlineData("GoblinHeroTarget", 0, "-2")]
	public void A_save_with_a_broken_target_is_rejected(string field, int goblin, string value)
	{
		var node = JsonNode.Parse(SimJson.Serialize(Simulation.NewWorld(seed: 1)))!;
		node[field]!.AsArray()[goblin] = JsonNode.Parse(value);

		Assert.Throws<JsonException>(() => SimJson.Deserialize(node.ToJsonString()));
	}

	[Theory]
	[InlineData(-1)]
	[InlineData(3)] // one past the Party
	public void A_save_with_an_attacking_Brute_and_no_such_Hero_is_rejected(int target)
	{
		var sim = Brutes((10, 10));
		ArriveAt(sim, (Cleric, 20, 10));
		RunTicks(sim, 1);
		var node = JsonNode.Parse(SimJson.Serialize(sim))!;
		node["GoblinHeroTarget"]!.AsArray()[0] = target;

		Assert.Throws<JsonException>(() => SimJson.Deserialize(node.ToJsonString()));
	}

	[Fact]
	public void A_save_with_an_attacking_Grunt_is_rejected()
	{
		var sim = Brutes((10, 10));
		var s = sim.State;
		ArriveAt(sim, (Cleric, 20, 10));
		RunTicks(sim, 1);
		s.GoblinRole[0] = (byte)Role.Grunt;
		s.GoblinHealth[0] = 10;

		Assert.Throws<JsonException>(() => SimJson.Deserialize(SimJson.Serialize(sim)));
	}

	// A goblin with a timer past the wait, and timers missing altogether.
	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void A_save_with_broken_goblin_Hit_timers_is_rejected(bool missing)
	{
		var sim = Simulation.NewWorld(seed: 1);
		sim.State.GoblinHitTicks[0] = HealthRules.HitTicks + 1;
		var node = JsonNode.Parse(SimJson.Serialize(sim))!.AsObject();
		if (missing)
			node.Remove("GoblinHitTicks");

		Assert.Throws<JsonException>(() => SimJson.Deserialize(node.ToJsonString()));
	}
}
