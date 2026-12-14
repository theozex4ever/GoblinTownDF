using System;
using Godot;
using Goblins.Sim;

namespace AThousandGoblinsDeep;

/// <summary>
/// The Heroes on the map: a placeholder figure with a class letter for each, a Health bar over any below full Health, and a
/// Downed one laid flat and greyed. A Hero one level off is a faint square, as a goblin is. Reads sim state; never writes it.
/// </summary>
public partial class WarrenView
{
	public static readonly Color HeroInkColor = new(0.07f, 0.06f, 0.055f);
	public static readonly Color HealthBarBackColor = new(0.07f, 0.06f, 0.055f);
	public static readonly Color HealthBarColor = new(0.92f, 0.36f, 0.28f);
	static readonly Color DownedTint = new(0.45f, 0.43f, 0.42f);
	const int HeroFontSize = 9;
	// Heroes sharing a tile stand a torso apart, so none hides another's letter; they spill into the tiles beside.
	const int HeroSpread = 10;

	/// <summary>A Hero class's colour on the map, the colour key and the Inspector.</summary>
	public static Color HeroColor(HeroClass heroClass) => heroClass switch
	{
		HeroClass.Knight => new Color(0.60f, 0.72f, 0.95f),
		HeroClass.Rogue => new Color(0.24f, 0.22f, 0.36f),
		HeroClass.Cleric => new Color(0.97f, 0.91f, 0.66f),
		_ => throw new ArgumentOutOfRangeException(nameof(heroClass), heroClass, "No colour for this Hero class."),
	};

	/// <summary>
	/// The torso of the figure of a Hero at map cell (<paramref name="x"/>, <paramref name="y"/>), number <paramref name="slot"/> of the
	/// <paramref name="count"/> Heroes on that tile: upright, or lying flat for a Downed one.
	/// </summary>
	public static Rect2 HeroBodyRect(int x, int y, int slot, int count, bool downed)
	{
		var origin = HeroOrigin(x, y, slot, count);
		return downed ? new Rect2(origin + new Vector2(1, 9), new Vector2(11, 8)) : new Rect2(origin + new Vector2(4, 7), new Vector2(10, 10));
	}

	/// <summary>The Health bar of the same Hero, along the top of its tile; Heroes sharing a tile have theirs stacked.</summary>
	public static Rect2 HeroBarRect(int x, int y, int slot) => new(x * CellSize + 2, y * CellSize - 2 - slot * 3, CellSize - 4, 3);

	static Vector2 HeroOrigin(int x, int y, int slot, int count) =>
		new(x * CellSize + (int)((slot - (count - 1) / 2f) * HeroSpread), y * CellSize);

	void DrawHeroes(SimState s)
	{
		var layer = s.Width * s.Height;
		for (var h = 0; h < s.HeroCount; h++)
		{
			var state = (HeroState)s.HeroState[h];
			if (state == HeroState.Gone)
				continue;

			var tile = s.HeroTile[h];
			var (x, y, z) = (tile % s.Width, tile / s.Width % s.Height, tile / layer);
			var heroClass = (HeroClass)s.HeroClass[h];
			if (z != ViewZ)
			{
				if (Math.Abs(z - ViewZ) == 1)
					DrawRect(new Rect2(x * CellSize + 6, y * CellSize + 6, CellSize - 12, CellSize - 12), new Color(HeroColor(heroClass), 0.45f));
				continue;
			}

			var slot = 0;
			var count = 0;
			for (var other = 0; other < s.HeroCount; other++)
				if (s.HeroTile[other] == tile && (HeroState)s.HeroState[other] != HeroState.Gone)
				{
					count++;
					if (other < h)
						slot++;
				}

			DrawHero(heroClass, x, y, slot, count, state == HeroState.Downed);
			var max = HeroRules.MaxHealth(heroClass);
			if (s.HeroHealth[h] >= max)
				continue;
			var bar = HeroBarRect(x, y, slot);
			DrawRect(bar, HealthBarBackColor);
			DrawRect(new Rect2(bar.Position, new Vector2(bar.Size.X * s.HeroHealth[h] / max, bar.Size.Y)), HealthBarColor);
		}
	}

	void DrawHero(HeroClass heroClass, int x, int y, int slot, int count, bool downed)
	{
		var body = HeroBodyRect(x, y, slot, count, downed);
		var colour = downed ? HeroColor(heroClass).Lerp(DownedTint, 0.5f) : HeroColor(heroClass);
		var head = downed ? new Vector2(body.End.X + 3, body.GetCenter().Y) : new Vector2(body.GetCenter().X, body.Position.Y - 3);
		DrawCircle(head, 4, HeroInkColor);
		DrawCircle(head, 3, colour);
		DrawRect(body.Grow(1), HeroInkColor);
		DrawRect(body, colour);

		var letter = heroClass.ToString()[..1];
		var width = ThemeDB.FallbackFont.GetStringSize(letter, HorizontalAlignment.Left, -1, HeroFontSize).X;
		var ink = heroClass == HeroClass.Rogue ? Colors.White : HeroInkColor;
		DrawString(ThemeDB.FallbackFont, new Vector2(body.GetCenter().X - width / 2, body.End.Y - 1), letter, HorizontalAlignment.Left, -1, HeroFontSize, ink);

		// A fallen Hero is struck through the head, so it never reads as one merely lying about.
		if (!downed)
			return;
		DrawLine(head + new Vector2(-3, -3), head + new Vector2(3, 3), HealthBarColor, 2);
		DrawLine(head + new Vector2(3, -3), head + new Vector2(-3, 3), HealthBarColor, 2);
	}
}
