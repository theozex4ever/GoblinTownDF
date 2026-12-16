using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Goblins.Sim;

namespace AThousandGoblinsDeep;

/// <summary>
/// The scenery tells no lie about the rules: a ground plant only ever stands on bare Surface ground, the surround draws nothing on the map or
/// over the HUD, drawing either leaves the sim as it was, and the surround is redrawn only when the viewed level changes. The pixel checks and
/// the screenshots (GOBLINTOWN_CAPTURE_DIR) need a renderer: under --headless they are reported as skipped, not passed.
/// </summary>
public partial class SceneryChecks : Node
{
	const int Cell = WarrenView.CellSize;

	public override async void _Ready()
	{
		try
		{
			PlantCheck();
			LayoutCheck();

			if (DisplayServer.GetName() == "headless")
			{
				GD.Print("Scenery checks: plant and layout checks passed; the pixel scenarios were SKIPPED, not passed: no renderer under --headless.");
				GetTree().Quit();
				return;
			}

			await PlantPixelCheck(mirrored: false);
			await PlantPixelCheck(mirrored: true);
			await SurroundPixelCheck();
			foreach (var size in new[] { new Vector2I(1280, 720), new Vector2I(1152, 660) })
				await MainCheck(size);
			GD.Print("Scenery checks passed (plants, layout, pixels, HUD clear, sim untouched, redraw on change).");
			GetTree().Quit();
		}
		catch (Exception error)
		{
			GD.PushError(error.ToString());
			GetTree().Quit(1);
		}
	}

	static Vector2I FirstPlanted(SimState s, Func<Vector2I, bool>? which = null)
	{
		for (var y = 0; y < s.Height; y++)
		for (var x = 0; x < s.Width; x++)
			if (WarrenView.PlantAt(x, y) is not null && which?.Invoke(new Vector2I(x, y)) != false)
				return new Vector2I(x, y);
		throw new Exception("The map has too few plants.");
	}

	// Plants are sparse, and never on a painted, designated, stocked or dug tile, on stone, or off the Surface.
	static void PlantCheck()
	{
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		var planted = 0;
		for (var y = 0; y < s.Height; y++)
		for (var x = 0; x < s.Width; x++)
			if (WarrenView.PlantAt(x, y) is not null)
				planted++;
		var share = (float)planted / (s.Width * s.Height);
		Require(share is > 0.05f and < 0.25f, $"Plants stand on {share:P0} of the map, which is not sparse.");

		var cell = FirstPlanted(s);
		var tile = s.TileIndex(cell.X, cell.Y, 0);
		Require(WarrenView.IsBareGround(s, tile), "A new world's planted Surface tile is not bare ground.");

		void Hidden(string what, Action change, Action undo)
		{
			change();
			Require(!WarrenView.IsBareGround(s, tile), $"A plant shows on {what}.");
			undo();
			Require(WarrenView.IsBareGround(s, tile), $"The plant did not come back after {what}.");
		}

		foreach (var room in Enum.GetValues<RoomKind>().Where(r => r is not (RoomKind.None or RoomKind.Pile)))
			Hidden($"a {room}", () => s.Rooms[tile] = (byte)room, () => s.Rooms[tile] = 0);
		Hidden("a Pile", () => s.Piles[tile] = 1, () => s.Piles[tile] = 0);
		foreach (var kind in new[] { DesignationKind.Dig, DesignationKind.DigStairs })
			Hidden($"a {kind} Designation", () => s.Designations[tile] = (byte)kind, () => s.Designations[tile] = 0);
		foreach (var state in Enum.GetValues<SpikeState>().Where(state => state != SpikeState.None))
			Hidden($"a {state} Spike", () => s.Spikes[tile] = (byte)state, () => s.Spikes[tile] = 0);
		for (var material = Goblins.Sim.Material.Dirt; (int)material <= SimState.CountedMaterials; material++)
		{
			var held = material;
			Hidden($"loose {held}", () => s.AddItems(tile, held, 1), () => s.RemoveItems(tile, held, 1));
		}
		Hidden("Stairs", () => s.TileKinds[tile] = (byte)TileKind.Stairs, () => s.TileKinds[tile] = (byte)TileKind.Floor);
		Hidden("a Solid", () => s.TileKinds[tile] = (byte)TileKind.Solid, () => s.TileKinds[tile] = (byte)TileKind.Floor);
		Hidden("stone", () => s.TileMaterials[tile] = (byte)Goblins.Sim.Material.Stone, () => s.TileMaterials[tile] = (byte)Goblins.Sim.Material.Dirt);

		var below = s.TileIndex(cell.X, cell.Y, 1);
		s.TileKinds[below] = (byte)TileKind.Floor;
		Require(!WarrenView.IsBareGround(s, below), "A plant shows on a dug tile underground.");
	}

