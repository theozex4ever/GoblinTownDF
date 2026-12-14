using System;
using System.Collections.Generic;
using Godot;
using Goblins.Sim;

namespace AThousandGoblinsDeep;

/// <summary>Draws one z-level of the warren, with one goblin sprite for every Role, larger for a Brute. Reads sim state; never writes it.</summary>
public partial class WarrenView : Node2D
{
	public const int CellSize = 18;

	public static readonly Color FloorColor = new(0.62f, 0.62f, 0.64f);
	static readonly Color StoneColor = new(0.36f, 0.40f, 0.48f);
	static readonly Color GridColor = new(0f, 0f, 0f, 0.05f);
	public static readonly Color OpenAirColor = new(0.07f, 0.06f, 0.055f);
	static readonly Color DirtEdgeColor = new(0.60f, 0.40f, 0.24f);
	static readonly Color StoneEdgeColor = new(0.48f, 0.50f, 0.56f);
	public static readonly Color StairsColor = new(0.76f, 0.56f, 0.30f);
	public static readonly Color DesignationColor = new(1f, 0.85f, 0.2f);
	public static readonly Color UnreachableColor = new(0.55f, 0.55f, 0.55f);
	static readonly Color ProgressColor = new(1f, 0.85f, 0.2f, 0.55f);
	// A right-drag unmakes, so its box is red whatever the Tool.
	public static readonly Color RemovalColor = new(0.92f, 0.36f, 0.28f);
	static readonly Color HoverColor = new(1f, 1f, 1f, 0.85f);
	public static readonly Color GoblinColor = new(0.35f, 0.75f, 0.30f);
	public static readonly Color FaintGoblinColor = new(0.35f, 0.75f, 0.30f, 0.35f);
	// A Starving goblin's body, tinted from healthy green to a sickly yellow.
	public static readonly Color StarvingGoblinColor = new(0.78f, 0.72f, 0.22f);
	// A shirking goblin wears a lilac ring and a lilac band across its body.
	public static readonly Color ShirkColor = new(0.80f, 0.45f, 0.95f);
	/// <summary>The ring round a goblin in a fight, and the cross over one that is scuffling: a hot orange, clear of the lilac of a shirk.</summary>
	public static readonly Color FightColor = new(0.98f, 0.45f, 0.12f);
	/// <summary>The ring round a goblin recovering from a scuffle: the fight colour, banked down.</summary>
	public static readonly Color FightRestColor = new(0.62f, 0.34f, 0.22f);
	/// <summary>The ring and the mask on a goblin stealing, in any stage of a theft: a crimson clear of the lilac, the orange and the colours of Grub and Grog.</summary>
	public static readonly Color ThiefColor = new(0.78f, 0.10f, 0.20f);
	public const int PipSize = 4;
	// The bar over a hurt goblin: what is left of its Health, on a dark backing as long as the whole of it.
	public static readonly Color HealthColor = new(0.96f, 0.26f, 0.24f);
	public static readonly Color HealthBackColor = new(0.10f, 0.04f, 0.04f);
	/// <summary>The paper of a chat bubble, its rim and its two inks: the line, and the goblin's name over it.</summary>
	public static readonly Color BubbleFillColor = new(0.97f, 0.94f, 0.84f);
	public static readonly Color BubbleRimColor = new(0.10f, 0.09f, 0.08f);
	public static readonly Color BubbleTextColor = new(0.14f, 0.12f, 0.10f);
	public static readonly Color BubbleNameColor = new(0.45f, 0.40f, 0.34f);
	/// <summary>The symbol on a bubble for an eaten Haul: the grey of a Haul with nowhere to go, darker for the paper.</summary>
	public static readonly Color LostHaulColor = new(0.38f, 0.42f, 0.50f);
	static readonly Color LooseDirtColor = new(0.55f, 0.36f, 0.18f);
	static readonly Color GrubColor = new(0.93f, 0.52f, 0.48f);
	static readonly Color FungusColor = new(0.64f, 0.42f, 0.82f);
	static readonly Color GrogColor = new(0.18f, 0.72f, 0.74f);
	public static readonly Color WaitingHaulColor = new(0.55f, 0.55f, 0.55f);
	public static readonly Color PileTint = new(0.70f, 0.92f, 0.55f, 0.6f);
	public static readonly Color GrubPitTint = new(0.82f, 0.60f, 0.28f, 0.6f);
	public static readonly Color FungusFarmTint = new(0.30f, 0.58f, 0.42f, 0.6f);
	public static readonly Color BreweryTint = new(0.75f, 0.32f, 0.28f, 0.6f);
	// A Brewery whose Brews wait, because no Pile in reach has room for Grog.
	public static readonly Color WaitingBreweryTint = new(0.55f, 0.55f, 0.55f, 0.6f);
	public static readonly Color SleepingHeapTint = new(0.42f, 0.48f, 0.90f, 0.6f);
	static readonly Color SleepColor = new(0.45f, 0.52f, 0.95f);
	// The "zzz" over a sleeping goblin.
	public static readonly Color ZzzColor = new(0.92f, 0.96f, 1f);
	public const int ZzzFontSize = 9;
	// A material whose count has reached the Pile's capacity is drawn dark on a bright chip.
	public static readonly Color FullCountChipColor = new(1f, 0.85f, 0.2f);
	static readonly Color FullCountTextColor = new(0.12f, 0.10f, 0.06f);
	public const int CountFontSize = 8;
	public const int CarriedSize = 6;
	Texture2D _gruntSprite = null!;
	Texture2D _surface = null!;
	Texture2D _dirtFloor = null!;
	Texture2D _dirtSolid = null!;
	Texture2D _stoneFloor = null!;
	Texture2D _stoneSolid = null!;

