using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Goblins.Sim;
using Material = Goblins.Sim.Material;

namespace AThousandGoblinsDeep;

/// <summary>
/// Checks where carried-material squares, loose squares and Pile counts are drawn. The layout is pure geometry and always runs. The pixel checks
/// render the warren into an image and read pixels, so they need a real renderer: with --headless they print a skip
/// and report the pixel scenarios as skipped, which means a run with no display does not check drawing.
/// </summary>
public partial class CarryDrawChecks : Node
{
	static readonly Material[] Materials = Enum.GetValues<Material>()[1..];
	// What a terrain atlas shows at pixel (x, y) of map cell (cx, cy) on level z, clear of any wall's edge or shadow.
	static Color TerrainPixel(string name, int cx, int cy, int z, int x = 9, int y = 9) => ArtSampling.Terrain(name, cx, cy, z, x, y);

	public override async void _Ready()
	{
		try
		{
			LayoutChecks();
			ColourChecks();
			LooseLayoutChecks();
			PipLayoutCheck();
			ZzzLayoutCheck();
			ShirkLayoutCheck();
			FightLayoutCheck();
			ThiefLayoutCheck();
			RoomPieceCheck();
			RoomGroundShapeCheck();
			RoomPropCheck();
			RoomArtCheck();

			if (DisplayServer.GetName() == "headless")
			{
				GD.Print("Carry draw checks: layout checks passed; the 24 pixel scenarios were SKIPPED, not passed: no renderer under --headless.");
				GetTree().Quit();
				return;
			}

			await TerrainCheck();
			await GruntSpriteCheck();
			await BruteSpriteCheck();
			await ResourceSpriteCheck();
			await NearerInFrontCheck();
			await RoomSpriteCheck();
			await RoomShapesCheck();
			await CoveredByBodyCheck();
			await FullTileCheck();
			await FullCountCheck();
			await TwoCountsCheck();
			await LooseSquaresCheck();
			await NeedMarksCheck();
			await GrubPitDrawCheck();
			await SleepMarksCheck();
			await FungusFarmDrawCheck();
			await BreweryDrawCheck();
			await ShirkMarkCheck();
			await FightMarkCheck();
			await ThiefMarkCheck();
			await EventIconCheck();
			await EventIconPileUpCheck();
			await EventIconKeepsCuesCheck();
			await EventIconOffLevelCheck();
			await HeroEventIconCheck();
			GD.Print("Carry draw checks passed (layout, colours, count order, 24 pixel scenarios).");
			GetTree().Quit();
		}
		catch (Exception error)
		{
			GD.PushError(error.ToString());
			GetTree().Quit(1);
		}
	}

	// For every number of carriers on one tile up to the goblin cap, each square lies inside the marker and no two overlap.
	static void LayoutChecks()
	{
		var marker = new Rect2(3, 3, WarrenView.CellSize - 6, WarrenView.CellSize - 6);
		for (var carriers = 1; carriers <= SimState.InitialGoblinCapacity; carriers++)
		{
			var rects = new Rect2[carriers];
			for (var slot = 0; slot < carriers; slot++)
			{
				rects[slot] = WarrenView.CarriedRect(marker, slot, carriers);
				Require(rects[slot].Size.X >= 1 && rects[slot].Size.Y >= 1, $"{carriers} carriers: slot {slot} is empty.");
				Require(marker.Encloses(rects[slot]), $"{carriers} carriers: slot {slot} {rects[slot]} leaves the marker {marker}.");
				for (var other = 0; other < slot; other++)
					Require(!rects[slot].Intersects(rects[other]), $"{carriers} carriers: slots {other} and {slot} overlap.");
			}
		}
	}

	// Terrain comes from tile kind, material and level; its visuals never write the simulation.
	async System.Threading.Tasks.Task TerrainCheck()
	{
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		s.GoblinCount = 0;
		s.TileMaterials[s.TileIndex(6, 4, 0)] = (byte)Material.Stone;
		for (var z = 1; z <= 2; z++)
		{
			for (var x = 10; x <= 12; x++)
				s.TileKinds[s.TileIndex(x, 10, z)] = (byte)TileKind.Floor;
			s.TileKinds[s.TileIndex(11, 10, z)] = (byte)TileKind.Stairs;
			s.TileKinds[s.TileIndex(13, 10, z)] = (byte)TileKind.OpenAir;
		}
		var before = SimJson.Serialize(sim);
		var surface = await Render(sim);
		var dirt = await Render(sim, viewZ: 1);
		var stone = await Render(sim, viewZ: 2);
		Color At(Image image, int x, int y, int px = 9, int py = 9) => image.GetPixel(x * WarrenView.CellSize + px, y * WarrenView.CellSize + py);
		Require(IsNear(At(surface, 4, 4), TerrainPixel("surface", 4, 4, 0)), "Surface Floor did not draw its earth-and-grass texture.");
		Require(IsNear(At(surface, 6, 4), TerrainPixel("stone-floor", 6, 4, 0)), "A stone Floor on the Surface ignored its material.");
		Require(IsNear(At(dirt, 4, 4), TerrainPixel("dirt-solid", 4, 4, 1)), "Solid dirt did not draw its texture.");
		Require(IsNear(At(dirt, 10, 10, 9, 12), TerrainPixel("dirt-floor", 10, 10, 1, 9, 12)), "Dug dirt did not draw packed-earth Floor.");
		Require(IsNear(At(stone, 4, 4), TerrainPixel("stone-solid", 4, 4, 2)), "Solid stone did not draw its rock texture.");
		Require(IsNear(At(stone, 10, 10, 9, 12), TerrainPixel("stone-floor", 10, 10, 2, 9, 12)), "Dug stone did not draw stone Floor.");
		// Neighbouring cells show neighbouring atlas tiles, so the art runs on across every seam.
		Require(WarrenView.AtlasRegion(4, 4, 1).Position + new Vector2(36, 0) == WarrenView.AtlasRegion(5, 4, 1).Position, "Neighbouring cells do not show neighbouring atlas tiles.");
		var stairs = ArtSampling.Load("res://art/terrain/stairs.png");
		foreach (var image in new[] { dirt, stone })
		{
			Require(IsNear(At(image, 13, 10), WarrenView.OpenAirColor), "Open air looks like walkable Floor.");
			var cell = new Rect2(11 * WarrenView.CellSize, 10 * WarrenView.CellSize, WarrenView.CellSize, WarrenView.CellSize);
			Require(IsNear(At(image, 11, 10, 9, 9), ArtSampling.Drawn(stairs, cell, 11 * WarrenView.CellSize + 9, 10 * WarrenView.CellSize + 9)!.Value), "Stairs lost their steps.");
		}
		// A wall over a dug Floor shows its face along its foot, and casts a shadow on the Floor below; one with rock all round shows neither.
		// The face is judged over the cell's foot strip, since any one textured pixel can match by chance.
		float FootChange(Image image, string solid, int z, int cx = 10, int cy = 9)
		{
			var total = 0f;
			for (var py = 13; py < WarrenView.CellSize; py++)
			for (var px = 1; px < WarrenView.CellSize - 1; px++)
			{
				var (a, b) = (At(image, cx, cy, px, py), TerrainPixel(solid, cx, cy, z, px, py));
				total += Mathf.Abs(a.R - b.R) + Mathf.Abs(a.G - b.G) + Mathf.Abs(a.B - b.B);
			}
			return total / (5 * (WarrenView.CellSize - 2));
		}
		Require(FootChange(dirt, "dirt-solid", 1) > 0.15f, "The Solid dirt over a Floor shows no wall face.");
		Require(FootChange(stone, "stone-solid", 2) > 0.15f, "The Solid stone over a Floor shows no wall face.");
		Require(FootChange(dirt, "dirt-solid", 1, 4, 4) < 0.03f, "Solid dirt with rock all round grew a wall face.");
		Require(At(dirt, 10, 10, 9, 0).Luminance < TerrainPixel("dirt-floor", 10, 10, 1, 9, 0).Luminance - 0.02f, "The wall casts no shadow on the Floor below it.");
		// The map's edge is no wall to the light: no shadow falls inward from it.
		Require(IsNear(At(surface, 16, 0, 9, 0), TerrainPixel("surface", 16, 0, 0, 9, 0)) && IsNear(At(surface, 0, 16, 0, 9), TerrainPixel("surface", 0, 16, 0, 0, 9)), "The map's edge casts a shadow on the Surface.");
		Require(SimJson.Serialize(sim) == before, "Drawing terrain changed the sim or its seeded RNG.");
		foreach (var name in new[] { "surface", "dirt-floor", "dirt-solid", "stone-floor", "stone-solid" })
		{
			var atlas = ArtSampling.Load($"res://art/terrain/{name}.png");
			Require(atlas.GetWidth() == 576 && atlas.GetHeight() == 576, $"The {name} atlas is not sixteen 36 px tiles square.");
		}
		// The atlas wraps after sixteen tiles and no sooner.
		Require(WarrenView.AtlasRegion(20, 4, 1) == WarrenView.AtlasRegion(4, 4, 1) && WarrenView.AtlasRegion(12, 4, 1) != WarrenView.AtlasRegion(4, 4, 1), "The atlas does not wrap every sixteen tiles.");
		foreach (var name in new[] { "dirt-solid-edges", "stone-solid-edges" })
		{
			var sheet = ArtSampling.Load($"res://art/terrain/{name}.png");
			Require(sheet.GetWidth() == 144 && sheet.GetHeight() == 72, $"The {name} sheet is not four pieces by two variants.");
		}
		var captures = OS.GetEnvironment("GOBLINTOWN_CAPTURE_DIR");
		if (captures != "")
		{
			System.IO.Directory.CreateDirectory(captures);
			surface.SavePng(System.IO.Path.Combine(captures, "terrain-surface.png"));
			dirt.SavePng(System.IO.Path.Combine(captures, "terrain-dirt.png"));
			stone.SavePng(System.IO.Path.Combine(captures, "terrain-stone.png"));
			await WarrenCaptures(captures);
		}
	}

	// A dug warren as the player sees it, for looking at: corridors one and two wide, rooms, pillars, walls meeting only diagonally and
	// stairs, with goblins standing about. Saved at 1× and at 2× for dirt and for stone.
	async System.Threading.Tasks.Task WarrenCaptures(string captures)
	{
		string[] plan =
		{
			"################################",
			"###.......####..................",
			"###.......####.################.",
			"###...#...####.####...........#.",
			"###.......#####.###...........#.",
			"###.......######.##..#..#..#..#.",
			"###..>...........##...........#.",
			"#######.##########...........##.",
			"#######.##########..##..##...##.",
			"####....##########..##..##..###.",
			"####.#..............#...........",
			"####.#..###.####.###############",
			"##.....####.###.#.####...####...",
			"##.....####..##.##.##.>...##....",
			"##..#..####....####....#......#.",
			"##.....#####..#####.............",
		};
		foreach (var (name, z, material) in new[] { ("dirt", 1, Material.Dirt), ("stone", 2, Material.Stone) })
		{
			var sim = Simulation.NewWorld(seed: 1);
			var s = sim.State;
			for (var y = 0; y < s.Height; y++)
			for (var x = 0; x < s.Width; x++)
			{
				var mark = y >= 6 && y - 6 < plan.Length ? plan[y - 6][x] : '#';
				var tile = s.TileIndex(x, y, z);
				s.TileKinds[tile] = (byte)(mark == '#' ? TileKind.Solid : mark == '>' ? TileKind.Stairs : TileKind.Floor);
				s.TileMaterials[tile] = (byte)material;
			}
			(int X, int Y)[] spots = { (4, 8), (7, 12), (12, 16), (21, 10), (26, 12), (8, 16), (3, 19) };
			for (var g = 0; g < s.GoblinCount; g++)
			{
				(s.GoblinX[g], s.GoblinY[g], s.GoblinZ[g]) = (spots[g % spots.Length].X, spots[g % spots.Length].Y, z);
				(s.GoblinGrub[g], s.GoblinGrog[g], s.GoblinSleep[g]) = (100, 100, 100);
			}
			if (material == Material.Dirt)
				Furnish(sim, z);
			(await Render(sim, viewZ: z)).SavePng(System.IO.Path.Combine(captures, $"warren-{name}-1x.png"));
			(await Render(sim, viewZ: z, zoom: 2)).SavePng(System.IO.Path.Combine(captures, $"warren-{name}-2x.png"));
			(await Render(sim, viewZ: z, zoom: 4)).SavePng(System.IO.Path.Combine(captures, $"warren-{name}-4x.png"));
		}
	}

