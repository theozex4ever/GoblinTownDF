using Goblins.Sim;
using Xunit;
using static Goblins.Sim.Tests.SimTestHelpers;

namespace Goblins.Sim.Tests;

public partial class CombatTests
{
	// ---- A goblin with an enemy beside it does not heal

	[Theory]
	[InlineData(0, 0, HeroState.Visiting, false)]
	[InlineData(1, 0, HeroState.Visiting, false)]
	[InlineData(0, -1, HeroState.Leaving, false)]
	[InlineData(1, 1, HeroState.Visiting, true)] // diagonal
	[InlineData(2, 0, HeroState.Visiting, true)]
	[InlineData(1, 0, HeroState.Downed, true)]
	[InlineData(1, 0, HeroState.Gone, true)]
	public void A_goblin_does_not_heal_while_a_Hero_still_up_is_in_reach(int dx, int dy, HeroState state, bool heals)
	{
		var sim = Field((10, 10));
		var s = sim.State;
		s.GoblinHealth[0] = 5;
		RunTicks(sim, HealthRules.HealTicks - 1);
		// By now it may have wandered.
		Arrive(sim, s.GoblinX[0] + dx, s.GoblinY[0] + dy, Knight);
		s.HeroState[Knight] = (byte)state;
		// Mid-wait, so no Hit lands on the healing tick.
		s.HeroHitTicks[Knight] = 5;

		RunTicks(sim, 1);

		Assert.Equal(heals ? 6 : 5, s.GoblinHealth[0]);
	}

	[Fact]
	public void Healing_starts_again_once_the_Hero_is_gone_from_its_side()
	{
		var sim = Field((10, 10));
		var s = sim.State;
		Arrive(sim, 11, 10, Knight);
		RunTicks(sim, 1);
		HeroSystem.Damage(s, Knight, 100);

		RunTicks(sim, HealthRules.HealTicks);

		Assert.Equal(7, s.GoblinHealth[0]);
	}
}
