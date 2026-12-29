namespace Goblins.Sim;

/// <summary>The Hero numbers, kept together for playtest tuning. Their maximum Health is in <see cref="HealthRules"/>.</summary>
public static class HeroRules
{
	/// <summary>A Party is a Knight, a Rogue and a Cleric.</summary>
	public const int PartySize = 3;
	/// <summary>The <see cref="HeroClass"/> at each Hero index of a Party.</summary>
	public static ReadOnlySpan<byte> PartyClasses => [(byte)HeroClass.Knight, (byte)HeroClass.Rogue, (byte)HeroClass.Cleric];
	/// <summary>Ticks after arrival at which the whole Party heads back to its edge.</summary>
	public const int StayTicks = 1500;

	// ---- arrival ----

	/// <summary>Units of Grub plus Grog stored on Piles that draw the Party.</summary>
	public const int LureUnits = 100;
	/// <summary>The tick the warning shows on if the stores have not drawn the Party before it.</summary>
	public const int WarningDeadline = 11_400;
	/// <summary>Ticks from the warning to the Party's arrival.</summary>
	public const int WarningTicks = 600;

	// ---- Looting

	/// <summary>Ticks the Rogue spends at a Pile for each unit it takes.</summary>
	public const int LootTicks = 5;
	/// <summary>Units of Grub and Grog together that fill the Rogue's sack.</summary>
	public const int SackCapacity = 10;
}

/// <summary>
/// The Heroes: their arrival, their walk to a goal and out again, and the Health they lose. Heroes live in their own arrays (ADR 0006) and have no Needs, Chaos, Role or
/// Jobs. They walk open tiles, using Stairs, at goblin walking speed, and never dig.
/// Loops over the state arrays; the only memory it owns is reused scratch lists.
/// </summary>
public sealed class HeroSystem
{
	public static bool PartyIsUp(SimState state)
	{
		for (var hero = 0; hero < state.HeroCount; hero++)
			if (IsUp(state, hero))
				return true;
		return false;
	}

	readonly IPathfinder _pathfinder;
	readonly List<int> _goals = [];
	readonly List<int> _path = [];
	byte[] _reached = [];

	// The sim's events waiting to be drained, for a Hero that springs a Spike.
	readonly List<SimEvent> _events;

	public HeroSystem(IPathfinder pathfinder, List<SimEvent> events)
	{
		_pathfinder = pathfinder;
		_events = events;
	}

	/// <summary>
	/// The run's one Party coming on its own, checked at the end of each tick. The warning shows the first tick the stores
	/// reach <see cref="HeroRules.LureUnits"/>, or at <see cref="HeroRules.WarningDeadline"/>, and commits the arrival
	/// <see cref="HeroRules.WarningTicks"/> later, whatever the stores do meanwhile.
	/// </summary>
	public void Lure(SimState s, List<SimEvent> events)
	{
		if (s.HeroCount > 0)
			return;

		if (s.PartyWarningTick > 0)
		{
			if (s.Tick >= s.PartyWarningTick + HeroRules.WarningTicks)
				Summon(s, events);
		}
		else if (s.Tick >= HeroRules.WarningDeadline || StoredLarder(s) >= HeroRules.LureUnits)
		{
			s.PartyWarningTick = s.Tick;
			events.Add(new ArrivalWarned(s.Tick + HeroRules.WarningTicks));
		}
	}

	// Units of Grub plus Grog on every Pile tile.
	static int StoredLarder(SimState s)
	{
		var units = 0;
		for (var tile = 0; tile < s.Piles.Length; tile++)
			units += Larder(s, tile);
		return units;
	}