	// The captured warren lived in: every Room as a joined area, stock on the Pile, goblins at their Jobs and two Heroes at the door.
	static void Furnish(Simulation sim, int z)
	{
		var s = sim.State;
		sim.RecheckReachability();
		sim.Apply(new PaintRoom(RoomKind.SleepingHeap, z, 3, 7, 6, 9));
		sim.Apply(new PaintPile(z, 19, 9, 23, 10));
		sim.Apply(new PaintRoom(RoomKind.Brewery, z, 25, 9, 28, 10));
		sim.Apply(new PaintRoom(RoomKind.GrubPit, z, 2, 18, 5, 21));
		sim.Apply(new PaintRoom(RoomKind.FungusFarm, z, 24, 20, 29, 21));
		foreach (var (x, y, held, count) in new[] { (19, 9, Material.Stone, 6), (20, 9, Material.Grub, 9), (21, 10, Material.Grog, 4), (23, 9, Material.Dirt, 3), (9, 11, Material.Stone, 1), (14, 16, Material.Dirt, 1) })
			s.AddItems(s.TileIndex(x, y, z), held, count);
		(s.GoblinX[0], s.GoblinY[0]) = (8, 9);
		GoblinTasks.FinishPickUp(s, 3, Material.Dirt);
		sim.Apply(new SummonHeroes());
		for (var h = 0; h < s.HeroCount; h++)
			s.HeroTile[h] = s.TileIndex(14 + h + h / 2, 16, z);
	}

	// A goblin nearer the viewer is drawn over one behind it, whichever has the lower index: a Brute's head is never hidden by the Grunt behind it.
	async System.Threading.Tasks.Task NearerInFrontCheck()
	{
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		// The Brute in front comes first in the goblin list, so drawing by index alone would put the Grunt behind it on top.
		var (brute, grunt) = (0, 1);
		(s.GoblinRole[brute], s.GoblinRole[grunt]) = ((byte)Role.Brute, (byte)Role.Grunt);
		s.GoblinHealth[brute] = (byte)HealthRules.MaxOf(Role.Brute);
		for (var g = 0; g < s.GoblinCount; g++)
			(s.GoblinX[g], s.GoblinY[g]) = (25, 25);
		(s.GoblinX[grunt], s.GoblinY[grunt]) = (6, 6);
		(s.GoblinX[brute], s.GoblinY[brute]) = (6, 7);
		var image = await Render(sim);
		var shared = 0;
		for (var x = 0; x < WarrenView.CellSize; x++)
		for (var y = -11; y < 0; y++)
			if (ArtSampling.Goblin(s, brute, x, y) is { A: > 0.99f } head
				&& ArtSampling.Goblin(s, grunt, x, y + WarrenView.CellSize) is not { A: 0 })
			{
				shared++;
				Require(IsNear(image.GetPixel(6 * WarrenView.CellSize + x, 7 * WarrenView.CellSize + y), head), "A Grunt behind a Brute covers its head.");
			}
		Require(shared > 10, "The Brute and the Grunt behind it hardly share a pixel, so the check proves nothing.");
	}

	// The shared sprite keeps its palette and transparency and is tinted only for starvation.
	async System.Threading.Tasks.Task GruntSpriteCheck()
	{
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		for (var g = 0; g < s.GoblinCount; g++)
			(s.GoblinGrub[g], s.GoblinGrog[g], s.GoblinSleep[g]) = (100, 100, 100);
		(s.GoblinX[0], s.GoblinY[0]) = (4, 4);
		(s.GoblinX[1], s.GoblinY[1]) = (6, 4);
		s.GoblinGrub[1] = 0;
		var image = await Render(sim);
		for (var g = 0; g < 2; g++)
		for (var y = 1; y < WarrenView.CellSize - 1; y++)
		for (var x = 1; x < WarrenView.CellSize - 1; x++)
		{
			// The starving Grunt also has its Grub pip, drawn above the sprite.
			if (g == 1 && WarrenView.PipRect(new Rect2(3, 3, WarrenView.CellSize - 6, WarrenView.CellSize - 6)).HasPoint(new Vector2(x, y)))
				continue;
			var expected = ArtSampling.Goblin(s, g, x, y, starving: g == 1);
			if (expected is not { } colour)
				continue;
			var (px, py) = (s.GoblinX[g] * WarrenView.CellSize + x, s.GoblinY[g] * WarrenView.CellSize + y);
			ExpectColor(image, px, py, colour.A > 0 ? colour : TerrainPixel("surface", s.GoblinX[g], s.GoblinY[g], 0, x, y),
				$"Grunt {g}: the sprite's palette, transparency or filtering changed.");
		}
		// Each goblin keeps the look its index picks, and neighbours in the goblin list look different.
		Require(GoblinSprites.Of(s, 0) != GoblinSprites.Of(s, 1), "Two goblins in a row share a look.");
		for (var look = 0; look < GoblinSprites.GruntLooks; look++)
		{
			var art = ArtSampling.Load($"res://art/goblins/grunt-{look + 1}.png");
			Require(art.GetWidth() == 40 && art.GetHeight() == 48, $"Grunt look {look + 1} is not 40×48.");
		}
	}

	// Goblins stand on their tile and rise over the one behind: a Grunt by its ears, a Brute, drawn bigger, by its head and shoulders. No body
	// spills below its tile, and a Brute's hides no ring.
	async System.Threading.Tasks.Task BruteSpriteCheck()
	{
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		var (grunt, brute) = (0, 5);
		for (var g = 0; g < s.GoblinCount; g++)
			(s.GoblinX[g], s.GoblinY[g]) = (25, 25);
		(s.GoblinX[grunt], s.GoblinY[grunt]) = (4, 4);
		(s.GoblinX[brute], s.GoblinY[brute]) = (10, 4);
		for (var g = 0; g < s.GoblinCount; g++)
			(s.GoblinGrub[g], s.GoblinGrog[g], s.GoblinSleep[g]) = (100, 100, 100);
		var count = s.GoblinCount;
		s.GoblinCount = 0;
		var bare = await Render(sim);
		s.GoblinCount = count;
		var image = await Render(sim);

		// The pixels a goblin changed, looked for well past its own tile.
		Rect2I Body(int g)
		{
			var cell = new Rect2I(s.GoblinX[g] * WarrenView.CellSize, s.GoblinY[g] * WarrenView.CellSize, WarrenView.CellSize, WarrenView.CellSize);
			const int around = 14;
			var (min, max) = (cell.End + Vector2I.One * around, cell.Position - Vector2I.One * around);
			for (var y = cell.Position.Y - around; y < cell.End.Y + around; y++)
			for (var x = cell.Position.X - around; x < cell.End.X + around; x++)
				if (!IsNear(image.GetPixel(x, y), bare.GetPixel(x, y)))
					(min, max) = (min.Min(new Vector2I(x, y)), max.Max(new Vector2I(x, y)));
			return new Rect2I(min - cell.Position, max - min + Vector2I.One);
		}
		var (small, big) = (Body(grunt), Body(brute));
		Require(new Rect2I(-1, -6, 20, 24).Encloses(small), $"A Grunt {small} is drawn past its tile by more than its ears.");
		Require(big.Size.X >= small.Size.X + 3 && big.Size.Y >= small.Size.Y + 2, $"A Brute {big} is not drawn visibly bigger than a Grunt {small}.");
		Require(new Rect2I(-5, -12, 28, 30).Encloses(big), $"A Brute {big} is drawn far into its neighbours' tiles.");
		foreach (var body in new[] { small, big })
			Require(Math.Abs(body.GetCenter().X - WarrenView.CellSize / 2) <= 2 && body.End.Y >= WarrenView.CellSize - 4, $"A body {body} does not stand on the middle of its tile.");

		GoblinTasks.BeginShirk(s, brute, dropTile: -1);
		var shirking = await Render(sim);
		var marker = new Rect2(s.GoblinX[brute] * WarrenView.CellSize + 3, s.GoblinY[brute] * WarrenView.CellSize + 3, WarrenView.CellSize - 6, WarrenView.CellSize - 6);
		foreach (var side in new[] { marker.Position.X - 2, marker.End.X + 1 })
			ExpectColor(shirking, (int)side, (int)marker.GetCenter().Y, WarrenView.ShirkColor, "A Brute's body hides its ring.");

		var captures = OS.GetEnvironment("GOBLINTOWN_CAPTURE_DIR");
		if (captures != "")
		{
			System.IO.Directory.CreateDirectory(captures);
			shirking.SavePng(System.IO.Path.Combine(captures, "brute.png"));
		}
	}

	async System.Threading.Tasks.Task ResourceSpriteCheck()
	{
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		s.GoblinCount = 0;
		Array.Clear(s.TileItems);
		var background = await Render(sim);
		foreach (var material in Materials)
			s.AddItems(s.TileIndex(4, 4, 0), material, 1);
		sim.RecheckReachability();
		var before = SimJson.Serialize(sim);
		var waiting = await Render(sim);
		Require(SimJson.Serialize(sim) == before, "Drawing resources changed the sim or its seeded RNG.");
		var tile = new Rect2(4 * WarrenView.CellSize, 4 * WarrenView.CellSize, WarrenView.CellSize, WarrenView.CellSize);
		foreach (var material in Materials)
		{
			var normal = MaterialSprites.Get(material).GetImage();
			var grey = MaterialSprites.Get(material, waiting: true).GetImage();
			Require(normal.GetWidth() == 18 && normal.GetHeight() == 18, $"{material} is not 18×18.");
			var transparent = 0;
			for (var y = 0; y < 18; y++)
			for (var x = 0; x < 18; x++)
			{
				var a = normal.GetPixel(x, y);
				var b = grey.GetPixel(x, y);
				Require(Math.Abs(a.A - b.A) < 0.01f, $"Waiting {material} changed its silhouette.");
				Require(Math.Abs(b.R - b.G) < 0.01f && Math.Abs(b.G - b.B) < 0.01f, $"Waiting {material} is not grey.");
				if (a.A == 0) transparent++;
			}
			Require(transparent > 0, $"{material} has no transparent background.");
			ExpectMaterial(waiting, WarrenView.LooseSquare(tile, (int)material - 1), material, "Waiting resource lost its shape.", waiting: true, background: background);
		}
		// The smallest carrier slots deliberately retain solid material colours.
		s.GoblinCount = SimState.InitialGoblinCapacity;
		for (var g = 0; g < s.GoblinCount; g++)
		{
			(s.GoblinX[g], s.GoblinY[g], s.GoblinZ[g]) = (10, 10, 0);
			(s.GoblinGrub[g], s.GoblinGrog[g], s.GoblinSleep[g]) = (100, 100, 100);
			GoblinTasks.FinishPickUp(s, g, Materials[g % Materials.Length]);
		}
		var crowded = await Render(sim);
		var captures = OS.GetEnvironment("GOBLINTOWN_CAPTURE_DIR");
		if (captures != "")
		{
			System.IO.Directory.CreateDirectory(captures);
			waiting.SavePng(System.IO.Path.Combine(captures, "resources-waiting.png"));
			crowded.SavePng(System.IO.Path.Combine(captures, "resources-crowded.png"));
		}
		for (var g = 0; g < s.GoblinCount; g++)
			ExpectMaterial(crowded, CarryRect(s, g, g, s.GoblinCount), Materials[g % Materials.Length], "A crowded carrier lost its colour.");
	}

