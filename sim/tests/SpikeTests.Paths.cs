using System.Text.Json;
using System.Text.Json.Nodes;
using Goblins.Sim;
using Xunit;
using static Goblins.Sim.Tests.SimTestHelpers;

namespace Goblins.Sim.Tests;

public partial class SpikeTests
{
	static readonly GridPathfinder Finder = new();

	static List<int> PathTo(SimState s, int from, int to, SpikeRouting spikes = SpikeRouting.AvoidIfPossible)
	{
		var path = new List<int>();
		Assert.True(Finder.TryFindPath(s, from, [to], path, out _, spikes));
		return path;
	}

	// ---- walking round

	[Fact]
	public void A_path_goes_round_an_armed_Spike_when_it_can_and_straight_over_it_for_a_Hero()
	{
		var sim = OneGoblin();
		var s = sim.State;
		Arm(sim, 10, 10);

		var goblin = PathTo(s, At(s, 8, 10), At(s, 12, 10));
		var hero = PathTo(s, At(s, 8, 10), At(s, 12, 10), SpikeRouting.Straight);

		Assert.Equal(6, goblin.Count);
		Assert.DoesNotContain(At(s, 10, 10), goblin);
		Assert.Equal(4, hero.Count);
		Assert.Contains(At(s, 10, 10), hero);
	}

	[Theory]
	[InlineData(SpikeState.Marked)]
	[InlineData(SpikeState.Spent)]
	public void Only_an_armed_Spike_is_walked_round(SpikeState state)
	{
		var sim = OneGoblin();
		var s = sim.State;
		s.Spikes[At(s, 10, 10)] = (byte)state;

		Assert.Equal(4, PathTo(s, At(s, 8, 10), At(s, 12, 10)).Count);
	}

	[Fact]
	public void With_no_other_way_the_path_goes_over_as_few_armed_Spikes_as_it_can()
	{
		var sim = OneGoblin();
		var s = sim.State;
		Corridor(sim, 10);
		Arm(sim, 10, 10);
		// A second one that can be walked round: open the corridor either side of it.
		s.TileKinds[At(s, 13, 9)] = s.TileKinds[At(s, 14, 9)] = s.TileKinds[At(s, 15, 9)] = (byte)TileKind.Floor;
		Arm(sim, 14, 10);

		var path = PathTo(s, At(s, 8, 10), At(s, 16, 10));

		Assert.Contains(At(s, 10, 10), path);
		Assert.DoesNotContain(At(s, 14, 10), path);
		Assert.Equal(10, path.Count);
		Assert.False(Finder.TryFindPath(s, At(s, 8, 10), [At(s, 16, 10)], new List<int>(), out _, SpikeRouting.NeverCross));
	}

	[Fact]
	public void A_goal_reached_safely_beats_a_nearer_one_behind_a_Spike_and_a_goal_on_a_Spike_is_still_reached()
	{
		var sim = OneGoblin();
		var s = sim.State;
		Corridor(sim, 10);
		Arm(sim, 9, 10);

		var found = Finder.TryFindPath(s, At(s, 10, 10), [At(s, 8, 10), At(s, 20, 10)], new List<int>(), out var goal);
		Assert.True(found);
		Assert.Equal(1, goal);

		Assert.Equal([At(s, 9, 10)], PathTo(s, At(s, 10, 10), At(s, 9, 10)));
		Assert.Empty(PathTo(s, At(s, 9, 10), At(s, 9, 10)));
	}

	[Fact]
	public void A_goblin_walks_the_long_way_round_and_the_Spike_stays_armed()
	{
		var sim = OneGoblin(5, 10);
		var s = sim.State;
		s.AddItems(At(s, 15, 10), Material.Grub, 1);
		s.GoblinGrub[0] = 10;
		Arm(sim, 10, 10);
		sim.RecheckReachability();

		RunTicks(sim, 80);

		Assert.Equal((15, 10), (s.GoblinX[0], s.GoblinY[0]));
		Assert.Equal(SpikeState.Armed, s.SpikeAt(At(s, 10, 10)));
		Assert.Equal(HealthRules.GruntHealth, s.GoblinHealth[0]);
	}

	[Fact]
	public void A_Spike_never_makes_a_Job_unreachable()
	{
		var sim = OneGoblin(5, 10);
		var s = sim.State;
		Corridor(sim, 10);
		Arm(sim, 10, 10);
		s.TileKinds[At(s, 15, 10)] = (byte)TileKind.Solid;

		sim.Apply(new Designate(DesignationKind.Dig, 0, 15, 10, 15, 10));

		Assert.True(s.IsReachable(At(s, 15, 10)));
	}

	[Fact]
	public void An_idle_goblin_never_wanders_over_an_armed_Spike()
	{
		var sim = OneGoblin(9, 10);
		var s = sim.State;
		Corridor(sim, 10);
		Arm(sim, 10, 10);
		Arm(sim, 7, 10);

		for (var i = 0; i < 3000; i++)
		{
			RunTicks(sim, 1);
			(s.GoblinGrub[0], s.GoblinGrog[0], s.GoblinSleep[0]) = (100, 100, 100);
			Assert.InRange(s.GoblinX[0], 8, 9);
		}
		Assert.Equal(SpikeState.Armed, s.SpikeAt(At(s, 10, 10)));
	}

