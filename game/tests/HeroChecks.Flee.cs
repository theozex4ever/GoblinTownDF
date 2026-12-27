using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Goblins.Sim;
using Material = Goblins.Sim.Material;

namespace AThousandGoblinsDeep;

/// <summary>Grunts running from Heroes through the bridge: what the Inspector and the Warren summary say, and the map's marks.</summary>
public partial class HeroChecks
{
	const int Runner = 0;

	// One Grunt on (10, 10) with a Stone in hand, and the Cleric standing alone to its east.
	static Simulation FleeScene(bool boxedIn)
	{
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		s.GoblinCount = 1;
		Array.Clear(s.TileItems);
		(s.GoblinX[Runner], s.GoblinY[Runner]) = (10, 10);
		(s.GoblinGrub[Runner], s.GoblinGrog[Runner], s.GoblinSleep[Runner]) = (100, 100, 100);
		if (boxedIn)
			foreach (var (x, y) in new[] { (9, 10), (10, 9), (10, 11) })
				s.TileKinds[s.TileIndex(x, y, 0)] = (byte)TileKind.Solid;
		sim.RecheckReachability();
		sim.Apply(new SummonHeroes());
		HeroSystem.Damage(s, Knight, 100);
		HeroSystem.Damage(s, Rogue, 100);
		s.HeroTile[Cleric] = s.TileIndex(boxedIn ? 11 : 13, 10, 0);
		return sim;
	}

	static Inspection ReadRunner(SimState s) => Inspector.Inspect(s, s.TileIndex(s.GoblinX[Runner], s.GoblinY[Runner], 0));

	// The Inspector names what a Grunt is running from, and the summary does not count it as working.
	void FleeReadingCheck()
	{
		var sim = FleeScene(boxedIn: false);
		var s = sim.State;
		GoblinTasks.FinishPickUp(s, Runner, Material.Stone);
		Require(sim.Advance(0.1) == 1, "The sim did not tick.");
		var reading = ReadRunner(s).Goblins.Single();
		Require(reading is { Fleeing: true, Cornered: false, Doing: "Legging it from the Cleric, still clutching the stone" } && reading.Note.Contains("tactical"),
			$"A fleeing Grunt reads '{reading.Doing}' and '{reading.Note}'.");
		var summary = new WarrenSummary();
		summary.Count(s);
		Require(summary.Idle == 1 && summary.Working == 0, $"A fleeing Grunt is counted {summary.Idle} idle and {summary.Working} working.");

		// Safe again, it stands and pants for a while, still marked as fleeing.
		s.HeroTile[Cleric] = s.TileIndex(28, 28, 0);
		Require(sim.Advance(0.1) == 1, "The sim did not tick.");
		reading = ReadRunner(s).Goblins.Single();
		Require(reading is { Fleeing: true, Doing: "Catching its breath behind nothing in particular" } && reading.Note.Contains("knees"),
			$"A Grunt catching its breath reads '{reading.Doing}' and '{reading.Note}'.");

		var boxed = FleeScene(boxedIn: true);
		Require(boxed.Advance(0.1) == 1, "The sim did not tick.");
		reading = ReadRunner(boxed.State).Goblins.Single();
		Require(reading is { Cornered: true, Fleeing: false } && reading.Doing.StartsWith("Cornered by the Cleric, and punching upwards") && reading.Note.Contains("fist"),
			$"A cornered Grunt reads '{reading.Doing}' and '{reading.Note}'.");

		var panel = new InspectorPanel();
		AddChild(panel);
		panel.Show(ReadRunner(boxed.State));
		Require(panel.EntryCount == 1, "The cornered Grunt is not shown.");
		RemoveChild(panel);
		panel.Free();
	}

	// The ring and its "!", or "!!", in the colour of each state.
	async Task FleeDrawCheck()
	{
		const int cell = WarrenView.CellSize;
		var marker = new Rect2(10 * cell + 3, 10 * cell + 3, cell - 6, cell - 6);
		foreach (var cornered in new[] { false, true })
		{
			var sim = FleeScene(boxedIn: cornered);
			Require(sim.Advance(0.1) == 1, "The sim did not tick.");
			var color = cornered ? WarrenView.CorneredColor : WarrenView.FleeColor;
			var image = await Render(sim);
			bool Marked(int index)
			{
				var stroke = WarrenView.FleeMarkRect(marker, index);
				return IsNear(image.GetPixel((int)stroke.Position.X, (int)stroke.Position.Y + 1), color);
			}
			Require(Marked(0), $"A {(cornered ? "cornered" : "fleeing")} Grunt wears no \"!\".");
			Require(Marked(1) == cornered, "Only a cornered Grunt wears a second \"!\".");
			Require(IsNear(image.GetPixel((int)marker.End.X + 1, (int)marker.GetCenter().Y), color), "There is no ring of the state's colour.");
			if (OS.GetEnvironment("GOBLINTOWN_CAPTURE_DIR") is { Length: > 0 } dir)
			{
				System.IO.Directory.CreateDirectory(dir);
				image.SavePng(System.IO.Path.Combine(dir, cornered ? "cornered.png" : "fleeing.png"));
			}
		}
	}
}
