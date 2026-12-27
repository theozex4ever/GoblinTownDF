using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Goblins.Sim;

namespace AThousandGoblinsDeep;

/// <summary>
/// Checks the Event icons: how an incident becomes an icon and its words, how long it lives, where it is drawn, what the hover says while it is
/// live, and that showing, hiding and timing icons never touches the sim. Board and layout checks are pure; the Main checks drive the real scene's
/// <c>_Process</c> with a controlled monotonic clock; a separate real engine-stall check uses normal callbacks. Both run headless. Appearance is
/// checked in <c>CarryDrawChecks</c>, which needs a renderer.
/// </summary>
public partial class EventIconChecks : Node
{
	int _scenarios;
	sealed class FrameClock { public ulong Usec; }
	readonly Dictionary<Main, FrameClock> _clocks = [];

	public override async void _Ready()
	{
		try
		{
			IncidentsMakeIcons();
			AuthoredCopy();
			LifetimeIsRealTime();
			OnePerGoblinNewestWins();
			OffLevelIncidents();
			Placement();
			OverlappingGoblins();
			HemmedInGoblin();
		HemmedInNeighbours();
		SurroundedGoblin();
		EdgePairBesideANeighbour();
		BruteNeighbour();
			FarIconOfAPairByANeighbour();
			LongRowByANeighbour();
			MainTimingAtOneAndFourTimesAndPaused();
			PauseInputBetweenFrames();
			LevelRoundTripKeepsIcons();
			ExpiryOffLevel();
			HiddenIconsPauseAndSpeed();
			IconFollowsGoblinOnStairs();
			await HoverShowsTheLineWhileTheIconIsLive();
			RealIncidentsMakeIcons();
			RealIncidentsWhileViewingAnotherLevel();
			PresentationLeavesTheSimAlone();
			HitsAndDeathsMakeIcons();
			DeathIconShowsWhereTheGoblinFell();
			SummonedKnightKillsThroughMain();
			HeroIncidentsMakeIcons();
			HeroIconsDoNotStack();
			HeroIconsAreLaidBesideTheFigure();
			HeroIconsWithCompany();
			HeroHoverShowsTheLine();
			HeroIncidentsThroughMain();
			await MainExpiresAfterEngineStall();
			GD.Print($"Event icon checks passed ({_scenarios} scenarios).");
			GetTree().Quit();
		}
		catch (Exception error)
		{
			GD.PushError(error.ToString());
			GetTree().Quit(1);
		}
	}

	static SimState NewState() => Simulation.NewWorld(seed: 1).State;

	// Each of the four incidents puts one icon over the goblin it happened to, with its caption and a line.
	void IncidentsMakeIcons()
	{
		_scenarios++;
		var s = NewState();
		var cases = new (SimEvent Incident, int Goblin, EventIconKind Kind, string Caption)[]
		{
			(new ShirkStarted(2), 2, EventIconKind.Shirk, "Knocking off early"),
			(new ScuffleStarted(Instigator: 4, Victim: 1), 4, EventIconKind.Scuffle, $"A scuffle, started with {GoblinNames.For(1)}"),
			(new TheftPickedUp(5, Goblins.Sim.Material.Grog), 5, EventIconKind.Theft, "Helping itself to Grog"),
			(new HaulCancelled(3), 3, EventIconKind.LostHaul, "A Haul, eaten"),
		};
		foreach (var (incident, goblin, kind, caption) in cases)
		{
			var board = new EventIconBoard();
			Require(board.Observe([incident], s), $"{incident} did not report a change.");
			Require(board.Active.Count == 1, $"{incident} made {board.Active.Count} icons.");
			var icon = board.Active[0];
			Require(icon.Goblin == goblin && icon.Kind == kind, $"{incident} made a {icon.Kind} icon over goblin {icon.Goblin}.");
			Require(board.Of(goblin) == icon && board.Of(goblin + 1) is null, $"{incident}: the board does not find the icon by its goblin.");
			Require(icon.Caption == caption, $"{incident}: the caption reads \"{icon.Caption}\", not \"{caption}\".");
			Require(icon.Line.Length > 0 && !icon.Line.Contains('{'), $"{incident}: the line \"{icon.Line}\" is empty or has an unfilled blank.");
			Require(Math.Abs(icon.Remaining - EventIconBoard.LifetimeSeconds) < 1e-9, $"{incident}: a new icon has {icon.Remaining}s, not {EventIconBoard.LifetimeSeconds}.");
		}

		// A scuffle's icon is the instigator's and there is only the one.
		var scuffle = new EventIconBoard();
		scuffle.Observe([new ScuffleStarted(0, 6)], s);
		Require(scuffle.Active.Count == 1 && scuffle.Active[0].Goblin == 0, "A scuffle made an icon for someone but the instigator.");

		// Events that are no incident make nothing.
		var quiet = new EventIconBoard();
		Require(!quiet.Observe([new PausedChanged(true), new SpeedChanged(4), new TileDug(1, 1, 0, Goblins.Sim.Material.Dirt)], s), "A quiet frame reported a change.");
		Require(quiet.Active.Count == 0, "A pause, a speed change and a dug tile made icons.");

		// A fact seen once is one icon: nothing is drawn from the board's own refreshes.
		var once = new EventIconBoard();
		once.Observe([new ShirkStarted(0)], s);
		for (var i = 0; i < 100; i++)
			once.Observe([], s);
		Require(once.Active.Count == 1 && once.Made == 1, "Observing no events changed the board.");
	}

	// The mapping's words and symbols: four distinct labels and pictures, prewritten lines that cycle without any randomness and fill their blanks.
	void AuthoredCopy()
	{
		_scenarios++;
		var kinds = Enum.GetValues<EventIconKind>();
		var labels = new HashSet<string>();
		var pictures = new HashSet<string>();
		foreach (var kind in kinds)
		{
			Require(EventIcons.Label(kind).Length is > 0 and <= 24, $"{kind}: the label \"{EventIcons.Label(kind)}\" is empty or long.");
			Require(labels.Add(EventIcons.Label(kind)), $"{kind}: its label repeats another's.");
			using var picture = EventIcons.TextureOf(kind).GetImage();
			Require(picture.GetWidth() == EventIcons.Size && picture.GetHeight() == EventIcons.Size, $"{kind}: the icon is not {EventIcons.Size} square.");
			Require(pictures.Add(Convert.ToBase64String(picture.GetData())), $"{kind}: its icon repeats another's.");
			Require(EventIcons.LineCount(kind) >= 3, $"{kind} has fewer than three lines.");
			var seen = new HashSet<string>();
			for (var sequence = 0; sequence < EventIcons.LineCount(kind); sequence++)
			{
				var line = EventIcons.Line(kind, sequence, victim: "Snaggle Wartnose", supply: "Grog", hero: "Cleric");
				Require(!line.Contains('{') && line.Length <= 48, $"{kind}: \"{line}\" has an unfilled blank or is over 48 characters.");
				seen.Add(line);
			}
			Require(seen.Count == EventIcons.LineCount(kind), $"{kind}: lines repeat within one cycle.");
		}
		Require(kinds.Select(EventIcons.ColorOf).Distinct().Count() == kinds.Length, "Two kinds of icon share a symbol colour.");
		Require(EventIcons.Line(EventIconKind.Theft, 0, "Kevin", "Grub") == EventIcons.Line(EventIconKind.Theft, EventIcons.LineCount(EventIconKind.Theft), "Kevin", "Grub"), "Lines do not cycle.");
		Require(EventIcons.Caption(EventIconKind.Scuffle, "Kevin", "").Contains("Kevin"), "A scuffle's caption does not name the victim.");
		Require(EventIcons.Caption(EventIconKind.Theft, "", "Grub").Contains("Grub"), "A theft's caption does not name the supply.");
	}

