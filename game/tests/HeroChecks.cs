using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Goblins.Sim;
using Material = Goblins.Sim.Material;

namespace AThousandGoblinsDeep;

/// <summary>
/// The Heroes through the bridge: the summon key, the Party coming on its own, the hover and the Inspector panel, and how the map draws them. The pixel
/// checks need a real renderer: under --headless they are reported as skipped, not passed.
/// </summary>
public partial class HeroChecks : Node
{
	const int Knight = 0, Rogue = 1, Cleric = 2;

	public override async void _Ready()
	{
		try
		{
			SummonKeyCheck();
			await ArrivalCheck(new Vector2I(1280, 720));
			await ArrivalCheck(new Vector2I(1152, 660));
			HoverCheck();
			PanelCheck();
			IncidentHoverCheck();
			SackCheck();
			BruteTargetCheck();
			NerveCheck();
			BodyLayoutCheck();
			SharedTileCheck();
			FleeReadingCheck();

			if (DisplayServer.GetName() == "headless")
			{
				GD.Print("Hero checks: key, hover and layout checks passed; the pixel scenarios were SKIPPED, not passed: no renderer under --headless.");
				GetTree().Quit();
				return;
			}

			await DrawCheck();
			await FleeDrawCheck();
			GD.Print("Hero checks passed (key, hover, layout, pixels).");
			GetTree().Quit();
		}
		catch (Exception error)
		{
			GD.PushError(error.ToString());
			GetTree().Quit(1);
		}
	}

	// I brings the Party at once, even while paused, and only one.
	void SummonKeyCheck()
	{
		WithPausedMain((main, view, sim) =>
		{
			var s = sim.State;
			Require(s.HeroCount == 0, "A new warren started with Heroes.");
			Key(main, Godot.Key.I);
			Require(s.HeroCount == 3, $"I brought {s.HeroCount} Heroes, not a Party of 3.");
			Require(s.Paused && s.Tick == 0, "Summoning ran the clock.");
			var tiles = s.HeroTile.ToArray();
			Key(main, Godot.Key.I);
			Require(s.HeroCount == 3 && s.HeroTile.SequenceEqual(tiles), "A second summons brought more Heroes.");
		});
	}

