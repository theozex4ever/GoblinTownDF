using System;
using Godot;
using Goblins.Sim;

namespace AThousandGoblinsDeep;

/// <summary>
/// The Heroes on the map: a sprite for each, in one of its class's looks, a Health bar over any below full Health, a
/// Downed one laid flat and greyed, and a fleeing one ringed and sweating. A Hero on a goblin's tile stands aside from it. A Hero one level off is a faint square, as a goblin
/// is. Reads sim state; never writes it.
/// </summary>
public partial class WarrenView
{
	public static readonly Color HeroInkColor = new(0.07f, 0.06f, 0.055f);
	public static readonly Color HealthBarBackColor = new(0.07f, 0.06f, 0.055f);
	public static readonly Color HealthBarColor = new(0.82f, 0.32f, 0.24f);
	/// <summary>The ring and sweat of a fleeing Hero, and the Inspector's Nerve bar.</summary>
	public static readonly Color RoutedColor = new(0.40f, 0.78f, 0.86f);
	static readonly Color DownedTint = new(0.45f, 0.43f, 0.42f);
	// Heroes sharing a tile stand a torso apart, so none hides another's letter; they spill into the tiles beside.
	const int HeroSpread = 10;
	// How far a Hero steps off a goblin's tile: past the goblin's face, craving pip and Health bar.
	const int HeroAside = 11;

	/// <summary>A Hero class's colour on the map, the colour key and the Inspector.</summary>
	public static Color HeroColor(HeroClass heroClass) => heroClass switch
	{
		HeroClass.Knight => new Color(0.50f, 0.58f, 0.74f),
		HeroClass.Rogue => new Color(0.24f, 0.22f, 0.36f),
		HeroClass.Cleric => new Color(0.84f, 0.77f, 0.57f),
		_ => throw new ArgumentOutOfRangeException(nameof(heroClass), heroClass, "No colour for this Hero class."),
	};

	/// <summary>
	/// Which way the Heroes on a tile step to leave a living goblin there in view: 1 to the right, -1 to the left on the map's east edge, and 0
	/// on a tile with none.
	/// </summary>
	public static int HeroAsideAt(SimState s, int tile)
	{
		for (var g = 0; g < s.GoblinCount; g++)
			if (!s.IsDead(g) && s.TileIndex(s.GoblinX[g], s.GoblinY[g], s.GoblinZ[g]) == tile)
				return tile % s.Width == s.Width - 1 ? -1 : 1;
		return 0;
	}

	/// <summary>
	/// The torso of the figure of a Hero at map cell (<paramref name="x"/>, <paramref name="y"/>), number <paramref name="slot"/> of the
	/// <paramref name="count"/> Heroes on that tile: upright, or lying flat for a Downed one. <paramref name="aside"/> is <see cref="HeroAsideAt"/>.
	/// </summary>
	public static Rect2 HeroBodyRect(int x, int y, int slot, int count, bool downed, int aside = 0)
	{
		var origin = HeroOrigin(x, y, slot, count, aside);
		return downed ? new Rect2(origin + new Vector2(1, 9), new Vector2(11, 8)) : new Rect2(origin + new Vector2(4, 2), new Vector2(10, 13));
	}

	/// <summary>
	/// The Health bar of the same Hero, over its head, which stands above its tile; Heroes sharing a tile have theirs stacked. On the map's
	/// top row it is under the tile.
	/// </summary>
	public static Rect2 HeroBarRect(int x, int y, int slot, int aside = 0)
	{
		var top = y > 0 ? y * CellSize - 11 - slot * 3 : (y + 1) * CellSize + slot * 3;
		return new Rect2(x * CellSize + 2 + aside * HeroAside, top, CellSize - 4, 3);
	}

	// Beside a goblin the Heroes of a tile spread away from it, all on one side.
	static Vector2 HeroOrigin(int x, int y, int slot, int count, int aside) => new(
		x * CellSize + (aside == 0 ? (int)((slot - (count - 1) / 2f) * HeroSpread) : aside * (HeroAside + slot * HeroSpread)),
		y * CellSize);

	// Which of the Heroes still on the map on its tile a Hero is, in index order, and how many there are.
	static (int Slot, int Count) SharingTile(SimState s, int hero)
	{
		var (slot, count) = (0, 0);
		for (var other = 0; other < s.HeroCount; other++)
			if (s.HeroTile[other] == s.HeroTile[hero] && (HeroState)s.HeroState[other] != HeroState.Gone)
			{
				count++;
				if (other < hero)
					slot++;
			}
		return (slot, count);
	}