	public override void _Ready()
	{
		TextureFilter = TextureFilterEnum.Nearest;
		_gruntSprite = GD.Load<Texture2D>("res://art/goblins/grunt-idle.png");
		_surface = GD.Load<Texture2D>("res://art/terrain/surface.png");
		_dirtFloor = GD.Load<Texture2D>("res://art/terrain/dirt-floor.png");
		_dirtSolid = GD.Load<Texture2D>("res://art/terrain/dirt-solid.png");
		_stoneFloor = GD.Load<Texture2D>("res://art/terrain/stone-floor.png");
		_stoneSolid = GD.Load<Texture2D>("res://art/terrain/stone-solid.png");
	}

	public Simulation? Sim { get; set; }
	public int ViewZ { get; set; }

	/// <summary>The chat bubbles to draw over their goblins, or null for none. Read only; the view never changes the board.</summary>
	public BubbleBoard? Bubbles { get; set; }

	/// <summary>The cells a drag in progress has swept (corners in any order), outlined as it goes.</summary>
	public (Vector2I From, Vector2I To)? Selection { get; set; }

	/// <summary>The colour of the drag box: what the Tool makes, or <see cref="RemovalColor"/> for a right-drag.</summary>
	public Color SelectionColor { get; set; } = Colors.White;

	/// <summary>The map cell under the cursor, outlined; null with the cursor off the map.</summary>
	public Vector2I? Hover { get; set; }