	// Three seconds of real time, however the frames cut it, and not a tick sooner or later.
	void LifetimeIsRealTime()
	{
		_scenarios++;
		var s = NewState();
		foreach (var frames in new[] { 30, 60, 3, 1 })
		{
			var board = new EventIconBoard();
			board.Observe([new ShirkStarted(0)], s);
			var step = EventIconBoard.LifetimeSeconds / frames;
			for (var i = 1; i < frames; i++)
			{
				board.Advance(step);
				Require(board.Active.Count == 1, $"{frames} frames: the icon went at frame {i}, before three seconds.");
			}
			board.Advance(step);
			Require(board.Active.Count == 0, $"{frames} frames: the icon outlived three seconds.");
		}

		var edge = new EventIconBoard();
		edge.Observe([new ShirkStarted(0)], s);
		Require(!edge.Advance(2.999), "An icon reported a change with a millisecond to go.");
		Require(edge.Active.Count == 1, "The icon went with a millisecond to go.");
		Require(edge.Advance(0.001) && edge.Active.Count == 0, "The icon outlived exactly three seconds, or the board did not report it going.");

		// Nothing owed: a zero or negative frame ages nothing.
		var still = new EventIconBoard();
		still.Observe([new ShirkStarted(0)], s);
		still.Advance(0);
		still.Advance(-5);
		Require(Math.Abs(still.Active[0].Remaining - EventIconBoard.LifetimeSeconds) < 1e-9, "A zero or negative frame aged the icon.");
	}

	// One icon per goblin, the newest replacing the older; other goblins' icons are left alone, however many there are.
	void OnePerGoblinNewestWins()
	{
		_scenarios++;
		var s = NewState();
		var board = new EventIconBoard();
		board.Observe([new ShirkStarted(1)], s);
		board.Advance(1.0);
		board.Observe([new HaulCancelled(1)], s);
		Require(board.Active.Count == 1 && board.Active[0].Kind == EventIconKind.LostHaul, "A second incident did not replace the goblin's icon.");
		Require(Math.Abs(board.Active[0].Remaining - EventIconBoard.LifetimeSeconds) < 1e-9, "The replacing icon did not start its own three seconds.");

		board.Advance(1.0);
		board.Observe(Enumerable.Range(0, s.GoblinCount).Where(g => g != 1).Select(g => (SimEvent)new ShirkStarted(g)).ToList(), s);
		Require(board.Active.Count == s.GoblinCount, $"{s.GoblinCount} goblins with an incident each left {board.Active.Count} icons.");
		Require(Math.Abs(board.Of(1)!.Remaining - 2.0) < 1e-9, "Other goblins' incidents disturbed goblin 1's icon.");
		board.Advance(2.0);
		Require(board.Of(1) is null && board.Active.Count == s.GoblinCount - 1, "The older icon did not expire on its own.");
	}

	// An incident makes an icon whichever level the goblin is on and whichever level is viewed; only the view decides what is drawn.
	void OffLevelIncidents()
	{
		_scenarios++;
		var s = NewState();
		s.GoblinZ[2] = 1;
		var board = new EventIconBoard();
		foreach (var incident in new SimEvent[] { new ShirkStarted(2), new HaulCancelled(2), new ScuffleStarted(2, 0), new TheftPickedUp(2, Goblins.Sim.Material.Grub) })
		{
			var each = new EventIconBoard();
			each.Observe([incident], s);
			Require(each.Active.Count == 1 && each.Active[0].Goblin == 2, $"{incident} born off the viewed level made no icon.");
		}
		board.Observe([new ShirkStarted(99), new ShirkStarted(-1)], s);
		Require(board.Active.Count == 0, "An incident for a goblin that does not exist made an icon.");
	}

	static Rect2 Cell(int x, int y) => new(x * WarrenView.CellSize, y * WarrenView.CellSize, WarrenView.CellSize, WarrenView.CellSize);

	// With no one about, an icon sits just above its goblin's tile, below it at the map's top edge, and always inside the map.
	void Placement()
	{
		_scenarios++;
		var s = NewState();
		var map = new Vector2(s.Width, s.Height) * WarrenView.CellSize;

		foreach (var (x, y) in new[] { (0, 0), (s.Width - 1, 0), (0, s.Height - 1), (s.Width - 1, s.Height - 1), (16, 0), (16, s.Height - 1), (0, 16), (s.Width - 1, 16), (16, 16) })
		foreach (var count in new[] { 1, 3, 7 })
		{
			var cell = Cell(x, y);
			var squares = EventIconLayout.Place(cell, count, map, [], [cell]);
			Require(squares.Length == count, $"Cell ({x},{y}): {squares.Length} squares for {count} icons.");
			var row = squares.Aggregate((a, b) => a.Merge(b));
			Require(new Rect2(Vector2.Zero, map).Encloses(row), $"Cell ({x},{y}) x{count}: the icons {row} leave the map.");
			Require(!row.Intersects(cell), $"Cell ({x},{y}) x{count}: the icons {row} cover their own goblins' tile.");
			Require(y == 0 ? row.Position.Y == cell.End.Y + EventIconLayout.Gap : row.End.Y == cell.Position.Y - EventIconLayout.Gap,
				$"Cell ({x},{y}) x{count}: the icons {row} are not next to the tile.");
			if (x is > 3 && x < s.Width - 4)
				Require(Math.Abs(row.GetCenter().X - cell.GetCenter().X) <= 1, $"Cell ({x},{y}) x{count}: the icons {row} are not centred.");
			for (var i = 0; i < count; i++)
			for (var j = 0; j < i; j++)
				Require(!squares[i].Intersects(squares[j]), $"Cell ({x},{y}) x{count}: icons {i} and {j} overlap.");
		}
	}

