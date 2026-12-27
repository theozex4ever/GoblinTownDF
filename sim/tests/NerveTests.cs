using System.Text.Json;
using System.Text.Json.Nodes;
using Goblins.Sim;
using Xunit;
using static Goblins.Sim.Tests.SimTestHelpers;

namespace Goblins.Sim.Tests;

/// <summary>
/// P5's Nerve: the three drains, the Cleric steadying those near it, and the Hero that flees at 0. Most tests stand each fighter in
/// a cell of its own on z1, walled off by Solid rock, so that distances hold still: nobody there can walk to anybody.
/// </summary>
public partial class NerveTests
{
	const int Knight = 0, Rogue = 1, Cleric = 2;

	/// <summary>A summoned warren with no goblins and nothing lying about. The Heroes stay on their edge until a test moves them.</summary>
	static Simulation Summoned(int seed = 1)
	{
		var sim = Simulation.NewWorld(seed);
		sim.State.GoblinCount = 0;
		Array.Clear(sim.State.TileItems);
		sim.RecheckReachability();
		sim.Apply(new SummonHeroes());
		return sim;
	}

	static int Cell(Simulation sim, int x, int y, int z = 1)
	{
		var tile = sim.State.TileIndex(x, y, z);
		sim.State.TileKinds[tile] = (byte)TileKind.Floor;
		sim.RecheckReachability();
		return tile;
	}

	static void Stand(Simulation sim, int hero, int x, int y, int z = 1) => sim.State.HeroTile[hero] = Cell(sim, x, y, z);

	// Each new goblin takes the next index, fed, watered and rested.
	static int Goblin(Simulation sim, int x, int y, int z = 1)
	{
		var s = sim.State;
		var g = s.GoblinCount++;
		Cell(sim, x, y, z);
		(s.GoblinX[g], s.GoblinY[g], s.GoblinZ[g]) = (x, y, z);
		(s.GoblinGrub[g], s.GoblinGrog[g], s.GoblinSleep[g]) = (100, 100, 100);
		sim.RecheckReachability();
		return g;
	}

	static int[] Nerve(SimState s) => s.HeroNerve.Select(n => (int)n).ToArray();

	static HeroState StateOf(SimState s, int hero) => (HeroState)s.HeroState[hero];

	[Fact]
	public void Every_Hero_starts_with_100_Nerve()
	{
		Assert.Empty(Simulation.NewWorld(seed: 1).State.HeroNerve);
		Assert.Equal([100, 100, 100], Nerve(Summoned().State));
	}

	// ---- an ally Downed ----

	// The three Heroes far from one another.
	static Simulation Apart()
	{
		var sim = Summoned();
		Stand(sim, Knight, 4, 4);
		Stand(sim, Rogue, 24, 24);
		Stand(sim, Cleric, 28, 4);
		return sim;
	}

	[Fact]
	public void An_ally_Downed_breaks_a_Hero_with_no_Cleric_near_and_costs_the_Cleric_half()
	{
		var s = Apart().State;

		HeroSystem.Damage(s, Knight, 100);

		// The Cleric is within 5 tiles of a standing Cleric: itself.
		Assert.Equal([100, 0, 50], Nerve(s));
	}

	[Fact]
	public void With_the_Cleric_down_the_others_take_the_whole_drain()
	{
		var s = Apart().State;

		HeroSystem.Damage(s, Cleric, 100);

		Assert.Equal([0, 0, 100], Nerve(s));
	}

	[Theory]
	[InlineData(5, 50)]
	[InlineData(6, 100)]
	public void A_standing_Cleric_within_5_tiles_halves_the_drain(int away, int drain)
	{
		var sim = Apart();
		var s = sim.State;
		// Two along one axis and the rest along the other: the distance counts both.
		Stand(sim, Rogue, 28 - 2, 4 + away - 2);

		HeroSystem.Damage(s, Knight, 100);

		Assert.Equal(100 - drain, s.HeroNerve[Rogue]);
	}

	[Fact]
	public void A_Cleric_on_another_level_steadies_nobody()
	{
		var sim = Apart();
		var s = sim.State;
		Stand(sim, Rogue, 28, 4, z: 2);

		HeroSystem.Damage(s, Knight, 100);

		Assert.Equal(0, s.HeroNerve[Rogue]);
	}