	static readonly RoomKind[] AllRooms = [RoomKind.Pile, RoomKind.GrubPit, RoomKind.FungusFarm, RoomKind.Brewery, RoomKind.SleepingHeap];

	// A level of Rooms from rows of text: P Pile, G Grub Pit, F Fungus Farm, B Brewery, H Sleeping Heap, anything else none.
	static RoomKind[] LevelOf(params string[] rows) => rows.SelectMany(row => row.Select(c => c switch
	{
		'P' => RoomKind.Pile,
		'G' => RoomKind.GrubPit,
		'F' => RoomKind.FungusFarm,
		'B' => RoomKind.Brewery,
		'H' => RoomKind.SleepingHeap,
		_ => RoomKind.None,
	})).ToArray();

	// A border appears on a quarter only where a neighbour on that corner is not the same Room, and the piece says which sides are open.
	static void RoomPieceCheck()
	{
		var level = LevelOf(
			".......",
			".PPPG..",
			".PPPG..",
			".PPPG..",
			".......",
			"BBB....",
			"B.B....",
			"BBB....");
		const int width = 7;
		int Piece(int x, int y, int qx, int qy) => WarrenView.RoomPiece(level, width, x, y, qx, qy);
		for (var y = 0; y < level.Length / width; y++)
		for (var x = 0; x < width; x++)
		for (var q = 0; q < 4; q++)
		{
			if (level[y * width + x] == RoomKind.None)
				continue;
			var (dx, dy) = (q % 2 == 0 ? -1 : 1, q / 2 == 0 ? -1 : 1);
			bool Same(int nx, int ny) => nx >= 0 && ny >= 0 && nx < width && ny < level.Length / width && level[ny * width + nx] == level[y * width + x];
			var (beside, along, across) = (Same(x + dx, y), Same(x, y + dy), Same(x + dx, y + dy));
			var expected = beside && along ? (across ? -1 : 3) : !beside && along ? 0 : beside ? 1 : 2;
			Require(Piece(x, y, q % 2, q / 2) == expected, $"Tile ({x}, {y}) quarter {q} has the wrong edge piece.");
		}
		for (var q = 0; q < 4; q++)
			Require(Piece(2, 2, q % 2, q / 2) == -1, "The interior tile of a 3×3 Pile has a border.");
		// Two different Rooms side by side each keep their own border along the seam; the same Room has none there.
		Require(Piece(3, 2, 1, 0) == 0 && Piece(4, 2, 0, 0) == 0, "A Pile and a Grub Pit side by side lost a border between them.");
		Require(Piece(2, 2, 1, 0) == -1, "A border was drawn between two tiles of one Pile.");
		// The block with a hole turns its corners inward round it, and the map's edge is bordered like any other.
		Require(Piece(0, 5, 1, 1) == 3, "The corner of a hole has no inner corner piece.");
		Require(Piece(0, 5, 0, 0) == 2, "A Room at the map's edge has no corner there.");
	}

	// The ground is pulled in on exactly the bordered sides, and the two rectangles of an inner corner do not overlap.
	static void RoomGroundShapeCheck()
	{
		const int half = WarrenView.ArtScale * WarrenView.CellSize / 2;
		foreach (var room in AllRooms)
		{
			var inset = WarrenView.RoomInset(room);
			Require(inset % WarrenView.ArtScale == 0, $"{room}'s inset is not a whole map pixel.");
			for (var q = 0; q < 4; q++)
			foreach (var piece in new[] { -1, 0, 1, 2, 3 })
			{
				var (first, second) = WarrenView.RoomGround(piece, q % 2, q / 2, inset);
				var expected = piece switch
				{
					-1 => half * half,
					0 or 1 => half * (half - inset),
					2 => (half - inset) * (half - inset),
					_ => half * half - inset * inset,
				};
				var area = first.Area + (second?.Area ?? 0);
				Require(area == expected && (second is null || !first.Intersects(second.Value)), $"{room}: piece {piece} shows the wrong ground.");
				var whole = new Rect2(0, 0, half, half);
				Require(whole.Encloses(first) && (second is null || whole.Encloses(second.Value)), $"{room}: piece {piece}'s ground leaves its quarter.");
				// The pixel in the corner the piece is bordered on is not ground.
				var corner = new Vector2(q % 2 == 0 ? 0 : half - 1, q / 2 == 0 ? 0 : half - 1) + Vector2.One / 2;
				Require(piece == -1 == (first.HasPoint(corner) || (second?.HasPoint(corner) ?? false)), $"{room}: piece {piece} is wrong about its corner.");
			}
		}
	}

	// Props: every area has one, no two tiles side by side both do, a Pile has only one, a Brewery has one vat, and painting a tile
	// more leaves the far props where they were.
	static void RoomPropCheck()
	{
		const int width = 12;
		string[][] shapes =
		[
			["PPP", "PPP", "PPP"],
			["P"],
			["PPPP"],
			["P..", "P..", "PPP"],
			["PPPP", "P..P", "P..P", "PPPP"],
			["P.", ".P"],
			["PPPPPPPP", "PPPPPPPP", "PPPPPPPP", "PPPPPPPP", "PPPPPPPP", "PPPPPPPP"],
		];
		foreach (var room in AllRooms)
		foreach (var shape in shapes)
		for (var shift = 0; shift < 6; shift++)
		for (var z = 0; z < 3; z++)
		{
			var level = new RoomKind[width * width];
			for (var y = 0; y < shape.Length; y++)
			for (var x = 0; x < shape[y].Length; x++)
				if (shape[y][x] == 'P')
					level[(y + shift / 2) * width + x + shift] = room;
			var props = WarrenView.PlanRoomProps(level, width, z);
			var where = $"{room}, shape {shape[0]}×{shape.Length}, shift {shift}, level {z}";
			Require(props.Where((p, i) => p >= 0 && level[i] != room).Count() == 0, $"{where}: a prop lies outside the Room.");
			Require(props.All(p => p < WarrenView.RoomPropCount(room)), $"{where}: a prop is not on the sheet.");
			for (var i = 0; i < level.Length; i++)
				if (props[i] >= 0)
					Require((i % width == width - 1 || props[i + 1] < 0) && (i + width >= level.Length || props[i + width] < 0), $"{where}: two tiles side by side both hold a prop.");

			// Each connected area has at least one.
			var left = Enumerable.Range(0, level.Length).Where(i => level[i] == room).ToHashSet();
			var areas = 0;
			while (left.Count > 0)
			{
				var queue = new List<int> { left.First() };
				left.Remove(queue[0]);
				for (var next = 0; next < queue.Count; next++)
					foreach (var other in new[] { queue[next] - 1, queue[next] + 1, queue[next] - width, queue[next] + width })
						if (Math.Abs(other % width - queue[next] % width) <= 1 && left.Remove(other))
							queue.Add(other);
				areas++;
				var held = queue.Count(i => props[i] >= 0);
				Require(held >= 1, $"{where}: an area has no prop.");
				Require(room != RoomKind.Pile || held == 1, $"{where}: a Pile has {held} props.");
				Require(room != RoomKind.Brewery || queue.Count(i => props[i] == 0) == 1, $"{where}: a Brewery has not exactly one vat.");
			}

			// One tile more, below the shape's first tile's row: only what is next to it may change, but for the one crate or vat of an area.
			var added = Array.FindLastIndex(level, r => r == room) + width;
			level[added] = room;
			var grown = WarrenView.PlanRoomProps(level, width, z);
			var far = Enumerable.Range(0, level.Length).Count(i => grown[i] != props[i]
				&& Math.Max(Math.Abs(i % width - added % width), Math.Abs(i / width - added / width)) > 1);
			Require(far <= (room is RoomKind.Pile ? 1 : room is RoomKind.Brewery ? areas : 0), $"{where}: one tile more reshuffled {far} distant props.");
		}
	}

	// The sheets have the layout game/art/rooms/README.md gives, whatever is painted on them: sizes and frames, an opaque ground, a clear
	// margin round each Tool icon, and no two Rooms sharing a ground.
	static void RoomArtCheck()
	{
		const int tile = WarrenView.ArtScale * WarrenView.CellSize;
		var grounds = new List<(RoomKind Room, Image Ground)>();
		foreach (var room in AllRooms)
		{
			var art = RoomSprites.Art(room);
			Require(art.Ground.GetSize() == new Vector2(4, 4) * tile, $"{room}'s ground atlas is not four tiles square.");
			Require(art.Edges.GetSize() == new Vector2(4, 2) * tile, $"{room}'s edge sheet is not four pieces in two variants.");
			var frames = WarrenView.RoomPropCount(room);
			Require(art.Props.GetHeight() == tile && art.Props.GetWidth() == frames * tile && frames >= (room == RoomKind.Brewery ? 2 : 1),
				$"{room}'s prop sheet is not a row of whole 36×36 props{(room == RoomKind.Brewery ? ", a vat and at least one more" : "")}.");
			using var icon = RoomSprites.Get(room).GetImage();
			icon.Decompress();
			Require(icon.GetWidth() == tile && icon.GetHeight() == tile && icon.GetPixel(0, 0).A == 0, $"{room}'s icon is not 36×36 with a clear margin.");

			var ground = art.Ground.GetImage();
			ground.Decompress();
			for (var y = 0; y < ground.GetHeight(); y++)
			for (var x = 0; x < ground.GetWidth(); x++)
				Require(ground.GetPixel(x, y).A > 0.99f, $"{room}'s ground has a hole.");
			foreach (var (other, theirs) in grounds)
			{
				var differ = 0;
				for (var y = 0; y < ground.GetHeight(); y++)
				for (var x = 0; x < ground.GetWidth(); x++)
					if (ground.GetPixel(x, y) != theirs.GetPixel(x, y))
						differ++;
				Require(differ > ground.GetWidth() * ground.GetHeight() / 2, $"{room} and {other} are drawn on the same ground.");
			}
			grounds.Add((room, ground));
		}
		foreach (var (_, ground) in grounds)
			ground.Dispose();
	}