	public override void _Draw()
	{
		if (Sim is null)
			return;

		var s = Sim.State;
		for (var y = 0; y < s.Height; y++)
		for (var x = 0; x < s.Width; x++)
		{
			var tile = s.TileIndex(x, y, ViewZ);
			var kind = s.KindAt(tile);
			var rect = new Rect2(x * CellSize, y * CellSize, CellSize, CellSize);
			if (kind == TileKind.OpenAir)
				DrawRect(rect, OpenAirColor);
			else
			{
				var stone = s.MaterialAt(tile) == Goblins.Sim.Material.Stone;
				var texture = kind == TileKind.Solid ? (stone ? _stoneSolid : _dirtSolid)
					: stone ? _stoneFloor : ViewZ == 0 ? _surface : _dirtFloor;
				// Cosmetic orientation comes from coordinates, so drawing never advances the simulation's RNG.
				DrawTextureRect(texture, rect, tile: false, transpose: kind == TileKind.Solid && ((x + y + ViewZ) & 1) != 0);
				if (kind == TileKind.Solid)
					DrawSolidEdges(s, tile, x, y, rect, stone ? StoneEdgeColor : DirtEdgeColor);
			}
			DrawRect(rect, GridColor, filled: false);

			// Stairs get rungs on every level they link, so both ends read as stairs.
			if (kind == TileKind.Stairs)
			{
				DrawRect(rect.Grow(-3), OpenAirColor);
				DrawLine(rect.Position + new Vector2(4, 3), rect.Position + new Vector2(4, CellSize - 3), StairsColor, 1);
				DrawLine(rect.Position + new Vector2(CellSize - 4, 3), rect.Position + new Vector2(CellSize - 4, CellSize - 3), StairsColor, 1);
				for (var rung = 1; rung <= 3; rung++)
				{
					var ry = rect.Position.Y + rung * CellSize / 4f;
					DrawLine(new Vector2(rect.Position.X + 3, ry), new Vector2(rect.End.X - 3, ry), StairsColor, 2);
				}
			}

			// Piles show their two best materials, full ones first, with an icon and a count. Loose icons keep their shape
			// while greyed out for a Haul that cannot reach storage.
			if (s.IsPile(tile))
			{
				DrawRect(rect, PileTint);
				DrawTextureRect(RoomSprites.Get(RoomKind.Pile), rect, tile: false);
				PileCounts.Pick(s, tile, out var first, out var second);
				DrawPileCount(s, tile, first, 0, rect);
				DrawPileCount(s, tile, second, 1, rect);
			}
			else
			{
				if (s.RoomAt(tile) == RoomKind.GrubPit)
					DrawRect(rect, GrubPitTint);
				else if (s.RoomAt(tile) == RoomKind.FungusFarm)
					DrawRect(rect, FungusFarmTint);
				else if (s.RoomAt(tile) == RoomKind.Brewery)
					DrawRect(rect, BrewSystem.IsWaiting(s, tile) ? WaitingBreweryTint : BreweryTint);
				else if (s.RoomAt(tile) == RoomKind.SleepingHeap)
					DrawRect(rect, SleepingHeapTint);
				var room = s.RoomAt(tile);
				if (room != RoomKind.None)
					DrawTextureRect(RoomSprites.Get(room, waiting: room == RoomKind.Brewery && BrewSystem.IsWaiting(s, tile)), rect, tile: false);
				for (var material = Goblins.Sim.Material.Dirt; (int)material <= SimState.CountedMaterials; material++)
					if (s.LooseCount(tile, material) > 0)
						DrawMaterial(material, LooseSquare(rect, (int)material - 1), waiting: !s.IsHaulReachable(tile, material));
			}

			if (s.DesignationAt(tile) == DesignationKind.None)
				continue;

			var progress = s.DigProgress[tile];
			if (progress > 0)
			{
				var fill = (float)progress / MaterialRules.DigTicks(s.MaterialAt(tile));
				var height = rect.Size.Y * fill;
				DrawRect(new Rect2(rect.Position.X, rect.End.Y - height, rect.Size.X, height), ProgressColor);
			}
			// A Designation no goblin can reach yet waits greyed out, and lights up when a dug tile opens a path.
			DrawRect(rect.Grow(-1), s.IsReachable(tile) ? DesignationColor : UnreachableColor, filled: false, width: 2);
		}

		// Every body first, then every carried icon, so a goblin standing on a carrier's tile cannot cover its item.
		for (var g = 0; g < s.GoblinCount; g++)
		{
			// The dead leave no corpse. Past here they are Idle and hold nothing, so only the pip and the bar need to ask again.
			if (s.IsDead(g))
				continue;
			var dz = s.GoblinZ[g] - ViewZ;
			// The body first, so a ring stays visible round a Brute, whose body reaches past the ring.
			if (dz == 0)
				DrawTextureRect(_gruntSprite, BodyRect(s, g), tile: false, modulate: BodyColor(s, g));
			else if (Math.Abs(dz) == 1)
				DrawRect(MarkerRect(s, g, dz), FaintGoblinColor);
			if (dz == 0 && (GoblinTask)s.GoblinTask[g] == GoblinTask.Shirking)
				DrawRect(MarkerRect(s, g, dz).Grow(2), ShirkColor, filled: false, width: 2);
			else if (dz == 0 && FightRingColor((GoblinTask)s.GoblinTask[g]) is { } ring)
				DrawRect(MarkerRect(s, g, dz).Grow(2), ring, filled: false, width: 2);
			else if (dz == 0 && GoblinTasks.IsTheftTask((GoblinTask)s.GoblinTask[g]))
				DrawRect(MarkerRect(s, g, dz).Grow(2), ThiefColor, filled: false, width: 2);
		}

		// A scuffler carries nothing either, so its cross has the body to itself; the pip and a hovering cursor still draw over it.
		for (var g = 0; g < s.GoblinCount; g++)
		{
			var task = (GoblinTask)s.GoblinTask[g];
			if (s.GoblinZ[g] != ViewZ || task is not (GoblinTask.Scuffling or GoblinTask.Scuffled))
				continue;
			var marker = MarkerRect(s, g, 0);
			DrawLine(marker.Position, marker.End, FightColor, 2);
			DrawLine(new Vector2(marker.End.X, marker.Position.Y), new Vector2(marker.Position.X, marker.End.Y), FightColor, 2);
		}

		// A thief's mask lies across the top of its body, above the unit it carries, which draws over the middle in its own colour.
		for (var g = 0; g < s.GoblinCount; g++)
			if (s.GoblinZ[g] == ViewZ && GoblinTasks.IsTheftTask((GoblinTask)s.GoblinTask[g]))
				DrawRect(ThiefMaskRect(MarkerRect(s, g, 0)), ThiefColor);

		// A shirker carries nothing, so its band has the body to itself; the pip and a hovering cursor still draw over it.
		for (var g = 0; g < s.GoblinCount; g++)
			if (s.GoblinZ[g] == ViewZ && (GoblinTask)s.GoblinTask[g] == GoblinTask.Shirking)
				DrawRect(ShirkBandRect(MarkerRect(s, g, 0)), ShirkColor);

		for (var g = 0; g < s.GoblinCount; g++)
		{
			var carried = (Goblins.Sim.Material)s.GoblinCarry[g];
			if (s.GoblinZ[g] != ViewZ || carried == Goblins.Sim.Material.None)
				continue;

			// Carriers on one tile share its marker, a grid slot each in goblin order.
			var slot = 0;
			var carriers = 1;
			for (var other = 0; other < s.GoblinCount; other++)
			{
				if (other == g || s.GoblinCarry[other] == (byte)Goblins.Sim.Material.None
					|| s.GoblinX[other] != s.GoblinX[g] || s.GoblinY[other] != s.GoblinY[g] || s.GoblinZ[other] != s.GoblinZ[g])
					continue;
				carriers++;
				if (other < g)
					slot++;
			}
			DrawMaterial(carried, CarriedRect(MarkerRect(s, g, 0), slot, carriers));
		}

		// A sleeping goblin carries nothing, so its "zzz" has the body to itself.
		for (var g = 0; g < s.GoblinCount; g++)
			if (s.GoblinZ[g] == ViewZ && (GoblinTask)s.GoblinTask[g] == GoblinTask.Sleeping)
				DrawString(ThemeDB.FallbackFont, ZzzBaseline(MarkerRect(s, g, 0)), "zzz", HorizontalAlignment.Left, -1, ZzzFontSize, ZzzColor);

		// A craving goblin wears a pip in the colour of its Need, over the body, anything it carries and its "zzz". With
		// Cravings for several Needs it wears the one it would act on first.
		for (var g = 0; g < s.GoblinCount; g++)
		{
			var craving = NeedRules.LeadingCraving(s.GoblinGrub[g], s.GoblinGrog[g], s.GoblinSleep[g]);
			if (s.GoblinZ[g] == ViewZ && !s.IsDead(g) && craving != Need.None)
				DrawRect(PipRect(MarkerRect(s, g, 0)), NeedColor(craving));
		}

		for (var g = 0; g < s.GoblinCount; g++)
		{
			var most = HealthRules.MaxOf((Role)s.GoblinRole[g]);
			if (s.GoblinZ[g] != ViewZ || s.IsDead(g) || s.GoblinHealth[g] >= most)
				continue;
			var bar = HealthBarRect(new Rect2(s.GoblinX[g] * CellSize, s.GoblinY[g] * CellSize, CellSize, CellSize));
			DrawRect(bar, HealthBackColor);
			DrawRect(HealthFillRect(bar, s.GoblinHealth[g], most), HealthColor);
		}

		// Heroes stand over the goblins and their marks: they are narrow enough for a goblin under one to show at its sides.
		DrawHeroes(s);

		if (Selection is { } sel)
		{
			var min = new Vector2I(Math.Min(sel.From.X, sel.To.X), Math.Min(sel.From.Y, sel.To.Y));
			var max = new Vector2I(Math.Max(sel.From.X, sel.To.X), Math.Max(sel.From.Y, sel.To.Y));
			var box = new Rect2(min.X * CellSize, min.Y * CellSize, (max.X - min.X + 1) * CellSize, (max.Y - min.Y + 1) * CellSize);
			DrawRect(box, new Color(SelectionColor, 0.3f));
			DrawRect(box, SelectionColor, filled: false, width: 2);
		}

		if (Hover is { } hover)
			DrawRect(new Rect2(hover.X * CellSize, hover.Y * CellSize, CellSize, CellSize), HoverColor, filled: false, width: 1);

		// Chat bubbles last, over everything on the map; they take no input, being only drawn.
		var bubbles = LayoutBubbles();
		// Tails can cross other bubbles in a crowd; every paper body and its text must cover every tail.
		foreach (var (_, rect, anchor) in bubbles)
			DrawBubbleTail(rect, anchor);
		foreach (var (bubble, rect, _) in bubbles)
			DrawBubble(bubble, rect);
	}

