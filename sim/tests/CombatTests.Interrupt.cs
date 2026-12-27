using Goblins.Sim;
using Xunit;
using static Goblins.Sim.Tests.SimTestHelpers;

namespace Goblins.Sim.Tests;

public partial class CombatTests
{
	// ---- A goblin that is hit, or has a Hero beside it, stops what it is doing. A Grunt runs, and keeps what it carries.

	// A Knight arrives west of goblin 0 (which stands on (10, 10) unless the setup moved it) and lands its first Hit this tick.
	static void HitNow(Simulation sim)
	{
		var s = sim.State;
		Arrive(sim, s.GoblinX[0] - 1, s.GoblinY[0], Knight);
		RunTicks(sim, 1);
		Assert.Equal(6, s.GoblinHealth[0]);
	}

	static void AssertLetGo(SimState s, int g)
	{
		Assert.True(GoblinTasks.IsFleeTask(TaskOf(s, g)), $"Goblin {g} is {TaskOf(s, g)}.");
		Assert.Equal(-1, s.GoblinJobTile[g]);
		Assert.Equal(-1, s.GoblinFightPartner[g]);
		Assert.Equal(-1, s.GoblinTheftDestination[g]);
	}

	[Fact]
	public void A_sleeper_that_is_hit_wakes_and_goes_back_to_bed_once_no_Hero_is_near()
	{
		var sim = Field((10, 10));
		var s = sim.State;
		s.GoblinSleep[0] = 10;
		RunTicks(sim, 1);
		Assert.Equal(GoblinTask.Sleeping, TaskOf(s, 0));

		HitNow(sim);

		AssertLetGo(s, 0);
		Assert.Equal(10, s.GoblinSleep[0]);
		HeroSystem.Damage(s, Knight, 100);
		RunTicks(sim, FleeRules.BreathTicks + 1);
		Assert.Equal(GoblinTask.Sleeping, TaskOf(s, 0));
	}

	[Fact]
	public void A_digger_that_is_hit_lets_go_of_the_Job_and_the_dig_keeps_its_progress()
	{
		var sim = Field((10, 10));
		var s = sim.State;
		var job = At(s, 10, 11);
		sim.Apply(new Designate(DesignationKind.DigStairs, 0, 10, 11, 10, 11));
		RunTicks(sim, 3);
		Assert.Equal(GoblinTask.Digging, TaskOf(s, 0));
		var progress = s.DigProgress[job];

		HitNow(sim);

		AssertLetGo(s, 0);
		Assert.Equal(progress, s.DigProgress[job]);
		Assert.NotEqual(DesignationKind.None, s.DesignationAt(job));
		HeroSystem.Damage(s, Knight, 100);
		RunTicks(sim, FleeRules.BreathTicks + 1);
		Assert.Equal(job, s.GoblinJobTile[0]);
	}

	[Fact]
	public void A_carrier_that_is_hit_keeps_its_unit()
	{
		var sim = Field((10, 10));
		var s = sim.State;
		GoblinTasks.FinishPickUp(s, 0, Material.Stone);

		HitNow(sim);

		AssertLetGo(s, 0);
		Assert.Equal(Material.Stone, (Material)s.GoblinCarry[0]);
		Assert.Equal(0, s.LooseCount(At(s, 10, 10), Material.Stone));
	}

	[Fact]
	public void A_Brute_that_is_hit_drops_its_unit_where_it_stands()
	{
		var sim = Field((10, 10));
		var s = sim.State;
		s.GoblinRole[0] = (byte)Role.Brute;
		GoblinTasks.FinishPickUp(s, 0, Material.Stone);
		Arrive(sim, 9, 10, Knight);

		new JobSystem(new GridPathfinder()).Hit(s, 0, Knight, []);

		Assert.Equal(GoblinTask.Idle, TaskOf(s, 0));
		Assert.Equal(Material.None, (Material)s.GoblinCarry[0]);
		Assert.Equal(1, s.LooseCount(At(s, 10, 10), Material.Stone));
	}

