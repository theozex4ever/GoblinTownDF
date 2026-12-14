namespace Goblins.Sim;

/// <summary>
/// Painting and removing Rooms. Every Room follows the Pile's rules: Floor tiles only, one Room per tile (painting over a
/// different Room skips the tile), a typed removal that takes only that Room, and Dig stairs clearing whatever Room it digs.
/// A Fungus Farm also skips the Surface, where nothing grows.
/// </summary>
public static class RoomRules
{
	public static bool CanPaint(TileKind tile) => tile == TileKind.Floor;

	/// <summary>
	/// Paints <paramref name="room"/> on every Floor tile in the rectangle that holds no Room yet; a tile that holds a different
	/// Room is skipped, and so is a tile on the Surface for a Fungus Farm. A Pile also skips a tile holding more than <see cref="SimState.PileCapacity"/> of any material, which keeps
	/// its items loose; units already on a painted Pile tile become stored.
	/// </summary>
	public static void Paint(SimState s, RoomKind room, int z, int cx0, int cy0, int cx1, int cy1)
	{
		RequireRoom(room);
		if (!JobSystem.TryClip(s, z, cx0, cy0, cx1, cy1, out var x0, out var y0, out var x1, out var y1))
			return;
		for (var y = y0; y <= y1; y++)
		for (var x = x0; x <= x1; x++)
		{
			var tile = s.TileIndex(x, y, z);
			if (CanPaint(s.KindAt(tile)) && s.RoomAt(tile) == RoomKind.None && s.SpikeAt(tile) == SpikeState.None && Accepts(s, room, z, tile))
				s.SetRoom(tile, room);
		}
		Settle(s);
	}

	/// <summary>Clears <paramref name="room"/> from every tile in the rectangle that holds it. A tile holding another Room is left alone, and so is its stock, now loose.</summary>
	public static void Remove(SimState s, RoomKind room, int z, int cx0, int cy0, int cx1, int cy1)
	{
		RequireRoom(room);
		if (!JobSystem.TryClip(s, z, cx0, cy0, cx1, cy1, out var x0, out var y0, out var x1, out var y1))
			return;
		for (var y = y0; y <= y1; y++)
		for (var x = x0; x <= x1; x++)
		{
			var tile = s.TileIndex(x, y, z);
			if (s.RoomAt(tile) == room)
				Clear(s, tile);
		}
		Settle(s);
	}

	/// <summary>Clears whatever Room a tile holds, for Dig stairs. The caller runs <see cref="Settle"/> afterwards.</summary>
	public static void Clear(SimState s, int tile) => s.SetRoom(tile, RoomKind.None);

