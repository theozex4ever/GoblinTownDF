using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Goblins.Sim;

namespace AThousandGoblinsDeep;

/// <summary>
/// The country round the map: on the Surface an old, dark wood with rock outcrops and mist, underground the unbroken earth or stone, both
/// falling away quickly into the dark.
/// It is scenery and nothing else: it draws outside the map only, the sim never hears of it, and what grows where comes from coordinates.
/// Drawn when the viewed level changes, not every frame.
/// </summary>
public partial class MapSurround : Node2D
{
	/// <summary>One thing standing in the surround: its art, and the rectangle of map pixels its art fills.</summary>
	public readonly record struct Prop(string Art, Rect2 Rect);

	/// <summary>How far past each side of the map the surround runs, in map pixels: more than the widest window shows.</summary>
	public const int ReachX = 432, ReachY = 252;
	/// <summary>How far a tall thing may reach over the map's edge. The surround is drawn beneath the map, so even this never covers a tile.</summary>
	public const int Overlap = 0;
	/// <summary>How far past the map's edge a zoomed view can be panned, in map pixels, to look at the woods.</summary>
	public const int PanMargin = 2 * WarrenView.CellSize;

	const int Cell = WarrenView.CellSize;
	static readonly Color EdgeColor = new(0.04f, 0.031f, 0.027f, 0.95f);
	static readonly Color EdgeShade = new(0.04f, 0.031f, 0.027f, 0.45f);
	// The view outside the zoomed map's window, dimmed so that it reads as a frame and not as more of what the window shows.
	static readonly Color BackdropDim = new(0.88f, 0.88f, 0.9f);

	static readonly Dictionary<string, Art> Arts = new();
	static Texture2D? _sheet;
	// Held for good, as the sheet is: a canvas command keeps only a texture's id.
	static readonly Dictionary<string, Texture2D> Grounds = new();
	static readonly Dictionary<(Vector2I, bool), Texture2D> Darks = new();
	static List<Prop>? _forest, _rocks;
	static Vector2I _forestFor, _rocksFor;

	readonly record struct Art(Rect2 Source, Vector2 Size);

	SimState? _state;
	int _level = -1;
	// Set for the second copy, which stands still behind a zoomed map's window.
	Control? _window;
	WarrenView? _followed;

	/// <summary>Draws the surround of <paramref name="state"/>'s map at level <paramref name="z"/>; redraws only when either has changed.</summary>
	public void Show(SimState state, int z)
	{
		if (ReferenceEquals(state, _state) && z == _level)
			return;
		_state = state;
		_level = z;
		QueueRedraw();
	}

	/// <summary>
	/// The copy that fills the map area round a zoomed map, whose own surround is clipped to the map's <paramref name="window"/>. It stands still
	/// at overview size, and hides at the overview, where the map's own surround fills the area.
	/// </summary>
	public static MapSurround Backdrop(Control window, WarrenView view) =>
		new() { Name = "SurroundBackdrop", Visible = false, Modulate = BackdropDim, _window = window, _followed = view };

	public override void _Ready() => SetProcess(_window is not null);

	public override void _Process(double delta)
	{
		Position = _window!.Position;
		Visible = _followed!.Scale.X > 1;
		if (_followed.Sim is { } sim)
			Show(sim.State, _followed.ViewZ);
	}

	public override void _Draw()
	{
		if (_state is null)
			return;

		var size = new Vector2I(_state.Width, _state.Height);
		var map = new Rect2(Vector2.Zero, (Vector2)size * Cell);
		var sheet = Sheet();
		var surface = _level == 0;
		var stone = _state.MaterialAt(_state.TileIndex(0, 0, _level)) == Goblins.Sim.Material.Stone;
		DrawGround(_state, stone);
		DrawDark(size, surface);
		if (_window is not null)
		{
			// Behind the window the backdrop frames it.
			DrawRect(map.Grow(3), EdgeShade, filled: false, width: 6);
		}
		foreach (var prop in surface ? Forest(size) : Rocks(size))
		{
			var distance = Distance(map, prop.Rect.GetCenter());
			Color tint;
			if (prop.Art.StartsWith("fog"))
				// The mist lies thickest a little way into the trees, and the dark takes it further out.
				tint = new Color(1, 1, 1, Mathf.Clamp(1.5f - Math.Abs(distance - 70) / 90f, 0.4f, 1));
			else if (surface)
				tint = Gloom(distance);
			else
				tint = Gloom(distance * 1.6f + 60) * (stone ? Colors.White : new Color(1f, 0.86f, 0.74f));
			// About half stand mirrored, so that a stand of one kind does not repeat itself. A negative width flips in place.
			var mirrored = Hash((int)(prop.Rect.Position.X * 2), (int)(prop.Rect.Position.Y * 2), 9) % 2 == 0;
			DrawTextureRectRegion(sheet, mirrored ? new Rect2(prop.Rect.Position, prop.Rect.Size * new Vector2(-1, 1)) : prop.Rect, Arts[prop.Art].Source, tint);
		}
		// Where the playable map ends: a narrow shade and a dark line just outside it, thin enough to leave the narrowest window some woods.
		DrawRect(map.Grow(1.5f), EdgeShade, filled: false, width: 3);
		DrawRect(map.Grow(0.75f), EdgeColor, filled: false, width: 1.5f);
	}