	// Each pixel of the Room tile is its prop, else its border, else its ground, else the terrain: all from the authored art. Pixels where a
	// layer is only partly opaque are not judged, nor those in <paramref name="skip"/>. A Pile holding stock shows no prop.
	static void ExpectRoom(Image image, SimState s, int tileX, int tileY, int z, bool waiting = false, params Rect2[] skip)
	{
		var room = s.RoomAt(s.TileIndex(tileX, tileY, z));
		var level = new RoomKind[s.Width * s.Height];
		for (var i = 0; i < level.Length; i++)
			level[i] = s.RoomAt(s.TileIndex(0, 0, z) + i);
		var prop = WarrenView.PlanRoomProps(level, s.Width, z)[tileY * s.Width + tileX];
		if (room == RoomKind.Pile && Materials.Any(m => s.ItemCount(s.TileIndex(tileX, tileY, z), m) > 0))
			prop = -1;

		var art = RoomSprites.Art(room, waiting);
		using var ground = art.Ground.GetImage();
		using var edges = art.Edges.GetImage();
		using var props = art.Props.GetImage();
		ground.Decompress();
		edges.Decompress();
		props.Decompress();

		const int size = WarrenView.ArtScale * WarrenView.CellSize;
		var cell = new Rect2(tileX * WarrenView.CellSize, tileY * WarrenView.CellSize, WarrenView.CellSize, WarrenView.CellSize);
		var terrain = z == 0 ? "surface" : "dirt-floor";
		var judged = 0;
		for (var y = 0; y < WarrenView.CellSize; y++)
		for (var x = 0; x < WarrenView.CellSize; x++)
		{
			if (skip.Any(r => r.HasPoint(new Vector2(x, y))))
				continue;
			var (px, py) = ((int)cell.Position.X + x, (int)cell.Position.Y + y);
			var (qx, qy) = (x / (WarrenView.CellSize / 2), y / (WarrenView.CellSize / 2));
			var piece = WarrenView.RoomPiece(level, s.Width, tileX, tileY, qx, qy);

			Color? expected = prop < 0 ? Colors.Transparent : ArtSampling.Drawn(props, cell, px, py, new Rect2(prop * size, 0, size, size));
			if (expected is { A: 0 } && piece >= 0)
				expected = ArtSampling.Drawn(edges, cell, px, py, new Rect2(piece * size, WarrenView.RoomEdgeVariant(tileX, tileY, z) * size, size, size));
			if (expected is { A: 0 })
			{
				var at = new Vector2(x % (WarrenView.CellSize / 2), y % (WarrenView.CellSize / 2)) * WarrenView.ArtScale + Vector2.One;
				var (first, second) = WarrenView.RoomGround(piece, qx, qy, WarrenView.RoomInset(room));
				expected = first.HasPoint(at) || (second?.HasPoint(at) ?? false)
					? ArtSampling.Drawn(ground, cell, px, py, WarrenView.RoomAtlasRegion(tileX, tileY, z))
					: TerrainPixel(terrain, tileX, tileY, z, x, y);
			}
			if (expected is not { A: > 0.99f } colour)
				continue;
			judged++;
			ExpectColor(image, px, py, colour, $"{room} at ({tileX}, {tileY}): wrong art{(waiting ? " for a waiting tile" : "")}.");
		}
		Require(judged > 100, $"{room} at ({tileX}, {tileY}): only {judged} pixels could be judged.");
	}

	// A lone tile of each Room is drawn from its art, keeps to its tile and stays under goblins, and vanishes with the Room.
	async System.Threading.Tasks.Task RoomSpriteCheck()
	{
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		s.GoblinCount = 1;
		(s.GoblinX[0], s.GoblinY[0], s.GoblinZ[0]) = (2, 7, 1);
		(s.GoblinGrub[0], s.GoblinGrog[0], s.GoblinSleep[0]) = (100, 100, 100);
		Array.Clear(s.TileItems);
		for (var y = 7; y <= 11; y++)
		for (var x = 2; x <= 22; x++)
			s.TileKinds[s.TileIndex(x, y, 1)] = (byte)TileKind.Floor;
		sim.RecheckReachability();
		var bare = await Render(sim, viewZ: 1);
		for (var i = 0; i < AllRooms.Length; i++)
			sim.Apply(new PaintRoom(AllRooms[i], 1, 4 + i * 3, 9, 4 + i * 3, 9));
		// A Pile Room in reach keeps the Brewery from waiting.
		sim.Apply(new PaintPile(1, 20, 7, 20, 7));
		var before = SimJson.Serialize(sim);
		var image = await Render(sim, viewZ: 1);
		Require(SimJson.Serialize(sim) == before, "Drawing Rooms changed simulation state or RNG.");
		for (var i = 0; i < AllRooms.Length; i++)
		{
			var x = 4 + i * 3;
			ExpectRoom(image, s, x, 9, 1);
			// No neighbour receives any of the Room, even beside a painted tile.
			for (var py = 0; py < WarrenView.CellSize; py++)
			for (var px = 0; px < WarrenView.CellSize; px++)
				ExpectColor(image, (x + 1) * WarrenView.CellSize + px, 9 * WarrenView.CellSize + py,
					bare.GetPixel((x + 1) * WarrenView.CellSize + px, 9 * WarrenView.CellSize + py), $"{AllRooms[i]} spilled into a neighbouring tile.");
		}
		var captures = OS.GetEnvironment("GOBLINTOWN_CAPTURE_DIR");
		if (captures != "")
		{
			System.IO.Directory.CreateDirectory(captures);
			image.SavePng(System.IO.Path.Combine(captures, "room-fixtures.png"));
		}
		// A working goblin and its Need pip remain above the Room, including round the sprite's transparent edges.
		(s.GoblinX[0], s.GoblinY[0], s.GoblinGrub[0]) = (16, 9, 20);
		var occupied = await Render(sim, viewZ: 1);
		var marker = new Rect2(3, 3, WarrenView.CellSize - 6, WarrenView.CellSize - 6);
		for (var y = 1; y < WarrenView.CellSize - 1; y++)
		for (var x = 1; x < WarrenView.CellSize - 1; x++)
		{
			if (WarrenView.PipRect(marker).HasPoint(new Vector2(x, y)) || ArtSampling.Goblin(s, 0, x, y) is not { } pixel) continue;
			var px = 16 * WarrenView.CellSize + x;
			var py = 9 * WarrenView.CellSize + y;
			ExpectColor(occupied, px, py, pixel.A == 0 ? image.GetPixel(px, py) : pixel, "A Room covered its goblin or its transparent edge.");
		}
		var pip = WarrenView.PipRect(marker).GetCenter();
		ExpectColor(occupied, 16 * WarrenView.CellSize + (int)pip.X, 9 * WarrenView.CellSize + (int)pip.Y, WarrenView.NeedColor(Need.Grub), "A Room covered a Need pip.");
		(s.GoblinX[0], s.GoblinY[0], s.GoblinGrub[0]) = (2, 7, 100);

		for (var i = 0; i < AllRooms.Length; i++)
			sim.Apply(new RemoveRoom(AllRooms[i], 1, 4 + i * 3, 9, 4 + i * 3, 9));
		sim.Apply(new RemovePile(1, 20, 7, 20, 7));
		var removed = await Render(sim, viewZ: 1);
		Require(removed.GetData().SequenceEqual(bare.GetData()), "Removing Rooms left stale artwork.");
	}

	// Joined areas: every tile of a 3×3 Pile, of an L and of a ring is drawn from the art its neighbours call for; a Room repainted under
	// a view already drawn is laid out again; a stocked Pile tile shows its counts and no prop; and a wall still shades the Room below it.
	async System.Threading.Tasks.Task RoomShapesCheck()
	{
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		s.GoblinCount = 0;
		Array.Clear(s.TileItems);
		sim.Apply(new PaintPile(0, 3, 10, 5, 12));
		sim.Apply(new PaintRoom(RoomKind.GrubPit, 0, 6, 10, 6, 12));
		sim.Apply(new PaintRoom(RoomKind.SleepingHeap, 0, 9, 10, 9, 12));
		sim.Apply(new PaintRoom(RoomKind.SleepingHeap, 0, 10, 12, 11, 12));
		sim.Apply(new PaintRoom(RoomKind.FungusFarm, 0, 14, 10, 14, 10));
		sim.Apply(new PaintRoom(RoomKind.Brewery, 0, 16, 10, 19, 13));
		sim.Apply(new RemoveRoom(RoomKind.Brewery, 0, 17, 11, 18, 12));
		var painted = new[] { (3, 10, 5, 12), (6, 10, 6, 12), (9, 10, 9, 12), (10, 12, 11, 12), (16, 10, 19, 13) };

		// One view, drawn before and after a change, so the layout it keeps has to follow.
		var view = new WarrenView { Sim = sim };
		var viewport = new SubViewport { Size = new Vector2I(s.Width, s.Height) * WarrenView.CellSize, RenderTargetUpdateMode = SubViewport.UpdateMode.Once };
		viewport.AddChild(view);
		AddChild(viewport);
		async System.Threading.Tasks.Task<Image> Frame()
		{
			viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
			view.QueueRedraw();
			await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
			return viewport.GetTexture().GetImage();
		}
		void ExpectAll(Image image)
		{
			foreach (var (x0, y0, x1, y1) in painted)
				for (var y = y0; y <= y1; y++)
				for (var x = x0; x <= x1; x++)
					if (s.RoomAt(s.TileIndex(x, y, 0)) != RoomKind.None)
						ExpectRoom(image, s, x, y, 0, BrewSystem.IsWaiting(s, s.TileIndex(x, y, 0)));
		}
		ExpectAll(await Frame());
		sim.Apply(new RemovePile(0, 4, 11, 4, 11));
		sim.Apply(new PaintPile(0, 7, 10, 7, 10));
		var changed = await Frame();
		ExpectAll(changed);
		ExpectRoom(changed, s, 7, 10, 0);
		ExpectColor(changed, 4 * WarrenView.CellSize + 9, 11 * WarrenView.CellSize + 9, TerrainPixel("surface", 4, 11, 0), "A tile taken out of a Pile still shows the Pile.");
		RemoveChild(viewport);
		viewport.Free();

		// Stock on the Pile: the crate or sign gives way, and the counts read as before.
		for (var y = 10; y <= 12; y++)
		for (var x = 3; x <= 5; x++)
			if (s.IsPile(s.TileIndex(x, y, 0)))
				s.AddItems(s.TileIndex(x, y, 0), Material.Stone, 3);
		var stocked = await Render(sim);
		var counts = new Rect2(0, 0, WarrenView.CellSize, WarrenView.CellSize / 2);
		ExpectRoom(stocked, s, 3, 10, 0, waiting: false, counts);
		ExpectRoom(stocked, s, 5, 12, 0, waiting: false, counts);
		ExpectCount(stocked, 3, 10, slot: 0, Material.Stone, chip: false);

		// Underground, under a wall: the wall's shadow lies across the top of the Room, as it does across bare Floor. The same tiles
		// are drawn again with the wall dug away, so only the shadow differs.
		for (var x = 10; x <= 12; x++)
			s.TileKinds[s.TileIndex(x, 10, 1)] = (byte)TileKind.Floor;
		sim.Apply(new PaintRoom(RoomKind.SleepingHeap, 1, 10, 10, 12, 10));
		var walled = await Render(sim, viewZ: 1);
		for (var x = 9; x <= 13; x++)
			s.TileKinds[s.TileIndex(x, 9, 1)] = (byte)TileKind.Floor;
		var cleared = await Render(sim, viewZ: 1);
		float Brightness(Image image, int row) => Enumerable.Range(0, WarrenView.CellSize).Sum(i => image.GetPixel(11 * WarrenView.CellSize + i, 10 * WarrenView.CellSize + row).Luminance);
		Require(Brightness(walled, 1) < Brightness(cleared, 1) * 0.92f, "A wall casts no shadow on the Room below it.");
		Require(Math.Abs(Brightness(walled, 9) - Brightness(cleared, 9)) < 0.05f, "The wall's shadow reaches the middle of the Room.");
	}

	// Goblin 0 carries dirt and goblin 2 stands on its tile, drawn after it in goblin order.
	async System.Threading.Tasks.Task CoveredByBodyCheck()
	{
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		(s.GoblinX[2], s.GoblinY[2]) = (s.GoblinX[0], s.GoblinY[0]);
		GoblinTasks.FinishPickUp(s, 0, Goblins.Sim.Material.Dirt);
		var image = await Render(sim);
		var square = Square(s, 0, slot: 0, carriers: 1);
		ExpectMaterial(image, CarryRect(s, 0, 0, 1), Material.Dirt, "A carrier's item was covered by a body on its tile.");
		ExpectColor(image, square.X, square.Y - 5, ArtSampling.Body(s, 2, 9, 4), "The goblin body was not drawn around the square.");
	}

