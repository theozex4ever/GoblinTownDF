using Goblins.Sim;
using Xunit;
using static Goblins.Sim.Tests.SimTestHelpers;

namespace Goblins.Sim.Tests;

/// <summary>Loose items on an armed Spike: nobody is sent to Haul them, eat them or brew them, and they are wanted again once the Spike is gone.</summary>
public partial class SpikeTests
{
	// A goblin at (10, 10) in a corridor with a Pile at (6, 10) and an armed Spike at (14, 10) with one unit lying on it.
	static Simulation ItemOnArmedSpike(Material material)
	{
		var sim = OneGoblin();
		var s = sim.State;
		Corridor(sim, 10);
		sim.Apply(new PaintPile(0, 6, 10, 6, 10));
		s.AddItems(At(s, 14, 10), material, 1);
		Arm(sim, 14, 10);
		sim.RecheckReachability();
		return sim;
	}

	[Fact]
	public void No_Haul_is_offered_for_an_item_on_an_armed_Spike_and_nobody_is_hurt_or_busy_about_it()
	{
		var sim = ItemOnArmedSpike(Material.Dirt);
		var s = sim.State;
		var tile = At(s, 14, 10);

		Assert.False(s.IsHaulReachable(tile));
		Assert.False(s.IsHaulReachable(tile, Material.Dirt));
		RunTicks(sim, 400);

		Assert.Equal(HealthRules.GruntHealth, s.GoblinHealth[0]);
		Assert.Equal(SpikeState.Armed, s.SpikeAt(tile));
		Assert.Equal(1, s.LooseCount(tile, Material.Dirt));
		Assert.Equal(-1, s.GoblinJobTile[0]);
		Assert.NotEqual(tile, At(s, s.GoblinX[0], s.GoblinY[0]));
	}

	[Fact]
	public void A_hauler_already_on_its_way_is_freed_when_the_Spike_is_armed_under_the_item()
	{
		var sim = OneGoblin();
		var s = sim.State;
		Corridor(sim, 10);
		sim.Apply(new PaintPile(0, 6, 10, 6, 10));
		var tile = At(s, 18, 10);
		s.AddItems(tile, Material.Dirt, 1);
		sim.RecheckReachability();
		RunUntil(sim, 0, GoblinTask.Fetching);

		Arm(sim, 18, 10);
		RunTicks(sim, 400);

		Assert.Equal(HealthRules.GruntHealth, s.GoblinHealth[0]);
		Assert.Equal(1, s.LooseCount(tile, Material.Dirt));
		Assert.Equal(GoblinTask.Idle, TaskOf(s, 0));
	}

	[Theory]
	[InlineData(SpikeState.Spent)]
	[InlineData(SpikeState.None)]
	public void The_item_is_hauled_again_once_the_Spike_is_spent_or_removed(SpikeState then)
	{
		var sim = ItemOnArmedSpike(Material.Dirt);
		var s = sim.State;
		var tile = At(s, 14, 10);
		RunTicks(sim, 100);
		Assert.Equal(1, s.LooseCount(tile, Material.Dirt));

		if (then == SpikeState.None)
			Remove(sim, 14, 10);
		else
			Assert.True(SpikeRules.Spring(s, tile));
		RunTicks(sim, 300);

		Assert.Equal(HealthRules.GruntHealth, s.GoblinHealth[0]);
		Assert.Equal(0, s.LooseCount(tile, Material.Dirt));
		Assert.Equal(1, s.ItemCount(At(s, 6, 10), Material.Dirt));
	}

	[Theory]
	[InlineData(Material.Grub)]
	[InlineData(Material.Grog)]
	public void A_Craving_does_not_send_a_goblin_onto_an_armed_Spike_for_a_unit_lying_on_it(Material supply)
	{
		var sim = ItemOnArmedSpike(supply);
		var s = sim.State;
		(supply == Material.Grub ? s.GoblinGrub : s.GoblinGrog)[0] = 10;

		RunTicks(sim, 400);

		Assert.False(s.IsDead(0));
		Assert.Equal(HealthRules.GruntHealth, s.GoblinHealth[0]);
		Assert.Equal(SpikeState.Armed, s.SpikeAt(At(s, 14, 10)));
		Assert.Equal(1, s.ItemCount(At(s, 14, 10), supply));
		Assert.False(GoblinTasks.IsSatisfyingTask(TaskOf(s, 0)));
	}

	[Theory]
	[InlineData(Material.Grub)]
	[InlineData(Material.Grog)]
	public void A_Craving_goes_for_the_unit_elsewhere_and_for_the_one_on_the_Spike_once_it_is_removed(Material supply)
	{
		var sim = ItemOnArmedSpike(supply);
		var s = sim.State;
		var meter = supply == Material.Grub ? s.GoblinGrub : s.GoblinGrog;
		var elsewhere = At(s, 3, 10);
		s.AddItems(elsewhere, supply, 1);
		sim.RecheckReachability();
		meter[0] = 10;

		RunTicks(sim, 200);
		Assert.Equal(0, s.ItemCount(elsewhere, supply));
		Assert.Equal(1, s.ItemCount(At(s, 14, 10), supply));
		Assert.False(s.IsDead(0));

		meter[0] = 10;
		Remove(sim, 14, 10);
		RunTicks(sim, 200);
		Assert.Equal(0, s.ItemCount(At(s, 14, 10), supply));
		Assert.False(s.IsDead(0));
	}

	[Fact]
	public void A_goblin_standing_on_the_Spike_it_has_just_set_may_still_eat_what_lies_there()
	{
		var sim = ItemOnArmedSpike(Material.Grub);
		var s = sim.State;
		(s.GoblinX[0], s.GoblinY[0]) = (14, 10);
		s.GoblinGrub[0] = 10;
		sim.RecheckReachability();

		RunTicks(sim, 60);

		Assert.False(s.IsDead(0));
		Assert.Equal(0, s.ItemCount(At(s, 14, 10), Material.Grub));
		Assert.Equal(SpikeState.Armed, s.SpikeAt(At(s, 14, 10)));
	}

	[Fact]
	public void Fungus_on_an_armed_Spike_is_not_fetched_for_brewing()
	{
		var sim = ItemOnArmedSpike(Material.Fungus);
		var s = sim.State;
		sim.Apply(new PaintRoom(RoomKind.Brewery, 0, 8, 10, 8, 10));

		RunTicks(sim, 400);

		Assert.False(s.IsDead(0));
		Assert.Equal(1, s.LooseCount(At(s, 14, 10), Material.Fungus));
		Assert.Equal(-1, s.GoblinJobTile[0]);
	}
}
