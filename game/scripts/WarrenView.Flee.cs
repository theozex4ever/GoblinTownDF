using Godot;
using Goblins.Sim;

namespace AThousandGoblinsDeep;

/// <summary>The marks of a Grunt running from a Hero: a ring, and one "!" while it is Fleeing or two while it is Cornered. Reads sim state; never writes it.</summary>
public partial class WarrenView
{
	/// <summary>The ring and the "!" of a fleeing goblin: a pale ice, clear of the other rings.</summary>
	public static readonly Color FleeColor = new(0.60f, 0.96f, 1.00f);
	/// <summary>The ring and the "!!" of a cornered goblin: a hot pink.</summary>
	public static readonly Color CorneredColor = new(1.00f, 0.32f, 0.64f);

	/// <summary>The ring round a goblin that is Fleeing or Cornered, or null for any other Task.</summary>
	public static Color? FleeRingColor(GoblinTask task) => task switch
	{
		GoblinTask.Fleeing => FleeColor,
		GoblinTask.Cornered => CorneredColor,
		_ => null,
	};

	/// <summary>The upright stroke of "!" number <paramref name="index"/> (0 or 1) on a goblin's <paramref name="marker"/>.</summary>
	public static Rect2 FleeMarkRect(Rect2 marker, int index) => new(marker.Position.X - 2 + index * 3, marker.Position.Y - 1, 2, 4);

	// Each stroke and its dot, on a dark backing so they read over any floor and over the ring.
	void DrawFleeMarks(GoblinTask task, Rect2 marker)
	{
		if (FleeRingColor(task) is not { } color)
			return;
		var marks = task == GoblinTask.Cornered ? 2 : 1;
		for (var i = 0; i < marks; i++)
			DrawRect(new Rect2(FleeMarkRect(marker, i).Position, new Vector2(2, 7)).Grow(1), HeroInkColor);
		for (var i = 0; i < marks; i++)
		{
			var stroke = FleeMarkRect(marker, i);
			DrawRect(stroke, color);
			DrawRect(new Rect2(stroke.Position.X, stroke.End.Y + 1, 2, 2), color);
		}
	}
}
