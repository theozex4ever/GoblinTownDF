using System.Text.Json;
using System.Text.Json.Nodes;
using Goblins.Sim;
using Xunit;
using static Goblins.Sim.Tests.SimTestHelpers;

namespace Goblins.Sim.Tests;

// The Rogue's looting: the sack, the way home with it, and what happens to it when the Rogue goes down.
public partial class HeroTests
{
	/// <summary>An empty warren with one Pile two tiles east of the Rogue, who reaches it on the sixth tick.</summary>
	static (Simulation Sim, int Pile) RogueBesideAPile(int grub = 0, int grog = 0)
	{
		var sim = EmptyWarren();
		Pile(sim, 12, 10, grub: grub, grog: grog);
		Place(sim.State, Rogue, 10, 10);
		return (sim, sim.State.TileIndex(12, 10, 0));
	}

	const int TicksToThePile = 6;

	[Fact]
	public void At_its_Pile_the_Rogue_takes_1_unit_every_5_ticks_Grog_before_Grub()
	{
		var (sim, pile) = RogueBesideAPile(grub: 20, grog: 2);
		var s = sim.State;
		(int Grog, int Grub) Stock() => (s.ItemCount(pile, Material.Grog), s.ItemCount(pile, Material.Grub));
		(int Grog, int Grub) Sack() => (s.HeroSackGrog[Rogue], s.HeroSackGrub[Rogue]);

		RunTicks(sim, TicksToThePile + 4);
		Assert.Equal(pile, s.HeroTile[Rogue]);
		Assert.Equal((2, 20), Stock());

		RunTicks(sim, 1);
		Assert.Equal((1, 20), Stock());
		Assert.Equal((1, 0), Sack());

		RunTicks(sim, 4);
		Assert.Equal((1, 20), Stock());
		RunTicks(sim, 1);
		Assert.Equal((0, 20), Stock());
		RunTicks(sim, 5);
		Assert.Equal((0, 19), Stock());
		Assert.Equal((2, 1), Sack());
		Assert.Equal(pile, s.HeroTile[Rogue]);
	}

	[Fact]
	public void A_goblin_eating_the_unit_the_Rogue_takes_is_left_with_nothing()
	{
		var (sim, pile) = RogueBesideAPile(grub: 1);
		var s = sim.State;
		Place(s, Rogue, 12, 10);
		(s.GoblinCount, s.GoblinX[0], s.GoblinY[0], s.GoblinZ[0]) = (1, 12, 10, 0);
		s.GoblinGrub[0] = 10;
		sim.RecheckReachability();
		GoblinTasks.BeginSeek(s, 0, dropTile: -1, eating: true, Material.Grub);
		s.HeroLootTicks[Rogue] = 1;

		// The Heroes' turns alone: a Grunt would not sit and eat beside a Rogue, and this is what the taking does to a meal.
		var heroes = new HeroSystem(new GridPathfinder(), []);
		for (var tick = 0; tick < HeroRules.LootTicks; tick++)
			heroes.Step(s);

		Assert.Equal(1, s.HeroSackGrub[Rogue]);
		Assert.NotEqual(GoblinTask.Eating, (GoblinTask)s.GoblinTask[0]);
		Assert.Equal(0, s.ItemCount(pile, Material.Grub));
		Assert.Null(GoblinTasks.FindViolation(s));
	}

	[Fact]
	public void Taking_from_a_full_Pile_makes_room_for_a_waiting_Haul()
	{
		var (sim, pile) = RogueBesideAPile(grog: SimState.PileCapacity);
		var s = sim.State;
		var loose = s.TileIndex(2, 2, 0);
		s.AddItems(loose, Material.Grog, 1);
		(s.GoblinCount, s.GoblinX[0], s.GoblinY[0], s.GoblinZ[0]) = (1, 30, 30, 0);
		(s.GoblinGrub[0], s.GoblinGrog[0], s.GoblinSleep[0]) = (100, 100, 100);
		sim.RecheckReachability();
		Assert.False(s.IsHaulReachable(loose));

		RunTicks(sim, TicksToThePile + 5);

		Assert.Equal(SimState.PileCapacity - 1, s.ItemCount(pile, Material.Grog));
		Assert.True(s.IsHaulReachable(loose));
	}

