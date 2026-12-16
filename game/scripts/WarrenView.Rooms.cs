using System;
using Godot;
using Goblins.Sim;

namespace AThousandGoblinsDeep;

/// <summary>
/// Rooms on the map, each connected patch of one kind drawn as one defined area: ground from a wrapping atlas, a border in quarter tiles
/// wherever the neighbouring tile is not the same Room (the terrain's <see cref="EdgePiece"/> rule), and a few props. Every choice comes
/// from coordinates, never the sim's RNG. The layout of the viewed level is kept, and worked out again only when its Rooms change.
/// Reads sim state; never writes it.
/// </summary>
public partial class WarrenView
{
	// A Room's ground atlas is this many tiles square and wraps.
	const int RoomAtlasTiles = 4;

	// The Rooms of the viewed level as last laid out, its four edge pieces per tile and the prop on each tile (-1 for none).
	RoomKind[] _rooms = [];
	sbyte[] _roomPieces = [];
	sbyte[] _roomProps = [];
	int _roomsZ = -1;
	// A Room border sheet holds each piece in this many shapes, one to a row.
	const int RoomEdgeVariants = 2;

	/// <summary>The part of a Room's ground atlas the tile (x, y) on level z shows.</summary>
	public static Rect2 RoomAtlasRegion(int x, int y, int z) =>
		new((x + z) % RoomAtlasTiles * ArtTile, (y + 2 * z) % RoomAtlasTiles * ArtTile, ArtTile, ArtTile);

	/// <summary>How far in from a bordered side a Room's ground starts, in art pixels. Past it the terrain shows round the border.</summary>
	public static int RoomInset(RoomKind room) => room is RoomKind.Pile or RoomKind.Brewery ? 4 : 6;

	/// <summary>How many props a Room's sheet holds, one to a tile's width: a redrawn sheet may hold more or fewer.</summary>
	public static int RoomPropCount(RoomKind room) => RoomSprites.Art(room).Props.GetWidth() / ArtTile;

	/// <summary>Which of the two shapes of its Room's border the tile (x, y) on level z takes.</summary>
	public static int RoomEdgeVariant(int x, int y, int z) => (int)(RoomHash(x, y, z) % RoomEdgeVariants);

	/// <summary>
	/// The edge piece the quarter (quarterX, quarterY) of the tile (x, y) takes in <paramref name="level"/>, one level's Rooms row by row:
	/// -1 where its three neighbours on that corner are the same Room, else the piece <see cref="EdgePiece"/> names. Past the map is no Room.
	/// </summary>
	public static int RoomPiece(RoomKind[] level, int width, int x, int y, int quarterX, int quarterY)
	{
		var room = level[y * width + x];
		var dx = quarterX == 0 ? -1 : 1;
		var dy = quarterY == 0 ? -1 : 1;
		bool Same(int nx, int ny) => nx >= 0 && ny >= 0 && nx < width && ny < level.Length / width && level[ny * width + nx] == room;
		return EdgePiece(Same(x + dx, y), Same(x, y + dy), Same(x + dx, y + dy));
	}

	/// <summary>
	/// The ground a quarter shows with edge piece <paramref name="piece"/>, in art pixels from the quarter's top left: the whole quarter,
	/// pulled in from each bordered side, or for an inner corner the quarter less a notch, which takes two rectangles.
	/// </summary>
	public static (Rect2 First, Rect2? Second) RoomGround(int piece, int quarterX, int quarterY, int inset)
	{
		const int half = ArtTile / 2;
		var x = piece is 0 or 2 && quarterX == 0 ? inset : 0;
		var y = piece is 1 or 2 && quarterY == 0 ? inset : 0;
		if (piece != 3)
			return (new Rect2(x, y, half - (piece is 0 or 2 ? inset : 0), half - (piece is 1 or 2 ? inset : 0)), null);
		var beside = new Rect2(quarterX == 0 ? inset : 0, quarterY == 0 ? 0 : half - inset, half - inset, inset);
		return (new Rect2(0, quarterY == 0 ? inset : 0, half, half - inset), beside);
	}

	/// <summary>
	/// The prop on each tile of <paramref name="level"/> (one level's Rooms row by row, level <paramref name="z"/>), or -1. Each connected
	/// area of one Room has at least one. A Pile gets exactly one, so its stock is what shows. Every other Room puts one on each tile that
	/// outranks its neighbours in the area by a hash of its coordinates, so no two side by side both hold one, and painting another tile
	/// changes only what is next to it. A Sleeping Heap counts the four tiles beside it, the rest the eight around it. A Brewery's first tile
	/// by that rank takes the vat.
	/// </summary>
	public static sbyte[] PlanRoomProps(RoomKind[] level, int width, int z)
	{
		var height = level.Length / width;
		var props = new sbyte[level.Length];
		Array.Fill(props, (sbyte)-1);
		var area = new int[level.Length];
		var queue = new int[level.Length];
		var areas = 0;

		bool Outranks(int a, int b)
		{
			var (ra, rb) = (RoomHash(a % width, a / width, z), RoomHash(b % width, b / width, z));
			return ra < rb || (ra == rb && a < b);
		}

		for (var start = 0; start < level.Length; start++)
		{
			var room = level[start];
			if (room == RoomKind.None || area[start] != 0)
				continue;

			// Flood the area from its first tile, keeping the tile that outranks the rest.
			area[start] = ++areas;
			queue[0] = start;
			var (count, first) = (1, start);
			for (var next = 0; next < count; next++)
			{
				var tile = queue[next];
				if (Outranks(tile, first))
					first = tile;
				var (x, y) = (tile % width, tile / width);
				foreach (var (nx, ny) in new[] { (x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1) })
				{
					if (nx < 0 || ny < 0 || nx >= width || ny >= height || level[ny * width + nx] != room || area[ny * width + nx] != 0)
						continue;
					area[ny * width + nx] = areas;
					queue[count++] = ny * width + nx;
				}
			}

			for (var i = 0; i < count; i++)
			{
				var tile = queue[i];
				if (room == RoomKind.Pile ? tile != first : !LeadsItsNeighbours(tile, room))
					continue;
				var roll = (int)((RoomHash(tile % width, tile / width, z) >> 8) % 1024);
				var frames = RoomPropCount(room);
				// A Brewery keeps frame 0, the vat, for its first tile and shares out the rest.
				props[tile] = (sbyte)(room != RoomKind.Brewery ? roll % frames
					: tile == first || frames == 1 ? 0 : 1 + roll % (frames - 1));
			}
		}
		return props;

		bool LeadsItsNeighbours(int tile, RoomKind room)
		{
			var (x, y) = (tile % width, tile / width);
			for (var dy = -1; dy <= 1; dy++)
			for (var dx = -1; dx <= 1; dx++)
			{
				var (nx, ny) = (x + dx, y + dy);
				if ((dx == 0 && dy == 0) || (room == RoomKind.SleepingHeap && dx != 0 && dy != 0) || nx < 0 || ny < 0 || nx >= width || ny >= height)
					continue;
				var other = ny * width + nx;
				if (area[other] == area[tile] && Outranks(other, tile))
					return false;
			}
			return true;
		}
	}