	[Fact]
	public void Only_the_blow_that_Downs_an_ally_drains_and_only_Heroes_still_up()
	{
		var s = Apart().State;
		HeroSystem.Damage(s, Knight, 29);
		Assert.Equal([100, 100, 100], Nerve(s));

		HeroSystem.Damage(s, Knight, 1);
		HeroSystem.Damage(s, Knight, 1);
		Assert.Equal([100, 0, 50], Nerve(s));

		HeroSystem.Damage(s, Rogue, 100);
		// The Knight, lying there, has no Nerve left to lose.
		Assert.Equal([100, 0, 0], Nerve(s));
	}

	// ---- a Spike ----

	/// <summary>The Hero walks east from (6, 10) along a corridor on z0 towards its edge, with an armed Spike one tile on.</summary>
	static Simulation BeforeASpike(int hero)
	{
		var sim = Summoned();
		var s = sim.State;
		s.PartyEdge = MapEdge.East;
		s.HeroTile[hero] = s.TileIndex(6, 10, 0);
		s.HeroState[hero] = (byte)HeroState.Leaving;
		s.Spikes[s.TileIndex(7, 10, 0)] = (byte)SpikeState.Armed;
		for (var h = 0; h < s.HeroCount; h++)
			if (h != hero)
				Stand(sim, h, 4 + h * 8, 28);
		sim.RecheckReachability();
		return sim;
	}

	[Theory]
	[InlineData(Knight, 30)]
	[InlineData(Rogue, 30)]
	[InlineData(Cleric, 15)] // It steadies itself.
	public void Stepping_on_a_Spike_drains_30_from_that_Hero_alone(int hero, int drain)
	{
		var sim = BeforeASpike(hero);

		RunTicks(sim, GoblinTasks.WalkTicksPerTile);

		var expected = new[] { 100, 100, 100 };
		expected[hero] -= drain;
		Assert.Equal(expected, Nerve(sim.State));
	}

	[Fact]
	public void The_Cleric_close_by_halves_a_Spikes_drain()
	{
		var sim = BeforeASpike(Knight);
		var s = sim.State;
		// Walled off on z0, so it stays 4 tiles from the Spike.
		for (var (x, y) = (6, 6); x <= 8; x++)
			s.TileKinds[s.TileIndex(x, y + 1, 0)] = s.TileKinds[s.TileIndex(x, y - 1, 0)] = (byte)TileKind.Solid;
		s.TileKinds[s.TileIndex(6, 6, 0)] = s.TileKinds[s.TileIndex(8, 6, 0)] = (byte)TileKind.Solid;
		s.HeroTile[Cleric] = s.TileIndex(7, 6, 0);
		sim.RecheckReachability();

		RunTicks(sim, GoblinTasks.WalkTicksPerTile);

		Assert.Equal(85, s.HeroNerve[Knight]);
	}

	[Fact]
	public void A_Spike_that_Downs_a_Hero_drains_the_others_as_any_fall_does()
	{
		var sim = BeforeASpike(Knight);
		var s = sim.State;
		HeroSystem.Damage(s, Knight, HealthRules.KnightHealth - SpikeRules.Damage);

		RunTicks(sim, GoblinTasks.WalkTicksPerTile);

		Assert.Equal(HeroState.Downed, StateOf(s, Knight));
		Assert.Equal([100, 0, 50], Nerve(s));
	}

	// ---- outnumbered ----

	// The Knight alone in its cell at (10, 10), the others far off.
	static Simulation KnightAlone()
	{
		var sim = Summoned();
		Stand(sim, Knight, 10, 10);
		Stand(sim, Rogue, 4, 28);
		Stand(sim, Cleric, 28, 28);
		return sim;
	}

	[Fact]
	public void Being_outnumbered_within_3_tiles_drains_1_every_2_ticks()
	{
		var sim = KnightAlone();
		Goblin(sim, 13, 10);
		Goblin(sim, 11, 12);

		RunTicks(sim, 1);
		Assert.Equal(100, sim.State.HeroNerve[Knight]);
		RunTicks(sim, 1);
		Assert.Equal(99, sim.State.HeroNerve[Knight]);
		RunTicks(sim, 18);
		Assert.Equal([90, 100, 100], Nerve(sim.State));
	}

