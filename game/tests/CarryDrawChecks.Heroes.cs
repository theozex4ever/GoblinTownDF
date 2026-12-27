using System;
using System.Linq;
using Godot;
using Goblins.Sim;
using Material = Goblins.Sim.Material;

namespace AThousandGoblinsDeep;

public partial class CarryDrawChecks
{
	// Each Hero kind of icon drawn whole beside a Hero in the open, in each corner and along each edge, with the Hero's sprite left showing.
	async System.Threading.Tasks.Task HeroEventIconCheck()
	{
		var spots = new[] { (10, 10), (0, 3), (31, 3), (0, 31), (31, 31), (15, 3), (15, 31), (0, 15), (31, 15) };
		foreach (var kind in Enum.GetValues<EventIconKind>().Where(EventIcons.IsHeroKind))
		foreach (var (x, y) in spots)
		{
			var sim = Simulation.NewWorld(seed: 1);
			var s = sim.State;
			sim.Apply(new SummonHeroes());
			s.GoblinCount = 0;
			s.HeroTile[0] = s.TileIndex(x, y, 0);
			(s.HeroTile[1], s.HeroTile[2]) = (s.TileIndex(20, 20, 0), s.TileIndex(22, 20, 0));
			var board = new EventIconBoard();
			board.Observe([kind switch
			{
				EventIconKind.HeroHit => new HeroHit(0, 0),
				EventIconKind.HeroDowned => new HeroDowned(0),
				EventIconKind.HeroRouted => new HeroRouted(0),
				EventIconKind.HeroHealed => new HeroHealed(2, 0, 3),
				_ => (SimEvent)new HeroLooted(0, Material.Grub),
			}], s);
			var image = await Render(sim, icons: board);
			var (_, rect) = LayoutOf(sim, board).Single();
			var where = $"{kind} beside the Knight at ({x},{y})";

			Require(new Rect2(0, 0, image.GetWidth(), image.GetHeight()).Encloses(rect), $"{where}: the icon {rect} leaves the map.");
			ExpectIcon(image, rect, kind, where);
			Require(ArtSampling.ShowsHero(image, HeroClass.Knight, 0, WarrenView.HeroSpriteRect(x, y, 0, 1)), $"{where}: the Knight's sprite is covered.");
		}

		// The Party at once, each wearing a kind of icon: written out for a look at 1×, and 4×.
		foreach (var (name, kinds) in new[]
		{
			("hero-event-icons", new[] { EventIconKind.HeroHit, EventIconKind.HeroLooted, EventIconKind.HeroHealed }),
			("hero-event-icons-after", new[] { EventIconKind.HeroDowned, EventIconKind.HeroRouted, EventIconKind.HeroHit }),
		})
		{
			var sim = Simulation.NewWorld(seed: 1);
			var s = sim.State;
			sim.Apply(new SummonHeroes());
			s.GoblinCount = 0;
			(int X, int Y)[] at = [(6, 6), (11, 6), (16, 6)];
			for (var h = 0; h < 3; h++)
				s.HeroTile[h] = s.TileIndex(at[h].X, at[h].Y, 0);
			HeroSystem.Damage(s, 1, 4);
			if (kinds[0] == EventIconKind.HeroDowned)
				HeroSystem.Damage(s, 0, 100);
			var board = new EventIconBoard();
			board.Observe(kinds.Select((kind, hero) => kind switch
			{
				EventIconKind.HeroHit => new HeroHit(hero, 0),
				EventIconKind.HeroDowned => new HeroDowned(hero),
				EventIconKind.HeroRouted => new HeroRouted(hero),
				EventIconKind.HeroHealed => new HeroHealed(2, hero, 3),
				_ => (SimEvent)new HeroLooted(hero, Material.Grub),
			}).ToList(), s);
			var image = await Render(sim, icons: board);
			var laid = LayoutOf(sim, board);
			Require(laid.Count == 3, $"{laid.Count} of three Heroes' icons laid out.");
			foreach (var (icon, rect) in laid)
				ExpectIcon(image, rect, icon.Kind, $"{name}, Hero {icon.Hero}");

			var captures = System.Environment.GetEnvironmentVariable("GOBLINTOWN_CAPTURE_DIR");
			if (!string.IsNullOrEmpty(captures))
			{
				System.IO.Directory.CreateDirectory(captures);
				image.SavePng(System.IO.Path.Combine(captures, $"{name}.png"));
				var zoomed = await Render(sim, icons: board, zoom: 4);
				using var crop = zoomed.GetRegion(new Rect2I(4 * 18 * 4, 2 * 18 * 4, 15 * 18 * 4, 7 * 18 * 4));
				crop.SavePng(System.IO.Path.Combine(captures, $"{name}-4x.png"));
			}
		}
	}
}
