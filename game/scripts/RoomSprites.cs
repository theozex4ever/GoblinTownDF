using System;
using Godot;
using Goblins.Sim;

namespace AThousandGoblinsDeep;

/// <summary>A Room's art on the map: its wrapping ground atlas, its quarter-tile border sheet and its row of props.</summary>
internal sealed record RoomArt(Texture2D Ground, Texture2D Edges, Texture2D Props);

/// <summary>Shared artwork for painted Rooms: what the map draws them from, and each one's Tool icon. All of it is visual only and does not occupy or block tiles.</summary>
internal static class RoomSprites
{
	static readonly Texture2D?[] Icons = new Texture2D?[(int)RoomKind.Brewery + 1];
	static readonly RoomArt?[] Maps = new RoomArt?[(int)RoomKind.Brewery + 1];
	static RoomArt? _waitingBrewery;

	public static string FileName(RoomKind room) => room switch
	{
		RoomKind.Pile => "pile",
		RoomKind.GrubPit => "grub-pit",
		RoomKind.SleepingHeap => "sleeping-heap",
		RoomKind.FungusFarm => "fungus-farm",
		RoomKind.Brewery => "brewery",
		_ => throw new ArgumentOutOfRangeException(nameof(room), room, "No sprite for this Room."),
	};

	/// <summary>The Room's 36 px Tool icon.</summary>
	public static Texture2D Get(RoomKind room) => Icons[(int)room] ??= Load(FileName(room));

	/// <summary>What the map draws the Room from. A waiting Brewery takes a grey copy.</summary>
	public static RoomArt Art(RoomKind room, bool waiting = false)
	{
		var file = FileName(room);
		var normal = Maps[(int)room] ??= new RoomArt(Load($"{file}-fill"), Load($"{file}-edge"), Load($"{file}-props"));
		if (!waiting || room != RoomKind.Brewery)
			return normal;
		return _waitingBrewery ??= new RoomArt(Grey(normal.Ground), Grey(normal.Edges), Grey(normal.Props));
	}

	static Texture2D Load(string name) => GD.Load<Texture2D>($"res://art/rooms/{name}.png");

	static Texture2D Grey(Texture2D texture)
	{
		using var image = texture.GetImage();
		image.Decompress();
		image.AdjustBcs(0.8f, 1, 0);
		return ImageTexture.CreateFromImage(image);
	}

	public static RoomKind ForTool(Tool tool) => tool switch
	{
		Tool.Pile => RoomKind.Pile,
		Tool.GrubPit => RoomKind.GrubPit,
		Tool.FungusFarm => RoomKind.FungusFarm,
		Tool.Brewery => RoomKind.Brewery,
		Tool.Heap => RoomKind.SleepingHeap,
		_ => RoomKind.None,
	};
}
