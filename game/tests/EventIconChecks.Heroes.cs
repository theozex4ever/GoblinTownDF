using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Goblins.Sim;

namespace AThousandGoblinsDeep;

/// <summary>
/// The Event icons over Heroes: a Hero hit, Downed, Routed, healed or looting makes one icon over the Hero and not over any goblin; a repeating cause
/// keeps the one icon alive rather than stacking it; it is laid out beside the Hero's figure; and its words are in the Hero's hover.
/// </summary>
public partial class EventIconChecks
{
	const int Knight = 0, Rogue = 1, Cleric = 2;

	// A summoned Party in the starting warren, its arrival events drained.
	static (Simulation Sim, SimState State) Party()
	{
		var sim = Simulation.NewWorld(seed: 1);
		sim.Apply(new SummonHeroes());
		sim.DrainEvents();
		return (sim, sim.State);
	}

	// Each of the five facts puts one icon over the Hero it happened to, with its caption and a line, and no one else's.
	void HeroIncidentsMakeIcons()
	{
		_scenarios++;
		var (_, s) = Party();
		var cases = new (SimEvent Incident, int Hero, EventIconKind Kind, string Caption)[]
		{
			(new HeroHit(Knight, Goblin: 2), Knight, EventIconKind.HeroHit, $"The Knight, thumped by {GoblinNames.For(2)}"),
			(new HeroDowned(Rogue), Rogue, EventIconKind.HeroDowned, "The Rogue, laid out"),
			(new HeroRouted(Cleric), Cleric, EventIconKind.HeroRouted, "The Cleric, bolting"),
			(new HeroHealed(Healer: Cleric, Healed: Knight, Amount: 3), Knight, EventIconKind.HeroHealed, "The Knight, mended by the Cleric"),
			(new HeroHealed(Healer: Cleric, Healed: Cleric, Amount: 3), Cleric, EventIconKind.HeroHealed, "The Cleric, mended by itself"),
			(new HeroLooted(Rogue, Goblins.Sim.Material.Grog), Rogue, EventIconKind.HeroLooted, "The Rogue, filling its sack"),
		};
		foreach (var (incident, hero, kind, caption) in cases)
		{
			var board = new EventIconBoard();
			Require(board.Observe([incident], s), $"{incident} did not report a change.");
			Require(board.Active.Count == 1, $"{incident} made {board.Active.Count} icons.");
			var icon = board.Active[0];
			Require(icon.Kind == kind && icon.Hero == hero && icon.Goblin == -1 && icon.Tile == -1, $"{incident} made a {icon.Kind} icon over Hero {icon.Hero}, goblin {icon.Goblin}.");
			Require(board.OfHero(hero) == icon && board.OfHero((hero + 1) % 3) is null, $"{incident}: the board does not find the icon by its Hero.");
			Require(Enumerable.Range(0, s.GoblinCount).All(g => board.Of(g) is null), $"{incident}: a goblin is shown wearing a Hero's icon.");
			Require(icon.Caption == caption, $"{incident}: the caption reads \"{icon.Caption}\", not \"{caption}\".");
			Require(icon.Line.Length > 0 && !icon.Line.Contains('{'), $"{incident}: the line \"{icon.Line}\" is empty or has an unfilled blank.");
			Require(EventIcons.IsHeroKind(kind), $"{kind} is not counted a Hero's icon.");
		}
		Require(Enum.GetValues<EventIconKind>().Count(EventIcons.IsHeroKind) == 5, "The Heroes do not have five kinds of icon.");

		// The facts a player is told some other way, or does not need, make none; and neither does a Hero that is not there.
		var quiet = new EventIconBoard();
		Require(!quiet.Observe([new ArrivalWarned(611), new PartyArrived(MapEdge.North), new HeroLeft(Rogue, Routed: true, Grog: 1, Grub: 2)], s), "A warning, an arrival or a departure reported a change.");
		Require(!quiet.Observe([new HeroHit(3, 0), new HeroDowned(-1), new HeroHealed(0, 9, 1), new HeroLooted(7, Goblins.Sim.Material.Grub)], s) && quiet.Active.Count == 0, "A Hero that does not exist wore an icon.");
	}

