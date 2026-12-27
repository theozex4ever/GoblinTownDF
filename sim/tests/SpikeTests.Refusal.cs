using Goblins.Sim;
using Xunit;
using static Goblins.Sim.Tests.SimTestHelpers;

namespace Goblins.Sim.Tests;

/// <summary>Which tiles take a Spike and why the others do not, items lying on a Spike tile, and Dig stairs over one.</summary>
public partial class SpikeTests
{
	// ---- the refusal

	[Fact]
	public void Bare_Floor_is_not_refused_and_nor_is_Floor_with_loose_items()
	{
		var sim = OneGoblin();
		var s = sim.State;
		s.AddItems(At(s, 4, 3), Material.Dirt, 2);

		Assert.Equal(SpikeRefusal.None, SpikeRules.Refusal(s, At(s, 3, 3)));
		Assert.Equal(SpikeRefusal.None, SpikeRules.Refusal(s, At(s, 4, 3)));
	}

	[Fact]
	public void A_tile_that_is_not_Floor_is_refused_as_not_Floor()
	{
		var sim = OneGoblin();
		var s = sim.State;
		s.TileKinds[At(s, 3, 3)] = (byte)TileKind.Solid;
		s.TileKinds[At(s, 4, 3)] = (byte)TileKind.Stairs;
		s.TileKinds[At(s, 5, 3)] = (byte)TileKind.OpenAir;

		foreach (var x in new[] { 3, 4, 5 })
			Assert.Equal(SpikeRefusal.NotFloor, SpikeRules.Refusal(s, At(s, x, 3)));
	}

	[Theory]
	[InlineData(RoomKind.Pile)]
	[InlineData(RoomKind.GrubPit)]
	[InlineData(RoomKind.Brewery)]
	[InlineData(RoomKind.SleepingHeap)]
	public void A_tile_with_a_Room_is_refused_as_a_Room(RoomKind room)
	{
		var sim = OneGoblin();
		var s = sim.State;
		sim.Apply(new PaintRoom(room, 0, 3, 3, 3, 3));

		Assert.Equal(SpikeRefusal.Room, SpikeRules.Refusal(s, At(s, 3, 3)));
		Designate(sim, 3, 3);
		Assert.Equal(SpikeState.None, s.SpikeAt(At(s, 3, 3)));
	}

	[Fact]
	public void A_tile_designated_for_Dig_stairs_is_refused_as_designated_and_stays_unmarked()
	{
		var sim = OneGoblin();
		var s = sim.State;
		sim.Apply(new Designate(DesignationKind.DigStairs, 0, 3, 3, 3, 3));

		Assert.Equal(SpikeRefusal.Designated, SpikeRules.Refusal(s, At(s, 3, 3)));
		Designate(sim, 3, 3);
		Assert.Equal(SpikeState.None, s.SpikeAt(At(s, 3, 3)));
	}

	[Theory]
	[InlineData(SpikeState.Marked)]
	[InlineData(SpikeState.Armed)]
	[InlineData(SpikeState.Spent)]
	public void A_tile_with_a_Spike_is_refused_as_having_one(SpikeState state)
	{
		var sim = OneGoblin();
		var s = sim.State;
		s.Spikes[At(s, 3, 3)] = (byte)state;

		Assert.Equal(SpikeRefusal.Spike, SpikeRules.Refusal(s, At(s, 3, 3)));
	}

	[Fact]
	public void The_refusal_names_the_first_thing_in_the_way_in_the_order_not_Floor_Room_designated_Spike()
	{
		var sim = OneGoblin();
		var s = sim.State;
		var tile = At(s, 3, 3);
		sim.Apply(new PaintPile(0, 3, 3, 3, 3));
		s.Designations[tile] = (byte)DesignationKind.DigStairs;
		s.Spikes[tile] = (byte)SpikeState.Marked;

		Assert.Equal(SpikeRefusal.Room, SpikeRules.Refusal(s, tile));
		s.SetRoom(tile, RoomKind.None);
		Assert.Equal(SpikeRefusal.Designated, SpikeRules.Refusal(s, tile));
		s.Designations[tile] = (byte)DesignationKind.None;
		Assert.Equal(SpikeRefusal.Spike, SpikeRules.Refusal(s, tile));
		s.TileKinds[tile] = (byte)TileKind.Solid;
		Assert.Equal(SpikeRefusal.NotFloor, SpikeRules.Refusal(s, tile));
	}