	[Theory]
	[InlineData(12, 12, 1)] // four tiles
	[InlineData(14, 10, 1)]
	[InlineData(11, 11, 2)] // another level
	public void A_goblin_further_off_or_on_another_level_does_not_outnumber(int x, int y, int z)
	{
		var sim = KnightAlone();
		Goblin(sim, 10, 12);
		Goblin(sim, x, y, z);

		RunTicks(sim, 20);

		Assert.Equal(100, sim.State.HeroNerve[Knight]);
	}

	[Fact]
	public void The_dead_outnumber_nobody()
	{
		var sim = KnightAlone();
		Goblin(sim, 13, 10);
		var other = Goblin(sim, 10, 13);
		sim.DamageGoblin(other, HealthRules.GruntHealth, DeathCause.HeroHit);

		RunTicks(sim, 20);

		Assert.Equal(100, sim.State.HeroNerve[Knight]);
	}

	[Fact]
	public void As_many_Heroes_as_goblins_are_not_outnumbered()
	{
		var sim = KnightAlone();
		Stand(sim, Rogue, 10, 8);
		Goblin(sim, 13, 10);
		Goblin(sim, 10, 13);

		RunTicks(sim, 20);
		Assert.Equal(100, sim.State.HeroNerve[Knight]);

		// A Downed Rogue is no company at all.
		HeroSystem.Damage(sim.State, Rogue, 100);
		sim.State.HeroNerve[Knight] = NerveRules.Max;
		var after = sim.State.HeroNerve[Knight];
		RunTicks(sim, 20);
		Assert.Equal(after - 10, sim.State.HeroNerve[Knight]);
	}

	[Theory]
	[InlineData(5, 95)] // halved by halving the rate: 1 every 4 ticks, never 1/2
	[InlineData(6, 90)]
	public void Near_the_Cleric_being_outnumbered_drains_1_every_4_ticks(int away, int left)
	{
		var sim = KnightAlone();
		// Past 3 tiles, so it is no help against the numbers.
		Stand(sim, Cleric, 10, 10 - away);
		Goblin(sim, 13, 10);
		Goblin(sim, 10, 13);

		RunTicks(sim, 20);

		Assert.Equal(left, sim.State.HeroNerve[Knight]);
	}

	// ---- fleeing ----

	[Fact]
	public void At_0_Nerve_a_Hero_flees_to_the_Partys_edge_alone_and_is_gone()
	{
		var sim = Summoned();
		var s = sim.State;
		s.PartyEdge = MapEdge.West;
		for (var h = 0; h < 3; h++)
			s.HeroTile[h] = s.TileIndex(10, 10 + h * 8, 0);
		for (var x = 9; x <= 13; x += 2)
			Goblin(sim, x, 10, 0);
		s.HeroNerve[Knight] = 1;

		RunTicks(sim, 2);

		Assert.Equal(0, s.HeroNerve[Knight]);
		Assert.True(HeroSystem.IsRouted(s, Knight));
		Assert.Equal(HeroState.Leaving, StateOf(s, Knight));
		Assert.Equal(HeroState.Visiting, StateOf(s, Rogue));
		Assert.Equal(HeroState.Visiting, StateOf(s, Cleric));

		RunTicks(sim, 60);

		Assert.Equal(HeroState.Gone, StateOf(s, Knight));
		Assert.False(HeroSystem.IsRouted(s, Knight));
		Assert.Equal(0, s.HeroTile[Knight] % s.Width);
		Assert.Equal(HeroState.Visiting, StateOf(s, Rogue));
		Assert.Equal(HeroState.Visiting, StateOf(s, Cleric));
	}