	// Only exposed faces get a lip; adjoining Solid tiles stay one continuous mass.
	void DrawSolidEdges(SimState s, int tile, int x, int y, Rect2 rect, Color color)
	{
		var edge = rect.Grow(-1);
		if (x > 0 && s.KindAt(tile - 1) != TileKind.Solid)
			DrawLine(edge.Position, new Vector2(edge.Position.X, edge.End.Y), color, 2);
		if (x + 1 < s.Width && s.KindAt(tile + 1) != TileKind.Solid)
			DrawLine(new Vector2(edge.End.X, edge.Position.Y), edge.End, color, 2);
		if (y > 0 && s.KindAt(tile - s.Width) != TileKind.Solid)
			DrawLine(edge.Position, new Vector2(edge.End.X, edge.Position.Y), color, 2);
		if (y + 1 < s.Height && s.KindAt(tile + s.Width) != TileKind.Solid)
			DrawLine(new Vector2(edge.Position.X, edge.End.Y), edge.End, color, 2);
	}

	/// <summary>
	/// Each bubble on show whose goblin is on the viewed level, with the rectangle it is drawn in and the goblin's marker it hangs from. The rectangles
	/// are placed in the board's order (oldest first), each clear of the ones before it and, where the map has room, of every goblin's tile.
	/// </summary>
	public List<(Bubble Bubble, Rect2 Rect, Rect2 Anchor)> LayoutBubbles()
	{
		var laid = new List<(Bubble, Rect2, Rect2)>();
		if (Sim is null || Bubbles is null || Bubbles.Active.Count == 0)
			return laid;

		var s = Sim.State;
		var map = new Vector2(s.Width, s.Height) * CellSize;
		var cells = new List<Rect2>();
		for (var g = 0; g < s.GoblinCount; g++)
			if (s.GoblinZ[g] == ViewZ && !s.IsDead(g))
				cells.Add(new Rect2(s.GoblinX[g] * CellSize, s.GoblinY[g] * CellSize, CellSize, CellSize));

		var placed = new List<Rect2>();
		foreach (var bubble in Bubbles.Active)
		{
			if (bubble.Goblin >= s.GoblinCount || s.IsDead(bubble.Goblin) || s.GoblinZ[bubble.Goblin] != ViewZ)
				continue;
			var cell = new Rect2(s.GoblinX[bubble.Goblin] * CellSize, s.GoblinY[bubble.Goblin] * CellSize, CellSize, CellSize);
			var rect = BubbleLayout.Place(cell, BubbleLayout.Measure(bubble), map, placed, cells);
			placed.Add(rect);
			laid.Add((bubble, rect, MarkerRect(s, bubble.Goblin, 0)));
		}
		return laid;
	}