	// Goblins sharing a tile, standing next to each other or two rows apart at the map's edge: every icon shows. An icon beside its tile is over
	// no icon and no goblin, and beside no other goblin; one whose place above is taken moves below. Where every place beside a tile is taken or
	// runs along a neighbour, its row lies within the tile.
	void OverlappingGoblins()
	{
		// Each arrangement, and the tile whose row has to lie on it.
		var cases = new ((int X, int Y)[] Tiles, (int X, int Y)? OnOwnTile)[]
		{
			([(10, 10), (10, 10), (10, 10)], null),
			([(10, 10), (10, 10), (10, 10), (10, 10), (10, 10), (10, 10), (10, 10)], null),
			([(10, 10), (11, 10), (10, 11), (11, 11)], null),
			// The middle pair's row is wider than its tile, so above or below it would run along both neighbours.
			([(10, 10), (10, 10), (11, 10), (11, 10), (12, 10)], (11, 10)),
			// The top row's icons drop below it, into the gap that the third row's icons reach up into.
			([(5, 0), (5, 2)], null),
			// The corner pair's row below would run along the goblin east of them.
			([(0, 0), (0, 0), (1, 0), (0, 2)], (0, 0)),
			// A scuffle from below: the instigator's icon must not sit on its victim.
			([(10, 11), (10, 10)], null),
		};
		foreach (var (tiles, onOwnTile) in cases)
		{
			_scenarios++;
			var sim = Simulation.NewWorld(seed: 1);
			var s = sim.State;
			var board = new EventIconBoard();
			for (var g = 0; g < tiles.Length; g++)
			{
				(s.GoblinX[g], s.GoblinY[g]) = tiles[g];
				board.Observe([new ShirkStarted(g)], s);
			}
			// The other goblins stand well away.
			for (var g = tiles.Length; g < s.GoblinCount; g++)
				(s.GoblinX[g], s.GoblinY[g]) = (20 + g, 20);
			var view = new WarrenView { Sim = sim, Icons = board };
			var laid = view.LayoutIcons();
			view.Free();
			var where = string.Join(" ", tiles);
			Require(laid.Select(l => l.Icon.Goblin).OrderBy(g => g).SequenceEqual(Enumerable.Range(0, tiles.Length)), $"{where}: not every goblin's icon is drawn.");
			var map = new Rect2(0, 0, s.Width * WarrenView.CellSize, s.Height * WarrenView.CellSize);
			for (var i = 0; i < laid.Count; i++)
			{
				var own = tiles[laid[i].Icon.Goblin];
				Require(map.Encloses(laid[i].Rect), $"{where}: {laid[i].Rect} leaves the map.");
				if (own == onOwnTile)
					Require(Cell(own.X, own.Y).Encloses(laid[i].Rect), $"{where}: goblin {laid[i].Icon.Goblin}'s icon {laid[i].Rect} is not within its tile.");
				else
				{
					Require(!laid[i].Rect.Intersects(Cell(own.X, own.Y)), $"{where}: goblin {laid[i].Icon.Goblin}'s icon covers its own goblin.");
					NotAlongside(s, laid[i].Icon.Goblin, laid[i].Rect);
				}
				NearestItsOwn(s, laid[i].Icon.Goblin, laid[i].Rect);
				for (var j = 0; j < i; j++)
					Require(own == onOwnTile && tiles[laid[j].Icon.Goblin] == own || !laid[i].Rect.Intersects(laid[j].Rect),
						$"{where}: icons {laid[i].Rect} and {laid[j].Rect} overlap.");
			}
		}
	}

	// A goblin and its four neighbours, as on a Sleeping Heap.
	static readonly (int X, int Y)[] Plus = [(10, 10), (10, 9), (10, 11), (9, 10), (11, 10)];

	// The icons with goblins 0 onwards standing on the tiles given and those in shirking having one; any goblins left over stand well away.
	static (SimState State, List<(EventIcon Icon, Rect2 Rect)> Laid) LayOut((int X, int Y)[] tiles, params int[] shirking)
	{
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		s.GoblinCount = Math.Max(s.GoblinCount, tiles.Length);
		for (var g = 0; g < s.GoblinCount; g++)
			(s.GoblinX[g], s.GoblinY[g]) = g < tiles.Length ? tiles[g] : (20 + g, 20);
		var board = new EventIconBoard();
		board.Observe(shirking.Select(g => (SimEvent)new ShirkStarted(g)).ToList(), s);
		var view = new WarrenView { Sim = sim, Icons = board };
		var laid = view.LayoutIcons();
		view.Free();
		Require(laid.Select(l => l.Icon.Goblin).OrderBy(g => g).SequenceEqual(shirking), $"{string.Join(" ", tiles)}: not every goblin's icon is drawn.");
		foreach (var (icon, rect) in laid)
			NearestItsOwn(s, icon.Goblin, rect);
		return (s, laid);
	}

	// Hemmed in on all four sides, every corner runs along a neighbour's side, so the icon lies on its own goblin, clear of all four.
	void HemmedInGoblin()
	{
		_scenarios++;
		var (s, laid) = LayOut(Plus, 0);
		var (rect, cell) = (laid[0].Rect, Cell(10, 10));
		Require(cell.Encloses(rect), $"Hemmed in: goblin 0's icon {rect} is not on its own tile {cell}.");
		NotAlongside(s, 0, rect);

		// With the north empty, the place above is clear by tiles, but the goblins to either side and at the shoulders are only 2 or 3 px from it
		// against 1 from its own tile. That is too near a tie, so the icon lies on its own goblin here too.
		var (open, on) = LayOut([(10, 10), (9, 10), (11, 10), (9, 9), (11, 9)], 0);
		Require(cell.Encloses(on[0].Rect), $"North empty: goblin 0's icon {on[0].Rect} is not on its own tile {cell}.");
		NotAlongside(open, 0, on[0].Rect);
	}

	// The same, with the northern neighbour showing an icon too: each touches or lies on its own goblin and runs beside no other.
	void HemmedInNeighbours()
	{
		_scenarios++;
		var (s, laid) = LayOut(Plus, 0, 1);
		foreach (var (icon, rect) in laid)
		{
			Require(rect.Intersects(Cell(s.GoblinX[icon.Goblin], s.GoblinY[icon.Goblin]).Grow(EventIconLayout.Gap + 1)), $"Hemmed in: goblin {icon.Goblin}'s icon {rect} is away from its tile.");
			NotAlongside(s, icon.Goblin, rect);
		}
		Require(!laid[0].Rect.Intersects(laid[1].Rect), $"Hemmed in: icons {laid[0].Rect} and {laid[1].Rect} overlap.");
	}