	// Every goblin carries on one tile: each slot shows its goblin's material, inside the marker, and the tiles around stay clean.
	async System.Threading.Tasks.Task FullTileCheck()
	{
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		var (tileX, tileY) = (s.GoblinX[0], s.GoblinY[0]);
		for (var g = 0; g < s.GoblinCount; g++)
			(s.GoblinX[g], s.GoblinY[g]) = (tileX, tileY);
		var background = await Render(sim);
		for (var g = 0; g < s.GoblinCount; g++)
			GoblinTasks.FinishPickUp(s, g, Materials[g % Materials.Length]);
		var image = await Render(sim);

		for (var g = 0; g < s.GoblinCount; g++)
		{
			ExpectMaterial(image, CarryRect(s, g, g, s.GoblinCount), Materials[g % Materials.Length], $"Carrier {g}'s slot does not show its material.", background: background);
		}

		var cell = WarrenView.CellSize;
		for (var y = (tileY - 1) * cell; y < (tileY + 2) * cell; y++)
		for (var x = (tileX - 1) * cell; x < (tileX + 2) * cell; x++)
		{
			var inMarker = x >= tileX * cell + 3 && x < (tileX + 1) * cell - 3 && y >= tileY * cell + 3 && y < (tileY + 1) * cell - 3;
			if (inMarker)
				continue;
			ExpectColor(image, x, y, background.GetPixel(x, y), $"A carried square changed the terrain or sprite outside its marker at ({x}, {y}).");
		}
	}

	// A Pile count is highlighted at 30 and only for its own material. A full count comes first, so the chip is always
	// in the top slot: 30 dirt with 5 stone, and 5 dirt with 30 stone, where stone moves ahead of the smaller dirt.
	async System.Threading.Tasks.Task FullCountCheck()
	{
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		sim.Apply(new PaintPile(0, 4, 4, 5, 4));
		s.AddItems(s.TileIndex(4, 4, 0), Material.Dirt, SimState.PileCapacity);
		s.AddItems(s.TileIndex(4, 4, 0), Material.Stone, 5);
		s.AddItems(s.TileIndex(5, 4, 0), Material.Dirt, 5);
		s.AddItems(s.TileIndex(5, 4, 0), Material.Stone, SimState.PileCapacity);
		var image = await Render(sim);

		foreach (var tileX in new[] { 4, 5 })
		{
			Require(HasChip(image, tileX, 4, slot: 0), $"Tile {tileX}: the full count is not highlighted in the top slot.");
			Require(!HasChip(image, tileX, 4, slot: 1), $"Tile {tileX}: the count below the full one is highlighted.");
		}
	}

	// Five materials stored on one tile: only the two best are drawn, each in its own colour. Tile 4 has two full counts
	// ahead of a larger count that is not full; tile 5 has no full count, so the two largest show, in Material order on a tie.
	async System.Threading.Tasks.Task TwoCountsCheck()
	{
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		sim.Apply(new PaintPile(0, 4, 4, 5, 4));
		var full = s.TileIndex(4, 4, 0);
		(Material Material, int Count)[] fullTile = [(Material.Dirt, 29), (Material.Stone, 28), (Material.Grub, 30), (Material.Fungus, 1), (Material.Grog, 30)];
		foreach (var (material, count) in fullTile)
			s.AddItems(full, material, count);
		var plain = s.TileIndex(5, 4, 0);
		(Material Material, int Count)[] plainTile = [(Material.Dirt, 3), (Material.Stone, 20), (Material.Grub, 7), (Material.Fungus, 20), (Material.Grog, 2)];
		foreach (var (material, count) in plainTile)
			s.AddItems(plain, material, count);
		var image = await Render(sim);

		ExpectCount(image, 4, 4, slot: 0, Material.Grub, chip: true);
		ExpectCount(image, 4, 4, slot: 1, Material.Grog, chip: true);
		ExpectCount(image, 5, 4, slot: 0, Material.Stone, chip: false);
		ExpectCount(image, 5, 4, slot: 1, Material.Fungus, chip: false);
	}

	// Loose units of every material on one tile each get their own square, in their own colour. Each has a Pile with room
	// to go to, so none is greyed out as waiting.
	async System.Threading.Tasks.Task LooseSquaresCheck()
	{
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		var tile = s.TileIndex(4, 4, 0);
		sim.Apply(new PaintPile(0, 10, 10, 10, 10));
		foreach (var material in Materials)
			s.AddItems(tile, material, 1);
		sim.RecheckReachability();
		var image = await Render(sim);

		var rect = new Rect2(4 * WarrenView.CellSize, 4 * WarrenView.CellSize, WarrenView.CellSize, WarrenView.CellSize);
		foreach (var material in Materials)
		{
			ExpectMaterial(image, WarrenView.LooseSquare(rect, (int)material - 1), material, $"Loose {material} is missing.");
		}
	}

	// A goblin craving Grub wears a Grub-coloured pip and one craving Grog a Grog-coloured one; with both, the lower meter's
	// colour shows (Grub on a tie). A Starving goblin also has a tinted body, a fed one neither, and Grog at 0 tints nothing.
	// The pip is drawn over a carried square without hiding it.
	// A Grub Pit is drawn from its own art, and the Grub lying loose on it still shows over it.
	async System.Threading.Tasks.Task GrubPitDrawCheck()
	{
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		sim.Apply(new PaintRoom(RoomKind.GrubPit, 0, 10, 10, 11, 10));
		sim.Apply(new PaintPile(0, 20, 20, 20, 20));
		s.AddItems(s.TileIndex(11, 10, 0), Material.Grub, 1);
		sim.RecheckReachability();
		var image = await Render(sim);

		var floor = TerrainPixel("surface", 12, 10, 0);
		ExpectRoom(image, s, 10, 10, 0);
		ExpectColor(image, 12 * WarrenView.CellSize + 9, 10 * WarrenView.CellSize + 9, floor, "A tile beside the Grub Pit was drawn on.");
		var square = WarrenView.LooseSquare(new Rect2(11 * WarrenView.CellSize, 10 * WarrenView.CellSize, WarrenView.CellSize, WarrenView.CellSize), (int)Material.Grub - 1);
		ExpectMaterial(image, square, Material.Grub, "The Grub loose on a Grub Pit is hidden by it.");
	}

	// A Fungus Farm on z1 is drawn from its own art, and the Fungus lying loose on it still shows over it.
	async System.Threading.Tasks.Task FungusFarmDrawCheck()
	{
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		for (var y = 9; y <= 11; y++)
		for (var x = 9; x <= 12; x++)
			s.TileKinds[s.TileIndex(x, y, 1)] = (byte)TileKind.Floor;
		// Stairs down from the Surface and a Pile up there, so the Fungus has a Haul to wait for rather than greying out.
		s.TileKinds[s.TileIndex(13, 10, 0)] = (byte)TileKind.Stairs;
		s.TileKinds[s.TileIndex(13, 10, 1)] = (byte)TileKind.Stairs;
		sim.Apply(new PaintPile(0, 20, 20, 20, 20));
		sim.Apply(new PaintRoom(RoomKind.FungusFarm, 1, 10, 10, 11, 10));
		s.AddItems(s.TileIndex(11, 10, 1), Material.Fungus, 1);
		sim.RecheckReachability();
		var image = await Render(sim, viewZ: 1);

		ExpectRoom(image, s, 10, 10, 1);
		ExpectColor(image, 12 * WarrenView.CellSize + 9, 10 * WarrenView.CellSize + 9, TerrainPixel("dirt-floor", 12, 10, 1), "A tile beside the Fungus Farm was drawn on.");
		var square = WarrenView.LooseSquare(new Rect2(11 * WarrenView.CellSize, 10 * WarrenView.CellSize, WarrenView.CellSize, WarrenView.CellSize), (int)Material.Fungus - 1);
		ExpectMaterial(image, square, Material.Fungus, "The Fungus loose on a Fungus Farm is hidden by it.");
	}

	// A Brewery tile greys while no Pile in reach has room for Grog, tile by tile, and takes its colour back when one is painted. The Grog
	// lying loose on it shows over either.
	async System.Threading.Tasks.Task BreweryDrawCheck()
	{
		var cell = WarrenView.CellSize;
		var loose = WarrenView.LooseSquare(new Rect2(10 * cell, 10 * cell, cell, cell), (int)Material.Grog - 1);
		var under = new Rect2(loose.Position - new Vector2(10 * cell, 10 * cell), loose.Size);

		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		sim.Apply(new PaintRoom(RoomKind.Brewery, 0, 10, 10, 11, 10));
		s.AddItems(s.TileIndex(10, 10, 0), Material.Grog, 1);
		sim.RecheckReachability();
		var waiting = await Render(sim);
		ExpectRoom(waiting, s, 10, 10, 0, waiting: true, under);
		ExpectRoom(waiting, s, 11, 10, 0, waiting: true);
		ExpectMaterial(waiting, loose, Material.Grog, "Waiting Grog lost its grey sprite.", waiting: true);

		sim.Apply(new PaintPile(0, 20, 20, 20, 20));
		var ready = await Render(sim);
		ExpectRoom(ready, s, 10, 10, 0, waiting: false, under);
		ExpectRoom(ready, s, 11, 10, 0);
		ExpectColor(ready, 12 * cell + 9, 10 * cell + 9, TerrainPixel("surface", 12, 10, 0), "A tile beside the Brewery was drawn on.");
		ExpectMaterial(ready, loose, Material.Grog, "The Grog loose on a Brewery is hidden by it.");

		// The waiting tile is not the working one: grey all over where the working one is drawn from the colour art, both already matched
		// pixel for pixel above.
		foreach (var tileX in new[] { 10, 11 })
		{
			var (differ, judged) = (0, 0);
			for (var y = 3; y < cell - 3; y++)
			for (var x = 3; x < cell - 3; x++)
			{
				if (tileX == 10 && under.HasPoint(new Vector2(x, y)))
					continue;
				var (a, b) = (waiting.GetPixel(tileX * cell + x, 10 * cell + y), ready.GetPixel(tileX * cell + x, 10 * cell + y));
				judged++;
				if (a != b) differ++;
				Require(Math.Abs(a.R - a.G) < 0.03f && Math.Abs(a.G - a.B) < 0.03f, $"A waiting Brewery tile is not grey at ({x}, {y}).");
			}
			Require(differ > judged / 2, $"A waiting Brewery tile looks like a working one: {differ} pixels of {judged} differ.");
		}
	}

