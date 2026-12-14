using Goblins.Sim;
using Xunit;
using static Goblins.Sim.Tests.SimTestHelpers;

namespace Goblins.Sim.Tests;

public partial class SpikeTests
{
	static void StonePile(Simulation sim, int x, int y, int stone = 2)
	{
		var s = sim.State;
		sim.Apply(new PaintPile(0, x, y, x, y));
		s.AddItems(At(s, x, y), Material.Stone, stone);
		sim.RecheckReachability();
	}

	static GoblinTask TaskOf(SimState s, int g) => (GoblinTask)s.GoblinTask[g];

	/// <summary>Runs until the tile's Spike is in <paramref name="state"/>, and fails after <paramref name="ticks"/> ticks without.</summary>
	static void RunUntil(Simulation sim, int tile, SpikeState state, int ticks = 300)
	{
		for (var i = 0; i < ticks && sim.State.SpikeAt(tile) != state; i++)
			RunTicks(sim, 1);
		Assert.Equal(state, sim.State.SpikeAt(tile));
	}

	static void RunUntil(Simulation sim, int goblin, GoblinTask task, int ticks = 300)
	{
		for (var i = 0; i < ticks && TaskOf(sim.State, goblin) != task; i++)
			RunTicks(sim, 1);
		Assert.Equal(task, TaskOf(sim.State, goblin));
	}

	// ---- building and re-arming

	[Theory]
	[InlineData(SpikeState.Marked)]
	[InlineData(SpikeState.Spent)]
	public void A_goblin_takes_one_Stone_off_a_Pile_and_sets_it_on_the_tile(SpikeState from)
	{
		var sim = OneGoblin();
		var s = sim.State;
		StonePile(sim, 8, 10);
		var spike = At(s, 13, 10);
		s.Spikes[spike] = (byte)from;

		RunUntil(sim, spike, SpikeState.Armed);

		Assert.Equal(1, s.ItemCount(At(s, 8, 10), Material.Stone));
		Assert.Equal((13, 10), (s.GoblinX[0], s.GoblinY[0]));
		Assert.Equal((byte)Material.None, s.GoblinCarry[0]);
		Assert.Equal(GoblinTask.Idle, TaskOf(s, 0));
		// Standing on the Spike it has just set does not spring it.
		Assert.Equal(HealthRules.GruntHealth, s.GoblinHealth[0]);
	}

	[Fact]
	public void The_Job_is_a_walk_to_the_Pile_five_ticks_taking_a_walk_back_and_the_setting()
	{
		var sim = OneGoblin();
		var s = sim.State;
		StonePile(sim, 12, 10);
		Designate(sim, 8, 10);

		var seen = new List<GoblinTask>();
		var ticks = new Dictionary<GoblinTask, int>();
		for (var i = 0; i < 120 && s.SpikeAt(At(s, 8, 10)) != SpikeState.Armed; i++)
		{
			RunTicks(sim, 1);
			var task = TaskOf(s, 0);
			if (seen.Count == 0 || seen[^1] != task)
				seen.Add(task);
			ticks[task] = ticks.GetValueOrDefault(task) + 1;
		}

		Assert.Equal([GoblinTask.ToStone, GoblinTask.TakingStone, GoblinTask.BringingStone, GoblinTask.SettingSpike, GoblinTask.Idle], seen);
		Assert.Equal(GoblinTasks.HaulActionTicks, ticks[GoblinTask.TakingStone]);
		Assert.Equal(SpikeRules.SetTicks, ticks[GoblinTask.SettingSpike]);
	}

	[Fact]
	public void Without_Stone_on_a_Pile_the_Job_waits()
	{
		var sim = OneGoblin();
		var s = sim.State;
		var spike = At(s, 13, 10);
		Designate(sim, 13, 10);

		RunTicks(sim, 200);
		Assert.Equal(SpikeState.Marked, s.SpikeAt(spike));
		Assert.True(SpikeRules.IsWaitingForStone(s, spike));
		Assert.Equal(-1, s.GoblinJobTile[0]);

		// Loose Stone is not yet a Pile's: it is hauled first, then taken.
		s.AddItems(At(s, 9, 10), Material.Stone, 1);
		sim.Apply(new PaintPile(0, 7, 10, 7, 10));
		Assert.True(SpikeRules.IsWaitingForStone(s, spike));

		RunUntil(sim, spike, SpikeState.Armed);
		Assert.Equal(0, s.ItemCount(At(s, 7, 10), Material.Stone));
	}