	void DrawGround(SimState s, bool stone)
	{
		var name = _level == 0 ? "surface" : stone ? "stone-solid" : "dirt-solid";
		if (!Grounds.TryGetValue(name, out var texture))
			Grounds[name] = texture = GD.Load<Texture2D>($"res://art/terrain/{name}.png");
		// Far enough out that the atlas coordinates below stay positive: a multiple of the atlas's width in tiles.
		const int Wrap = 800;
		for (var y = -ReachY / Cell; y < s.Height + ReachY / Cell; y++)
		for (var x = -ReachX / Cell; x < s.Width + ReachX / Cell; x++)
		{
			if (x >= 0 && y >= 0 && x < s.Width && y < s.Height)
				continue;
			DrawTextureRectRegion(texture, new Rect2(x * Cell, y * Cell, Cell, Cell), WarrenView.AtlasRegion(x + Wrap, y + Wrap, _level));
		}
	}

	// The dark over the ground: thin at the map's edge and all but black a few tiles out. It is laid in four bands round the map, so that
	// filtering never carries it onto a tile.
	void DrawDark(Vector2I size, bool surface)
	{
		var texture = Dark(size, surface);
		var map = (Vector2)size * Cell;
		var reach = new Vector2(ReachX, ReachY);
		foreach (var band in new[]
		{
			new Rect2(-reach.X, -reach.Y, map.X + 2 * reach.X, reach.Y), new Rect2(-reach.X, map.Y, map.X + 2 * reach.X, reach.Y),
			new Rect2(-reach.X, 0, reach.X, map.Y), new Rect2(map.X, 0, reach.X, map.Y),
		})
			DrawTextureRectRegion(texture, band, new Rect2((band.Position + reach) / DarkCell, band.Size / DarkCell));
	}

	// One texel of the dark covers this many map pixels.
	const int DarkCell = 3;

	static Texture2D Dark(Vector2I size, bool surface)
	{
		if (Darks.TryGetValue((size, surface), out var cached))
			return cached;

		var map = new Rect2(Vector2.Zero, (Vector2)size * Cell);
		var width = (size.X * Cell + 2 * ReachX) / DarkCell;
		var height = (size.Y * Cell + 2 * ReachY) / DarkCell;
		var data = new byte[width * height * 4];
		for (var j = 0; j < height; j++)
		for (var i = 0; i < width; i++)
		{
			var point = new Vector2(i * DarkCell - ReachX + 1.5f, j * DarkCell - ReachY + 1.5f);
			if (map.HasPoint(point))
				continue;
			// Ragged steps, not rings: the distance is pushed about by coordinates.
			var distance = Math.Max(0, Distance(map, point) + (Ripple(point, 31) + Ripple(point, 13) * 0.5f - 0.75f) * 26);
			var (colour, alpha) = surface ? Mist(distance) : (Earth, Mathf.Lerp(0.46f, 0.96f, Mathf.Clamp(distance / 80f, 0, 1)));
			var k = (j * width + i) * 4;
			(data[k], data[k + 1], data[k + 2], data[k + 3]) = ((byte)colour.R8, (byte)colour.G8, (byte)colour.B8, (byte)(Mathf.Round(alpha * 16) / 16 * 255));
		}
		using var image = Image.CreateFromData(width, height, false, Image.Format.Rgba8, data);
		return Darks[(size, surface)] = ImageTexture.CreateFromImage(image);
	}

	static readonly Color Earth = Color.Color8(5, 4, 3);