	/// <summary>The colour of a bubble's symbol: the map's own colour for that misbehaviour.</summary>
	public static Color BubbleColor(BubbleKind kind) => kind switch
	{
		BubbleKind.Shirk => ShirkColor,
		BubbleKind.Scuffle => FightColor,
		BubbleKind.Theft => ThiefColor,
		_ => LostHaulColor,
	};

	/// <summary>The middle of the symbol on a bubble drawn in <paramref name="rect"/>.</summary>
	public static Vector2 BubbleSymbolCentre(Rect2 rect) => new(rect.Position.X + BubbleLayout.Pad + BubbleLayout.SymbolSize / 2f, rect.GetCenter().Y);

	void DrawBubbleTail(Rect2 rect, Rect2 anchor)
	{
		var toward = new Vector2(Math.Clamp(rect.GetCenter().X, anchor.Position.X, anchor.End.X), Math.Clamp(rect.GetCenter().Y, anchor.Position.Y, anchor.End.Y));
		var from = new Vector2(Math.Clamp(toward.X, rect.Position.X + 4, rect.End.X - 4), Math.Clamp(toward.Y, rect.Position.Y, rect.End.Y));
		DrawLine(from, toward, BubbleRimColor, 3);
		DrawLine(from, toward, BubbleFillColor, 1);
	}

