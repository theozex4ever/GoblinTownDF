using System.Text.Json;
using System.Text.Json.Nodes;
using Goblins.Sim;
using Xunit;
using static Goblins.Sim.Tests.SimTestHelpers;

namespace Goblins.Sim.Tests;

public class PartyArrivalTests
{
	/// <summary>A warren with no goblins and nothing lying about, so its stores only change when a test changes them.</summary>
	static Simulation Still(int seed = 1)
	{
		var sim = Simulation.NewWorld(seed);
		sim.State.GoblinCount = 0;
		Array.Clear(sim.State.TileItems);
		sim.RecheckReachability();
		return sim;
	}

	static int Pile(Simulation sim, int x, int y, int grub = 0, int grog = 0)
	{
		var s = sim.State;
		var tile = s.TileIndex(x, y, 0);
		s.Piles[tile] = 1;
		s.AddItems(tile, Material.Grub, grub);
		s.AddItems(tile, Material.Grog, grog);
		sim.RecheckReachability();
		return tile;
	}

	/// <summary>Stores 150 units across three Piles.</summary>
	static void Provision(Simulation sim)
	{
		Pile(sim, 4, 4, grub: 30, grog: 30);
		Pile(sim, 5, 4, grub: 30, grog: 30);
		Pile(sim, 6, 4, grub: 30);
	}

	static string Save(Simulation sim) => SimJson.Serialize(sim);

	[Fact]
	public void The_warning_shows_the_first_tick_stored_Grub_plus_Grog_reaches_150()
	{
		var sim = Still();
		var s = sim.State;
		Pile(sim, 5, 4, grub: 30, grog: 30);
		Pile(sim, 6, 4, grub: 30);
		var pile = Pile(sim, 4, 4, grub: 30, grog: 29);
		// Loose units are not stored, and neither is anything but Grub and Grog.
		s.AddItems(s.TileIndex(8, 8, 0), Material.Grub, 100);
		s.AddItems(pile, Material.Fungus, 30);
		s.AddItems(pile, Material.Dirt, 30);
		sim.RecheckReachability();

		RunTicks(sim, 25);
		Assert.Equal(0, s.PartyWarningTick);

		s.AddItems(pile, Material.Grog, 1);
		RunTicks(sim, 1);

		Assert.Equal(26, s.PartyWarningTick);
		Assert.Equal(0, s.HeroCount);
	}

	[Fact]
	public void The_Party_arrives_exactly_600_ticks_after_the_warning()
	{
		var sim = Still();
		var s = sim.State;
		RunTicks(sim, 10);
		Provision(sim);
		RunTicks(sim, 1);
		Assert.Equal(11, s.PartyWarningTick);

		RunTicks(sim, 599);
		Assert.Equal(610, s.Tick);
		Assert.Equal(0, s.HeroCount);

		RunTicks(sim, 1);
		Assert.Equal(3, s.HeroCount);
		Assert.Equal(611, s.PartyArrivalTick);
		Assert.Equal(11, s.PartyWarningTick);
		Assert.All(s.HeroState, state => Assert.Equal((byte)HeroState.Visiting, state));
	}

	[Fact]
	public void A_Party_that_arrives_on_its_own_is_the_one_a_Command_would_have_summoned()
	{
		var drawn = Still(seed: 7);
		Provision(drawn);
		RunTicks(drawn, 601);
		var summoned = Still(seed: 7);
		// Summoned on the same tick, and with no goblins nothing else has drawn from either Rng.
		RunTicks(summoned, 601);
		summoned.Apply(new SummonHeroes());

		Assert.Equal(summoned.State.PartyEdge, drawn.State.PartyEdge);
		Assert.Equal(summoned.State.HeroTile, drawn.State.HeroTile);
		Assert.Equal(summoned.State.HeroHealth, drawn.State.HeroHealth);
		Assert.Equal(summoned.State.HeroStepTicks, drawn.State.HeroStepTicks);
	}

	[Fact]
	public void With_bare_stores_the_warning_shows_at_tick_11400_and_the_Party_arrives_at_tick_12000()
	{
		var sim = Still();
		var s = sim.State;

		RunTicks(sim, 11_399);
		Assert.Equal(0, s.PartyWarningTick);
		RunTicks(sim, 1);
		Assert.Equal(11_400, s.PartyWarningTick);

		RunTicks(sim, 599);
		Assert.Equal(0, s.HeroCount);
		RunTicks(sim, 1);
		Assert.Equal(3, s.HeroCount);
		Assert.Equal(12_000, s.PartyArrivalTick);
	}

	[Fact]
	public void The_warning_is_not_withdrawn_when_stores_fall()
	{
		var sim = Still();
		var s = sim.State;
		Provision(sim);
		RunTicks(sim, 1);

		Array.Clear(s.TileItems);
		sim.RecheckReachability();
		RunTicks(sim, 600);

		Assert.Equal(1, s.PartyWarningTick);
		Assert.Equal(601, s.PartyArrivalTick);
	}

