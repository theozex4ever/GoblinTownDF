namespace Goblins.Sim;

/// <summary>
/// The headless sim. Commands go in through <see cref="Apply"/>, events come out through
/// <see cref="DrainEvents"/>, and <see cref="State"/> is read-only to the renderer.
/// </summary>
public sealed class Simulation
{
	public const int TicksPerSecond = 10;
	public const int MapWidth = 32;
	public const int MapHeight = 32;
	public const int MapDepth = 3;

	// A stalled frame may owe at most this much wall time, so it cannot trigger a burst of ticks.
	const double MaxFrameSeconds = 0.25;
	// Absorbs floating-point drift when frame times add up to a whole tick.
	const double Epsilon = 1e-9;

	// Not saved: Godot drains events every frame, so a save holds none worth keeping.
	readonly List<SimEvent> _events = [];

	readonly JobSystem _jobs;
	readonly HeroSystem _heroes;

	public Simulation(SimState state, IPathfinder? pathfinder = null)
	{
		State = state;
		var paths = pathfinder ?? new GridPathfinder();
		_jobs = new JobSystem(paths);
		_heroes = new HeroSystem(paths, _events);
		// Reachability is derived, never saved, so every sim builds it from its tiles.
		RecheckReachability();
	}

	public SimState State { get; }

	/// <summary>
	/// The one hook for reachability: call it after opening paths or adding Designations outside digging.
	/// Digging a tile, the Designate command, and the Room commands already call it. Cancellation needs no recheck because
	/// IsReachable also checks that the Designation still exists.
	/// </summary>
	public void RecheckReachability() => _jobs.RecheckReachability(State);

	public static bool IsValidSpeed(int speed) => speed is 1 or 2 or 4;

	// The starting cluster on z0: a plus around the map centre with its top corners filled in, as (dx, dy) from the centre tile.
	static readonly (int Dx, int Dy)[] StartingCluster = [(0, 0), (-1, 0), (1, 0), (0, -1), (0, 1), (-1, -1), (1, -1)];

	// The first goblins of the cluster are Grunts and the rest, its two top corners, are Brutes. Fixed, so it draws nothing from the Rng.
	const int StartingGrunts = 5;

	// The tile beside the cluster, as (dx, dy) from the centre tile, where the starting Grub and Grog lie loose.
	static readonly (int Dx, int Dy) StartingSupplies = (2, 0);
	const int StartingGrub = 14;
	const int StartingGrog = 7;

