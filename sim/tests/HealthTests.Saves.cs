using System.Text.Json;
using System.Text.Json.Nodes;
using Goblins.Sim;
using Xunit;
using static Goblins.Sim.Tests.SimTestHelpers;

namespace Goblins.Sim.Tests;

public partial class HealthTests
{
	// ---- Saves and replay

	// The starting warren mid-run: everyone at work, goblins 1 and 5 dead and goblin 2 hurt.
	static Simulation WarrenWithDead(int seed)
	{
		var sim = Simulation.NewWorld(seed);
		sim.Apply(new PaintPile(0, 4, 4, 9, 7));
		sim.Apply(new PaintRoom(RoomKind.GrubPit, 0, 20, 12, 23, 13));
		sim.Apply(new Designate(DesignationKind.DigStairs, 0, 14, 10, 14, 10));
		RunTicks(sim, 40);
		sim.DamageGoblin(1, 10, DeathCause.Spike);
		sim.DamageGoblin(2, 4, DeathCause.HeroHit);
		RunTicks(sim, 40);
		sim.DamageGoblin(5, 20, DeathCause.HeroHit);
		sim.DrainEvents();
		return sim;
	}

	[Fact]
	public void A_save_with_dead_goblins_round_trips_and_runs_on_exactly()
	{
		var sim = WarrenWithDead(seed: 7);

		var restored = SimJson.Deserialize(SimJson.Serialize(sim));

		Assert.Equal(SimJson.Serialize(sim), SimJson.Serialize(restored));
		Assert.True(restored.State.IsDead(1));
		Assert.Equal(sim.State.GoblinHealth, restored.State.GoblinHealth);
		Assert.Equal(sim.State.HaulRegion, restored.State.HaulRegion);
		Assert.Equal(sim.State.Reachable, restored.State.Reachable);
		RunTicks(sim, 2000);
		RunTicks(restored, 2000);
		Assert.Equal(SimJson.Serialize(sim), SimJson.Serialize(restored));
	}

	[Fact]
	public void The_same_seed_and_the_same_damage_replay_exactly()
	{
		var first = WarrenWithDead(seed: 7);
		var second = WarrenWithDead(seed: 7);

		RunTicks(first, 2000);
		RunTicks(second, 2000);

		Assert.Equal(SimJson.Serialize(first), SimJson.Serialize(second));
	}

	static string Edit(Simulation sim, Action<JsonNode> edit)
	{
		var node = JsonNode.Parse(SimJson.Serialize(sim))!;
		edit(node);
		return node.ToJsonString();
	}

	[Theory]
	[InlineData("GoblinHealth")]
	[InlineData("GoblinDead")]
	public void A_save_from_before_Health_is_rejected(string property)
	{
		var json = Edit(Simulation.NewWorld(seed: 1), node => node.AsObject().Remove(property));

		Assert.Throws<JsonException>(() => SimJson.Deserialize(json));
	}

	[Theory]
	[InlineData(0, 11, 0)] // past a Grunt's 10
	[InlineData(5, 21, 0)] // past a Brute's 20
	[InlineData(0, 0, 0)] // Downed but not dead
	[InlineData(0, 5, 1)] // dead with Health left
	[InlineData(0, 0, 2)] // no such flag
	public void Health_that_no_sim_could_have_written_is_rejected(int goblin, int health, int dead)
	{
		var sim = Simulation.NewWorld(seed: 1);
		sim.State.GoblinHealth[goblin] = (byte)health;
		sim.State.GoblinDead[goblin] = (byte)dead;

		Assert.Throws<JsonException>(() => SimJson.Deserialize(SimJson.Serialize(sim)));
	}

	// Each is a way for a dead goblin still to be doing something.
	public static TheoryData<string, Action<SimState>> BusyDead => new()
	{
		{ "a Task", s => s.GoblinTask[0] = (byte)GoblinTask.Shirking },
		{ "a claim", s => s.GoblinJobTile[0] = 0 },
		{ "a carried unit", s => s.GoblinCarry[0] = (byte)Material.Dirt },
		{ "a wander", s => s.GoblinWanderTile[0] = 0 },
		{ "a pause", s => s.GoblinWanderTicks[0] = 1 },
		{ "step ticks", s => s.GoblinStepTicks[0] = 1 },
		{ "work ticks", s => s.GoblinWorkTicks[0] = 1 },
		{ "a fight partner", s => s.GoblinFightPartner[0] = 1 },
		{ "a fight clock", s => s.GoblinFightTicks[0] = 1 },
		{ "a theft destination", s => s.GoblinTheftDestination[0] = 0 },
		{ "a theft supply", s => s.GoblinTheftSupply[0] = (byte)Material.Grub },
	};

	[Theory]
	[MemberData(nameof(BusyDead))]
	public void A_dead_goblin_that_still_has_something_on_is_rejected(string what, Action<SimState> give)
	{
		var sim = Field((10, 10), (20, 10));
		Kill(sim, 0);
		give(sim.State);

		Assert.Throws<JsonException>(() => SimJson.Deserialize(SimJson.Serialize(sim)));
		Assert.False(string.IsNullOrEmpty(GoblinTasks.FindViolation(sim.State)), $"A dead goblin with {what} passes the Task rules.");
	}

	[Fact]
	public void A_fight_that_names_a_dead_goblin_is_rejected()
	{
		var sim = Field((10, 10), (16, 10));
		GoblinTasks.BeginPursuit(sim.State, 0, 1, dropTile: -1);
		(sim.State.GoblinDead[1], sim.State.GoblinHealth[1]) = (1, 0);

		Assert.Throws<JsonException>(() => SimJson.Deserialize(SimJson.Serialize(sim)));
	}

	// ---- Capacity

	[Fact]
	public void The_goblin_arrays_grow_past_the_starting_capacity_and_the_warren_runs_on()
	{
		var sim = WarrenWithDead(seed: 7);
		var s = sim.State;

		s.GrowGoblins(40);
		for (var g = s.GoblinCount; g < 40; g++)
		{
			(s.GoblinX[g], s.GoblinY[g]) = (16, 16);
			(s.GoblinGrub[g], s.GoblinGrog[g], s.GoblinSleep[g]) = (100, 100, 100);
		}
		s.GoblinCount = 40;
		sim.RecheckReachability();

		Assert.Equal(40, s.GoblinCapacity);
		Assert.True(s.IsDead(1));
		Assert.Equal(HealthRules.GruntHealth, s.GoblinHealth[39]);
		RunTicks(sim, 600);
		var restored = SimJson.Deserialize(SimJson.Serialize(sim));
		Assert.Equal(40, restored.State.GoblinCapacity);
		RunTicks(sim, 600);
		RunTicks(restored, 600);
		Assert.Equal(SimJson.Serialize(sim), SimJson.Serialize(restored));
	}

	[Fact]
	public void Goblin_arrays_of_different_lengths_are_rejected()
	{
		var sim = Simulation.NewWorld(seed: 1);
		// A byte array is saved as base64.
		var json = Edit(sim, node => node["GoblinHealth"] = Convert.ToBase64String(sim.State.GoblinHealth[..29]));

		Assert.Throws<JsonException>(() => SimJson.Deserialize(json));
	}
}