	// A paper bubble with its goblin's name over its line and the symbol of what it did at the left.
	void DrawBubble(Bubble bubble, Rect2 rect)
	{
		DrawRect(rect.Grow(1), BubbleRimColor);
		DrawRect(rect, BubbleFillColor);

		var colour = BubbleColor(bubble.Kind);
		var centre = BubbleSymbolCentre(rect);
		const float r = BubbleLayout.SymbolSize / 2f;
		switch (bubble.Kind)
		{
			case BubbleKind.Shirk:
				DrawArc(centre, r - 1, 0, Mathf.Tau, 20, colour, 2);
				DrawLine(centre + new Vector2(-r + 2, r - 2), centre + new Vector2(r - 2, -r + 2), colour, 2);
				break;
			case BubbleKind.Scuffle:
				for (var spoke = 0; spoke < 8; spoke++)
				{
					var direction = Vector2.Right.Rotated(spoke * Mathf.Tau / 8);
					DrawLine(centre + direction * 2, centre + direction * r, colour, 2);
				}
				DrawCircle(centre, 2, colour);
				break;
			case BubbleKind.Theft:
				DrawRect(new Rect2(centre.X - r, centre.Y - 3, 2 * r, 6), colour);
				DrawRect(new Rect2(centre.X - r + 2, centre.Y - 1, 3, 2), BubbleFillColor);
				DrawRect(new Rect2(centre.X + r - 5, centre.Y - 1, 3, 2), BubbleFillColor);
				break;
			default:
				DrawRect(new Rect2(centre.X - r + 1, centre.Y - r + 1, 2 * r - 2, 2 * r - 2), colour, filled: false, width: 2);
				DrawLine(centre + new Vector2(-r + 3, -r + 3), centre + new Vector2(r - 3, r - 3), colour, 2);
				DrawLine(centre + new Vector2(r - 3, -r + 3), centre + new Vector2(-r + 3, r - 3), colour, 2);
				break;
		}

		var font = ThemeDB.FallbackFont;
		var left = rect.Position.X + BubbleLayout.Pad + BubbleLayout.SymbolSize + BubbleLayout.Gap;
		var top = rect.Position.Y + BubbleLayout.Pad;
		var ascent = font.GetAscent(BubbleLayout.FontSize);
		var nameHeight = font.GetStringSize(bubble.Name, HorizontalAlignment.Left, -1, BubbleLayout.FontSize).Y;
		DrawString(font, new Vector2(left, top + ascent), bubble.Name, HorizontalAlignment.Left, -1, BubbleLayout.FontSize, BubbleNameColor);
		DrawMultilineString(font, new Vector2(left, top + nameHeight + ascent), bubble.Line, HorizontalAlignment.Left, BubbleLayout.MaxTextWidth, BubbleLayout.FontSize, -1, BubbleTextColor);
	}

	/// <summary>The ring round a goblin in a stage of a fight, or null for any other Task: hot while it pursues or scuffles, banked down while it recovers.</summary>
	public static Color? FightRingColor(GoblinTask task) => task switch
	{
		GoblinTask.Pursuing or GoblinTask.Scuffling or GoblinTask.Scuffled => FightColor,
		GoblinTask.Recovering => FightRestColor,
		_ => null,
	};

