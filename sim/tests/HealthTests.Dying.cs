using Goblins.Sim;
using Xunit;
using static Goblins.Sim.Tests.SimTestHelpers;

namespace Goblins.Sim.Tests;

public partial class HealthTests
{
	static GoblinTask TaskOf(SimState s, int g) => (GoblinTask)s.GoblinTask[g];

	static int At(SimState s, int x, int y, int z = 0) => s.TileIndex(x, y, z);

	// Goblins at the given tiles of z0, as many as given: every Need full, nothing on the ground, on the open Surface.
	static Simulation Field(params (int X, int Y)[] at)
	{
		var sim = NewWorldWithOneGrunt(seed: 1);
		var s = sim.State;
		s.GoblinCount = at.Length;
		for (var g = 0; g < at.Length; g++)
		{
			(s.GoblinX[g], s.GoblinY[g], s.GoblinZ[g]) = (at[g].X, at[g].Y, 0);
			(s.GoblinGrub[g], s.GoblinGrog[g], s.GoblinSleep[g]) = (100, 100, 100);
		}
		sim.RecheckReachability();
		return sim;
	}

	static void Kill(Simulation sim, int goblin)
	{
		Assert.True(sim.DamageGoblin(goblin, HealthRules.BruteHealth, DeathCause.Spike));
		Assert.Null(GoblinTasks.FindViolation(sim.State));
	}

	// A dead goblin's Task fields, all as a goblin that does nothing and holds nothing.
	static void AssertLetGoOfEverything(SimState s, int g)
	{
		Assert.Equal(GoblinTask.Idle, TaskOf(s, g));
		Assert.Equal(-1, s.GoblinJobTile[g]);
		Assert.Equal(-1, s.GoblinWanderTile[g]);
		Assert.Equal(Material.None, (Material)s.GoblinCarry[g]);
		Assert.Equal(-1, s.GoblinFightPartner[g]);
		Assert.Equal(0, s.GoblinFightTicks[g]);
		Assert.Equal(-1, s.GoblinTheftDestination[g]);
		Assert.Equal(Material.None, (Material)s.GoblinTheftSupply[g]);
	}

	// ---- What a dying goblin drops

	[Fact]
	public void A_dying_carrier_drops_its_unit_where_it_falls()
	{
		var sim = Field((10, 10));
		var s = sim.State;
		GoblinTasks.FinishPickUp(s, 0, Material.Stone);

		Kill(sim, 0);

		Assert.Equal(1, s.LooseCount(At(s, 10, 10), Material.Stone));
		AssertLetGoOfEverything(s, 0);
	}

	[Fact]
	public void A_dying_carrier_on_a_full_Pile_drops_its_unit_on_the_nearest_tile_that_can_take_it()
	{
		var sim = Field((10, 10));
		var s = sim.State;
		sim.Apply(new PaintPile(0, 10, 10, 10, 10));
		s.AddItems(At(s, 10, 10), Material.Dirt, SimState.PileCapacity);
		GoblinTasks.FinishPickUp(s, 0, Material.Dirt);
		sim.RecheckReachability();

		Kill(sim, 0);

		Assert.Equal(SimState.PileCapacity, s.StoredCount(At(s, 10, 10), Material.Dirt));
		// North is the lowest tile index of the four tiles one step away.
		Assert.Equal(1, s.LooseCount(At(s, 10, 9), Material.Dirt));
	}

	[Fact]
	public void A_unit_with_no_legal_place_in_reach_is_lost_with_its_carrier()
	{
		var sim = Field((10, 10));
		var s = sim.State;
		foreach (var (x, y) in new[] { (9, 10), (11, 10), (10, 9), (10, 11) })
			s.TileKinds[At(s, x, y)] = (byte)TileKind.Solid;
		sim.Apply(new PaintPile(0, 10, 10, 10, 10));
		s.AddItems(At(s, 10, 10), Material.Dirt, SimState.PileCapacity);
		GoblinTasks.FinishPickUp(s, 0, Material.Dirt);
		sim.RecheckReachability();

		Kill(sim, 0);

		Assert.Equal(SimState.PileCapacity, s.ItemCount(At(s, 10, 10), Material.Dirt));
		Assert.Equal(Material.None, (Material)s.GoblinCarry[0]);
	}

	// ---- Claims

	[Fact]
	public void A_dig_claim_is_released_and_another_goblin_takes_the_Job()
	{
		var sim = Field((10, 10), (20, 10));
		var s = sim.State;
		var job = At(s, 8, 10);
		sim.Apply(new Designate(DesignationKind.DigStairs, 0, 8, 10, 8, 10));
		RunTicks(sim, 1);
		Assert.Equal(job, s.GoblinJobTile[0]);
		Assert.NotEqual(job, s.GoblinJobTile[1]);

		Kill(sim, 0);
		AssertLetGoOfEverything(s, 0);
		for (var tick = 0; tick < 100 && s.GoblinJobTile[1] != job; tick++)
			RunTicks(sim, 1);

		Assert.Equal(job, s.GoblinJobTile[1]);
	}

	[Fact]
	public void A_Haul_claim_is_released_and_another_goblin_takes_the_Job()
	{
		var sim = Field((10, 10), (20, 10));
		var s = sim.State;
		var unit = At(s, 8, 10);
		sim.Apply(new PaintPile(0, 3, 3, 3, 3));
		s.AddItems(unit, Material.Dirt, 1);
		sim.RecheckReachability();
		RunTicks(sim, 1);
		Assert.Equal(unit, s.GoblinJobTile[0]);

		Kill(sim, 0);
		for (var tick = 0; tick < 100 && s.GoblinJobTile[1] != unit; tick++)
			RunTicks(sim, 1);

		Assert.Equal(unit, s.GoblinJobTile[1]);
		Assert.Equal(GoblinTask.Fetching, TaskOf(s, 1));
	}