	// What lies over the ground of the wood, by distance from the map: trodden drab at the edge, then pale mist for the black trunks to stand
	// against, then night between the trees.
	static (Color Colour, float Alpha) Mist(float distance)
	{
		Color drab = Color.Color8(38, 41, 32), mist = Color.Color8(66, 73, 70), night = Color.Color8(10, 12, 12);
		var step = Mathf.Round(Mathf.Clamp(distance / 190f, 0, 1) * 20) / 20 * 190;
		if (step < 36)
			return (drab.Lerp(mist, step / 36), Mathf.Lerp(0.62f, 0.86f, step / 36));
		return (mist.Lerp(night, Mathf.Clamp((step - 50) / 130f, 0, 1)), Mathf.Lerp(0.86f, 0.97f, Mathf.Clamp((step - 36) / 130f, 0, 1)));
	}

	// Smooth noise in [0, 1] from coordinates, with features about <paramref name="scale"/> map pixels across.
	static float Ripple(Vector2 point, int scale)
	{
		var at = point / scale;
		var (x, y) = (Mathf.FloorToInt(at.X), Mathf.FloorToInt(at.Y));
		var (fx, fy) = (at.X - x, at.Y - y);
		float Corner(int cx, int cy) => Hash(cx, cy, scale) % 1000 / 999f;
		return Mathf.Lerp(Mathf.Lerp(Corner(x, y), Corner(x + 1, y), fx), Mathf.Lerp(Corner(x, y + 1), Corner(x + 1, y + 1), fx), fy);
	}

	// An overcast wood: the nearest trees catch what light there is, and it goes quickly dark and cold behind them, in small steps.
	static Color Gloom(float distance)
	{
		var t = Mathf.Round(Mathf.Clamp((distance - 30) / 130f, 0, 1) * 14) / 14;
		var k = Mathf.Lerp(1.22f, 0.3f, t);
		return new Color(k * 0.97f, k * 0.99f, k * 1.03f);
	}

	static float Distance(Rect2 map, Vector2 point)
	{
		var dx = Math.Max(Math.Max(map.Position.X - point.X, point.X - map.End.X), 0);
		var dy = Math.Max(Math.Max(map.Position.Y - point.Y, point.Y - map.End.Y), 0);
		return Mathf.Sqrt(dx * dx + dy * dy);
	}

	static int Hash(int x, int y, int salt) => (int)((((uint)x * 73856093u) ^ ((uint)y * 19349663u) ^ ((uint)salt * 83492791u)) * 2654435761u >> 8);

	// Every piece of art packed side by side in one texture, so the whole surround draws in one batch.
	static Texture2D Sheet()
	{
		if (_sheet is not null)
			return _sheet;

		string[] names =
		[
			"pine-a", "pine-b", "pine-c", "pine-d", "pine-e", "pine-rust", "dead-a", "dead-b", "dead-c", "snag", "bramble-a", "bramble-b",
			"boulder-a", "boulder-b", "boulder-c", "buried-a", "buried-b", "stump", "log", "fog-a", "fog-b", "deadgrass-a", "deadgrass-b",
			"weeds-a", "weeds-b", "stones-a", "stones-b", "bones-a", "bones-b", "toadstools", "twigs",
		];
		var images = names.Select(name =>
		{
			var image = GD.Load<Texture2D>($"res://art/scenery/{name}.png").GetImage();
			image.Decompress();
			image.Convert(Image.Format.Rgba8);
			// Only what is drawn counts, so that the layout measures the tree and not the air round it.
			return image.GetRegion(image.GetUsedRect());
		}).ToArray();

		const int Gap = 2;
		using var atlas = Image.CreateEmpty(images.Sum(i => i.GetWidth() + Gap), images.Max(i => i.GetHeight()), false, Image.Format.Rgba8);
		var x = 0;
		for (var i = 0; i < names.Length; i++)
		{
			var used = new Vector2I(images[i].GetWidth(), images[i].GetHeight());
			atlas.BlitRect(images[i], new Rect2I(Vector2I.Zero, used), new Vector2I(x, 0));
			Arts[names[i]] = new Art(new Rect2(x, 0, used.X, used.Y), (Vector2)used / WarrenView.ArtScale);
			x += used.X + Gap;
			images[i].Dispose();
		}
		return _sheet = ImageTexture.CreateFromImage(atlas);
	}

	// A prop whose foot (the middle of its bottom edge) stands at (x, y), on whole art pixels.
	static Prop At(string name, float x, float y)
	{
		var size = Arts[name].Size;
		var corner = new Vector2(x - size.X / 2, y - size.Y);
		return new Prop(name, new Rect2(corner.Snapped(Vector2.One / WarrenView.ArtScale), size));
	}

	static bool Clear(Rect2 map, Prop prop, float gap) => !map.Grow(gap - Overlap).Intersects(prop.Rect);

