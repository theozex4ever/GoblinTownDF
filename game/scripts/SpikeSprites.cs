using Godot;
using Goblins.Sim;

namespace AThousandGoblinsDeep;

/// <summary>
/// The Spike on the map, the Trap Tool and the colour key: placeholder art drawn from pixel maps. Armed is three bright points, Spent is
/// bent rusty stubs, and a Spike that is only designated is a faint yellow ghost of the armed one, grey while its Job waits.
/// </summary>
internal static class SpikeSprites
{
	public const int Size = 16;

	static readonly Color SteelColor = new(0.86f, 0.90f, 0.95f);
	static readonly Color TipColor = Colors.White;
	static readonly Color RustColor = new(0.52f, 0.20f, 0.12f);
	static readonly Color EdgeColor = new(0.10f, 0.09f, 0.08f);

	// 'W' is a tip, '#' the body; every other pixel is clear. Both are Size square.
	static readonly string[] Points =
	[
		"................",
		"................",
		".......WW.......",
		".......##.......",
		"......####......",
		"..WW..####..WW..",
		"..##..####..##..",
		".####.####.####.",
		".####.####.####.",
		".####.####.####.",
		"################",
		"################",
		"................",
		"................",
		"................",
		"................",
	];

	static readonly string[] Stubs =
	[
		"................",
		"................",
		"................",
		"................",
		"................",
		"................",
		"................",
		".#...........#..",
		".##......##.##..",
		"..##..#..##.##..",
		"################",
		"################",
		"................",
		"................",
		"................",
		"................",
	];

	static Texture2D? _armed, _spent, _marked, _waiting;

	public static Texture2D Armed => _armed ??= Build(Points, SteelColor, TipColor, EdgeColor);
	public static Texture2D Spent => _spent ??= Build(Stubs, RustColor, RustColor, EdgeColor);
	public static Texture2D Marked => _marked ??= Build(Points, new Color(WarrenView.DesignationColor, 0.55f), new Color(WarrenView.DesignationColor, 0.8f), null);
	public static Texture2D Waiting => _waiting ??= Build(Points, new Color(WarrenView.UnreachableColor, 0.6f), new Color(WarrenView.UnreachableColor, 0.85f), null);

	public static Texture2D Of(SpikeState state, bool waiting) => state switch
	{
		SpikeState.Armed => Armed,
		SpikeState.Spent => Spent,
		_ => waiting ? Waiting : Marked,
	};

	/// <summary>A Spike sprite as a HUD Control.</summary>
	public static TextureRect Icon(Texture2D sprite) => new()
	{
		Texture = sprite,
		TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
		StretchMode = TextureRect.StretchModeEnum.KeepCentered,
		MouseFilter = Control.MouseFilterEnum.Ignore,
	};

	// The map's pixels in their colours, ringed in edge where one is given so they stand out on light Floor.
	static Texture2D Build(string[] map, Color body, Color tip, Color? edge)
	{
		using var image = Image.CreateEmpty(Size, Size, false, Image.Format.Rgba8);
		bool Inked(int x, int y) => x >= 0 && y >= 0 && x < Size && y < Size && map[y][x] != '.';
		for (var y = 0; y < Size; y++)
		for (var x = 0; x < Size; x++)
		{
			if (Inked(x, y))
				image.SetPixel(x, y, map[y][x] == 'W' ? tip : body);
			else if (edge is { } rim && (Inked(x - 1, y) || Inked(x + 1, y) || Inked(x, y - 1) || Inked(x, y + 1)))
				image.SetPixel(x, y, rim);
		}
		return ImageTexture.CreateFromImage(image);
	}
}