	[Fact]
	public void Only_one_Party_comes_on_its_own_per_run()
	{
		var sim = Still();
		var s = sim.State;
		Provision(sim);
		RunTicks(sim, 601);
		var arrival = s.PartyArrivalTick;

		// Long past the fallback, with the larder still full and the first Party long gone.
		RunTicks(sim, 12_000);

		Assert.Equal(3, s.HeroCount);
		Assert.Equal(arrival, s.PartyArrivalTick);
		Assert.Equal(1, s.PartyWarningTick);
		Assert.All(s.HeroState, state => Assert.Equal((byte)HeroState.Gone, state));
	}

	[Fact]
	public void A_Party_summoned_before_the_warning_is_the_runs_one_Party()
	{
		var sim = Still();
		var s = sim.State;
		RunTicks(sim, 5);
		sim.Apply(new SummonHeroes());
		Provision(sim);

		RunTicks(sim, 12_100);

		Assert.Equal(0, s.PartyWarningTick);
		Assert.Equal(5, s.PartyArrivalTick);
		Assert.Equal(3, s.HeroCount);
	}

	[Fact]
	public void A_Party_summoned_between_the_warning_and_the_arrival_does_not_come_twice()
	{
		var sim = Still();
		var s = sim.State;
		Provision(sim);
		RunTicks(sim, 100);
		sim.Apply(new SummonHeroes());
		var rng = s.Rng.State;
		var edge = s.PartyEdge;

		RunTicks(sim, 1_000);

		Assert.Equal(1, s.PartyWarningTick);
		Assert.Equal(100, s.PartyArrivalTick);
		Assert.Equal(edge, s.PartyEdge);
		Assert.Equal(rng, s.Rng.State);
		Assert.Equal(3, s.HeroCount);
	}

	[Theory]
	[InlineData(1)]
	[InlineData(2)]
	[InlineData(4)]
	public void Arrival_drops_the_speed_to_1x_without_pausing(int speed)
	{
		var sim = Still();
		var s = sim.State;
		Provision(sim);
		RunTicks(sim, 600);
		sim.Apply(new SetSpeed(speed));
		sim.DrainEvents();
		// The warning leaves the speed alone.
		Assert.Equal(speed, s.Speed);

		sim.Advance(0.1 / speed);

		Assert.Equal(3, s.HeroCount);
		Assert.Equal(1, s.Speed);
		Assert.False(s.Paused);
		Assert.Equal(speed == 1 ? [] : [new SpeedChanged(1)], sim.DrainEvents().OfType<SpeedChanged>());
	}

	[Fact]
	public void The_warning_leaves_the_speed_alone()
	{
		var sim = Still();
		sim.Apply(new SetSpeed(4));
		Provision(sim);

		sim.Advance(0.025);

		Assert.Equal(1, sim.State.PartyWarningTick);
		Assert.Equal(4, sim.State.Speed);
	}

	[Fact]
	public void A_summoned_Party_drops_the_speed_to_1x_too_even_while_paused()
	{
		var sim = Still();
		sim.Apply(new SetSpeed(4));
		sim.Apply(new SetPaused(true));

		sim.Apply(new SummonHeroes());

		Assert.Equal(1, sim.State.Speed);
		Assert.True(sim.State.Paused);

		// The run's one Party has come, so a second summons changes nothing.
		sim.Apply(new SetSpeed(4));
		sim.Apply(new SummonHeroes());
		Assert.Equal(4, sim.State.Speed);
	}

	// ---- Hits ----

	[Fact]
	public void A_Party_that_arrives_on_its_own_first_hits_on_the_next_tick()
	{
		var sim = Still(seed: 7);
		var s = sim.State;
		Provision(sim);
		RunTicks(sim, 600);
		// A Grunt on the Knight's spot of every edge, since the edge is not drawn until the Party comes.
		(int X, int Y)[] spots = [(15, 0), (31, 15), (15, 31), (0, 15)];
		s.GoblinCount = spots.Length;
		for (var g = 0; g < spots.Length; g++)
		{
			(s.GoblinX[g], s.GoblinY[g], s.GoblinZ[g]) = (spots[g].X, spots[g].Y, 0);
			(s.GoblinGrub[g], s.GoblinGrog[g], s.GoblinSleep[g]) = (100, 100, 100);
		}
		sim.RecheckReachability();
		sim.DrainEvents();

		RunTicks(sim, 1);
		Assert.Equal(3, s.HeroCount);
		Assert.Empty(sim.DrainEvents().OfType<GoblinHit>());

		RunTicks(sim, 1);
		Assert.NotEmpty(sim.DrainEvents().OfType<GoblinHit>());
	}

	[Fact]
	public void A_save_of_a_pending_warning_holds_no_Hit_timers()
	{
		var sim = Still();
		Provision(sim);
		RunTicks(sim, 300);
		Assert.Empty(sim.State.HeroHitTicks);
		var node = JsonNode.Parse(Save(sim))!;
		node["HeroHitTicks"] = "AAAA"; // three timers and no Party

		Assert.Throws<JsonException>(() => SimJson.Deserialize(node.ToJsonString()));
	}