	[Fact]
	public void A_tired_goblin_takes_the_floor_rather_than_cross_a_Spike_to_a_Heap()
	{
		var sim = OneGoblin(5, 10);
		var s = sim.State;
		Corridor(sim, 10);
		sim.Apply(new PaintRoom(RoomKind.SleepingHeap, 0, 15, 10, 15, 10));
		Arm(sim, 10, 10);
		s.GoblinSleep[0] = 10;

		RunTicks(sim, 60);

		Assert.Equal(GoblinTask.Sleeping, TaskOf(s, 0));
		Assert.Equal((5, 10), (s.GoblinX[0], s.GoblinY[0]));
		Assert.Equal(SpikeState.Armed, s.SpikeAt(At(s, 10, 10)));
	}

	[Fact]
	public void A_Hero_walks_straight_onto_a_Spike_it_could_walk_round()
	{
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		s.GoblinCount = 1;
		Array.Clear(s.TileItems);
		sim.RecheckReachability();
		sim.Apply(new SummonHeroes());
		(s.GoblinX[0], s.GoblinY[0]) = (14, 10);
		s.HeroTile[0] = At(s, 6, 10);
		Arm(sim, 10, 10);
		sim.RecheckReachability();

		RunTicks(sim, 15);

		Assert.Equal(HealthRules.KnightHealth - SpikeRules.Damage, s.HeroHealth[0]);
	}

	// ---- saves and replay

	static Simulation MidBuild()
	{
		var sim = Simulation.NewWorld(seed: 7);
		var s = sim.State;
		sim.Apply(new PaintPile(0, 10, 10, 11, 11));
		s.AddItems(At(s, 10, 10), Material.Stone, 4);
		sim.RecheckReachability();
		sim.Apply(new DesignateSpikes(0, 20, 14, 22, 14));
		for (var i = 0; i < 400 && !(s.GoblinTask.Contains((byte)GoblinTask.BringingStone)); i++)
			RunTicks(sim, 1);
		Assert.Contains((byte)GoblinTask.BringingStone, s.GoblinTask);
		s.Spikes[At(s, 2, 2)] = (byte)SpikeState.Spent;
		s.Spikes[At(s, 3, 2)] = (byte)SpikeState.Armed;
		return sim;
	}

	[Fact]
	public void A_save_taken_mid_build_keeps_the_Spikes_and_carries_on_exactly()
	{
		var sim = MidBuild();

		var restored = SimJson.Deserialize(SimJson.Serialize(sim));

		Assert.Equal(sim.State.Spikes, restored.State.Spikes);
		Assert.Equal(SimJson.Serialize(sim), SimJson.Serialize(restored));
		RunTicks(sim, 600);
		RunTicks(restored, 600);
		Assert.Equal(SimJson.Serialize(sim), SimJson.Serialize(restored));
	}

	[Fact]
	public void The_same_Commands_at_the_same_ticks_replay_a_run_with_Spikes_exactly()
	{
		string Run()
		{
			var sim = Simulation.NewWorld(seed: 7);
			(long Tick, Command Command)[] log =
			[
				(0, new PaintPile(0, 10, 10, 11, 11)),
				(0, new DesignateSpikes(0, 18, 14, 18, 18)),
				(0, new Designate(DesignationKind.DigStairs, 0, 14, 14, 15, 14)),
				(100, new Designate(DesignationKind.Dig, 1, 8, 8, 20, 20)),
				(2000, new SummonHeroes()),
				(2200, new RemoveSpikes(0, 18, 14, 18, 14)),
			];
			var next = 0;
			while (sim.State.Tick < 4000)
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
	[InlineData("short")]
	[InlineData("missing")]
	[InlineData("unknown state")]
	[InlineData("on Solid")]
	[InlineData("on a Pile")]
	[InlineData("on a Room")]
	public void A_save_with_impossible_Spikes_is_rejected(string fault)
	{
		var sim = Simulation.NewWorld(seed: 7);
		var s = sim.State;
		var tile = At(s, 3, 3);
		s.Spikes[tile] = (byte)SpikeState.Armed;
		switch (fault)
		{
			case "short": s.Spikes = new byte[10]; break;
			case "missing": s.Spikes = []; break;
			case "unknown state": s.Spikes[tile] = 4; break;
			case "on Solid": s.TileKinds[tile] = (byte)TileKind.Solid; break;
			case "on a Pile": s.Piles[tile] = 1; break;
			default: s.Rooms[tile] = (byte)RoomKind.GrubPit; break;
		}

		Assert.Throws<JsonException>(() => SimJson.Deserialize(SimJson.Serialize(sim)));
	}

	[Fact]
	public void A_save_from_before_Spikes_is_rejected()
	{
		var node = JsonNode.Parse(SimJson.Serialize(Simulation.NewWorld(seed: 1)))!.AsObject();
		node.Remove("Spikes");

		Assert.Throws<JsonException>(() => SimJson.Deserialize(node.ToJsonString()));
	}

	[Theory]
	[InlineData("no Spike")]
	[InlineData("empty hands")]
	public void A_save_with_an_impossible_builder_is_rejected(string fault)
	{
		var sim = MidBuild();
		var s = sim.State;
		var g = Array.IndexOf(s.GoblinTask, (byte)GoblinTask.BringingStone);
		if (fault == "no Spike")
			s.Spikes[s.GoblinJobTile[g]] = (byte)SpikeState.None;
		else
			s.GoblinCarry[g] = (byte)Material.None;

		Assert.Throws<JsonException>(() => SimJson.Deserialize(SimJson.Serialize(sim)));
	}
}