	[Fact]
	public void Stone_on_a_Pile_the_goblin_cannot_reach_leaves_the_Job_waiting()
	{
		var sim = OneGoblin();
		var s = sim.State;
		s.TileKinds[At(s, 20, 20, 1)] = (byte)TileKind.Floor;
		s.Piles[At(s, 20, 20, 1)] = 1;
		s.AddItems(At(s, 20, 20, 1), Material.Stone, 3);
		Designate(sim, 13, 10);
		sim.RecheckReachability();

		RunTicks(sim, 100);

		Assert.Equal(SpikeState.Marked, s.SpikeAt(At(s, 13, 10)));
		Assert.True(SpikeRules.IsWaitingForStone(s, At(s, 13, 10)));
		Assert.Equal(-1, s.GoblinJobTile[0]);
	}

	[Fact]
	public void One_goblin_claims_a_Spike_and_one_Stone_sends_only_one_goblin()
	{
		var sim = NewWorldWithFiveGrunts(seed: 1);
		var s = sim.State;
		StonePile(sim, 10, 10, stone: 1);
		Designate(sim, 20, 10);
		Designate(sim, 20, 20);

		for (var i = 0; i < 150; i++)
		{
			RunTicks(sim, 1);
			Assert.True(Enumerable.Range(0, s.GoblinCount).Count(g => GoblinTasks.IsSpikeTask(TaskOf(s, g))) <= 1);
		}

		Assert.Single([At(s, 20, 10), At(s, 20, 20)], tile => s.SpikeAt(tile) == SpikeState.Armed);
	}

	[Theory]
	[InlineData(GoblinTask.ToStone)]
	[InlineData(GoblinTask.TakingStone)]
	[InlineData(GoblinTask.BringingStone)]
	[InlineData(GoblinTask.SettingSpike)]
	public void Removing_the_Spike_frees_its_builder_and_no_Stone_is_lost(GoblinTask at)
	{
		var sim = OneGoblin();
		var s = sim.State;
		StonePile(sim, 13, 10);
		Designate(sim, 7, 10);
		RunUntil(sim, 0, at);

		Remove(sim, 7, 10);
		RunTicks(sim, 100);

		Assert.Equal(SpikeState.None, s.SpikeAt(At(s, 7, 10)));
		Assert.False(GoblinTasks.IsSpikeTask(TaskOf(s, 0)));
		Assert.Equal(2, s.ItemCount(At(s, 13, 10), Material.Stone));
	}

	[Fact]
	public void A_Craving_puts_the_Stone_down_and_the_Spike_still_wants_one()
	{
		var sim = OneGoblin();
		var s = sim.State;
		StonePile(sim, 13, 10, stone: 1);
		s.AddItems(At(s, 10, 14), Material.Grub, 1);
		Designate(sim, 7, 10);
		RunUntil(sim, 0, GoblinTask.BringingStone);

		s.GoblinGrub[0] = 10;
		RunTicks(sim, 1);
		Assert.Equal((byte)Material.None, s.GoblinCarry[0]);

		RunUntil(sim, At(s, 7, 10), SpikeState.Armed, ticks: 600);
	}

	[Fact]
	public void A_Pile_cleared_under_a_goblin_taking_its_Stone_frees_it()
	{
		var sim = OneGoblin();
		var s = sim.State;
		StonePile(sim, 13, 10);
		Designate(sim, 7, 10);
		RunUntil(sim, 0, GoblinTask.TakingStone);

		sim.Apply(new RemovePile(0, 13, 10, 13, 10));

		Assert.Equal(GoblinTask.Idle, TaskOf(s, 0));
		RunTicks(sim, 1);
	}

	[Fact]
	public void Digging_stairs_through_a_Spike_takes_it_out_and_leaves_its_Stone()
	{
		var sim = OneGoblin();
		var s = sim.State;
		var tile = At(s, 11, 10);
		s.Spikes[tile] = (byte)SpikeState.Armed;

		sim.Apply(new Designate(DesignationKind.DigStairs, 0, 11, 10, 11, 10));
		for (var i = 0; i < 200 && s.KindAt(tile) != TileKind.Stairs; i++)
			RunTicks(sim, 1);

		Assert.Equal(TileKind.Stairs, s.KindAt(tile));
		Assert.Equal(SpikeState.None, s.SpikeAt(tile));
		Assert.Equal(1, s.LooseCount(tile, Material.Stone));
	}
}
