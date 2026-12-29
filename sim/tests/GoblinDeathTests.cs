using Goblins.Sim;
using Xunit;
using static Goblins.Sim.Tests.SimTestHelpers;

namespace Goblins.Sim.Tests;

/// <summary>
/// A goblin dying in the middle of every kind of Task (ADR 0005): whatever it was doing, it lets go of every claim and fight, puts any unit it carried
/// down where a Craving would, leaves <see cref="GoblinTasks.FindViolation"/> clean, and the work it dropped is done by someone else. Table driven over
/// every <see cref="GoblinTask"/>, so a new Task fails here until a scenario is written for it.
/// </summary>
public class GoblinDeathTests
{
	const int Knight = 0, Rogue = 1, Cleric = 2;

	static GoblinTask TaskOf(SimState s, int g) => (GoblinTask)s.GoblinTask[g];

	static int At(SimState s, int x, int y, int z = 0) => s.TileIndex(x, y, z);

	public static TheoryData<GoblinTask> Tasks()
	{
		var data = new TheoryData<GoblinTask>();
		foreach (var task in Enum.GetValues<GoblinTask>())
			data.Add(task);
		return data;
	}

	// Goblin 0 at (10, 10) and a bystander (goblin 1) at the given tile, both Grunts with every Need full and nothing lying about.
	static Simulation Warren(int bystanderX = 30, int bystanderY = 30)
	{
		var sim = NewWorldWithOneGrunt(seed: 1);
		var s = sim.State;
		s.GoblinCount = 2;
		(s.GoblinX[0], s.GoblinY[0], s.GoblinZ[0]) = (10, 10, 0);
		(s.GoblinX[1], s.GoblinY[1], s.GoblinZ[1]) = (bystanderX, bystanderY, 0);
		for (var g = 0; g < 2; g++)
		{
			s.GoblinRole[g] = (byte)Role.Grunt;
			s.GoblinHealth[g] = HealthRules.GruntHealth;
			(s.GoblinGrub[g], s.GoblinGrog[g], s.GoblinSleep[g]) = (100, 100, 100);
		}
		sim.RecheckReachability();
		return sim;
	}

	static void Pile(Simulation sim, int x, int y) => sim.Apply(new PaintPile(0, x, y, x, y));

	static void RunUntilTask(Simulation sim, int goblin, GoblinTask task, int limit = 600)
	{
		for (var i = 0; i < limit && TaskOf(sim.State, goblin) != task; i++)
			RunTicks(sim, 1);
		Assert.Equal(task, TaskOf(sim.State, goblin));
	}

	static void Hungry(Simulation sim, Material supply, int x, int y)
	{
		var s = sim.State;
		(supply == Material.Grub ? s.GoblinGrub : s.GoblinGrog)[0] = 10;
		s.AddItems(At(s, x, y), supply, 1);
		sim.RecheckReachability();
	}

	// The Party with only the Cleric on its feet at (x, y).
	static void ClericAt(Simulation sim, int x, int y)
	{
		var s = sim.State;
		sim.Apply(new SummonHeroes());
		for (var h = 0; h < s.HeroCount; h++)
			if (h == Cleric)
				s.HeroTile[h] = At(s, x, y);
			else
				HeroSystem.Damage(s, h, 100);
	}

	static void Wall(Simulation sim, params (int X, int Y)[] at)
	{
		foreach (var (x, y) in at)
			sim.State.TileKinds[At(sim.State, x, y)] = (byte)TileKind.Solid;
		sim.RecheckReachability();
	}

