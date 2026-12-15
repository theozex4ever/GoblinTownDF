using Godot;
using Goblins.Sim;

namespace AThousandGoblinsDeep;

/// <summary>
/// Terrain: seamless atlases, Solid tiles joined by quarter-tile edges, and the shadow a Solid casts on the Floor beside it. Art is drawn at
/// <see cref="ArtScale"/> times the tile, so 2× zoom shows it pixel for pixel. Every choice here comes from coordinates, never the sim's RNG.
/// </summary>
public partial class WarrenView
{
	/// <summary>Art pixels per map pixel: a 36 px tile drawn in an 18 px cell.</summary>
	public const int ArtScale = 2;
	const int ArtTile = CellSize * ArtScale;
	// Each terrain atlas is this many tiles square and wraps, so neighbouring cells show neighbouring atlas tiles and every seam matches.
	const int AtlasTiles = 8;
	const int EdgeVariants = 2;

	Texture2D _stairs = null!;
	Texture2D _dirtEdges = null!;
	Texture2D _stoneEdges = null!;
	Texture2D _shadows = null!;

	void LoadTerrain()
	{
		_surface = GD.Load<Texture2D>("res://art/terrain/surface.png");
		_dirtFloor = GD.Load<Texture2D>("res://art/terrain/dirt-floor.png");
		_dirtSolid = GD.Load<Texture2D>("res://art/terrain/dirt-solid.png");
		_stoneFloor = GD.Load<Texture2D>("res://art/terrain/stone-floor.png");
		_stoneSolid = GD.Load<Texture2D>("res://art/terrain/stone-solid.png");
		_dirtEdges = GD.Load<Texture2D>("res://art/terrain/dirt-solid-edges.png");
		_stoneEdges = GD.Load<Texture2D>("res://art/terrain/stone-solid-edges.png");
		_shadows = GD.Load<Texture2D>("res://art/terrain/solid-shadows.png");
		_stairs = GD.Load<Texture2D>("res://art/terrain/stairs.png");
	}

	/// <summary>The filter that keeps the art crisp at a zoom: a clean half-size at 1×, whole pixels from 2× up.</summary>
	public static TextureFilterEnum FilterFor(float zoom) => zoom < ArtScale ? TextureFilterEnum.Linear : TextureFilterEnum.Nearest;

	// Each level starts the atlas pattern somewhere else, so a level and the one below never look alike.
	public static Rect2 AtlasRegion(int x, int y, int z) =>
		new((x + z) % AtlasTiles * ArtTile, (y + 2 * z) % AtlasTiles * ArtTile, ArtTile, ArtTile);

	static int Scatter(int x, int y, int z) => ((x * 73856093) ^ (y * 19349663) ^ (z * 83492791)) & 0x7FFFFFFF;

	// Past the map's edge is rock: walls run on into it and nothing there casts a shadow inward or opens a face.
	bool SolidAt(SimState s, int x, int y) =>
		x < 0 || y < 0 || x >= s.Width || y >= s.Height || s.KindAt(s.TileIndex(x, y, ViewZ)) == TileKind.Solid;

	void DrawTerrain(SimState s, int tile, int x, int y, TileKind kind, Rect2 rect)
	{
		var stone = s.MaterialAt(tile) == Goblins.Sim.Material.Stone;
		var texture = kind == TileKind.Solid ? (stone ? _stoneSolid : _dirtSolid)
			: stone ? _stoneFloor : ViewZ == 0 ? _surface : _dirtFloor;
		DrawTextureRectRegion(texture, rect, AtlasRegion(x, y, ViewZ));
		if (kind == TileKind.Solid)
			DrawSolidEdges(s, x, y, rect, stone ? _stoneEdges : _dirtEdges);
		else
			DrawSolidShadows(s, x, y, rect);
		if (kind == TileKind.Stairs)
			DrawTextureRect(_stairs, rect, tile: false);
	}

	/// <summary>
	/// Which edge piece a quarter of a Solid tile takes, from its two neighbours on that corner's sides and the one across it: -1 for none
	/// (all three Solid), 0 a side lip, 1 the top lip or the wall face, 2 an outer corner, 3 an inner corner.
	/// </summary>
	public static int EdgePiece(bool across, bool along, bool diagonal) =>
		across && along ? (diagonal ? -1 : 3) : !across && along ? 0 : across ? 1 : 2;

	// Each quarter picks its piece from the edge sheet, where the four pieces sit in a row, each holding all four of its quarters.
	void DrawSolidEdges(SimState s, int x, int y, Rect2 rect, Texture2D sheet)
	{
		var variant = Scatter(x, y, ViewZ) % EdgeVariants;
		const int half = CellSize / 2;
		const int artHalf = ArtTile / 2;
		for (var qy = 0; qy < 2; qy++)
		for (var qx = 0; qx < 2; qx++)
		{
			var dx = qx == 0 ? -1 : 1;
			var dy = qy == 0 ? -1 : 1;
			var piece = EdgePiece(SolidAt(s, x + dx, y), SolidAt(s, x, y + dy), SolidAt(s, x + dx, y + dy));
			if (piece < 0)
				continue;
			var source = new Rect2(piece * ArtTile + qx * artHalf, variant * ArtTile + qy * artHalf, artHalf, artHalf);
			DrawTextureRectRegion(sheet, new Rect2(rect.Position + new Vector2(qx * half, qy * half), half, half), source);
		}
	}

	// A wall casts its shadow down and to the right, the light coming from the top left.
	void DrawSolidShadows(SimState s, int x, int y, Rect2 rect)
	{
		var north = SolidAt(s, x, y - 1);
		var west = SolidAt(s, x - 1, y);
		if (north)
			DrawTextureRectRegion(_shadows, rect, new Rect2(0, 0, ArtTile, ArtTile));
		if (west)
			DrawTextureRectRegion(_shadows, rect, new Rect2(ArtTile, 0, ArtTile, ArtTile));
		if (!north && !west && SolidAt(s, x - 1, y - 1))
			DrawTextureRectRegion(_shadows, rect, new Rect2(2 * ArtTile, 0, ArtTile, ArtTile));
	}
}