	// A provisioned warren draws the Party with no summon key: the warning line, then the banner and Speed 1×, with the clock
	// running and the view left alone. Both lines fit the hanging sign, over the pause cue.
	async Task ArrivalCheck(Vector2I size)
	{
		var viewport = new SubViewport { Size = size };
		AddChild(viewport);
		var main = new Main();
		viewport.AddChild(main);
		// Only this check drives the clock, so a slow frame cannot move the run on.
		main.SetProcess(false);
		try
		{
			var view = main.View;
			var sim = view.Sim!;
			var s = sim.State;
			// The warren as a player would have it: Grub and Grog stored on Piles. No goblins, so nothing is eaten on the way.
			s.GoblinCount = 0;
			Array.Clear(s.TileItems);
			const int piles = (HeroRules.LureUnits + SimState.PileCapacity - 1) / SimState.PileCapacity;
			sim.Apply(new PaintPile(0, 4, 4, 3 + piles, 4));
			for (var i = 0; i < piles; i++)
				s.AddItems(s.TileIndex(4 + i, 4, 0), i % 2 == 0 ? Goblins.Sim.Material.Grub : Goblins.Sim.Material.Grog,
					Math.Min(SimState.PileCapacity, HeroRules.LureUnits - i * SimState.PileCapacity));
			sim.RecheckReachability();
			Key(main, Godot.Key.Key4);
			await Settle();

			var level = main.Hud.DepthText;
			var origin = view.GlobalPosition;
			var (position, scale) = (view.Position, view.Scale);
			var others = main.Hud.Pieces.Where(piece => piece.Visible).ToList();
			Require(main.Hud.NewsBanner.Text == "", $"A new warren already has news: '{main.Hud.NewsBanner.Text}'.");

			// One tick at 4×: the warning.
			main._Process(0.025);
			await Settle();
			Require(main.Hud.NewsBanner.Text == NewsSign.WarningLine && s.HeroCount == 0, $"The first tick of a full larder reads '{main.Hud.NewsBanner.Text}'.");
			Require(s.Speed == 4, "The warning slowed the game.");
			Fits(main.Hud.NewsBanner, NewsSign.WarningLine, size);
			await Capture(viewport, $"warning-{size.X}");

			// Paused, the warning and the pause cue are both whole.
			Key(main, Godot.Key.Space);
			await Settle();
			Require(main.Hud.NewsBanner.Text == NewsSign.WarningLine && main.Hud.PausedBanner.Text == NewsSign.PausedLine, "Pausing hid the warning or the pause cue.");
			Fits(main.Hud.NewsBanner, NewsSign.WarningLine, size);
			Fits(main.Hud.PausedBanner, NewsSign.PausedLine, size);
			var sign = main.Hud.NewsBanner.GetParent().GetParent<Control>().GetGlobalRect();
			Require(sign.Position.Y >= 0 && sign.End.Y == NewsSign.Foot && view.GlobalPosition == origin, $"With two lines the sign hangs at {sign}, not from the top of the screen to {NewsSign.Foot}, or the map moved.");
			Require(others.All(piece => !piece.GetGlobalRect().Intersects(sign)), $"The sign {sign} covers another piece of the HUD.");
			Key(main, Godot.Key.Space);

			// Up to the last tick before arrival, the warning holds even with the larder emptied.
			Array.Clear(s.TileItems);
			sim.RecheckReachability();
			for (var tick = 0; tick < HeroRules.WarningTicks - 1; tick++)
				main._Process(0.025);
			Require(main.Hud.NewsBanner.Text == NewsSign.WarningLine && s.HeroCount == 0 && s.Speed == 4, $"One tick early, the sign reads '{main.Hud.NewsBanner.Text}'.");
			main._Process(0.025);
			await Settle();
			Require(s.HeroCount == 3 && main.Hud.NewsBanner.Text == NewsSign.ArrivalLine, $"The Party's arrival reads '{main.Hud.NewsBanner.Text}'.");
			Require(s.Speed == 1 && !s.Paused, $"On arrival the game is at {s.Speed}×, paused {s.Paused}.");
			var speeds = main.FindChildren("Speed?", nameof(Button), recursive: true, owned: false).Cast<Button>().ToList();
			Require(speeds.Count == 3 && speeds.Single(button => button.ButtonPressed).Name == "Speed1", "The time plate does not show Speed 1×.");
			Require(main.Hud.DepthText == level && view.GlobalPosition == origin && view.Position == position && view.Scale == scale, "The arrival moved the view.");
			Fits(main.Hud.NewsBanner, NewsSign.ArrivalLine, size);
			await Capture(viewport, $"arrival-{size.X}");

			// A save taken now shows the banner again, and no second Party comes.
			var loaded = SimJson.Deserialize(SimJson.Serialize(sim));
			var hung = new NewsSign();
			hung.Show(loaded.State);
			Require(hung.News.Text == NewsSign.ArrivalLine, "A loaded save lost the arrival line.");
			hung.Free();

			// The banner goes once no Hero is up.
			for (var h = 0; h < s.HeroCount; h++)
				HeroSystem.Damage(s, h, 100);
			Key(main, Godot.Key.Space);
			Require(main.Hud.NewsBanner.Text == "" && main.Hud.PausedBanner.Text == NewsSign.PausedLine, $"With every Hero Downed the sign still reads '{main.Hud.NewsBanner.Text}'.");
			await Settle();
			var report = main.Hud.NewsBanner.GetParent().GetNode<Label>("InvasionReport");
			var loot = main.Hud.NewsBanner.GetParent().GetNode<Label>("InvasionLoot");
			Require(report.Text == "Goblins lost 0 · Downed 3 · Routed 1" && loot.Text == "PAUSED · Loot · 0 lost · 0 spilled",
				$"The invasion report reads '{report.Text}' and '{loot.Text}'.");
			Fits(report, report.Text, size);
			Fits(loot, loot.Text, size);
			var reportRect = report.GetParent().GetParent<Control>().GetGlobalRect();
			Require(others.All(piece => !piece.GetGlobalRect().Intersects(reportRect)), $"The invasion report {reportRect} covers another piece of the HUD.");
		}
		finally
		{
			RemoveChild(viewport);
			viewport.Free();
		}
	}

