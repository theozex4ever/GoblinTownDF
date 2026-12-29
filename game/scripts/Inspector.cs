using System.Collections.Generic;
using Goblins.Sim;

namespace AThousandGoblinsDeep;

/// <summary>One Need meter of an inspected goblin.</summary>
public readonly record struct MeterReading(Need Need, int Value);

/// <summary>The words of an inspected goblin's live Event icon: its kind, a <see cref="Caption"/> naming what happened and a <see cref="Line"/> in the goblin voice.</summary>
public readonly record struct IncidentReading(EventIconKind Kind, string Caption, string Line);

/// <summary>
/// One goblin on an inspected tile: its <see cref="Title"/> (stable name and Role), what it is <see cref="Doing"/> in plain words, its meters, its
/// <see cref="Chaos"/>, whether it is <see cref="Shirking"/>, <see cref="Fighting"/> in any stage of a fight, <see cref="Stealing"/> in any stage of a theft, <see cref="Fleeing"/> a Hero or <see cref="Cornered"/> by one (the map wears a marker for each), a <see cref="Note"/> in the goblin voice, and the <see cref="Incident"/> of its Event icon while that is live.
/// </summary>
public readonly record struct GoblinReading(string Title, string Doing, IReadOnlyList<MeterReading> Meters, int Chaos, bool Shirking, string Note, bool Fighting = false, bool Stealing = false, IncidentReading? Incident = null, bool Fleeing = false, bool Cornered = false)
{
	/// <summary>The goblin's index and Role, which pick the sprite in its portrait.</summary>
	public int Goblin { get; init; }
	public Role Role { get; init; }
}

/// <summary>
/// One material's count on an inspected tile. <see cref="Full"/> marks a Pile count at capacity; <see cref="Waiting"/> marks
/// a loose material whose Haul waits for a Pile with room it can be carried to.
/// </summary>
public readonly record struct StockLine(Material Material, int Count, bool Full, bool Waiting);

/// <summary>
/// What the Inspector shows: a <see cref="Title"/> (a goblin's name and Role, or what the tile is), what it is <see cref="Doing"/> (a Task in
/// plain words, or what is marked on the tile), the goblin's meters, the tile's stock, and a <see cref="Note"/> in the goblin voice.
/// An empty Title means nothing is under the cursor. When goblins stand on the tile, <see cref="Goblins"/> lists every one of them in index order, and
/// Title, Doing, Meters and Note describe the first, which a caller that wants a single goblin can use.
/// </summary>
public sealed record Inspection(string Title, string Doing, IReadOnlyList<MeterReading> Meters, IReadOnlyList<StockLine> Stock, string Note, IReadOnlyList<GoblinReading> Goblins)
{
	/// <summary>Every Hero on the tile, in index order. With Heroes and no goblins, Title and Doing name the first and its goal.</summary>
	public IReadOnlyList<HeroReading> Heroes { get; init; } = [];

	/// <summary>The words of the trap icon at the tile, while that is live, whoever else is there.</summary>
	public IncidentReading? Trap { get; init; }

	/// <summary>The words of each live death icon over the tile: the goblins that fell here a moment ago, in index order.</summary>
	public IReadOnlyList<IncidentReading> Fallen { get; init; } = [];

	/// <summary>With the Trap Tool picked, one line in the goblin voice for why this tile would refuse a Spike; empty when it would not.</summary>
	public string Refusal { get; init; } = "";

	public Inspection(string title, string doing, IReadOnlyList<MeterReading> meters, IReadOnlyList<StockLine> stock, string note)
		: this(title, doing, meters, stock, note, [])
	{
	}

	public static readonly Inspection Nothing = new("", "", [], [], "");
}

