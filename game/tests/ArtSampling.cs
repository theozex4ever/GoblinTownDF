using System;
using System.Collections.Generic;
using Godot;
using Goblins.Sim;

namespace AThousandGoblinsDeep;

/// <summary>
/// What the map draws from its art at 1× zoom, worked out from the PNGs: art drawn into a smaller rectangle is filtered bilinearly, exactly
/// as the renderer does. Pixel checks compare renders against this, so they test the drawing and not a copy of the art.
/// </summary>
internal static class ArtSampling
{
	static readonly Dictionary<string, Image> Images = new();

	public static Image Load(string path)
	{
		if (!Images.TryGetValue(path, out var image))
		{
			image = GD.Load<Texture2D>(path).GetImage();
			image.Decompress();
			Images[path] = image;
		}
		return image;
	}

	/// <summary>
	/// What <paramref name="image"/> (or its <paramref name="region"/>), drawn into <paramref name="drawn"/>, shows at map pixel
	/// (<paramref name="px"/>, <paramref name="py"/>): its colour where every texel the filter reads is opaque, transparent where none is,
	/// and null at an edge, where the blend depends on the import's alpha handling and a check should not judge.
	/// </summary>
	public static Color? Drawn(Image image, Rect2 drawn, int px, int py, Rect2? region = null)
	{
		var source = region ?? new Rect2(0, 0, image.GetWidth(), image.GetHeight());
		var u = source.Position.X + (px + 0.5f - drawn.Position.X) * source.Size.X / drawn.Size.X - 0.5f;
		var v = source.Position.Y + (py + 0.5f - drawn.Position.Y) * source.Size.Y / drawn.Size.Y - 0.5f;
		var (x0, y0) = ((int)Math.Floor(u), (int)Math.Floor(v));
		var (fx, fy) = (u - x0, v - y0);
		var colour = new Color(0, 0, 0, 0);
		var (opaque, clear) = (true, true);
		for (var j = 0; j < 2; j++)
		for (var i = 0; i < 2; i++)
		{
			var weight = (i == 0 ? 1 - fx : fx) * (j == 0 ? 1 - fy : fy);
			if (weight < 0.0001f)
				continue;
			var texel = image.GetPixel(Math.Clamp(x0 + i, 0, image.GetWidth() - 1), Math.Clamp(y0 + j, 0, image.GetHeight() - 1));
			opaque &= texel.A > 0.99f;
			clear &= texel.A < 0.01f;
			colour += texel * weight;
		}
		return opaque ? new Color(colour.R, colour.G, colour.B) : clear ? Colors.Transparent : null;
	}

	/// <summary>The terrain atlas <paramref name="name"/> at pixel (<paramref name="x"/>, <paramref name="y"/>) of map cell (cx, cy) on level z, away from any wall's edge or shadow.</summary>
	public static Color Terrain(string name, int cx, int cy, int z, int x, int y)
	{
		var cell = new Rect2(cx * WarrenView.CellSize, cy * WarrenView.CellSize, WarrenView.CellSize, WarrenView.CellSize);
		return Drawn(Load($"res://art/terrain/{name}.png"), cell, (int)cell.Position.X + x, (int)cell.Position.Y + y, WarrenView.AtlasRegion(cx, cy, z))!.Value;
	}

	/// <summary>Goblin <paramref name="goblin"/>'s sprite at pixel (x, y) of its tile, starving-tinted if asked; null at an edge, transparent where it is clear.</summary>
	public static Color? Goblin(SimState s, int goblin, int x, int y, bool starving = false)
	{
		var path = GoblinSprites.PathOf(s, goblin);
		var cell = new Vector2(s.GoblinX[goblin], s.GoblinY[goblin]) * WarrenView.CellSize;
		var colour = Drawn(Load(path), WarrenView.BodyRect(s, goblin), (int)cell.X + x, (int)cell.Y + y);
		return starving && colour is { A: > 0.99f } c ? c * WarrenView.StarvingGoblinColor : colour;
	}

	/// <summary>Whether the render shows Hero <paramref name="hero"/>'s upright sprite in <paramref name="sprite"/>: nine in ten of the pixels its art fills have its colours, so a ring or a bar over it does no harm.</summary>
	public static bool ShowsHero(Image render, HeroClass heroClass, int hero, Rect2 sprite)
	{
		var art = Load(HeroSprites.PathOf(heroClass, hero));
		var (filled, shown) = (0, 0);
		for (var py = (int)sprite.Position.Y; py < (int)sprite.End.Y; py++)
		for (var px = (int)sprite.Position.X; px < (int)sprite.End.X; px++)
		{
			if (Drawn(art, sprite, px, py) is not { A: > 0.99f } expected)
				continue;
			filled++;
			var actual = render.GetPixel(px, py);
			if (Math.Abs(actual.R - expected.R) < 0.03f && Math.Abs(actual.G - expected.G) < 0.03f && Math.Abs(actual.B - expected.B) < 0.03f)
				shown++;
		}
		return filled > 0 && shown >= filled * 0.9f;
	}

	/// <summary>As <see cref="Goblin"/>, for a pixel the check knows is inside the body: fails loudly if the art has moved it to an edge.</summary>
	public static Color Body(SimState s, int goblin, int x, int y, bool starving = false) =>
		Goblin(s, goblin, x, y, starving) is { A: > 0.99f } c ? c
			: throw new Exception($"Goblin {goblin}'s pixel ({x}, {y}) is not inside its sprite: pick a point the art fills.");
}
