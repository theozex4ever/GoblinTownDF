using Goblins.Sim;
using Xunit;
using static Goblins.Sim.Tests.SimTestHelpers;

namespace Goblins.Sim.Tests;

/// <summary>The Spike: designating and removing it, building and re-arming it with a Stone off a Pile, firing, and walking round it.</summary>
public partial class SpikeTests
{
	// One goblin on (10, 10) of z0, a Grunt with full meters and nothing lying about.
	static Simulation OneGoblin(int x = 10, int y = 10)
	{
		var sim = NewWorldWithOneGrunt(seed: 1);
		var s = sim.State;
		(s.GoblinX[0], s.GoblinY[0], s.GoblinZ[0]) = (x, y, 0);
		(s.GoblinGrub[0], s.GoblinGrog[0], s.GoblinSleep[0]) = (100, 100, 100);
		sim.RecheckReachability();
		return sim;
	}

	static int At(SimState s, int x, int y, int z = 0) => s.TileIndex(x, y, z);

	static void Designate(Simulation sim, int x, int y, int z = 0) => sim.Apply(new DesignateSpikes(z, x, y, x, y));

	static void Remove(Simulation sim, int x, int y, int z = 0) => sim.Apply(new RemoveSpikes(z, x, y, x, y));

	// ---- designating and removing

	[Fact]
	public void A_new_world_has_no_Spikes()
	{
		var s = Simulation.NewWorld(seed: 1).State;

		Assert.Equal(s.TileKinds.Length, s.Spikes.Length);
		Assert.All(s.Spikes, state => Assert.Equal((byte)SpikeState.None, state));
	}

	[Fact]
	public void Designating_marks_every_Floor_tile_of_the_rectangle_for_a_Spike()
	{
		var sim = OneGoblin();
		var s = sim.State;

		sim.Apply(new DesignateSpikes(0, 4, 4, 3, 3));

		foreach (var (x, y) in new[] { (3, 3), (4, 3), (3, 4), (4, 4) })
			Assert.Equal(SpikeState.Marked, s.SpikeAt(At(s, x, y)));
		Assert.Equal(SpikeState.None, s.SpikeAt(At(s, 5, 3)));
		Assert.Equal(TileKind.Floor, s.KindAt(At(s, 3, 3)));
	}

	[Fact]
	public void A_Spike_is_designated_on_bare_Floor_only()
	{
		var sim = OneGoblin();
		var s = sim.State;
		sim.Apply(new PaintPile(0, 3, 3, 3, 3));
		sim.Apply(new PaintRoom(RoomKind.SleepingHeap, 0, 4, 3, 4, 3));
		s.TileKinds[At(s, 5, 3)] = (byte)TileKind.Stairs;

		sim.Apply(new DesignateSpikes(0, 3, 3, 5, 3));
		sim.Apply(new DesignateSpikes(1, 3, 3, 3, 3));

		Assert.All(s.Spikes, state => Assert.Equal((byte)SpikeState.None, state));
	}

	[Fact]
	public void Designating_the_starting_supply_tile_marks_it_and_the_Spike_waits_for_the_supplies_to_be_hauled_off()
	{
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		var tile = At(s, 18, 16);
		Assert.True(s.LooseTotal(tile) > 0);

		Designate(sim, 18, 16);

		Assert.Equal(SpikeState.Marked, s.SpikeAt(tile));
		Assert.True(SpikeRules.IsBlockedByItems(s, tile));
	}

	[Fact]
	public void A_drag_marks_a_tile_with_one_loose_item_like_the_bare_Floor_round_it()
	{
		var sim = OneGoblin();
		var s = sim.State;
		s.AddItems(At(s, 4, 3), Material.Dirt, 1);

		sim.Apply(new DesignateSpikes(0, 3, 3, 5, 3));

		foreach (var x in new[] { 3, 4, 5 })
			Assert.Equal(SpikeState.Marked, s.SpikeAt(At(s, x, 3)));
		Assert.Equal(1, s.LooseCount(At(s, 4, 3), Material.Dirt));
	}

	[Fact]
	public void A_Spike_is_not_designated_twice_and_a_Spike_tile_takes_no_Room()
	{
		var sim = OneGoblin();
		var s = sim.State;
		Designate(sim, 3, 3);
		s.Spikes[At(s, 3, 3)] = (byte)SpikeState.Armed;

		Designate(sim, 3, 3);
		sim.Apply(new PaintPile(0, 3, 3, 3, 3));
		sim.Apply(new PaintRoom(RoomKind.GrubPit, 0, 3, 3, 3, 3));

		Assert.Equal(SpikeState.Armed, s.SpikeAt(At(s, 3, 3)));
		Assert.Equal(RoomKind.None, s.RoomAt(At(s, 3, 3)));
	}

	[Theory]
	[InlineData(SpikeState.Marked, 0)]
	[InlineData(SpikeState.Spent, 0)]
	[InlineData(SpikeState.Armed, 1)]
	public void Removing_clears_the_Spike_and_an_armed_one_leaves_its_Stone_loose(SpikeState state, int stone)
	{
		var sim = OneGoblin();
		var s = sim.State;
		var tile = At(s, 3, 3);
		s.Spikes[tile] = (byte)state;

		Remove(sim, 3, 3);

		Assert.Equal(SpikeState.None, s.SpikeAt(tile));
		Assert.Equal(stone, s.LooseCount(tile, Material.Stone));
	}

	[Fact]
	public void Rectangles_off_the_map_cover_nothing()
	{
		var sim = OneGoblin();
		var s = sim.State;

		sim.Apply(new DesignateSpikes(0, -5, -5, -1, -1));
		sim.Apply(new RemoveSpikes(0, 40, 40, 50, 50));

		Assert.All(s.Spikes, state => Assert.Equal((byte)SpikeState.None, state));
		Assert.Throws<ArgumentOutOfRangeException>(() => sim.Apply(new DesignateSpikes(3, 1, 1, 1, 1)));
	}
}