	// Each Task, reached the way the game reaches it where that is easy and through the Task's own entry point where it is not. Work that the dead
	// goblin leaves behind and the bystander is to finish says so in `finished`.
	static Simulation Build(GoblinTask task, out Func<SimState, bool>? finished)
	{
		finished = null;
		Simulation sim;
		SimState s;
		switch (task)
		{
			case GoblinTask.Idle:
				return Warren();

			case GoblinTask.Walking:
			case GoblinTask.Digging:
				sim = Warren();
				sim.Apply(new Designate(DesignationKind.DigStairs, 0, 16, 10, 16, 10));
				finished = st => st.KindAt(At(st, 16, 10)) == TileKind.Stairs;
				break;

			case GoblinTask.Wandering:
				sim = Warren();
				break;

			case GoblinTask.Fetching:
			case GoblinTask.PickingUp:
			case GoblinTask.Carrying:
			case GoblinTask.Dropping:
				sim = Warren();
				s = sim.State;
				Pile(sim, 4, 10);
				s.AddItems(At(s, 16, 10), Material.Dirt, 1);
				sim.RecheckReachability();
				finished = st => st.StoredCount(At(st, 4, 10), Material.Dirt) == 1;
				break;

			case GoblinTask.Seeking:
			case GoblinTask.Eating:
				sim = Warren();
				Hungry(sim, Material.Grub, 16, 10);
				break;

			case GoblinTask.SeekingGrog:
			case GoblinTask.Drinking:
				sim = Warren();
				Hungry(sim, Material.Grog, 16, 10);
				break;

			case GoblinTask.Approaching:
			case GoblinTask.Tending:
				sim = Warren();
				sim.Apply(new PaintRoom(RoomKind.GrubPit, 0, 16, 10, 16, 10));
				break;

			case GoblinTask.SeekingHeap:
			case GoblinTask.Sleeping:
				sim = Warren();
				sim.Apply(new PaintRoom(RoomKind.SleepingHeap, 0, 16, 10, 16, 10));
				sim.State.GoblinSleep[0] = 10;
				break;

			case GoblinTask.AwaitingBed:
				sim = Warren();
				sim.State.GoblinSleep[0] = 10;
				GoblinTasks.BeginSleep(sim.State, 0, dropTile: -1, GoblinTask.AwaitingBed);
				break;

			case GoblinTask.Gathering:
			case GoblinTask.Taking:
			case GoblinTask.Bringing:
			case GoblinTask.Brewing:
				// The Pile is full of Fungus, so the Fungus on the floor is no Haul and only a brewer wants it; it has room for the Grog.
				sim = Warren();
				s = sim.State;
				Pile(sim, 4, 10);
				s.AddItems(At(s, 4, 10), Material.Fungus, SimState.PileCapacity);
				sim.Apply(new PaintRoom(RoomKind.Brewery, 0, 20, 10, 20, 10));
				s.AddItems(At(s, 16, 10), Material.Fungus, 1);
				sim.RecheckReachability();
				finished = st => st.ItemCount(At(st, 20, 10), Material.Grog) + st.StoredCount(At(st, 4, 10), Material.Grog) == 1;
				break;

			case GoblinTask.Shirking:
				sim = Warren();
				GoblinTasks.BeginShirk(sim.State, 0, dropTile: -1);
				break;

			case GoblinTask.Pursuing:
				sim = Warren();
				GoblinTasks.BeginPursuit(sim.State, 0, 1, dropTile: -1);
				break;

			case GoblinTask.Scuffling:
			case GoblinTask.Recovering:
				sim = Warren(11, 10);
				GoblinTasks.BeginPursuit(sim.State, 0, 1, dropTile: -1);
				break;

			case GoblinTask.Scuffled:
				sim = Warren(11, 10);
				GoblinTasks.BeginPursuit(sim.State, 1, 0, dropTile: -1);
				break;

			case GoblinTask.Sneaking:
			case GoblinTask.Pilfering:
			case GoblinTask.MakingOff:
			case GoblinTask.Scoffing:
				sim = Warren();
				s = sim.State;
				Pile(sim, 10, 14);
				s.AddItems(At(s, 10, 14), Material.Grub, 2);
				sim.RecheckReachability();
				if (task == GoblinTask.Pilfering)
					(s.GoblinX[0], s.GoblinY[0]) = (10, 14);
				GoblinTasks.BeginTheft(s, 0, At(s, 10, 14), Material.Grub, At(s, 10, 11), dropTile: -1, atSource: task == GoblinTask.Pilfering);
				break;

			case GoblinTask.Stalled:
				return StalledThief();

			case GoblinTask.ToStone:
			case GoblinTask.TakingStone:
			case GoblinTask.BringingStone:
			case GoblinTask.SettingSpike:
				sim = Warren();
				s = sim.State;
				Pile(sim, 4, 10);
				s.AddItems(At(s, 4, 10), Material.Stone, 2);
				sim.Apply(new DesignateSpikes(0, 16, 10, 16, 10));
				finished = st => st.SpikeAt(At(st, 16, 10)) == SpikeState.Armed;
				break;

			case GoblinTask.ToCorpse:
			case GoblinTask.ClearingCorpse:
				sim = Warren();
				s = sim.State;
				s.GoblinCount = 3;
				(s.GoblinX[2], s.GoblinY[2], s.GoblinZ[2]) = (16, 10, 0);
				sim.DamageGoblin(2, s.GoblinHealth[2], DeathCause.Spike);
				sim.DrainEvents();
				finished = st => st.GoblinCorpse[2] == 0;
				break;

			case GoblinTask.Attacking:
				sim = Warren();
				(sim.State.GoblinRole[0], sim.State.GoblinHealth[0]) = ((byte)Role.Brute, HealthRules.BruteHealth);
				ClericAt(sim, 16, 10);
				break;

			case GoblinTask.Fleeing:
				sim = Warren();
				ClericAt(sim, 13, 10);
				break;

			case GoblinTask.Cornered:
				sim = Warren();
				Wall(sim, (9, 10), (10, 9), (10, 11));
				ClericAt(sim, 11, 10);
				break;

			default:
				throw new NotSupportedException($"There is no scenario for a goblin dying while {task}: add one.");
		}

		// Walk the scenario on until the goblin is in the Task, unless setting it up put it there.
		var reach = task == GoblinTask.Recovering ? GoblinTask.Scuffling : task;
		if (TaskOf(sim.State, 0) != reach)
			RunUntilTask(sim, 0, reach);
		if (task == GoblinTask.Recovering)
		{
			RunTicks(sim, ChaosRules.ScuffleTicks);
			RunUntilTask(sim, 0, GoblinTask.Recovering);
		}
		return sim;
	}

