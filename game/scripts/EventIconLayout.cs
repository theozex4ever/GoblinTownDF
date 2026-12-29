using System;
using System.Collections.Generic;
using Godot;

namespace AThousandGoblinsDeep;

/// <summary>Where Event icons go on the map. Pure geometry; nothing here draws.</summary>
public static class EventIconLayout
{
	/// <summary>The space between two icons, and between an icon and its goblin's tile.</summary>
	public const int Gap = 1;

	/// <summary>How much nearer its owners' tile than any other goblin's body an icon beside the tile has to be: the eye cannot separate a near tie.</summary>
	public const int OwnerMargin = 3;

	/// <summary>
	/// The squares for the <paramref name="count"/> icons of the goblins on the tile <paramref name="cell"/>, inside a map of
	/// <paramref name="map"/> pixels: one row. There are no names or tails, so the row's position alone says whose it is. It goes beside its own
	/// tile: above, else below, right or left, else at a corner (above right, above left, below right, below left), at the first of those inside
	/// the map, clear of every icon already <paramref name="placed"/>, neither over nor within <see cref="Gap"/> of the body of any goblin on
	/// another tile, and with every icon in it at least <see cref="OwnerMargin"/> nearer <paramref name="cell"/> than any such body, as the
	/// rectangles are apart, so that no icon, at the far end of a row or beside a neighbour, reads as someone else's.
	/// <paramref name="bodies"/> are where goblins are drawn, each centred on its tile and, for a Brute, reaching past it. With no such position the row lies in the middle of its own tile, over other icons rather than onto another
	/// goblin; a row wider than the tile closes up to the tile's width, its icons lapping over each other.
	/// </summary>
	public static Rect2[] Place(Rect2 cell, int count, Vector2 map, IReadOnlyList<Rect2> placed, IReadOnlyList<Rect2> bodies, bool findSpace = false)
	{
		const int size = EventIcons.Size;
		var width = count * (size + Gap) - Gap;
		// Whole pixels, so the symbols draw crisp.
		var left = (float)Math.Floor(Math.Clamp(cell.GetCenter().X - width / 2f, 0, Math.Max(0, map.X - width)));
		var middle = (float)Math.Floor(cell.GetCenter().Y - size / 2f);
		var (above, below) = (cell.Position.Y - Gap - size, cell.End.Y + Gap);
		var (rightOf, leftOf) = (cell.End.X + Gap, cell.Position.X - Gap - width);

		var others = new List<Rect2>();
		foreach (var body in bodies)
			if (body.GetCenter() != cell.GetCenter())
				others.Add(body);

		var bounds = new Rect2(Vector2.Zero, map);
		Rect2? beside = null;
		foreach (var at in new Vector2[] { new(left, above), new(left, below), new(rightOf, middle), new(leftOf, middle), new(rightOf, above), new(leftOf, above), new(rightOf, below), new(leftOf, below) })
		{
			var candidate = new Rect2(at, width, size);
			// Grown one past the Gap, because Intersects does not count touching edges.
			if (bounds.Encloses(candidate) && !Hits(candidate, placed) && !Hits(candidate.Grow(Gap + 1), others) && EachStaysByItsTile(candidate, count, cell, others))
			{
				beside = candidate;
				break;
			}
		}

		// Crowded Heroes need distinct Event icons even when their figures share a tile.
		if (beside is null && findSpace)
		{
			var stride = size + Gap;
			for (var ring = 1; ring <= 4 && beside is null; ring++)
			for (var y = -ring; y <= ring && beside is null; y++)
			for (var x = -ring; x <= ring; x++)
			{
				if (Math.Max(Math.Abs(x), Math.Abs(y)) != ring)
					continue;
				var candidate = new Rect2(left + x * stride, middle + y * stride, width, size);
				if (bounds.Encloses(candidate) && !Hits(candidate, placed) && !Hits(candidate.Grow(Gap), bodies) && !candidate.Intersects(cell))
				{
					beside = candidate;
					break;
				}
			}
		}

		// From one icon to the next along the row.
		float start, step;
		if (beside is { } row)
			(start, step) = (row.Position.X, size + Gap);
		else if (width <= cell.Size.X)
			(start, step) = (left, size + Gap);
		else
			(start, step) = (cell.Position.X, (cell.Size.X - size) / (count - 1));

		var squares = new Rect2[count];
		for (var i = 0; i < count; i++)
			squares[i] = new Rect2((float)Math.Floor(start + i * step), beside?.Position.Y ?? middle, size, size);
		return squares;
	}

	// Whether every icon of the row lying in <paramref name="row"/> is nearer <paramref name="cell"/> than any of <paramref name="others"/>, by at
	// least the OwnerMargin.
	static bool EachStaysByItsTile(Rect2 row, int count, Rect2 cell, IReadOnlyList<Rect2> others)
	{
		for (var i = 0; i < count; i++)
		{
			var icon = new Rect2(row.Position.X + i * (EventIcons.Size + Gap), row.Position.Y, EventIcons.Size, EventIcons.Size);
			var clear = MathF.Sqrt(DistanceSquared(icon, cell)) + OwnerMargin;
			foreach (var other in others)
				if (DistanceSquared(icon, other) < clear * clear)
					return false;
		}
		return true;
	}

	// The square of the shortest distance between two rectangles: 0 where they touch or overlap.
	static float DistanceSquared(Rect2 a, Rect2 b)
	{
		var across = Math.Max(0, Math.Max(b.Position.X - a.End.X, a.Position.X - b.End.X));
		var down = Math.Max(0, Math.Max(b.Position.Y - a.End.Y, a.Position.Y - b.End.Y));
		return across * across + down * down;
	}

	static bool Hits(Rect2 rect, IReadOnlyList<Rect2> others)
	{
		foreach (var other in others)
			if (rect.Intersects(other))
				return true;
		return false;
	}
}
