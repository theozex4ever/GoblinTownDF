using System.Text.Json;
using System.Text.Json.Nodes;
using Goblins.Sim;
using Xunit;

namespace Goblins.Sim.Tests;

public class SaveTests
{
	[Fact]
	public void A_save_without_a_rules_version_cannot_silently_use_the_current_rules()
	{
		var save = JsonNode.Parse(SimJson.Serialize(Simulation.NewWorld(seed: 42)))!.AsObject();
		Assert.True(save["RulesVersion"]!.GetValue<int>() > 0);
		save.Remove("RulesVersion");

		var error = Assert.Throws<JsonException>(() => SimJson.Deserialize(save.ToJsonString()));

		Assert.Contains("missing a rules version", error.Message);
	}

	[Fact]
	public void A_save_from_different_rules_reports_both_versions()
	{
		var save = JsonNode.Parse(SimJson.Serialize(Simulation.NewWorld(seed: 42)))!;
		var current = save["RulesVersion"]!.GetValue<int>();
		save["RulesVersion"] = current + 1;

		var error = Assert.Throws<JsonException>(() => SimJson.Deserialize(save.ToJsonString()));

		Assert.EndsWith($"rules version {current + 1}, expected {current}.", error.Message);
	}

	[Fact]
	public void A_save_with_a_text_rules_version_is_refused()
	{
		var save = JsonNode.Parse(SimJson.Serialize(Simulation.NewWorld(seed: 42)))!;
		save["RulesVersion"] = "unknown";

		var error = Assert.Throws<JsonException>(() => SimJson.Deserialize(save.ToJsonString()));

		Assert.Contains("rules version must be an integer", error.Message);
	}

	[Fact]
	public void A_fresh_world_round_trips_through_json()
	{
		var sim = Simulation.NewWorld(seed: 42);

		var json = SimJson.Serialize(sim);
		var restored = SimJson.Deserialize(json);

		AssertIdentical(sim, restored);
	}

	[Fact]
	public void A_world_after_commands_and_ticks_round_trips_through_json()
	{
		var sim = Simulation.NewWorld(seed: 42);
		sim.Apply(new SetSpeed(4));
		for (var frame = 0; frame < 4; frame++)
			sim.Advance(0.25);
		sim.Apply(new SetPaused(true));

		var restored = SimJson.Deserialize(SimJson.Serialize(sim));

		AssertIdentical(sim, restored);
		Assert.Equal(40, restored.State.Tick);
		Assert.Equal(4, restored.State.Speed);
		Assert.True(restored.State.Paused);
	}

	[Fact]
	public void A_restored_world_keeps_drawing_the_same_random_numbers()
	{
		var sim = Simulation.NewWorld(seed: 42);
		sim.State.Rng.NextInt(100);
		var restored = SimJson.Deserialize(SimJson.Serialize(sim));

		for (var i = 0; i < 10; i++)
			Assert.Equal(sim.State.Rng.NextInt(1000), restored.State.Rng.NextInt(1000));
	}

	[Fact]
	public void A_save_taken_between_ticks_keeps_the_same_tick_timing()
	{
		var sim = Simulation.NewWorld(seed: 42);
		sim.Advance(0.05);
		var restored = SimJson.Deserialize(SimJson.Serialize(sim));

		Assert.Equal(sim.Advance(0.05), restored.Advance(0.05));
		Assert.Equal(1, restored.State.Tick);
	}

	[Theory]
	[InlineData("Speed", "1000")]
	[InlineData("Speed", "-1")]
	[InlineData("Speed", "0")]
	[InlineData("GoblinCount", "31")]
	[InlineData("GoblinCount", "-1")]
	[InlineData("Width", "33")]
	[InlineData("Depth", "0")]
	[InlineData("TickDebt", "-5")]
	[InlineData("TickDebt", "1e9")]
	[InlineData("Rng", "null")]
	[InlineData("TileKinds", "null")]
	public void A_save_with_impossible_state_is_rejected(string property, string value)
	{
		var json = Corrupt(SimJson.Serialize(Simulation.NewWorld(seed: 42)), property, value);

		Assert.Throws<JsonException>(() => SimJson.Deserialize(json));
	}

