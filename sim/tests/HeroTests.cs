using System.Text.Json;
using System.Text.Json.Nodes;
using Goblins.Sim;
using Xunit;
using static Goblins.Sim.Tests.SimTestHelpers;

namespace Goblins.Sim.Tests;

public partial class HeroTests
{
	const int Knight = 0, Rogue = 1, Cleric = 2;

	static Simulation Summoned(Simulation sim)
	{
		sim.Apply(new SummonHeroes());
		return sim;
	}

	// The starting warren less its two Brutes, for tests that need the Party to live through its visit.
	static Simulation NewWorldWithNoBrutes(int seed)
	{
		var sim = Simulation.NewWorld(seed);
		sim.State.GoblinCount = 5;
		sim.RecheckReachability();
		return sim;
	}

	static bool IsOnEdge(SimState s, int tile, MapEdge edge)
	{
		var x = tile % s.Width;
		var y = tile / s.Width % s.Height;
		var z = tile / (s.Width * s.Height);
		return z == 0 && edge switch
		{
			MapEdge.North => y == 0,
			MapEdge.East => x == s.Width - 1,
			MapEdge.South => y == s.Height - 1,
			_ => x == 0,
		};
	}

	[Fact]
	public void A_new_world_has_no_Heroes()
	{
		var s = Simulation.NewWorld(seed: 1).State;

		Assert.Equal(0, s.HeroCount);
		Assert.Empty(s.HeroTile);
	}

	[Fact]
	public void Summoning_brings_a_Knight_a_Rogue_and_a_Cleric_at_once_with_full_Health()
	{
		var sim = Summoned(Simulation.NewWorld(seed: 1));
		var s = sim.State;

		Assert.Equal(3, s.HeroCount);
		Assert.Equal([(byte)HeroClass.Knight, (byte)HeroClass.Rogue, (byte)HeroClass.Cleric], s.HeroClass);
		Assert.Equal([30, 15, 20], s.HeroHealth.Select(h => (int)h));
		Assert.All(s.HeroState, state => Assert.Equal((byte)HeroState.Visiting, state));
		Assert.Equal(0, s.Tick);
		// They take no goblin slot.
		Assert.Equal(7, s.GoblinCount);
	}

	[Fact]
	public void The_Party_appears_on_one_edge_of_z0_on_three_different_tiles()
	{
		var s = Summoned(Simulation.NewWorld(seed: 1)).State;

		Assert.All(s.HeroTile, tile => Assert.True(IsOnEdge(s, tile, s.PartyEdge)));
		Assert.Equal(3, s.HeroTile.Distinct().Count());
	}

	[Fact]
	public void The_entry_edge_is_picked_by_the_seeded_Rng()
	{
		var edges = Enumerable.Range(0, 40).Select(seed => Summoned(Simulation.NewWorld(seed)).State.PartyEdge).ToList();

		Assert.Equal(4, edges.Distinct().Count());
		Assert.Equal(edges, Enumerable.Range(0, 40).Select(seed => Summoned(Simulation.NewWorld(seed)).State.PartyEdge));
		var sim = Simulation.NewWorld(seed: 1);
		var before = sim.State.Rng.State;
		sim.Apply(new SummonHeroes());
		Assert.NotEqual(before, sim.State.Rng.State);
	}

	[Fact]
	public void Only_one_Party_comes_per_run()
	{
		var sim = Summoned(Simulation.NewWorld(seed: 1));
		var rng = sim.State.Rng.State;

		sim.Apply(new SummonHeroes());

		Assert.Equal(3, sim.State.HeroCount);
		Assert.Equal(rng, sim.State.Rng.State);
	}

	// ---- walking and goals ----

	/// <summary>A summoned warren with no goblins and nothing lying about, so no Hero has a goal until a test gives it one.</summary>
	static Simulation EmptyWarren(int seed = 1)
	{
		var sim = Simulation.NewWorld(seed);
		sim.State.GoblinCount = 0;
		Array.Clear(sim.State.TileItems);
		sim.RecheckReachability();
		return Summoned(sim);
	}