	// A fight and a looting repeat every second or two: they hold one icon, alive, and its first line, rather than stack or blink; a different fact replaces it.
	void HeroIconsDoNotStack()
	{
		_scenarios++;
		var (_, s) = Party();
		var board = new EventIconBoard();
		board.Observe([new HeroHit(Knight, 0)], s);
		var line = board.OfHero(Knight)!.Line;
		for (var hit = 1; hit < 30; hit++)
		{
			board.Advance(1.0);
			Require(!board.Observe([new HeroHealed(Cleric, Knight, 3)], s), "A heal displaced the hit icon during a fight.");
			Require(!board.Observe([new HeroHit(Knight, hit % 3)], s), "A Hit on a Hero already wearing the Hit icon reported a change: nothing new is to be drawn.");
			var icon = board.OfHero(Knight)!;
			Require(board.Active.Count == 1 && board.Made == 1, $"Hit {hit} left {board.Active.Count} icons, {board.Made} made.");
			Require(Math.Abs(icon.Remaining - EventIconBoard.LifetimeSeconds) < 1e-9, $"Hit {hit} did not keep the icon alive.");
			Require(icon.Line == line, $"Hit {hit} changed the icon's line to \"{icon.Line}\".");
			Require(icon.Caption == $"The Knight, thumped by {GoblinNames.For(hit % 3)}", $"Hit {hit}'s caption reads \"{icon.Caption}\".");
		}

		// Left alone, it goes three seconds after the last.
		board.Advance(2.9);
		Require(board.OfHero(Knight) is not null, "The icon went before three seconds from the last Hit.");
		board.Advance(0.1);
		Require(board.Active.Count == 0, "The icon outlived three seconds from the last Hit.");

		// The Rogue's looting, a unit every half second.
		var loot = new EventIconBoard();
		for (var unit = 0; unit < 10; unit++)
		{
			loot.Observe([new HeroLooted(Rogue, unit % 2 == 0 ? Goblins.Sim.Material.Grog : Goblins.Sim.Material.Grub)], s);
			loot.Advance(0.5);
		}
		Require(loot.Active.Count == 1 && loot.Made == 1 && loot.OfHero(Rogue)!.Remaining > 2.4, "Ten units looted did not keep to one live icon.");

		// A different fact replaces the old, as a goblin's newest does: a hit, then the Hero going down.
		var fall = new EventIconBoard();
		fall.Observe([new HeroHit(Knight, 0), new HeroDowned(Knight), new HeroHit(Knight, 0)], s);
		Require(fall.Active.Count == 1 && fall.OfHero(Knight)!.Kind == EventIconKind.HeroHit && fall.Made == 3, $"Three facts in a row left {fall.Active.Count} icons, the first {fall.Active[0].Kind}.");
		fall.Observe([new HeroDowned(Knight)], s);
		Require(fall.Active.Single().Kind == EventIconKind.HeroDowned, "A Hero going down did not replace its Hit icon.");

		// Two Heroes hurt in one tick have an icon each, and a Hero's icon does not touch the goblin of the same number, nor theirs it.
		var two = new EventIconBoard();
		two.Observe([new HeroHit(Knight, 0), new HeroHit(Rogue, 1), new ShirkStarted(0), new ShirkStarted(1)], s);
		Require(two.Active.Count == 4 && two.OfHero(Knight)!.Kind == EventIconKind.HeroHit && two.OfHero(Rogue)!.Kind == EventIconKind.HeroHit, "Two Heroes and two goblins did not have an icon each.");
		Require(two.Of(0)!.Kind == EventIconKind.Shirk && two.Of(1)!.Kind == EventIconKind.Shirk, "A Hero's icon replaced a goblin's of the same number.");
		two.Observe([new ShirkStarted(0)], s);
		Require(two.OfHero(Knight) is not null, "A goblin's incident replaced a Hero's icon of the same number.");
	}

