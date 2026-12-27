using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Goblins.Sim;

namespace AThousandGoblinsDeep;

/// <summary>
/// The Spike through the bridge: the Trap Tool's key and drags, the Inspector's words, the trap's Event icon and how the map draws each
/// state. The pixel checks need a real renderer: under --headless they are reported as skipped, not passed.
/// </summary>
public partial class SpikeChecks : Node
{
	public override async void _Ready()
	{
		try
		{
			ToolCheck();
			InspectorCheck();
			RefusalCheck();
			IconCheck();

			if (DisplayServer.GetName() == "headless")
			{
				GD.Print("Spike checks: Tool, Inspector and icon checks passed; the pixel scenarios were SKIPPED, not passed: no renderer under --headless.");
				GetTree().Quit();
				return;
			}

			await DrawCheck();
			GD.Print("Spike checks passed (Tool, Inspector, icon, pixels).");
			GetTree().Quit();
		}
		catch (Exception error)
		{
			GD.PushError(error.ToString());
			GetTree().Quit(1);
		}
	}

	// T picks the Trap Tool; a left-drag designates Spikes and a right-drag removes them, even while paused.
	void ToolCheck()
	{
		var main = new Main();
		AddChild(main);
		try
		{
			var view = main.View;
			var sim = view.Sim!;
			sim.Apply(new SetPaused(true));
			var s = sim.State;

			Key(main, Godot.Key.T);
			Require(main.Hud.ToolHint.Contains("Spike"), $"T picked no Trap Tool: the hint reads '{main.Hud.ToolHint}'.");

			Drag(main, view, MouseButton.Left, (3, 3), (5, 4));
			Require(s.Spikes.Count(state => state == (byte)SpikeState.Marked) == 6, "A drag with the Trap Tool did not designate its six tiles.");
			Require(s.SpikeAt(s.TileIndex(3, 3, 0)) == SpikeState.Marked && s.SpikeAt(s.TileIndex(5, 4, 0)) == SpikeState.Marked, "The wrong tiles were designated.");

			Drag(main, view, MouseButton.Right, (3, 3), (4, 4));
			Require(s.Spikes.Count(state => state == (byte)SpikeState.Marked) == 2, "A right-drag with the Trap Tool did not remove Spikes.");

			// With no Tool, a right-drag cancels digs only.
			Key(main, Godot.Key.T);
			Drag(main, view, MouseButton.Right, (5, 3), (5, 4));
			Require(s.Spikes.Count(state => state == (byte)SpikeState.Marked) == 2, "A right-drag with no Tool removed Spikes.");
		}
		finally
		{
			RemoveChild(main);
			main.Free();
		}
	}

	// A Spike tile reads by its state, and says when its Job waits for Stone.
	static void InspectorCheck()
	{
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		var tile = s.TileIndex(3, 3, 0);
		sim.Apply(new DesignateSpikes(0, 3, 3, 3, 3));

		var marked = Inspector.Inspect(s, tile);
		Require(marked.Title == "Spike" && marked.Doing.Contains("Waiting for Stone"), $"A marked Spike with no Stone reads '{marked.Title}: {marked.Doing}'.");
		s.Spikes[tile] = (byte)SpikeState.Armed;
		Require(Inspector.Inspect(s, tile).Doing == "Armed", "An armed Spike does not read as armed.");
		s.Spikes[tile] = (byte)SpikeState.Spent;
		Require(Inspector.Inspect(s, tile).Doing.StartsWith("Sprung"), "A spent Spike does not read as sprung.");

		foreach (var (task, words) in new[] { (GoblinTask.ToStone, "Stone"), (GoblinTask.SettingSpike, "Spike") })
		{
			s.GoblinTask[0] = (byte)task;
			Require(Inspector.TaskWords(s, 0).Contains(words), $"{task} reads '{Inspector.TaskWords(s, 0)}'.");
		}
	}