	[Fact]
	public void A_goblin_off_the_map_is_rejected()
	{
		var json = SimJson.Serialize(Simulation.NewWorld(seed: 42));
		var node = JsonNode.Parse(json)!;
		node["GoblinZ"]![0] = 3;

		Assert.Throws<JsonException>(() => SimJson.Deserialize(node.ToJsonString()));
	}

	[Fact]
	public void Each_goblins_Role_round_trips_through_json()
	{
		var restored = SimJson.Deserialize(SimJson.Serialize(Simulation.NewWorld(seed: 42)));

		Assert.Equal((byte)Role.Grunt, restored.State.GoblinRole[0]);
		Assert.Equal((byte)Role.Brute, restored.State.GoblinRole[6]);
	}

	[Fact]
	public void A_goblin_with_an_unknown_Role_is_rejected()
	{
		var sim = Simulation.NewWorld(seed: 42);
		sim.State.GoblinRole[0] = 2;

		Assert.Throws<JsonException>(() => SimJson.Deserialize(SimJson.Serialize(sim)));
	}

	[Fact]
	public void A_tile_with_an_unknown_kind_is_rejected()
	{
		var sim = Simulation.NewWorld(seed: 42);
		sim.State.TileKinds[0] = 200;

		Assert.Throws<JsonException>(() => SimJson.Deserialize(SimJson.Serialize(sim)));
	}

	[Fact]
	public void Designations_and_goblin_jobs_round_trip_through_json()
	{
		var sim = Simulation.NewWorld(seed: 42);
		sim.Apply(new Designate(DesignationKind.DigStairs, 0, 14, 10, 16, 11));
		for (var i = 0; i < 25; i++)
			sim.Advance(0.1);

		var restored = SimJson.Deserialize(SimJson.Serialize(sim));

		AssertIdentical(sim, restored);
		Assert.Equal(sim.State.Designations, restored.State.Designations);
		Assert.Equal(sim.State.DigProgress, restored.State.DigProgress);
		Assert.Equal(sim.State.GoblinJobTile, restored.State.GoblinJobTile);
		Assert.Equal(sim.State.GoblinTask, restored.State.GoblinTask);
	}

	[Theory]
	[InlineData("Designations", "null")]
	[InlineData("DigProgress", "null")]
	[InlineData("GoblinTask", "null")]
	[InlineData("GoblinJobTile", "null")]
	[InlineData("GoblinStepTicks", "null")]
	public void A_save_missing_the_dig_state_is_rejected(string property, string value)
	{
		var json = Corrupt(SimJson.Serialize(Simulation.NewWorld(seed: 42)), property, value);

		Assert.Throws<JsonException>(() => SimJson.Deserialize(json));
	}

	[Fact]
	public void A_designation_of_unknown_kind_or_on_a_tile_that_cannot_take_it_is_rejected()
	{
		var unknown = Simulation.NewWorld(seed: 42);
		unknown.State.Designations[unknown.State.TileIndex(1, 1, 0)] = 200;
		Assert.Throws<JsonException>(() => SimJson.Deserialize(SimJson.Serialize(unknown)));

		var onStairs = Simulation.NewWorld(seed: 42);
		var tile = onStairs.State.TileIndex(1, 1, 0);
		onStairs.State.TileKinds[tile] = (byte)TileKind.Stairs;
		onStairs.State.Designations[tile] = (byte)DesignationKind.DigStairs;
		Assert.Throws<JsonException>(() => SimJson.Deserialize(SimJson.Serialize(onStairs)));
	}