	[Fact]
	public void A_full_sack_of_10_sends_the_whole_Party_home_and_leaves_with_the_Rogue()
	{
		var (sim, pile) = RogueBesideAPile(grub: 20, grog: 4);
		var s = sim.State;

		RunTicks(sim, TicksToThePile + 49);
		Assert.All(s.HeroState, state => Assert.Equal((byte)HeroState.Visiting, state));

		RunTicks(sim, 1);
		Assert.Equal((4, 6), (s.HeroSackGrog[Rogue], s.HeroSackGrub[Rogue]));
		Assert.All(s.HeroState, state => Assert.Equal((byte)HeroState.Leaving, state));

		RunTicks(sim, 200);
		Assert.All(s.HeroState, state => Assert.Equal((byte)HeroState.Gone, state));
		Assert.Equal(14, s.ItemCount(pile, Material.Grub));
		Assert.Equal((4, 6), (s.HeroSackGrog[Rogue], s.HeroSackGrub[Rogue]));
	}

	[Fact]
	public void A_Rogue_still_looting_when_the_stay_ends_goes_home_with_what_it_has()
	{
		var sim = EmptyWarren();
		var s = sim.State;
		Place(s, Rogue, 10, 10);
		RunTicks(sim, HeroRules.StayTicks - 15);
		// A Pile appears under the Rogue, with time for two units before the Party's stay is over.
		Pile(sim, 10, 10, grub: 20);

		RunTicks(sim, 40);

		Assert.Equal((byte)HeroState.Leaving, s.HeroState[Rogue]);
		Assert.Equal(2, s.HeroSackGrub[Rogue]);
		Assert.Equal(18, s.ItemCount(s.TileIndex(10, 10, 0), Material.Grub));
		Assert.NotEqual(s.TileIndex(10, 10, 0), s.HeroTile[Rogue]);
	}

	[Fact]
	public void When_its_Pile_runs_dry_the_Rogue_goes_on_to_the_next_richest_and_leaves_when_none_is_left()
	{
		var (sim, first) = RogueBesideAPile(grog: 3);
		var s = sim.State;
		var second = s.TileIndex(16, 10, 0);
		var third = s.TileIndex(12, 14, 0);
		Pile(sim, 16, 10, grub: 2);
		Pile(sim, 12, 14, grub: 1);

		// Three units at 5 ticks each, four tiles to the second, two units, then on to the third for the last.
		RunTicks(sim, TicksToThePile + 15);
		Assert.Equal(0, s.ItemCount(first, Material.Grog));
		RunTicks(sim, 12);
		Assert.Equal(second, s.HeroTile[Rogue]);
		RunTicks(sim, 100);

		Assert.Equal(0, s.ItemCount(third, Material.Grub));
		Assert.Equal((3, 3), (s.HeroSackGrog[Rogue], s.HeroSackGrub[Rogue]));
		Assert.Equal((byte)HeroState.Gone, s.HeroState[Rogue]);
		// Only a full sack takes the others with it.
		Assert.Equal((byte)HeroState.Visiting, s.HeroState[Knight]);
		Assert.Equal((byte)HeroState.Visiting, s.HeroState[Cleric]);
	}

	[Fact]
	public void A_Rogue_whose_Pile_is_emptied_before_it_takes_anything_leaves_when_there_is_no_other()
	{
		var (sim, pile) = RogueBesideAPile(grub: 1);
		var s = sim.State;
		// One it cannot reach does not count.
		Pile(sim, 20, 20, z: 1, grub: 30);
		RunTicks(sim, TicksToThePile + 2);
		s.RemoveItems(pile, Material.Grub, 1);

		RunTicks(sim, 1);

		Assert.Equal((byte)HeroState.Leaving, s.HeroState[Rogue]);
		Assert.Equal(0, s.SackTotal(Rogue));
	}

	[Fact]
	public void A_Rogue_with_loot_leaves_when_the_Pile_it_is_walking_to_is_emptied_and_there_is_no_other()
	{
		var (sim, _) = RogueBesideAPile(grog: 2);
		var s = sim.State;
		Pile(sim, 25, 10, grub: 1);
		RunTicks(sim, TicksToThePile + 14);
		Assert.Equal(2, s.HeroSackGrog[Rogue]);
		s.RemoveItems(s.TileIndex(25, 10, 0), Material.Grub, 1);

		RunTicks(sim, 6);

		Assert.Equal((byte)HeroState.Leaving, s.HeroState[Rogue]);
	}

	// ---- a Downed Rogue ----