	// Nothing in the surround reaches over the map's edge further than it is allowed to.
	static void LayoutCheck()
	{
		var size = new Vector2I(Simulation.NewWorld(seed: 1).State.Width, Simulation.NewWorld(seed: 1).State.Height);
		var map = new Rect2(Vector2.Zero, (Vector2)size * Cell);
		Require(Math.Abs(MapSurround.Overlap) <= 4, "The allowed overlap is more than a few pixels.");
		var forest = MapSurround.Forest(size);
		var rocks = MapSurround.Rocks(size);
		foreach (var prop in forest.Concat(rocks))
			Require(!map.Grow(-MapSurround.Overlap).Intersects(prop.Rect), $"{prop.Art} at {prop.Rect} stands on the map.");
		Require(forest.Count(p => p.Art.StartsWith("pine") || p.Art.StartsWith("dead-") || p.Art == "snag") > 500, "The forest is thin.");
		Require(rocks.Count > 40, "There are few stones in the earth.");
		// A strip each side, as narrow as the narrowest window shows, has something growing in it.
		foreach (var strip in new[] { new Rect2(-12, 0, 12, map.Size.Y), new Rect2(map.End.X, 0, 12, map.Size.Y) })
			Require(forest.Count(p => p.Rect.Intersects(strip)) > 15, $"The strip {strip} beside the map is bare.");
	}

	// A bare tile shows its plant; the same tile designated shows only its terrain inside the outline.
	async Task PlantPixelCheck(bool mirrored)
	{
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		s.GoblinCount = 0;
		var cell = FirstPlanted(s, at => WarrenView.PlantMirrored(at.X, at.Y) == mirrored);
		using var art = (Image)ArtSampling.Load($"res://art/scenery/{WarrenView.PlantAt(cell.X, cell.Y)}.png").Duplicate();
		if (WarrenView.PlantMirrored(cell.X, cell.Y))
			art.FlipX();
		var rect = new Rect2(cell.X * Cell, cell.Y * Cell, Cell, Cell);

		// Of the pixels inside the Designation outline that the plant's art fills, how many show it, and how many show bare terrain.
		(int Filled, int Plant, int Terrain) Count(Image shot)
		{
			var (filled, plant, terrain) = (0, 0, 0);
			for (var y = 2; y < Cell - 2; y++)
			for (var x = 2; x < Cell - 2; x++)
			{
				var (ax, ay) = ((int)rect.Position.X + x, (int)rect.Position.Y + y);
				var ground = ArtSampling.Terrain("surface", cell.X, cell.Y, 0, x, y);
				if (ArtSampling.Drawn(art, rect, ax, ay) is not { A: > 0.99f } colour || IsNear(colour, ground))
					continue;
				filled++;
				if (IsNear(shot.GetPixel(ax, ay), colour))
					plant++;
				if (IsNear(shot.GetPixel(ax, ay), ground))
					terrain++;
			}
			return (filled, plant, terrain);
		}

		var bare = Count(await Render(sim));
		Require(bare.Filled > 3 && bare.Plant * 10 >= bare.Filled * 9, $"A bare tile does not show its plant: {bare}.");
		sim.Apply(new Designate(DesignationKind.DigStairs, 0, cell.X, cell.Y, cell.X, cell.Y));
		var designated = Count(await Render(sim));
		Require(designated.Terrain * 10 >= designated.Filled * 9, $"A plant shows on a designated tile: {designated}.");
	}

	// The surround by itself: clear over the whole map, opaque all round it, on the Surface and underground.
	async Task SurroundPixelCheck()
	{
		var s = Simulation.NewWorld(seed: 1).State;
		var mapSize = new Vector2I(s.Width, s.Height) * Cell;
		const int Border = 40;
		foreach (var z in new[] { 0, 1, s.Depth - 1 })
		{
			var viewport = new SubViewport { Size = mapSize + Vector2I.One * 2 * Border, TransparentBg = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Once };
			var surround = new MapSurround { Position = Vector2.One * Border };
			surround.Show(s, z);
			viewport.AddChild(surround);
			AddChild(viewport);
			await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
			using var image = viewport.GetTexture().GetImage();
			RemoveChild(viewport);
			viewport.Free();
			for (var y = 0; y < image.GetHeight(); y++)
			for (var x = 0; x < image.GetWidth(); x++)
			{
				var inMap = x >= Border + MapSurround.Overlap && y >= Border + MapSurround.Overlap
					&& x < Border + mapSize.X - MapSurround.Overlap && y < Border + mapSize.Y - MapSurround.Overlap;
				var alpha = image.GetPixel(x, y).A;
				var outside = x < Border || y < Border || x >= Border + mapSize.X || y >= Border + mapSize.Y;
				if (inMap)
					Require(alpha < 0.001f, $"The surround of level {z} draws on the map at ({x - Border}, {y - Border}).");
				else if (outside)
					Require(alpha > 0.99f, $"The surround of level {z} leaves a hole at ({x - Border}, {y - Border}).");
			}
		}
	}