	/// <summary>
	/// Brings the Party onto one edge of z0, drawn from the Rng, and drops the Speed to 1× so the player sees them in.
	/// Does nothing once a Party has come.
	/// </summary>
	public void Summon(SimState s, List<SimEvent> events)
	{
		if (s.HeroCount > 0)
			return;

		if (s.Speed > 1)
		{
			s.Speed = 1;
			events.Add(new SpeedChanged(s.Speed));
		}
		s.PartyEdge = (MapEdge)s.Rng.NextInt(4);
		s.PartyArrivalTick = s.Tick;
		s.HeroCount = HeroRules.PartySize;
		s.HeroTile = new int[s.HeroCount];
		s.HeroClass = HeroRules.PartyClasses.ToArray();
		s.HeroHealth = new byte[s.HeroCount];
		s.HeroState = new byte[s.HeroCount];
		s.HeroStepTicks = new byte[s.HeroCount];
		s.HeroHitTicks = new byte[s.HeroCount];
		s.HeroSackGrog = new byte[s.HeroCount];
		s.HeroSackGrub = new byte[s.HeroCount];
		s.HeroLootTicks = new byte[s.HeroCount];
		s.HeroNerve = new byte[s.HeroCount];
		Array.Fill(s.HeroNerve, (byte)NerveRules.Max);
		s.HeroHealTicks = new byte[s.HeroCount];

		// Side by side about the middle of the edge. Every z0 tile is open: digging only ever turns it into Stairs.
		var length = s.PartyEdge is MapEdge.North or MapEdge.South ? s.Width : s.Height;
		for (var h = 0; h < s.HeroCount; h++)
		{
			var along = length / 2 - 1 + h;
			var (x, y) = s.PartyEdge switch
			{
				MapEdge.North => (along, 0),
				MapEdge.East => (s.Width - 1, along),
				MapEdge.South => (along, s.Height - 1),
				_ => (0, along),
			};
			s.HeroHealth[h] = (byte)HealthRules.MaxOf((HeroClass)s.HeroClass[h]);
			s.HeroTile[h] = s.TileIndex(x, y, 0);
		}

		events.Add(new PartyArrived(s.PartyEdge));

		// Sprung once the whole Party stands there, so that a Cleric steadies whoever lands on a Spike.
		for (var h = 0; h < s.HeroCount; h++)
			Enter(s, h, s.HeroTile[h]);
	}

	/// <summary>
	/// Takes <paramref name="damage"/> off a Hero's Health, which goes no lower than 0. At 0 the Hero is Downed: it stays
	/// where it fell and does nothing more, and a sack it holds spills on its next <see cref="Step"/>. A Hero that has left the map cannot be hurt.
	/// The blow that Downs a Hero drains the others' Nerve, whatever dealt it. The facts go to <paramref name="events"/> as they happen: <see cref="HeroDowned"/> for this Hero,
	/// then <see cref="HeroRouted"/> for each ally the fall breaks. With none, they go unsaid and the outcome is the same.
	/// Goblins die instead, by their own rule, <see cref="JobSystem.DamageGoblin"/>. Both kinds' maxima are in <see cref="HealthRules"/>.
	/// </summary>
	public static void Damage(SimState s, int hero, int damage, List<SimEvent>? events = null)
	{
		ArgumentOutOfRangeException.ThrowIfNegative(damage);
		if ((HeroState)s.HeroState[hero] == HeroState.Gone)
			return;
		events ??= [];
		var stood = s.HeroHealth[hero] > 0;
		s.HeroHealth[hero] = (byte)Math.Max(0, s.HeroHealth[hero] - damage);
		if (s.HeroHealth[hero] == 0)
		{
			s.HeroState[hero] = (byte)HeroState.Downed;
			s.HeroLootTicks[hero] = 0;
			if (stood)
			{
				events.Add(new HeroDowned(hero));
				NerveSystem.AllyDowned(s, hero, events);
			}
		}
	}

	/// <summary>
	/// The Hero a Cleric walks after: the most hurt one still up (the most Health missing, ties to the lowest index),
	/// which may be itself, or the Knight while none is hurt. -1 when none is hurt and no Knight is up. A Routed Hero is
	/// past helping: the Cleric stays with those who still stand.
	/// </summary>
	public static int ClericTarget(SimState s)
	{
		var target = -1;
		var worst = 0;
		var knight = -1;
		for (var h = 0; h < s.HeroCount; h++)
		{
			if (!IsUp(s, h) || IsRouted(s, h))
				continue;
			var missing = HealthRules.MaxOf((HeroClass)s.HeroClass[h]) - s.HeroHealth[h];
			if (missing > worst)
				(target, worst) = (h, missing);
			if (knight < 0 && (HeroClass)s.HeroClass[h] == HeroClass.Knight)
				knight = h;
		}
		return target >= 0 ? target : knight;
	}

	/// <summary>Whether a Hero is still in the warren and on its feet: neither Downed nor Gone.</summary>
	public static bool IsUp(SimState s, int hero) => (HeroState)s.HeroState[hero] is HeroState.Visiting or HeroState.Leaving;

	/// <summary>Whether a Hero's Nerve has broken and it is still on the map, running for its edge alone.</summary>
	public static bool IsRouted(SimState s, int hero) => IsUp(s, hero) && s.HeroNerve[hero] == 0;

	/// <summary>Whether a Hero is a Cleric on its feet with its Nerve intact: one that heals and steadies.</summary>
	public static bool IsStandingCleric(SimState s, int hero) =>
		(HeroClass)s.HeroClass[hero] == HeroClass.Cleric && IsUp(s, hero) && s.HeroNerve[hero] > 0;

