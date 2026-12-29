using Godot;

namespace AThousandGoblinsDeep;

/// <summary>The action a Selection applies. It stays picked until Escape, or its own key or button, puts it away.</summary>
public enum Tool
{
	None,
	Dig,
	DigStairs,
	Pile,
	GrubPit,
	FungusFarm,
	Brewery,
	Heap,
	Trap,
	Guard,
}

/// <summary>How each Tool presents itself: its name, its key, its colour on the map, and what it says about itself.</summary>
public static class ToolInfo
{
	public static readonly Tool[] DigTools = [Tool.Dig, Tool.DigStairs];
	public static readonly Tool[] RoomTools = [Tool.Pile, Tool.GrubPit, Tool.FungusFarm, Tool.Brewery, Tool.Heap];
	public static readonly Tool[] TrapTools = [Tool.Trap, Tool.Guard];

	public static string Label(Tool tool) => tool switch
	{
		Tool.Dig => "Dig",
		Tool.DigStairs => "Stairs",
		Tool.Pile => "Pile",
		Tool.GrubPit => "Grub Pit",
		Tool.FungusFarm => "Fungus Farm",
		Tool.Brewery => "Brewery",
		Tool.Heap => "Heap",
		Tool.Trap => "Trap",
		Tool.Guard => "Guard",
		_ => "",
	};

	public static Key KeyOf(Tool tool) => tool switch
	{
		Tool.Dig => Key.D,
		Tool.DigStairs => Key.S,
		Tool.Pile => Key.P,
		Tool.GrubPit => Key.G,
		Tool.FungusFarm => Key.F,
		Tool.Brewery => Key.B,
		Tool.Heap => Key.H,
		Tool.Trap => Key.T,
		Tool.Guard => Key.U,
		_ => Key.None,
	};

	/// <summary>The HUD art in the Tool's slot, or null for a Tool that wears its map art instead: a Room's, or the Spike's.</summary>
	public static string? IconName(Tool tool) => tool switch
	{
		Tool.Dig => "icon-pickaxe",
		Tool.DigStairs => "icon-stairs",
		_ => null,
	};

	/// <summary>The colour the Tool leaves on the map: the Designation outline (a Spike's too), the Stairs, or the Room's tint over Floor.</summary>
	public static Color Swatch(Tool tool) => tool switch
	{
		Tool.Guard => WarrenView.GuardColor,
		Tool.Dig or Tool.Trap => WarrenView.DesignationColor,
		Tool.DigStairs => WarrenView.StairsColor,
		Tool.Pile => OverFloor(WarrenView.PileTint),
		Tool.GrubPit => OverFloor(WarrenView.GrubPitTint),
		Tool.FungusFarm => OverFloor(WarrenView.FungusFarmTint),
		Tool.Brewery => OverFloor(WarrenView.BreweryTint),
		Tool.Heap => OverFloor(WarrenView.SleepingHeapTint),
		_ => Colors.Transparent,
	};

	static Color OverFloor(Color tint) => WarrenView.FloorColor.Lerp(new Color(tint.R, tint.G, tint.B), tint.A);

	public static string Tooltip(Tool tool) => tool switch
	{
		Tool.Dig => "Digs out whatever is in the way. The ground is not consulted.",
		Tool.DigStairs => "Digs a hole with ambitions. Stairs join this level to the one below.",
		Tool.Pile => "Heaps things in a pile. Thirty of each thing to a tile, counted very carefully.",
		Tool.GrubPit => "Sets a pit aside for Grub, which needs minding.",
		Tool.FungusFarm => "Plants a Fungus Farm, but only down the stairs, since Fungus will not grow where anyone can see it.",
		Tool.Brewery => "Sets up a Brewery, where a goblin stands over the Fungus until it gives in and becomes Grog.",
		Tool.Heap => "Lays out a heap to sleep on, which is a bed with the pretensions removed.",
		Tool.Guard => "Marks a Guard Post. A Brute inspects it for suspicious activity, sometimes its own.",
		Tool.Trap => "Marks the floor for a Spike, which a goblin builds out of one Stone and great confidence.",
		_ => "",
	};

	/// <summary>How to use the picked Tool, in two lines of the note over the belt; with none picked, how to begin.</summary>
	public static string Hint(Tool tool) => tool switch
	{
		Tool.Dig => "Drag it out over solid ground. Right-drag unsays it, and nobody mentions it again.",
		Tool.DigStairs => "Drag out stairs to the level below, where the good stuff is. Right-drag unsays them.",
		Tool.Pile => "Drag it out on dug floor. Loose things are hauled here and counted. Right-drag removes it.",
		Tool.GrubPit => "Drag it out on floor. The Grub does the rest, noisily. Right-drag removes it.",
		Tool.FungusFarm => "Drag it out on floor below the Surface. Fungus grows there, sulkily. Right-drag removes it.",
		Tool.Brewery => "Drag it out on floor. Fungus goes in, Grog comes out, nobody asks. Right-drag removes it.",
		Tool.Heap => "Drag it out on floor. Goblins sleep twice as fast on it, with pride. Right-drag removes it.",
		Tool.Guard => "Drag on walkable ground for one Brute per post. Right-drag removes posts. Reassignment takes 10 seconds or waits for peace.",
		Tool.Trap => "Drag Spikes out on floor: one Stone each, off a Pile. A tile that won't take one says why. Right-drag removes them.",
		_ => "Pick a Tool below, then drag a box on the map. Right-drag unsays a dig, Tool or no Tool.",
	};
}
