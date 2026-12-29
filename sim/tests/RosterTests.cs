using Goblins.Sim;
using Xunit;
using static Goblins.Sim.Tests.SimTestHelpers;

namespace Goblins.Sim.Tests;

public class RosterTests
{
	[Theory]
	[InlineData(1)]
	[InlineData(42)]
	[InlineData(999)]
	public void A_new_warren_starts_with_five_Grunts_and_two_Brutes_whatever_the_seed(int seed)
	{
		var s = Simulation.NewWorld(seed).State;

		var roles = Enumerable.Range(0, s.GoblinCount).Select(g => (Role)s.GoblinRole[g]);

		Assert.Equal([Role.Grunt, Role.Grunt, Role.Grunt, Role.Grunt, Role.Grunt, Role.Brute, Role.Brute], roles);
	}

	// Goblin 0 alone, made a Brute, fed to the brim on the open Surface at (16, 16, 0).
	static Simulation LoneBrute()
	{
		var sim = NewWorldWithOneGrunt(seed: 1);
		var s = sim.State;
		s.GoblinRole[0] = (byte)Role.Brute;
		(s.GoblinGrub[0], s.GoblinGrog[0], s.GoblinSleep[0]) = (100, 100, 100);
		return sim;
	}

	static void RunUntil(Simulation sim, Func<bool> done, string what)
	{
		for (var i = 0; i < 2000 && !done(); i++)
			RunTicks(sim, 1);
		Assert.True(done(), $"A Brute never {what}.");
	}

	[Theory]
	[InlineData(DesignationKind.Dig, 1, TileKind.Floor)]
	[InlineData(DesignationKind.DigStairs, 0, TileKind.Stairs)]
	public void An_unposted_Brute_digs(DesignationKind designation, int z, TileKind dug)
	{
		var sim = LoneBrute();
		var s = sim.State;
		var target = s.TileIndex(20, 20, z);
		// Floor beside the target, and Stairs down to it, so a Dig below the Surface has somewhere to be dug from.
		if (z > 0)
		{
			s.TileKinds[s.TileIndex(19, 20, 0)] = (byte)TileKind.Stairs;
			s.TileKinds[s.TileIndex(19, 20, z)] = (byte)TileKind.Stairs;
		}

		sim.Apply(new Designate(designation, z, 20, 20, 20, 20));

		RunUntil(sim, () => s.KindAt(target) == dug, "dug the tile");
	}

	[Fact]
	public void An_unposted_Brute_hauls()
	{
		var sim = LoneBrute();
		var s = sim.State;
		var pile = s.TileIndex(24, 16, 0);
		s.AddItems(s.TileIndex(20, 16, 0), Material.Dirt, 1);
		sim.Apply(new PaintPile(0, 24, 16, 24, 16));

		RunUntil(sim, () => s.StoredCount(pile, Material.Dirt) == 1, "stored the unit");
	}

	[Theory]
	[InlineData(RoomKind.GrubPit, 0, Material.Grub)]
	[InlineData(RoomKind.FungusFarm, 1, Material.Fungus)]
	public void An_unposted_Brute_tends(RoomKind room, int z, Material crop)
	{
		var sim = LoneBrute();
		var s = sim.State;
		var farm = s.TileIndex(20, 16, z);
		if (z > 0)
		{
			s.TileKinds[s.TileIndex(19, 16, 0)] = (byte)TileKind.Stairs;
			s.TileKinds[s.TileIndex(19, 16, z)] = (byte)TileKind.Stairs;
			s.TileKinds[farm] = (byte)TileKind.Floor;
		}

		sim.Apply(new PaintRoom(room, z, 20, 16, 20, 16));

		RunUntil(sim, () => s.LooseCount(farm, crop) > 0, $"raised {crop}");
	}

	[Fact]
	public void An_unposted_Brute_brews()
	{
		var sim = LoneBrute();
		var s = sim.State;
		var brewery = s.TileIndex(20, 16, 0);
		sim.Apply(new PaintRoom(RoomKind.Brewery, 0, 20, 16, 20, 16));
		sim.Apply(new PaintPile(0, 24, 16, 24, 16));
		s.AddItems(s.TileIndex(18, 16, 0), Material.Fungus, 1);
		// A full Pile of Fungus leaves the loose unit nowhere to be hauled, so only a Brew takes it.
		s.AddItems(s.TileIndex(24, 16, 0), Material.Fungus, SimState.PileCapacity);
		sim.RecheckReachability();

		RunUntil(sim, () => s.LooseCount(brewery, Material.Grog) == 1, "brewed Grog");
	}

	[Fact]
	public void Starting_Brutes_patrol_while_Grunts_take_the_dig_and_they_still_have_Needs()
	{
		var sim = Simulation.NewWorld(seed: 11);
		var s = sim.State;
		sim.Apply(new Designate(DesignationKind.DigStairs, 0, 15, 14, 15, 14));
		var post = s.GoblinGuardPost[5];
		var grub = s.GoblinGrub[5];
		var leftPost = false;
		for (var tick = 0; tick < 100; tick++)
		{
			RunTicks(sim, 1);
			Assert.Equal(-1, s.GoblinJobTile[5]);
			var current = s.TileIndex(s.GoblinX[5], s.GoblinY[5], s.GoblinZ[5]);
			leftPost |= current != post;
		}

		Assert.True(leftPost);
		Assert.True(s.GoblinGrub[5] < grub);
		Assert.Equal(TileKind.Stairs, s.KindAt(s.TileIndex(15, 14, 0)));
	}
}