	static void Fits(Label label, string line, Vector2I size)
	{
		var rect = label.GetGlobalRect();
		var width = label.GetThemeFont("font").GetStringSize(line, HorizontalAlignment.Left, -1, label.GetThemeFontSize("font_size")).X;
		Require(label.IsVisibleInTree() && rect.Size.X >= width && rect.End.X <= size.X + 0.5f && rect.Position.Y >= 0,
			$"'{line}' is clipped or off screen at {size.X}x{size.Y}: {rect}, and the line needs {width} px.");
	}

	async Task Settle()
	{
		for (var frame = 0; frame < 3; frame++)
			await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
	}

	static async Task Capture(SubViewport viewport, string name)
	{
		var captures = OS.GetEnvironment("GOBLINTOWN_CAPTURE_DIR");
		if (captures == "" || DisplayServer.GetName() == "headless")
			return;
		viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
		await viewport.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
		System.IO.Directory.CreateDirectory(captures);
		viewport.GetTexture().GetImage().SavePng(System.IO.Path.Combine(captures, $"{name}.png"));
	}

	// Hovering a Hero shows its class, goal and Health, beside any goblin sharing the tile.
	void HoverCheck()
	{
		WithPausedMain((main, view, sim) =>
		{
			var s = sim.State;
			var (x, y) = (5, 5);
			Move(main, view, x, y);
			Key(main, Godot.Key.I);
			Require(main.Inspection.Heroes.Count == 0, "A Hero was read on an empty tile.");

			// A still pointer over the Knight's arrival tile reads it at once, though the warren is paused.
			var (kx, ky) = (s.HeroTile[Knight] % s.Width, s.HeroTile[Knight] / s.Width);
			Move(main, view, kx, ky);
			var reading = main.Inspection.Heroes.Single();
			Require(reading is { Class: HeroClass.Knight, Title: "Knight, Hero", Health: 30, MaxHealth: 30 }, $"The Knight reads as {reading}.");
			Require(reading.Goal.Contains("goblin"), $"The Knight's goal reads '{reading.Goal}'.");
			Require(main.Inspection.Title == "Knight, Hero" && main.Inspection.Doing == reading.Goal, "A Hero's tile is not headed by the Hero.");

			s.HeroTile[Rogue] = s.HeroTile[Cleric] = s.TileIndex(x, y, 0);
			HeroSystem.Damage(s, Rogue, 6);
			Move(main, view, x, y);
			var heroes = main.Inspection.Heroes;
			Require(heroes.Count == 2 && heroes[0].Class == HeroClass.Rogue && heroes[1].Class == HeroClass.Cleric, "Two Heroes on a tile were not both read, in order.");
			Require(heroes[0].Health == 9 && heroes[0].Goal.Contains("Pile"), $"The Rogue reads as {heroes[0]}.");
			Require(heroes[1].Goal.Contains("Rogue") && heroes[1].Goal.Contains("hurt"), $"The Cleric's goal reads '{heroes[1].Goal}'.");

			HeroSystem.Damage(s, Rogue, 100);
			Move(main, view, x, y);
			Require(main.Inspection.Heroes[0].Goal.StartsWith("Downed") && main.Inspection.Heroes[0].Health == 0, "A Downed Rogue does not read as Downed.");

			(s.GoblinX[0], s.GoblinY[0]) = (x, y);
			Move(main, view, x, y);
			Require(main.Inspection.Goblins.Count == 1 && main.Inspection.Heroes.Count == 2, "A goblin and Heroes on one tile are not all read.");
		});
	}

	// What happens to a Hero shows in its hover, through Main: the live icon's words under the Hero's own, gone when the icon is.
	void IncidentHoverCheck()
	{
		WithPausedMain((main, view, sim) =>
		{
			var s = sim.State;
			Key(main, Godot.Key.I);
			var (x, y) = (s.HeroTile[Cleric] % s.Width, s.HeroTile[Cleric] / s.Width);
			Move(main, view, x, y);
			Require(main.Inspection.Heroes.Single().Incident is null, "A Hero reads as wearing an icon before anything happened to it.");

			main.Icons.Observe([new HeroHealed(Healer: Cleric, Healed: Cleric, Amount: 3)], s);
			Move(main, view, x, y);
			var words = main.Inspection.Heroes.Single().Incident;
			Require(words is { Kind: EventIconKind.HeroHealed, Caption: "The Cleric, mended by itself" } && words.Value.Line.Length > 0, $"The Cleric's hover reads {words}.");

			// The icon is gone after three seconds, and the Hero's hover with it.
			main.Icons.Advance(EventIconBoard.LifetimeSeconds);
			Move(main, view, x, y);
			Require(main.Inspection.Heroes.Single().Incident is null, "A Hero's words outlived its icon.");
		});
	}