	static void Place(SimState s, int hero, int x, int y, int z = 0) => s.HeroTile[hero] = s.TileIndex(x, y, z);

	/// <summary>Stairs from z0 down to a single tile on z1, where goblin <paramref name="g"/> stays put: it has nowhere to wander.</summary>
	static int Pocket(Simulation sim, int g, int x, int y, bool stairs = true)
	{
		var s = sim.State;
		var tile = s.TileIndex(x, y, 1);
		s.TileKinds[tile] = (byte)(stairs ? TileKind.Stairs : TileKind.Floor);
		if (stairs)
			s.TileKinds[s.TileIndex(x, y, 0)] = (byte)TileKind.Stairs;
		(s.GoblinX[g], s.GoblinY[g], s.GoblinZ[g]) = (x, y, 1);
		s.GoblinCount = Math.Max(s.GoblinCount, g + 1);
		sim.RecheckReachability();
		return tile;
	}

	static void Pile(Simulation sim, int x, int y, int z = 0, int grub = 0, int grog = 0, int dirt = 0)
	{
		var s = sim.State;
		var tile = s.TileIndex(x, y, z);
		s.TileKinds[tile] = (byte)TileKind.Floor;
		s.Piles[tile] = 1;
		s.AddItems(tile, Material.Grub, grub);
		s.AddItems(tile, Material.Grog, grog);
		s.AddItems(tile, Material.Dirt, dirt);
		sim.RecheckReachability();
	}

	[Fact]
	public void The_Knight_walks_down_the_stairs_to_a_goblin_at_goblin_walking_speed()
	{
		var sim = EmptyWarren();
		var s = sim.State;
		var goblin = Pocket(sim, 0, 10, 10);
		Place(s, Knight, 6, 10);

		// Four tiles along z0 and one down the stairs, three ticks each.
		RunTicks(sim, 14);
		Assert.Equal(s.TileIndex(10, 10, 0), s.HeroTile[Knight]);
		RunTicks(sim, 1);
		Assert.Equal(goblin, s.HeroTile[Knight]);
		RunTicks(sim, 30);
		Assert.Equal(goblin, s.HeroTile[Knight]);
	}

	[Fact]
	public void The_Knight_goes_after_the_nearest_goblin()
	{
		var sim = EmptyWarren();
		var s = sim.State;
		Pocket(sim, 0, 25, 10);
		var near = Pocket(sim, 1, 4, 10);
		Place(s, Knight, 10, 10);

		// Six tiles along z0 and one down the stairs, three ticks each. The goblin runs once the Knight is down there.
		RunTicks(sim, 21);

		Assert.Equal(near, s.HeroTile[Knight]);
	}

	[Fact]
	public void The_Knight_passes_over_a_dead_goblin_that_is_nearer()
	{
		var sim = EmptyWarren();
		var s = sim.State;
		var living = Pocket(sim, 1, 14, 10);
		(s.GoblinX[0], s.GoblinY[0], s.GoblinZ[0]) = (4, 10, 0);
		sim.DamageGoblin(0, HealthRules.GruntHealth, DeathCause.HeroHit);
		Place(s, Knight, 6, 10);

		// Eight tiles along z0 and one down the stairs, three ticks each.
		RunTicks(sim, 27);

		Assert.Equal(living, s.HeroTile[Knight]);
	}

	[Fact]
	public void The_Knight_waits_while_no_goblin_can_be_reached_and_never_digs()
	{
		var sim = EmptyWarren();
		var s = sim.State;
		// A dug-out chamber with no stairs to it, under Solid rock.
		Pocket(sim, 0, 10, 10, stairs: false);
		Place(s, Knight, 6, 10);
		var tiles = s.TileKinds.ToArray();

		RunTicks(sim, 60);

		Assert.Equal(s.TileIndex(6, 10, 0), s.HeroTile[Knight]);
		Assert.Equal(tiles, s.TileKinds);
		Assert.All(s.DigProgress, p => Assert.Equal(0, p));
	}

