using Goblins.Sim;
using Xunit;
using static Goblins.Sim.Tests.SimTestHelpers;

namespace Goblins.Sim.Tests;

/// <summary>P5's Health: a damage rule takes it down, a Downed goblin dies and stays dead, and a living one slowly gets it back.</summary>
public partial class HealthTests
{
	// ---- Damage

	[Fact]
	public void A_Grunt_starts_with_10_Health_and_a_Brute_with_20()
	{
		var s = Simulation.NewWorld(seed: 1).State;

		var health = Enumerable.Range(0, s.GoblinCount).Select(g => (int)s.GoblinHealth[g]);

		Assert.Equal([10, 10, 10, 10, 10, 20, 20], health);
	}

	[Fact]
	public void Damage_lowers_Health_and_reports_no_one_Downed_while_some_is_left()
	{
		var sim = Simulation.NewWorld(seed: 1);

		var downed = sim.DamageGoblin(0, 9, DeathCause.Spike);

		Assert.False(downed);
		Assert.Equal(1, sim.State.GoblinHealth[0]);
		Assert.False(sim.State.IsDead(0));
	}

	[Theory]
	[InlineData(0, 10)] // a Grunt, to exactly 0
	[InlineData(0, 25)] // past it
	[InlineData(5, 20)] // a Brute
	public void Damage_that_takes_Health_to_0_reports_the_goblin_Downed_and_it_dies(int goblin, int damage)
	{
		var sim = Simulation.NewWorld(seed: 1);

		var downed = sim.DamageGoblin(goblin, damage, DeathCause.Spike);

		Assert.True(downed);
		Assert.Equal(0, sim.State.GoblinHealth[goblin]);
		Assert.True(sim.State.IsDead(goblin));
	}

	[Fact]
	public void The_dead_cannot_be_damaged_again_and_damage_must_be_positive()
	{
		var sim = Simulation.NewWorld(seed: 1);
		sim.DamageGoblin(0, 10, DeathCause.Spike);

		Assert.Throws<InvalidOperationException>(() => sim.DamageGoblin(0, 1, DeathCause.Spike));
		Assert.Throws<ArgumentOutOfRangeException>(() => sim.DamageGoblin(1, 0, DeathCause.Spike));
		Assert.Throws<ArgumentOutOfRangeException>(() => sim.DamageGoblin(7, 1, DeathCause.Spike));
	}

	// ---- Dying

	[Fact]
	public void A_death_raises_GoblinDied_naming_the_goblin_and_its_cause()
	{
		var sim = Simulation.NewWorld(seed: 1);

		sim.DamageGoblin(2, 10, DeathCause.HeroHit);

		var died = Assert.Single(sim.DrainEvents().OfType<GoblinDied>());
		Assert.Equal(new GoblinDied(2, DeathCause.HeroHit), died);
	}
}
