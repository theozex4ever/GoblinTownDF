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
	HeroHit,
	HeroDowned,
	HeroRouted,
	HeroHealed,
	HeroLooted,
}

/// <summary>
/// An incident as the presentation reads it: whose icon it is, which kind, and the names that fill its words' blanks. <see cref="Victim"/> is
/// the other goblin of a scuffle, the goblin a death is about, or whoever sprang a Spike. A trap's icon belongs to the <see cref="Tile"/> it
/// fired on, with a <see cref="Goblin"/> of -1. An icon over a Hero has a <see cref="HeroIndex"/>, with a <see cref="Goblin"/> of -1 and its class in <see cref="Hero"/>;
/// there <see cref="Victim"/> is the goblin that hit it or the Hero that healed it, and <see cref="Supply"/> what the Rogue took.
/// </summary>
public readonly record struct Incident(int Goblin, EventIconKind Kind, string Victim = "", string Supply = "", string Hero = "", int Tile = -1, int HeroIndex = -1);

/// <summary>
/// The one mapping from a sim event to its Event icon and its words: which events earn one and over which goblin (<see cref="Read"/>), each kind's
/// symbol, the label the colour key shows, and the caption and prewritten line the hover shows, in the goblin voice. A new kind of Event icon is
/// added here. The Heroes' icons are the ones for a Hero hit, Downed, Routed, healed or looting (<see cref="IsHeroKind"/>); they sit over the Hero. Words may hold <c>{victim}</c>, <c>{supply}</c> or <c>{hero}</c>. Which line an icon gets is a plain count, never a random draw, so none of this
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
		HeroHit e => OverHero(s, e.Hero, EventIconKind.HeroHit, victim: NameOf(e.Goblin, s)),
		HeroDowned e => OverHero(s, e.Hero, EventIconKind.HeroDowned),
		HeroRouted e => OverHero(s, e.Hero, EventIconKind.HeroRouted),
		HeroHealed e => OverHero(s, e.Healed, EventIconKind.HeroHealed, victim: e.Healer == e.Healed ? "itself" : $"the {ClassOf(e.Healer, s)}"),
		HeroLooted e => OverHero(s, e.Hero, EventIconKind.HeroLooted, supply: e.Supply.ToString()),
		_ => null,
	};

	/// <summary>Whether a kind's icon sits over a Hero, rather than over a goblin or a tile.</summary>
	public static bool IsHeroKind(EventIconKind kind) => kind >= EventIconKind.HeroHit;

	static Incident? OverHero(SimState s, int hero, EventIconKind kind, string victim = "", string supply = "") =>
		hero >= 0 && hero < s.HeroCount ? new Incident(-1, kind, Victim: victim, Supply: supply, Hero: ClassOf(hero, s), HeroIndex: hero) : null;

	static string ClassOf(int hero, SimState s) => hero >= 0 && hero < s.HeroCount ? ((HeroClass)s.HeroClass[hero]).ToString() : "Hero";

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
		EventIconKind.HeroHit => "A Hero, thumped",
		EventIconKind.HeroDowned => "A Hero, laid out",
		EventIconKind.HeroRouted => "A Hero, bolting",
		EventIconKind.HeroHealed => "Mended by a Cleric",
		EventIconKind.HeroLooted => "A sack, filling",
		_ => "Dead, with dignity",
	};

	/// <summary>
	/// The heading over the line in the hover. A scuffle's names the victim, a theft's the supply, a hit's the Hero's class and a death's
	/// the fallen goblin, whichever line it got. A Hero's names its class: who hit it (a goblin) or healed it, and what it is about.
	/// </summary>
	public static string Caption(EventIconKind kind, string victim, string supply, string hero = "") => kind switch
	{
		EventIconKind.Hit => $"{Label(kind)} from the {hero}",
		EventIconKind.Death => $"{victim} has fallen",
		EventIconKind.Scuffle => $"{Label(kind)} with {victim}",
		EventIconKind.Theft => $"{Label(kind)} to {supply}",
		EventIconKind.Trap => $"{Label(kind)} by {victim}",
		EventIconKind.HeroHit => $"The {hero}, thumped by {victim}",
		EventIconKind.HeroDowned => $"The {hero}, laid out",
		EventIconKind.HeroRouted => $"The {hero}, bolting",
		EventIconKind.HeroHealed => $"The {hero}, mended by {victim}",
		EventIconKind.HeroLooted => $"The {hero}, filling its sack",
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

	// A Hero speaks, and has a snob's idea of what was agreed beforehand.
	static readonly string[] HeroHitLines =
	[
		"I was told goblins run away.",
		"That was a very small fist. Ow.",
		"{victim} hit me. On purpose.",
		"Nobody warned me about the fists.",
	];

	static readonly string[] HeroDownedLines =
	[
		"I am not dead. I am resting. Heroically.",
		"Tell the bards I fell nobly.",
		"This is a tactical lie-down.",
		"Put down that I was outnumbered.",
	];

	static readonly string[] HeroRoutedLines =
	[
		"Remembered an errand. Urgent. Elsewhere.",
		"Strategic withdrawal. At speed.",
		"I left the oven on. At home. Far away.",
		"Not running. Advancing, to the rear.",
	];

	static readonly string[] HeroHealedLines =
	[
		"Good as new. Good as nearly new.",
		"Better. Slightly. Spiritually, very.",
		"Whole again. The goblins will be thrilled.",
		"Healed, and ready to be hit again.",
	];

	static readonly string[] HeroLootedLines =
	[
		"One for me. One for me. One for me.",
		"Your Grub is in safe hands. Mine.",
		"Not stealing. Redistributing. Upward.",
		"Just the one. And the rest.",
	];

	static string[] Lines(EventIconKind kind) => kind switch
	{
		EventIconKind.Shirk => ShirkLines,
		EventIconKind.Scuffle => ScuffleLines,
		EventIconKind.Theft => TheftLines,
		EventIconKind.Trap => TrapLines,
		EventIconKind.LostHaul => LostHaulLines,
		EventIconKind.Hit => HitLines,
		EventIconKind.HeroHit => HeroHitLines,
		EventIconKind.HeroDowned => HeroDownedLines,
		EventIconKind.HeroRouted => HeroRoutedLines,
		EventIconKind.HeroHealed => HeroHealedLines,
		EventIconKind.HeroLooted => HeroLootedLines,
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
	// The Heroes' own: a shield of slate, the red of the map's strike through a Downed Hero's head, the Routed ring's cyan darkened for the plate, a Cleric's
	// green and a sack's brown.
	static readonly Color HeroHitColor = new(0.34f, 0.40f, 0.62f);
	static readonly Color HeroDownedColor = new(0.82f, 0.32f, 0.24f);
	static readonly Color HeroRoutedColor = new(0.12f, 0.52f, 0.62f);
	static readonly Color HeroHealedColor = new(0.22f, 0.58f, 0.30f);
	static readonly Color HeroLootedColor = new(0.62f, 0.42f, 0.14f);

	/// <summary>The colour of a kind's symbol: the map's own colour for that misbehaviour, or else one of the icon's own.</summary>
	public static Color ColorOf(EventIconKind kind) => kind switch
	{
		EventIconKind.Shirk => WarrenView.ShirkColor,
		EventIconKind.Scuffle => WarrenView.FightColor,
		EventIconKind.Theft => WarrenView.ThiefColor,
		EventIconKind.Trap => TrapColor,
		EventIconKind.LostHaul => LostHaulColor,
		EventIconKind.Hit => HitColor,
		EventIconKind.HeroHit => HeroHitColor,
		EventIconKind.HeroDowned => HeroDownedColor,
		EventIconKind.HeroRouted => HeroRoutedColor,
		EventIconKind.HeroHealed => HeroHealedColor,
		EventIconKind.HeroLooted => HeroLootedColor,
		_ => DeathColor,
	};

	// The symbols, 9 by 9, '#' in the kind's colour: a slashed circle, a starburst, a mask, a crossed box, three spikes, a sword and a skull; for the Heroes, a cracked shield, a sword stuck in the ground, an arrow for the exit, a plus and a sack. Every one inks its middle pixel.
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
		EventIconKind.HeroHit =>
		[
			"#####.###",
			"#####.###",
			"####.####",
			"####.####",
			"###.#####",
			"###.#####",
			".#######.",
			"..#####..",
			"...###...",
		],
		EventIconKind.HeroDowned =>
		[
			"....#....",
			"....#....",
			".#######.",
			"....#....",
			"....#....",
			"....#....",
			"....#....",
			"...###...",
			"#########",
		],
		EventIconKind.HeroRouted =>
		[
			"....#....",
			"....##...",
			"....###..",
			"#...####.",
			"#########",
			"#...####.",
			"....###..",
			"....##...",
			"....#....",
		],
		EventIconKind.HeroHealed =>
		[
			"...###...",
			"...###...",
			"...###...",
			"#########",
			"#########",
			"#########",
			"...###...",
			"...###...",
			"...###...",
		],
		EventIconKind.HeroLooted =>
		[
			"...###...",
			"....#....",
			"...###...",
			"..#####..",
			".#######.",
			"#########",
			"#########",
			".#######.",
			"..#####..",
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