	// A mixed hash of a tile's coordinates: neighbours share nothing.
	static uint RoomHash(int x, int y, int z)
	{
		unchecked
		{
			var h = (uint)x * 374761393u + (uint)y * 668265263u + (uint)z * 2246822519u;
			h = (h ^ (h >> 13)) * 1274126177u;
			return h ^ (h >> 16);
		}
	}

	// Run once a frame before the tiles: compares the level's Rooms with those last laid out, and lays them out again only on a change.
	void RefreshRooms(SimState s)
	{
		var count = s.Width * s.Height;
		var changed = _roomsZ != ViewZ || _rooms.Length != count;
		if (_rooms.Length != count)
		{
			_rooms = new RoomKind[count];
			_roomPieces = new sbyte[4 * count];
		}
		var first = s.TileIndex(0, 0, ViewZ);
		for (var i = 0; i < count; i++)
		{
			var room = s.RoomAt(first + i);
			if (_rooms[i] == room)
				continue;
			_rooms[i] = room;
			changed = true;
		}
		if (!changed)
			return;
		_roomsZ = ViewZ;
		_roomProps = PlanRoomProps(_rooms, s.Width, ViewZ);
		for (var i = 0; i < count; i++)
		for (var q = 0; q < 4; q++)
			_roomPieces[4 * i + q] = (sbyte)(_rooms[i] == RoomKind.None ? -1 : RoomPiece(_rooms, s.Width, i % s.Width, i / s.Width, q % 2, q / 2));
	}

	// The Room on a tile: its ground, its border, the shadow a wall casts across them and its prop. A waiting Brewery tile is all grey.
	void DrawRoom(SimState s, int tile, int x, int y, Rect2 rect)
	{
		var i = y * s.Width + x;
		var room = _rooms[i];
		if (room == RoomKind.None)
			return;

		var art = RoomSprites.Art(room, waiting: room == RoomKind.Brewery && BrewSystem.IsWaiting(s, tile));
		const int half = CellSize / 2;
		const int artHalf = ArtTile / 2;
		var region = RoomAtlasRegion(x, y, ViewZ);
		var inset = RoomInset(room);
		for (var q = 0; q < 4; q++)
		{
			var (qx, qy) = (q % 2, q / 2);
			var (first, second) = RoomGround(_roomPieces[4 * i + q], qx, qy, inset);
			var at = rect.Position + new Vector2(qx * half, qy * half);
			var from = region.Position + new Vector2(qx * artHalf, qy * artHalf);
			DrawTextureRectRegion(art.Ground, new Rect2(at + first.Position / ArtScale, first.Size / ArtScale), new Rect2(from + first.Position, first.Size));
			if (second is { } rest)
				DrawTextureRectRegion(art.Ground, new Rect2(at + rest.Position / ArtScale, rest.Size / ArtScale), new Rect2(from + rest.Position, rest.Size));
		}

		var variant = RoomEdgeVariant(x, y, ViewZ);
		for (var q = 0; q < 4; q++)
		{
			var piece = _roomPieces[4 * i + q];
			if (piece < 0)
				continue;
			var (qx, qy) = (q % 2, q / 2);
			var source = new Rect2(piece * ArtTile + qx * artHalf, variant * ArtTile + qy * artHalf, artHalf, artHalf);
			DrawTextureRectRegion(art.Edges, new Rect2(rect.Position + new Vector2(qx * half, qy * half), half, half), source);
		}

		// The Room covers the shadow the terrain drew, so a wall's shadow is cast again across its ground and its border.
		DrawSolidShadows(s, x, y, rect);

		// A Pile's crate or sign makes way for stock: what is stored is what the player should see.
		var prop = _roomProps[i];
		if (prop >= 0 && !(room == RoomKind.Pile && HoldsAnything(s, tile)))
			DrawTextureRectRegion(art.Props, rect, new Rect2(prop * ArtTile, 0, ArtTile, ArtTile));
	}

	static bool HoldsAnything(SimState s, int tile)
	{
		for (var material = Goblins.Sim.Material.Dirt; (int)material <= SimState.CountedMaterials; material++)
			if (s.ItemCount(tile, material) > 0)
				return true;
		return false;
	}
}
