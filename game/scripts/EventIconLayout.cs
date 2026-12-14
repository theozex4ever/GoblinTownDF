using System;
using System.Collections.Generic;
using Godot;

namespace AThousandGoblinsDeep;

/// <summary>Where Event icons go on the map. Pure geometry; nothing here draws.</summary>
public static class EventIconLayout
{
	/// <summary>The space between two icons, and between an icon and its goblin's tile.</summary>
	public const int Gap = 1;

	/// <summary>
	/// The squares for the <paramref name="count"/> icons of the goblins on the tile <paramref name="cell"/>, inside a map of
	/// <paramref name="map"/> pixels: one row, over the tile. An icon sitting on another goblin reads as that goblin's, so the row goes above,
	/// else below, right or left, at the first of those clear of every tile in <paramref name="goblinCells"/> and every icon already
	/// <paramref name="placed"/>. With none clear it tries the same four farther out, one icon's pitch at a time, so the nearest clear spot wins.
	/// Only with none of those inside the map does it cover a goblin rather than another icon, stepping out above and then below.
	/// </summary>
	public static Rect2[] Place(Rect2 cell, int count, Vector2 map, IReadOnlyList<Rect2> placed, IReadOnlyList<Rect2> goblinCells)
	{
		const int size = EventIcons.Size;
		var width = count * (size + Gap) - Gap;
		// Whole pixels, so the symbols draw crisp.
		var left = (float)Math.Floor(Math.Clamp(cell.GetCenter().X - width / 2f, 0, Math.Max(0, map.X - width)));
		var middle = (float)Math.Floor(cell.GetCenter().Y - size / 2f);
		var (above, below) = (cell.Position.Y - Gap - size, cell.End.Y + Gap);

		var bounds = new Rect2(Vector2.Zero, map);
		Rect2? spot = null;
		for (var reach = 0; spot is null && reach <= Math.Max(map.X, map.Y); reach += size + Gap)
			foreach (var at in new[] { new Vector2(left, above - reach), new Vector2(left, below + reach), new Vector2(cell.End.X + Gap + reach, middle), new Vector2(cell.Position.X - Gap - width - reach, middle) })
			{
				var candidate = new Rect2(at, width, size);
				if (bounds.Encloses(candidate) && !Hits(candidate, placed) && !Hits(candidate, goblinCells))
				{
					spot = candidate;
					break;
				}
			}

		foreach (var (start, step) in new[] { (above, -(size + Gap)), (below, size + Gap) })
			for (var y = start; spot is null && y >= 0 && y + size <= map.Y; y += step)
			{
				var candidate = new Rect2(left, y, width, size);
				if (!Hits(candidate, placed))
					spot = candidate;
			}

		// Every spot taken needs far more icons than a warren has goblins; overlap rather than leave the map.
		var row = spot ?? new Rect2(left, Math.Clamp(above, 0, map.Y - size), width, size);
		var squares = new Rect2[count];
		for (var i = 0; i < count; i++)
			squares[i] = new Rect2(row.Position.X + i * (size + Gap), row.Position.Y, size, size);
		return squares;
	}

	static bool Hits(Rect2 rect, IReadOnlyList<Rect2> others)
	{
		foreach (var other in others)
			if (rect.Intersects(other))
				return true;
		return false;
	}
}