	/// <summary>
	/// Brings the goblins' hauls and meals in line after a Pile appeared or went, or a unit of Grub or Grog was consumed or picked
	/// up: a goblin fetching a unit that is now stored is freed, a goblin dropping a unit on a tile that is no longer a Pile carries
	/// it on to the next nearest Pile, a goblin eating or drinking a unit that is gone is freed to look for another, and a goblin
	/// tending a tile that is no longer a farm free to tend is freed, a Spike's builder whose Spike or Stone is gone is freed or carries it on to a Pile, a gatherer of Fungus that is gone or taken by others is freed, and a brewer whose Brewery is gone carries its Fungus on to a Pile.
	/// Run after anything that clears or sets a Room (painting, removing, digging stairs on one) or takes a unit of Grub,
	/// Grog or Fungus off a tile, so <see cref="GoblinTasks.FindViolation"/> holds between ticks.
	/// When a goblin has just consumed a unit on <paramref name="consumedTile"/>, a hauler whose claim on that tile it cancels gains
	/// <see cref="ChaosRules.LostHaulGain"/> Chaos and a <see cref="HaulCancelled"/> event goes to <paramref name="events"/>. Claims are quantities on a tile,
	/// not particular units, so whichever material was eaten, the claimants the tile can no longer feed are the highest-numbered. Any other cause
	/// (painting a Pile, a unit picked up) cancels a claim with no annoyance.
	/// </summary>
	public static void Settle(SimState s, List<SimEvent>? events = null, int consumedTile = -1)
	{
		for (var g = 0; g < s.GoblinCount; g++)
		{
			switch ((GoblinTask)s.GoblinTask[g])
			{
				case GoblinTask.Fetching:
				case GoblinTask.PickingUp:
					// A tile claimed by more goblins than it has loose units frees its highest-numbered claimants.
					var claimed = s.GoblinJobTile[g];
					if (GoblinTasks.SupplyClaims(s, claimed, g) >= s.LooseTotal(claimed))
					{
						GoblinTasks.Release(s, g);
						if (claimed == consumedTile)
						{
							ChaosSystem.Add(s, g, ChaosRules.LostHaulGain);
							events?.Add(new HaulCancelled(g));
						}
					}
					break;
				case GoblinTask.Gathering:
				case GoblinTask.Taking:
					// Fungus that shrank under its claimants frees the highest-numbered of them.
					if (!GoblinTasks.BrewClaimHasUnit(s, s.GoblinJobTile[g], g))
						GoblinTasks.Release(s, g);
					break;
				case GoblinTask.Bringing:
				case GoblinTask.Brewing:
					// A Brewery cleared or repainted under its brewer takes the brew's progress with it; the Fungus in hand goes to a Pile.
					if (s.RoomAt(s.GoblinJobTile[g]) != RoomKind.Brewery)
						GoblinTasks.ResumeCarrying(s, g);
					break;
				case GoblinTask.Dropping:
					if (!s.IsPile(s.TileIndex(s.GoblinX[g], s.GoblinY[g], s.GoblinZ[g])))
						GoblinTasks.ResumeCarrying(s, g);
					break;
				case GoblinTask.Approaching:
				case GoblinTask.Tending:
					// A farm tile cleared or repainted under a tender takes its Job with it, and the tender's progress.
					if (!FarmSystem.IsTendTarget(s, s.GoblinJobTile[g]))
						GoblinTasks.Release(s, g);
					break;
				case GoblinTask.ToStone:
					if (!SpikeRules.WantsStone(s, s.GoblinJobTile[g]))
						GoblinTasks.Release(s, g);
					break;
				case GoblinTask.TakingStone:
					if (!SpikeRules.WantsStone(s, s.GoblinJobTile[g])
						|| s.StoredCount(s.TileIndex(s.GoblinX[g], s.GoblinY[g], s.GoblinZ[g]), Material.Stone) == 0)
						GoblinTasks.Release(s, g);
					break;
				case GoblinTask.BringingStone:
				case GoblinTask.SettingSpike:
					// The Spike is gone: the Stone in hand goes back to a Pile.
					if (!SpikeRules.WantsStone(s, s.GoblinJobTile[g]))
						GoblinTasks.ResumeCarrying(s, g);
					break;
				case GoblinTask.Eating:
				case GoblinTask.Drinking:
					if (s.ItemCount(s.TileIndex(s.GoblinX[g], s.GoblinY[g], s.GoblinZ[g]), GoblinTasks.SupplyOf((GoblinTask)s.GoblinTask[g])) == 0)
						GoblinTasks.Release(s, g);
					break;
			}
		}
	}

	// Whether a tile can take the Room beyond being Floor with no other Room on it.
	static bool Accepts(SimState s, RoomKind room, int z, int tile) => room switch
	{
		RoomKind.Pile => !PileRules.IsOverCapacity(s, tile),
		RoomKind.FungusFarm => z >= ProductionRules.FungusFarmMinZ,
		_ => true,
	};

	static void RequireRoom(RoomKind room)
	{
		if (!Enum.IsDefined(room) || room == RoomKind.None)
			throw new ArgumentOutOfRangeException(nameof(room), room, "A Room is a real kind, not None.");
	}
}