	[Fact]
	public void A_Dig_designation_round_trips_but_is_rejected_on_a_tile_that_is_not_Solid()
	{
		var sim = Simulation.NewWorld(seed: 42);
		var s = sim.State;
		var solid = s.TileIndex(1, 1, 1);
		s.Designations[solid] = (byte)DesignationKind.Dig;
		AssertIdentical(sim, SimJson.Deserialize(SimJson.Serialize(sim)));

		var onFloor = Simulation.NewWorld(seed: 42);
		onFloor.State.Designations[onFloor.State.TileIndex(1, 1, 0)] = (byte)DesignationKind.Dig;
		Assert.Throws<JsonException>(() => SimJson.Deserialize(SimJson.Serialize(onFloor)));
	}

	[Fact]
	public void A_goblin_digging_a_Dig_tile_from_Stairs_above_is_rejected()
	{
		var sim = DiggingAt(0, 5, 0, jobZ: 1);
		sim.State.TileKinds[sim.State.TileIndex(0, 5, 0)] = (byte)TileKind.Stairs;
		sim.State.Designations[sim.State.TileIndex(0, 5, 1)] = (byte)DesignationKind.Dig;

		Assert.Throws<JsonException>(() => SimJson.Deserialize(SimJson.Serialize(sim)));
	}

	[Fact]
	public void A_goblin_job_that_points_nowhere_is_rejected()
	{
		var offMap = Simulation.NewWorld(seed: 42);
		offMap.State.GoblinTask[0] = (byte)GoblinTask.Digging;
		offMap.State.GoblinJobTile[0] = 999_999;
		Assert.Throws<JsonException>(() => SimJson.Deserialize(SimJson.Serialize(offMap)));

		var undesignated = Simulation.NewWorld(seed: 42);
		undesignated.State.GoblinTask[0] = (byte)GoblinTask.Walking;
		undesignated.State.GoblinJobTile[0] = undesignated.State.TileIndex(1, 1, 0);
		Assert.Throws<JsonException>(() => SimJson.Deserialize(SimJson.Serialize(undesignated)));

		var idleWithJob = Simulation.NewWorld(seed: 42);
		idleWithJob.State.GoblinJobTile[0] = idleWithJob.State.TileIndex(1, 1, 0);
		Assert.Throws<JsonException>(() => SimJson.Deserialize(SimJson.Serialize(idleWithJob)));

		var unknownTask = Simulation.NewWorld(seed: 42);
		unknownTask.State.GoblinTask[0] = 9;
		Assert.Throws<JsonException>(() => SimJson.Deserialize(SimJson.Serialize(unknownTask)));
	}

	[Fact]
	public void Dig_progress_that_overruns_the_dig_time_or_has_no_designation_is_rejected()
	{
		var overrun = Simulation.NewWorld(seed: 42);
		var tile = overrun.State.TileIndex(1, 1, 0);
		overrun.State.Designations[tile] = (byte)DesignationKind.DigStairs;
		overrun.State.DigProgress[tile] = 255;
		Assert.Throws<JsonException>(() => SimJson.Deserialize(SimJson.Serialize(overrun)));

		var orphan = Simulation.NewWorld(seed: 42);
		orphan.State.DigProgress[tile] = 3;
		Assert.Throws<JsonException>(() => SimJson.Deserialize(SimJson.Serialize(orphan)));

		var stepping = Simulation.NewWorld(seed: 42);
		stepping.State.GoblinStepTicks[0] = 200;
		Assert.Throws<JsonException>(() => SimJson.Deserialize(SimJson.Serialize(stepping)));
	}

	[Theory]
	[InlineData(16, 16, 0, 0)] // far away
	[InlineData(1, 6, 0, 0)] // diagonal
	[InlineData(0, 5, 0, 0)] // on the tile itself
	[InlineData(31, 4, 0, 0)] // next to it in the tile array, across the row edge
	[InlineData(0, 5, 0, 1)] // on Floor above a tile on z1
	public void A_goblin_digging_from_where_it_cannot_dig_is_rejected(int x, int y, int z, int jobZ)
	{
		var sim = DiggingAt(x, y, z, jobZ);

		Assert.Throws<JsonException>(() => SimJson.Deserialize(SimJson.Serialize(sim)));
	}