	// ---- loose items on the tile

	[Fact]
	public void A_Spike_is_designated_on_a_tile_with_loose_items_and_built_once_they_are_hauled_off()
	{
		var sim = OneGoblin();
		var s = sim.State;
		StonePile(sim, 8, 10, stone: 1);
		var tile = At(s, 13, 10);
		s.AddItems(tile, Material.Dirt, 2);
		s.AddItems(tile, Material.Grub, 1);
		sim.RecheckReachability();

		Designate(sim, 13, 10);
		Assert.Equal(SpikeState.Marked, s.SpikeAt(tile));
		Assert.True(SpikeRules.IsBlockedByItems(s, tile));

		for (var i = 0; i < 900 && s.SpikeAt(tile) != SpikeState.Armed; i++)
		{
			RunTicks(sim, 1);
			if (s.LooseTotal(tile) > 0)
				Assert.DoesNotContain(Enumerable.Range(0, s.GoblinCount), g => s.GoblinJobTile[g] == tile && GoblinTasks.IsSpikeTask(TaskOf(s, g)));
		}

		Assert.Equal(SpikeState.Armed, s.SpikeAt(tile));
		Assert.Equal(0, s.LooseTotal(tile));
		Assert.Equal(2, s.ItemCount(At(s, 8, 10), Material.Dirt));
		Assert.Equal(1, s.ItemCount(At(s, 8, 10), Material.Grub));
		Assert.Equal(0, s.ItemCount(At(s, 8, 10), Material.Stone));
		Assert.Equal(HealthRules.GruntHealth, s.GoblinHealth[0]);
	}

	[Fact]
	public void Items_that_cannot_be_hauled_keep_the_Spike_waiting_and_it_is_built_when_they_go()
	{
		var sim = OneGoblin();
		var s = sim.State;
		StonePile(sim, 8, 10, stone: 1);
		// The one Pile is full of Dirt, so the Dirt on the tile has nowhere to go.
		s.AddItems(At(s, 8, 10), Material.Dirt, SimState.PileCapacity);
		var tile = At(s, 13, 10);
		s.AddItems(tile, Material.Dirt, 1);
		sim.RecheckReachability();
		Designate(sim, 13, 10);

		RunTicks(sim, 300);
		Assert.Equal(SpikeState.Marked, s.SpikeAt(tile));
		Assert.True(SpikeRules.IsBlockedByItems(s, tile));
		Assert.Equal(-1, s.GoblinJobTile[0]);

		s.RemoveItems(tile, Material.Dirt, 1);
		Assert.False(SpikeRules.IsBlockedByItems(s, tile));
		RunUntil(sim, tile, SpikeState.Armed);
	}

	[Fact]
	public void A_Spent_Spike_with_items_on_it_is_cleared_and_then_re_armed()
	{
		var sim = OneGoblin();
		var s = sim.State;
		StonePile(sim, 8, 10, stone: 1);
		var tile = At(s, 13, 10);
		s.Spikes[tile] = (byte)SpikeState.Spent;
		s.AddItems(tile, Material.Grog, 1);
		sim.RecheckReachability();

		RunUntil(sim, tile, SpikeState.Armed, ticks: 900);

		Assert.Equal(0, s.LooseTotal(tile));
		Assert.Equal(1, s.ItemCount(At(s, 8, 10), Material.Grog));
	}