	[Fact]
	public void A_Downed_Rogues_sack_spills_loose_where_it_fell_and_is_Hauled_back()
	{
		var (sim, pile) = RogueBesideAPile(grub: 20, grog: 1);
		var s = sim.State;
		RunTicks(sim, TicksToThePile + 10);
		Assert.Equal(2, s.SackTotal(Rogue));
		// Knocked off the Pile, onto open floor.
		Place(s, Rogue, 5, 5);
		var floor = s.TileIndex(5, 5, 0);
		HeroSystem.Damage(s, Rogue, 100);

		RunTicks(sim, 1);
		Assert.Equal(0, s.SackTotal(Rogue));
		Assert.Equal(1, s.LooseCount(floor, Material.Grog));
		Assert.Equal(1, s.LooseCount(floor, Material.Grub));

		// The other two would thump the goblin on its way past, so they are Downed too.
		HeroSystem.Damage(s, Knight, 100);
		HeroSystem.Damage(s, Cleric, 100);
		(s.GoblinCount, s.GoblinX[0], s.GoblinY[0], s.GoblinZ[0]) = (1, 4, 4, 0);
		(s.GoblinGrub[0], s.GoblinGrog[0], s.GoblinSleep[0]) = (100, 100, 100);
		sim.RecheckReachability();
		RunTicks(sim, 200);

		Assert.Equal(1, s.ItemCount(pile, Material.Grog));
		Assert.Equal(20, s.ItemCount(pile, Material.Grub));
		Assert.Equal(0, s.LooseTotal(floor));
	}

	[Fact]
	public void A_Rogue_Downed_on_a_Pile_spills_beside_it_so_the_loot_is_loose()
	{
		var (sim, pile) = RogueBesideAPile(grub: 20, grog: SimState.PileCapacity);
		var s = sim.State;
		(s.GoblinCount, s.GoblinX[0], s.GoblinY[0], s.GoblinZ[0]) = (1, 30, 30, 0);
		(s.GoblinGrub[0], s.GoblinGrog[0], s.GoblinSleep[0]) = (100, 100, 100);
		sim.RecheckReachability();
		RunTicks(sim, TicksToThePile + 5);
		Assert.Equal(1, s.HeroSackGrog[Rogue]);
		HeroSystem.Damage(s, Rogue, 100);
		var stored = s.ItemCount(pile, Material.Grog);

		RunTicks(sim, 1);

		var loose = Enumerable.Range(0, s.Piles.Length).Single(t => s.LooseCount(t, Material.Grog) > 0);
		var distance = Math.Abs(loose % s.Width - pile % s.Width) + Math.Abs(loose / s.Width - pile / s.Width);
		Assert.Equal(1, distance);
		Assert.Equal(stored, s.ItemCount(pile, Material.Grog));
		Assert.True(s.IsHaulReachable(loose));
		Assert.Equal(0, s.SackTotal(Rogue));
	}

	// One free side of the four, each in turn, so that no order of looking at the neighbours can pass by luck.
	[Theory]
	[InlineData(11, 10)]
	[InlineData(13, 10)]
	[InlineData(12, 9)]
	[InlineData(12, 11)]
	public void A_Rogue_Downed_on_a_Pile_spills_past_armed_Spikes(int freeX, int freeY)
	{
		var (sim, _) = RogueBesideAPile();
		var s = sim.State;
		foreach (var (x, y) in new[] { (11, 10), (13, 10), (12, 9), (12, 11) })
			if ((x, y) != (freeX, freeY))
				s.Spikes[s.TileIndex(x, y, 0)] = (byte)SpikeState.Armed;
		Place(s, Rogue, 12, 10);
		s.HeroSackGrub[Rogue] = 1;
		HeroSystem.Damage(s, Rogue, 100);

		RunTicks(sim, 1);

		Assert.Equal(1, s.LooseCount(s.TileIndex(freeX, freeY, 0), Material.Grub));
	}

	// ---- saves and replay ----

	static Simulation MidLoot()
	{
		var sim = Simulation.NewWorld(seed: 7);
		sim.Apply(new PaintPile(0, 16, 16, 17, 16));
		RunTicks(sim, 200);
		sim.State.AddItems(sim.State.TileIndex(16, 16, 0), Material.Grub, 20);
		sim.RecheckReachability();
		Summoned(sim);
		while (sim.State.SackTotal(Rogue) < 3)
			RunTicks(sim, 1);
		RunTicks(sim, 2);
		return sim;
	}

