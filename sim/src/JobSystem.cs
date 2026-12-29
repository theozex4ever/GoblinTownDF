namespace Goblins.Sim;

/// <summary>
/// The global job list and the goblins that work it. A designated tile is a dig Job, a tile with a loose
/// unit is a Haul Job, an untended farm tile is a Tend Job and a tile holding Fungus is a Brew Job while a Brewery tile and Grog storage are in reach. An idle goblin claims the nearest one of any kind by path length (ties go to the
/// lowest tile index). A Spike that is designated or sprung is a Job too, while a Pile in reach holds Stone (see JobSystem.Spikes.cs). It walks to a tile it can dig from and digs, or walks to the unit, picks it up (5 ticks),
/// carries it to the nearest Pile tile with room for its material and drops it (5 ticks); with no such tile it waits holding
/// the unit; or walks to the Grub Pit tile and tends it (20 ticks), which starts the tile spawning Grub; or walks to the Fungus, takes a unit (5 ticks),
/// brings it to a free Brewery tile and brews it (20 ticks, which only count while a Pile in reach has room for the Grog) into one Grog, loose on that tile. A goblin with no reachable Job wanders instead.
/// A goblin with a Craving for Grub or Grog that can reach a unit of it drops everything and goes to eat or drink it, whatever
/// it was doing. A Craving for Sleep seeks a tile with no sleeper: the nearest reachable Sleeping Heap tile, else its own tile, else the
/// nearest reachable walkable tile; with none free it waits in AwaitingBed, restoring nothing, and a lower Grub or Grog Craving can
/// pull it away. With several Cravings the lowest meter wins (Grub, then Grog, then Sleep on a tie), and a Craving with no unit in
/// reach does not count. A goblin at Sleep 0 collapses whatever else it was doing: it sleeps on its own tile if no goblin sleeps
/// there, otherwise walks to the nearest tile without a sleeper, or waits in AwaitingBed when there is none. A Grunt with a Hero near
/// flees before any of this (see <see cref="FleeRules"/>).
/// Loops over the state arrays; the only memory it owns is reused scratch lists.
/// </summary>
public sealed partial class JobSystem
{
	/// <summary>A wander ends at most this many tiles away on each axis.</summary>
	public const int WanderRadius = 4;
	// Random targets tried per wander before the goblin gives up and pauses again.
	const int WanderAttempts = 8;

	// The kinds of Job on the one list. Goals that belong to no Job (a meal, a drop-off) are filed as Dig and never read back.
	enum JobKind
	{
		Dig,
		Haul,
		Tend,
		Brew,
		Spike,
		DisposeCorpse,
	}

	readonly IPathfinder _pathfinder;
	readonly List<int> _path = [];
	readonly List<int> _goals = [];
	readonly List<int> _goalJobs = [];
	// Parallel to _goals while a claim is being weighed: which kind of Job the goal belongs to.
	readonly List<JobKind> _goalKinds = [];
	readonly List<int> _starts = [];
	byte[] _reached = [];
	// Per region (index 0 is no region), the Brewery tiles no goblin is Bringing Fungus to or Brewing at, and the goblins who have
	// claimed Fungus to brew and will take one. Filled by CountBreweries.
	int[] _freeBreweries = [];
	int[] _gatherers = [];

	public JobSystem(IPathfinder pathfinder)
	{
		_pathfinder = pathfinder;
	}

	/// <summary>Designates the rectangle, skipping tiles that cannot take it or are already designated.</summary>
	public void Designate(SimState s, Designate command)
	{
		if (command.Kind is not (DesignationKind.Dig or DesignationKind.DigStairs))
			throw new ArgumentOutOfRangeException(nameof(command), command.Kind, "Only Dig and Dig stairs can be designated.");
		if (!TryClip(s, command.Z, command.X0, command.Y0, command.X1, command.Y1, out var x0, out var y0, out var x1, out var y1))
			return;
		var designated = false;
		var spiked = false;
		for (var y = y0; y <= y1; y++)
		for (var x = x0; x <= x1; x++)
		{
			var tile = s.TileIndex(x, y, command.Z);
			if (s.DesignationAt(tile) == DesignationKind.None
				&& TileRules.CanDesignate(command.Kind, s.KindAt(tile))
				&& MaterialRules.DigTicks(s.MaterialAt(tile)) > 0)
			{
				s.Designations[tile] = (byte)command.Kind;
				designated = true;
				// Stairs over a Spike: the Spike goes now, with an armed one's Stone left loose, rather than being built or kept only to be dug out.
				if (s.SpikeAt(tile) != SpikeState.None)
				{
					SpikeRules.Clear(s, tile);
					spiked = true;
				}
			}
		}

		// Whoever was building a Spike that is gone is freed, or carries its Stone back to a Pile.
		if (spiked)
			RoomRules.Settle(s);
		if (designated)
			RecheckReachability(s);
	}

	/// <summary>
	/// Rebuilds <see cref="SimState.Reachable"/>, <see cref="SimState.HaulReachable"/> and <see cref="SimState.HaulRegion"/> from the tiles, designations and
	/// goblin positions, and <see cref="SimState.StorageRoom"/> from each region's Piles and their counts.
	/// Runs once when a tile is dug, when a Designation is made, when a Pile is painted or removed, when a drop takes a
	/// Pile tile's last slot of a material, and when a sim is built, and never on a tick that did none of those. Anything else that opens a path or adds a Designation calls this too, through
	/// <see cref="Simulation.RecheckReachability"/>. Cancellation needs no flood: IsReachable checks that
	/// the Designation still exists.
	/// </summary>
	public void RecheckReachability(SimState s)
	{
		var tiles = s.TileKinds.Length;
		if (s.Reachable.Length != tiles)
			s.Reachable = new byte[tiles];
		if (_reached.Length != tiles)
			_reached = new byte[tiles];

		// Goblins never leave the region they stand in, so what they can reach only changes when a tile does or a goblin
		// dies. Each region is flooded from its first living goblin and numbered, so a unit is only offered storage its own region's goblins can reach.
		if (s.HaulRegion.Length != tiles)
			s.HaulRegion = new ushort[tiles];
		Array.Clear(s.HaulRegion);
		// One region at most per living goblin.
		if (s.StorageRoom.Length != s.GoblinCapacity * SimState.CountedMaterials)
			s.StorageRoom = new byte[s.GoblinCapacity * SimState.CountedMaterials];
		Array.Clear(s.StorageRoom);
		var regions = 0;
		for (var g = 0; g < s.GoblinCount; g++)
		{
			if (s.IsDead(g))
				continue;
			var start = s.TileIndex(s.GoblinX[g], s.GoblinY[g], s.GoblinZ[g]);
			if (s.HaulRegion[start] != 0)
				continue;
			regions++;
			_starts.Clear();
			_starts.Add(start);
			_pathfinder.FloodReachable(s, System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_starts), _reached);
			for (var tile = 0; tile < tiles; tile++)
				if (_reached[tile] != 0)
					// A region per living goblin at most, so far fewer than a ushort holds on any map; a map or a warren that outgrew it would fail here, loudly.
					s.HaulRegion[tile] = checked((ushort)regions);
		}

