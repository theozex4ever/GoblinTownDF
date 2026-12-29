using Xunit;
using static Goblins.Sim.Tests.SimTestHelpers;

namespace Goblins.Sim.Tests;

public class CorpseTests
{
	[Fact]
	public void A_survivor_clears_a_corpse_and_the_dead_goblin_keeps_its_index()
	{
		var sim = Simulation.NewWorld(13);
		var s = sim.State;
		s.GoblinCount = 2;
		(sim.State.GoblinX[1], sim.State.GoblinY[1]) = (s.GoblinX[0], s.GoblinY[0]);
		sim.DamageGoblin(1, s.GoblinHealth[1], DeathCause.Spike);

		var events = new List<SimEvent>();
		for (var tick = 0; tick < 40; tick++)
		{
			RunTicks(sim, 1);
			events.AddRange(sim.DrainEvents());
		}

		Assert.True(s.IsDead(1));
		Assert.Equal(2, s.GoblinCount);
		Assert.Contains(events, e => e is CorpseCleared { Worker: 0, Goblin: 1 });
	}
	[Fact]
	public void A_finished_Party_reports_casualties_and_loot_after_a_save()
	{
		var sim = Simulation.NewWorld(13);
		var s = sim.State;
		sim.Apply(new SummonHeroes());
		Assert.Null(PartyReport.Read(s));

		sim.DamageGoblin(1, s.GoblinHealth[1], DeathCause.HeroHit);
		HeroSystem.Damage(s, 0, s.HeroHealth[0]);
		HeroSystem.Damage(s, 2, s.HeroHealth[2]);
		s.HeroState[1] = (byte)HeroState.Gone;
		s.HeroNerve[1] = 0;
		s.HeroSackGrog[1] = 2;
		var restored = SimJson.Deserialize(SimJson.Serialize(sim));

		Assert.Equal(new PartyReport(1, 2, 1, 2, 0, 0), PartyReport.Read(restored.State));
	}

}