	// With every side and corner taken, the icon lies on its own goblin, whatever else is already there. A row wider than the tile closes up to
	// its width, the icons lapping over each other.
	void SurroundedGoblin()
	{
		_scenarios++;
		(int X, int Y)[] block = [(10, 10), (9, 9), (10, 9), (11, 9), (9, 10), (11, 10), (9, 11), (10, 11), (11, 11)];
		var cell = Cell(10, 10);
		var (s, laid) = LayOut(block, 0);
		Require(cell.Encloses(laid[0].Rect), $"Surrounded: goblin 0's icon {laid[0].Rect} is not on its own tile {cell}.");
		NotAlongside(s, 0, laid[0].Rect);

		foreach (var sharing in new[] { 2, 3, 7 })
		{
			var shirking = new[] { 0 }.Concat(Enumerable.Range(block.Length, sharing - 1)).ToArray();
			var (_, many) = LayOut([.. block, .. Enumerable.Repeat((10, 10), sharing - 1)], shirking);
			var row = many.Select(l => l.Rect).Aggregate((a, b) => a.Merge(b));
			Require(cell.Encloses(row) && Math.Abs(row.GetCenter().X - cell.GetCenter().X) <= 1,
				$"Surrounded: the row of {sharing} {row} is not centred within their tile {cell}.");
			Require(many.All(l => l.Rect.Position == l.Rect.Position.Floor()), $"Surrounded: a row of {sharing} is off the pixel grid.");
			Require(many.Zip(many.Skip(1)).All(p => p.First.Rect.Position.X <= p.Second.Rect.Position.X) && many[0].Rect.Position.X < many[^1].Rect.Position.X,
				$"Surrounded: the row of {sharing} is not spread in goblin order.");
		}

		// In the map's corners, and with an icon already lying on the tile.
		var map = new Vector2(32, 32) * WarrenView.CellSize;
		foreach (var (x, y) in new[] { (0, 0), (31, 0), (0, 31), (31, 31) })
		{
			var own = Cell(x, y);
			var (dx, dy) = (x == 0 ? 1 : -1, y == 0 ? 1 : -1);
			Rect2[] cells = [own, Cell(x + dx, y), Cell(x, y + dy), Cell(x + dx, y + dy)];
			foreach (var placed in new Rect2[][] { [], [own] })
			{
				var square = EventIconLayout.Place(own, 1, map, placed, cells).Single();
				Require(own.Encloses(square) && square.Position == square.Position.Floor(), $"Surrounded at ({x},{y}): the icon {square} is not on its tile {own}.");
			}
		}
	}

	// A pair in the map's corner with their one neighbour's icon in the way: the row lies within their own tile, covering none of the neighbour.
	void EdgePairBesideANeighbour()
	{
		_scenarios++;
		var (s, laid) = LayOut([(31, 31), (30, 31), (31, 31)], 0, 1, 2);
		var (cell, west) = (Cell(31, 31), Cell(30, 31));
		foreach (var (icon, rect) in laid)
		{
			if (icon.Goblin == 1)
				OverGoblin(s, 1, rect);
			else
				Require(cell.Encloses(rect) && !rect.Intersects(west), $"Edge pair: goblin {icon.Goblin}'s icon {rect} is not within its tile {cell}.");
		}
	}

	// A Brute's body is drawn 3 px past each side of its tile, and an icon keeps clear of the body, not only the tile. Both neighbours leave the
	// place above clear by tiles: one directly north with a row between runs alongside it, and one directly west (as at the starting cluster's
	// top corners) lies over it.
	void BruteNeighbour()
	{
		_scenarios++;
		const int brute = 5;
		foreach (var (x, y) in new[] { (10, 8), (9, 10) })
		{
			var tiles = Enumerable.Range(0, brute).Select(g => g == 0 ? (10, 10) : (20 + g, 24)).Append((x, y)).ToArray();
			var (s, laid) = LayOut(tiles, 0);
			Require((Role)s.GoblinRole[brute] == Role.Brute, $"Goblin {brute} is not a Brute.");
			var rect = laid[0].Rect;
			var body = Cell(x, y).Grow(3);
			Require(!rect.Grow(EventIconLayout.Gap + 1).Intersects(body), $"Brute at ({x},{y}): goblin 0's icon {rect} touches the Brute's body {body}.");
			OverGoblin(s, 0, rect);
		}

		// A Brute on the goblin's own tile is the owner's, so its bigger body does not push the icons away from their place above.
		var (_, shared) = LayOut([(10, 10), (21, 24), (22, 24), (23, 24), (24, 24), (10, 10)], 0, 5);
		Require(shared.All(l => l.Rect.End.Y == Cell(10, 10).Position.Y - EventIconLayout.Gap), "A Brute sharing a tile pushed the icons from above it.");
	}

	// The whole row can be clear while one icon of it is nearer someone else. A pair hemmed in above and below would have the room to the right,
	// where the second icon would run along under the Grunt two tiles east, 2 px from that Grunt and 15 from its own tile. To the left the far icon
	// is 15 px from its own tile and barely more, 15.13, from the Grunt north of it: too near a tie to tell whose it is.
	void FarIconOfAPairByANeighbour()
	{
		_scenarios++;
		var (s, _) = LayOut([(10, 10), (10, 10), (10, 9), (10, 11), (12, 9)], 0, 1);
		Require(Enumerable.Range(0, 5).All(g => (Role)s.GoblinRole[g] == Role.Grunt), "Goblins 0 to 4 are not all Grunts.");
	}

	// A long row in the map's corner runs far from its tile. Below or to the right its last icons would hang by the Grunt at (4, 2), so it lies on
	// its own tile.
	void LongRowByANeighbour()
	{
		_scenarios++;
		var (s, laid) = LayOut([(4, 2), .. Enumerable.Repeat((0, 0), 6)], 1, 2, 3, 4, 5, 6);
		Require((Role)s.GoblinRole[0] == Role.Grunt, "Goblin 0 is not a Grunt.");
		Require(laid.All(l => Cell(0, 0).Encloses(l.Rect)), $"The row of six {laid.Select(l => l.Rect).Aggregate((a, b) => a.Merge(b))} is not on its own tile.");
	}

	// A fresh Main with its engine callbacks off, so the checks set how much time passes in a frame.
	Main NewMain(Action<Main, Simulation> setUp)
	{
		var clock = new FrameClock();
		var main = new Main { IconClock = () => clock.Usec };
		_clocks.Add(main, clock);
		AddChild(main);
		main.SetProcess(false);
		var sim = main.View.Sim!;
		sim.Apply(new SetPaused(false));
		setUp(main, sim);
		return main;
	}

	void Dispose(Main main)
	{
		_clocks.Remove(main);
		RemoveChild(main);
		main.Free();
	}

	void Frames(Main main, int count, double delta)
	{
		for (var i = 0; i < count; i++)
		{
			_clocks[main].Usec += (ulong)Math.Round(delta * 1_000_000);
			main._Process(delta);
		}
	}