	// The thief has the unit, and while it was off the Pile the Pile filled up and the tile it stood on became a full Pile too: nowhere legal to put the unit.
	static Simulation StalledThief()
	{
		var sim = Warren();
		var s = sim.State;
		(s.GoblinX[0], s.GoblinY[0]) = (11, 10);
		for (var tile = 0; tile < s.Width * s.Height; tile++)
			if (tile != At(s, 10, 10) && tile != At(s, 11, 10))
				s.TileKinds[tile] = (byte)TileKind.Solid;
		(s.GoblinX[1], s.GoblinY[1]) = (10, 10);
		sim.RecheckReachability();
		Pile(sim, 10, 10);
		s.AddItems(At(s, 10, 10), Material.Grub, 2);
		sim.RecheckReachability();
		GoblinTasks.BeginTheft(s, 0, At(s, 10, 10), Material.Grub, At(s, 11, 10), dropTile: -1, atSource: false);
		RunUntilTask(sim, 0, GoblinTask.MakingOff);
		s.AddItems(At(s, 10, 10), Material.Grub, SimState.PileCapacity - s.ItemCount(At(s, 10, 10), Material.Grub));
		sim.Apply(new PaintPile(0, 11, 10, 11, 10));
		s.AddItems(At(s, 11, 10), Material.Grub, SimState.PileCapacity - s.ItemCount(At(s, 11, 10), Material.Grub));
		sim.RecheckReachability();
		RunUntilTask(sim, 0, GoblinTask.Stalled);
		return sim;
	}

	static int Units(SimState s, Material material)
	{
		var total = 0;
		for (var tile = 0; tile < s.Piles.Length; tile++)
			total += s.ItemCount(tile, material);
		return total;
	}

	[Theory]
	[MemberData(nameof(Tasks))]
	public void A_goblin_dying_in_any_Task_lets_go_of_everything_and_its_work_is_taken_up(GoblinTask task)
	{
		var sim = Build(task, out var finished);
		var s = sim.State;
		Assert.Equal(task, TaskOf(s, 0));
		Assert.Null(GoblinTasks.FindViolation(s));
		var carried = (Material)s.GoblinCarry[0];
		var before = Enum.GetValues<Material>().Where(m => m != Material.None).ToDictionary(m => m, m => Units(s, m) + (m == carried ? 1 : 0));

		Assert.True(sim.DamageGoblin(0, HealthRules.BruteHealth, DeathCause.Spike));

		Assert.True(s.IsDead(0));
		Assert.Equal(0, s.GoblinHealth[0]);
		Assert.Null(GoblinTasks.FindViolation(s));
		Assert.Equal(GoblinTask.Idle, TaskOf(s, 0));
		Assert.Equal(-1, s.GoblinJobTile[0]);
		Assert.Equal(-1, s.GoblinWanderTile[0]);
		Assert.Equal(Material.None, (Material)s.GoblinCarry[0]);
		Assert.Equal(-1, s.GoblinFightPartner[0]);
		Assert.Equal(0, s.GoblinFightTicks[0]);
		Assert.Equal(-1, s.GoblinTheftDestination[0]);
		Assert.Equal(-1, s.GoblinHeroTarget[0]);
		// Nobody still names the dead goblin.
		Assert.DoesNotContain(Enumerable.Range(1, s.GoblinCount - 1), g => s.GoblinFightPartner[g] == 0);
		// What it carried is down on a legal tile, and nothing else went missing. With no legal tile in reach, as for a thief with every Pile full, the unit goes with it.
		foreach (var (material, units) in before)
		{
			var lost = task == GoblinTask.Stalled && material == carried ? 1 : 0;
			Assert.True(Units(s, material) == units - lost, $"{units - Units(s, material)} unit(s) of {material} vanished with a goblin that was {task}.");
		}
		Assert.Equal(new GoblinDied(0, DeathCause.Spike), sim.DrainEvents().OfType<GoblinDied>().Single());

		// The world carries on with the goblin gone, and what it left undone gets done.
		RunTicks(sim, 120);
		for (var i = 0; i < 700 && finished is not null && !finished(s); i++)
			RunTicks(sim, 1);
		if (finished is not null)
			Assert.True(finished(s), $"The work of a goblin that died while {task} was never taken up.");
		Assert.True(s.IsDead(0));
		Assert.False(s.IsDead(1));
	}