	[Fact]
	public void A_Hero_walks_round_Solid_rock_one_orthogonal_step_at_a_time()
	{
		var sim = EmptyWarren();
		var s = sim.State;
		var goblin = Pocket(sim, 0, 10, 10);
		for (var y = 6; y <= 14; y++)
			s.TileKinds[s.TileIndex(8, y, 0)] = (byte)TileKind.Solid;
		sim.RecheckReachability();
		Place(s, Knight, 6, 10);

		var last = s.HeroTile[Knight];
		// Once the Knight is on its tile the goblin runs, so the walk is over.
		for (var i = 0; i < 90 && last != goblin; i++)
		{
			RunTicks(sim, 1);
			var tile = s.HeroTile[Knight];
			Assert.True(TileRules.IsWalkable(s.KindAt(tile)));
			var step = Math.Abs(tile % 32 - last % 32) + Math.Abs(tile / 32 % 32 - last / 32 % 32) + Math.Abs(tile / 1024 - last / 1024);
			Assert.True(step <= 1, $"Jumped from {last} to {tile}.");
			last = tile;
		}
		Assert.Equal(goblin, last);
	}

	[Fact]
	public void The_Rogue_walks_to_the_Pile_holding_the_most_Grub_plus_Grog()
	{
		var sim = EmptyWarren();
		var s = sim.State;
		Pile(sim, 12, 10, grub: 5, dirt: 30);
		Pile(sim, 25, 25, grub: 2, grog: 4);
		// Loose units are not in a Pile.
		s.AddItems(s.TileIndex(11, 10, 0), Material.Grub, 40);
		sim.RecheckReachability();
		Place(s, Rogue, 10, 10);

		// Thirty tiles away: it is there after ninety ticks, and has had no time to empty it.
		RunTicks(sim, 90);

		Assert.Equal(s.TileIndex(25, 25, 0), s.HeroTile[Rogue]);
	}

	[Fact]
	public void The_Rogue_passes_over_a_fuller_Pile_it_cannot_reach()
	{
		var sim = EmptyWarren();
		var s = sim.State;
		Pile(sim, 20, 20, z: 1, grub: 30, grog: 30);
		Pile(sim, 14, 10, grog: 1);
		Place(s, Rogue, 10, 10);

		// Four tiles: there on the twelfth tick, before the one Grog is in the sack.
		RunTicks(sim, 15);

		Assert.Equal(s.TileIndex(14, 10, 0), s.HeroTile[Rogue]);
	}

	[Fact]
	public void The_Rogue_waits_while_no_Pile_holds_Grub_or_Grog()
	{
		var sim = EmptyWarren();
		var s = sim.State;
		Pile(sim, 20, 20, dirt: 30);
		Place(s, Rogue, 10, 10);

		RunTicks(sim, 60);

		Assert.Equal(s.TileIndex(10, 10, 0), s.HeroTile[Rogue]);
	}

	[Fact]
	public void The_Cleric_walks_after_the_Knight_while_none_is_hurt()
	{
		var sim = EmptyWarren();
		var s = sim.State;
		Place(s, Knight, 10, 10);
		Place(s, Rogue, 20, 20);
		Place(s, Cleric, 14, 10);

		RunTicks(sim, 30);

		Assert.Equal(s.HeroTile[Knight], s.HeroTile[Cleric]);
	}

