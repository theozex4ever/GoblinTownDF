namespace Goblins.Sim;

/// <summary>Why a tile cannot be designated for a Spike, or <see cref="None"/>. Read through <see cref="SpikeRules.Refusal"/>.</summary>
public enum SpikeRefusal : byte
{
	None,
	/// <summary>The tile is not Floor: solid rock, open air or Stairs.</summary>
	NotFloor,
	/// <summary>The tile holds a Room, a Pile included.</summary>
	Room,
	/// <summary>The tile is designated for digging, Dig stairs being the one that can be on Floor.</summary>
	Designated,
	/// <summary>The tile already holds a Spike, marked, armed or sprung.</summary>
	Spike,
	GuardPost,
}

/// <summary>
/// The Spike, P5's one Trap: its numbers, kept together for playtest tuning, and what happens to the tile. A Spike is designated on bare
/// Floor, set there from one Stone off a Pile, fires on Hero entry and rarely on goblin entry, and is then Spent until it is re-armed
/// the same way. The goblin's side of building one (the four Tasks) lives in <see cref="GoblinTasks"/> and <see cref="JobSystem"/>.
/// </summary>
public static class SpikeRules
{
	/// <summary>Health a Spike takes off whoever steps onto it, goblin or Hero. A Grunt at full Health survives one, barely.</summary>
	public const int Damage = 9;
	/// <summary>One in this many goblin entries onto an armed Spike springs it.</summary>
	public const int FriendlyAccidentOdds = 1_000;
	/// <summary>Working ticks a goblin spends setting its Stone on the tile.</summary>
	public const int SetTicks = 10;

	/// <summary>
	/// Why <paramref name="tile"/> cannot be designated for a Spike, or <see cref="SpikeRefusal.None"/> when it can. Loose items are no reason: they
	/// are Hauled off as usual and the Spike is built once the tile is clear (see <see cref="IsBlockedByItems"/>). The first thing in the way is
	/// named, in the order not Floor, Room, designated for digging, Spike. Pure: the view words it, and <see cref="Designate"/> asks it.
	/// </summary>
	public static SpikeRefusal Refusal(SimState s, int tile)
	{
		if (s.KindAt(tile) != TileKind.Floor)
			return SpikeRefusal.NotFloor;
		if (s.RoomAt(tile) != RoomKind.None)
			return SpikeRefusal.Room;
		if (s.DesignationAt(tile) != DesignationKind.None)
			return SpikeRefusal.Designated;
		if (s.SpikeAt(tile) != SpikeState.None)
			return SpikeRefusal.Spike;
		return GuardRules.IsMarked(s, tile) ? SpikeRefusal.GuardPost : SpikeRefusal.None;
	}

	/// <summary>
	/// True for a Spike that wants a Stone while loose items still lie on its tile: no goblin builds it until they are Hauled off, and an armed
	/// Spike's items are not Hauled at all, so the one that has to wait is a Marked or Spent one.
	/// </summary>
	public static bool IsBlockedByItems(SimState s, int tile) => WantsStone(s, tile) && s.LooseTotal(tile) > 0;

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

	/// <summary>Marks every Floor tile in the rectangle that <see cref="Refusal"/> does not refuse; the others are skipped.</summary>
	/// <remarks>Loose items on a marked tile are Hauled off first. Items that land on an armed Spike later (a drop, a spill) stay loose there, unhauled, until it is spent or removed.</remarks>
	public static void Designate(SimState s, int z, int cx0, int cy0, int cx1, int cy1)
	{
		if (!JobSystem.TryClip(s, z, cx0, cy0, cx1, cy1, out var x0, out var y0, out var x1, out var y1))
			return;
		for (var y = y0; y <= y1; y++)
		for (var x = x0; x <= x1; x++)
		{
			var tile = s.TileIndex(x, y, z);
			if (Refusal(s, tile) == SpikeRefusal.None)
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