	// A Sleeping Heap tile is drawn from its own art, a sleeping goblin wears "zzz" and an awake one does not, and a goblin craving Sleep
	// wears a Sleep-coloured pip (Grub's on a three-way tie, Sleep's when it is lowest), over its "zzz" when it craves in its sleep.
	async System.Threading.Tasks.Task SleepMarksCheck()
	{
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		sim.Apply(new PaintRoom(RoomKind.SleepingHeap, 0, 10, 10, 10, 10));
		for (var g = 0; g < s.GoblinCount; g++)
			(s.GoblinGrub[g], s.GoblinGrog[g], s.GoblinSleep[g]) = (100, 100, 100);
		(s.GoblinSleep[0], s.GoblinSleep[1], s.GoblinSleep[3]) = (50, 15, 15);
		GoblinTasks.BeginSleep(s, 0, dropTile: -1, asleep: true);
		GoblinTasks.BeginSleep(s, 1, dropTile: -1, asleep: true);
		(s.GoblinGrub[2], s.GoblinGrog[2], s.GoblinSleep[2]) = (20, 20, 20);
		(s.GoblinGrub[4], s.GoblinGrog[4], s.GoblinSleep[4]) = (25, 25, 10);
		var image = await Render(sim);

		var floor = TerrainPixel("surface", 11, 10, 0);
		ExpectRoom(image, s, 10, 10, 0);
		ExpectColor(image, 11 * WarrenView.CellSize + 9, 10 * WarrenView.CellSize + 9, floor, "A tile beside the Heap was drawn on.");

		Rect2 Marker(int g) => new(s.GoblinX[g] * WarrenView.CellSize + 3, s.GoblinY[g] * WarrenView.CellSize + 3, WarrenView.CellSize - 6, WarrenView.CellSize - 6);
		bool HasZzz(int g)
		{
			var marker = Marker(g);
			var baseline = WarrenView.ZzzBaseline(marker);
			for (var y = (int)baseline.Y - (WarrenView.ZzzFontSize - 2); y <= (int)baseline.Y; y++)
			for (var x = (int)baseline.X; x < (int)baseline.X + 10; x++)
				if (IsNear(image.GetPixel(x, y), WarrenView.ZzzColor))
					return true;
			return false;
		}
		Color PipAt(int g) => image.GetPixel((int)WarrenView.PipRect(Marker(g)).GetCenter().X, (int)WarrenView.PipRect(Marker(g)).GetCenter().Y);

		Require(HasZzz(0), "A sleeping goblin has no \"zzz\".");
		Require(HasZzz(1), "A goblin asleep and craving Sleep has no \"zzz\".");
		Require(!HasZzz(2) && !HasZzz(3), "An awake goblin wears \"zzz\".");
		foreach (var need in new[] { Need.Grub, Need.Grog, Need.Sleep })
			Require(!IsNear(PipAt(0), WarrenView.NeedColor(need)), $"A sleeping goblin with a comfortable meter has a {need} pip.");
		Require(IsNear(PipAt(1), WarrenView.NeedColor(Need.Sleep)), "A goblin craving Sleep in its sleep has no Sleep pip over its \"zzz\".");
		Require(IsNear(PipAt(3), WarrenView.NeedColor(Need.Sleep)), "A goblin craving Sleep has no Sleep pip.");
		Require(IsNear(PipAt(2), WarrenView.NeedColor(Need.Grub)), "On a three-way tie the pip should be Grub's.");
		Require(IsNear(PipAt(4), WarrenView.NeedColor(Need.Sleep)), "With the lowest meter Sleep's pip should show over Grub's and Grog's.");
		Require(!IsNear(WarrenView.NeedColor(Need.Sleep), WarrenView.NeedColor(Need.Grub)) && !IsNear(WarrenView.NeedColor(Need.Sleep), WarrenView.NeedColor(Need.Grog)),
			"The Sleep pip is too close to the others in colour.");
	}

	// The shirk band lies inside the goblin marker and clear of the pip in its top right corner.
	static void ShirkLayoutCheck()
	{
		var marker = new Rect2(3, 3, WarrenView.CellSize - 6, WarrenView.CellSize - 6);
		var band = WarrenView.ShirkBandRect(marker);
		Require(marker.Encloses(band), $"The shirk band {band} leaves its marker.");
		Require(!band.Intersects(WarrenView.PipRect(marker)), "The shirk band overlaps the pip.");
	}

	// A shirking goblin wears a lilac band across its body and a lilac ring round it; one that works does not; and a shirker that craves
	// still wears its Need pip, over the band's reach.
	async System.Threading.Tasks.Task ShirkMarkCheck()
	{
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		for (var g = 0; g < s.GoblinCount; g++)
			(s.GoblinGrub[g], s.GoblinGrog[g], s.GoblinSleep[g]) = (100, 100, 100);
		GoblinTasks.BeginShirk(s, 0, dropTile: -1);
		GoblinTasks.BeginShirk(s, 2, dropTile: -1);
		s.GoblinGrub[2] = 20;
		var image = await Render(sim);

		Rect2 Marker(int g) => new(s.GoblinX[g] * WarrenView.CellSize + 3, s.GoblinY[g] * WarrenView.CellSize + 3, WarrenView.CellSize - 6, WarrenView.CellSize - 6);
		Color Band(int g) { var c = WarrenView.ShirkBandRect(Marker(g)).GetCenter(); return image.GetPixel((int)c.X, (int)c.Y); }
		Color Ring(int g) => image.GetPixel((int)Marker(g).Position.X - 2, (int)Marker(g).GetCenter().Y);

		Require(IsNear(Band(0), WarrenView.ShirkColor), "A shirking goblin has no band across its body.");
		Require(IsNear(Ring(0), WarrenView.ShirkColor), "A shirking goblin has no ring round it.");
		Require(IsNear(Band(1), ArtSampling.Body(s, 1, 9, 9)) && !IsNear(Ring(1), WarrenView.ShirkColor), "A goblin that is not shirking wears the shirk marks.");
		var pip = WarrenView.PipRect(Marker(2)).GetCenter();
		Require(IsNear(image.GetPixel((int)pip.X, (int)pip.Y), WarrenView.NeedColor(Need.Grub)), "A shirking goblin that craves Grub has lost its pip.");
		Require(IsNear(Band(2), WarrenView.ShirkColor), "A shirking goblin that craves has lost its band.");
	}

	// The fight ring and cross lie inside their tile, and the fight colours are told apart from a shirk's.
	static void FightLayoutCheck()
	{
		var tile = new Rect2(0, 0, WarrenView.CellSize, WarrenView.CellSize);
		var marker = new Rect2(3, 3, WarrenView.CellSize - 6, WarrenView.CellSize - 6);
		Require(tile.Encloses(marker.Grow(2)), "The fight ring leaves its tile.");
		Require(WarrenView.FightRingColor(GoblinTask.Pursuing) == WarrenView.FightColor && WarrenView.FightRingColor(GoblinTask.Scuffling) == WarrenView.FightColor
			&& WarrenView.FightRingColor(GoblinTask.Scuffled) == WarrenView.FightColor && WarrenView.FightRingColor(GoblinTask.Recovering) == WarrenView.FightRestColor,
			"A stage of a fight wears the wrong ring.");
		Require(WarrenView.FightRingColor(GoblinTask.Idle) is null && WarrenView.FightRingColor(GoblinTask.Shirking) is null, "A goblin in no fight wears a fight ring.");
		foreach (var fight in new[] { WarrenView.FightColor, WarrenView.FightRestColor })
			Require(Math.Abs(fight.R - WarrenView.ShirkColor.R) + Math.Abs(fight.G - WarrenView.ShirkColor.G) + Math.Abs(fight.B - WarrenView.ShirkColor.B) > 0.3f,
				"A fight's ring is too close to a shirk's in colour.");
	}

	// A goblin pursuing, scuffling or being scuffled wears an orange ring, and a scuffler an orange cross over its body; a recovering one wears the banked-down ring;
	// one in no fight wears none; and a fighter that craves still wears its Need pip.
	async System.Threading.Tasks.Task FightMarkCheck()
	{
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		var places = new[] { (3, 3), (3, 12), (10, 10), (11, 10), (6, 20), (6, 21), (20, 6) };
		for (var g = 0; g < s.GoblinCount; g++)
		{
			(s.GoblinGrub[g], s.GoblinGrog[g], s.GoblinSleep[g]) = (100, 100, 100);
			(s.GoblinX[g], s.GoblinY[g]) = places[g];
		}
		GoblinTasks.BeginPursuit(s, 0, 1, dropTile: -1);
		GoblinTasks.BeginPursuit(s, 2, 3, dropTile: -1);
		GoblinTasks.BeginScuffle(s, 2, 3, victimDropTile: -1);
		GoblinTasks.BeginPursuit(s, 4, 5, dropTile: -1);
		GoblinTasks.BeginScuffle(s, 4, 5, victimDropTile: -1);
		GoblinTasks.FinishScuffle(s, 4);
		s.GoblinGrub[2] = 20;
		var image = await Render(sim);

		Rect2 Marker(int g) => new(s.GoblinX[g] * WarrenView.CellSize + 3, s.GoblinY[g] * WarrenView.CellSize + 3, WarrenView.CellSize - 6, WarrenView.CellSize - 6);
		Color Ring(int g) => image.GetPixel((int)Marker(g).Position.X - 2, (int)Marker(g).GetCenter().Y);
		Color Centre(int g) => image.GetPixel((int)Marker(g).GetCenter().X, (int)Marker(g).GetCenter().Y);

		Require(IsNear(Ring(0), WarrenView.FightColor), "A pursuing goblin has no fight ring.");
		Require(IsNear(Centre(0), ArtSampling.Body(s, 0, 9, 9)), "A pursuing goblin wears the scuffle cross.");
		Require(IsNear(Ring(2), WarrenView.FightColor) && IsNear(Ring(3), WarrenView.FightColor), "A scuffling goblin or its victim has no fight ring.");
		Require(IsNear(Centre(2), WarrenView.FightColor) && IsNear(Centre(3), WarrenView.FightColor), "A scuffling goblin or its victim has no cross over its body.");
		Require(IsNear(Ring(4), WarrenView.FightRestColor) && IsNear(Ring(5), WarrenView.FightRestColor), "A recovering goblin has no banked-down ring.");
		Require(IsNear(Centre(4), ArtSampling.Body(s, 4, 9, 9)), "A recovering goblin wears the scuffle cross.");
		Require(!IsNear(Ring(1), WarrenView.FightColor), "The target of a pursuit wears a fight ring before contact.");
		Require(!IsNear(Ring(6), WarrenView.FightColor) && !IsNear(Ring(6), WarrenView.FightRestColor), "A goblin in no fight wears a fight ring.");
		var pip = WarrenView.PipRect(Marker(2)).GetCenter();
		Require(IsNear(image.GetPixel((int)pip.X, (int)pip.Y), WarrenView.NeedColor(Need.Grub)), "A scuffling goblin that craves Grub has lost its pip under the cross.");
	}

	// The thief's ring and mask lie inside their tile, the mask clears the square a thief carries and the pip, and the thief's colour is told apart from a shirk's and a fight's.
	static void ThiefLayoutCheck()
	{
		var tile = new Rect2(0, 0, WarrenView.CellSize, WarrenView.CellSize);
		var marker = new Rect2(3, 3, WarrenView.CellSize - 6, WarrenView.CellSize - 6);
		Require(tile.Encloses(marker.Grow(2)), "The thief's ring leaves its tile.");
		var mask = WarrenView.ThiefMaskRect(marker);
		Require(marker.Encloses(mask), $"The thief's mask {mask} leaves its marker.");
		Require(!mask.Intersects(WarrenView.CarriedRect(marker, 0, 1)), "The thief's mask covers the unit it carries.");
		Require(!mask.Intersects(WarrenView.ShirkBandRect(marker)), "The thief's mask overlaps a shirk's band.");
		foreach (var other in new[] { WarrenView.ShirkColor, WarrenView.FightColor, WarrenView.FightRestColor, WarrenView.GoblinColor, WarrenView.MaterialColor(Material.Grub), WarrenView.MaterialColor(Material.Grog) })
			Require(Math.Abs(WarrenView.ThiefColor.R - other.R) + Math.Abs(WarrenView.ThiefColor.G - other.G) + Math.Abs(WarrenView.ThiefColor.B - other.B) > 0.3f,
				"The thief's colour is too close to another cue.");
	}