	[Fact]
	public void The_Cleric_walks_after_the_most_hurt_Hero()
	{
		var sim = EmptyWarren();
		var s = sim.State;
		Place(s, Knight, 5, 5);
		Place(s, Rogue, 20, 20);
		Place(s, Cleric, 12, 12);
		HeroSystem.Damage(s, Knight, 3);
		// Hurt enough to stay the worst off once the Cleric has started on it.
		HeroSystem.Damage(s, Rogue, 10);

		RunTicks(sim, 60);

		Assert.Equal(s.HeroTile[Rogue], s.HeroTile[Cleric]);
	}

	[Fact]
	public void The_Cleric_stays_put_while_it_is_the_most_hurt_itself()
	{
		var sim = EmptyWarren();
		var s = sim.State;
		Place(s, Knight, 5, 5);
		Place(s, Cleric, 12, 12);
		HeroSystem.Damage(s, Cleric, 4);

		RunTicks(sim, 30);

		Assert.Equal(s.TileIndex(12, 12, 0), s.HeroTile[Cleric]);
	}

	[Fact]
	public void The_Cleric_does_not_follow_a_Downed_Hero()
	{
		var sim = EmptyWarren();
		var s = sim.State;
		Place(s, Knight, 5, 5);
		Place(s, Rogue, 20, 20);
		Place(s, Cleric, 12, 12);
		HeroSystem.Damage(s, Rogue, 15);
		// The fall would break the Knight's Nerve and send it home, which is another test's business.
		(s.HeroNerve[Knight], s.HeroState[Knight]) = (NerveRules.Max, (byte)HeroState.Visiting);

		RunTicks(sim, 60);

		Assert.Equal(s.HeroTile[Knight], s.HeroTile[Cleric]);
	}

	[Fact]
	public void The_Cleric_does_not_follow_a_Routed_Hero_out_however_hurt()
	{
		var sim = EmptyWarren();
		var s = sim.State;
		Place(s, Knight, 5, 5);
		Place(s, Rogue, 20, 20);
		Place(s, Cleric, 12, 12);
		HeroSystem.Damage(s, Rogue, 10);
		(s.HeroNerve[Rogue], s.HeroState[Rogue]) = (0, (byte)HeroState.Leaving);

		Assert.Equal(Knight, HeroSystem.ClericTarget(s));
		RunTicks(sim, 60);

		Assert.Equal(s.HeroTile[Knight], s.HeroTile[Cleric]);
	}

	[Fact]
	public void The_Cleric_stays_where_it_is_when_the_Knight_is_Routed_and_nobody_is_hurt()
	{
		var sim = EmptyWarren();
		var s = sim.State;
		Place(s, Knight, 5, 5);
		Place(s, Cleric, 12, 12);
		(s.HeroNerve[Knight], s.HeroState[Knight]) = (0, (byte)HeroState.Leaving);

		RunTicks(sim, 30);

		Assert.Equal(s.TileIndex(12, 12, 0), s.HeroTile[Cleric]);
	}

	// ---- The Knight and the runners ----

	// Goblins at the given tiles of z0, the first of them running.
	static void Runner(Simulation sim, params (int X, int Y)[] at)
	{
		var s = sim.State;
		s.GoblinCount = at.Length;
		for (var g = 0; g < at.Length; g++)
			(s.GoblinX[g], s.GoblinY[g], s.GoblinZ[g]) = (at[g].X, at[g].Y, 0);
		GoblinTasks.BeginFlee(s, 0);
		sim.RecheckReachability();
	}

	[Theory]
	[InlineData(4, 1)] // a runner with a head start is left to run
	[InlineData(2, 1)] // it has taken a step of its own by the time the Knight takes his
	[InlineData(1, -1)] // one still within 2 then is not
	public void The_Knight_turns_from_a_runner_to_a_goblin_that_is_not_running(int gap, int step)
	{
		var sim = EmptyWarren();
		var s = sim.State;
		Place(s, Knight, 12, 12);
		Runner(sim, (12 - gap, 12), (22, 12));

		RunTicks(sim, GoblinTasks.WalkTicksPerTile);

		Assert.Equal(s.TileIndex(12 + step, 12, 0), s.HeroTile[Knight]);
	}