	[Theory]
	[InlineData(1, 5, 0, 0)]
	[InlineData(0, 4, 0, 0)]
	[InlineData(0, 6, 0, 0)]
	public void A_goblin_digging_from_beside_its_tile_loads(int x, int y, int z, int jobZ)
	{
		var sim = DiggingAt(x, y, z, jobZ);

		AssertIdentical(sim, SimJson.Deserialize(SimJson.Serialize(sim)));
	}

	[Fact]
	public void A_goblin_digging_from_Stairs_above_its_tile_loads()
	{
		var sim = DiggingAt(0, 5, 0, jobZ: 1);
		sim.State.TileKinds[sim.State.TileIndex(0, 5, 0)] = (byte)TileKind.Stairs;
		sim.RecheckReachability();

		AssertIdentical(sim, SimJson.Deserialize(SimJson.Serialize(sim)));
	}

	// Goblin 0 at (x, y, z), digging a designated (0, 5, jobZ).
	static Simulation DiggingAt(int x, int y, int z, int jobZ)
	{
		var sim = Simulation.NewWorld(seed: 42);
		var s = sim.State;
		var job = s.TileIndex(0, 5, jobZ);
		s.Designations[job] = (byte)DesignationKind.DigStairs;
		(s.GoblinX[0], s.GoblinY[0], s.GoblinZ[0]) = (x, y, z);
		s.GoblinTask[0] = (byte)GoblinTask.Digging;
		s.GoblinJobTile[0] = job;
		sim.RecheckReachability();
		return sim;
	}

	[Fact]
	public void Two_goblins_claiming_one_tile_are_rejected()
	{
		var sim = Simulation.NewWorld(seed: 42);
		var s = sim.State;
		var tile = s.TileIndex(1, 1, 0);
		s.Designations[tile] = (byte)DesignationKind.DigStairs;
		s.GoblinCount = 2;
		s.GoblinTask[0] = s.GoblinTask[1] = (byte)GoblinTask.Walking;
		s.GoblinJobTile[0] = s.GoblinJobTile[1] = tile;

		Assert.Throws<JsonException>(() => SimJson.Deserialize(SimJson.Serialize(sim)));
	}

