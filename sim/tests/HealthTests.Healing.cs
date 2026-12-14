using Goblins.Sim;
using Xunit;
using static Goblins.Sim.Tests.SimTestHelpers;

namespace Goblins.Sim.Tests;

public partial class HealthTests
{
	// ---- Healing

	[Fact]
	public void A_hurt_goblin_regains_1_Health_on_every_50th_tick()
	{
		var sim = Field((10, 10));
		var s = sim.State;
		sim.DamageGoblin(0, 3, DeathCause.Spike);

		RunTicks(sim, 49);
		Assert.Equal(7, s.GoblinHealth[0]);
		RunTicks(sim, 1);
		Assert.Equal(8, s.GoblinHealth[0]);
		RunTicks(sim, 50);
		Assert.Equal(9, s.GoblinHealth[0]);
	}

	[Theory]
	[InlineData(Role.Grunt, 10)]
	[InlineData(Role.Brute, 20)]
	public void Healing_stops_at_the_most_Health_of_the_Role(Role role, int most)
	{
		var sim = Field((10, 10));
		var s = sim.State;
		s.GoblinRole[0] = (byte)role;
		s.GoblinHealth[0] = (byte)(most - 1);

		RunTicks(sim, 200);

		Assert.Equal(most, s.GoblinHealth[0]);
	}

	[Fact]
	public void The_dead_do_not_heal()
	{
		var sim = Field((10, 10));
		Kill(sim, 0);

		RunTicks(sim, 100);

		Assert.Equal(0, sim.State.GoblinHealth[0]);
	}
}