	[Fact]
	public void A_Brewery_claim_is_released_and_the_Fungus_in_hand_drops()
	{
		var sim = Field((10, 10));
		var s = sim.State;
		var brewery = At(s, 14, 10);
		sim.Apply(new PaintRoom(RoomKind.Brewery, 0, 14, 10, 14, 10));
		sim.Apply(new PaintPile(0, 3, 3, 3, 3));
		s.AddItems(At(s, 10, 10), Material.Fungus, 1);
		s.AddItems(At(s, 3, 3), Material.Fungus, SimState.PileCapacity);
		sim.RecheckReachability();
		for (var tick = 0; tick < 20 && TaskOf(s, 0) != GoblinTask.Bringing; tick++)
			RunTicks(sim, 1);
		Assert.Equal(brewery, s.GoblinJobTile[0]);
		var fell = At(s, s.GoblinX[0], s.GoblinY[0]);

		Kill(sim, 0);

		Assert.False(GoblinTasks.IsBreweryClaimed(s, brewery));
		Assert.Equal(1, s.LooseCount(fell, Material.Fungus));
	}

	// ---- Fights

	// Goblin 0 pursuing goblin 1, which waits holding a unit of Dirt it has no Pile for.
	static Simulation Pursuit((int X, int Y) instigator, (int X, int Y) target)
	{
		var sim = Field(instigator, target);
		var s = sim.State;
		GoblinTasks.FinishPickUp(s, 1, Material.Dirt);
		GoblinTasks.BeginPursuit(s, 0, 1, dropTile: -1);
		return sim;
	}

	// The two scuffling, on neighbouring tiles.
	static Simulation Scuffle()
	{
		var sim = Pursuit((10, 10), (11, 10));
		var s = sim.State;
		RunTicks(sim, 1);
		Assert.Equal(GoblinTask.Scuffling, TaskOf(s, 0));
		Assert.Equal(GoblinTask.Scuffled, TaskOf(s, 1));
		return sim;
	}

	[Fact]
	public void A_pursuit_of_a_dying_goblin_fails_and_only_the_pursuer_cools_down()
	{
		var sim = Pursuit((10, 10), (16, 10));
		var s = sim.State;

		Kill(sim, 1);

		Assert.Equal(GoblinTask.Idle, TaskOf(s, 0));
		Assert.Equal(-1, s.GoblinFightPartner[0]);
		Assert.Equal(ChaosRules.CooldownTicks, s.GoblinActCooldown[0]);
		AssertLetGoOfEverything(s, 1);
	}

	[Fact]
	public void A_dying_pursuer_leaves_its_target_alone()
	{
		var sim = Pursuit((10, 10), (16, 10));
		var s = sim.State;

		Kill(sim, 0);

		AssertLetGoOfEverything(s, 0);
		Assert.Equal(GoblinTask.Carrying, TaskOf(s, 1));
		Assert.Equal(0, s.GoblinActCooldown[1]);
	}

	[Theory]
	[InlineData(0)] // the instigator dies
	[InlineData(1)] // the victim dies
	public void A_death_in_a_scuffle_frees_the_partner_with_a_cooldown_and_no_relief(int dies)
	{
		var sim = Scuffle();
		var s = sim.State;
		var survivor = 1 - dies;
		s.GoblinChaos[survivor] = 80;

		Kill(sim, dies);

		AssertLetGoOfEverything(s, dies);
		AssertLetGoOfEverything(s, survivor);
		Assert.Equal(ChaosRules.CooldownTicks, s.GoblinActCooldown[survivor]);
		Assert.Equal(80, s.GoblinChaos[survivor]);
		RunTicks(sim, ChaosRules.ScuffleTicks + 1);
		Assert.NotEqual(GoblinTask.Recovering, TaskOf(s, survivor));
	}

	[Theory]
	[InlineData(0)]
	[InlineData(1)]
	public void A_death_ends_the_partners_recovery_and_its_cooldown_runs_on(int dies)
	{
		var sim = Scuffle();
		var s = sim.State;
		var survivor = 1 - dies;
		RunTicks(sim, ChaosRules.ScuffleTicks + 10);
		Assert.Equal(GoblinTask.Recovering, TaskOf(s, survivor));
		var cooldown = s.GoblinActCooldown[survivor];

		Kill(sim, dies);

		AssertLetGoOfEverything(s, survivor);
		Assert.Equal(cooldown, s.GoblinActCooldown[survivor]);
	}

	// ---- Thefts

	[Fact]
	public void A_thief_dying_with_its_loot_drops_it()
	{
		var sim = Field((10, 10));
		var s = sim.State;
		sim.Apply(new PaintPile(0, 10, 10, 10, 10));
		s.AddItems(At(s, 10, 10), Material.Grub, 2);
		GoblinTasks.BeginTheft(s, 0, At(s, 10, 10), Material.Grub, At(s, 14, 10), dropTile: -1, atSource: true);
		sim.RecheckReachability();
		RunTicks(sim, GoblinTasks.HaulActionTicks + 3);
		Assert.Equal(GoblinTask.MakingOff, TaskOf(s, 0));
		var fell = At(s, s.GoblinX[0], s.GoblinY[0]);

		Kill(sim, 0);

		AssertLetGoOfEverything(s, 0);
		Assert.Equal(1, s.ItemCount(At(s, 10, 10), Material.Grub));
		Assert.Equal(1, s.LooseCount(fell, Material.Grub) + (s.IsPile(fell) ? s.StoredCount(fell, Material.Grub) - 1 : 0));
	}
}