	/// <summary>The starting warren: flat and identical for every seed. The seed only seeds <see cref="SimRandom"/>.</summary>
	public static Simulation NewWorld(int seed)
	{
		var s = new SimState
		{
			Seed = seed,
			Rng = new SimRandom(seed),
			Width = MapWidth,
			Height = MapHeight,
			Depth = MapDepth,
			HeroCount = 0,
			PartyWarningTick = 0,
		};

		var layer = MapWidth * MapHeight;
		s.TileKinds = new byte[layer * MapDepth];
		s.TileMaterials = new byte[layer * MapDepth];
		s.Designations = new byte[layer * MapDepth];
		s.DigProgress = new byte[layer * MapDepth];
		s.TileItems = new int[layer * MapDepth * SimState.CountedMaterials];
		s.Piles = new byte[layer * MapDepth];
		s.Rooms = new byte[layer * MapDepth];
		s.Spikes = new byte[layer * MapDepth];
		s.GuardPosts = new byte[layer * MapDepth];
		s.FarmUnspawned = new byte[layer * MapDepth];
		s.FarmTicks = new ushort[layer * MapDepth];
		// The surface and z1 are dirt, so digging into them yields dirt; z2 is stone.
		for (var z = 0; z < MapDepth; z++)
		{
			var kind = z == 0 ? TileKind.Floor : TileKind.Solid;
			var material = z == MapDepth - 1 ? Material.Stone : Material.Dirt;
			Array.Fill(s.TileKinds, (byte)kind, z * layer, layer);
			Array.Fill(s.TileMaterials, (byte)material, z * layer, layer);
		}

		s.GoblinCount = StartingCluster.Length;
		for (var g = 0; g < s.GoblinCount; g++)
		{
			s.GoblinRole[g] = (byte)(g < StartingGrunts ? Role.Grunt : Role.Brute);
			s.GoblinX[g] = MapWidth / 2 + StartingCluster[g].Dx;
			s.GoblinY[g] = MapHeight / 2 + StartingCluster[g].Dy;
			s.GoblinZ[g] = 0;
			if ((Role)s.GoblinRole[g] == Role.Brute)
			{
				var post = s.TileIndex(s.GoblinX[g], s.GoblinY[g], 0);
				s.GuardPosts[post] = 1;
				s.GoblinGuardPost[g] = post;
			}
			s.GoblinGrub[g] = NeedRules.Start(s.Rng);
		}
		s.GoblinGrog = new byte[SimState.InitialGoblinCapacity];
		// Drawn after every Grub meter, so adding the Grog Need left each goblin's starting Grub as it was.
		for (var g = 0; g < s.GoblinCount; g++)
			s.GoblinGrog[g] = NeedRules.Start(s.Rng);
		s.GoblinSleep = new byte[SimState.InitialGoblinCapacity];
		s.GoblinChaos = new byte[SimState.InitialGoblinCapacity];
		s.GoblinActCooldown = new ushort[SimState.InitialGoblinCapacity];
		// Every slot, so a goblin added to a world starts in full health.
		s.GoblinHealth = new byte[SimState.InitialGoblinCapacity];
		for (var g = 0; g < SimState.InitialGoblinCapacity; g++)
			s.GoblinHealth[g] = (byte)HealthRules.MaxOf((Role)s.GoblinRole[g]);
		s.GoblinDead = new byte[SimState.InitialGoblinCapacity];
		s.GoblinCorpse = new byte[SimState.InitialGoblinCapacity];
		GoblinTasks.StartFights(s);
		GoblinTasks.StartThefts(s);
		GoblinTasks.StartAttacks(s);
		s.GoblinHitTicks = new byte[SimState.InitialGoblinCapacity];
		// Drawn after every Grog meter, for the same reason.
		for (var g = 0; g < s.GoblinCount; g++)
			s.GoblinSleep[g] = NeedRules.Start(s.Rng);

		var supplies = s.TileIndex(MapWidth / 2 + StartingSupplies.Dx, MapHeight / 2 + StartingSupplies.Dy, 0);
		s.AddItems(supplies, Material.Grub, StartingGrub);
		s.AddItems(supplies, Material.Grog, StartingGrog);

		return new Simulation(s);
	}

	// The damage rule, between ticks; inside one, a system calls JobSystem.DamageGoblin with the tick's events. Internal, so
	// Godot cannot hurt a goblin outside the command log.
	internal bool DamageGoblin(int goblin, int damage, DeathCause cause) => _jobs.DamageGoblin(State, goblin, damage, cause, _events);

	/// <summary>Raised after every Command the sim has taken, at the <see cref="SimState.Tick"/> it was taken on. A <see cref="RunLog"/> listens here, so no Command can miss it.</summary>
	public event Action<Command>? CommandApplied;

	/// <summary>Runs before each tick, for a <see cref="RunReplay"/> to apply what the run applied there, however many ticks a frame holds.</summary>
	internal Action? BeforeTick { get; set; }

	public void Apply(Command command)
	{
		Take(command);
		CommandApplied?.Invoke(command);
	}