	// The Inspector panel shows one entry per Hero, with no tile heading over them, and puts them away again.
	void PanelCheck()
	{
		var panel = new InspectorPanel();
		AddChild(panel);
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		sim.Apply(new SummonHeroes());
		HeroSystem.Damage(s, Knight, 12);

		panel.Show(Inspector.Inspect(s, s.HeroTile[Knight]));
		var entry = panel.HeroEntries.Single();
		Require(entry.Visible && entry.Text.Title == "Knight, Hero" && entry.Text.Health == "Health 18 of 30", $"The Knight's entry reads {entry.Text}.");
		var portrait = entry.FindChildren("*", "VBoxContainer", recursive: true, owned: false).OfType<Portrait>().Single();
		Require(portrait.Sprite == HeroSprites.Of(HeroClass.Knight, 0), "The Knight's portrait is not the Knight's own sprite.");
		var labels = panel.GetChildren().OfType<Label>().Where(label => label.Visible).Select(label => label.Text).ToList();
		Require(!labels.Contains("Knight, Hero") && !labels.Contains(entry.Text.Goal), "The Hero's title or goal is shown twice.");

		panel.Show(Inspector.Inspect(s, s.TileIndex(5, 5, 0)));
		Require(!panel.HeroEntries.Any(), "A Hero's entry stayed after the cursor left.");
		RemoveChild(panel);
		panel.Free();
	}

	// The Rogue's sack reads on hover, in the panel too; what it takes leaves the Warren summary's stored counts; no other Hero has one.
	void SackCheck()
	{
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		s.GoblinCount = 0;
		Array.Clear(s.TileItems);
		var pile = s.TileIndex(5, 5, 0);
		sim.Apply(new PaintPile(0, 5, 5, 5, 5));
		s.AddItems(pile, Material.Grub, 20);
		s.AddItems(pile, Material.Grog, 3);
		sim.RecheckReachability();
		sim.Apply(new SummonHeroes());
		s.HeroTile[Rogue] = pile;

		var panel = new InspectorPanel();
		AddChild(panel);
		var summary = new WarrenSummary();
		var rogue = HeroReadings.At(s, pile).Single();
		Require(rogue.Sack.StartsWith("Sack: nothing"), $"An empty sack reads '{rogue.Sack}'.");

		// On the Pile with its first step, on tick 3; then a unit every 5 ticks: three Grog and a Grub in twenty.
		for (var tick = 0; tick < 23; tick++)
			Require(sim.Advance(0.1) == 1, "The sim did not tick.");
		summary.Count(s);
		Require(summary.Stored(Material.Grog) == 0 && summary.Stored(Material.Grub) == 19,
			$"The summary stores {summary.Stored(Material.Grog)} Grog and {summary.Stored(Material.Grub)} Grub after four were taken.");
		Require(summary.Loose(Material.Grog) == 0 && summary.Loose(Material.Grub) == 0, "Stolen units are counted as loose.");
		rogue = HeroReadings.At(s, pile).Single();
		Require(rogue.Sack == "Sack: 3 Grog and 1 Grub, out of 10.", $"The sack reads '{rogue.Sack}'.");
		Require(rogue.Goal.Contains("Filling"), $"A looting Rogue's goal reads '{rogue.Goal}'.");

		panel.Show(Inspector.Inspect(s, pile));
		var entry = panel.HeroEntries.Single();
		Require(entry.Sack == rogue.Sack, $"The panel's sack line reads '{entry.Sack}'.");
		var knightTile = s.HeroTile[Knight];
		panel.Show(Inspector.Inspect(s, knightTile));
		// The Cleric may have caught the Knight up.
		Require(panel.HeroEntries.Single(e => e.Text.Title == "Knight, Hero").Sack == ""
			&& HeroReadings.At(s, knightTile).Single(h => h.Class == HeroClass.Knight).Sack == "", "The Knight has a sack.");

		HeroSystem.Damage(s, Rogue, 100);
		Require(sim.Advance(0.1) == 1, "The sim did not tick.");
		rogue = HeroReadings.At(s, pile).Single();
		Require(rogue.Sack.StartsWith("Sack: nothing"), $"A spilled sack reads '{rogue.Sack}'.");
		summary.Count(s);
		Require(summary.Loose(Material.Grog) == 3 && summary.Loose(Material.Grub) == 1, "The spilled sack is not counted as loose.");
		RemoveChild(panel);
		panel.Free();
	}