	[Fact]
	public void A_fleeing_Rogue_takes_its_sack_and_stops_filling_it()
	{
		var sim = Summoned();
		var s = sim.State;
		s.PartyEdge = MapEdge.North;
		var pile = s.TileIndex(12, 10, 0);
		s.Piles[pile] = 1;
		s.AddItems(pile, Material.Grub, 20);
		sim.RecheckReachability();
		s.HeroTile[Rogue] = pile;
		Stand(sim, Knight, 4, 28);
		Stand(sim, Cleric, 28, 28);
		RunTicks(sim, 14);
		var sack = s.SackTotal(Rogue);
		Assert.True(sack > 0);

		s.Spikes[s.TileIndex(12, 9, 0)] = (byte)SpikeState.Armed;
		s.HeroNerve[Rogue] = 30;
		// Sent home and onto the Spike, which takes the last of its Nerve.
		s.HeroState[Rogue] = (byte)HeroState.Leaving;
		s.HeroLootTicks[Rogue] = 0;
		RunTicks(sim, 100);

		Assert.Equal(0, s.HeroNerve[Rogue]);
		Assert.Equal(HeroState.Gone, StateOf(s, Rogue));
		Assert.Equal(sack, s.SackTotal(Rogue));
		Assert.Equal(20 - sack, s.ItemCount(pile, Material.Grub));
		Assert.Equal(HeroState.Visiting, StateOf(s, Knight));
	}

	[Fact]
	public void A_Rogue_that_breaks_at_its_Pile_leaves_off_looting_at_once()
	{
		var sim = Summoned();
		var s = sim.State;
		s.PartyEdge = MapEdge.North;
		var pile = s.TileIndex(12, 10, 0);
		s.Piles[pile] = 1;
		s.AddItems(pile, Material.Grub, 20);
		sim.RecheckReachability();
		s.HeroTile[Rogue] = pile;
		Stand(sim, Knight, 4, 28);
		Stand(sim, Cleric, 28, 28);
		RunTicks(sim, 4);
		Assert.True(s.HeroLootTicks[Rogue] > 0);
		s.HeroNerve[Rogue] = 30;

		HeroSystem.Damage(s, Knight, 100);

		Assert.Equal(0, s.HeroNerve[Rogue]);
		Assert.Equal(HeroState.Leaving, StateOf(s, Rogue));
		Assert.Equal(0, s.HeroLootTicks[Rogue]);
	}

	[Fact]
	public void A_fleeing_Cleric_steadies_nobody_not_even_itself()
	{
		var sim = Apart();
		var s = sim.State;
		Stand(sim, Rogue, 28, 6);
		s.HeroNerve[Cleric] = 0;
		s.HeroState[Cleric] = (byte)HeroState.Leaving;

		HeroSystem.Damage(s, Knight, 100);

		Assert.Equal(0, s.HeroNerve[Rogue]);
		Assert.Equal(0, s.HeroNerve[Cleric]);
	}

	[Fact]
	public void A_Cleric_going_home_with_its_nerve_intact_still_steadies()
	{
		var sim = Apart();
		var s = sim.State;
		Stand(sim, Rogue, 28, 6);
		s.HeroState[Cleric] = (byte)HeroState.Leaving;

		HeroSystem.Damage(s, Knight, 100);

		Assert.Equal(50, s.HeroNerve[Rogue]);
	}

	[Theory]
	[InlineData(40, 20)]
	[InlineData(30, 15)]
	[InlineData(25, 13)]
	[InlineData(1, 1)]
	[InlineData(0, 0)]
	public void A_halved_drain_rounds_up(int drain, int halved) => Assert.Equal(halved, NerveRules.Halved(drain));

	// ---- the Cleric heals ----

	// Knight at (10, 10), the Cleric two tiles off and the Rogue two tiles from the Cleric, each in its own cell.
	static Simulation Infirmary()
	{
		var sim = Summoned();
		Stand(sim, Knight, 10, 10);
		Stand(sim, Cleric, 12, 10);
		Stand(sim, Rogue, 12, 8);
		return sim;
	}

	static int[] Health(SimState s) => s.HeroHealth.Select(h => (int)h).ToArray();