	// The same three seconds at 1× and 4× (the sim runs four times the ticks in them), frozen by a pause, and no icon made of an idle frame.
	void MainTimingAtOneAndFourTimesAndPaused()
	{
		foreach (var speed in new[] { 1, 4 })
		{
			_scenarios++;
			var main = NewMain((_, sim) => sim.Apply(new SetSpeed(speed)));
			try
			{
				var sim = main.View.Sim!;
				var s = sim.State;
				main.Icons.Observe([new ShirkStarted(0)], s);
				var ticks0 = s.Tick;
				Frames(main, 29, 0.1);
				Require(main.Icons.Active.Count == 1, $"{speed}×: the icon was gone after 2.9 s.");
				var ticksPerSecond = (s.Tick - ticks0) / 2.9;
				Require(Math.Abs(ticksPerSecond - 10 * speed) < 1.0, $"{speed}×: the sim ran {ticksPerSecond} ticks per second.");

				// Pausing freezes what is left, for as long as the pause lasts.
				var remaining = main.Icons.Active[0].Remaining;
				sim.Apply(new SetPaused(true));
				Frames(main, 100, 0.1);
				Require(main.Icons.Active.Count == 1 && Math.Abs(main.Icons.Active[0].Remaining - remaining) < 1e-9, $"{speed}×: a pause did not freeze the icon.");
				sim.Apply(new SetPaused(false));
				Frames(main, 0, 0.1);
				Require(Math.Abs(main.Icons.Active[0].Remaining - remaining) < 1e-9, $"{speed}×: lifting the pause aged the icon by itself.");

				// Unpaused again: the same 0.1 s that was left.
				Frames(main, 1, 0.1);
				Require(main.Icons.Active.Count == 0, $"{speed}×: the icon outlived its three unpaused seconds.");

				// A long frame (a hitch) ages the icon by real time but runs the sim only as far as it ever does.
				main.Icons.Observe([new ShirkStarted(1)], s);
				Frames(main, 1, 2.0);
				Require(main.Icons.Active.Count == 1 && Math.Abs(main.Icons.Active[0].Remaining - 1.0) < 1e-9, $"{speed}×: a 2 s frame left {main.Icons.Active.FirstOrDefault()?.Remaining}.");
			}
			finally { Dispose(main); }
		}
	}

	// Pause input can arrive between frames: settle the unpaused interval before freezing, and exclude time spent paused.
	void PauseInputBetweenFrames()
	{
		_scenarios++;
		var main = NewMain((_, _) => { });
		try
		{
			main.Icons.Observe([new ShirkStarted(0)], main.View.Sim!.State);
			_clocks[main].Usec += 1_000_000;
			using var pause = new InputEventKey { Keycode = Key.Space, Pressed = true };
			main._UnhandledKeyInput(pause);
			Require(Math.Abs(main.Icons.Active[0].Remaining - 2) < 1e-9, "Pausing between frames lost the unpaused second.");
			_clocks[main].Usec += 5_000_000;
			main._UnhandledKeyInput(pause);
			Require(Math.Abs(main.Icons.Active[0].Remaining - 2) < 1e-9, "Unpausing between frames charged the paused interval.");
			Frames(main, 19, 0.1);
			Require(main.Icons.Active.Count == 1, "An icon expired before its remaining two unpaused seconds.");
			Frames(main, 1, 0.1);
			Require(main.Icons.Active.Count == 0, "An icon outlived its remaining two unpaused seconds.");
		}
		finally { Dispose(main); }
	}

	void Level(Main main, Key key)
	{
		using var press = new InputEventKey { Keycode = key, Pressed = true };
		main._UnhandledKeyInput(press);
	}

	static List<int> Drawn(Main main) => main.View.LayoutIcons().Select(l => l.Icon.Goblin).ToList();

	// Switching levels hides an icon without deleting it; coming back before it expires shows it again with what is left.
	void LevelRoundTripKeepsIcons()
	{
		_scenarios++;
		var main = NewMain((_, _) => { });
		try
		{
			var s = main.View.Sim!.State;
			s.GoblinZ[1] = 1;
			main.Icons.Observe([new ShirkStarted(0), new ShirkStarted(1)], s);
			Require(Drawn(main).SequenceEqual([0]), "Level 0 should draw goblin 0's icon only.");
			Frames(main, 10, 0.1);
			Level(main, Key.Period);
			Require(main.Icons.Active.Count == 2, "Going down a level deleted an icon.");
			Require(Drawn(main).SequenceEqual([1]), $"Level 1 drew {string.Join(",", Drawn(main))}, not goblin 1's icon alone.");
			Frames(main, 5, 0.1);
			Level(main, Key.Comma);
			Require(main.Icons.Active.Count == 2, "Coming back deleted an icon.");
			Require(Drawn(main).SequenceEqual([0]), "Level 0 did not show goblin 0's icon again, alone.");
			Require(Math.Abs(main.Icons.Active.Single(b => b.Goblin == 0).Remaining - 1.5) < 1e-9, "The icon did not keep the lifetime it had left.");
		}
		finally { Dispose(main); }
	}

	// An icon ages while hidden, expires off-level, and does not come back on return.
	void ExpiryOffLevel()
	{
		_scenarios++;
		var main = NewMain((_, _) => { });
		try
		{
			var s = main.View.Sim!.State;
			main.Icons.Observe([new ShirkStarted(0)], s);
			Level(main, Key.Period);
			Require(Drawn(main).Count == 0 && main.Icons.Active.Count == 1, "Level 1 drew goblin 0's icon, or it was lost on leaving.");
			Frames(main, 29, 0.1);
			Require(main.Icons.Active.Count == 1, "A hidden icon expired early.");
			Frames(main, 1, 0.1);
			Require(main.Icons.Active.Count == 0, "A hidden icon outlived its three seconds.");
			Level(main, Key.Comma);
			Require(Drawn(main).Count == 0 && main.Icons.Active.Count == 0, "An expired icon reappeared on return.");
		}
		finally { Dispose(main); }
	}

	// Pause freezes icons on other levels too, and the hidden lifetime is the same at 1× and 4×.
	void HiddenIconsPauseAndSpeed()
	{
		foreach (var speed in new[] { 1, 4 })
		{
			_scenarios++;
			var main = NewMain((_, sim) => sim.Apply(new SetSpeed(speed)));
			try
			{
				var sim = main.View.Sim!;
				main.Icons.Observe([new ShirkStarted(0)], sim.State);
				Level(main, Key.Period);
				Frames(main, 10, 0.1);
				sim.Apply(new SetPaused(true));
				var left = main.Icons.Active[0].Remaining;
				Require(Math.Abs(left - 2.0) < 1e-9, $"{speed}×: a hidden icon had {left}s left after 1 s, not 2.");
				Frames(main, 100, 0.1);
				Require(main.Icons.Active.Count == 1 && Math.Abs(main.Icons.Active[0].Remaining - left) < 1e-9, $"{speed}×: a pause did not freeze a hidden icon.");
				sim.Apply(new SetPaused(false));
				Frames(main, 19, 0.1);
				Require(main.Icons.Active.Count == 1, $"{speed}×: a hidden icon expired early.");
				Frames(main, 1, 0.1);
				Require(main.Icons.Active.Count == 0, $"{speed}×: a hidden icon outlived its three unpaused seconds.");
			}
			finally { Dispose(main); }
		}
	}