	/// <summary>Preserves the sprite's palette, or tints it while the goblin is Starving.</summary>
	public static Color BodyColor(SimState s, int goblin) => NeedRules.IsStarving(s.GoblinGrub[goblin]) ? StarvingGoblinColor : Colors.White;

	// A Brute's sprite spills this far past each side of its tile.
	const int BruteGrow = 3;

	/// <summary>Where a goblin's sprite is drawn: its tile, or a little past it on every side for a Brute.</summary>
	static Rect2 BodyRect(SimState s, int goblin)
	{
		var cell = new Rect2(s.GoblinX[goblin] * CellSize, s.GoblinY[goblin] * CellSize, CellSize, CellSize);
		return (Role)s.GoblinRole[goblin] == Role.Brute ? cell.Grow(BruteGrow) : cell;
	}

	/// <summary>The Health bar of a goblin on the tile <paramref name="cell"/>: across its top edge, above the sprite's face and clear of a craving pip.</summary>
	public static Rect2 HealthBarRect(Rect2 cell) => new(cell.Position.X + 2, cell.Position.Y - 1, cell.Size.X - 4, 3);

	/// <summary>The part of a Health <paramref name="bar"/> that is filled, in whole pixels, never less than one for a living goblin.</summary>
	public static Rect2 HealthFillRect(Rect2 bar, int health, int most) =>
		new(bar.Position, new Vector2(Mathf.Ceil(bar.Size.X * health / most), bar.Size.Y));

	/// <summary>The pip of a craving goblin, in the top right corner of its <paramref name="marker"/>, half outside it.</summary>
	public static Rect2 PipRect(Rect2 marker) => new(marker.End.X - PipSize + 1, marker.Position.Y - 1, PipSize, PipSize);

	/// <summary>The band across the middle of a shirking goblin's <paramref name="marker"/>: its full width and 3 px tall, clear of the pip in the top right corner.</summary>
	public static Rect2 ShirkBandRect(Rect2 marker) => new(marker.Position.X, marker.Position.Y + (int)marker.Size.Y / 2 - 1, marker.Size.X, 3);

	/// <summary>The mask across the top of a thieving goblin's <paramref name="marker"/>: its full width and 2 px tall, above the unit it carries and clear of a shirk's band.</summary>
	public static Rect2 ThiefMaskRect(Rect2 marker) => new(marker.Position.X, marker.Position.Y + 1, marker.Size.X, 2);

	/// <summary>Where the "zzz" of a sleeping goblin starts: along the lower part of its <paramref name="marker"/>, clear of the pip in the top right corner.</summary>
	public static Vector2 ZzzBaseline(Rect2 marker) => marker.Position + new Vector2(0, ZzzFontSize + 2);

	/// <summary>The colour of a Need's pip: its material's colour for Grub and Grog.</summary>
	public static Color NeedColor(Need need) => need switch
	{
		Need.Grub => GrubColor,
		Need.Grog => GrogColor,
		Need.Sleep => SleepColor,
		_ => throw new ArgumentOutOfRangeException(nameof(need), need, "No colour for this Need."),
	};

	/// <summary>A material's count colour and the fallback for a crowded carried icon too small to show its shape.</summary>
	public static Color MaterialColor(Goblins.Sim.Material material) => material switch
	{
		Goblins.Sim.Material.Dirt => LooseDirtColor,
		Goblins.Sim.Material.Stone => StoneColor,
		Goblins.Sim.Material.Grub => GrubColor,
		Goblins.Sim.Material.Fungus => FungusColor,
		Goblins.Sim.Material.Grog => GrogColor,
		_ => throw new ArgumentOutOfRangeException(nameof(material), material, "No colour for this material."),
	};

	public const int LooseSize = 6;

	/// <summary>
	/// The loose square of the material in <paramref name="slot"/> (its number less one), in a tile's <paramref name="rect"/>:
	/// a grid of squares filling the tile, three to a row, in Material order. Nine materials fit before it needs a new layout.
	/// </summary>
	public static Rect2 LooseSquare(Rect2 rect, int slot)
	{
		var columns = CellSize / LooseSize;
		return new Rect2(rect.Position.X + slot % columns * LooseSize, rect.Position.Y + slot / columns * LooseSize, LooseSize, LooseSize);
	}

