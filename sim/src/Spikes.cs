namespace Goblins.Sim;

/// <summary>
/// The Spike, P5's one Trap: its numbers, kept together for playtest tuning, and what happens to the tile. A Spike is designated on bare
/// Floor, set there from one Stone off a Pile, fires on the next goblin or Hero to step onto it, and is then Spent until it is re-armed
/// the same way. The goblin's side of building one (the four Tasks) lives in <see cref="GoblinTasks"/> and <see cref="JobSystem"/>.
/// </summary>
public static class SpikeRules
{
	/// <summary>Health a Spike takes off whoever steps onto it, goblin or Hero.</summary>
	public const int Damage = 10;
	/// <summary>Working ticks a goblin spends setting its Stone on the tile.</summary>
	public const int SetTicks = 10;

	/// <summary>Whether a tile's Spike waits for a Stone: designated and not yet built, or sprung.</summary>
	public static bool WantsStone(SimState s, int tile) => s.SpikeAt(tile) is SpikeState.Marked or SpikeState.Spent;

	/// <summary>
	/// True for a Spike that wants a Stone, has no goblin on the Job, and no Pile holding Stone that a goblin can reach together with the
	/// tile: its Job waits, and the view greys it.
	/// </summary>
	public static bool IsWaitingForStone(SimState s, int tile)
	{
		if (!WantsStone(s, tile))
			return false;
		for (var g = 0; g < s.GoblinCount; g++)
			if (s.GoblinJobTile[g] == tile && GoblinTasks.IsSpikeTask((GoblinTask)s.GoblinTask[g]))
				return false;
		var region = s.HaulRegion[tile];
		if (region == 0)
			return true;
		for (var pile = 0; pile < s.Piles.Length; pile++)
			if (s.HaulRegion[pile] == region && s.StoredCount(pile, Material.Stone) > 0)
				return false;
		return true;
	}

	/// <summary>
	/// Fires the Spike on a tile something has just stepped onto: true when it was armed, and it is Spent from now. The caller deals the
	/// <see cref="Damage"/> by the victim's own rule, <see cref="JobSystem.DamageGoblin"/> or <see cref="HeroSystem.Damage"/>.
	/// </summary>
	public static bool Spring(SimState s, int tile)
	{
		if (s.SpikeAt(tile) != SpikeState.Armed)
			return false;
		s.Spikes[tile] = (byte)SpikeState.Spent;
		return true;
	}

	/// <summary>Marks every bare Floor tile in the rectangle for a Spike. Tiles with a Room, loose items or a Spike already are skipped.</summary>
	/// <remarks>Items that land on a Spike tile later (a drop, a spill, a dig) stay loose there to be Hauled, and the Spike is unchanged.</remarks>
	public static void Designate(SimState s, int z, int cx0, int cy0, int cx1, int cy1)
	{
		if (!JobSystem.TryClip(s, z, cx0, cy0, cx1, cy1, out var x0, out var y0, out var x1, out var y1))
			return;
		for (var y = y0; y <= y1; y++)
		for (var x = x0; x <= x1; x++)
		{
			var tile = s.TileIndex(x, y, z);
			if (s.KindAt(tile) == TileKind.Floor && s.RoomAt(tile) == RoomKind.None && s.SpikeAt(tile) == SpikeState.None && s.LooseTotal(tile) == 0)
				s.Spikes[tile] = (byte)SpikeState.Marked;
		}
	}

	/// <summary>Takes the Spikes out of the rectangle and frees whoever was working on them. True when that put a Stone down.</summary>
	public static bool Remove(SimState s, int z, int cx0, int cy0, int cx1, int cy1)
	{
		if (!JobSystem.TryClip(s, z, cx0, cy0, cx1, cy1, out var x0, out var y0, out var x1, out var y1))
			return false;
		var stone = false;
		for (var y = y0; y <= y1; y++)
		for (var x = x0; x <= x1; x++)
			stone |= Clear(s, s.TileIndex(x, y, z));
		RoomRules.Settle(s);
		return stone;
	}

	/// <summary>
	/// Takes whatever Spike a tile holds. An armed one leaves its Stone there, loose, and then this is true. The caller runs
	/// <see cref="RoomRules.Settle"/> afterwards, and rebuilds reachability when it is.
	/// </summary>
	public static bool Clear(SimState s, int tile)
	{
		var armed = s.SpikeAt(tile) == SpikeState.Armed;
		if (armed)
			s.AddItems(tile, Material.Stone, 1);
		s.Spikes[tile] = (byte)SpikeState.None;
		return armed;
	}
}