	void Take(Command command)
	{
		switch (command)
		{
			case SetPaused c:
				if (State.Paused != c.Paused)
				{
					State.Paused = c.Paused;
					_events.Add(new PausedChanged(c.Paused));
				}
				break;
			case SetSpeed c:
				if (!IsValidSpeed(c.Speed))
					throw new ArgumentOutOfRangeException(nameof(command), c.Speed, "Speed must be 1, 2 or 4.");
				if (State.Speed != c.Speed)
				{
					State.Speed = c.Speed;
					_events.Add(new SpeedChanged(c.Speed));
				}
				break;
			case Designate c:
				_jobs.Designate(State, c);
				break;
			case CancelDesignation c:
				_jobs.Cancel(State, c);
				break;
			case PaintPile c:
				RoomRules.Paint(State, RoomKind.Pile, c.Z, c.X0, c.Y0, c.X1, c.Y1);
				RecheckReachability();
				break;
			case RemovePile c:
				RoomRules.Remove(State, RoomKind.Pile, c.Z, c.X0, c.Y0, c.X1, c.Y1);
				RecheckReachability();
				break;
			case PaintRoom c:
				RoomRules.Paint(State, c.Room, c.Z, c.X0, c.Y0, c.X1, c.Y1);
				RecheckReachability();
				break;
			case RemoveRoom c:
				RoomRules.Remove(State, c.Room, c.Z, c.X0, c.Y0, c.X1, c.Y1);
				RecheckReachability();
				break;
			case DesignateSpikes c:
				SpikeRules.Designate(State, c.Z, c.X0, c.Y0, c.X1, c.Y1);
				break;
			case RemoveSpikes c:
				// An armed Spike's Stone is loose now, which is a new Haul.
				if (SpikeRules.Remove(State, c.Z, c.X0, c.Y0, c.X1, c.Y1))
					RecheckReachability();
				break;
			case SetGuardPosts c:
				GuardRules.Mark(State, c);
				break;
			case SummonHeroes:
				_heroes.Summon(State, _events);
				break;
			default:
				throw new ArgumentException($"Unknown command {command.GetType().Name}.", nameof(command));
		}
	}

	/// <summary>
	/// Feeds one frame of wall time in and runs whole ticks: 10 per second at 1×, 2× and 4× as many
	/// at higher speeds. Returns the ticks run. Paused time is not owed afterwards. A frame time that
	/// is not a positive number runs nothing.
	/// </summary>
	public int Advance(double frameSeconds)
	{
		if (State.Paused)
		{
			State.TickDebt = 0;
			return 0;
		}
		if (!(frameSeconds > 0))
			return 0;

		var debt = State.TickDebt + Math.Min(frameSeconds, MaxFrameSeconds) * TicksPerSecond * State.Speed;

		var ticks = 0;
		while (debt >= 1.0 - Epsilon)
		{
			debt -= 1.0;
			Step();
			ticks++;
		}
		State.TickDebt = Math.Max(debt, 0);
		return ticks;
	}

	public IReadOnlyList<SimEvent> DrainEvents()
	{
		var drained = _events.ToArray();
		_events.Clear();
		return drained;
	}

	// One tick, in this order. It decides outcomes, so a change to it changes what a save and its command log replay.
	//  1. Goblin Need drain, goblin healing, Chaos, farms, then goblin Jobs.
	//  2. Hero steps. A Spike or a fall drains Nerve as it happens, and a Hero it breaks sets off home at once.
	//  3. Hits, so they land where goblins and Heroes end the tick.
	//  4. The Cleric heals what this tick hurt.
	//  5. The outnumbered Nerve drain, so this tick's dead outnumber nobody. A Hero it breaks sets off on the next Hero step.
	//  6. The arrival, last, so a Party that comes on its own starts where a summoned one does: standing on its edge, its first
	//     Hits and healing count on the next tick. It counts the stores as this tick's Jobs, Looting and Hits left them.
	internal void Step()
	{
		BeforeTick?.Invoke();
		State.Tick++;
		NeedsSystem.Drain(State);
		HealthSystem.Heal(State);
		ChaosSystem.Tick(State);
		FarmSystem.Grow(State);
		GuardRules.Assign(State);
		_jobs.Step(State, _events);
		if (_heroes.Step(State))
			RecheckReachability();
		CombatSystem.Step(State, _jobs, _events);
		ClericSystem.Heal(State, _events);
		NerveSystem.Step(State, _events);
		_heroes.Lure(State, _events);
	}
}