	[Fact]
	public void A_dropping_goblin_that_is_hit_does_not_finish_the_drop()
	{
		var sim = Field((10, 10));
		var s = sim.State;
		sim.Apply(new PaintPile(0, 10, 10, 10, 10));
		GoblinTasks.FinishPickUp(s, 0, Material.Dirt);
		GoblinTasks.StartDropping(s, 0);

		HitNow(sim);

		AssertLetGo(s, 0);
		Assert.Equal(Material.Dirt, (Material)s.GoblinCarry[0]);
		Assert.Equal(0, s.StoredCount(At(s, 10, 10), Material.Dirt));
	}

	[Fact]
	public void A_carrier_boxed_in_on_a_full_Pile_is_cornered_still_holding_its_unit()
	{
		var sim = Field((10, 10));
		var s = sim.State;
		foreach (var (x, y) in new[] { (9, 10), (11, 10), (10, 9), (10, 11) })
			s.TileKinds[At(s, x, y)] = (byte)TileKind.Solid;
		sim.Apply(new PaintPile(0, 10, 10, 10, 10));
		s.AddItems(At(s, 10, 10), Material.Dirt, SimState.PileCapacity);
		GoblinTasks.FinishPickUp(s, 0, Material.Dirt);
		sim.RecheckReachability();
		// The only tile the Knight can reach it from is its own.
		Arrive(sim, 10, 10, Knight);

		RunTicks(sim, 1);

		Assert.Equal(6, s.GoblinHealth[0]);
		Assert.Equal(GoblinTask.Cornered, TaskOf(s, 0));
		Assert.Equal(Material.Dirt, (Material)s.GoblinCarry[0]);
		Assert.Equal(SimState.PileCapacity, s.StoredCount(At(s, 10, 10), Material.Dirt));
	}

	[Fact]
	public void A_walk_to_a_dig_and_a_fetch_end_and_their_claims_are_free()
	{
		var walking = Field((10, 10));
		walking.Apply(new Designate(DesignationKind.DigStairs, 0, 15, 10, 15, 10));
		RunTicks(walking, 1);
		Assert.Equal(GoblinTask.Walking, TaskOf(walking.State, 0));
		var fetching = Field((10, 10));
		fetching.Apply(new PaintPile(0, 3, 3, 3, 3));
		fetching.State.AddItems(At(fetching.State, 15, 10), Material.Dirt, 1);
		fetching.RecheckReachability();
		RunTicks(fetching, 1);
		Assert.Equal(GoblinTask.Fetching, TaskOf(fetching.State, 0));

		HitNow(walking);
		HitNow(fetching);

		AssertLetGo(walking.State, 0);
		AssertLetGo(fetching.State, 0);
		Assert.Equal(1, fetching.State.LooseCount(At(fetching.State, 15, 10), Material.Dirt));
	}

	[Fact]
	public void A_tender_that_is_hit_lets_go_of_the_farm_tile()
	{
		var sim = Field((10, 10));
		var s = sim.State;
		sim.Apply(new PaintRoom(RoomKind.GrubPit, 0, 10, 10, 10, 10));
		RunTicks(sim, 3);
		Assert.Equal(GoblinTask.Tending, TaskOf(s, 0));

		HitNow(sim);

		AssertLetGo(s, 0);
		Assert.Equal(0, s.GoblinWorkTicks[0]);
	}

	[Fact]
	public void A_brewer_that_is_hit_keeps_its_Fungus_and_frees_the_Brewery()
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

		HitNow(sim);