/// <summary>Reads what is on one tile for the Inspector. Reads sim state; never writes it.</summary>
public static class Inspector
{
	/// <summary>
	/// Every goblin and Hero on the tile, in index order, ahead of anything else there; else the tile itself. <paramref name="icons"/> gives each
	/// goblin with a live Event icon its words, each death still shown its own, and a live trap icon at the tile its own, whoever else is there.
	/// </summary>
	public static Inspection Inspect(SimState s, int tile, EventIconBoard? icons = null, bool trapTool = false) =>
		InspectStanding(s, tile, icons) with
		{
			Trap = icons?.OnTile(tile) is { } trap ? new IncidentReading(trap.Kind, trap.Caption, trap.Line) : null,
			Fallen = FallenAt(s, tile, icons),
			Refusal = trapTool ? RefusalWords(s, tile)
				: JobSystem.CorpseAt(s, tile) is var dead && dead >= 0 ? $"{GoblinNames.For(dead)} awaits a final undignified errand." : GuardRules.IsMarked(s, tile) ? "Guard Post. Someone has to look official." : "",
		};

	/// <summary>
	/// Why the Trap Tool would skip the tile, in the goblin voice and under a line long; empty when it takes a Spike. The sim decides
	/// (<see cref="SpikeRules.Refusal"/>), and this only words it.
	/// </summary>
	public static string RefusalWords(SimState s, int tile) => SpikeRules.Refusal(s, tile) switch
	{
		SpikeRefusal.NotFloor => s.KindAt(tile) switch
		{
			TileKind.Stairs => "Stairs. A Spike here would make the climb very short.",
			TileKind.OpenAir => "Open air. A Spike will not stand on that, and neither will anyone else.",
			_ => "Solid rock. A Spike wants floor, and has said so more than once.",
		},
		SpikeRefusal.Room => $"The {RoomName(s.RoomAt(tile))} is here already, and did not ask for company.",
		SpikeRefusal.Designated => "Marked for stairs already. A Spike here would only get dug up.",
		SpikeRefusal.GuardPost => "A Guard Post is here. The Brute has objected in writing.",
		SpikeRefusal.Spike => "A Spike is here already. It is not sharing.",
		_ => "",
	};

	static IReadOnlyList<IncidentReading> FallenAt(SimState s, int tile, EventIconBoard? icons)
	{
		var fallen = new List<IncidentReading>();
		if (icons is null)
			return fallen;
		for (var g = 0; g < s.GoblinCount; g++)
			if (s.IsDead(g) && s.TileIndex(s.GoblinX[g], s.GoblinY[g], s.GoblinZ[g]) == tile && icons.Of(g) is { Kind: EventIconKind.Death } icon)
				fallen.Add(new IncidentReading(icon.Kind, icon.Caption, icon.Line));
		return fallen;
	}

	static Inspection InspectStanding(SimState s, int tile, EventIconBoard? icons)
	{
		var goblins = GoblinHover.GoblinsAt(s, tile);
		var heroes = HeroReadings.At(s, tile, icons);
		if (goblins.Count == 0)
			return heroes.Count == 0 ? InspectTile(s, tile) : new Inspection(heroes[0].Title, heroes[0].Goal, [], [], "") { Heroes = heroes };

		var readings = new GoblinReading[goblins.Count];
		for (var i = 0; i < readings.Length; i++)
			readings[i] = ReadGoblin(s, goblins[i]) with
			{
				Incident = icons?.Of(goblins[i]) is { } icon ? new IncidentReading(icon.Kind, icon.Caption, icon.Line) : null,
			};
		var first = readings[0];
		return new Inspection(first.Title, first.Doing, first.Meters, [], first.Note, readings) { Heroes = heroes };
	}

	public static Inspection InspectGoblin(SimState s, int goblin, EventIconBoard icons)
	{
		var reading = ReadGoblin(s, goblin);
		if (icons.Of(goblin) is { } icon)
			reading = reading with { Incident = new IncidentReading(icon.Kind, icon.Caption, icon.Line) };
		return new Inspection(reading.Title, reading.Doing, reading.Meters, [], reading.Note, [reading]);
	}