	// The Inspector names the Hero a Brute is after, on the way there, in reach and once that Hero has fallen.
	void BruteTargetCheck()
	{
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		const int brute = 5;
		sim.Apply(new SummonHeroes());
		HeroSystem.Damage(s, Knight, 100);
		HeroSystem.Damage(s, Rogue, 100);
		// The Cleric stands alone, well away, with no one to walk after.
		s.HeroTile[Cleric] = s.TileIndex(25, 25, 0);
		sim.RecheckReachability();

		GoblinReading Read() => Inspector.Inspect(s, s.TileIndex(s.GoblinX[brute], s.GoblinY[brute], s.GoblinZ[brute])).Goblins
			.Single(goblin => goblin.Title.StartsWith(GoblinNames.For(brute)));

		Require(sim.Advance(0.1) == 1, "The sim did not tick.");
		var reading = Read();
		Require(reading.Doing == "Stomping off to hit the Cleric" && reading.Note.Contains("hitting"), $"A Brute on its way reads '{reading.Doing}' and '{reading.Note}'.");

		s.HeroTile[Cleric] = s.TileIndex(s.GoblinX[brute], s.GoblinY[brute], s.GoblinZ[brute]);
		Require(Read().Doing == "Hitting the Cleric, with conviction", $"A Brute in reach reads '{Read().Doing}'.");

		var panel = new InspectorPanel();
		AddChild(panel);
		panel.Show(Inspector.Inspect(s, s.HeroTile[Cleric]));
		Require(panel.EntryCount > 0 && panel.HeroEntries.Count() == 1, "The Brute and its Hero are not both shown.");
		RemoveChild(panel);
		panel.Free();

		HeroSystem.Damage(s, Cleric, 100);
		Require(Read().Doing == "Looking round for someone else to hit", $"A Brute whose Hero has fallen reads '{Read().Doing}'.");
	}

	// Hovering shows a Hero's Nerve, in the panel too, and a fleeing Hero reads as one.
	void NerveCheck()
	{
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		s.GoblinCount = 0;
		sim.Apply(new SummonHeroes());
		var panel = new InspectorPanel();
		AddChild(panel);
		var tile = s.HeroTile[Knight];

		Require(HeroReadings.At(s, tile).Single().Nerve == NerveRules.Max, "A fresh Knight does not read with all its Nerve.");
		HeroSystem.Damage(s, Rogue, 100);
		panel.Show(Inspector.Inspect(s, tile));
		var entry = panel.HeroEntries.Single();
		// The Cleric, beside it, halves the 100.
		Require(entry.Nerve == "Nerve 50 of 100", $"The Knight's Nerve reads '{entry.Nerve}'.");
		Require(!entry.Text.Goal.StartsWith("Fleeing"), "A Knight with Nerve left reads as fleeing.");

		s.HeroNerve[Knight] = 0;
		s.HeroState[Knight] = (byte)HeroState.Leaving;
		panel.Show(Inspector.Inspect(s, tile));
		entry = panel.HeroEntries.Single();
		Require(entry.Nerve == "Nerve 0 of 100" && entry.Text.Goal.StartsWith("Fleeing"), $"A routed Knight reads '{entry.Nerve}', '{entry.Text.Goal}'.");
		s.HeroState[Cleric] = (byte)HeroState.Leaving;
		var cleric = HeroReadings.At(s, s.HeroTile[Cleric]).Single();
		Require(cleric.Goal.StartsWith("Going home"), $"A Cleric merely going home reads '{cleric.Goal}'.");
		RemoveChild(panel);
		panel.Free();
	}

	// Heroes sharing a tile stand apart with their own bars, and a Downed one lies flat.
	static void BodyLayoutCheck()
	{
		for (var count = 2; count <= 3; count++)
		for (var slot = 1; slot < count; slot++)
		{
			var left = WarrenView.HeroBodyRect(4, 4, slot - 1, count, downed: false);
			var right = WarrenView.HeroBodyRect(4, 4, slot, count, downed: false);
			Require(!right.Intersects(left), $"{count} Heroes on a tile hide one another.");
			Require(!WarrenView.HeroBarRect(4, 4, slot - 1).Intersects(WarrenView.HeroBarRect(4, 4, slot)), "Health bars on one tile overlap.");
		}
		var up = WarrenView.HeroBodyRect(4, 4, 0, 1, downed: false);
		var down = WarrenView.HeroBodyRect(4, 4, 0, 1, downed: true);
		Require(down.Size.X > down.Size.Y && down.Position.Y > up.Position.Y, "A Downed Hero is not laid flat.");
	}