	// An icon follows its goblin down the stairs: hidden when it leaves the viewed level, drawn over the goblin's own tile when it arrives, and never
	// over another goblin. The goblin walks the stairs itself, dug by the sim from Commands; nothing is placed by hand.
	void IconFollowsGoblinOnStairs()
	{
		_scenarios++;
		var main = NewMain((_, _) => { });
		try
		{
			var sim = main.View.Sim!;
			var s = sim.State;
			sim.Apply(new Designate(DesignationKind.DigStairs, 0, 20, 12, 20, 12));
			sim.Apply(new Designate(DesignationKind.DigStairs, 1, 20, 12, 20, 12));
			sim.Apply(new Designate(DesignationKind.Dig, 1, 21, 12, 24, 13));
			main.Icons.Observe([new ShirkStarted(0), new ShirkStarted(1)], s);

			// Wait for distinct tiles: goblins may legally take the stairs together, so the first arrival can share its tile.
			// Run the sim alone so no icon time passes.
			var walker = -1;
			for (var i = 0; i < 6000 && walker < 0; i++)
			{
				sim.Advance(0.1);
				sim.DrainEvents();
				for (var g = 0; g < 2 && walker < 0; g++)
					if (s.GoblinZ[g] == 1 && (s.GoblinZ[1 - g] != 1
						|| (s.GoblinX[1 - g], s.GoblinY[1 - g]) != (s.GoblinX[g], s.GoblinY[g]))) walker = g;
			}
			Require(walker >= 0, "No goblin took the stairs down to a distinct tile in 6000 steps.");
			var other = 1 - walker;
			Require(s.GoblinZ[other] != s.GoblinZ[walker] || (s.GoblinX[other], s.GoblinY[other]) != (s.GoblinX[walker], s.GoblinY[walker]), "The goblins share a tile, so the check cannot tell their icons apart.");
			Require(main.Icons.Active.Count == 2, "An icon was lost when its goblin took the stairs.");

			Require(!Drawn(main).Contains(walker), "The icon stayed over level 0 after its goblin left it.");
			Level(main, Key.Period);
			var laid = main.View.LayoutIcons();
			var mine = laid.Where(l => l.Icon.Goblin == walker).ToList();
			Require(mine.Count == 1, "Level 1 did not show the walker's icon.");
			foreach (var l in laid)
			{
				Require(s.GoblinZ[l.Icon.Goblin] == 1, $"Level 1 drew goblin {l.Icon.Goblin}'s icon, who is on level {s.GoblinZ[l.Icon.Goblin]}.");
				OverGoblin(s, l.Icon.Goblin, l.Rect);
			}

			// Back on level 0 the walker's icon is hidden again and the other goblin's, if it stayed up there, hangs from its own tile.
			Level(main, Key.Comma);
			foreach (var l in main.View.LayoutIcons())
			{
				Require(l.Icon.Goblin != walker, "The walker's icon was drawn on the level it left.");
				OverGoblin(s, l.Icon.Goblin, l.Rect);
			}
		}
		finally { Dispose(main); }
	}

	// The icon is right beside its own goblin's tile (a side or a corner), not on it, and beside no other goblin's.
	static void OverGoblin(SimState s, int goblin, Rect2 rect)
	{
		var cell = Cell(s.GoblinX[goblin], s.GoblinY[goblin]);
		Require(!rect.Intersects(cell) && rect.Intersects(cell.Grow(EventIconLayout.Gap + 1)), $"Goblin {goblin}'s icon {rect} is not beside its tile {cell}.");
		NotAlongside(s, goblin, rect);
	}

	// The icon neither covers another goblin's tile nor comes within the Gap of one. A tile shared with the owner is the owner's.
	static void NotAlongside(SimState s, int goblin, Rect2 rect)
	{
		var cell = Cell(s.GoblinX[goblin], s.GoblinY[goblin]);
		for (var g = 0; g < s.GoblinCount; g++)
		{
			var other = Cell(s.GoblinX[g], s.GoblinY[g]);
			if (s.GoblinZ[g] == s.GoblinZ[goblin] && other != cell)
				Require(!rect.Grow(EventIconLayout.Gap + 1).Intersects(other), $"Goblin {goblin}'s icon {rect} runs alongside goblin {g}'s tile {other}.");
		}
	}

	// An icon off its own goblin's tile is nearer that tile than the body of any goblin on another tile, rectangle to rectangle, by at least
	// 3 px, since the eye cannot separate a near tie, so it cannot read as that other goblin's. A Brute's body reaches 3 px past its tile. An icon
	// within its own tile is at home there.
	static void NearestItsOwn(SimState s, int goblin, Rect2 rect)
	{
		var cell = Cell(s.GoblinX[goblin], s.GoblinY[goblin]);
		if (cell.Encloses(rect))
			return;
		for (var g = 0; g < s.GoblinCount; g++)
		{
			var other = Cell(s.GoblinX[g], s.GoblinY[g]);
			if (s.GoblinZ[g] != s.GoblinZ[goblin] || other == cell)
				continue;
			var body = (Role)s.GoblinRole[g] == Role.Brute ? other.Grow(3) : other;
			Require(Apart(rect, cell) + 3 <= Apart(rect, body),
				$"Goblin {goblin}'s icon {rect} is {Apart(rect, cell):0.##} px from its tile {cell} and {Apart(rect, body):0.##} px from goblin {g}'s body {body}.");
		}
	}

	// The shortest distance between two rectangles.
	static float Apart(Rect2 a, Rect2 b) => new Vector2(
		Math.Max(0, Math.Max(b.Position.X - a.End.X, a.Position.X - b.End.X)),
		Math.Max(0, Math.Max(b.Position.Y - a.End.Y, a.Position.Y - b.End.Y))).Length();

	// The hover carries the words: the line shows for exactly as long as the icon does, names the scuffle's other goblin and the stolen supply,
	// and leaves on the frame the icon expires even if no tick runs.
	async System.Threading.Tasks.Task HoverShowsTheLineWhileTheIconIsLive()
	{
		_scenarios++;
		var main = NewMain((_, _) => { });
		try
		{
			await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
			await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
			var s = main.View.Sim!.State;
			// Two goblins on the tile under the pointer and one elsewhere.
			(s.GoblinX[1], s.GoblinY[1]) = (s.GoblinX[0], s.GoblinY[0]);
			void Point()
			{
				using var motion = new InputEventMouseMotion { Position = main.View.GlobalPosition + Cell(s.GoblinX[0], s.GoblinY[0]).GetCenter() };
				main._Input(motion);
			}
			GoblinReading Read(int goblin) => main.Inspection.Goblins.Single(r => r.Title.StartsWith(GoblinNames.For(goblin)));
			List<string> Shown() => main.FindChildren("Incident", "HBoxContainer", recursive: true, owned: false).OfType<HBoxContainer>()
				.Where(row => row.IsVisibleInTree())
				.Select(row => string.Join(" | ", row.FindChildren("*", "Label", recursive: true, owned: false).OfType<Label>().Select(label => label.Text)))
				.ToList();

			Point();
			Require(main.Inspection.Goblins.Count >= 2, $"The pointer found {main.Inspection.Goblins.Count} goblins.");
			Require(Read(0).Incident is null && Shown().Count == 0, "A goblin with no icon has a line in the hover.");

			foreach (var (incident, kind, named) in new (SimEvent, EventIconKind, string)[]
			{
				(new ScuffleStarted(0, 6), EventIconKind.Scuffle, GoblinNames.For(6)),
				(new TheftPickedUp(0, Goblins.Sim.Material.Grog), EventIconKind.Theft, "Grog"),
				(new ShirkStarted(0), EventIconKind.Shirk, ""),
				(new HaulCancelled(0), EventIconKind.LostHaul, ""),
			})
			{
				main.Icons.Observe([incident], s);
				Point();
				var icon = main.Icons.Of(0)!;
				Require(Read(0).Incident == new IncidentReading(kind, icon.Caption, icon.Line), $"{kind}: the hover does not carry the icon's words.");
				Require(Read(0).Incident!.Value.Caption.Contains(named), $"{kind}: the hover does not name {named}.");
				Require(Read(1).Incident is null, $"{kind}: the goblin sharing the tile was given the line.");
				Require(Shown().SequenceEqual([$"{icon.Caption} | \u201c{icon.Line}\u201d"]), $"{kind}: the panel shows {string.Join("; ", Shown())}.");
			}

			// Paused, the line stays as long as the icon.
			main.View.Sim.Apply(new SetPaused(true));
			Frames(main, 100, 0.1);
			Require(Read(0).Incident is not null && Shown().Count == 1, "A pause took the line out of the hover.");
			main.View.Sim.Apply(new SetPaused(false));

			// Expiry on a frame too short to run a tick: the hover and the map let go of it at once.
			var tick = s.Tick;
			_clocks[main].Usec += (ulong)(EventIconBoard.LifetimeSeconds * 1_000_000);
			main._Process(0);
			Require(s.Tick == tick && main.Icons.Active.Count == 0, "The icon did not expire without a tick.");
			Require(Read(0).Incident is null && Shown().Count == 0, "The hover kept the line after its icon went.");
		}
		finally { Dispose(main); }
	}

