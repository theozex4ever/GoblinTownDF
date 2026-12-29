using Xunit;
using static Goblins.Sim.Tests.SimTestHelpers;

namespace Goblins.Sim.Tests;

public class GuardTests
{
	[Fact]
	public void A_third_post_trains_a_Brute_after_one_hundred_ticks()
	{
		var sim = Simulation.NewWorld(13);
		var s = sim.State;

		int Brutes() => Enumerable.Range(0, s.GoblinCount).Count(g => !s.IsDead(g) && (Role)s.GoblinRole[g] == Role.Brute);

		sim.Apply(new SetGuardPosts(true, 0, 14, 16, 14, 16));
		RunTicks(sim, 99);
		Assert.Equal(2, Brutes());
		RunTicks(sim, 1);
		Assert.Equal(3, Brutes());
	}
	[Fact]
	public void Removing_a_post_returns_its_Brute_to_civilian_work_after_saving_and_loading()
	{
		var sim = Simulation.NewWorld(13);
		var s = sim.State;
		sim.Apply(new SetGuardPosts(false, 0, 15, 15, 15, 15));
		RunTicks(sim, 40);
		var restored = SimJson.Deserialize(SimJson.Serialize(sim));

		RunTicks(sim, 60);
		RunTicks(restored, 60);

		Assert.Equal(Role.Grunt, (Role)s.GoblinRole[5]);
		Assert.Equal(-1, s.GoblinGuardPost[5]);
		Assert.Equal(Role.Brute, (Role)s.GoblinRole[6]);
		Assert.Equal(SimJson.Serialize(sim), SimJson.Serialize(restored));
	}

}