	static GoblinReading ReadGoblin(SimState s, int goblin)
	{
		var grub = s.GoblinGrub[goblin];
		var grog = s.GoblinGrog[goblin];
		var sleep = s.GoblinSleep[goblin];
		var craving = NeedRules.LeadingCraving(grub, grog, sleep);
		var task = (GoblinTask)s.GoblinTask[goblin];
		var shirking = task == GoblinTask.Shirking;
		var fighting = GoblinTasks.IsFightTask(task);
		var stealing = GoblinTasks.IsTheftTask(task);
		var mood = task == GoblinTask.Sleeping ? "Fast asleep. Hunger and thirst may take a number."
			: GoblinTasks.IsCatchingBreath(s, goblin) ? "The danger has passed. The knees have not been told."
			: task == GoblinTask.Fleeing ? "Has made a tactical decision, at considerable speed."
			: task == GoblinTask.Cornered ? "Has run out of warren. The Hero now faces one very small fist."
			: task == GoblinTask.Attacking ? "Has found a problem, and means to solve it by hitting it."
			: shirking ? "Has withdrawn labour. The principle is very important, and so is the floor."
			: task is GoblinTask.Pursuing or GoblinTask.Scuffling ? "Has a grievance and a target. Dignity is taking cover."
			: task == GoblinTask.Scuffled ? "Was minding its work. The work has been rudely interrupted."
			: task == GoblinTask.Recovering ? "Sitting very still, in the manner of the recently thumped."
			: task is GoblinTask.Sneaking or GoblinTask.Pilfering or GoblinTask.MakingOff ? "Borrowing from everyone at once, and not planning to mention it."
			: task == GoblinTask.Scoffing ? "Eating in a corner, facing the wall. It tastes better when it is nobody's business."
			: task == GoblinTask.Stalled ? "Holding the evidence, with nowhere to put it down. Looking busy."
			: NeedRules.IsStarving(grub) ? "Starving, and bearing it at half speed with great dignity."
			: craving == Need.Sleep ? "Thinking about nothing but a lie-down, on anything flat."
			: craving != Need.None ? $"Thinking about nothing but {craving}."
			: "At peace with the world, and with lunch.";
		MeterReading[] meters = [new(Need.Grub, grub), new(Need.Grog, grog), new(Need.Sleep, sleep)];
		var role = (Role)s.GoblinRole[goblin];
		var doing = TaskWords(s, goblin);
		if (s.GoblinHealth[goblin] < HealthRules.MaxOf(role))
			doing += $". Health {s.GoblinHealth[goblin]} of {HealthRules.MaxOf(role)}";
		return new GoblinReading($"{GoblinNames.For(goblin)}, {role}", doing, meters, s.GoblinChaos[goblin], shirking, mood, fighting, stealing,
			Fleeing: task == GoblinTask.Fleeing, Cornered: task == GoblinTask.Cornered)
		{ Goblin = goblin, Role = role };
	}