	// The real Main scene at a window size, at each zoom, on the Surface and below.
	async Task MainCheck(Vector2I size)
	{
		var viewport = new SubViewport { Size = size, RenderTargetUpdateMode = SubViewport.UpdateMode.Always };
		AddChild(viewport);
		var main = new Main();
		viewport.AddChild(main);
		try
		{
			await Frames(4);
			var view = main.View;
			var sim = view.Sim!;
			var s = sim.State;
			// A little warren to look at: Rooms, a dig, and some time for the goblins to get about it.
			sim.Apply(new PaintRoom(RoomKind.Pile, 0, 12, 12, 14, 13));
			sim.Apply(new PaintRoom(RoomKind.GrubPit, 0, 18, 12, 20, 13));
			sim.Apply(new PaintRoom(RoomKind.SleepingHeap, 0, 12, 18, 14, 19));
			sim.Apply(new Designate(DesignationKind.DigStairs, 0, 16, 20, 16, 20));
			for (var i = 0; i < 1200; i++)
				sim.Advance(0.1);
			sim.Apply(new Designate(DesignationKind.Dig, 1, 13, 17, 19, 22));
			for (var i = 0; i < 1200; i++)
				sim.Advance(0.1);
			sim.Apply(new SetPaused(true));
			await Frames(2);
			var before = SimJson.Serialize(sim);
			var redraws = 0;
			view.Surround.Draw += () => redraws++;
			view.QueueRedraw();
			await Frames(4);

			var mapFrame = (Control)view.GetParent();
			// The frame and the still backdrop share a mount, centred in the map area.
			var mount = (Control)mapFrame.GetParent();
			var mapArea = (Control)mount.GetParent();
			var backdrop = mount.GetChildren().OfType<MapSurround>().Single();
			Require(mapArea.ClipContents, "The map area does not clip the scenery.");
			Require(SimJson.Serialize(sim) == before, "Drawing the scenery changed the sim.");
			await Capture(viewport, size, "1-surface-1x");
			await HudClear(viewport, mapArea, view, backdrop, size);

			Wheel(viewport, true, view.ToGlobal(new Vector2(16.5f, 16.5f) * Cell));
			await Frames(3);
			Require(backdrop.Visible && mapFrame.ClipContents, "A zoomed map has no scenery round its window.");
			await Capture(viewport, size, "2-surface-2x");
			await HudClear(viewport, mapArea, view, backdrop, size);
			Pan(viewport, mapFrame.GetGlobalRect().GetCenter(), Vector2.One * 4000);
			await Frames(3);
			await Capture(viewport, size, "3-surface-2x-corner");

			Wheel(viewport, true, mapFrame.GetGlobalRect().GetCenter());
			await Frames(3);
			await Capture(viewport, size, "4-surface-4x-corner");
			Pan(viewport, mapFrame.GetGlobalRect().GetCenter(), Vector2.One * -8000);
			await Frames(3);
			await Capture(viewport, size, "4b-surface-4x-far-corner");

			Key(viewport, Godot.Key.Home);
			await Frames(3);
			Require(!backdrop.Visible && !mapFrame.ClipContents, "The overview kept the zoomed view's scenery.");
			var drawn = redraws;
			sim.Apply(new SetPaused(false));
			await Frames(20);
			sim.Apply(new SetPaused(true));
			Require(redraws == drawn, $"The surround was redrawn {redraws - drawn} times with nothing changed.");
			// A paused sim drops its owed fraction of a tick on the next frame, so the baseline is taken after one.
			await Frames(2);
			before = SimJson.Serialize(sim);

			Key(viewport, Godot.Key.Period);
			await Frames(3);
			Require(redraws == drawn + 1, "The surround did not follow the change of level once.");
			await Capture(viewport, size, "5-under-1x");
			Wheel(viewport, true, view.ToGlobal(new Vector2(16.5f, 19.5f) * Cell));
			await Frames(3);
			await Capture(viewport, size, "6-under-2x");
			Pan(viewport, mapFrame.GetGlobalRect().GetCenter(), Vector2.One * 4000);
			await Frames(3);
			await Capture(viewport, size, "6b-under-2x-corner");
			Key(viewport, Godot.Key.Home);
			Key(viewport, Godot.Key.Period);
			await Frames(3);
			await Capture(viewport, size, "7-stone-1x");
			Key(viewport, Godot.Key.Comma);
			Key(viewport, Godot.Key.Comma);
			await Frames(3);
			Require(SimJson.Serialize(sim) == before, "Drawing the scenery changed the sim.");
		}
		finally
		{
			RemoveChild(viewport);
			viewport.Free();
		}
	}