	[Fact]
	public void Any_save_that_loads_runs_on_and_saves_again()
	{
		// Three goblins mid-job, digging and walking, with designations on z0 and z1.
		var start = Simulation.NewWorld(seed: 42);
		var s0 = start.State;
		s0.GoblinCount = 3;
		(s0.GoblinX[1], s0.GoblinY[1]) = (3, 3);
		(s0.GoblinX[2], s0.GoblinY[2]) = (30, 0);
		start.Apply(new Designate(DesignationKind.DigStairs, 0, 15, 14, 17, 14));
		start.Apply(new Designate(DesignationKind.DigStairs, 0, 0, 0, 1, 1));
		for (var i = 0; i < 30; i++)
			start.Advance(0.1);
		start.Apply(new Designate(DesignationKind.DigStairs, 1, 15, 14, 16, 14));
		for (var i = 0; i < 5; i++)
			start.Advance(0.1);
		var save = SimJson.Serialize(start);

		var tiles = s0.TileKinds.Length;
		int[] hotTiles = [s0.TileIndex(15, 14, 0), s0.TileIndex(16, 14, 0), s0.TileIndex(16, 14, 1), s0.TileIndex(16, 15, 0), s0.TileIndex(0, 0, 0), s0.TileIndex(31, 31, 2)];
		int[] numbers = [-1, 0, 1, 2, 3, 19, 20, 31, 32, 39, 40, 255, 256, tiles - 1, tiles, int.MaxValue, int.MinValue, hotTiles[0], hotTiles[2]];
		var rng = new SimRandom(7);
		var accepted = 0;
		for (var round = 0; round < 300; round++)
		{
			var mutant = SimJson.Deserialize(save);
			var s = mutant.State;
			for (var m = 1 + rng.NextInt(3); m > 0; m--)
			{
				var n = numbers[rng.NextInt(numbers.Length)];
				var g = rng.NextInt(4);
				var tile = hotTiles[rng.NextInt(hotTiles.Length)];
				switch (rng.NextInt(12))
				{
					case 0: s.GoblinCount = n; break;
					case 1: s.GoblinX[g] = n; break;
					case 2: s.GoblinY[g] = n; break;
					case 3: s.GoblinZ[g] = n; break;
					case 4: s.GoblinTask[g] = (byte)n; break;
					case 5: s.GoblinJobTile[g] = n; break;
					case 6: s.GoblinStepTicks[g] = (byte)n; break;
					case 7: s.TileKinds[tile] = (byte)rng.NextInt(5); break;
					case 8: s.Designations[tile] = (byte)rng.NextInt(3); break;
					case 9: s.DigProgress[tile] = (byte)n; break;
					case 10: s.GoblinWanderTile[g] = n; break;
					case 11: s.GoblinWanderTicks[g] = (byte)n; break;
				}
			}

			Simulation loaded;
			try
			{
				loaded = SimJson.Deserialize(SimJson.Serialize(mutant));
			}
			catch (JsonException)
			{
				continue;
			}
			accepted++;
			for (var i = 0; i < 100; i++)
				loaded.Advance(0.1);
			SimJson.Deserialize(SimJson.Serialize(loaded));
		}

		// Enough mutants must get through for the run-on half to mean anything.
		Assert.InRange(accepted, 30, 300);
	}

	static string Corrupt(string json, string property, string value)
	{
		var node = JsonNode.Parse(json)!;
		node[property] = JsonNode.Parse(value);
		return node.ToJsonString();
	}

	static void AssertIdentical(Simulation expected, Simulation actual)
	{
		var e = expected.State;
		var a = actual.State;
		Assert.Equal(e.Seed, a.Seed);
		Assert.Equal(e.Tick, a.Tick);
		Assert.Equal(e.Speed, a.Speed);
		Assert.Equal(e.Paused, a.Paused);
		Assert.Equal(e.TickDebt, a.TickDebt);
		Assert.Equal(e.Rng.State, a.Rng.State);
		Assert.Equal(e.Width, a.Width);
		Assert.Equal(e.Height, a.Height);
		Assert.Equal(e.Depth, a.Depth);
		Assert.Equal(e.TileKinds, a.TileKinds);
		Assert.Equal(e.TileMaterials, a.TileMaterials);
		Assert.Equal(e.Designations, a.Designations);
		Assert.Equal(e.DigProgress, a.DigProgress);
		Assert.Equal(e.Reachable, a.Reachable);
		Assert.Equal(e.GoblinCount, a.GoblinCount);
		Assert.Equal(e.GoblinX, a.GoblinX);
		Assert.Equal(e.GoblinY, a.GoblinY);
		Assert.Equal(e.GoblinZ, a.GoblinZ);
		Assert.Equal(e.GoblinRole, a.GoblinRole);
		Assert.Equal(e.GoblinTask, a.GoblinTask);
		Assert.Equal(e.GoblinJobTile, a.GoblinJobTile);
		Assert.Equal(e.GoblinStepTicks, a.GoblinStepTicks);
		Assert.Equal(e.GoblinWanderTile, a.GoblinWanderTile);
		Assert.Equal(e.GoblinWanderTicks, a.GoblinWanderTicks);
		Assert.Equal(SimJson.Serialize(expected), SimJson.Serialize(actual));
	}
}