	// An icon over a Hero sits beside the Hero's figure, bar and all, inside the map, over no one, whichever kind it is and wherever the Hero stands.
	void HeroIconsAreLaidBesideTheFigure()
	{
		_scenarios++;
		var spots = new[] { (10, 10), (0, 0), (31, 0), (0, 31), (31, 31), (15, 0), (15, 31), (0, 15), (31, 15), (4, 4) };
		foreach (var kind in Enum.GetValues<EventIconKind>().Where(EventIcons.IsHeroKind))
		foreach (var (x, y) in spots)
		foreach (var downed in new[] { false, true })
		{
			var (sim, s) = Party();
			s.GoblinCount = 0;
			s.HeroTile[Knight] = s.TileIndex(x, y, 0);
			(s.HeroTile[Rogue], s.HeroTile[Cleric]) = (s.TileIndex(20, 20, 0), s.TileIndex(22, 20, 0));
			if (downed)
				HeroSystem.Damage(s, Knight, 100);
			var board = new EventIconBoard();
			board.Observe([HeroIncident(kind, Knight)], s);
			var view = new WarrenView { Sim = sim, Icons = board };
			var (icon, rect) = view.LayoutIcons().Single();
			var figure = WarrenView.HeroFigureRect(s, Knight);
			var where = $"{kind} over a {(downed ? "Downed " : "")}Knight at ({x},{y})";
			view.Free();

			Require(icon.Hero == Knight, $"{where}: the icon is not the Knight's.");
			Require(new Rect2(0, 0, s.Width * WarrenView.CellSize, s.Height * WarrenView.CellSize).Encloses(rect), $"{where}: the icon {rect} leaves the map.");
			Require(!rect.Intersects(figure), $"{where}: the icon {rect} covers the Hero's figure {figure}.");
			Require(rect.Size == new Vector2(EventIcons.Size, EventIcons.Size), $"{where}: the icon is {rect.Size}.");
		}
	}

	static SimEvent HeroIncident(EventIconKind kind, int hero) => kind switch
	{
		EventIconKind.HeroHit => new HeroHit(hero, 0),
		EventIconKind.HeroDowned => new HeroDowned(hero),
		EventIconKind.HeroRouted => new HeroRouted(hero),
		EventIconKind.HeroHealed => new HeroHealed(Cleric, hero, 3),
		_ => new HeroLooted(hero, Goblins.Sim.Material.Grub),
	};

	// The icons of Heroes standing together, and with a goblin: each shown, over no other icon, and over no Hero's figure while the room beside it allows.
	void HeroIconsWithCompany()
	{
		_scenarios++;
		// Two Heroes on one tile, as a Cleric trailing the Knight stands: each icon beside its own figure and clear of the other's.
		var (sim, s) = Party();
		s.GoblinCount = 0;
		s.HeroTile[Knight] = s.HeroTile[Cleric] = s.TileIndex(10, 10, 0);
		s.HeroTile[Rogue] = s.TileIndex(20, 20, 0);
		var board = new EventIconBoard();
		board.Observe([new HeroHit(Knight, 0), new HeroHealed(Cleric, Knight, 3), new HeroHit(Cleric, 0)], s);
		var view = new WarrenView { Sim = sim, Icons = board };
		var laid = view.LayoutIcons();
		Require(laid.Count == 2, $"Two Heroes on a tile showed {laid.Count} of two icons.");
		Require(!laid[0].Rect.Intersects(laid[1].Rect), $"The icons {laid[0].Rect} and {laid[1].Rect} overlap.");
		foreach (var (icon, rect) in laid)
			foreach (var h in new[] { Knight, Cleric })
				Require(!rect.Intersects(WarrenView.HeroFigureRect(s, h)), $"Hero {icon.Hero}'s icon {rect} covers Hero {h}'s figure {WarrenView.HeroFigureRect(s, h)}.");

		// One beside a goblin on its tile, standing aside from it: the icon is clear of the Hero, and of the goblin's body.
		s.GoblinCount = 1;
		(s.GoblinX[0], s.GoblinY[0], s.GoblinZ[0]) = (10, 10, 0);
		s.HeroTile[Cleric] = s.TileIndex(20, 21, 0);
		board = new EventIconBoard();
		board.Observe([new HeroHit(Knight, 0)], s);
		view.Icons = board;
		var (aside, rect2) = view.LayoutIcons().Single();
		Require(!rect2.Intersects(WarrenView.HeroFigureRect(s, Knight)) && !rect2.Intersects(WarrenView.FootprintRect(s, 0)), $"A Hero's icon {rect2} covers the Hero {WarrenView.HeroFigureRect(s, Knight)} or the goblin it stands aside from.");
		Require(aside.Hero == Knight, "The icon beside the goblin is not the Knight's.");

		// The whole Party on one goblin's tile, each wearing an icon. The crowded icons must still be separate and inside the map.
		foreach (var h in new[] { Knight, Rogue, Cleric })
			s.HeroTile[h] = s.TileIndex(10, 10, 0);
		board = new EventIconBoard();
		board.Observe([new HeroHit(Knight, 0), new HeroLooted(Rogue, Goblins.Sim.Material.Grog), new HeroRouted(Cleric), new ShirkStarted(0)], s);
		view.Icons = board;
		laid = view.LayoutIcons();
		Require(laid.Count == 4, $"A crowd of three Heroes and a goblin showed {laid.Count} of four icons.");
		Require(new Rect2(0, 0, s.Width * WarrenView.CellSize, s.Height * WarrenView.CellSize).Encloses(laid.Select(l => l.Rect).Aggregate((a, b) => a.Merge(b))), "A crowd's icons leave the map.");

		for (var i = 0; i < laid.Count; i++)
		for (var j = i + 1; j < laid.Count; j++)
			Require(!laid[i].Rect.Intersects(laid[j].Rect), $"Crowded icons {i} and {j} overlap.");

		// Off the viewed level, a Hero's icon is not drawn; on its own it is.
		s.HeroTile[Knight] = s.TileIndex(10, 10, 1);
		Require(view.LayoutIcons().All(l => l.Icon.Hero != Knight), "A Hero's icon is drawn on the wrong level.");
		view.ViewZ = 1;
		Require(view.LayoutIcons().Single().Icon.Hero == Knight, "A Hero's icon is not drawn on its own level.");
		view.ViewZ = 0;

		// A Hero that has left has no figure to hang an icon on.
		s.HeroTile[Knight] = s.TileIndex(10, 10, 0);
		s.HeroState[Rogue] = (byte)HeroState.Gone;
		Require(view.LayoutIcons().All(l => l.Icon.Hero != Rogue), "A Hero that has left still wears its icon.");
		view.Free();
	}