		for (var tile = 0; tile < tiles; tile++)
		{
			if (s.HaulRegion[tile] == 0 || !s.IsPile(tile))
				continue;
			for (var material = Material.Dirt; (int)material <= SimState.CountedMaterials; material++)
				if (s.PileHasRoom(tile, material))
					s.StorageRoom[(s.HaulRegion[tile] - 1) * SimState.CountedMaterials + (int)material - 1] = 1;
		}

		if (s.HaulReachable.Length != tiles)
			s.HaulReachable = new byte[tiles];
		for (var tile = 0; tile < tiles; tile++)
		{
			s.HaulReachable[tile] = (byte)(s.HaulRegion[tile] != 0 && s.LooseMaterial(tile) != Material.None ? 1 : 0);
			s.Reachable[tile] = 0;
			if (s.DesignationAt(tile) == DesignationKind.None)
				continue;

			ClearGoals();
			AddStandingTiles(s, tile);
			foreach (var stand in _goals)
				if (s.HaulRegion[stand] != 0)
				{
					s.Reachable[tile] = 1;
					break;
				}
		}
	}

	/// <summary>
	/// Cancels the Designations in the rectangle, skipping tiles that have none. A cancelled tile loses its
	/// dig progress, and a goblin working it is freed to claim its next Job.
	/// </summary>
	public void Cancel(SimState s, CancelDesignation command)
	{
		if (!TryClip(s, command.Z, command.X0, command.Y0, command.X1, command.Y1, out var x0, out var y0, out var x1, out var y1))
			return;
		for (var y = y0; y <= y1; y++)
		for (var x = x0; x <= x1; x++)
		{
			var tile = s.TileIndex(x, y, command.Z);
			if (s.DesignationAt(tile) == DesignationKind.None)
				continue;

			s.Designations[tile] = (byte)DesignationKind.None;
			s.DigProgress[tile] = 0;
			for (var g = 0; g < s.GoblinCount; g++)
				if (s.GoblinJobTile[g] == tile && GoblinTasks.IsDigTask((GoblinTask)s.GoblinTask[g]))
					GoblinTasks.Release(s, g);
		}
	}

	/// <summary>
	/// Clips the rectangle to the map, corners in any order. False when it lies wholly off the map, which
	/// covers nothing rather than the edge row. Throws if the level is off the map.
	/// </summary>
	internal static bool TryClip(SimState s, int z, int cx0, int cy0, int cx1, int cy1, out int x0, out int y0, out int x1, out int y1)
	{
		if (z < 0 || z >= s.Depth)
			throw new ArgumentOutOfRangeException(nameof(z), z, "Level is off the map.");

		x0 = Math.Max(Math.Min(cx0, cx1), 0);
		x1 = Math.Min(Math.Max(cx0, cx1), s.Width - 1);
		y0 = Math.Max(Math.Min(cy0, cy1), 0);
		y1 = Math.Min(Math.Max(cy0, cy1), s.Height - 1);
		return x0 <= x1 && y0 <= y1;
	}

	public void Step(SimState s, List<SimEvent> events)
	{
		_events = events;
		// Every fight stage whose clock has run out ends before any goblin takes its turn, so that no goblin's index decides whether a scuffle finished.
		EndDueFights(s);
		for (var g = 0; g < s.GoblinCount; g++)
		{
			if (s.IsDead(g))
				continue;
			// A Craving comes before any Job, and before a Starving goblin sits a tick out. Eating, drinking, sleeping and shirking are not slowed.
			_bedMemo = null;
			// A Grunt with a Hero close by runs, and leaves its Cravings and its Chaos for later.
			if (TryFlee(s, g))
				continue;
			// A Brute with a Hero to go after has no time for Cravings or Chaos.
			if (TryAttack(s, g))
			{
				Attack(s, g);
				continue;
			}
			TryCraving(s, g);
			TryActOut(s, g, events);
			var task = (GoblinTask)s.GoblinTask[g];
			// A scuffle and its recovery are not walked and not slowed: their clocks are the sim's. A pursuit slows only its walking.
			if (task is GoblinTask.Scuffling or GoblinTask.Scuffled or GoblinTask.Recovering)
				continue;
			if (task == GoblinTask.Pursuing)
			{
				Pursue(s, g, events);
				continue;
			}
			if (!GoblinTasks.IsConsumingTask(task) && task is not (GoblinTask.Sleeping or GoblinTask.Shirking or GoblinTask.Pilfering or GoblinTask.Scoffing or GoblinTask.Stalled)
				&& !NeedRules.ActsThisTick(s.GoblinGrub[g], s.Tick))
				continue;

			// Posted Brutes patrol between Needs and fights, leaving civilian work to the rest of the warren.
			if (task is GoblinTask.Idle or GoblinTask.Wandering && TryPatrol(s, g))
				continue;

			// An idle or wandering goblin takes any Job it can reach; with none, it wanders on.
			if (task is GoblinTask.Idle or GoblinTask.Wandering && !TryClaim(s, g))
			{
				Wander(s, g);
				continue;
			}

			// One action per tick: arriving spends the tick, so the work starts on the next one. A goblin that
			// carries a unit is never offered a new Job, whatever becomes reachable.
			switch ((GoblinTask)s.GoblinTask[g])
			{
				case GoblinTask.Walking:
				case GoblinTask.Digging:
					var job = s.GoblinJobTile[g];
					if (s.DesignationAt(job) == DesignationKind.None)
						GoblinTasks.Release(s, g);
					else if ((GoblinTask)s.GoblinTask[g] == GoblinTask.Walking)
						Walk(s, g, job);
					else
						Dig(s, g, job, events);
					break;
				case GoblinTask.Approaching:
				case GoblinTask.Tending:
					Tend(s, g);
					break;
				case GoblinTask.Gathering:
					Gather(s, g);
					break;
				case GoblinTask.Taking:
					Take(s, g);
					break;
				case GoblinTask.Bringing:
					Bring(s, g);
					break;
				case GoblinTask.Brewing:
					Brew(s, g);
					break;
				case GoblinTask.ToStone:
					ToStone(s, g);
					break;
				case GoblinTask.TakingStone:
					TakeStone(s, g);
					break;
				case GoblinTask.BringingStone:
					BringStone(s, g);
					break;
				case GoblinTask.SettingSpike:
					SetSpike(s, g);
					break;
				case GoblinTask.ToCorpse:
				case GoblinTask.ClearingCorpse:
					ClearCorpse(s, g);
					break;
				case GoblinTask.Fetching:
					Fetch(s, g);
					break;
				case GoblinTask.PickingUp:
					PickUp(s, g);
					break;
				case GoblinTask.Carrying:
					Carry(s, g);
					break;
				case GoblinTask.Dropping:
					Drop(s, g);
					break;
				case GoblinTask.Seeking:
				case GoblinTask.SeekingGrog:
					Seek(s, g);
					break;
				case GoblinTask.Eating:
				case GoblinTask.Drinking:
					Consume(s, g, events);
					break;
				case GoblinTask.Shirking:
					if (GoblinTasks.ShirkTick(s, g))
						GoblinTasks.FinishShirk(s, g);
					break;
				case GoblinTask.Sneaking:
					Sneak(s, g);
					break;
				case GoblinTask.Pilfering:
					Pilfer(s, g, events);
					break;
				case GoblinTask.MakingOff:
					MakeOff(s, g);
					break;
				case GoblinTask.Scoffing:
					Scoff(s, g);
					break;
				case GoblinTask.Stalled:
					Stall(s, g);
					break;
				case GoblinTask.SeekingHeap:
				case GoblinTask.AwaitingBed:
					SeekHeap(s, g);
					break;
				case GoblinTask.Sleeping:
					GoblinTasks.SleepTick(s, g);
					break;
			}
		}
	}

	// A goblin at Sleep 0 collapses at once, whatever it is doing, so long as it has somewhere to put down what it carries.
	// Otherwise a goblin with a Craving drops its Job at once when it can meet it: it can reach a unit of what it craves, Pile or loose,
	// or the Craving is for Sleep, which always can be met. The lowest meter is tried first (Grub, then Grog, then Sleep on a tie)
	// and a Craving that cannot be met is passed over for the next. Anything carried is put down first, where a legal drop is found;
	// a carrier with nowhere to put its unit keeps working, and a collapse waits for such a place. With nothing to do nothing
	// happens, and the goblin looks again next tick, which is how it notices supply or reachability changing. A goblin already
	// satisfying a Need finishes it before it considers another.
	void TryCraving(SimState s, int goblin)
	{
		var task = (GoblinTask)s.GoblinTask[goblin];
		if (s.GoblinSleep[goblin] == 0 && task != GoblinTask.Sleeping)
		{
			TryMeet(s, goblin, Need.Sleep, collapse: true);
			return;
		}
		if (GoblinTasks.IsSatisfyingTask(task) && task != GoblinTask.AwaitingBed)
			return;

		var passedOver = 0;
		for (var need = NeedRules.LeadingCraving(s.GoblinGrub[goblin], s.GoblinGrog[goblin], s.GoblinSleep[goblin]);
			need != Need.None;
			need = NeedRules.LeadingCraving(s.GoblinGrub[goblin], s.GoblinGrog[goblin], s.GoblinSleep[goblin], passedOver))
		{
			if (TryMeet(s, goblin, need, collapse: false))
				return;
			passedOver |= NeedRules.Bit(need);
		}
	}

	// A goblin with enough Chaos and no cooldown stops what it is doing and acts out, once its Craving has had its chance: this runs after
	// TryCraving, so a goblin that set out to meet a Need is satisfying one and is not eligible, and Collapse (which a goblin that can set down its
	// unit always makes) has already put it to sleep. Anything carried is put down by the same legal-drop rule as for a Craving; with no legal place the
	// goblin keeps its unit and its work, and looks again next tick. Shirking is always an option, a fight is one while a target is in reach and theft is one while a Pile
	// holding Grub or Grog and a tile to consume it on are; the choice is drawn from s.Rng with equal chance among those there are, and when only shirking is, nothing is drawn.
	void TryActOut(SimState s, int goblin, List<SimEvent> events)
	{
		if (!ChaosSystem.CanActOut(s, goblin))
			return;

		var carried = (Material)s.GoblinCarry[goblin];
		var dropTile = -1;
		if (carried != Material.None && !TryFindDropTile(s, goblin, carried, out dropTile))
			return;

		// The options, in this order: shirking always, a fight while a target is in reach, theft while a source and a destination are.
		var fight = TryFindTarget(s, goblin, out var target);
		var theft = TryFindTheft(s, goblin, out var source, out var supply, out var destination);
		var options = 1 + (fight ? 1 : 0) + (theft ? 1 : 0);
		var pick = options == 1 ? 0 : s.Rng.NextInt(options);
		if (pick == 0)
		{
			GoblinTasks.BeginShirk(s, goblin, dropTile);
			events.Add(new ShirkStarted(goblin));
		}
		else if (fight && pick == 1)
			GoblinTasks.BeginPursuit(s, goblin, target, dropTile);
		else
		{
			var here = s.TileIndex(s.GoblinX[goblin], s.GoblinY[goblin], s.GoblinZ[goblin]);
			GoblinTasks.BeginTheft(s, goblin, source, supply, destination, dropTile, atSource: here == source);
		}
		// The unit put down is a new loose Haul, or has taken a Pile tile's last slot of its material.
		if (carried != Material.None)
			RecheckReachability(s);
	}

	// True when the goblin set out to meet the Need: for a unit of Grub or Grog, or for a bed (a tile with no sleeper on it: the nearest free Heap,
	// else the floor under it, else the nearest free tile; with none in reach it waits). A collapse looks for the nearest free tile of any kind.
	bool TryMeet(SimState s, int goblin, Need need, bool collapse)
	{
		var supply = NeedRules.SupplyOf(need);
		var start = s.TileIndex(s.GoblinX[goblin], s.GoblinY[goblin], s.GoblinZ[goblin]);
		var task = (GoblinTask)s.GoblinTask[goblin];
		// Whether the goblin already has what it needs where it stands: a unit underfoot, or a bed (a tile with no sleeper).
		bool here;
		var bed = Bed.Here;
		if (supply != Material.None)
		{
			ClearGoals();
			AddSupplyGoals(s, supply, start);
			if (_goals.Count == 0
				|| !_pathfinder.TryFindPath(s, start, System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_goals), _path, out _))
				return false;
			here = _path.Count == 0;
		}
		else
		{
			bed = FindBed(s, goblin, collapse);
			here = bed == Bed.Here;
			// A goblin already on its way to bed, or waiting for one, keeps doing so: its goal is found afresh each step.
			if (bed == Bed.None && task == GoblinTask.AwaitingBed
				|| bed == Bed.Elsewhere && task == GoblinTask.SeekingHeap)
			{
				// Nothing has changed by the time SeekHeap runs this same turn, so it takes this scan's answer instead of making its own.
				_bedMemo = new BedMemo(goblin, collapse, bed, bed == Bed.Elsewhere ? _path[0] : -1, bed == Bed.Elsewhere ? _path.Count : 0);
				return true;
			}
		}

		var carried = (Material)s.GoblinCarry[goblin];
		var dropTile = -1;
		if (carried != Material.None && !TryFindDropTile(s, goblin, carried, out dropTile))
			return false;

		var bedTask = bed switch { Bed.Here => GoblinTask.Sleeping, Bed.Elsewhere => GoblinTask.SeekingHeap, _ => GoblinTask.AwaitingBed };
		if (collapse)
			GoblinTasks.BeginCollapse(s, goblin, dropTile, bedTask);
		else if (supply == Material.None)
			GoblinTasks.BeginSleep(s, goblin, dropTile, bedTask);
		else
			GoblinTasks.BeginSeek(s, goblin, dropTile, eating: here, supply);
		// The unit put down is a new loose Haul, or has taken a Pile tile's last slot of its material.
		if (carried != Material.None)
			RecheckReachability(s);
		return true;
	}

	// Where a carried unit lands: the Pile tile underfoot if it has room, the goblin's own tile if that is not a Pile,
	// otherwise the nearest walkable tile that can legally take it (a Pile tile with room, or any tile that is not a
	// Pile), by path length, ties to the lowest tile index. False when no such tile is in reach.
	bool TryFindDropTile(SimState s, int goblin, Material material, out int tile)
	{
		var here = s.TileIndex(s.GoblinX[goblin], s.GoblinY[goblin], s.GoblinZ[goblin]);
		if (!s.IsPile(here) || s.PileHasRoom(here, material))
		{
			tile = here;
			return true;
		}

		ClearGoals();
		for (var candidate = 0; candidate < s.Piles.Length; candidate++)
			if (candidate != here && TileRules.IsWalkable(s.KindAt(candidate))
				&& (!s.IsPile(candidate) || s.PileHasRoom(candidate, material)))
				AddGoal(candidate, candidate);
		if (!_pathfinder.TryFindPath(s, here, System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_goals), _path, out var goalIndex))
		{
			tile = -1;
			return false;
		}
		tile = _goals[goalIndex];
		return true;
	}

	// Every tile holding a unit of the supply (Grub or Grog), stored or loose, as a goal. Goals go in tile order, so a tie goes to the lowest tile index.
	// A unit lying on an armed Spike is no goal: reaching it springs the Spike, unless the goblin already stands there (it has just set it).
	void AddSupplyGoals(SimState s, Material supply, int standing)
	{
		for (var tile = 0; tile < s.Piles.Length; tile++)
			if (s.ItemCount(tile, supply) > 0 && (tile == standing || s.SpikeAt(tile) != SpikeState.Armed))
				AddGoal(tile, tile);
	}

	enum Bed
	{
		/// <summary>No tile with no sleeper on it is in reach.</summary>
		None,
		/// <summary>The goblin's own tile is the bed it wants.</summary>
		Here,
		/// <summary>A bed is in reach elsewhere; <c>_goals</c> holds the goals it was found among.</summary>
		Elsewhere,
	}

	// Which tile the goblin should lie down on now, by path length, ties to the lowest tile index. A Craving seeks the nearest Heap tile with no
	// sleeper (its own tile included); with none, its own tile if no one sleeps there; otherwise the nearest walkable tile with no sleeper. A collapse skips
	// the Heap step. Nothing is reserved: whoever lies down first has the tile, and everyone else looks again.
	Bed FindBed(SimState s, int goblin, bool collapse)
	{
		var start = s.TileIndex(s.GoblinX[goblin], s.GoblinY[goblin], s.GoblinZ[goblin]);
		MarkSleepers(s, goblin);
		try
		{
			if (!collapse)
			{
				ClearGoals();
				for (var tile = 0; tile < s.Rooms.Length; tile++)
					if (s.Rooms[tile] == (byte)RoomKind.SleepingHeap && _sleeperTiles[tile] == 0)
						AddGoal(tile, tile);
				// A Heap is only a better bed: with the floor on offer it is not worth a Spike.
				if (_goals.Count > 0
					&& _pathfinder.TryFindPath(s, start, System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_goals), _path, out _, SpikeRouting.NeverCross))
					return _path.Count == 0 ? Bed.Here : Bed.Elsewhere;
			}

			if (_sleeperTiles[start] == 0)
				return Bed.Here;

			ClearGoals();
			for (var tile = 0; tile < s.Rooms.Length; tile++)
				if (_sleeperTiles[tile] == 0 && TileRules.IsWalkable(s.KindAt(tile)))
					AddGoal(tile, tile);
			return _goals.Count > 0
				&& _pathfinder.TryFindPath(s, start, System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_goals), _path, out _)
				? Bed.Elsewhere : Bed.None;
		}
		finally
		{
			UnmarkSleepers(s, goblin);
		}
	}

	// One goblin's FindBed answer for its own turn: the goblin, whether it was a collapse, the bed, and the first step and length of the path to it.
	// Set by TryMeet and consumed by SeekHeap in the same turn, then dropped at the start of the next goblin's turn; it never outlives a turn or enters a save.
	readonly record struct BedMemo(int Goblin, bool Collapse, Bed Bed, int Next, int PathLength);

	BedMemo? _bedMemo;

	byte[] _sleeperTiles = [];

	// Marks the tile of every sleeping goblin but this one, so FindBed reads "has a sleeper" in one lookup.
	void MarkSleepers(SimState s, int except)
	{
		if (_sleeperTiles.Length != s.Rooms.Length)
			_sleeperTiles = new byte[s.Rooms.Length];
		for (var g = 0; g < s.GoblinCount; g++)
			if (g != except && (GoblinTask)s.GoblinTask[g] == GoblinTask.Sleeping)
				_sleeperTiles[s.TileIndex(s.GoblinX[g], s.GoblinY[g], s.GoblinZ[g])] = 1;
	}

	void UnmarkSleepers(SimState s, int except)
	{
		for (var g = 0; g < s.GoblinCount; g++)
			if (g != except && (GoblinTask)s.GoblinTask[g] == GoblinTask.Sleeping)
				_sleeperTiles[s.TileIndex(s.GoblinX[g], s.GoblinY[g], s.GoblinZ[g])] = 0;
	}

	// Walks toward the bed found afresh at every step, so a Heap painted or removed on the way, or a tile taken by a sleeper, changes the goal.
	// The goblin lies down once its own tile is the bed. With none in reach it waits where it stands (AwaitingBed), restoring no Sleep, and looks
	// again every tick. A Sleep of 0 is a collapse, which takes the nearest free tile of any kind.
	void SeekHeap(SimState s, int goblin)
	{
		var task = (GoblinTask)s.GoblinTask[goblin];
		if (task == GoblinTask.SeekingHeap && !StepDue(s, goblin))
			return;

		var collapse = s.GoblinSleep[goblin] == 0;
		BedMemo? memo = _bedMemo is { } m && m.Goblin == goblin && m.Collapse == collapse ? m : null;
		_bedMemo = null;
		switch (memo?.Bed ?? FindBed(s, goblin, collapse))
		{
			case Bed.Here:
				GoblinTasks.StartSleeping(s, goblin);
				break;
			case Bed.None:
				GoblinTasks.WaitForBed(s, goblin);
				break;
			default:
				GoblinTasks.WalkToBed(s, goblin);
				// FindBed has just found the way to the nearest bed (_path), or the memo has its first step: take it rather than search again.
				var next = memo?.Next ?? _path[0];
				var pathLength = memo?.PathLength ?? _path.Count;
				if (Enter(s, goblin, next) && pathLength == 1)
					GoblinTasks.StartSleeping(s, goblin);
				break;
		}
	}

	// Walks toward the nearest unit of what the goblin seeks, found afresh at every step so a unit eaten, drunk or hauled off
	// changes the goal. The goblin eats or drinks once it stands on one. With none left in reach it gives up and goes back to its work.
	void Seek(SimState s, int goblin)
	{
		if (!StepDue(s, goblin))
			return;

		var task = (GoblinTask)s.GoblinTask[goblin];
		ClearGoals();
		AddSupplyGoals(s, GoblinTasks.SupplyOf(task), s.TileIndex(s.GoblinX[goblin], s.GoblinY[goblin], s.GoblinZ[goblin]));
		switch (MoveToward(s, goblin))
		{
			case Move.NoPath:
				GoblinTasks.Release(s, goblin);
				break;
			case Move.Here:
			case Move.Arrived:
				if (task == GoblinTask.Seeking)
					GoblinTasks.StartEating(s, goblin);
				else
					GoblinTasks.StartDrinking(s, goblin);
				break;
		}
	}

	// The unit is consumed as the meal or drink ends, so when two goblins take the last one the first to finish has it. Settle
	// frees the other, which finds it gone and looks again. A Pile tile that was full of the material has room again.
	void Consume(SimState s, int goblin, List<SimEvent> events)
	{
		if (!GoblinTasks.EatTick(s, goblin))
			return;

		var tile = s.TileIndex(s.GoblinX[goblin], s.GoblinY[goblin], s.GoblinZ[goblin]);
		var task = (GoblinTask)s.GoblinTask[goblin];
		var supply = GoblinTasks.SupplyOf(task);
		var wasFull = s.IsPile(tile) && !s.PileHasRoom(tile, supply);
		if (task == GoblinTask.Eating)
			GoblinTasks.FinishEating(s, goblin);
		else
			GoblinTasks.FinishDrinking(s, goblin);
		// A Haul this meal cancels annoys the hauler it displaces; no other cancellation does.
		RoomRules.Settle(s, events, consumedTile: tile);
		if (wasFull)
			RecheckReachability(s);
	}

	// Claims the nearest reachable Job of either kind: dig goals are the tiles a goblin can dig from, haul goals are
	// the loose units themselves. Goals go in tile order, so a tie goes to the lowest tile index.
	bool TryClaim(SimState s, int goblin)
	{
		ClearGoals();
		CountBreweries(s);
		CountStone(s);
		for (var tile = 0; tile < s.Designations.Length; tile++)
		{
			if (s.IsReachable(tile) && !IsClaimed(s, tile, JobKind.Dig))
				AddStandingTiles(s, tile);
			if (s.IsHaulReachable(tile) && !IsClaimed(s, tile, JobKind.Haul))
				AddGoal(tile, tile, JobKind.Haul);
			// A Grub Pit tile some goblin can path to; the pathfinder weighs the walk for this goblin.
			if (s.HaulRegion[tile] != 0 && FarmSystem.IsTendOffered(s, tile) && !IsClaimed(s, tile, JobKind.Tend))
				AddGoal(tile, tile, JobKind.Tend);
			// A tile holding Fungus no one has claimed, with a free Brewery tile and room for the Grog in its region.
			if (IsBrewOffered(s, tile))
				AddGoal(tile, tile, JobKind.Brew);
			// A Spike wanting a Stone that a Pile in its region can still give.
			if (IsSpikeOffered(s, tile))
				AddGoal(tile, tile, JobKind.Spike);
		}

		OfferCorpseJobs(s);
		var start = s.TileIndex(s.GoblinX[goblin], s.GoblinY[goblin], s.GoblinZ[goblin]);
		if (!_pathfinder.TryFindPath(s, start, System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_goals), _path, out var goalIndex))
			return false;

		switch (_goalKinds[goalIndex])
		{
			case JobKind.DisposeCorpse:
				GoblinTasks.BeginCorpseJob(s, goblin, _goalJobs[goalIndex], _path.Count == 0);
				break;
			case JobKind.Haul:
				GoblinTasks.BeginFetch(s, goblin, _goalJobs[goalIndex], pickingUp: _path.Count == 0);
				break;
			case JobKind.Tend:
				GoblinTasks.BeginTend(s, goblin, _goalJobs[goalIndex], tending: _path.Count == 0);
				break;
			case JobKind.Spike:
				GoblinTasks.BeginSpikeJob(s, goblin, _goalJobs[goalIndex]);
				break;
			case JobKind.Brew:
				GoblinTasks.BeginBrew(s, goblin, _goalJobs[goalIndex], taking: _path.Count == 0);
				break;
			default:
				GoblinTasks.BeginJob(s, goblin, _goalJobs[goalIndex], digging: _path.Count == 0);
				break;
		}
		return true;
	}

	void Wander(SimState s, int goblin)
	{
		if ((GoblinTask)s.GoblinTask[goblin] == GoblinTask.Wandering)
		{
			WalkToWanderTile(s, goblin);
			return;
		}

		if (GoblinTasks.CountDownPause(s, goblin))
			StartWander(s, goblin);
	}

	void StartWander(SimState s, int goblin)
	{
		var x = s.GoblinX[goblin];
		var y = s.GoblinY[goblin];
		var z = s.GoblinZ[goblin];
		var start = s.TileIndex(x, y, z);
		for (var attempt = 0; attempt < WanderAttempts; attempt++)
		{
			var tx = x + s.Rng.NextInt(2 * WanderRadius + 1) - WanderRadius;
			var ty = y + s.Rng.NextInt(2 * WanderRadius + 1) - WanderRadius;
			if ((tx == x && ty == y) || tx < 0 || ty < 0 || tx >= s.Width || ty >= s.Height)
				continue;

			var target = s.TileIndex(tx, ty, z);
			if (!TileRules.IsWalkable(s.KindAt(target)) || !TryFindWanderPath(s, start, target))
				continue;

			GoblinTasks.BeginWander(s, goblin, target);
			return;
		}
	}

	void WalkToWanderTile(SimState s, int goblin)
	{
		if (++s.GoblinStepTicks[goblin] < GoblinTasks.WalkTicksPerTile)
			return;
		s.GoblinStepTicks[goblin] = 0;

		var start = s.TileIndex(s.GoblinX[goblin], s.GoblinY[goblin], s.GoblinZ[goblin]);
		if (!TryFindWanderPath(s, start, s.GoblinWanderTile[goblin]) || _path.Count == 0)
		{
			GoblinTasks.Release(s, goblin);
			return;
		}

		if (Enter(s, goblin, _path[0]) && _path.Count == 1)
			GoblinTasks.Release(s, goblin);
	}

	// Finds the way to a wander target into _path. A wander stays on one level, so a route that
	// leaves the goblin's level (over Stairs) does not count.
	bool TryFindWanderPath(SimState s, int start, int target)
	{
		_goals.Clear();
		_goals.Add(target);
		// Nobody has to wander, so no wander is worth a Spike.
		if (!_pathfinder.TryFindPath(s, start, System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_goals), _path, out _, SpikeRouting.NeverCross))
			return false;

		var layer = s.Width * s.Height;
		foreach (var tile in _path)
			if (tile / layer != start / layer)
				return false;
		return true;
	}

	void Walk(SimState s, int goblin, int job)
	{
		if (!StepDue(s, goblin))
			return;

		ClearGoals();
		AddStandingTiles(s, job);
		switch (MoveToward(s, goblin))
		{
			case Move.NoPath:
			case Move.Here:
				GoblinTasks.Release(s, goblin);
				break;
			case Move.Arrived:
				GoblinTasks.StartDigging(s, goblin);
				break;
		}
	}

	/// <summary>True on the tick a walking goblin is due to take its next step; otherwise it counts the tick.</summary>
	static bool StepDue(SimState s, int goblin)
	{
		if (++s.GoblinStepTicks[goblin] < GoblinTasks.WalkTicksPerTile)
			return false;
		s.GoblinStepTicks[goblin] = 0;
		return true;
	}

	enum Move
	{
		/// <summary>No goal in <c>_goals</c> can be reached.</summary>
		NoPath,
		/// <summary>The goblin already stands on a goal, so it did not move.</summary>
		Here,
		/// <summary>One step along the way; more remain.</summary>
		Moved,
		/// <summary>One step onto the nearest goal.</summary>
		Arrived,
		/// <summary>One step onto an armed Spike that killed the goblin: there is nothing more for it to do.</summary>
		Died,
	}

	/// <summary>Takes one step toward the nearest of the goal tiles in <c>_goals</c>, on any level.</summary>
	Move MoveToward(SimState s, int goblin)
	{
		var start = s.TileIndex(s.GoblinX[goblin], s.GoblinY[goblin], s.GoblinZ[goblin]);
		if (!_pathfinder.TryFindPath(s, start, System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_goals), _path, out _))
			return Move.NoPath;
		if (_path.Count == 0)
			return Move.Here;

		if (!Enter(s, goblin, _path[0]))
			return Move.Died;
		return _path.Count == 1 ? Move.Arrived : Move.Moved;
	}

	// A Tend ends the moment its Job goes: the tile gained loose Grub, or stopped being a Grub Pit that is free to tend. The goblin is
	// freed with no progress, and the Job is offered again whenever it exists again.
	void Tend(SimState s, int goblin)
	{
		var tile = s.GoblinJobTile[goblin];
		if (!FarmSystem.IsTendOffered(s, tile))
		{
			GoblinTasks.Release(s, goblin);
			return;
		}

		if ((GoblinTask)s.GoblinTask[goblin] == GoblinTask.Tending)
		{
			if (!GoblinTasks.TendTick(s, goblin))
				return;
			FarmSystem.StartSpawning(s, tile);
			GoblinTasks.Release(s, goblin);
			return;
		}

		if (!StepDue(s, goblin))
			return;
		ClearGoals();
		AddGoal(tile, tile, JobKind.Tend);
		switch (MoveToward(s, goblin))
		{
			case Move.NoPath:
				GoblinTasks.Release(s, goblin);
				break;
			case Move.Here:
			case Move.Arrived:
				GoblinTasks.StartTending(s, goblin);
				break;
		}
	}

	// Counts, per region, the Brewery tiles no goblin has claimed (not Bringing Fungus to, nor Brewing at) and the goblins who have
	// claimed Fungus to brew and will each need one. A Brew is offered while the first exceeds the second.
	void CountBreweries(SimState s)
	{
		if (_freeBreweries.Length != s.GoblinCapacity + 1)
		{
			_freeBreweries = new int[s.GoblinCapacity + 1];
			_gatherers = new int[s.GoblinCapacity + 1];
		}
		Array.Clear(_freeBreweries);
		Array.Clear(_gatherers);
		for (var tile = 0; tile < s.Rooms.Length; tile++)
			if (s.Rooms[tile] == (byte)RoomKind.Brewery)
				_freeBreweries[s.HaulRegion[tile]]++;
		for (var g = 0; g < s.GoblinCount; g++)
		{
			var task = (GoblinTask)s.GoblinTask[g];
			if (GoblinTasks.IsBreweryTask(task))
				_freeBreweries[s.HaulRegion[s.GoblinJobTile[g]]]--;
			else if (GoblinTasks.IsBrewSourceTask(task))
				_gatherers[s.HaulRegion[s.GoblinJobTile[g]]]++;
		}
	}

	// A Brew Job on a tile: Fungus no one has claimed, a Brewery tile in its region that no brewer has claimed and no gatherer is counting
	// on, and a Pile in its region with room for the Grog. The region is what a goblin who can reach the Fungus can reach.
	bool IsBrewOffered(SimState s, int tile)
	{
		var fungus = s.ItemCount(tile, Material.Fungus);
		if (fungus == 0 || s.SpikeAt(tile) == SpikeState.Armed)
			return false;
		var region = s.HaulRegion[tile];
		return region != 0
			&& _freeBreweries[region] - _gatherers[region] > 0
			&& GoblinTasks.BrewClaimHasUnit(s, tile, s.GoblinCount)
			&& s.HasStorageRoom(tile, Material.Grog);
	}

	// Walks to the claimed Fungus. The walk ends where the Job does: the Fungus gone, no Pile with room for the Grog, or no free Brewery.
	void Gather(SimState s, int goblin)
	{
		if (!StepDue(s, goblin))
			return;

		var tile = s.GoblinJobTile[goblin];
		CountBreweries(s);
		if (s.ItemCount(tile, Material.Fungus) == 0 || s.SpikeAt(tile) == SpikeState.Armed || !s.HasStorageRoom(tile, Material.Grog) || _freeBreweries[s.HaulRegion[tile]] <= 0)
		{
			GoblinTasks.Release(s, goblin);
			return;
		}

		ClearGoals();
		AddGoal(tile, tile, JobKind.Brew);
		switch (MoveToward(s, goblin))
		{
			case Move.NoPath:
				GoblinTasks.Release(s, goblin);
				break;
			case Move.Here:
			case Move.Arrived:
				GoblinTasks.StartTaking(s, goblin);
				break;
		}
	}

	// The unit leaves its tile as the taking ends, when the goblin also claims the nearest free Brewery tile. If the Fungus has gone, or
	// there is nowhere to brew it or put the Grog, the goblin takes nothing and is freed. A Pile that was full of Fungus has room again.
	void Take(SimState s, int goblin)
	{
		if (!GoblinTasks.WorkTick(s, goblin))
			return;

		var tile = s.GoblinJobTile[goblin];
		if (s.ItemCount(tile, Material.Fungus) == 0
			|| !s.HasStorageRoom(tile, Material.Grog)
			|| !TryFindBrewery(s, goblin, out var brewery, out var here))
		{
			GoblinTasks.Release(s, goblin);
			return;
		}

		var wasFull = s.IsPile(tile) && !s.PileHasRoom(tile, Material.Fungus);
		s.RemoveItems(tile, Material.Fungus, 1);
		GoblinTasks.FinishTake(s, goblin, brewery, brewing: here);
		RoomRules.Settle(s);
		if (wasFull)
			RecheckReachability(s);
	}

	// The nearest Brewery tile no brewer has claimed, by path length, ties to the lowest tile index.
	bool TryFindBrewery(SimState s, int goblin, out int tile, out bool here)
	{
		ClearGoals();
		for (var candidate = 0; candidate < s.Rooms.Length; candidate++)
			if (s.Rooms[candidate] == (byte)RoomKind.Brewery && !GoblinTasks.IsBreweryClaimed(s, candidate))
				AddGoal(candidate, candidate, JobKind.Brew);
		var start = s.TileIndex(s.GoblinX[goblin], s.GoblinY[goblin], s.GoblinZ[goblin]);
		if (!_pathfinder.TryFindPath(s, start, System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_goals), _path, out var goalIndex))
		{
			tile = -1;
			here = false;
			return false;
		}
		tile = _goals[goalIndex];
		here = _path.Count == 0;
		return true;
	}

	// Walks the Fungus to the claimed Brewery tile. A way that is gone, or a Brewery that is, leaves it carrying the Fungus to a Pile.
	void Bring(SimState s, int goblin)
	{
		if (!StepDue(s, goblin))
			return;

		var tile = s.GoblinJobTile[goblin];
		ClearGoals();
		AddGoal(tile, tile, JobKind.Brew);
		switch (MoveToward(s, goblin))
		{
			case Move.NoPath:
				GoblinTasks.ResumeCarrying(s, goblin);
				break;
			case Move.Here:
			case Move.Arrived:
				GoblinTasks.StartBrewing(s, goblin);
				break;
		}
	}

	// Twenty working ticks, then the Fungus is one Grog, loose on the Brewery tile. A tick only counts while a Pile in reach has room for
	// the Grog, the test that greys the tile: with none the goblin stands holding its Fungus and the progress waits, and the brew carries
	// on from there when room appears. Room is not reserved, so a Pile that fills after the last working tick leaves the Grog loose.
	// Reachability is derived: a tile some goblin can path to is a Haul as soon as it holds a loose unit.
	void Brew(SimState s, int goblin)
	{
		var tile = s.GoblinJobTile[goblin];
		if (BrewSystem.IsWaiting(s, tile) || !GoblinTasks.BrewTick(s, goblin))
			return;

		GoblinTasks.FinishBrew(s, goblin);
		if (s.HaulRegion[tile] != 0)
			s.HaulReachable[tile] = 1;
	}

	void Fetch(SimState s, int goblin)
	{
		if (!StepDue(s, goblin))
			return;

		// Storage that filled or went since the claim leaves nothing worth the walk.
		if (GoblinTasks.HaulPickup(s, s.GoblinJobTile[goblin]) == Material.None)
		{
			GoblinTasks.Release(s, goblin);
			return;
		}

		ClearGoals();
		AddGoal(s.GoblinJobTile[goblin], s.GoblinJobTile[goblin], JobKind.Haul);
		switch (MoveToward(s, goblin))
		{
			case Move.NoPath:
				GoblinTasks.Release(s, goblin);
				break;
			case Move.Here:
			case Move.Arrived:
				GoblinTasks.StartPickingUp(s, goblin);
				break;
		}
	}

	void PickUp(SimState s, int goblin)
	{
		if (!GoblinTasks.WorkTick(s, goblin))
			return;

		// The unit taken is the first material that has storage to go to and is not Fungus a brewer claimed, so a blocked material waits while another is hauled.
		var tile = s.GoblinJobTile[goblin];
		var material = GoblinTasks.HaulPickup(s, tile);
		if (material == Material.None)
		{
			GoblinTasks.Release(s, goblin);
			return;
		}

		s.RemoveItems(tile, material, 1);
		GoblinTasks.FinishPickUp(s, goblin, material);
		// A goblin eating or drinking the last unit, or gathering the Fungus, has nothing left to take.
		if (material is Material.Grub or Material.Grog or Material.Fungus)
			RoomRules.Settle(s);
	}

	// Walks to the nearest Pile tile with room for the carried material, by path length, ties to the lowest tile index. The
	// route is found afresh at every step, so a Pile painted, removed or filled on the way changes the goal. With no such
	// Pile in reach the goblin keeps its unit and waits where it stands, taking no other Job, and tries again each step.
	void Carry(SimState s, int goblin)
	{
		if (!StepDue(s, goblin))
			return;

		var material = (Material)s.GoblinCarry[goblin];
		ClearGoals();
		for (var tile = 0; tile < s.Piles.Length; tile++)
			if (s.PileHasRoom(tile, material))
				AddGoal(tile, tile);
		switch (MoveToward(s, goblin))
		{
			case Move.Here:
			case Move.Arrived:
				GoblinTasks.StartDropping(s, goblin);
				break;
		}
	}

	// There are no reservations, so room is checked again as the drop completes: the unit is stored if the tile is still a
	// Pile with room for it, and otherwise the goblin keeps it and looks for storage again. The goblin that fills a
	// material's last slot makes every loose unit and carrier of that material wait, so reachability is rebuilt.
	void Drop(SimState s, int goblin)
	{
		if (!GoblinTasks.WorkTick(s, goblin))
			return;

		var tile = s.TileIndex(s.GoblinX[goblin], s.GoblinY[goblin], s.GoblinZ[goblin]);
		var material = (Material)s.GoblinCarry[goblin];
		if (!s.PileHasRoom(tile, material))
		{
			GoblinTasks.ResumeCarrying(s, goblin);
			return;
		}

		GoblinTasks.FinishDrop(s, goblin);
		if (!s.PileHasRoom(tile, material))
			RecheckReachability(s);
	}

	void Dig(SimState s, int goblin, int job, List<SimEvent> events)
	{
		var material = s.MaterialAt(job);
		var progress = ++s.DigProgress[job];
		if (progress < MaterialRules.DigTicks(material))
			return;

		s.TileKinds[job] = (byte)TileRules.DugKind(s.DesignationAt(job));
		s.Designations[job] = (byte)DesignationKind.None;
		s.DigProgress[job] = 0;
		// Only Floor can hold a Room; a Pile's stock stays on the tile, loose.
		var hadRoom = s.RoomAt(job) != RoomKind.None;
		RoomRules.Clear(s, job);
		var hadSpike = s.SpikeAt(job) != SpikeState.None;
		SpikeRules.Clear(s, job);
		s.AddItems(job, material, 1);
		var layer = s.Width * s.Height;
		events.Add(new TileDug(job % s.Width, job / s.Width % s.Height, job / layer, material));
		GoblinTasks.Release(s, goblin);
		if (hadRoom || hadSpike)
			RoomRules.Settle(s);
		RecheckReachability(s);
	}

	// A dig or a Tend is claimed by one goblin; a tile's loose units are claimed one goblin each, so it is claimed once all are.
	static bool IsClaimed(SimState s, int tile, JobKind kind)
	{
		if (kind == JobKind.Haul)
			return GoblinTasks.FetchClaims(s, tile, s.GoblinCount) >= GoblinTasks.HaulClaimable(s, tile);
		for (var g = 0; g < s.GoblinCount; g++)
		{
			var task = (GoblinTask)s.GoblinTask[g];
			if (s.GoblinJobTile[g] == tile && (kind switch
			{
				JobKind.Tend => GoblinTasks.IsTendTask(task),
				JobKind.Spike => GoblinTasks.IsSpikeTask(task),
				JobKind.DisposeCorpse => GoblinTasks.IsCorpseTask(task),
				_ => GoblinTasks.IsDigTask(task),
			}))
				return true;
		}
		return false;
	}

	void ClearGoals()
	{
		_goals.Clear();
		_goalJobs.Clear();
		_goalKinds.Clear();
	}

	void AddGoal(int stand, int job, JobKind kind = JobKind.Dig)
	{
		_goals.Add(stand);
		_goalJobs.Add(job);
		_goalKinds.Add(kind);
	}

	/// <summary>Appends the tiles a goblin can dig <paramref name="tile"/> from (see <see cref="TileRules.CanDigFrom"/>).</summary>
	void AddStandingTiles(SimState s, int tile)
	{
		var designation = s.DesignationAt(tile);
		var width = s.Width;
		var layer = s.Width * s.Height;
		var x = tile % width;
		var y = tile / width % s.Height;
		var z = tile / layer;
		if (x > 0) AddIfStanding(s, tile - 1, tile, designation);
		if (x < width - 1) AddIfStanding(s, tile + 1, tile, designation);
		if (y > 0) AddIfStanding(s, tile - width, tile, designation);
		if (y < s.Height - 1) AddIfStanding(s, tile + width, tile, designation);
		if (z > 0) AddIfStanding(s, tile - layer, tile, designation);
		if (z < s.Depth - 1) AddIfStanding(s, tile + layer, tile, designation);
	}

	void AddIfStanding(SimState s, int stand, int job, DesignationKind designation)
	{
		if (TileRules.CanDigFrom(s, stand, job, designation))
			AddGoal(stand, job);
	}
}