	// Real incidents reach Main._Process while another level is viewed: icons are made, hidden there, and shown on return to the goblins' level.
	void RealIncidentsWhileViewingAnotherLevel()
	{
		_scenarios++;
		var main = NewMain((_, sim) =>
		{
			sim.Apply(new SetSpeed(4));
			var s = sim.State;
			for (var g = 0; g < s.GoblinCount; g++)
				s.GoblinChaos[g] = 80;
		});
		try
		{
			var s = main.View.Sim!.State;
			Require(Enumerable.Range(0, s.GoblinCount).All(g => s.GoblinZ[g] == 0), "The goblins did not start on level 0.");
			Level(main, Key.Period);
			for (var frame = 0; frame < 4000 && main.Icons.Made == 0; frame++)
				Frames(main, 1, 0.05);
			Require(main.Icons.Made > 0, "An incident delivered while viewing level 1 made no icon: Main filters by the viewed level.");
			Require(main.Icons.Active.Count > 0, "The icon made while viewing level 1 is not on the board.");
			Require(Drawn(main).Count == 0, "Level 1 drew an icon for a goblin on level 0.");
			Level(main, Key.Comma);
			var onLevel0 = main.Icons.Active.Select(b => b.Goblin).Where(g => s.GoblinZ[g] == 0).OrderBy(g => g).ToList();
			Require(onLevel0.Count > 0 && Drawn(main).OrderBy(g => g).SequenceEqual(onLevel0), "Returning to level 0 did not show the icons made while away.");
		}
		finally { Dispose(main); }
	}

	// Run the real sim until something really happens: the icon is for the goblin it happened to, drawn from one event, and a still frame adds none.
	void RealIncidentsMakeIcons()
	{
		_scenarios++;
		var main = NewMain((_, sim) =>
		{
			sim.Apply(new SetSpeed(4));
			var s = sim.State;
			for (var g = 0; g < s.GoblinCount; g++)
				s.GoblinChaos[g] = 80;
		});
		try
		{
			var s = main.View.Sim!.State;
			var seen = new HashSet<EventIconKind>();
			var made = 0;
			for (var frame = 0; frame < 4000 && made == 0; frame++)
			{
				Frames(main, 1, 0.05);
				made = main.Icons.Made;
			}
			Require(made > 0, "A warren of goblins at 80 Chaos produced no icon in 4000 frames.");
			foreach (var icon in main.Icons.Active)
			{
				seen.Add(icon.Kind);
				var task = (GoblinTask)s.GoblinTask[icon.Goblin];
				var fits = icon.Kind switch
				{
					EventIconKind.Shirk => task is GoblinTask.Shirking,
					EventIconKind.Scuffle => task is GoblinTask.Scuffling,
					EventIconKind.Theft => GoblinTasks.IsTheftTask(task),
					_ => true,
				};
				Require(fits, $"A {icon.Kind} icon over {GoblinNames.For(icon.Goblin)}, who is {task}.");
			}

			// Frames that pass no time run no ticks and so make no icon.
			var count = main.Icons.Made;
			var tick = s.Tick;
			main.View.Sim!.Apply(new SetPaused(true));
			Frames(main, 200, 0.05);
			Require(s.Tick == tick && main.Icons.Made == count, "Paused frames ran ticks or made icons.");
		}
		finally { Dispose(main); }
	}

	// Two runs of one seed and one frame sequence, one through Main's callbacks (icons made and aged) and one bare: the saved
	// state, including the RNG, is identical. This synchronous comparison queues redraws but does not render them; CarryDrawChecks covers pixels.
	void PresentationLeavesTheSimAlone()
	{
		_scenarios++;
		var frames = new List<(double Delta, int Speed, bool Paused)>();
		var rng = new Random(7);
		var speed = 1;
		var paused = false;
		for (var i = 0; i < 2500; i++)
		{
			if (i % 400 == 0) speed = new[] { 1, 4, 2, 4 }[(i / 400) % 4];
			if (i % 300 == 150) paused = !paused;
			frames.Add((0.02 + rng.NextDouble() * 0.2, speed, paused));
		}

		var main = NewMain((_, sim) =>
		{
			var s = sim.State;
			for (var g = 0; g < s.GoblinCount; g++)
				s.GoblinChaos[g] = (byte)(60 + 5 * g);
		});
		try
		{
			var viaMain = main.View.Sim!;
			var seed = viaMain.State.Seed;
			var bare = Simulation.NewWorld(seed);
			bare.Apply(new SetPaused(false));
			for (var g = 0; g < bare.State.GoblinCount; g++)
				bare.State.GoblinChaos[g] = (byte)(60 + 5 * g);

			var viewZ = 0;
			foreach (var (delta, frameSpeed, framePaused) in frames)
			{
				foreach (var sim in new[] { viaMain, bare })
				{
					sim.Apply(new SetSpeed(frameSpeed));
					sim.Apply(new SetPaused(framePaused));
				}
				bare.Advance(delta);
				bare.DrainEvents();
				Frames(main, 1, delta);
				if (main.Icons.Active.Count > 0 && viewZ == 0)
					main.View.QueueRedraw();
			}

			Require(main.Icons.Made > 0, "The run made no icons, so it proves nothing.");
			Require(viaMain.State.Tick == bare.State.Tick && viaMain.State.Tick > 1000, $"The runs ended at ticks {viaMain.State.Tick} and {bare.State.Tick}.");
			Require(viaMain.State.Rng.State == bare.State.Rng.State, "The RNG state differs between the run with icons and the bare run.");
			Require(SimJson.Serialize(viaMain) == SimJson.Serialize(bare), "The saved state differs between the run with icons and the bare run.");
		}
		finally { Dispose(main); }
	}