	[Fact]
	public void The_Knight_keeps_after_a_Starving_runner_which_he_can_catch()
	{
		var sim = EmptyWarren();
		var s = sim.State;
		Place(s, Knight, 12, 12);
		Runner(sim, (8, 12), (22, 12));
		s.GoblinGrub[0] = 0;

		RunTicks(sim, GoblinTasks.WalkTicksPerTile);

		Assert.Equal(s.TileIndex(11, 12, 0), s.HeroTile[Knight]);
	}

	[Fact]
	public void The_Knight_chases_a_runner_when_everyone_is_running()
	{
		var sim = EmptyWarren();
		var s = sim.State;
		Place(s, Knight, 12, 12);
		Runner(sim, (8, 12));

		RunTicks(sim, GoblinTasks.WalkTicksPerTile);

		Assert.Equal(s.TileIndex(11, 12, 0), s.HeroTile[Knight]);
	}

	// ---- Health and Downed ----

	[Fact]
	public void Damage_takes_a_Heros_Health_down_and_Downs_it_at_0()
	{
		var s = EmptyWarren().State;

		HeroSystem.Damage(s, Knight, 4);
		Assert.Equal(26, s.HeroHealth[Knight]);
		Assert.Equal((byte)HeroState.Visiting, s.HeroState[Knight]);

		HeroSystem.Damage(s, Knight, 100);
		Assert.Equal(0, s.HeroHealth[Knight]);
		Assert.Equal((byte)HeroState.Downed, s.HeroState[Knight]);

		Assert.Throws<ArgumentOutOfRangeException>(() => HeroSystem.Damage(s, Rogue, -1));
		Assert.Equal(15, s.HeroHealth[Rogue]);
	}

	[Fact]
	public void A_Downed_Hero_stays_where_it_fell_and_does_nothing_more()
	{
		var sim = EmptyWarren();
		var s = sim.State;
		Pocket(sim, 0, 20, 20);
		Place(s, Knight, 6, 10);
		RunTicks(sim, 2);
		HeroSystem.Damage(s, Knight, 30);
		var steps = s.HeroStepTicks[Knight];

		RunTicks(sim, HeroRules.StayTicks + 200);

		Assert.Equal(s.TileIndex(6, 10, 0), s.HeroTile[Knight]);
		Assert.Equal((byte)HeroState.Downed, s.HeroState[Knight]);
		Assert.Equal(steps, s.HeroStepTicks[Knight]);
	}

	// ---- leaving ----

	[Fact]
	public void After_1500_ticks_the_whole_Party_walks_back_to_its_edge_and_leaves()
	{
		var sim = Simulation.NewWorld(seed: 1);
		var s = sim.State;
		Array.Clear(s.TileItems);
		sim.State.GoblinCount = 0;
		sim.RecheckReachability();
		RunTicks(sim, 40);
		Summoned(sim);
		// Mid-map with no goal in reach, so there is a way home to walk.
		for (var h = 0; h < s.HeroCount; h++)
			Place(s, h, 16, 16);

		RunTicks(sim, HeroRules.StayTicks - 1);
		Assert.All(s.HeroState, state => Assert.Equal((byte)HeroState.Visiting, state));
		Assert.Equal(s.TileIndex(16, 16, 0), s.HeroTile[Knight]);

		RunTicks(sim, 1);
		Assert.Equal((byte)HeroState.Leaving, s.HeroState[Knight]);
		Assert.DoesNotContain((byte)HeroState.Visiting, s.HeroState);

		RunTicks(sim, 200);
		Assert.All(s.HeroState, state => Assert.Equal((byte)HeroState.Gone, state));
		Assert.All(s.HeroTile, tile => Assert.True(IsOnEdge(s, tile, s.PartyEdge)));
		Assert.Equal(3, s.HeroCount);
		// Gone for good: they do not come back, and another summons brings nobody.
		var gone = s.HeroTile.ToArray();
		sim.Apply(new SummonHeroes());
		RunTicks(sim, 60);
		Assert.Equal(gone, s.HeroTile);
		Assert.All(s.HeroState, state => Assert.Equal((byte)HeroState.Gone, state));
	}

