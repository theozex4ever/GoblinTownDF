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
	/// <paramref name="map"/> pixels: one row. There are no names or tails, so the row stays on or beside its own tile, or it reads as another
	/// goblin's: above, else below, right or left, else at a corner (above right, above left, below right, below left), at the first of those
	/// inside the map and clear of every tile in <paramref name="goblinCells"/> and every icon already <paramref name="placed"/>. With none
	/// clear the row lies on the top of its own tile, over other icons rather than onto another goblin. A row wider than the tile is centred on
	/// it there, held inside the map, and laps over its sides.
	/// </summary>
	public static Rect2[] Place(Rect2 cell, int count, Vector2 map, IReadOnlyList<Rect2> placed, IReadOnlyList<Rect2> goblinCells)
	{
		const int size = EventIcons.Size;
		var width = count * (size + Gap) - Gap;
		// Whole pixels, so the symbols draw crisp.
		var left = (float)Math.Floor(Math.Clamp(cell.GetCenter().X - width / 2f, 0, Math.Max(0, map.X - width)));
		var middle = (float)Math.Floor(cell.GetCenter().Y - size / 2f);
		var (above, below) = (cell.Position.Y - Gap - size, cell.End.Y + Gap);
		var (rightOf, leftOf) = (cell.End.X + Gap, cell.Position.X - Gap - width);

		var bounds = new Rect2(Vector2.Zero, map);
		var row = new Rect2(left, cell.Position.Y + Gap, width, size);
		foreach (var at in new Vector2[] { new(left, above), new(left, below), new(rightOf, middle), new(leftOf, middle), new(rightOf, above), new(leftOf, above), new(rightOf, below), new(leftOf, below) })
		{
			var candidate = new Rect2(at, width, size);
			if (bounds.Encloses(candidate) && !Hits(candidate, placed) && !Hits(candidate, goblinCells))
			{
				row = candidate;
				break;
			}
		}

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