	[Fact]
	public void A_save_of_a_pending_warning_holds_no_goblin_Hit_timers()
	{
		var sim = Still();
		Provision(sim);
		RunTicks(sim, 300);
		Assert.Empty(sim.State.HeroHitTicks);
		sim.State.GoblinCount = 1; // one of the world's goblins, to hold the timer
		SimJson.Deserialize(Save(sim));
		sim.State.GoblinHitTicks[0] = 1; // no Party to have hit

		Assert.Throws<JsonException>(() => SimJson.Deserialize(Save(sim)));
	}

	// ---- saves and replay ----

	[Theory]
	[InlineData(9)] // just before the warning
	[InlineData(10)] // the warning tick
	[InlineData(300)] // between warning and arrival
	[InlineData(609)] // just before arrival
	[InlineData(610)] // the arrival tick
	[InlineData(900)] // after arrival
	public void A_save_around_the_warning_neither_repeats_nor_skips_the_arrival(int saveAt)
	{
		var sim = Still(seed: 7);
		var s = sim.State;
		RunTicks(sim, 9);
		// Stored after tick 9, so the warning shows on tick 10. A save at 9 already holds the stores.
		Provision(sim);
		RunTicks(sim, saveAt - 9);

		var restored = SimJson.Deserialize(Save(sim));

		Assert.Equal(Save(sim), Save(restored));
		RunTicks(sim, 2_500 - saveAt);
		RunTicks(restored, 2_500 - saveAt);
		Assert.Equal(Save(sim), Save(restored));
		Assert.Equal(10, restored.State.PartyWarningTick);
		Assert.Equal(610, restored.State.PartyArrivalTick);
	}

	[Fact]
	public void The_same_Commands_replay_a_provisioned_warren_exactly()
	{
		(string Save, long Warning, long Arrival) Run()
		{
			var sim = Simulation.NewWorld(seed: 7);
			// Grub and Grog enough, dropped loose beside the goblins for them to haul into a Pile.
			var s = sim.State;
			s.AddItems(s.TileIndex(18, 14, 0), Material.Grub, 45);
			s.AddItems(s.TileIndex(18, 18, 0), Material.Grog, 45);
			// Most of it is in store already: this is about the last of the hauling.
			Pile(sim, 6, 4, grub: 30, grog: 30);
			Pile(sim, 7, 4, grub: 30);
			sim.Apply(new PaintPile(0, 13, 13, 17, 14));
			RunTicks(sim, 2_000);
			return (Save(sim), s.PartyWarningTick, s.PartyArrivalTick);
		}

		var first = Run();

		Assert.InRange(first.Warning, 1, 1_400);
		Assert.Equal(first.Warning + 600, first.Arrival);
		Assert.Equal(first, Run());
	}

	[Theory]
	[InlineData(0, "PartyWarningTick", "-1")]
	[InlineData(10, "PartyWarningTick", "11")] // in the future
	[InlineData(700, "PartyWarningTick", "50")] // the Party would have arrived by now
	[InlineData(10, "PartyArrivalTick", "3")] // an arrival with no Party
	public void A_save_with_an_impossible_warning_is_rejected(int ticks, string property, string value)
	{
		var sim = Still();
		RunTicks(sim, ticks);
		var node = JsonNode.Parse(Save(sim))!;
		node[property] = JsonNode.Parse(value);

		Assert.Throws<JsonException>(() => SimJson.Deserialize(node.ToJsonString()));
	}

	[Theory]
	[InlineData("PartyWarningTick", "-1")]
	[InlineData("PartyWarningTick", "700")] // after the Party came
	[InlineData("PartyWarningTick", "2")] // more than 600 ticks before the Party came
	[InlineData("PartyArrivalTick", "611")] // later than its warning allows
	[InlineData("PartyArrivalTick", "9")] // before its warning
	public void A_save_whose_arrival_does_not_fit_its_warning_is_rejected(string property, string value)
	{
		var sim = Still();
		RunTicks(sim, 9);
		Provision(sim);
		RunTicks(sim, 700);
		Assert.Equal((10, 610), (sim.State.PartyWarningTick, sim.State.PartyArrivalTick));
		var node = JsonNode.Parse(Save(sim))!;
		node[property] = JsonNode.Parse(value);
		if (value == "700")
			node["Tick"] = 800;

		Assert.Throws<JsonException>(() => SimJson.Deserialize(node.ToJsonString()));
	}

	[Fact]
	public void A_save_past_the_fallback_without_a_warning_or_a_Party_is_rejected()
	{
		var node = JsonNode.Parse(Save(Still()))!;
		node["Tick"] = 11_400;

		Assert.Throws<JsonException>(() => SimJson.Deserialize(node.ToJsonString()));
	}

	[Fact]
	public void A_save_from_before_the_warning_is_rejected()
	{
		var node = JsonNode.Parse(Save(Still()))!.AsObject();
		node.Remove("PartyWarningTick");

		Assert.Throws<JsonException>(() => SimJson.Deserialize(node.ToJsonString()));
	}
}
