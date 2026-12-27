using System.Text.Json;
using System.Text.Json.Nodes;
using Goblins.Sim;
using Xunit;
using static Goblins.Sim.Tests.SimTestHelpers;

namespace Goblins.Sim.Tests;

public partial class CombatTests
{
	// ---- Saves and replay

	// The starting warren mid-fight: the Party is in, at least one goblin has been hit, and a Hero is between Hits.
	static Simulation MidFight()
	{
		var sim = Simulation.NewWorld(seed: 7);
		sim.Apply(new Designate(DesignationKind.DigStairs, 0, 14, 14, 15, 14));
		sim.Apply(new SummonHeroes());
		for (var tick = 0; tick < 600 && !sim.DrainEvents().OfType<GoblinHit>().Any(); tick++)
			RunTicks(sim, 1);
		RunTicks(sim, 3);
		Assert.Contains(sim.State.HeroHitTicks, ticks => ticks > 0);
		return sim;
	}

	[Fact]
	public void A_save_taken_mid_fight_carries_on_exactly()
	{
		var sim = MidFight();

		var restored = SimJson.Deserialize(SimJson.Serialize(sim));

		Assert.Equal(SimJson.Serialize(sim), SimJson.Serialize(restored));
		Assert.Equal(sim.State.HeroHitTicks, restored.State.HeroHitTicks);
		// A save holds no events: those of the run so far, the arrival among them, are not owed to the restored sim.
		sim.DrainEvents();
		for (var tick = 0; tick < 400; tick++)
		{
			RunTicks(sim, 1);
			RunTicks(restored, 1);
			Assert.Equal(sim.DrainEvents(), restored.DrainEvents());
		}
		Assert.Equal(SimJson.Serialize(sim), SimJson.Serialize(restored));
	}

	[Fact]
	public void The_same_Commands_at_the_same_ticks_replay_a_fight_exactly()
	{
		(string Save, List<SimEvent> Events) Run()
		{
			var sim = Simulation.NewWorld(seed: 7);
			(long Tick, Command Command)[] log =
			[
				(0, new Designate(DesignationKind.DigStairs, 0, 14, 14, 15, 14)),
				(30, new PaintPile(0, 10, 10, 11, 11)),
				(100, new SummonHeroes()),
				(300, new Designate(DesignationKind.Dig, 1, 12, 12, 18, 16)),
			];
			var next = 0;
			var events = new List<SimEvent>();
			while (sim.State.Tick < 1200)
			{
				while (next < log.Length && log[next].Tick == sim.State.Tick)
					sim.Apply(log[next++].Command);
				RunTicks(sim, 1);
				events.AddRange(sim.DrainEvents());
			}
			return (SimJson.Serialize(sim), events);
		}

		var first = Run();
		var second = Run();

		Assert.Contains(first.Events, e => e is GoblinDied);
		Assert.Equal(first.Events, second.Events);
		Assert.Equal(first.Save, second.Save);
	}

	// Timers as base64 bytes: one past the wait, and too few of them.
	[Theory]
	[InlineData("\"CwAA\"")] // 11 ticks, past a wait of 10
	[InlineData("\"AAA=\"")] // two timers for three Heroes
	[InlineData("null")]
	public void A_save_with_impossible_Hit_timers_is_rejected(string value)
	{
		var sim = Simulation.NewWorld(seed: 7);
		sim.Apply(new SummonHeroes());
		var node = JsonNode.Parse(SimJson.Serialize(sim))!;
		node["HeroHitTicks"] = JsonNode.Parse(value);

		Assert.Throws<JsonException>(() => SimJson.Deserialize(node.ToJsonString()));
	}

	[Fact]
	public void A_save_of_a_Party_from_before_Hits_is_rejected()
	{
		var sim = Simulation.NewWorld(seed: 7);
		sim.Apply(new SummonHeroes());
		var node = JsonNode.Parse(SimJson.Serialize(sim))!.AsObject();
		node.Remove("HeroHitTicks");

		Assert.Throws<JsonException>(() => SimJson.Deserialize(node.ToJsonString()));
	}
}