	[Fact]
	public void A_save_taken_mid_loot_holds_the_sack_and_carries_on_exactly()
	{
		var sim = MidLoot();
		Assert.True(sim.State.HeroLootTicks[Rogue] > 1);

		var restored = SimJson.Deserialize(SimJson.Serialize(sim));

		Assert.Equal(SimJson.Serialize(sim), SimJson.Serialize(restored));
		Assert.Equal(3, restored.State.SackTotal(Rogue));
		foreach (var run in new[] { sim, restored })
		{
			RunTicks(run, 12);
			HeroSystem.Damage(run.State, Rogue, 100);
			// Saved with the Rogue down and the sack not yet spilled, too.
			Assert.Equal(SimJson.Serialize(run), SimJson.Serialize(SimJson.Deserialize(SimJson.Serialize(run))));
			RunTicks(run, 400);
		}
		Assert.Equal(SimJson.Serialize(sim), SimJson.Serialize(restored));
	}

	[Fact]
	public void The_same_Commands_at_the_same_ticks_replay_a_looting_exactly()
	{
		string Run()
		{
			var sim = Simulation.NewWorld(seed: 7);
			(long Tick, Command Command)[] log =
			[
				(0, new PaintPile(0, 16, 16, 18, 16)),
				(1200, new SummonHeroes()),
			];
			var next = 0;
			var fullest = 0;
			while (sim.State.Tick < 3000)
			{
				while (next < log.Length && log[next].Tick == sim.State.Tick)
					sim.Apply(log[next++].Command);
				RunTicks(sim, 1);
				if (sim.State.HeroCount > 0)
					fullest = Math.Max(fullest, sim.State.SackTotal(Rogue));
			}
			Assert.True(fullest > 0, "The Rogue took nothing.");
			return SimJson.Serialize(sim);
		}

		Assert.Equal(Run(), Run());
	}

	// Sacks and loot ticks as base64 bytes, one per Hero.
	[Theory]
	[InlineData("HeroSackGrog", "null")]
	[InlineData("HeroSackGrub", "\"AAA=\"")]
	[InlineData("HeroLootTicks", "\"AAA=\"")]
	[InlineData("HeroSackGrub", "\"AAsA\"")] // 11 in the Rogue's sack
	[InlineData("HeroSackGrub", "\"AQAA\"")] // the Knight has a sack
	[InlineData("HeroSackGrog", "\"AAAB\"")] // the Cleric has a sack
	[InlineData("HeroLootTicks", "\"AQAA\"")] // the Knight is looting
	[InlineData("HeroLootTicks", "\"AAYA\"")] // past the ticks a unit takes
	public void A_save_with_an_impossible_sack_is_rejected(string property, string value)
	{
		var sim = MidLoot();
		var node = JsonNode.Parse(SimJson.Serialize(sim))!;
		node[property] = JsonNode.Parse(value);

		Assert.Throws<JsonException>(() => SimJson.Deserialize(node.ToJsonString()));
	}

	[Theory]
	[InlineData(HeroState.Downed)]
	[InlineData(HeroState.Leaving)]
	[InlineData(HeroState.Gone)]
	public void A_save_with_a_Rogue_looting_while_it_is_not_visiting_is_rejected(HeroState state)
	{
		var sim = MidLoot();
		var s = sim.State;
		s.HeroState[Rogue] = (byte)state;
		if (state == HeroState.Downed)
			s.HeroHealth[Rogue] = 0;
		if (state == HeroState.Gone)
			s.HeroTile[Rogue] = s.HeroTile[Knight] = s.TileIndex(s.PartyEdge == MapEdge.East ? 31 : 0, s.PartyEdge == MapEdge.South ? 31 : 0, 0);

		Assert.Throws<JsonException>(() => SimJson.Deserialize(SimJson.Serialize(sim)));
	}

	[Theory]
	[InlineData(6, 5)] // past 10 between them
	[InlineData(0, 10)] // full, so it should have set off home
	public void A_save_with_more_in_the_sack_than_a_visiting_Rogue_can_hold_is_rejected(byte grog, byte grub)
	{
		var sim = MidLoot();
		(sim.State.HeroSackGrog[Rogue], sim.State.HeroSackGrub[Rogue]) = (grog, grub);

		Assert.Throws<JsonException>(() => SimJson.Deserialize(SimJson.Serialize(sim)));
	}
}
