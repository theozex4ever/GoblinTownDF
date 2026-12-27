using Goblins.Sim;
using Xunit;

namespace Goblins.Sim.Tests;

/// <summary>Reachability numbers a region for every group of goblins that cannot reach each other, and must not run out of numbers at 256.</summary>
public class RegionTests
{
	// Every tile is solid rock but a cell for each of `count` goblins, so no two can reach each other: z0 holds cells at the even coordinates and z1 the rest.
	static Simulation Cells(int count)
	{
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		s.GrowGoblins(count);
		s.GoblinCount = count;
		Array.Clear(s.TileItems);
		Array.Fill(s.TileKinds, (byte)TileKind.Solid);
		var cell = 0;
		for (var z = 0; z < 2 && cell < count; z++)
		for (var y = 0; y < s.Height && cell < count; y += 2)
		for (var x = 0; x < s.Width && cell < count; x += 2)
		{
			s.TileKinds[s.TileIndex(x, y, z)] = (byte)TileKind.Floor;
			(s.GoblinX[cell], s.GoblinY[cell], s.GoblinZ[cell]) = (x, y, z);
			cell++;
		}
		sim.RecheckReachability();
		return sim;
	}

	[Theory]
	[InlineData(255)]
	[InlineData(256)]
	[InlineData(300)]
	[InlineData(500)]
	public void Every_goblin_in_a_cell_of_its_own_has_a_region_of_its_own_past_255(int count)
	{
		var sim = Cells(count);
		var s = sim.State;

		var regions = Enumerable.Range(0, count).Select(g => (int)s.HaulRegion[s.TileIndex(s.GoblinX[g], s.GoblinY[g], s.GoblinZ[g])]).ToList();

		Assert.All(regions, region => Assert.NotEqual(0, region));
		Assert.Equal(count, regions.Distinct().Count());
		Assert.Equal(count, regions.Max());
	}

	[Fact]
	public void A_Pile_in_a_cell_past_the_255th_region_takes_that_regions_units_only()
	{
		var sim = Cells(300);
		var s = sim.State;
		// The last cell: its goblin holds a Pile and a unit lying beside it is not offered storage from any other cell, and the reverse.
		var last = s.TileIndex(s.GoblinX[299], s.GoblinY[299], s.GoblinZ[299]);
		sim.Apply(new PaintPile(s.GoblinZ[299], s.GoblinX[299], s.GoblinY[299], s.GoblinX[299], s.GoblinY[299]));

		Assert.True(s.HasStorageRoom(last, Material.Dirt));
		var first = s.TileIndex(s.GoblinX[0], s.GoblinY[0], s.GoblinZ[0]);
		Assert.False(s.HasStorageRoom(first, Material.Dirt));
		var second = s.TileIndex(s.GoblinX[1], s.GoblinY[1], s.GoblinZ[1]);
		Assert.False(s.HasStorageRoom(second, Material.Dirt));
	}
}
