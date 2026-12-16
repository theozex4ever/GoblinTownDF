using System;
using Godot;
using Goblins.Sim;

namespace AThousandGoblinsDeep;

/// <summary>The incidents that earn an Event icon.</summary>
public enum EventIconKind
{
	Shirk,
	Scuffle,
	Theft,
	LostHaul,
	Trap,
	Hit,
	Death,
}

/// <summary>
/// An incident as the presentation reads it: whose icon it is, which kind, and the names that fill its words' blanks. <see cref="Victim"/> is
/// the other goblin of a scuffle, the goblin a death is about, or whoever sprang a Spike. A trap's icon belongs to the <see cref="Tile"/> it
/// fired on, with a <see cref="Goblin"/> of -1.
/// </summary>
public readonly record struct Incident(int Goblin, EventIconKind Kind, string Victim = "", string Supply = "", string Hero = "", int Tile = -1);

/// <summary>
/// The one mapping from a sim event to its Event icon and its words: which events earn one and over which goblin (<see cref="Read"/>), each kind's
/// symbol, the label the colour key shows, and the caption and prewritten line the hover shows, in the goblin voice. A new kind of Event icon is
/// added here. Words may hold <c>{victim}</c>, <c>{supply}</c> or <c>{hero}</c>. Which line an icon gets is a plain count, never a random draw, so none of this
/// has any effect on the sim's randomness.
/// </summary>
public static class EventIcons
{
	/// <summary>The width and height of an Event icon on the map, in map pixels.</summary>
	public const int Size = 13;

	/// <summary>The plate every symbol sits on, and the rim round the plate.</summary>
	public static readonly Color PlateColor = new(0.87f, 0.82f, 0.70f);
	public static readonly Color RimColor = new(0.10f, 0.09f, 0.08f);
	// The grey of a Haul with nowhere to go, darker for the plate.
	static readonly Color LostHaulColor = new(0.38f, 0.42f, 0.50f);
	static readonly Color TrapColor = new(0.10f, 0.30f, 0.78f);

	/// <summary>The Event icon <paramref name="incident"/> earns, or null when it earns none. A scuffle's is the instigator's.</summary>
	public static Incident? Read(SimEvent incident, SimState s) => incident switch
	{
		ShirkStarted e => new(e.Goblin, EventIconKind.Shirk),
		ScuffleStarted e => new(e.Instigator, EventIconKind.Scuffle, Victim: NameOf(e.Victim, s)),
		TheftPickedUp e => new(e.Goblin, EventIconKind.Theft, Supply: e.Supply.ToString()),
		HaulCancelled e => new(e.Goblin, EventIconKind.LostHaul),
		GoblinSpiked e => new(-1, EventIconKind.Trap, Victim: GoblinNames.For(e.Goblin), Tile: e.Tile),
		HeroSpiked e => new(-1, EventIconKind.Trap, Victim: e.Hero >= 0 && e.Hero < s.HeroCount ? $"the {(HeroClass)s.HeroClass[e.Hero]}" : "someone", Tile: e.Tile),
		GoblinHit e => new(e.Goblin, EventIconKind.Hit, Hero: e.Hero >= 0 && e.Hero < s.HeroCount ? ((HeroClass)s.HeroClass[e.Hero]).ToString() : "Hero"),
		GoblinDied e => new(e.Goblin, EventIconKind.Death, Victim: NameOf(e.Goblin, s)),
		_ => null,
	};

	static string NameOf(int goblin, SimState s) => goblin >= 0 && goblin < s.GoblinCount ? GoblinNames.For(goblin) : "someone";

	/// <summary>What the colour key calls a kind's icon.</summary>
	public static string Label(EventIconKind kind) => kind switch
	{
		EventIconKind.Shirk => "Knocking off early",
		EventIconKind.Scuffle => "A scuffle, started",
		EventIconKind.Theft => "Helping itself",
		EventIconKind.Trap => "A Spike, sprung",
		EventIconKind.LostHaul => "A Haul, eaten",
		EventIconKind.Hit => "Taking a thumping",
		_ => "Dead, with dignity",
	};