	[Theory]
	[InlineData(GoblinTask.BringingStone)]
	[InlineData(GoblinTask.SettingSpike)]
	public void Items_put_down_on_the_tile_under_a_builder_send_its_Stone_back_and_the_Spike_waits_for_them_to_go(GoblinTask at)
	{
		var sim = OneGoblin();
		var s = sim.State;
		StonePile(sim, 13, 10);
		var tile = At(s, 7, 10);
		Designate(sim, 7, 10);
		RunUntil(sim, 0, at);

		s.AddItems(tile, Material.Dirt, 1);
		sim.RecheckReachability();
		for (var i = 0; i < 900 && s.SpikeAt(tile) != SpikeState.Armed; i++)
		{
			RunTicks(sim, 1);
			Assert.False(s.LooseTotal(tile) > 0 && TaskOf(s, 0) == GoblinTask.SettingSpike, "A Spike is being set on top of loose items.");
		}

		Assert.Equal(SpikeState.Armed, s.SpikeAt(tile));
		Assert.Equal(0, s.LooseTotal(tile));
		Assert.Equal(1, s.ItemCount(At(s, 13, 10), Material.Dirt));
		Assert.Equal(1, s.ItemCount(At(s, 13, 10), Material.Stone));
	}

	// ---- Dig stairs over a Spike

	[Theory]
	[InlineData(SpikeState.Marked, 0)]
	[InlineData(SpikeState.Spent, 0)]
	[InlineData(SpikeState.Armed, 1)]
	public void Designating_Dig_stairs_over_a_Spike_takes_the_Spike_out_at_once(SpikeState state, int stone)
	{
		var sim = OneGoblin();
		var s = sim.State;
		var tile = At(s, 11, 10);
		s.Spikes[tile] = (byte)state;

		sim.Apply(new Designate(DesignationKind.DigStairs, 0, 11, 10, 11, 10));

		Assert.Equal(SpikeState.None, s.SpikeAt(tile));
		Assert.Equal(DesignationKind.DigStairs, s.DesignationAt(tile));
		Assert.Equal(stone, s.LooseCount(tile, Material.Stone));
	}

	[Theory]
	[InlineData(GoblinTask.ToStone)]
	[InlineData(GoblinTask.TakingStone)]
	[InlineData(GoblinTask.BringingStone)]
	[InlineData(GoblinTask.SettingSpike)]
	public void Designating_Dig_stairs_over_a_Spike_frees_its_builder_and_no_Stone_is_lost(GoblinTask at)
	{
		var sim = OneGoblin();
		var s = sim.State;
		StonePile(sim, 13, 10);
		Designate(sim, 7, 10);
		RunUntil(sim, 0, at);

		sim.Apply(new Designate(DesignationKind.DigStairs, 0, 7, 10, 7, 10));
		RunTicks(sim, 400);

		Assert.Equal(TileKind.Stairs, s.KindAt(At(s, 7, 10)));
		Assert.Equal(SpikeState.None, s.SpikeAt(At(s, 7, 10)));
		Assert.False(GoblinTasks.IsSpikeTask(TaskOf(s, 0)));
		Assert.Equal((byte)Material.None, s.GoblinCarry[0]);
		Assert.Equal(2, s.ItemCount(At(s, 13, 10), Material.Stone) + s.ItemCount(At(s, 7, 10), Material.Stone));
	}

	// ---- damage

	[Fact]
	public void A_Grunt_at_full_Health_survives_one_Spike_with_1_Health()
	{
		var sim = ForcedThrough();
		var s = sim.State;

		var events = RunCollecting(sim, 14);
		events.AddRange(RunCollecting(sim, 1));

		Assert.Equal(10, s.GoblinX[0]);
		Assert.False(s.IsDead(0));
		Assert.Equal(1, s.GoblinHealth[0]);
		Assert.Equal(SpikeState.Spent, s.SpikeAt(At(s, 10, 10)));
		Assert.Single(events.OfType<GoblinSpiked>());
		Assert.DoesNotContain(events, e => e is GoblinDied);

		// It walks on to its Grub and eats it.
		RunTicks(sim, 80);
		Assert.False(s.IsDead(0));
		Assert.Equal(0, s.LooseCount(At(s, 15, 10), Material.Grub));
		Assert.True(s.GoblinGrub[0] > 10);
	}
}