		AssertLetGo(s, 0);
		Assert.False(GoblinTasks.IsBreweryClaimed(s, brewery));
		Assert.Equal(Material.Fungus, (Material)s.GoblinCarry[0]);
	}

	[Theory]
	[InlineData(Material.Grub, GoblinTask.Eating)]
	[InlineData(Material.Grog, GoblinTask.Drinking)]
	public void A_meal_or_drink_that_is_hit_stops_and_the_unit_is_not_consumed(Material supply, GoblinTask consuming)
	{
		var sim = Field((10, 10));
		var s = sim.State;
		var meter = supply == Material.Grub ? s.GoblinGrub : s.GoblinGrog;
		meter[0] = 10;
		s.AddItems(At(s, 10, 10), supply, 1);
		sim.RecheckReachability();
		RunTicks(sim, 3);
		Assert.Equal(consuming, TaskOf(s, 0));

		HitNow(sim);

		AssertLetGo(s, 0);
		Assert.Equal(1, s.ItemCount(At(s, 10, 10), supply));
		Assert.Equal(10, meter[0]);
	}

	[Fact]
	public void A_goblin_on_its_way_to_Grub_or_to_bed_stops_too()
	{
		var hungry = Field((10, 10));
		hungry.State.GoblinGrub[0] = 10;
		hungry.State.AddItems(At(hungry.State, 15, 10), Material.Grub, 1);
		hungry.RecheckReachability();
		RunTicks(hungry, 1);
		Assert.Equal(GoblinTask.Seeking, TaskOf(hungry.State, 0));
		var tired = Field((10, 10));
		tired.Apply(new PaintRoom(RoomKind.SleepingHeap, 0, 15, 10, 15, 10));
		tired.State.GoblinSleep[0] = 10;
		RunTicks(tired, 1);
		Assert.Equal(GoblinTask.SeekingHeap, TaskOf(tired.State, 0));

		HitNow(hungry);
		HitNow(tired);

		AssertLetGo(hungry.State, 0);
		AssertLetGo(tired.State, 0);
	}

	[Fact]
	public void A_shirker_that_is_hit_stops_with_no_relief_and_the_cooldown()
	{
		var sim = Field((10, 10));
		var s = sim.State;
		GoblinTasks.BeginShirk(s, 0, dropTile: -1);
		s.GoblinChaos[0] = 80;

		HitNow(sim);

		AssertLetGo(s, 0);
		Assert.Equal(80, s.GoblinChaos[0]);
		Assert.Equal(ChaosRules.CooldownTicks, s.GoblinActCooldown[0]);
	}

	[Fact]
	public void A_pursuer_that_is_hit_gives_up_the_pursuit_and_its_target_is_left_alone()
	{
		var sim = Field((10, 10), (16, 10));
		var s = sim.State;
		GoblinTasks.BeginPursuit(s, 0, 1, dropTile: -1);

		HitNow(sim);

		AssertLetGo(s, 0);
		Assert.Equal(ChaosRules.CooldownTicks, s.GoblinActCooldown[0]);
		Assert.Equal(GoblinTask.Idle, TaskOf(s, 1));
		Assert.Equal(0, s.GoblinActCooldown[1]);
	}

	// The two scuffling, goblin 0 on (10, 10) and goblin 1 east of it; the instigator is the one named.
	static Simulation Scuffle(int instigator)
	{
		var sim = Field((10, 10), (11, 10));
		var s = sim.State;
		GoblinTasks.BeginPursuit(s, instigator, 1 - instigator, dropTile: -1);
		RunTicks(sim, 1);
		Assert.Equal(GoblinTask.Scuffling, TaskOf(s, instigator));
		return sim;
	}

	[Theory]
	[InlineData(0)] // the instigator is hit
	[InlineData(1)] // the victim is hit
	public void A_Hit_ends_a_scuffle_for_both_with_no_relief_and_no_recovery(int instigator)
	{
		var sim = Scuffle(instigator);
		var s = sim.State;
		var chaos = s.GoblinChaos.ToArray();

		HitNow(sim);

		for (var g = 0; g < 2; g++)
		{
			AssertLetGo(s, g);
			Assert.Equal(ChaosRules.CooldownTicks, s.GoblinActCooldown[g]);
			Assert.Equal(chaos[g], s.GoblinChaos[g]);
		}
	}

	[Fact]
	public void A_Hit_ends_one_goblins_recovery_and_leaves_its_cooldown_running()
	{
		var sim = Scuffle(0);
		var s = sim.State;
		RunTicks(sim, ChaosRules.ScuffleTicks + 5);
		Assert.Equal(GoblinTask.Recovering, TaskOf(s, 0));
		var cooldown = s.GoblinActCooldown[0];
		Arrive(sim, 9, 10, Knight);

		// The Hit alone: on a tick of its own the other would see the Knight and run too.
		new JobSystem(new GridPathfinder()).Hit(s, 0, Knight, []);

		AssertLetGo(s, 0);
		Assert.Equal(cooldown, s.GoblinActCooldown[0]);
		Assert.Equal(GoblinTask.Recovering, TaskOf(s, 1));
	}

	// Goblin 0 on a Pile of Grub at (10, 10), setting out to steal a unit and eat it at (14, 10).
	static Simulation Theft()
	{
		var sim = Field((10, 10));
		var s = sim.State;
		sim.Apply(new PaintPile(0, 10, 10, 10, 10));
		s.AddItems(At(s, 10, 10), Material.Grub, 2);
		GoblinTasks.BeginTheft(s, 0, At(s, 10, 10), Material.Grub, At(s, 14, 10), dropTile: -1, atSource: true);
		sim.RecheckReachability();
		return sim;
	}

	[Theory]
	[InlineData(GoblinTask.Pilfering, 1)]
	[InlineData(GoblinTask.MakingOff, GoblinTasks.HaulActionTicks + 3)]
	[InlineData(GoblinTask.Scoffing, GoblinTasks.HaulActionTicks + 14)]
	public void A_thief_that_is_hit_gives_up_and_keeps_what_it_took(GoblinTask stage, int ticks)
	{
		var sim = Theft();
		var s = sim.State;
		RunTicks(sim, ticks);
		Assert.Equal(stage, TaskOf(s, 0));

		HitNow(sim);

		AssertLetGo(s, 0);
		Assert.Equal(ChaosRules.CooldownTicks, s.GoblinActCooldown[0]);
		Assert.Equal(2, s.ItemCount(At(s, 10, 10), Material.Grub) + (s.GoblinCarry[0] == (byte)Material.Grub ? 1 : 0));
	}

	[Fact]
	public void A_thief_boxed_in_with_its_loot_is_cornered_holding_it()
	{
		var sim = Field((10, 10));
		var s = sim.State;
		foreach (var (x, y) in new[] { (9, 10), (11, 10), (10, 9), (10, 11) })
			s.TileKinds[At(s, x, y)] = (byte)TileKind.Solid;
		sim.Apply(new PaintPile(0, 10, 10, 10, 10));
		s.AddItems(At(s, 10, 10), Material.Grub, SimState.PileCapacity);
		GoblinTasks.BeginTheft(s, 0, At(s, 10, 10), Material.Grub, At(s, 14, 10), dropTile: -1, atSource: true);
		GoblinTasks.FinishPilfer(s, 0);
		sim.RecheckReachability();
		Arrive(sim, 10, 10, Knight);

		RunTicks(sim, 1);
		Assert.Equal(GoblinTask.Cornered, TaskOf(s, 0));
		RunTicks(sim, HealthRules.HitTicks);

		Assert.Equal(2, s.GoblinHealth[0]);
		Assert.Equal(GoblinTask.Cornered, TaskOf(s, 0));
		Assert.Equal(Material.Grub, (Material)s.GoblinCarry[0]);
	}

	[Fact]
	public void A_Hit_leaves_an_idle_Brutes_pause_and_a_wander_as_they_were()
	{
		var idle = Field((10, 10));
		idle.State.GoblinRole[0] = (byte)Role.Brute;
		RunTicks(idle, 1);
		var pause = idle.State.GoblinWanderTicks[0];
		var wandering = Field((10, 10));
		wandering.State.GoblinRole[0] = (byte)Role.Brute;
		GoblinTasks.BeginWander(wandering.State, 0, At(wandering.State, 13, 10));

		foreach (var sim in new[] { idle, wandering })
		{
			Arrive(sim, 9, 10, Knight);
			new JobSystem(new GridPathfinder()).Hit(sim.State, 0, Knight, []);
		}

		Assert.Equal(pause, idle.State.GoblinWanderTicks[0]);
		Assert.Equal(GoblinTask.Wandering, TaskOf(wandering.State, 0));
	}
}