	// A Hero on a goblin's tile stands aside: the goblin's face, pip and Health bar stay in view, on the map's east and top edges too.
	static void SharedTileCheck()
	{
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		var map = new Rect2(0, 0, s.Width * WarrenView.CellSize, s.Height * WarrenView.CellSize);
		foreach (var (x, y) in new[] { (5, 5), (5, 0), (s.Width - 1, 5), (s.Width - 1, 0), (0, s.Height - 1) })
		{
			(s.GoblinX[0], s.GoblinY[0]) = (x, y);
			var aside = WarrenView.HeroAsideAt(s, s.TileIndex(x, y, 0));
			Require(aside == (x == s.Width - 1 ? -1 : 1), $"A Hero on a goblin at ({x},{y}) steps {aside}.");
			var cell = new Rect2(x * WarrenView.CellSize, y * WarrenView.CellSize, WarrenView.CellSize, WarrenView.CellSize);
			var face = cell.Grow(-5);
			var goblinBar = WarrenView.HealthBarRect(cell);
			for (var count = 1; count <= 3; count++)
			for (var slot = 0; slot < count; slot++)
			{
				var body = WarrenView.HeroBodyRect(x, y, slot, count, downed: false, aside);
				var bar = WarrenView.HeroBarRect(x, y, slot, aside);
				Require(!body.Intersects(face), $"Hero {slot} of {count} at ({x},{y}) covers the goblin's face.");
				Require(map.Encloses(bar) && !bar.Intersects(goblinBar), $"Hero {slot}'s bar {bar} at ({x},{y}) is off the map or over the goblin's.");
				if (count == 1)
					Require(map.Encloses(body), $"A lone Hero's body {body} at ({x},{y}) leaves the map.");
			}
		}
		Require(WarrenView.HeroAsideAt(s, s.TileIndex(20, 20, 0)) == 0, "A Hero steps aside from nobody.");
		s.GoblinDead[0] = 1;
		Require(WarrenView.HeroAsideAt(s, s.TileIndex(s.GoblinX[0], s.GoblinY[0], 0)) == 0, "A Hero steps aside from the dead.");
	}