	[Fact]
	public void Every_20_ticks_the_Cleric_heals_3_Health()
	{
		var sim = Infirmary();
		var s = sim.State;
		HeroSystem.Damage(s, Knight, 10);

		RunTicks(sim, 19);
		Assert.Equal(20, s.HeroHealth[Knight]);
		RunTicks(sim, 1);
		Assert.Equal(23, s.HeroHealth[Knight]);
		RunTicks(sim, 19);
		Assert.Equal(23, s.HeroHealth[Knight]);
		RunTicks(sim, 1);
		Assert.Equal(26, s.HeroHealth[Knight]);
	}

	[Fact]
	public void A_beat_with_nobody_hurt_is_not_saved_up()
	{
		var sim = Infirmary();
		var s = sim.State;
		RunTicks(sim, 25);
		HeroSystem.Damage(s, Knight, 10);

		RunTicks(sim, 14);
		Assert.Equal(20, s.HeroHealth[Knight]);
		RunTicks(sim, 1);
		Assert.Equal(23, s.HeroHealth[Knight]);
	}

	[Fact]
	public void Only_the_most_hurt_Hero_is_healed()
	{
		var sim = Infirmary();
		var s = sim.State;
		HeroSystem.Damage(s, Knight, 5);
		HeroSystem.Damage(s, Rogue, 7);

		RunTicks(sim, 20);

		Assert.Equal([25, 11, 20], Health(s));
	}

	[Fact]
	public void A_tie_goes_to_the_lowest_index()
	{
		var sim = Infirmary();
		var s = sim.State;
		HeroSystem.Damage(s, Rogue, 5);
		HeroSystem.Damage(s, Knight, 5);

		RunTicks(sim, 20);

		Assert.Equal([28, 10, 20], Health(s));
	}

	[Theory]
	[InlineData(12, 13, 1)] // 3 tiles: in reach
	[InlineData(12, 14, 1)] // 4 tiles
	[InlineData(12, 11, 2)] // another level
	public void A_Hero_past_3_tiles_is_passed_over_for_a_less_hurt_one(int x, int y, int z)
	{
		var sim = Infirmary();
		var s = sim.State;
		Stand(sim, Rogue, x, y, z);
		HeroSystem.Damage(s, Knight, 3);
		HeroSystem.Damage(s, Rogue, 8);
		var reached = z == 1 && y == 13;

		RunTicks(sim, 20);

		Assert.Equal(reached ? [27, 10, 20] : new[] { 30, 7, 20 }, Health(s));
	}

	[Fact]
	public void The_Cleric_heals_itself_when_it_is_the_most_hurt()
	{
		var sim = Infirmary();
		var s = sim.State;
		HeroSystem.Damage(s, Cleric, 5);

		RunTicks(sim, 20);

		Assert.Equal(18, s.HeroHealth[Cleric]);
	}

	[Fact]
	public void Healing_stops_at_the_classs_maximum()
	{
		var sim = Infirmary();
		var s = sim.State;
		HeroSystem.Damage(s, Rogue, 1);

		RunTicks(sim, 40);

		Assert.Equal(15, s.HeroHealth[Rogue]);
	}

	[Fact]
	public void The_Downed_and_the_Gone_are_not_healed()
	{
		var sim = Infirmary();
		var s = sim.State;
		HeroSystem.Damage(s, Knight, 100);
		HeroSystem.Damage(s, Rogue, 5);
		s.HeroState[Rogue] = (byte)HeroState.Gone;

		RunTicks(sim, 40);

		Assert.Equal([0, 10, 20], Health(s));
	}

	[Theory]
	[InlineData(HeroState.Downed)]
	[InlineData(HeroState.Leaving)] // fled
	public void A_Cleric_that_is_not_standing_heals_nobody(HeroState state)
	{
		var sim = Infirmary();
		var s = sim.State;
		HeroSystem.Damage(s, Knight, 10);
		if (state == HeroState.Downed)
			HeroSystem.Damage(s, Cleric, 100);
		else
		{
			s.HeroNerve[Cleric] = 0;
			s.HeroState[Cleric] = (byte)state;
		}

		RunTicks(sim, 40);

		Assert.Equal(20, s.HeroHealth[Knight]);
	}

