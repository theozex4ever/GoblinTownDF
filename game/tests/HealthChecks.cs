using System;
using System.Linq;
using Godot;
using Goblins.Sim;
using Material = Goblins.Sim.Material;

namespace AThousandGoblinsDeep;

/// <summary>
/// Checks how Health and death reach the player: the Warren summary, the Inspector, the Health bar and a map with no sign of the dead. The pixel
/// checks need a real renderer and are skipped, not passed, under --headless.
/// </summary>
public partial class HealthChecks : Node
{
	public override async void _Ready()
	{
		try
		{
			SummaryCheck();
			InspectorCheck();
			BarLayoutCheck();
			IconCheck();
			if (DisplayServer.GetName() == "headless")
			{
				GD.Print("Health checks: state and layout checks passed; the 2 pixel scenarios were SKIPPED, not passed: no renderer under --headless.");
				GetTree().Quit();
				return;
			}
			await BarPixelCheck();
			await DeadNotDrawnCheck();
			GD.Print("Health checks passed (summary, Inspector, bar layout, icon over the dead, 2 pixel scenarios).");
			GetTree().Quit();
		}
		catch (Exception error)
		{
			GD.PushError(error.ToString());
			GetTree().Quit(1);
		}
	}

	static void SummaryCheck()
	{
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		var panel = new SummaryPanel();
		var summary = new WarrenSummary();
		summary.Count(s);
		panel.Show(summary);
		Require(summary.Goblins == 7 && summary.Dead == 0, $"A new warren counts {summary.Goblins} goblins and {summary.Dead} dead.");
		Require(!panel.DeadLine.Visible, "The panel mentions the dead before anyone has died.");

		// A starving carrier and a craving goblin die.
		s.GoblinGrub[0] = 0;
		GoblinTasks.FinishPickUp(s, 0, Material.Stone);
		s.GoblinSleep[1] = 1;
		GoblinTasks.Die(s, 0, s.TileIndex(s.GoblinX[0], s.GoblinY[0], 0));
		GoblinTasks.Die(s, 1, -1);
		summary.Count(s);
		panel.Show(summary);

		Require(summary.Goblins == 5 && summary.Dead == 2, $"Two deaths of seven leave {summary.Goblins} goblins and {summary.Dead} dead.");
		var states = summary.Working + summary.Idle + summary.Craving + summary.Asleep;
		Require(states == 5 && summary.Craving == 0 && summary.Starving == 0, $"The dead are still counted by state: {states} in all, {summary.Craving} craving, {summary.Starving} Starving.");
		Require(summary.Loose(Material.Stone) == 1, $"The dead carrier's Stone counts {summary.Loose(Material.Stone)} times.");
		Require(panel.DeadLine.Visible && panel.DeadLine.Text.StartsWith("2 dead"), $"The panel says \"{panel.DeadLine.Text}\" of two dead.");
		panel.Free();
	}

	static void InspectorCheck()
	{
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		(s.GoblinX[0], s.GoblinY[0]) = (s.GoblinX[1], s.GoblinY[1]) = (3, 3);
		var tile = s.TileIndex(3, 3, 0);
		var full = Inspector.Inspect(s, tile).Goblins[1].Doing;
		Require(!full.Contains("Health"), $"A goblin in full health reads \"{full}\".");

		s.GoblinHealth[1] = 4;
		GoblinTasks.Die(s, 0, -1);
		var seen = Inspector.Inspect(s, tile);

		Require(seen.Goblins.Count == 1 && seen.Goblins[0].Title.StartsWith(GoblinNames.For(1)), "The Inspector lists the dead beside the living.");
		Require(seen.Doing == $"{full}. Health 4 of 10", $"A hurt goblin reads \"{seen.Doing}\".");
		Require(GoblinHover.GoblinAt(s, tile) == 1, "The hover finds the dead.");

		GoblinTasks.Die(s, 1, -1);
		var empty = Inspector.Inspect(s, tile);
		Require(empty.Goblins.Count == 0 && empty.Title == "Floor" && GoblinHover.GoblinAt(s, tile) == -1, $"A tile of dead goblins reads \"{empty.Title}\".");
	}