	/// <summary>
	/// Everything of a Hero on the map: its sprite, upright or lying on its side, and its Health bar, hurt or not. An Event icon over the Hero sits
	/// beside this, so that it covers neither the figure nor the bar.
	/// </summary>
	public static Rect2 HeroFigureRect(SimState s, int hero)
	{
		var tile = s.HeroTile[hero];
		var (x, y) = (tile % s.Width, tile / s.Width % s.Height);
		var (slot, count) = SharingTile(s, hero);
		var aside = HeroAsideAt(s, tile);
		var bar = HeroBarRect(x, y, slot, aside);
		if ((HeroState)s.HeroState[hero] != HeroState.Downed)
			return HeroSpriteRect(x, y, slot, count, aside).Merge(bar);
		// A Downed Hero's sprite turns about the middle of its lying body, so its bounding box is the sprite's turned on its side.
		var centre = HeroBodyRect(x, y, slot, count, downed: true, aside).Position + new Vector2(8, 4);
		return new Rect2(centre - new Vector2(HeroSize.Y, HeroSize.X) / 2, new Vector2(HeroSize.Y, HeroSize.X)).Merge(bar);
	}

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

			var (slot, count) = SharingTile(s, h);
			var aside = HeroAsideAt(s, tile);
			var body = HeroBodyRect(x, y, slot, count, state == HeroState.Downed, aside);
			DrawHero(heroClass, h, HeroSpriteRect(x, y, slot, count, aside), state == HeroState.Downed);
			if (HeroSystem.IsRouted(s, h))
				DrawRouted(body);
			var max = HealthRules.MaxOf(heroClass);
			if (s.HeroHealth[h] >= max)
				continue;
			var bar = HeroBarRect(x, y, slot, aside);
			DrawRect(bar, HealthBarBackColor);
			DrawRect(new Rect2(bar.Position, new Vector2(bar.Size.X * s.HeroHealth[h] / max, bar.Size.Y)), HealthBarColor);
		}
	}

	/// <summary>The ring round a fleeing Hero's whole figure, head included, given its upright torso.</summary>
	public static Rect2 RoutedRingRect(Rect2 body) => new(body.Position - new Vector2(3, 9), body.Size + new Vector2(6, 12));

	// A ring round the figure and two drops of sweat flying off behind its head, so a routed Hero never reads as one strolling home.
	void DrawRouted(Rect2 body)
	{
		var ring = RoutedRingRect(body);
		DrawRect(ring.Grow(1), HeroInkColor, filled: false, width: 1);
		DrawRect(ring, RoutedColor, filled: false, width: 2);
		foreach (var drop in new[] { ring.Position + new Vector2(-2, 3), new Vector2(ring.End.X + 2, ring.Position.Y + 1) })
		{
			DrawCircle(drop, 3, HeroInkColor);
			DrawCircle(drop, 2, RoutedColor);
		}
	}

	/// <summary>
	/// The rectangle a Hero's sprite fills, upright: feet on the tile it stands on and head over the one behind, shifted as
	/// <see cref="HeroBodyRect"/> is when it shares that tile. A Downed Hero's sprite turns on its side about the middle of its lying body.
	/// </summary>
	public static Rect2 HeroSpriteRect(int x, int y, int slot, int count, int aside = 0) =>
		new(HeroOrigin(x, y, slot, count, aside) + HeroStand, HeroSize);

	// A Hero's sprite, and where it stands against its tile's corner.
	static readonly Vector2 HeroSize = new(20, 28);
	static readonly Vector2 HeroStand = new(-1, -10);

	/// <summary>Where a Downed Hero's head lies: at the right end of its body, where the sprite's top turns to.</summary>
	public static Vector2 DownedHeadAt(Rect2 lying) => new(lying.End.X + 3, lying.GetCenter().Y);

	void DrawHero(HeroClass heroClass, int hero, Rect2 sprite, bool downed)
	{
		var texture = HeroSprites.Of(heroClass, hero);
		if (!downed)
		{
			DrawTextureRect(texture, sprite, tile: false);
			return;
		}

		// A fallen Hero lies on its side, greyed, head to the right, and is struck through the head so it never reads as one resting.
		var lying = HeroBodyRect(0, 0, 0, 1, downed: true).Position + sprite.Position - HeroStand;
		var centre = lying + new Vector2(8, 4);
		DrawSetTransform(centre, Mathf.Pi / 2, Vector2.One);
		DrawTextureRect(texture, new Rect2(-HeroSize / 2, HeroSize), tile: false, modulate: DownedTint.Lerp(Colors.White, 0.35f));
		DrawSetTransform(Vector2.Zero, 0, Vector2.One);
		var head = DownedHeadAt(new Rect2(lying, new Vector2(11, 8)));
		DrawLine(head + new Vector2(-3, -3), head + new Vector2(3, 3), HealthBarColor, 2);
		DrawLine(head + new Vector2(3, -3), head + new Vector2(-3, 3), HealthBarColor, 2);
	}
}