	// Every stage of a theft wears a ring and a mask in the thief's colour; the unit a thief carries still shows in its own colour over the body and the Need pip still shows;
	// a goblin that is not stealing wears neither.
	async System.Threading.Tasks.Task ThiefMarkCheck()
	{
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		var places = new[] { (3, 3), (3, 12), (10, 10), (11, 10), (6, 20), (6, 21), (20, 6) };
		for (var g = 0; g < s.GoblinCount; g++)
		{
			(s.GoblinGrub[g], s.GoblinGrog[g], s.GoblinSleep[g]) = (100, 100, 100);
			(s.GoblinX[g], s.GoblinY[g]) = places[g];
		}
		Array.Clear(s.TileItems);
		var far = s.TileIndex(25, 25, 0);
		// Goblin 0 is on its way to a Pile, goblin 1 is making off with Grub, goblin 2 is making off with Grog and craves Grub.
		GoblinTasks.BeginTheft(s, 0, far, Material.Grub, far + 1, dropTile: -1, atSource: false);
		GoblinTasks.BeginTheft(s, 1, far, Material.Grub, far + 1, dropTile: -1, atSource: true);
		GoblinTasks.FinishPilfer(s, 1);
		GoblinTasks.BeginTheft(s, 2, far, Material.Grog, far + 1, dropTile: -1, atSource: true);
		GoblinTasks.FinishPilfer(s, 2);
		s.GoblinGrub[2] = 20;
		var image = await Render(sim);

		Rect2 Marker(int g) => new(s.GoblinX[g] * WarrenView.CellSize + 3, s.GoblinY[g] * WarrenView.CellSize + 3, WarrenView.CellSize - 6, WarrenView.CellSize - 6);
		Color Ring(int g) => image.GetPixel((int)Marker(g).Position.X - 2, (int)Marker(g).GetCenter().Y);
		Color Mask(int g) { var c = WarrenView.ThiefMaskRect(Marker(g)).GetCenter(); return image.GetPixel((int)c.X, (int)c.Y); }
		Color Centre(int g) => image.GetPixel((int)Marker(g).GetCenter().X, (int)Marker(g).GetCenter().Y);

		foreach (var thief in new[] { 0, 1, 2 })
			Require(IsNear(Ring(thief), WarrenView.ThiefColor) && IsNear(Mask(thief), WarrenView.ThiefColor), $"Thief {thief} has lost its ring or mask.");
		Require(IsNear(Centre(0), ArtSampling.Body(s, 0, 9, 9)), "A thief with nothing yet in hand has something over its body.");
		ExpectMaterial(image, CarryRect(s, 1, 0, 1), Material.Grub, "A thief making off with Grub does not show the Grub.");
		ExpectMaterial(image, CarryRect(s, 2, 0, 1), Material.Grog, "A thief making off with Grog does not show the Grog.");
		var pip = WarrenView.PipRect(Marker(2)).GetCenter();
		Require(IsNear(image.GetPixel((int)pip.X, (int)pip.Y), WarrenView.NeedColor(Need.Grub)), "A thief that craves Grub has lost its pip.");
		Require(!IsNear(Ring(3), WarrenView.ThiefColor) && !IsNear(Mask(3), WarrenView.ThiefColor), "A goblin that is not stealing wears the thief's cue.");
	}


	static SimEvent IncidentFor(EventIconKind kind, int goblin, SimState s) => kind switch
	{
		EventIconKind.Shirk => new ShirkStarted(goblin),
		EventIconKind.Scuffle => new ScuffleStarted(goblin, (goblin + 1) % 7),
		EventIconKind.Theft => new TheftPickedUp(goblin, Material.Grog),
		EventIconKind.Trap => new GoblinSpiked(goblin, s.TileIndex(s.GoblinX[goblin], s.GoblinY[goblin], s.GoblinZ[goblin])),
		EventIconKind.LostHaul => new HaulCancelled(goblin),
		EventIconKind.Hit => new GoblinHit(goblin, 0),
		_ => new GoblinDied(goblin, DeathCause.HeroHit),
	};

	static List<(EventIcon Icon, Rect2 Rect)> LayoutOf(Simulation sim, EventIconBoard board, int viewZ = 0)
	{
		var view = new WarrenView { Sim = sim, Icons = board, ViewZ = viewZ };
		var laid = view.LayoutIcons();
		view.Free();
		return laid;
	}

	// The whole of an icon as drawn: rim, plate, and its symbol in the kind's colour. The middle pixel of every symbol is inked.
	static void ExpectIcon(Image image, Rect2 rect, EventIconKind kind, string where)
	{
		var at = (Vector2I)rect.Position;
		ExpectColor(image, at.X + EventIcons.Size / 2, at.Y, EventIcons.RimColor, $"{where}: no rim.");
		ExpectColor(image, at.X + 1, at.Y + EventIcons.Size / 2, EventIcons.PlateColor, $"{where}: no plate.");
		ExpectColor(image, at.X + EventIcons.Size / 2, at.Y + EventIcons.Size / 2, EventIcons.ColorOf(kind), $"{where}: the symbol is not in its colour.");
		using var picture = EventIcons.TextureOf(kind).GetImage();
		for (var y = 0; y < EventIcons.Size; y++)
		for (var x = 0; x < EventIcons.Size; x++)
			if (picture.GetPixel(x, y).A > 0.5f)
				ExpectColor(image, at.X + x, at.Y + y, picture.GetPixel(x, y), $"{where}: the drawn icon differs from its picture.");
	}

	// Each kind of icon draws whole inside the map, for a goblin in the open, in each corner and along each edge; the goblin's body is left showing.
	async System.Threading.Tasks.Task EventIconCheck()
	{
		// (10,10) is in the open: the starting cluster hems goblin 0 in, which puts its icon on its own body.
		var spots = new[] { (10, 10), (0, 0), (31, 0), (0, 31), (31, 31), (15, 0), (15, 31), (0, 15), (31, 15) };
		// The Heroes' own are over a Hero: see HeroEventIconCheck.
		foreach (var kind in Enum.GetValues<EventIconKind>().Where(kind => !EventIcons.IsHeroKind(kind)))
		foreach (var (x, y) in spots)
		{
			var sim = Simulation.NewWorld(seed: 1);
			var s = sim.State;
			(s.GoblinX[0], s.GoblinY[0]) = (x, y);
			var board = new EventIconBoard();
			board.Observe([IncidentFor(kind, 0, s)], s);
			var image = await Render(sim, icons: board);
			var (_, rect) = LayoutOf(sim, board).Single();
			var where = $"{kind} at ({x},{y})";

			Require(new Rect2(0, 0, image.GetWidth(), image.GetHeight()).Encloses(rect), $"{where}: the icon {rect} leaves the map.");
			ExpectIcon(image, rect, kind, where);
			var marker = new Rect2(s.GoblinX[0] * WarrenView.CellSize + 3, s.GoblinY[0] * WarrenView.CellSize + 3, WarrenView.CellSize - 6, WarrenView.CellSize - 6);
			ExpectColor(image, (int)marker.GetCenter().X, (int)marker.GetCenter().Y, ArtSampling.Body(s, 0, 9, 9), $"{where}: the goblin's body is covered.");
		}
	}

	// Four goblins on one tile with an incident each: four icons side by side, each whole.
	async System.Threading.Tasks.Task EventIconPileUpCheck()
	{
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		// In the open: at the starting cluster a Brute's body leaves the row no place beside the tile.
		for (var g = 0; g < 4; g++)
			(s.GoblinX[g], s.GoblinY[g]) = (10, 10);
		var board = new EventIconBoard();
		board.Observe([new ShirkStarted(0), new HaulCancelled(1), new TheftPickedUp(2, Material.Grub), new ScuffleStarted(3, 0)], s);
		var image = await Render(sim, icons: board);
		var laid = LayoutOf(sim, board);
		Require(laid.Count == 4, $"{laid.Count} of four icons laid out.");
		foreach (var (icon, rect) in laid)
			ExpectIcon(image, rect, icon.Kind, $"Crowd, goblin {icon.Goblin}");
		var captures = System.Environment.GetEnvironmentVariable("GOBLINTOWN_CAPTURE_DIR");
		if (!string.IsNullOrEmpty(captures))
		{
			System.IO.Directory.CreateDirectory(captures);
			image.SavePng(System.IO.Path.Combine(captures, "event-icons.png"));
		}
	}

	// An icon does not cover the cues of the goblin it shows over (pip, carried square) nor of its neighbour; once it expires the same cues
	// are there and its plate is gone.
	async System.Threading.Tasks.Task EventIconKeepsCuesCheck()
	{
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		(s.GoblinGrub[0], s.GoblinGrog[0], s.GoblinSleep[0]) = (20, 100, 100);
		GoblinTasks.FinishPickUp(s, 0, Material.Dirt);
		// In the open: at the starting cluster a Brute's body leaves goblin 0 no place beside its tile, so its icon lies on it.
		(s.GoblinX[0], s.GoblinY[0]) = (10, 10);
		(s.GoblinX[1], s.GoblinY[1]) = (11, 10);
		(s.GoblinGrub[1], s.GoblinGrog[1], s.GoblinSleep[1]) = (100, 10, 100);
		var board = new EventIconBoard();
		board.Observe([new HaulCancelled(0), new ShirkStarted(1)], s);

		Rect2 Marker(int g) => new(s.GoblinX[g] * WarrenView.CellSize + 3, s.GoblinY[g] * WarrenView.CellSize + 3, WarrenView.CellSize - 6, WarrenView.CellSize - 6);
		void ExpectCues(Image image, string when)
		{
			ExpectMaterial(image, CarryRect(s, 0, 0, 1), Material.Dirt, $"{when}: the carried item is covered.");
			ExpectColor(image, (int)WarrenView.PipRect(Marker(0)).GetCenter().X, (int)WarrenView.PipRect(Marker(0)).GetCenter().Y, WarrenView.NeedColor(Need.Grub), $"{when}: the Grub pip is covered.");
			ExpectColor(image, (int)WarrenView.PipRect(Marker(1)).GetCenter().X, (int)WarrenView.PipRect(Marker(1)).GetCenter().Y, WarrenView.NeedColor(Need.Grog), $"{when}: the neighbour's Grog pip is covered.");
			ExpectColor(image, (int)Marker(0).GetCenter().X, (int)Marker(0).Position.Y + 1, ArtSampling.Body(s, 0, 9, 4), $"{when}: a body is covered.");
		}

		ExpectCues(await Render(sim, icons: board), "With icons");
		var rects = LayoutOf(sim, board).Select(l => l.Rect).ToList();
		board.Advance(EventIconBoard.LifetimeSeconds);
		Require(board.Active.Count == 0, "The icons did not expire.");
		var after = await Render(sim, icons: board);
		ExpectCues(after, "After expiry");
		foreach (var rect in rects)
			Require(!IsNear(after.GetPixel((int)rect.Position.X + 1, (int)rect.Position.Y + EventIcons.Size / 2), EventIcons.PlateColor), $"The plate of {rect} outlived its icon.");
	}