	// The Hero's hover reads the live icon's words, and drops them with the icon; so does the panel.
	void HeroHoverShowsTheLine()
	{
		_scenarios++;
		var (_, s) = Party();
		var board = new EventIconBoard();
		var tile = s.HeroTile[Rogue];
		Require(Inspector.Inspect(s, tile, board).Heroes.Single().Incident is null, "A Hero with no icon reads as wearing one.");

		board.Observe([new HeroLooted(Rogue, Goblins.Sim.Material.Grog)], s);
		var icon = board.OfHero(Rogue)!;
		var reading = Inspector.Inspect(s, tile, board).Heroes.Single().Incident;
		Require(reading == new IncidentReading(icon.Kind, icon.Caption, icon.Line), $"The hover reads {reading}, not the icon's words.");
		Require(Inspector.Inspect(s, tile).Heroes.Single().Incident is null, "A hover with no board read an icon.");

		var panel = new InspectorPanel();
		AddChild(panel);
		panel.Show(Inspector.Inspect(s, tile, board));
		Require(panel.HeroEntries.Single().Incident == icon.Caption, $"The panel shows \"{panel.HeroEntries.Single().Incident}\", not \"{icon.Caption}\".");
		board.Advance(EventIconBoard.LifetimeSeconds);
		panel.Show(Inspector.Inspect(s, tile, board));
		Require(panel.HeroEntries.Single().Incident == "", "The Hero's words outlived its icon in the panel.");
		RemoveChild(panel);
		panel.Free();
	}

	// The whole way through Main at 4×: the Party comes, the Brutes reach it, and the sim's own Hits show as icons over the Heroes, one per Hero at a time.
	void HeroIncidentsThroughMain()
	{
		_scenarios++;
		var main = NewMain((_, sim) => sim.Apply(new SetSpeed(4)));
		try
		{
			var s = main.View.Sim!.State;
			using var press = new InputEventKey { Keycode = Key.I, Pressed = true };
			main._UnhandledKeyInput(press);
			Require(s.HeroCount == 3, "I brought no Party.");

			var seen = new HashSet<EventIconKind>();
			for (var frame = 0; frame < 4000 && !seen.Contains(EventIconKind.HeroHit); frame++)
			{
				Frames(main, 1, 0.025);
				foreach (var icon in main.Icons.Active.Where(icon => icon.Hero >= 0))
					seen.Add(icon.Kind);
				for (var h = 0; h < s.HeroCount; h++)
					Require(main.Icons.Active.Count(icon => icon.Hero == h) <= 1, $"Hero {h} wore more than one icon at frame {frame}.");
			}
			Require(seen.Contains(EventIconKind.HeroHit), "The Brutes hurt the Party in 4000 frames and no Hero wore a Hit icon.");
			Require(main.Icons.Active.Any(icon => icon.Kind == EventIconKind.HeroHit && main.View.LayoutIcons().Any(l => l.Icon == icon)), "A Hero's Hit icon is not drawn.");
		}
		finally { Dispose(main); }
	}
}
