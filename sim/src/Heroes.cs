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
}

/// <summary>
/// The Heroes: their arrival, their walk to a goal and out again, and the Health they lose. Heroes live in their own arrays (ADR 0006) and have no Needs, Chaos, Role or
/// Jobs. They walk open tiles, using Stairs, at goblin walking speed, and never dig.
/// Loops over the state arrays; the only memory it owns is reused scratch lists.
/// </summary>
public sealed class HeroSystem
{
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

	/// <summary>Brings the Party onto one edge of z0, drawn from the Rng. Does nothing once a Party has come.</summary>
	public void Summon(SimState s)
	{
		if (s.HeroCount > 0)
			return;

		s.PartyEdge = (MapEdge)s.Rng.NextInt(4);
		s.PartyArrivalTick = s.Tick;
		s.HeroCount = HeroRules.PartySize;
		s.HeroTile = new int[s.HeroCount];
		s.HeroClass = HeroRules.PartyClasses.ToArray();
		s.HeroHealth = new byte[s.HeroCount];
		s.HeroState = new byte[s.HeroCount];
		s.HeroStepTicks = new byte[s.HeroCount];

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
			Enter(s, h, s.TileIndex(x, y, 0));
		}
	}

	/// <summary>
	/// Takes <paramref name="damage"/> off a Hero's Health, which goes no lower than 0. At 0 the Hero is Downed: it stays
	/// where it fell and does nothing more. A Hero that has left the map cannot be hurt.
	/// Goblins die instead, by their own rule, <see cref="JobSystem.DamageGoblin"/>. Both kinds' maxima are in <see cref="HealthRules"/>.
	/// </summary>
	public static void Damage(SimState s, int hero, int damage)
	{
		ArgumentOutOfRangeException.ThrowIfNegative(damage);
		if ((HeroState)s.HeroState[hero] == HeroState.Gone)
			return;
		s.HeroHealth[hero] = (byte)Math.Max(0, s.HeroHealth[hero] - damage);
		if (s.HeroHealth[hero] == 0)
			s.HeroState[hero] = (byte)HeroState.Downed;
	}

	/// <summary>
	/// The Hero a Cleric walks after: the most hurt one still up (the most Health missing, ties to the lowest index),
	/// which may be itself, or the Knight while none is hurt. -1 when none is hurt and no Knight is up.
	/// </summary>
	public static int ClericTarget(SimState s)
	{
		var target = -1;
		var worst = 0;
		var knight = -1;
		for (var h = 0; h < s.HeroCount; h++)
		{
			if (!IsUp(s, h))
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

	/// <summary>One tick: each Hero still up takes a step toward its goal when one is due, and leaves the map once it is back at its edge.</summary>
	public void Step(SimState s)
	{
		for (var h = 0; h < s.HeroCount; h++)
		{
			if (!IsUp(s, h))
				continue;
			if (s.Tick >= s.PartyArrivalTick + HeroRules.StayTicks)
				s.HeroState[h] = (byte)HeroState.Leaving;

			if (++s.HeroStepTicks[h] < GoblinTasks.WalkTicksPerTile)
				continue;
			s.HeroStepTicks[h] = 0;

			// The goal is found afresh at every step, and a Hero with none it can reach waits where it stands.
			FindGoals(s, h);
			if (_goals.Count > 0
				&& _pathfinder.TryFindPath(s, s.HeroTile[h], System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_goals), _path, out _, SpikeRouting.Straight)
				&& _path.Count > 0)
				Enter(s, h, _path[0]);

			if ((HeroState)s.HeroState[h] == HeroState.Leaving && IsOnEdge(s, s.HeroTile[h], s.PartyEdge))
				s.HeroState[h] = (byte)HeroState.Gone;
		}
	}

	// The one way a walking Hero reaches a new tile, so that an armed Spike there springs on it.
	void Enter(SimState s, int hero, int tile)
	{
		s.HeroTile[hero] = tile;
		if (!SpikeRules.Spring(s, tile))
			return;
		_events.Add(new HeroSpiked(hero, tile));
		Damage(s, hero, SpikeRules.Damage);
	}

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
				for (var g = 0; g < s.GoblinCount; g++)
					if (!s.IsDead(g))
						_goals.Add(s.TileIndex(s.GoblinX[g], s.GoblinY[g], s.GoblinZ[g]));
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
			var larder = s.StoredCount(tile, Material.Grub) + s.StoredCount(tile, Material.Grog);
			if (larder == 0 || larder < most)
				continue;
			if (larder > most)
				_goals.Clear();
			most = larder;
			_goals.Add(tile);
		}
	}
}