	// An icon for a goblin on another level is not drawn on this one, wherever that goblin's coordinates would put it.
	async System.Threading.Tasks.Task EventIconOffLevelCheck()
	{
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		s.GoblinZ[0] = 1;
		var board = new EventIconBoard();
		board.Observe([new ShirkStarted(0)], s);
		Require(board.Active.Count == 1, "The level-1 goblin had no icon to hide.");
		Require(LayoutOf(sim, board, viewZ: 0).Count == 0, "An icon for a level-1 goblin laid out on level 0.");
		var below = await Render(sim, viewZ: 0, icons: board);
		var above = await Render(sim, viewZ: 1, icons: board);
		var rect = LayoutOf(sim, board, viewZ: 1).Single().Rect;
		var (px, py) = ((int)rect.Position.X + 1, (int)rect.Position.Y + EventIcons.Size / 2);
		Require(!IsNear(below.GetPixel(px, py), EventIcons.PlateColor), "Level 0 shows a level-1 goblin's icon.");
		Require(IsNear(above.GetPixel(px, py), EventIcons.PlateColor), "Level 1 does not show its own goblin's icon.");
	}

	// The "zzz" lies inside its tile, from the left edge of the goblin marker.
	static void ZzzLayoutCheck()
	{
		var tile = new Rect2(0, 0, WarrenView.CellSize, WarrenView.CellSize);
		var marker = new Rect2(3, 3, WarrenView.CellSize - 6, WarrenView.CellSize - 6);
		var baseline = WarrenView.ZzzBaseline(marker);
		var width = ThemeDB.FallbackFont.GetStringSize("zzz", HorizontalAlignment.Left, -1, WarrenView.ZzzFontSize).X;
		var text = new Rect2(baseline.X, baseline.Y - (WarrenView.ZzzFontSize - 2), width, WarrenView.ZzzFontSize - 2);
		Require(tile.Encloses(text), $"The \"zzz\" {text} leaves its tile.");
	}

	async System.Threading.Tasks.Task NeedMarksCheck()
	{
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		for (var g = 0; g < s.GoblinCount; g++)
			(s.GoblinGrub[g], s.GoblinGrog[g]) = (100, 100);
		s.GoblinGrub[0] = 29;
		s.GoblinGrub[3] = 0;
		s.GoblinGrog[1] = 29;
		(s.GoblinGrub[2], s.GoblinGrog[2]) = (25, 10);
		(s.GoblinGrub[5], s.GoblinGrog[5]) = (20, 20);
		s.GoblinGrog[6] = 0;
		GoblinTasks.FinishPickUp(s, 3, Material.Dirt);
		var image = await Render(sim);

		Color Body(int g) => image.GetPixel(s.GoblinX[g] * WarrenView.CellSize + 7, s.GoblinY[g] * WarrenView.CellSize + 13);
		Color Art(int g, bool starving = false) => ArtSampling.Body(s, g, 7, 13, starving);
		Vector2I Pip(int g)
		{
			var marker = new Rect2(s.GoblinX[g] * WarrenView.CellSize + 3, s.GoblinY[g] * WarrenView.CellSize + 3, WarrenView.CellSize - 6, WarrenView.CellSize - 6);
			return (Vector2I)WarrenView.PipRect(marker).GetCenter();
		}

		Require(IsNear(Body(0), Art(0)), "A craving goblin's sprite should keep its colours.");
		ExpectColor(image, Pip(0).X, Pip(0).Y, WarrenView.MaterialColor(Material.Grub), "A goblin craving Grub has no Grub pip.");
		ExpectColor(image, Pip(1).X, Pip(1).Y, WarrenView.MaterialColor(Material.Grog), "A goblin craving Grog has no Grog pip.");
		Require(IsNear(Body(1), Art(1)), "A goblin craving Grog should keep its sprite colours.");
		ExpectColor(image, Pip(2).X, Pip(2).Y, WarrenView.MaterialColor(Material.Grog), "With the lower Grog meter, the pip should be Grog's.");
		ExpectColor(image, Pip(5).X, Pip(5).Y, WarrenView.MaterialColor(Material.Grub), "On a tie the pip should be Grub's.");
		Require(IsNear(Body(3), Art(3, starving: true)), "A Starving goblin's body is not tinted.");
		ExpectColor(image, Pip(3).X, Pip(3).Y, WarrenView.MaterialColor(Material.Grub), "A Starving goblin has no Grub pip.");
		ExpectMaterial(image, CarryRect(s, 3, 0, 1), Material.Dirt, "The pip covered the Starving carrier's item.");
		Require(IsNear(Body(4), Art(4)), "A fed goblin's sprite should keep its colours.");
		foreach (var need in new[] { Need.Grub, Need.Grog, Need.Sleep })
			Require(!IsNear(image.GetPixel(Pip(4).X, Pip(4).Y), WarrenView.NeedColor(need)), $"A fed goblin has a {need} pip.");
		Require(IsNear(Body(6), Art(6)), "Grog at 0 should not tint the goblin.");
		ExpectColor(image, Pip(6).X, Pip(6).Y, WarrenView.MaterialColor(Material.Grog), "A goblin with Grog at 0 has no Grog pip.");
	}

	// The pip lies inside its tile, and clear of the carried square at the middle of the marker.
	static void PipLayoutCheck()
	{
		var tile = new Rect2(0, 0, WarrenView.CellSize, WarrenView.CellSize);
		var marker = new Rect2(3, 3, WarrenView.CellSize - 6, WarrenView.CellSize - 6);
		var pip = WarrenView.PipRect(marker);
		Require(tile.Encloses(pip), $"The pip {pip} leaves its tile.");
		Require(!pip.Intersects(WarrenView.CarriedRect(marker, 0, 1)), "The pip overlaps the carried square.");
	}

	// The first lit pixel of a count's chip, or its text colour, is read at the count's baseline.
	static bool HasChip(Image image, int tileX, int tileY, int slot)
	{
		var rect = new Rect2(tileX * WarrenView.CellSize, tileY * WarrenView.CellSize, WarrenView.CellSize, WarrenView.CellSize);
		var chip = WarrenView.CountChipRect(WarrenView.CountBaseline(rect, slot), 0);
		return IsNear(image.GetPixel((int)chip.Position.X, (int)chip.Position.Y), WarrenView.FullCountChipColor);
	}

	// A count in the right slot is drawn in its material's colour, or on the chip when full: some pixel of the slot's band has it.
	static void ExpectCount(Image image, int tileX, int tileY, int slot, Material material, bool chip)
	{
		Require(HasChip(image, tileX, tileY, slot) == chip, $"Tile {tileX}, slot {slot}: the chip is {(chip ? "missing" : "present")}.");
		var rect = new Rect2(tileX * WarrenView.CellSize, tileY * WarrenView.CellSize, WarrenView.CellSize, WarrenView.CellSize);
		ExpectMaterial(image, WarrenView.PileIconRect(rect, slot), material, "The Pile count has the wrong material icon.");
		if (chip)
			return;
		var baseline = WarrenView.CountBaseline(rect, slot);
		var found = false;
		for (var y = (int)baseline.Y - (WarrenView.CountFontSize - 2); y <= (int)baseline.Y && !found; y++)
		for (var x = (int)baseline.X; x < (int)baseline.X + 8 && !found; x++)
			found = IsNear(image.GetPixel(x, y), WarrenView.MaterialColor(material));
		Require(found, $"Tile {tileX}, slot {slot}: no {material}-coloured count was drawn.");
	}

	// Every material has a colour of its own, so a loose square or a carried square says what it is.
	static void ColourChecks()
	{
		foreach (var a in Materials)
		foreach (var b in Materials)
		{
			if (a >= b)
				continue;
			var (ca, cb) = (WarrenView.MaterialColor(a), WarrenView.MaterialColor(b));
			Require(Math.Abs(ca.R - cb.R) + Math.Abs(ca.G - cb.G) + Math.Abs(ca.B - cb.B) > 0.3f, $"{a} and {b} have colours too close to tell apart.");
		}
	}

	// The loose squares of every material fit one tile without overlap.
	static void LooseLayoutChecks()
	{
		var rect = new Rect2(0, 0, WarrenView.CellSize, WarrenView.CellSize);
		for (var i = 0; i < Materials.Length; i++)
		{
			var square = WarrenView.LooseSquare(rect, i);
			Require(rect.Encloses(square), $"Loose square {i} leaves the tile.");
			for (var j = 0; j < i; j++)
				Require(!square.Intersects(WarrenView.LooseSquare(rect, j)), $"Loose squares {i} and {j} overlap.");
		}
	}

	static Rect2 CarryRect(SimState s, int goblin, int slot, int carriers)
	{
		var marker = new Rect2(s.GoblinX[goblin] * WarrenView.CellSize + 3, s.GoblinY[goblin] * WarrenView.CellSize + 3,
			WarrenView.CellSize - 6, WarrenView.CellSize - 6);
		return WarrenView.CarriedRect(marker, slot, carriers);
	}

	static (int X, int Y) Square(SimState s, int goblin, int slot, int carriers)
	{
		var center = CarryRect(s, goblin, slot, carriers).GetCenter();
		return ((int)center.X, (int)center.Y);
	}

	// Compare every sampled opaque source pixel, rather than assuming the centre of every silhouette is filled.
	static void ExpectMaterial(Image actual, Rect2 rect, Material material, string message, bool waiting = false, Image? background = null)
	{
		var sprite = GD.Load<Texture2D>($"res://art/materials/{material.ToString().ToLowerInvariant()}.png").GetImage();
		sprite.Decompress();
		if (waiting)
			sprite.AdjustBcs(0.8f, 1, 0);
		var opaque = 0;
		for (var y = 0; y < (int)rect.Size.Y; y++)
		for (var x = 0; x < (int)rect.Size.X; x++)
		{
			var px = (int)rect.Position.X + x;
			var py = (int)rect.Position.Y + y;
			if (rect.Size.X < 3 || rect.Size.Y < 3)
			{
				ExpectColor(actual, px, py, WarrenView.MaterialColor(material), message);
				opaque++;
				continue;
			}
			// The filter blends neighbouring texels; where it mixes clear and opaque ones the result rests on import details, so only
			// pixels the art fills or leaves clear are judged.
			var matched = true;
			switch (ArtSampling.Drawn(sprite, rect, px, py))
			{
				case { A: > 0.99f } colour:
					matched = IsNear(actual.GetPixel(px, py), colour);
					opaque++;
					break;
				case { A: < 0.01f }:
					matched = background == null || IsNear(actual.GetPixel(px, py), background.GetPixel(px, py));
					break;
			}
			Require(matched, $"{message} {material} pixel ({px}, {py}) differs from the sprite: {actual.GetPixel(px, py)}.");
		}
		Require(opaque > 0, $"{material} has no visible opaque pixels at {rect.Size}.");
	}

	async System.Threading.Tasks.Task<Image> Render(Simulation sim, int viewZ = 0, EventIconBoard? icons = null, int zoom = 1)
	{
		var size = new Vector2I(sim.State.Width * WarrenView.CellSize, sim.State.Height * WarrenView.CellSize) * zoom;
		var viewport = new SubViewport { Size = size, RenderTargetUpdateMode = SubViewport.UpdateMode.Once };
		viewport.AddChild(new WarrenView { Sim = sim, ViewZ = viewZ, Icons = icons, Scale = Vector2.One * zoom });
		AddChild(viewport);
		await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
		var image = viewport.GetTexture().GetImage();
		RemoveChild(viewport);
		viewport.Free();
		return image;
	}

	static bool IsNear(Color a, Color b) => Math.Abs(a.R - b.R) < 0.03f && Math.Abs(a.G - b.G) < 0.03f && Math.Abs(a.B - b.B) < 0.03f;

	static void ExpectColor(Image image, int x, int y, Color expected, string message)
	{
		var actual = image.GetPixel(x, y);
		Require(IsNear(actual, expected), $"{message} Pixel ({x}, {y}) was {actual}, expected {expected}.");
	}

	static void Require(bool condition, string message)
	{
		if (!condition)
			throw new Exception(message);
	}
}