	// A Hit and a death each put an icon over their goblin, and a death clears whatever the goblin had.
	void HitsAndDeathsMakeIcons()
	{
		_scenarios++;
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		sim.Apply(new SummonHeroes());
		var board = new EventIconBoard();

		board.Observe([new ShirkStarted(1), new GoblinHit(2, Hero: 0)], s);
		var hit = board.Of(2)!;
		Require(hit.Kind == EventIconKind.Hit && hit.Caption == "Taking a thumping from the Knight", $"A Knight's Hit made a {hit.Kind} icon captioned \"{hit.Caption}\".");
		Require(hit.Line.Length > 0 && !hit.Line.Contains('{'), $"A Hit's line reads \"{hit.Line}\".");

		board.Observe([new GoblinHit(1, Hero: 0), new GoblinDied(1, DeathCause.HeroHit)], s);
		var death = board.Of(1)!;
		Require(board.Active.Count == 2, $"A death left {board.Active.Count} icons, not the fallen goblin's one beside the other's.");
		Require(death.Kind == EventIconKind.Death && death.Caption == $"{GoblinNames.For(1)} has fallen", $"A death made a {death.Kind} icon captioned \"{death.Caption}\".");
		Require(death.Line.Length > 0 && !death.Line.Contains('{'), $"A death's line reads \"{death.Line}\".");
	}

	// The death's icon hangs over the empty tile where the goblin fell, for as long as any icon lasts, and the hover there names the fallen.
	void DeathIconShowsWhereTheGoblinFell()
	{
		_scenarios++;
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		(s.GoblinX[0], s.GoblinY[0]) = (5, 5);
		var board = new EventIconBoard();
		board.Observe([new ShirkStarted(0)], s);
		var view = new WarrenView { Sim = sim, Icons = board };
		GoblinTasks.Die(s, 0, -1);
		Require(view.LayoutIcons().Count == 0, "An icon from before the death hangs over the dead.");

		board.Observe([new GoblinDied(0, DeathCause.HeroHit)], s);
		var (icon, rect) = view.LayoutIcons().Single();
		Require(icon.Kind == EventIconKind.Death, $"The fallen goblin wears a {icon.Kind} icon.");
		var cell = Cell(5, 5);
		Require(rect.End.Y == cell.Position.Y - EventIconLayout.Gap && Math.Abs(rect.GetCenter().X - cell.GetCenter().X) <= 1,
			$"The death icon {rect} is not at the tile {cell} where the goblin fell.");

		var tile = s.TileIndex(5, 5, 0);
		var inspection = Inspector.Inspect(s, tile, board);
		Require(inspection.Goblins.Count == 0 && inspection.Fallen.Single() == new IncidentReading(icon.Kind, icon.Caption, icon.Line),
			"The hover over the tile does not carry the death's words.");
		var panel = new InspectorPanel();
		AddChild(panel);
		panel.Show(inspection);
		Require(panel.FallenCaptions.SequenceEqual([icon.Caption]), "The panel does not show the fallen goblin.");

		// A Hero standing where it fell is read along with it, and pushes nothing off the tile.
		sim.Apply(new SummonHeroes());
		s.HeroTile[0] = tile;
		var shared = Inspector.Inspect(s, tile, board);
		Require(shared.Heroes.Count == 1 && shared.Fallen.Count == 1, "A Hero on the tile hides the fallen.");
		Require(view.LayoutIcons().Single().Rect == rect, "A Hero on the fallen tile moved the death icon.");
		// One on the tile above is kept clear of.
		s.HeroTile[0] = s.TileIndex(5, 4, 0);
		var moved = view.LayoutIcons().Single().Rect;
		Require(!moved.Intersects(Cell(5, 4)), $"The death icon {moved} lies over the Hero above.");

		board.Advance(EventIconBoard.LifetimeSeconds);
		Require(view.LayoutIcons().Count == 0, "The death icon stayed.");
		panel.Show(Inspector.Inspect(s, tile, board));
		Require(!panel.FallenCaptions.Any(), "The fallen goblin's words outlived its icon.");
		RemoveChild(panel);
		panel.Free();
		view.Free();
	}

	// The whole path through Main: the I key brings the Party, the sim hits and kills, and each shows as its icon. Goblins never come back.
	void SummonedKnightKillsThroughMain()
	{
		_scenarios++;
		var main = NewMain((_, sim) => sim.Apply(new SetSpeed(4)));
		try
		{
			var s = main.View.Sim!.State;
			using var press = new InputEventKey { Keycode = Key.I, Pressed = true };
			main._UnhandledKeyInput(press);
			Require(s.HeroCount == 3, "I brought no Party.");
			// Two fresh Brutes can see a Party off without a loss. These are tired already, so that somebody falls on every seed.
			for (var g = 0; g < s.GoblinCount; g++)
				if ((Role)s.GoblinRole[g] == Role.Brute)
					s.GoblinHealth[g] = 6;

			var hits = new HashSet<int>();
			for (var frame = 0; frame < 2000 && !Enumerable.Range(0, s.GoblinCount).Any(s.IsDead); frame++)
			{
				Frames(main, 1, 0.025);
				hits.UnionWith(main.Icons.Active.Where(icon => icon.Kind == EventIconKind.Hit).Select(icon => icon.Goblin));
			}
			var fallen = Enumerable.Range(0, s.GoblinCount).Where(s.IsDead).ToList();
			Require(fallen.Count > 0, "No goblin fell to the Party in 2000 frames.");
			Require(hits.Contains(fallen[0]), "The fallen goblin showed no Hit icon first.");
			Require(main.Icons.Of(fallen[0])?.Kind == EventIconKind.Death, "The fallen goblin has no death icon.");
			Require(Drawn(main).Contains(fallen[0]), "The death icon is not drawn.");
		}
		finally { Dispose(main); }
	}

	static void Require(bool condition, string message)
	{
		if (!condition)
			throw new InvalidOperationException(message);
	}

	// Let the engine supply its capped delta after a real main-thread stall; a direct _Process(3.2) call cannot catch this.
	async System.Threading.Tasks.Task MainExpiresAfterEngineStall()
	{
		foreach (var speed in new[] { 1, 4 })
		{
			_scenarios++;
			var main = new Main();
			AddChild(main);
			try
			{
				main.View.Sim!.Apply(new SetSpeed(speed));
				await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
				await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
				main.Icons.Observe([new ShirkStarted(0)], main.View.Sim.State);
				var start = Time.GetTicksUsec();
				OS.DelayMsec(3200);
				await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
				await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
				var elapsed = (Time.GetTicksUsec() - start) / 1_000_000.0;
				GD.Print($"Engine stall {speed}×: {elapsed:F3}s elapsed, {main.Icons.Active.Count} icons remain.");
				Require(main.Icons.Active.Count == 0, $"{speed}×: an icon survived a real {elapsed:F3}s engine stall.");
			}
			finally { Dispose(main); }
		}
	}
}