	static void BarLayoutCheck()
	{
		var cell = new Rect2(WarrenView.CellSize, WarrenView.CellSize, WarrenView.CellSize, WarrenView.CellSize);
		var bar = WarrenView.HealthBarRect(cell);
		var marker = cell.Grow(-3);
		Require(bar.Position.Y < marker.Position.Y && bar.Position.X >= cell.Position.X && bar.End.X <= cell.End.X, $"The bar {bar} is not above the goblin in {cell}.");
		Require(!bar.Intersects(WarrenView.PipRect(marker)), "The bar covers the craving pip.");
		foreach (var max in new[] { HealthRules.GruntHealth, HealthRules.BruteHealth })
		{
			var last = 0f;
			for (var health = 1; health <= max; health++)
			{
				var fill = WarrenView.HealthFillRect(bar, health, max);
				Require(fill.Size.X >= 1 && fill.Size.X >= last && bar.Encloses(fill), $"Health {health} of {max} fills {fill} of {bar}.");
				last = fill.Size.X;
			}
			Require(last == bar.Size.X, $"Full Health fills {last} of {bar.Size.X}.");
		}
	}

	// An Event icon made before a death has nobody to show over.
	static void IconCheck()
	{
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		var board = new EventIconBoard();
		board.Observe([new ShirkStarted(0)], s);
		var view = new WarrenView { Sim = sim, Icons = board };
		Require(view.LayoutIcons().Count == 1, "The living goblin has no Event icon.");
		GoblinTasks.Die(s, 0, -1);
		Require(view.LayoutIcons().Count == 0, "An Event icon hangs over the dead.");
		view.Free();
	}

	// One goblin on open Surface, craving nothing.
	static Simulation Lone()
	{
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		s.GoblinCount = 1;
		(s.GoblinX[0], s.GoblinY[0]) = (10, 10);
		(s.GoblinGrub[0], s.GoblinGrog[0], s.GoblinSleep[0]) = (100, 100, 100);
		return sim;
	}

	async System.Threading.Tasks.Task BarPixelCheck()
	{
		var sim = Lone();
		var s = sim.State;
		var bar = WarrenView.HealthBarRect(new Rect2(10 * WarrenView.CellSize, 10 * WarrenView.CellSize, WarrenView.CellSize, WarrenView.CellSize));
		var y = (int)bar.Position.Y + 1;
		var left = (int)bar.Position.X;
		var right = (int)bar.End.X - 1;

		var healthy = await Render(sim);
		Require(!IsNear(healthy.GetPixel(left, y), WarrenView.HealthColor) && !IsNear(healthy.GetPixel(right, y), WarrenView.HealthBackColor),
			"A goblin in full health wears a Health bar.");

		s.GoblinHealth[0] = 5;
		var hurt = await Render(sim);
		Require(IsNear(hurt.GetPixel(left, y), WarrenView.HealthColor), $"The hurt goblin's bar is {hurt.GetPixel(left, y)} at its left end.");
		Require(IsNear(hurt.GetPixel(right, y), WarrenView.HealthBackColor), $"Half the Health shows {hurt.GetPixel(right, y)} at the bar's right end.");

		s.GoblinZ[0] = 1;
		var below = await Render(sim);
		Require(!IsNear(below.GetPixel(left, y), WarrenView.HealthColor), "A goblin on another level wears a Health bar here.");
	}

	// The dead leave no body, mark, pip or bar: the map is pixel for pixel the map with no goblin at all.
	async System.Threading.Tasks.Task DeadNotDrawnCheck()
	{
		var sim = Lone();
		var s = sim.State;
		s.GoblinCount = 0;
		var bare = await Render(sim);
		var bareBelow = await Render(sim, viewZ: 1);

		s.GoblinCount = 1;
		(s.GoblinGrub[0], s.GoblinSleep[0]) = (0, 1);
		GoblinTasks.Die(s, 0, -1);
		var dead = await Render(sim);
		var deadBelow = await Render(sim, viewZ: 1);

		Require(bare.GetData().AsSpan().SequenceEqual(dead.GetData()), "The dead goblin still draws on its level.");
		Require(bareBelow.GetData().AsSpan().SequenceEqual(deadBelow.GetData()), "The dead goblin still draws on the level below.");
	}

	async System.Threading.Tasks.Task<Image> Render(Simulation sim, int viewZ = 0)
	{
		var size = new Vector2I(sim.State.Width * WarrenView.CellSize, sim.State.Height * WarrenView.CellSize);
		var viewport = new SubViewport { Size = size, RenderTargetUpdateMode = SubViewport.UpdateMode.Once };
		viewport.AddChild(new WarrenView { Sim = sim, ViewZ = viewZ });
		AddChild(viewport);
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
			throw new InvalidOperationException(message);
	}
}
