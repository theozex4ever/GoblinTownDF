using System;
using Godot;
using Goblins.Sim;

namespace AThousandGoblinsDeep;

/// <summary>
/// The goblin and Hero artwork. Each body has a few looks, picked by its index, so a goblin keeps its look for the whole run; the choice is
/// cosmetic and never touches the sim. Has no simulation state.
/// </summary>
internal static class GoblinSprites
{
	public const int GruntLooks = 5;
	public const int BruteLooks = 3;

	static readonly Texture2D?[] Grunts = new Texture2D?[GruntLooks];
	static readonly Texture2D?[] Brutes = new Texture2D?[BruteLooks];

	public static string GruntPath(int look) => $"res://art/goblins/grunt-{look % GruntLooks + 1}.png";
	public static string BrutePath(int look) => $"res://art/goblins/brute-{look % BruteLooks + 1}.png";

	public static Texture2D Grunt(int look) => Grunts[look % GruntLooks] ??= GD.Load<Texture2D>(GruntPath(look));
	public static Texture2D Brute(int look) => Brutes[look % BruteLooks] ??= GD.Load<Texture2D>(BrutePath(look));

	/// <summary>The file of goblin <paramref name="goblin"/>'s sprite.</summary>
	public static string PathOf(SimState s, int goblin) => (Role)s.GoblinRole[goblin] == Role.Brute ? BrutePath(goblin) : GruntPath(goblin);

	/// <summary>The sprite of goblin <paramref name="goblin"/>: its Role's art, in the look its index picks.</summary>
	public static Texture2D Of(SimState s, int goblin) =>
		(Role)s.GoblinRole[goblin] == Role.Brute ? Brute(goblin) : Grunt(goblin);
}

internal static class HeroSprites
{
	public const int Looks = 3;

	static readonly Texture2D?[,] Cache = new Texture2D?[3, Looks];

	static string FileName(HeroClass heroClass) => heroClass switch
	{
		HeroClass.Knight => "knight",
		HeroClass.Rogue => "rogue",
		HeroClass.Cleric => "cleric",
		_ => throw new ArgumentOutOfRangeException(nameof(heroClass), heroClass, "No sprite for this Hero class."),
	};

	/// <summary>The file of Hero <paramref name="hero"/>'s sprite: its class's art, in the look its index picks.</summary>
	public static string PathOf(HeroClass heroClass, int hero) => $"res://art/heroes/{FileName(heroClass)}-{hero % Looks + 1}.png";

	public static Texture2D Of(HeroClass heroClass, int hero) => Cache[(int)heroClass, hero % Looks] ??= GD.Load<Texture2D>(PathOf(heroClass, hero));
}