	/// <summary>A goblin's Task in plain words, naming what it carries or where it is headed.</summary>
	public static string TaskWords(SimState s, int goblin)
	{
		var carried = (Material)s.GoblinCarry[goblin];
		var jobTile = s.GoblinJobTile[goblin];
		var position = s.TileIndex(s.GoblinX[goblin], s.GoblinY[goblin], s.GoblinZ[goblin]);
		return (GoblinTask)s.GoblinTask[goblin] switch
		{
			GoblinTask.Idle when (Role)s.GoblinRole[goblin] == Role.Brute && s.GoblinGuardPost[goblin] >= 0 => "Patrolling the Guard Post",
			GoblinTask.Idle => "Standing about, between jobs",
			GoblinTask.Wandering => "Wandering about, looking busy",
			GoblinTask.Walking => "Off to dig",
			GoblinTask.Digging => "Digging",
			GoblinTask.Fetching => "Off to fetch something loose",
			GoblinTask.PickingUp => "Picking something up",
			GoblinTask.Carrying when NeedsSystem.IsWaitingCarrier(s, goblin) => $"Holding {Word(carried)}, with nowhere to put it",
			GoblinTask.Carrying => $"Hauling {Word(carried)} to a Pile",
			GoblinTask.Dropping => $"Putting {Word(carried)} on a Pile",
			GoblinTask.Seeking => "Off to find Grub",
			GoblinTask.Eating => "Eating",
			GoblinTask.SeekingGrog => "Off for a drink",
			GoblinTask.Drinking => "Drinking",
			GoblinTask.Approaching => jobTile >= 0 ? $"Off to tend the {RoomName(s.RoomAt(jobTile))}" : "Off to tend something",
			GoblinTask.Tending => jobTile >= 0 ? $"Tending the {RoomName(s.RoomAt(jobTile))}" : "Tending",
			GoblinTask.SeekingHeap => "Looking for somewhere to sleep",
			GoblinTask.AwaitingBed => "Waiting for a free patch of floor. Every bed is spoken for",
			GoblinTask.Sleeping => s.RoomAt(position) == RoomKind.SleepingHeap ? "Asleep on a Heap" : "Asleep on the bare floor",
			GoblinTask.ToStone => "Off to get a Stone for a Spike",
			GoblinTask.TakingStone => "Choosing the pointiest Stone",
			GoblinTask.BringingStone => "Carrying a Stone to the Spike",
			GoblinTask.SettingSpike => "Setting a Spike, toes well back",
			GoblinTask.ToCorpse => "Off to see to the fallen",
			GoblinTask.ClearingCorpse => "Clearing a body. Someone has to.",
			GoblinTask.Gathering => "Off to fetch Fungus for brewing",
			GoblinTask.Taking => "Taking Fungus for brewing",
			GoblinTask.Bringing => "Taking Fungus to the Brewery",
			GoblinTask.Brewing => "Brewing",
			GoblinTask.Shirking => "Shirking, on the spot, in protest",
			GoblinTask.Pursuing => $"Stomping after {Other(s, goblin)} to start something",
			GoblinTask.Scuffling => $"Scuffling with {Other(s, goblin)}, with great commitment",
			GoblinTask.Scuffled => $"Being scuffled by {Other(s, goblin)}, under protest",
			GoblinTask.Recovering => $"Sitting down after a scuffle with {Other(s, goblin)}",
			GoblinTask.Sneaking => $"Creeping toward a Pile, eyeing the {Word(Stolen(s, goblin))}",
			GoblinTask.Pilfering => $"Pocketing a {Word(Stolen(s, goblin))}, very casually",
			GoblinTask.MakingOff => $"Making off with a {Word(Stolen(s, goblin))}, looking innocent",
			GoblinTask.Scoffing => $"Scoffing a stolen {Word(Stolen(s, goblin))}, in private",
			GoblinTask.Stalled => $"Stuck holding a stolen {Word(Stolen(s, goblin))}, nowhere to put it",
			GoblinTask.Fleeing when GoblinTasks.IsCatchingBreath(s, goblin) => "Catching its breath behind nothing in particular",
			GoblinTask.Fleeing when carried != Material.None => $"Legging it from {Pursuer(s, position)}, still clutching the {Word(carried)}",
			GoblinTask.Fleeing => $"Legging it from {Pursuer(s, position)}",
			GoblinTask.Cornered => $"Cornered by {Pursuer(s, position)}, and punching upwards",
			GoblinTask.Attacking => AttackWords(s, goblin),
			var task => task.ToString(),
		};
	}

	// The Hero a goblin on the tile is running from, by class. It may have left the level or fallen since the goblin last looked.
	static string Pursuer(SimState s, int tile)
	{
		var hero = FleeRules.NearestHero(s, tile);
		return hero < 0 ? "somebody large" : $"the {(HeroClass)s.HeroClass[hero]}";
	}

	// What an Attacking Brute is about: the Hero it is after, by class. That Hero may have gone since the Brute last looked, at the end of a tick.
	static string AttackWords(SimState s, int goblin)
	{
		var hero = s.GoblinHeroTarget[goblin];
		if (!HeroSystem.IsUp(s, hero))
			return "Looking round for someone else to hit";
		var heroClass = (HeroClass)s.HeroClass[hero];
		return CombatSystem.InReach(s, goblin, hero) ? $"Hitting the {heroClass}, with conviction" : $"Stomping off to hit the {heroClass}";
	}

	// The supply a thief set out to take.
	static Material Stolen(SimState s, int goblin) => (Material)s.GoblinTheftSupply[goblin];