	/// <summary>
	/// The heading over the line in the hover. A scuffle's names the victim, a theft's the supply, a hit's the Hero's class and a death's
	/// the fallen goblin, whichever line it got.
	/// </summary>
	public static string Caption(EventIconKind kind, string victim, string supply, string hero = "") => kind switch
	{
		EventIconKind.Hit => $"{Label(kind)} from the {hero}",
		EventIconKind.Death => $"{victim} has fallen",
		EventIconKind.Scuffle => $"{Label(kind)} with {victim}",
		EventIconKind.Theft => $"{Label(kind)} to {supply}",
		EventIconKind.Trap => $"{Label(kind)} by {victim}",
		_ => Label(kind),
	};

	static readonly string[] ShirkLines =
	[
		"Not shirking. Resting. Fiercely.",
		"The dig can wait. I cannot.",
		"I am on a very important sit.",
		"Work? Never heard of it.",
	];

	static readonly string[] ScuffleLines =
	[
		"Right, {victim}. Here is fine.",
		"{victim} knows what they did.",
		"Oi! {victim}! Yes, you!",
		"This is for the Grub, {victim}.",
	];

	static readonly string[] TheftLines =
	[
		"Just borrowing this {supply}. Forever.",
		"Finders keepers. Pile-ers weepers.",
		"This {supply} looked lonely.",
		"Nobody saw. Nobody ever does.",
	];

	static readonly string[] LostHaulLines =
	[
		"Someone ate my Haul. My Haul!",
		"I walked all this way for that?",
		"That was MY errand. Eaten.",
		"My Haul had a future.",
	];

	static readonly string[] TrapLines =
	[
		"{victim} found the Spike. Firmly.",
		"The Spike works. Ask {victim}.",
		"{victim} did not read the floor.",
		"Ow, said {victim}, among other things.",
	];

	static readonly string[] HitLines =
	[
		"Ow. The {hero} started it.",
		"Rude. Very rude. Also ow.",
		"I was using that bit of me.",
		"The {hero} will be hearing about this.",
	];

	static readonly string[] DeathLines =
	[
		"I was on my break.",
		"Tell my Grub I loved it.",
		"This is going in my complaint.",
		"Nobody sit in my spot.",
	];

	static string[] Lines(EventIconKind kind) => kind switch
	{
		EventIconKind.Shirk => ShirkLines,
		EventIconKind.Scuffle => ScuffleLines,
		EventIconKind.Theft => TheftLines,
		EventIconKind.Trap => TrapLines,
		EventIconKind.LostHaul => LostHaulLines,
		EventIconKind.Hit => HitLines,
		_ => DeathLines,
	};

	/// <summary>How many lines a kind has; <see cref="Line"/> cycles through them.</summary>
	public static int LineCount(EventIconKind kind) => Lines(kind).Length;

	/// <summary>The line for the <paramref name="sequence"/>th icon (counted from 0, wrapping), with its blanks filled.</summary>
	public static string Line(EventIconKind kind, int sequence, string victim, string supply, string hero = "")
	{
		var lines = Lines(kind);
		var line = lines[((sequence % lines.Length) + lines.Length) % lines.Length].Replace("{victim}", victim).Replace("{supply}", supply).Replace("{hero}", hero);
		// "the Knight" may open a sentence.
		return char.ToUpperInvariant(line[0]) + line[1..];
	}

	// A Hit's red, brighter than a thief's crimson; a death is in ink.
	static readonly Color HitColor = new(0.90f, 0.28f, 0.02f);
	static readonly Color DeathColor = new(0.22f, 0.20f, 0.26f);