	// With the scenery taken away, no pixel outside the map area changes: it covers no panel.
	async Task HudClear(SubViewport viewport, Control mapArea, WarrenView view, MapSurround backdrop, Vector2I size)
	{
		await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
		using var with = viewport.GetTexture().GetImage();
		var shown = backdrop.Visible;
		view.Surround.Visible = false;
		backdrop.Visible = false;
		backdrop.SetProcess(false);
		await Frames(2);
		await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
		using var without = viewport.GetTexture().GetImage();
		view.Surround.Visible = true;
		backdrop.Visible = shown;
		backdrop.SetProcess(true);
		await Frames(2);

		var area = mapArea.GetGlobalRect();
		var differ = 0;
		for (var y = 0; y < size.Y; y++)
		for (var x = 0; x < size.X; x++)
			if (with.GetPixel(x, y) != without.GetPixel(x, y))
			{
				differ++;
				Require(area.HasPoint(new Vector2(x + 0.5f, y + 0.5f)), $"The scenery covers the HUD at ({x}, {y}) of {size}.");
			}
		Require(differ > 2000, $"The scenery changed only {differ} pixels of the map area at {size}.");
	}

	async Task Capture(SubViewport viewport, Vector2I size, string name)
	{
		var directory = OS.GetEnvironment("GOBLINTOWN_CAPTURE_DIR");
		if (directory == "")
			return;
		System.IO.Directory.CreateDirectory(directory);
		await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
		using var image = viewport.GetTexture().GetImage();
		image.SavePng(System.IO.Path.Combine(directory, $"{size.X}x{size.Y}-{name}.png"));
	}

	static void Wheel(SubViewport viewport, bool up, Vector2 at)
	{
		using var press = new InputEventMouseButton { ButtonIndex = up ? MouseButton.WheelUp : MouseButton.WheelDown, Pressed = true, Position = at, GlobalPosition = at };
		viewport.PushInput(press, inLocalCoords: true);
	}

	static void Pan(SubViewport viewport, Vector2 from, Vector2 by)
	{
		using var press = new InputEventMouseButton { ButtonIndex = MouseButton.Middle, Pressed = true, Position = from, GlobalPosition = from };
		viewport.PushInput(press, inLocalCoords: true);
		using var motion = new InputEventMouseMotion { Position = from + by, GlobalPosition = from + by, ButtonMask = MouseButtonMask.Middle };
		viewport.PushInput(motion, inLocalCoords: true);
		using var release = new InputEventMouseButton { ButtonIndex = MouseButton.Middle, Pressed = false, Position = from + by, GlobalPosition = from + by };
		viewport.PushInput(release, inLocalCoords: true);
	}

	static void Key(SubViewport viewport, Godot.Key key)
	{
		using var input = new InputEventKey { Keycode = key, Pressed = true };
		viewport.PushInput(input, inLocalCoords: true);
	}

	async Task Frames(int count)
	{
		for (var i = 0; i < count; i++)
			await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
	}

	// The map as drawn, after the garbage collector has had its chance at any texture the drawing did not keep hold of.
	async Task<Image> Render(Simulation sim)
	{
		var size = new Vector2I(sim.State.Width, sim.State.Height) * Cell;
		var viewport = new SubViewport { Size = size, RenderTargetUpdateMode = SubViewport.UpdateMode.Always };
		viewport.AddChild(new WarrenView { Sim = sim });
		AddChild(viewport);
		await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
		GC.Collect();
		GC.WaitForPendingFinalizers();
		await Frames(3);
		await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
		var image = viewport.GetTexture().GetImage();
		RemoveChild(viewport);
		viewport.Free();
		return image;
	}

	static bool IsNear(Color a, Color b) => Math.Abs(a.R - b.R) < 0.03f && Math.Abs(a.G - b.G) < 0.03f && Math.Abs(a.B - b.B) < 0.03f;

	static void Require(bool condition, string message)
	{
		if (!condition)
			throw new Exception(message);
	}
}