	async Task DrawCheck()
	{
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		s.GoblinCount = 0;
		Array.Clear(s.TileItems);
		sim.Apply(new SummonHeroes());
		(int X, int Y)[] at = [(4, 4), (8, 4), (12, 4)];
		for (var h = 0; h < 3; h++)
			s.HeroTile[h] = s.TileIndex(at[h].X, at[h].Y, 0);
		HeroSystem.Damage(s, Rogue, 5);
		HeroSystem.Damage(s, Cleric, 100);
		// The Cleric's fall breaks the other two; this is about how a steady Hero is drawn.
		foreach (var h in new[] { Knight, Rogue })
			(s.HeroNerve[h], s.HeroState[h]) = (NerveRules.Max, (byte)HeroState.Visiting);
		var before = SimJson.Serialize(sim);
		var image = await Render(sim);
		Require(SimJson.Serialize(sim) == before, "Drawing Heroes changed the sim.");

		// Each Hero's sprite, in the look its index picks; a Downed one no longer stands.
		bool Shows(Image shot, HeroClass heroClass, int hero, int tileX, int aside = 0) =>
			ArtSampling.ShowsHero(shot, heroClass, hero, WarrenView.HeroSpriteRect(tileX, 4, 0, 1, aside));
		Require(Shows(image, HeroClass.Knight, Knight, 4), "The Knight is not drawn.");
		Require(Shows(image, HeroClass.Rogue, Rogue, 8), "The Rogue is not drawn.");
		Require(!Shows(image, HeroClass.Cleric, Cleric, 12), "A Downed Cleric still stands.");

		// The bar: none at full Health, part filled below it, empty when Downed.
		bool Bar(Image shot, int tileX, int px, Color color)
		{
			var bar = WarrenView.HeroBarRect(tileX, 4, 0);
			return IsNear(shot.GetPixel((int)bar.Position.X + px, (int)bar.Position.Y + 1), color);
		}
		Require(!Bar(image, 4, 1, WarrenView.HealthBarColor) && !Bar(image, 4, 1, WarrenView.HealthBarBackColor), "A Hero at full Health wears a bar.");
		Require(Bar(image, 8, 1, WarrenView.HealthBarColor) && Bar(image, 8, 12, WarrenView.HealthBarBackColor), "The Rogue's bar does not show two thirds Health.");
		Require(Bar(image, 12, 1, WarrenView.HealthBarBackColor), "A Downed Hero's bar is not empty.");

		// On a goblin's tile the Knight is drawn beside it, and the goblin's middle shows as it does alone.
		s.GoblinCount = 1;
		(s.GoblinX[0], s.GoblinY[0], s.GoblinZ[0]) = (4, 4, 0);
		(s.GoblinGrub[0], s.GoblinGrog[0], s.GoblinSleep[0]) = (100, 100, 100);
		var shared = await Render(sim);
		var knight = s.HeroTile[Knight];
		s.HeroTile[Knight] = s.TileIndex(20, 20, 0);
		var alone = await Render(sim);
		s.HeroTile[Knight] = knight;
		var middle = new Vector2I(4 * WarrenView.CellSize + 9, 4 * WarrenView.CellSize + 9);
		Require(IsNear(shared.GetPixelv(middle), alone.GetPixelv(middle)), "A Hero on a goblin's tile hides the goblin.");
		Require(Shows(shared, HeroClass.Knight, Knight, 4, aside: 1), "The Knight beside a goblin is not drawn.");
		if (OS.GetEnvironment("GOBLINTOWN_CAPTURE_DIR") is { Length: > 0 } dir)
		{
			System.IO.Directory.CreateDirectory(dir);
			shared.SavePng(System.IO.Path.Combine(dir, "hero-on-goblin.png"));
		}
		s.GoblinCount = 0;

		// A fleeing Hero is ringed; the same Hero walking home is not.
		var ring = WarrenView.RoutedRingRect(WarrenView.HeroBodyRect(4, 4, 0, 1, false));
		bool Ringed(Image shot) => IsNear(shot.GetPixel((int)ring.Position.X, (int)ring.GetCenter().Y), WarrenView.RoutedColor);
		s.HeroState[Knight] = (byte)HeroState.Leaving;
		Require(!Ringed(await Render(sim)), "A Hero walking home is drawn as fleeing.");
		s.HeroNerve[Knight] = 0;
		var fleeing = await Render(sim);
		Require(Ringed(fleeing), "A fleeing Hero looks like any other.");
		Require(Shows(fleeing, HeroClass.Knight, Knight, 4), "A fleeing Knight is not drawn as itself.");
		if (OS.GetEnvironment("GOBLINTOWN_CAPTURE_DIR") is { Length: > 0 } captureDir)
		{
			System.IO.Directory.CreateDirectory(captureDir);
			fleeing.SavePng(System.IO.Path.Combine(captureDir, "hero-routed.png"));
		}

		// A Hero that has left the map is not drawn.
		s.HeroState[Knight] = (byte)HeroState.Gone;
		var after = await Render(sim);
		Require(!Shows(after, HeroClass.Knight, Knight, 4), "A Hero that left is still drawn.");

		var captures = OS.GetEnvironment("GOBLINTOWN_CAPTURE_DIR");
		if (captures != "")
		{
			System.IO.Directory.CreateDirectory(captures);
			image.SavePng(System.IO.Path.Combine(captures, "heroes.png"));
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

	void WithPausedMain(Action<Main, WarrenView, Simulation> check)
	{
		var main = new Main();
		AddChild(main);
		try
		{
			var view = main.View;
			var sim = view.Sim!;
			sim.Apply(new SetPaused(true));
			check(main, view, sim);
		}
		finally
		{
			RemoveChild(main);
			main.Free();
		}
	}

	static void Move(Main main, WarrenView view, int x, int y)
	{
		using var input = new InputEventMouseMotion { Position = view.ToGlobal(new Vector2((x + 0.5f) * WarrenView.CellSize, (y + 0.5f) * WarrenView.CellSize)) };
		main._UnhandledInput(input);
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