	// With the Trap Tool picked, a tile that would refuse a Spike says why in the Inspector, in one line; one that would take it, loose items or not, says nothing.
	void RefusalCheck()
	{
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		var floor = s.TileIndex(3, 3, 0);
		s.AddItems(s.TileIndex(4, 3, 0), Goblins.Sim.Material.Dirt, 1);
		sim.Apply(new PaintPile(0, 5, 3, 5, 3));
		sim.Apply(new Designate(DesignationKind.DigStairs, 0, 6, 3, 6, 3));
		s.Spikes[s.TileIndex(7, 3, 0)] = (byte)SpikeState.Armed;
		s.TileKinds[s.TileIndex(8, 3, 0)] = (byte)TileKind.Solid;

		foreach (var x in new[] { 3, 4 })
			Require(Inspector.Inspect(s, s.TileIndex(x, 3, 0), trapTool: true).Refusal == "", $"The Trap Tool refuses the open tile at x={x}.");
		var lines = new[] { 5, 6, 7, 8 }.Select(x => Inspector.Inspect(s, s.TileIndex(x, 3, 0), trapTool: true).Refusal).ToArray();
		Require(lines.All(line => line != "" && !line.Contains('\n') && line.Length < 90), $"A refused tile does not say why in one short line: {string.Join(" | ", lines)}.");
		Require(lines.Distinct().Count() == 4 && lines[0].Contains("Pile"), $"The refusals do not tell the reasons apart: {string.Join(" | ", lines)}.");
		Require(Inspector.Inspect(s, s.TileIndex(5, 3, 0)).Refusal == "", "A Pile tile reads as refused with no Trap Tool picked.");

		var panel = new InspectorPanel();
		AddChild(panel);
		panel.Show(Inspector.Inspect(s, s.TileIndex(5, 3, 0), trapTool: true));
		var label = panel.FindChild("SpikeRefusal", recursive: true, owned: false) as Label;
		Require(label is { Visible: true } && label.Text == lines[0], "The panel does not show the refusal.");
		panel.Show(Inspector.Inspect(s, floor, trapTool: true));
		Require(!label!.Visible, "The panel still shows a refusal for a tile that takes a Spike.");
		RemoveChild(panel);
		panel.Free();

		var main = new Main();
		AddChild(main);
		try
		{
			main.View.Sim!.Apply(new SetPaused(true));
			var world = main.View.Sim!.State;
			world.Piles[world.TileIndex(5, 3, 0)] = 1;
			var view = main.View;
			void Point(int x, int y)
			{
				using var motion = new InputEventMouseMotion { Position = view.ToGlobal(new Vector2((x + 0.5f) * WarrenView.CellSize, (y + 0.5f) * WarrenView.CellSize)) };
				main._Input(motion);
			}
			Point(5, 3);
			Require(main.Inspection.Refusal == "", "A refusal shows with no Tool picked.");
			Key(main, Godot.Key.T);
			Require(main.Inspection.Refusal.Contains("Pile"), $"Picking the Trap Tool over a Pile says '{main.Inspection.Refusal}'.");
			Point(3, 3);
			Require(main.Inspection.Refusal == "", "A tile that takes a Spike is refused.");
			Point(5, 3);
			Key(main, Godot.Key.Escape);
			Require(main.Inspection.Refusal == "", "Putting the Trap Tool away leaves its refusal up.");
		}
		finally
		{
			RemoveChild(main);
			main.Free();
		}
	}

	// A Spike firing puts a trap icon at its tile, which outlives the goblin it killed and shows its words in the hover.
	void IconCheck()
	{
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		var tile = s.TileIndex(10, 10, 0);
		var board = new EventIconBoard();

		board.Observe([new GoblinSpiked(0, tile)], s);
		var icon = board.OnTile(tile);
		Require(icon is { Kind: EventIconKind.Trap, Goblin: -1 } && board.Active.Count == 1, "A goblin on a Spike made no trap icon at the tile.");
		Require(icon!.Caption.Contains(GoblinNames.For(0)) && !icon.Line.Contains('{'), $"The trap icon reads '{icon.Caption}: {icon.Line}'.");

		s.GoblinDead[0] = 1;
		var view = new WarrenView { Sim = sim, Icons = board };
		var laid = view.LayoutIcons();
		view.Free();
		Require(laid.Count == 1 && laid[0].Rect.GetCenter().DistanceTo(new Vector2(10.5f, 10.5f) * WarrenView.CellSize) <= 2 * WarrenView.CellSize,
			"The trap icon is not drawn by its tile once its goblin is dead.");
		var seen = Inspector.Inspect(s, tile, board);
		Require(seen.Trap is { Kind: EventIconKind.Trap } trap && trap.Line == icon.Line, "The hover does not carry the trap icon's words.");

		var panel = new InspectorPanel();
		AddChild(panel);
		panel.Show(seen);
		Require(panel.FindChildren("TrapIncident", "HBoxContainer", recursive: true, owned: false).OfType<Control>().Single().Visible, "The panel hides the trap's words.");
		RemoveChild(panel);
		panel.Free();

		board.Advance(EventIconBoard.LifetimeSeconds);
		Require(board.OnTile(tile) is null, "The trap icon outlived its three seconds.");

		sim.Apply(new SummonHeroes());
		board.Observe([new HeroSpiked(1, tile)], s);
		Require(board.OnTile(tile)!.Caption.Contains("the Rogue"), $"A Hero's trap icon reads '{board.OnTile(tile)!.Caption}'.");
		Require(char.IsUpper(EventIcons.Line(EventIconKind.Trap, 0, "the Rogue", "")[0]), "A line opening with a Hero is not capitalised.");
	}