	// The name of the other goblin of a fight.
	static string Other(SimState s, int goblin) => GoblinNames.For(s.GoblinFightPartner[goblin]);

	static Inspection InspectTile(SimState s, int tile)
	{
		var stock = new List<StockLine>();
		for (var material = Material.Dirt; (int)material <= SimState.CountedMaterials; material++)
		{
			var count = s.ItemCount(tile, material);
			if (count <= 0)
				continue;
			var stored = s.IsPile(tile);
			stock.Add(new StockLine(material, count, stored && count >= SimState.PileCapacity, !stored && !s.IsHaulReachable(tile, material)));
		}

		var room = s.RoomAt(tile);
		var kind = s.KindAt(tile);
		var spike = s.SpikeAt(tile);
		var title = kind switch
		{
			_ when spike != SpikeState.None => "Spike",
			TileKind.Solid => $"Solid {Word(s.MaterialAt(tile))}",
			TileKind.Stairs => "Stairs",
			TileKind.OpenAir => "Open air",
			_ when room != RoomKind.None => RoomName(room),
			_ => "Floor",
		};

		var doing = s.DesignationAt(tile) switch
		{
			DesignationKind.Dig => "Marked for digging",
			DesignationKind.DigStairs => "Marked for stairs",
			_ => spike != SpikeState.None ? SpikeDoing(s, tile) : RoomDoing(s, tile, room),
		};
		var progress = s.DigProgress[tile];
		if (s.DesignationAt(tile) != DesignationKind.None && progress > 0)
			doing += $", {progress * 100 / MaterialRules.DigTicks(s.MaterialAt(tile))}% dug";

		var note = s.DesignationAt(tile) != DesignationKind.None && !s.IsReachable(tile) ? "No goblin can reach it yet."
			: room == RoomKind.Pile ? stock.Count == 0 ? "An empty Pile, waiting with great dignity." : "Counted solemnly."
			: stock.Exists(line => line.Waiting) ? "Greyed things are waiting for a Pile with room. Patiently, for now."
			: spike == SpikeState.Armed ? "Points up. Goblins go round, when there is a round to go."
			: spike == SpikeState.Spent ? "It has done its bit and would like another Stone."
			: spike == SpikeState.Marked ? "A Spike in spirit, one Stone short of a Spike in fact."
			: "";
		return new Inspection(title, doing, [], stock, note);
	}

	static string SpikeDoing(SimState s, int tile)
	{
		var doing = s.SpikeAt(tile) switch
		{
			SpikeState.Armed => "Armed",
			SpikeState.Spent => "Sprung",
			_ => "Marked for a Spike",
		};
		return SpikeRules.IsBlockedByItems(s, tile) ? $"{doing}. Waiting for the floor to be cleared"
			: SpikeRules.IsWaitingForStone(s, tile) ? $"{doing}. Waiting for Stone on a Pile" : doing;
	}

	static string RoomDoing(SimState s, int tile, RoomKind room) => room switch
	{
		RoomKind.Brewery when BrewSystem.IsWaiting(s, tile) => "Waiting for a Pile with room for Grog",
		RoomKind.GrubPit or RoomKind.FungusFarm when s.FarmUnspawned[tile] > 0 =>
			$"{s.FarmUnspawned[tile]} {FarmSystem.CropOf(room)} still to come",
		RoomKind.GrubPit or RoomKind.FungusFarm when FarmSystem.IsTendOffered(s, tile) => "Wants tending",
		_ => "",
	};

	/// <summary>A Room's name as the Tools and the glossary write it.</summary>
	public static string RoomName(RoomKind room) => room switch
	{
		RoomKind.GrubPit => "Grub Pit",
		RoomKind.FungusFarm => "Fungus Farm",
		RoomKind.SleepingHeap => "Sleeping Heap",
		_ => room.ToString(),
	};

	// Dirt and stone are common nouns; Grub, Fungus and Grog are names.
	static string Word(Material material) => material is Material.Dirt or Material.Stone ? material.ToString().ToLowerInvariant() : material.ToString();
}
