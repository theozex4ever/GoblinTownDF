namespace Goblins.Sim;

// Building and re-arming Spikes: an ordinary Job at the Spike tile, offered while a Pile in reach holds a Stone for it. The goblin walks
// to the nearest Pile with Stone, takes one, carries it to the tile and sets it. Nothing but the Spike tile is claimed. The Task
// transitions are GoblinTasks'; this is the offering and the walking. Stepping onto an armed one, on any errand, is Enter's.
public sealed partial class JobSystem
{
	// This tick's events, for a goblin that springs a Spike deep inside its walk.
	List<SimEvent> _events = [];

	/// <summary>
	/// The one way a walking goblin reaches a new tile, so that an armed Spike there springs on it. False when that killed it, which the
	/// caller must not then give anything more to do.
	/// </summary>
	bool Enter(SimState s, int goblin, int tile)
	{
		var layer = s.Width * s.Height;
		s.GoblinX[goblin] = tile % s.Width;
		s.GoblinY[goblin] = tile / s.Width % s.Height;
		s.GoblinZ[goblin] = tile / layer;
		if (s.SpikeAt(tile) != SpikeState.Armed || s.Rng.NextInt(SpikeRules.FriendlyAccidentOdds) != 0)
			return true;
		if (!SpikeRules.Spring(s, tile))
			return true;
		_events.Add(new GoblinSpiked(goblin, tile));
		return !DamageGoblin(s, goblin, SpikeRules.Damage, DeathCause.Spike, _events);
	}

	// Per region (index 0 is no region), the stored Stone that no Spike's builder is already on the way to take. Filled by CountStone.
	int[] _freeStone = [];

	void CountStone(SimState s)
	{
		if (_freeStone.Length != s.GoblinCapacity + 1)
			_freeStone = new int[s.GoblinCapacity + 1];
		Array.Clear(_freeStone);
		for (var tile = 0; tile < s.Piles.Length; tile++)
			_freeStone[s.HaulRegion[tile]] += s.StoredCount(tile, Material.Stone);
		for (var g = 0; g < s.GoblinCount; g++)
			if (GoblinTasks.IsStoneFetchTask((GoblinTask)s.GoblinTask[g]))
				_freeStone[s.HaulRegion[s.GoblinJobTile[g]]]--;
	}

	bool IsSpikeOffered(SimState s, int tile)
	{
		var region = s.HaulRegion[tile];
		// Not while loose items lie on the tile: they are Hauled off first, so that no one sets a Spike on top of them.
		return region != 0 && SpikeRules.WantsStone(s, tile) && s.LooseTotal(tile) == 0 && _freeStone[region] > 0 && !IsClaimed(s, tile, JobKind.Spike);
	}

	// Walks to the nearest Pile tile holding Stone, found afresh at every step. With none left in reach the goblin gives the Job up.
	void ToStone(SimState s, int goblin)
	{
		if (!StepDue(s, goblin))
			return;

		ClearGoals();
		for (var tile = 0; tile < s.Piles.Length; tile++)
			if (s.StoredCount(tile, Material.Stone) > 0)
				AddGoal(tile, tile);
		switch (MoveToward(s, goblin))
		{
			case Move.NoPath:
				GoblinTasks.Release(s, goblin);
				break;
			case Move.Here:
			case Move.Arrived:
				GoblinTasks.StartTakingStone(s, goblin);
				break;
		}
	}

	// The unit leaves its Pile as the taking ends. A Pile that was full of Stone has room again, and whoever else was taking the last unit is freed.
	void TakeStone(SimState s, int goblin)
	{
		if (!GoblinTasks.WorkTick(s, goblin))
			return;

		var tile = s.TileIndex(s.GoblinX[goblin], s.GoblinY[goblin], s.GoblinZ[goblin]);
		if (s.StoredCount(tile, Material.Stone) == 0)
		{
			GoblinTasks.Release(s, goblin);
			return;
		}

		var wasFull = !s.PileHasRoom(tile, Material.Stone);
		s.RemoveItems(tile, Material.Stone, 1);
		GoblinTasks.FinishTakeStone(s, goblin);
		RoomRules.Settle(s);
		if (wasFull)
			RecheckReachability(s);
	}

	// Walks the Stone to the claimed Spike tile. With no way there, or items put down on it since the claim, it goes back to a Pile: a Spike is
	// not set on top of loose items.
	void BringStone(SimState s, int goblin)
	{
		if (!StepDue(s, goblin))
			return;

		var tile = s.GoblinJobTile[goblin];
		if (s.LooseTotal(tile) > 0)
		{
			GoblinTasks.ResumeCarrying(s, goblin);
			return;
		}

		ClearGoals();
		AddGoal(tile, tile, JobKind.Spike);
		switch (MoveToward(s, goblin))
		{
			case Move.NoPath:
				GoblinTasks.ResumeCarrying(s, goblin);
				break;
			case Move.Here:
			case Move.Arrived:
				GoblinTasks.StartSettingSpike(s, goblin);
				break;
		}
	}

	void SetSpike(SimState s, int goblin)
	{
		// Items put down on the tile while the Stone is being set are Hauled off first, and the Stone goes back to a Pile.
		if (s.LooseTotal(s.GoblinJobTile[goblin]) > 0)
		{
			GoblinTasks.ResumeCarrying(s, goblin);
			return;
		}

		if (GoblinTasks.SetTick(s, goblin))
			GoblinTasks.FinishSpike(s, goblin);
	}
}