	/// <summary>The colour of a kind's symbol: the map's own colour for that misbehaviour, or else one of the icon's own.</summary>
	public static Color ColorOf(EventIconKind kind) => kind switch
	{
		EventIconKind.Shirk => WarrenView.ShirkColor,
		EventIconKind.Scuffle => WarrenView.FightColor,
		EventIconKind.Theft => WarrenView.ThiefColor,
		EventIconKind.Trap => TrapColor,
		EventIconKind.LostHaul => LostHaulColor,
		EventIconKind.Hit => HitColor,
		_ => DeathColor,
	};

	// The symbols, 9 by 9, '#' in the kind's colour: a slashed circle, a starburst, a mask, a crossed box, three spikes, a sword and a skull. Every one inks its middle pixel.
	static string[] Symbol(EventIconKind kind) => kind switch
	{
		EventIconKind.Shirk =>
		[
			"..#####..",
			".##...##.",
			"##....###",
			"#....##.#",
			"#...##..#",
			"#..##...#",
			"###....##",
			".##...##.",
			"..#####..",
		],
		EventIconKind.Scuffle =>
		[
			"#...#...#",
			".#..#..#.",
			"..#.#.#..",
			"...###...",
			"#########",
			"...###...",
			"..#.#.#..",
			".#..#..#.",
			"#...#...#",
		],
		EventIconKind.Theft =>
		[
			".........",
			".........",
			"#########",
			"#..###..#",
			"#..###..#",
			"#########",
			".###.###.",
			".........",
			".........",
		],
		EventIconKind.Trap =>
		[
			".........",
			"....#....",
			"....#....",
			"...###...",
			".#.###.#.",
			".#.###.#.",
			"#########",
			"#########",
			".........",
		],
		EventIconKind.LostHaul =>
		[
			"#########",
			"##.....##",
			"#.#...#.#",
			"#..#.#..#",
			"#...#...#",
			"#..#.#..#",
			"#.#...#.#",
			"##.....##",
			"#########",
		],
		EventIconKind.Hit =>
		[
			".......##",
			"......###",
			".....###.",
			"....###..",
			"#..###...",
			".####....",
			"..##.....",
			".##.#....",
			"##.......",
		],
		_ =>
		[
			"..#####..",
			".#######.",
			"##..#..##",
			"##..#..##",
			"#########",
			"####.####",
			".#######.",
			"..#.#.#..",
			"..#.#.#..",
		],
	};

	static readonly Texture2D?[] Textures = new Texture2D?[Enum.GetValues<EventIconKind>().Length];

	/// <summary>A kind's icon: its symbol on a rimmed plate, <see cref="Size"/> square, shared by the map, the hover and the colour key.</summary>
	public static Texture2D TextureOf(EventIconKind kind)
	{
		if (Textures[(int)kind] is { } made)
			return made;

		using var image = Image.CreateEmpty(Size, Size, false, Image.Format.Rgba8);
		image.Fill(RimColor);
		image.FillRect(new Rect2I(1, 1, Size - 2, Size - 2), PlateColor);
		// Clipped corners, so the plate reads as a badge rather than one more tile marker.
		foreach (var (x, y) in new[] { (0, 0), (Size - 1, 0), (0, Size - 1), (Size - 1, Size - 1) })
			image.SetPixel(x, y, Colors.Transparent);
		var symbol = Symbol(kind);
		var margin = (Size - symbol.Length) / 2;
		for (var y = 0; y < symbol.Length; y++)
		for (var x = 0; x < symbol[y].Length; x++)
			if (symbol[y][x] == '#')
				image.SetPixel(margin + x, margin + y, ColorOf(kind));
		return Textures[(int)kind] = ImageTexture.CreateFromImage(image);
	}

	/// <summary>A kind's icon as a HUD Control.</summary>
	public static TextureRect Icon(EventIconKind kind) => new()
	{
		Texture = TextureOf(kind),
		TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
		StretchMode = TextureRect.StretchModeEnum.KeepCentered,
		SizeFlagsVertical = Control.SizeFlags.ShrinkBegin,
		MouseFilter = Control.MouseFilterEnum.Ignore,
	};
}