	// Marked, waiting, armed and spent Spikes each look their own way.
	async Task DrawCheck()
	{
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		s.GoblinCount = 1;
		Array.Clear(s.TileItems);
		s.Piles[s.TileIndex(1, 1, 0)] = 1;
		s.AddItems(s.TileIndex(1, 1, 0), Goblins.Sim.Material.Stone, 1);
		sim.RecheckReachability();
		(SpikeState State, int X)[] spikes = [(SpikeState.Marked, 4), (SpikeState.Armed, 6), (SpikeState.Spent, 8)];
		foreach (var (state, x) in spikes)
			s.Spikes[s.TileIndex(x, 4, 0)] = (byte)state;

		var before = SimJson.Serialize(sim);
		var image = await Render(sim);
		Require(SimJson.Serialize(sim) == before, "Drawing Spikes changed the sim.");

		// Whether a tile shows a Spike's art: nine in ten of the pixels the art fills, inside the Designation outline's reach.
		bool Shows(Image shot, int x, string file)
		{
			var art = ArtSampling.Load(file);
			var cell = new Rect2(x * WarrenView.CellSize, 4 * WarrenView.CellSize, WarrenView.CellSize, WarrenView.CellSize);
			var (filled, matched) = (0, 0);
			for (var py = 3; py < WarrenView.CellSize - 3; py++)
			for (var px = 3; px < WarrenView.CellSize - 3; px++)
			{
				var (ax, ay) = ((int)cell.Position.X + px, (int)cell.Position.Y + py);
				if (ArtSampling.Drawn(art, cell, ax, ay) is not { A: > 0.99f } colour)
					continue;
				filled++;
				if (IsNear(shot.GetPixel(ax, ay), colour))
					matched++;
			}
			return filled > 20 && matched * 10 >= filled * 9;
		}
		Color Outline(Image shot, int x) => shot.GetPixel(x * WarrenView.CellSize + 1, 4 * WarrenView.CellSize + 9);
		const string armed = "res://art/traps/spike-armed.png", spent = "res://art/traps/spike-spent.png";
		Require(Shows(image, 6, armed), "An armed Spike does not show its stakes.");
		Require(Shows(image, 8, spent) && !Shows(image, 8, armed), "A spent Spike looks like an armed one.");
		Require(IsNear(Outline(image, 4), WarrenView.DesignationColor), "A marked Spike has no Designation outline.");
		Require(!IsNear(Outline(image, 6), WarrenView.DesignationColor), "An armed Spike wears the Designation outline.");

		s.RemoveItems(s.TileIndex(1, 1, 0), Goblins.Sim.Material.Stone, 1);
		var waiting = await Render(sim);
		Require(IsNear(Outline(waiting, 4), WarrenView.UnreachableColor), "A Spike waiting for Stone is not greyed.");

		var captures = OS.GetEnvironment("GOBLINTOWN_CAPTURE_DIR");
		if (captures != "")
		{
			System.IO.Directory.CreateDirectory(captures);
			image.SavePng(System.IO.Path.Combine(captures, "spikes.png"));
		}
	}

	async Task<Image> Render(Simulation sim)
	{
		var size = new Vector2I(sim.State.Width * WarrenView.CellSize, sim.State.Height * WarrenView.CellSize);
		var viewport = new SubViewport { Size = size, RenderTargetUpdateMode = SubViewport.UpdateMode.Once };
		viewport.AddChild(new WarrenView { Sim = sim });
		AddChild(viewport);
		await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
		var image = viewport.GetTexture().GetImage();
		RemoveChild(viewport);
		viewport.Free();
		return image;
	}

	// A press on one cell and a release on another, through the same entry points the mouse uses.
	static void Drag(Main main, WarrenView view, MouseButton button, (int X, int Y) from, (int X, int Y) to)
	{
		Vector2 Centre((int X, int Y) cell) => view.ToGlobal(new Vector2((cell.X + 0.5f) * WarrenView.CellSize, (cell.Y + 0.5f) * WarrenView.CellSize));
		using var press = new InputEventMouseButton { ButtonIndex = button, Pressed = true, Position = Centre(from) };
		main._UnhandledInput(press);
		using var motion = new InputEventMouseMotion { Position = Centre(to) };
		main._Input(motion);
		using var release = new InputEventMouseButton { ButtonIndex = button, Pressed = false, Position = Centre(to) };
		main._Input(release);
	}

	static void Key(Main main, Godot.Key key)
	{
		using var input = new InputEventKey { Keycode = key, Pressed = true };
		main._UnhandledKeyInput(input);
	}

	static bool IsNear(Color a, Color b) => Math.Abs(a.R - b.R) < 0.03f && Math.Abs(a.G - b.G) < 0.03f && Math.Abs(a.B - b.B) < 0.03f;

	static void Require(bool condition, string message)
	{
		if (!condition)
			throw new Exception(message);
	}
}
