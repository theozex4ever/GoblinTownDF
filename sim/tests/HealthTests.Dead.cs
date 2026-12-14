using Goblins.Sim;
using Xunit;
using static Goblins.Sim.Tests.SimTestHelpers;

namespace Goblins.Sim.Tests;

public partial class HealthTests
{
	// ---- The dead are skipped by every system

	[Fact]
	public void A_dead_goblins_Needs_and_Chaos_stand_still()
	{
		var sim = Field((10, 10), (20, 10));
		var s = sim.State;
		(s.GoblinGrub[0], s.GoblinGrog[0], s.GoblinSleep[0]) = (5, 5, 5);
		s.GoblinChaos[0] = 40;
		s.GoblinActCooldown[0] = 200;
		Kill(sim, 0);

		RunTicks(sim, 500);

		Assert.Equal((5, 5, 5), (s.GoblinGrub[0], s.GoblinGrog[0], s.GoblinSleep[0]));
		Assert.Equal(40, s.GoblinChaos[0]);
		Assert.Equal(200, s.GoblinActCooldown[0]);
		Assert.True(s.GoblinGrub[1] < 100);
	}

	[Fact]
	public void A_dead_goblin_never_moves_takes_a_Job_or_draws_from_the_RNG()
	{
		var sim = Field((10, 10));
		var s = sim.State;
		Kill(sim, 0);
		sim.Apply(new Designate(DesignationKind.DigStairs, 0, 11, 10, 11, 10));
		s.AddItems(At(s, 10, 10), Material.Grub, 1);
		s.GoblinGrub[0] = 0;
		sim.RecheckReachability();
		var rng = s.Rng.State;

		RunTicks(sim, 300);

		Assert.Equal((10, 10, 0), (s.GoblinX[0], s.GoblinY[0], s.GoblinZ[0]));
		Assert.Equal(GoblinTask.Idle, TaskOf(s, 0));
		Assert.Equal(rng, s.Rng.State);
		Assert.Equal(1, s.LooseCount(At(s, 10, 10), Material.Grub));
		Assert.False(ChaosSystem.CanActOut(s, 0));
	}

	[Fact]
	public void No_one_picks_a_fight_with_the_dead()
	{
		var sim = Field((10, 10), (11, 10));
		var s = sim.State;
		Kill(sim, 1);
		s.GoblinChaos[0] = ChaosRules.ActingOutThreshold;
		var rng = s.Rng.State;

		RunTicks(sim, 1);

		// With no one to fight, shirking is the only act and nothing is drawn.
		Assert.Equal(GoblinTask.Shirking, TaskOf(s, 0));
		Assert.Equal(rng, s.Rng.State);
	}

	[Fact]
	public void A_dead_goblin_cannot_be_made_a_fight_target()
	{
		var sim = Field((10, 10), (11, 10));
		Kill(sim, 1);

		Assert.Throws<ArgumentOutOfRangeException>(() => GoblinTasks.BeginPursuit(sim.State, 0, 1, dropTile: -1));
	}

	// Goblin 1 walled in on the far side of the map, with a Designation and a loose unit only it can reach.
	static Simulation WalledIn()
	{
		var sim = Field((10, 10), (25, 25));
		var s = sim.State;
		foreach (var tile in Enumerable.Range(0, s.Width))
			s.TileKinds[At(s, tile, 20)] = (byte)TileKind.Solid;
		sim.Apply(new Designate(DesignationKind.DigStairs, 0, 28, 28, 28, 28));
		sim.Apply(new PaintPile(0, 22, 22, 22, 22));
		s.AddItems(At(s, 27, 27), Material.Dirt, 1);
		sim.RecheckReachability();
		return sim;
	}

	[Fact]
	public void What_only_the_dead_could_reach_is_out_of_reach_the_moment_it_dies()
	{
		var sim = WalledIn();
		var s = sim.State;
		Assert.True(s.IsReachable(At(s, 28, 28)));
		Assert.True(s.IsHaulReachable(At(s, 27, 27)));

		Kill(sim, 1);

		Assert.False(s.IsReachable(At(s, 28, 28)));
		Assert.False(s.IsHaulReachable(At(s, 27, 27)));
		Assert.Equal(0, s.HaulRegion[At(s, 25, 25)]);
		sim.RecheckReachability();
		Assert.False(s.IsReachable(At(s, 28, 28)));
	}

	[Fact]
	public void The_dead_leave_their_bed_to_the_living()
	{
		var sim = Field((10, 10), (14, 10));
		var s = sim.State;
		sim.Apply(new PaintRoom(RoomKind.SleepingHeap, 0, 10, 10, 10, 10));
		s.GoblinSleep[0] = 1;
		RunTicks(sim, 1);
		Assert.Equal(GoblinTask.Sleeping, TaskOf(s, 0));
		Kill(sim, 0);
		s.GoblinSleep[1] = 1;

		RunTicks(sim, 20);

		Assert.Equal((10, 10), (s.GoblinX[1], s.GoblinY[1]));
		Assert.Equal(GoblinTask.Sleeping, TaskOf(s, 1));
	}
}