	[Fact]
	public void A_fleeing_Hero_in_reach_is_still_healed()
	{
		var sim = Infirmary();
		var s = sim.State;
		HeroSystem.Damage(s, Knight, 10);
		s.HeroNerve[Knight] = 0;
		s.HeroState[Knight] = (byte)HeroState.Leaving;

		RunTicks(sim, 20);

		Assert.Equal(23, s.HeroHealth[Knight]);
	}

	// ---- saves and replay ----

	// Mid-heal-beat, mid-drain, with one Hero fled.
	static Simulation Fraying()
	{
		var sim = Infirmary();
		var s = sim.State;
		Goblin(sim, 10, 13);
		Goblin(sim, 13, 10);
		Goblin(sim, 7, 10);
		Goblin(sim, 9, 11);
		HeroSystem.Damage(s, Knight, 12);
		s.HeroNerve[Rogue] = 0;
		s.HeroState[Rogue] = (byte)HeroState.Leaving;
		RunTicks(sim, 27);
		return sim;
	}

	[Fact]
	public void A_save_carries_Nerve_and_the_heal_beat_and_carries_on_exactly()
	{
		var sim = Fraying();
		var s = sim.State;

		var restored = SimJson.Deserialize(SimJson.Serialize(sim));

		Assert.Equal(SimJson.Serialize(sim), SimJson.Serialize(restored));
		Assert.Equal(s.HeroNerve, restored.State.HeroNerve);
		Assert.Equal(7, restored.State.HeroHealTicks[Cleric]);
		Assert.True(restored.State.HeroNerve[Knight] < 100);
		RunTicks(sim, 400);
		RunTicks(restored, 400);
		Assert.Equal(SimJson.Serialize(sim), SimJson.Serialize(restored));
	}

	[Fact]
	public void The_same_start_and_Commands_replay_a_rout_exactly()
	{
		string Run()
		{
			var sim = Simulation.NewWorld(seed: 7);
			var s = sim.State;
			sim.Apply(new SummonHeroes());
			// The whole warren, all Brutes so that none flees, crowds the Party, whose nerve is already thin.
			for (var g = 0; g < s.GoblinCount; g++)
			{
				(s.GoblinX[g], s.GoblinY[g]) = (s.PartyEdge switch { MapEdge.East => 28, MapEdge.West => 3, _ => 13 + g },
					s.PartyEdge switch { MapEdge.North => 3, MapEdge.South => 28, _ => 13 + g });
				(s.GoblinRole[g], s.GoblinHealth[g]) = ((byte)Role.Brute, HealthRules.BruteHealth);
			}
			sim.RecheckReachability();
			Array.Fill(s.HeroNerve, (byte)5);
			(long Tick, Command Command)[] log =
			[
				(0, new Designate(DesignationKind.DigStairs, 0, 14, 14, 15, 14)),
				(60, new PaintPile(0, 10, 10, 11, 11)),
			];
			var next = 0;
			while (sim.State.Tick < 900)
			{
				while (next < log.Length && log[next].Tick == sim.State.Tick)
					sim.Apply(log[next++].Command);
				RunTicks(sim, 1);
			}
			Assert.Contains((byte)0, s.HeroNerve);
			return SimJson.Serialize(sim);
		}

		Assert.Equal(Run(), Run());
	}

	[Theory]
	[InlineData("HeroNerve", "null")]
	[InlineData("HeroNerve", "\"ZGQ=\"")] // two entries
	[InlineData("HeroNerve", "\"ZWRk\"")] // 101
	[InlineData("HeroNerve", "\"AGRk\"")] // broken, yet still visiting
	[InlineData("HeroHealTicks", "null")]
	[InlineData("HeroHealTicks", "\"AAA=\"")]
	[InlineData("HeroHealTicks", "\"AAAU\"")] // 20
	[InlineData("HeroHealTicks", "\"AQAA\"")] // a Knight counting
	public void A_save_with_impossible_Nerve_or_heal_beat_is_rejected(string property, string value)
	{
		var sim = Summoned(seed: 7);
		RunTicks(sim, 10);
		var node = JsonNode.Parse(SimJson.Serialize(sim))!;
		node[property] = JsonNode.Parse(value);

		Assert.Throws<JsonException>(() => SimJson.Deserialize(node.ToJsonString()));
	}
}