	/// <summary>Manhattan distance between two tiles of one level, and past any radius between levels.</summary>
	public static int Distance(SimState s, int from, int to)
	{
		var layer = s.Width * s.Height;
		return from / layer != to / layer
			? int.MaxValue
			: Math.Abs(from % s.Width - to % s.Width) + Math.Abs(from % layer / s.Width - to % layer / s.Width);
	}

	/// <summary>Whether a tile lies on the <paramref name="edge"/> side of z0.</summary>
	public static bool IsOnEdge(SimState s, int tile, MapEdge edge)
	{
		if (tile >= s.Width * s.Height)
			return false;
		var x = tile % s.Width;
		var y = tile / s.Width;
		return edge switch
		{
			MapEdge.North => y == 0,
			MapEdge.East => x == s.Width - 1,
			MapEdge.South => y == s.Height - 1,
			_ => x == 0,
		};
	}

	/// <summary>
	/// One tick: each Hero still up takes a step toward its goal when one is due, and leaves the map once it is back at its edge. A Rogue at
	/// its Pile loots instead. True when that gave a Pile room or put loose units down, so the caller must rebuild reachability.
	/// </summary>
	public bool Step(SimState s)
	{
		var changed = false;
		for (var h = 0; h < s.HeroCount; h++)
		{
			if (!IsUp(s, h))
			{
				if ((HeroState)s.HeroState[h] == HeroState.Downed && s.SackTotal(h) > 0)
					changed |= Spill(s, h);
				continue;
			}
			if (s.Tick >= s.PartyArrivalTick + HeroRules.StayTicks)
				SendHome(s, h);

			// A Rogue at its Pile stands there filling the sack instead of walking.
			if (s.HeroLootTicks[h] > 0 && Loot(s, h, ref changed))
				continue;

			if (++s.HeroStepTicks[h] < GoblinTasks.WalkTicksPerTile)
				continue;
			s.HeroStepTicks[h] = 0;

			// The goal is found afresh at every step, and a Hero with none it can reach waits where it stands.
			FindGoals(s, h);
			// A Rogue with loot and no Pile left to rob takes what it has home.
			if (_goals.Count == 0 && s.SackTotal(h) > 0 && (HeroState)s.HeroState[h] == HeroState.Visiting)
			{
				SendHome(s, h);
				FindGoals(s, h);
			}
			if (_goals.Count > 0
				&& _pathfinder.TryFindPath(s, s.HeroTile[h], System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_goals), _path, out _, SpikeRouting.Straight))
			{
				if (_path.Count > 0)
					Enter(s, h, _path[0]);
				// On its target Pile, or arriving on it, the Rogue starts looting.
				if (_path.Count <= 1 && (HeroClass)s.HeroClass[h] == HeroClass.Rogue && (HeroState)s.HeroState[h] == HeroState.Visiting)
					s.HeroLootTicks[h] = 1;
			}

			if ((HeroState)s.HeroState[h] == HeroState.Leaving && IsOnEdge(s, s.HeroTile[h], s.PartyEdge))
			{
				_events.Add(new HeroLeft(h, IsRouted(s, h), s.HeroSackGrog[h], s.HeroSackGrub[h]));
				s.HeroState[h] = (byte)HeroState.Gone;
			}
		}
		return changed;
	}

	// The one way a walking Hero reaches a new tile, so that an armed Spike there springs on it.
	void Enter(SimState s, int hero, int tile)
	{
		s.HeroTile[hero] = tile;
		if (!SpikeRules.Spring(s, tile))
			return;
		_events.Add(new HeroSpiked(hero, tile));
		Damage(s, hero, SpikeRules.Damage, _events);
		NerveSystem.Drain(s, hero, NerveRules.SpikeDrain, _events);
	}

	// ---- Looting

	internal static void SendHome(SimState s, int hero)
	{
		s.HeroState[hero] = (byte)HeroState.Leaving;
		s.HeroLootTicks[hero] = 0;
	}

	// One tick at the Rogue's Pile. False once it has nothing there to take, and so is free to walk again this tick.
	bool Loot(SimState s, int rogue, ref bool changed)
	{
		var tile = s.HeroTile[rogue];
		if (Larder(s, tile) == 0)
		{
			// The Pile ran dry: on to the next richest, or home when there is none.
			s.HeroLootTicks[rogue] = 0;
			FindGoals(s, rogue);
			if (_goals.Count == 0)
				SendHome(s, rogue);
			return false;
		}
		if (++s.HeroLootTicks[rogue] <= HeroRules.LootTicks)
			return true;

		s.HeroLootTicks[rogue] = 1;
		var taken = s.ItemCount(tile, Material.Grog) > 0 ? Material.Grog : Material.Grub;
		changed |= !s.PileHasRoom(tile, taken);
		s.RemoveItems(tile, taken, 1);
		(taken == Material.Grog ? s.HeroSackGrog : s.HeroSackGrub)[rogue]++;
		_events.Add(new HeroLooted(rogue, taken));
		if (s.SackTotal(rogue) >= HeroRules.SackCapacity)
			for (var h = 0; h < s.HeroCount; h++)
				if (IsUp(s, h))
					SendHome(s, h);
		// A goblin eating or drinking the last unit has nothing left to take.
		RoomRules.Settle(s);
		return true;
	}

	// Empties a Downed Rogue's sack where it fell, as loose units for the goblins to Haul. A unit on a Pile tile is stored rather than loose, so
	// from a Pile the sack goes to the nearest open tile that is not one, skipping armed Spikes where it can, so that no goblin has to
	// step on one to Haul it back. With none in reach the Rogue keeps it.
	bool Spill(SimState s, int rogue)
	{
		var tile = s.HeroTile[rogue];
		if (s.IsPile(tile))
		{
			_goals.Clear();
			for (var open = 0; open < s.Piles.Length; open++)
				if (!s.IsPile(open) && TileRules.IsWalkable(s.KindAt(open)))
					_goals.Add(open);
			if (!_pathfinder.TryFindPath(s, tile, System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_goals), _path, out var nearest))
				return false;
			tile = _goals[nearest];
		}

		s.PartyLootSpilled += s.SackTotal(rogue);
		s.AddItems(tile, Material.Grog, s.HeroSackGrog[rogue]);
		s.AddItems(tile, Material.Grub, s.HeroSackGrub[rogue]);
		s.HeroSackGrog[rogue] = s.HeroSackGrub[rogue] = 0;
		return true;
	}

	// The Grub plus Grog stored on a tile.
	static int Larder(SimState s, int tile) => s.StoredCount(tile, Material.Grub) + s.StoredCount(tile, Material.Grog);

	// Fills _goals with the tiles the Hero walks to the nearest of. Goals only decide where a Hero walks.
	void FindGoals(SimState s, int hero)
	{
		_goals.Clear();
		if ((HeroState)s.HeroState[hero] == HeroState.Leaving)
		{
			for (var tile = 0; tile < s.Width * s.Height; tile++)
				if (IsOnEdge(s, tile, s.PartyEdge))
					_goals.Add(tile);
			return;
		}

		switch ((HeroClass)s.HeroClass[hero])
		{
			case HeroClass.Knight:
				AddGoblins(s, hero, runners: false);
				if (_goals.Count == 0)
					AddGoblins(s, hero, runners: true);
				break;
			case HeroClass.Rogue:
				AddFattestPiles(s, hero);
				break;
			case HeroClass.Cleric:
				var target = ClericTarget(s);
				if (target >= 0)
					_goals.Add(s.HeroTile[target]);
				break;
		}
	}

	// The living goblins a Knight goes after. A Grunt keeps its distance for as long as it runs, round and round the map's edge if it must, so one
	// with a head start is left out unless runners are asked for. A Starving one runs at half speed and can be caught, so it counts with those who stand, as does one that is
	// Cornered or has stopped to catch its breath.
	void AddGoblins(SimState s, int hero, bool runners)
	{
		for (var g = 0; g < s.GoblinCount; g++)
		{
			if (s.IsDead(g))
				continue;
			var tile = s.TileIndex(s.GoblinX[g], s.GoblinY[g], s.GoblinZ[g]);
			var running = (GoblinTask)s.GoblinTask[g] == GoblinTask.Fleeing && !GoblinTasks.IsCatchingBreath(s, g) && !NeedRules.IsStarving(s.GoblinGrub[g]);
			if (runners || !running || Distance(s, s.HeroTile[hero], tile) <= FleeRules.ChaseRadius)
				_goals.Add(tile);
		}
	}

	// The Pile tiles the Hero can reach that hold the most Grub plus Grog, if any holds some.
	void AddFattestPiles(SimState s, int hero)
	{
		if (_reached.Length != s.TileKinds.Length)
			_reached = new byte[s.TileKinds.Length];
		_pathfinder.FloodReachable(s, new ReadOnlySpan<int>(in s.HeroTile[hero]), _reached);

		var most = 0;
		for (var tile = 0; tile < s.Piles.Length; tile++)
		{
			if (_reached[tile] == 0)
				continue;
			var larder = Larder(s, tile);
			if (larder == 0 || larder < most)
				continue;
			if (larder > most)
				_goals.Clear();
			most = larder;
			_goals.Add(tile);
		}
	}
}