	/// <summary>Where the count in <paramref name="slot"/> (0 or 1) starts on a Pile tile.</summary>
	public static Vector2 CountBaseline(Rect2 rect, int slot) => rect.Position + new Vector2(8, 8 + slot * 8);

	/// <summary>The material icon to the left of a Pile count.</summary>
	public static Rect2 PileIconRect(Rect2 rect, int slot) => new(rect.Position + new Vector2(1, 1 + slot * 8), new Vector2(6, 6));

	static Rect2 MarkerRect(SimState s, int goblin, int dz)
	{
		var inset = dz == 0 ? 3 : 6;
		return new Rect2(
			s.GoblinX[goblin] * CellSize + inset,
			s.GoblinY[goblin] * CellSize + inset,
			CellSize - 2 * inset,
			CellSize - 2 * inset);
	}

	/// <summary>
	/// The small square of material for carrier number <paramref name="slot"/> of <paramref name="carriers"/> on one tile.
	/// The squares form a centred grid of whole pixels inside the goblin <paramref name="marker"/>, one pixel apart: a
	/// lone carrier gets one <see cref="CarriedSize"/> square, and the squares shrink as more carriers share the tile,
	/// so any number up to the goblin cap fits and none overlap.
	/// </summary>
	public static Rect2 CarriedRect(Rect2 marker, int slot, int carriers)
	{
		var side = (int)Math.Min(marker.Size.X, marker.Size.Y);
		var columns = (int)Math.Ceiling(Math.Sqrt(carriers));
		var rows = (carriers + columns - 1) / columns;
		var size = Math.Max(1, Math.Min(CarriedSize, (side - (columns - 1)) / columns));
		var left = marker.Position.X + ((int)marker.Size.X - (columns * size + columns - 1)) / 2;
		var top = marker.Position.Y + ((int)marker.Size.Y - (rows * size + rows - 1)) / 2;
		return new Rect2(left + slot % columns * (size + 1), top + slot / columns * (size + 1), size, size);
	}

	/// <summary>The chip behind a full count whose text starts at <paramref name="baseline"/>: one pixel of margin each side, and the glyph height above the baseline.</summary>
	public static Rect2 CountChipRect(Vector2 baseline, float textWidth) =>
		new(baseline.X - 1, baseline.Y - (CountFontSize - 2), textWidth + 2, CountFontSize - 2);

	// No material in the slot draws nothing, so an empty Pile is only its tint.
	void DrawPileCount(SimState s, int tile, Goblins.Sim.Material material, int slot, Rect2 rect)
	{
		if (material != Goblins.Sim.Material.None)
		{
			DrawMaterial(material, PileIconRect(rect, slot));
			DrawCount(s.StoredCount(tile, material), CountBaseline(rect, slot), MaterialColor(material));
		}
	}

	void DrawMaterial(Goblins.Sim.Material material, Rect2 rect, bool waiting = false)
	{
		// A one- or two-pixel slot cannot convey a silhouette; keep crowded carriers distinguishable by colour.
		if (rect.Size.X < 3 || rect.Size.Y < 3)
			DrawRect(rect, waiting ? WaitingHaulColor : MaterialColor(material));
		else
			DrawTextureRect(MaterialSprites.Get(material, waiting), rect, tile: false);
	}

	// A count at the Pile's capacity is highlighted.
	void DrawCount(int count, Vector2 baseline, Color color)
	{
		if (count <= 0)
			return;

		var label = CountLabel.Format(count);
		// Counts need a quiet backing over the storage rack, with the existing bright highlight at capacity.
		var width = ThemeDB.FallbackFont.GetStringSize(label, HorizontalAlignment.Left, -1, CountFontSize).X;
		DrawRect(CountChipRect(baseline, width), count >= SimState.PileCapacity ? FullCountChipColor : new Color(0.10f, 0.09f, 0.07f, 0.92f));
		if (count >= SimState.PileCapacity)
		{
			color = FullCountTextColor;
		}
		DrawString(ThemeDB.FallbackFont, baseline, label, HorizontalAlignment.Left, -1, CountFontSize, color);
	}
}
