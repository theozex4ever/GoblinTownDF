namespace Goblins.Sim;

/// <summary>
/// The numbers of fleeing, kept together for playtest tuning, and the one measure of nearness they use. A distance is the orthogonal steps between
/// two tiles of one level, |dx| + |dy|, walls not counted: the measure of a Hit's reach and of a theft's range. The straight-line distance only breaks
/// ties between steps.
/// </summary>
public static class FleeRules
{
	/// <summary>A Grunt starts fleeing when a Hero still up is this near on its level, or nearer.</summary>
	public const int FleeRadius = 5;
	/// <summary>A fleeing Grunt goes on fleeing while a Hero still up is this near on its level, or nearer.</summary>
	public const int CalmRadius = 8;
	/// <summary>Ticks a Grunt that has got away stands catching its breath, still Fleeing, before it goes back to work. A Hero within <see cref="CalmRadius"/> ends it, and the next breath starts over.</summary>
	public const int BreathTicks = 50;
	/// <summary>The Knight goes after a running Grunt only this near, or when it is Starving and so slow, or when every goblin is running.</summary>
	public const int ChaseRadius = 2;

	/// <summary>The Hero still up on the tile's level that a goblin there is running from: the nearest, then the nearest in a straight line, then the lowest index. -1 when the level has none.</summary>
	public static int NearestHero(SimState s, int tile)
	{
		var best = -1;
		var nearest = (Steps: int.MaxValue, Straight: int.MaxValue);
		for (var h = 0; h < s.HeroCount; h++)
		{
			if (!HeroSystem.IsUp(s, h) || !TryMeasure(s, tile, h, out var distance))
				continue;
			if (distance.CompareTo(nearest) < 0)
				(best, nearest) = (h, distance);
		}
		return best;
	}

	/// <summary>The distance from a tile to the nearest Hero still up on its level, or <see cref="int.MaxValue"/> when the level has none.</summary>
	public static int HeroDistance(SimState s, int tile) => Nearest(s, tile).Steps;

	// The distance to the nearest Hero still up on the tile's level, and the square of the straight-line distance to the nearest (either can be a
	// different Hero). Both int.MaxValue when the level has none.
	internal static (int Steps, int Straight) Nearest(SimState s, int tile)
	{
		var nearest = (Steps: int.MaxValue, Straight: int.MaxValue);
		for (var h = 0; h < s.HeroCount; h++)
			if (HeroSystem.IsUp(s, h) && TryMeasure(s, tile, h, out var distance))
				nearest = (Math.Min(nearest.Steps, distance.Steps), Math.Min(nearest.Straight, distance.Straight));
		return nearest;
	}

	// Both distances from a tile to a Hero, and false for one on another level.
	static bool TryMeasure(SimState s, int tile, int hero, out (int Steps, int Straight) distance)
	{
		var layer = s.Width * s.Height;
		var at = s.HeroTile[hero];
		var dx = at % s.Width - tile % s.Width;
		var dy = at / s.Width % s.Height - tile / s.Width % s.Height;
		distance = (Math.Abs(dx) + Math.Abs(dy), dx * dx + dy * dy);
		return at / layer == tile / layer;
	}
}