	[Fact]
	public void A_Hero_that_cannot_reach_its_edge_waits_and_leaves_once_it_can()
	{
		var sim = EmptyWarren();
		var s = sim.State;
		s.TileKinds[s.TileIndex(10, 10, 1)] = (byte)TileKind.Floor;
		sim.RecheckReachability();
		Place(s, Knight, 10, 10, 1);

		RunTicks(sim, HeroRules.StayTicks + 200);
		Assert.Equal((byte)HeroState.Leaving, s.HeroState[Knight]);
		Assert.Equal(s.TileIndex(10, 10, 1), s.HeroTile[Knight]);

		s.TileKinds[s.TileIndex(10, 10, 1)] = (byte)TileKind.Stairs;
		s.TileKinds[s.TileIndex(10, 10, 0)] = (byte)TileKind.Stairs;
		sim.RecheckReachability();
		RunTicks(sim, 200);

		Assert.Equal((byte)HeroState.Gone, s.HeroState[Knight]);
	}

	// ---- saves and replay ----

	static Simulation MidVisit()
	{
		var sim = NewWorldWithNoBrutes(seed: 7);
		sim.Apply(new Designate(DesignationKind.DigStairs, 0, 14, 14, 15, 14));
		RunTicks(sim, 100);
		Summoned(sim);
		RunTicks(sim, 50);
		HeroSystem.Damage(sim.State, Rogue, 5);
		HeroSystem.Damage(sim.State, Cleric, 20);
		RunTicks(sim, 2);
		return sim;
	}

	[Fact]
	public void A_save_taken_mid_visit_carries_on_exactly()
	{
		var sim = MidVisit();

		var restored = SimJson.Deserialize(SimJson.Serialize(sim));

		Assert.Equal(SimJson.Serialize(sim), SimJson.Serialize(restored));
		Assert.Equal(3, restored.State.HeroCount);
		Assert.Equal(sim.State.HeroTile, restored.State.HeroTile);
		RunTicks(sim, 1600);
		RunTicks(restored, 1600);
		Assert.Equal(SimJson.Serialize(sim), SimJson.Serialize(restored));
		Assert.Equal((byte)HeroState.Gone, restored.State.HeroState[Knight]);
	}

	[Fact]
	public void The_same_Commands_at_the_same_ticks_replay_a_summoned_run_exactly()
	{
		string Run()
		{
			var sim = Simulation.NewWorld(seed: 7);
			(long Tick, Command Command)[] log =
			[
				(0, new Designate(DesignationKind.DigStairs, 0, 14, 14, 15, 14)),
				(30, new PaintPile(0, 10, 10, 11, 11)),
				(200, new SummonHeroes()),
				(900, new Designate(DesignationKind.Dig, 1, 12, 12, 18, 16)),
			];
			var next = 0;
			while (sim.State.Tick < 2200)
			{
				while (next < log.Length && log[next].Tick == sim.State.Tick)
					sim.Apply(log[next++].Command);
				RunTicks(sim, 1);
			}
			Assert.Equal(3, sim.State.HeroCount);
			return SimJson.Serialize(sim);
		}

		Assert.Equal(Run(), Run());
	}