	// ---- A carrier dying with every Pile full

	// Two Piles holding 30 Dirt each, and a goblin holding Dirt on tile (x, y): there is no Pile for it to take the unit to.
	static Simulation EveryPileFull(int x, int y)
	{
		var sim = Warren();
		var s = sim.State;
		foreach (var pile in new[] { 4, 5 })
		{
			Pile(sim, pile, 10);
			s.AddItems(At(s, pile, 10), Material.Dirt, SimState.PileCapacity);
		}
		(s.GoblinX[0], s.GoblinY[0]) = (x, y);
		sim.RecheckReachability();
		return sim;
	}

	static void AssertPilesFull(SimState s)
	{
		foreach (var pile in new[] { 4, 5 })
			Assert.Equal(SimState.PileCapacity, s.StoredCount(At(s, pile, 10), Material.Dirt));
	}

	[Fact]
	public void A_carrier_that_waits_with_every_Pile_full_dies_where_it_stands_and_its_unit_waits_to_be_hauled_when_room_opens()
	{
		var sim = EveryPileFull(10, 10);
		var s = sim.State;
		GoblinTasks.FinishPickUp(s, 0, Material.Dirt);
		RunTicks(sim, 30);
		Assert.Equal(GoblinTask.Carrying, TaskOf(s, 0));

		Assert.True(sim.DamageGoblin(0, HealthRules.GruntHealth, DeathCause.Spike));

		AssertPilesFull(s);
		Assert.Equal(1, s.LooseCount(At(s, s.GoblinX[0], s.GoblinY[0]), Material.Dirt));
		Assert.Null(GoblinTasks.FindViolation(s));

		// With nowhere to go, the unit is no Haul and nobody spins over it.
		RunTicks(sim, 200);
		AssertPilesFull(s);
		Assert.Equal(1, s.LooseCount(At(s, s.GoblinX[0], s.GoblinY[0]), Material.Dirt));
		Assert.Equal(-1, s.GoblinJobTile[1]);

		// Room appears, and the bystander hauls it.
		s.RemoveItems(At(s, 4, 10), Material.Dirt, 1);
		sim.RecheckReachability();
		RunTicks(sim, 400);
		Assert.Equal(0, s.LooseCount(At(s, s.GoblinX[0], s.GoblinY[0]), Material.Dirt));
		AssertPilesFull(s);
	}

	[Fact]
	public void A_carrier_dropping_on_a_full_Pile_dies_and_its_unit_goes_to_the_nearest_tile_that_is_no_full_Pile()
	{
		// Standing on the first Pile, with the second beside it; the free tile nearest both is north of the first.
		var sim = EveryPileFull(4, 10);
		var s = sim.State;
		s.GoblinCarry[0] = (byte)Material.Dirt;
		GoblinTasks.StartDropping(s, 0);
		Assert.Equal(GoblinTask.Dropping, TaskOf(s, 0));

		Assert.True(sim.DamageGoblin(0, HealthRules.GruntHealth, DeathCause.Spike));

		AssertPilesFull(s);
		Assert.Equal(1, s.LooseCount(At(s, 4, 9), Material.Dirt));
		Assert.Equal(1, Units(s, Material.Dirt) - 2 * SimState.PileCapacity);
		Assert.Null(GoblinTasks.FindViolation(s));
		RunTicks(sim, 200);
		AssertPilesFull(s);
		Assert.Equal(1, s.LooseCount(At(s, 4, 9), Material.Dirt));
	}
}