	// Where the rock outcrops stand, as a share of the map's side and a step out from it: (side, along, out). Sides run north, east, south, west.
	static readonly (int Side, float Along, int Out)[] Outcrops =
	[
		(0, 0.22f, 12), (0, 0.80f, 30), (1, 0.14f, 20), (1, 0.62f, 26), (2, 0.34f, 16), (2, 0.90f, 40), (3, 0.38f, 22), (3, 0.82f, 14),
		(3, 0.06f, 80), (1, 0.93f, 90), (0, 0.52f, 110), (2, 0.62f, 90),
	];

	// What an outcrop is made of, about its foot: a cliff lump with boulders, thorns and a broken trunk against it.
	static readonly (string Art, int X, int Y)[] Outcrop =
	[
		("snag", -13, -12), ("boulder-b", 0, 0), ("boulder-a", -22, 7), ("boulder-c", 19, 5), ("bramble-a", 24, -6), ("bramble-b", -31, 14),
		("boulder-c", 6, 12),
	];

	/// <summary>The Surface surround for a map of <paramref name="size"/> tiles, back to front, the mist last.</summary>
	public static IReadOnlyList<Prop> Forest(Vector2I size)
	{
		Sheet();
		if (_forest is not null && _forestFor == size)
			return _forest;

		var map = new Rect2(Vector2.Zero, (Vector2)size * Cell);
		var props = new List<Prop>();
		var taken = new List<Vector2>();

		for (var i = 0; i < Outcrops.Length; i++)
		{
			var (side, along, gap) = Outcrops[i];
			// Out from the side by its own reach: the lump's width east and west, its height to the south.
			var foot = side switch
			{
				0 => new Vector2(map.Size.X * along, -gap),
				1 => new Vector2(map.End.X + gap + 30, map.Size.Y * along),
				2 => new Vector2(map.Size.X * along, map.End.Y + gap + 30),
				_ => new Vector2(-gap - 30, map.Size.Y * along),
			};
			foreach (var (art, x, y) in Outcrop)
			{
				var prop = At(art, foot.X + x, foot.Y + y);
				if (Clear(map, prop, 2))
					props.Add(prop);
			}
			taken.Add(foot);
		}

		// Trees on a jittered, staggered grid, close enough that their crowns tangle. Stands of one kind come from a coarser grid.
		const int StepX = 23, StepY = 18;
		for (var row = -ReachY / StepY - 1; row <= (size.Y * Cell + ReachY) / StepY + 2; row++)
		for (var col = -ReachX / StepX - 1; col <= (size.X * Cell + ReachX) / StepX + 1; col++)
		{
			var hash = Hash(col, row, 1);
			var foot = new Vector2(col * StepX + (row & 1) * StepX / 2 + hash % 13 - 6, row * StepY + (hash >> 4) % 11 - 5);
			if (taken.Any(o => Math.Abs(o.X - foot.X) < 34 && foot.Y > o.Y - 14 && foot.Y < o.Y + 34))
				continue;
			var distance = Distance(map, foot);
			// The woods thin out into the clearing.
			if ((hash >> 9) % 100 < (distance < 34 ? 34 : distance < 60 ? 10 : 3))
				continue;

			var stand = Hash(Mathf.FloorToInt((foot.X + (hash % 40)) / 110f), Mathf.FloorToInt((foot.Y + ((hash >> 6) % 40)) / 90f), 2) % 100;
			var one = (hash >> 14) % 100;
			// Mostly black pine; stands where half the trees have died; here and there one gone to rust.
			var art = stand < 64 ? (one < 30 ? "pine-a" : one < 52 ? "pine-b" : one < 72 ? "pine-d" : one < 86 ? "pine-c" : one < 94 ? "pine-e" : "dead-b")
				: stand < 86 ? (one < 24 ? "pine-e" : one < 42 ? "dead-a" : one < 56 ? "dead-b" : one < 66 ? "snag" : one < 82 ? "pine-c" : "pine-a")
				: (one < 38 ? "pine-rust" : one < 58 ? "pine-e" : one < 80 ? "pine-b" : one < 90 ? "dead-c" : "pine-d");
			var tree = At(art, foot.X, foot.Y);
			if (Clear(map, tree, 4))
				props.Add(tree);
		}

		// A ragged treeline hugs the map: close on the east and west, where the narrowest window shows only a few pixels past it, and on
		// the north; along the south it stands a tree's height back, its crowns just short of the edge.
		string[] line = ["pine-b", "pine-a", "dead-b", "pine-c", "bramble-a", "boulder-a", "pine-e", "pine-d", "bramble-b", "pine-a", "pine-rust", "pine-c", "snag", "dead-a"];
		for (var side = 0; side <= 3; side++)
		for (var i = 0; i * 18 < (side % 2 == 0 ? map.Size.X : map.Size.Y); i++)
		{
			var hash = Hash(side, i, 5);
			// A gap now and then, where the eye can get in between the trunks.
			if ((hash >> 19) % 6 == 0)
				continue;
			var art = line[hash % line.Length];
			var tall = Arts[art].Size;
			var along = i * 18 + (hash >> 5) % 13 - 2;
			// Ragged: some crowd the edge, some stand back and leave a bay for the scrub.
			var gap = 1 + (hash >> 9) % 6 + ((hash >> 15) % 3 == 0 ? 8 : 0);
			var prop = side switch
			{
				0 => At(art, along, -gap),
				1 => At(art, map.End.X + gap + tall.X / 2, along),
				3 => At(art, -gap - tall.X / 2, along),
				_ => At(art, along, map.End.Y + gap + tall.Y),
			};
			if (Clear(map, prop, 1) && !taken.Any(o => o.DistanceTo(new Vector2(prop.Rect.GetCenter().X, prop.Rect.End.Y)) < 30))
				props.Add(prop);
		}

		// Thorns, rot and dead weeds fill the strip between the map and the trees.
		string[] low =
		[
			"bramble-a", "bramble-b", "deadgrass-a", "deadgrass-b", "weeds-a", "weeds-b", "deadgrass-a", "bramble-b", "twigs", "stones-a",
			"toadstools", "boulder-c", "stump", "log", "bones-a", "deadgrass-b", "weeds-a", "twigs", "stones-b",
		];
		const int Step = 15;
		for (var row = -90 / Step; row <= (size.Y * Cell + 90) / Step; row++)
		for (var col = -90 / Step; col <= (size.X * Cell + 90) / Step; col++)
		{
			var hash = Hash(col, row, 3);
			var foot = new Vector2(col * Step + hash % 11 - 5, row * Step + (hash >> 4) % 11 - 5);
			var distance = Distance(map, foot);
			if (distance > 52 || (hash >> 9) % 100 >= (distance < 22 ? 42 : 28))
				continue;
			var art = low[(hash >> 16) % low.Length];
			var prop = At(art, foot.X, foot.Y);
			// Rot and rocks need room of their own; the rest may sit right against the edge.
			if (Clear(map, prop, art is "stump" or "log" or "boulder-c" or "bramble-a" ? 5 : 2))
				props.Add(prop);
		}

		// Banks of mist, lying over whatever stands there.
		var mist = new List<Prop>();
		const int MistX = 96, MistY = 50;
		for (var row = -ReachY / MistY; row <= (size.Y * Cell + ReachY) / MistY; row++)
		for (var col = -ReachX / MistX; col <= (size.X * Cell + ReachX) / MistX; col++)
		{
			var hash = Hash(col, row, 6);
			var foot = new Vector2(col * MistX + hash % 71 - 35, row * MistY + (hash >> 7) % 37 - 18);
			var prop = At((hash >> 13) % 2 == 0 ? "fog-a" : "fog-b", foot.X, foot.Y);
			if (Clear(map, prop, 6))
				mist.Add(prop);
		}

		_forestFor = size;
		return _forest = props.OrderBy(p => p.Rect.End.Y).Concat(mist).ToList();
	}

	/// <summary>The stones bedded in the earth round a map of <paramref name="size"/> tiles, underground.</summary>
	public static IReadOnlyList<Prop> Rocks(Vector2I size)
	{
		Sheet();
		if (_rocks is not null && _rocksFor == size)
			return _rocks;

		var map = new Rect2(Vector2.Zero, (Vector2)size * Cell);
		var props = new List<Prop>();
		const int Step = 34;
		for (var row = -150 / Step; row <= (size.Y * Cell + 150) / Step; row++)
		for (var col = -150 / Step; col <= (size.X * Cell + 150) / Step; col++)
		{
			var hash = Hash(col, row, 4);
			if (hash % 100 >= 55)
				continue;
			var foot = new Vector2(col * Step + (hash >> 7) % 27 - 13, row * Step + (hash >> 12) % 27 - 13);
			var prop = At((hash >> 17) % 3 == 0 ? "buried-a" : "buried-b", foot.X, foot.Y);
			if (Clear(map, prop, 4))
				props.Add(prop);
		}
		_rocksFor = size;
		return _rocks = props;
	}
}