	[Theory]
	[InlineData("HeroCount", "-1")]
	[InlineData("HeroCount", "2")]
	[InlineData("HeroTile", "null")]
	[InlineData("HeroTile", "[0,1]")]
	[InlineData("HeroTile", "[0,1,99999]")]
	[InlineData("HeroClass", "\"AAEH\"")]
	[InlineData("HeroHealth", "\"Hw8U\"")]
	[InlineData("HeroHealth", "\"AA8U\"")]
	[InlineData("HeroState", "\"AAAE\"")]
	[InlineData("HeroState", "\"AgAA\"")]
	[InlineData("HeroStepTicks", "\"AAAD\"")]
	[InlineData("PartyEdge", "4")]
	[InlineData("PartyArrivalTick", "-1")]
	[InlineData("PartyArrivalTick", "100000")]
	public void A_save_with_impossible_Heroes_is_rejected(string property, string value)
	{
		var sim = Summoned(Simulation.NewWorld(seed: 7));
		RunTicks(sim, 10);
		var node = JsonNode.Parse(SimJson.Serialize(sim))!;
		node[property] = JsonNode.Parse(value);

		Assert.Throws<JsonException>(() => SimJson.Deserialize(node.ToJsonString()));
	}

	// Classes and Health as base64 bytes. Each Health is within its class's limit, so only the line-up is wrong.
	[Theory]
	[InlineData("AAAA", "Hg8U")] // Knight, Knight, Knight
	[InlineData("AAIB", "Hg8P")] // Knight, Cleric, Rogue
	public void A_save_whose_Party_is_not_a_Knight_a_Rogue_and_a_Cleric_is_rejected(string classes, string health)
	{
		var node = JsonNode.Parse(SimJson.Serialize(Summoned(Simulation.NewWorld(seed: 7))))!;
		node["HeroClass"] = classes;
		node["HeroHealth"] = health;

		Assert.Throws<JsonException>(() => SimJson.Deserialize(node.ToJsonString()));
	}

	[Theory]
	[InlineData("PartyArrivalTick", "5")]
	[InlineData("PartyEdge", "1")]
	public void A_save_with_Party_data_but_no_Party_is_rejected(string property, string value)
	{
		var sim = Simulation.NewWorld(seed: 7);
		RunTicks(sim, 10);
		var node = JsonNode.Parse(SimJson.Serialize(sim))!;
		node[property] = JsonNode.Parse(value);

		Assert.Throws<JsonException>(() => SimJson.Deserialize(node.ToJsonString()));
	}

	[Fact]
	public void A_save_loads_before_the_Party_comes_while_it_leaves_and_after_it_has_gone()
	{
		static void Loads(Simulation sim) => Assert.Equal(SimJson.Serialize(sim), SimJson.Serialize(SimJson.Deserialize(SimJson.Serialize(sim))));
		var sim = NewWorldWithNoBrutes(seed: 7);
		RunTicks(sim, 10);
		Loads(sim);

		Summoned(sim);
		RunTicks(sim, HeroRules.StayTicks - 1);
		// Wherever the fleeing Grunts have led them, the Party sets out for home from mid-map.
		for (var h = 0; h < sim.State.HeroCount; h++)
			Place(sim.State, h, 16, 16);
		RunTicks(sim, 1);
		Assert.Contains((byte)HeroState.Leaving, sim.State.HeroState);
		Loads(sim);

		RunTicks(sim, 300);
		Assert.All(sim.State.HeroState, state => Assert.Equal((byte)HeroState.Gone, state));
		Loads(sim);
	}

	[Fact]
	public void A_save_from_before_Heroes_is_rejected()
	{
		var node = JsonNode.Parse(SimJson.Serialize(Simulation.NewWorld(seed: 1)))!.AsObject();
		node.Remove("HeroCount");

		Assert.Throws<JsonException>(() => SimJson.Deserialize(node.ToJsonString()));
	}

	[Fact]
	public void A_Hero_standing_in_Solid_rock_is_rejected()
	{
		var sim = MidVisit();
		var s = sim.State;
		s.HeroTile[Knight] = s.TileIndex(1, 1, 2);

		Assert.Throws<JsonException>(() => SimJson.Deserialize(SimJson.Serialize(sim)));
	}
}
