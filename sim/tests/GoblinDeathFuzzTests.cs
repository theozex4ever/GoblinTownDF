using Goblins.Sim;
using Xunit;
using static Goblins.Sim.Tests.SimTestHelpers;

namespace Goblins.Sim.Tests;

/// <summary>
/// Goblins dying at moments nobody scripted: a seeded warren with every kind of work on offer and the Party in, goblins killed at random between
/// random Commands. After every tick <see cref="GoblinTasks.FindViolation"/> holds, whatever the dead were doing; the run is the same run each time.
/// </summary>
public class GoblinDeathFuzzTests
{
	[Theory]
	[InlineData(1)]
	[InlineData(2)]
	[InlineData(3)]
	[InlineData(4)]
	[InlineData(5)]
	[InlineData(6)]
	[InlineData(7)]
	[InlineData(8)]
	public void Killing_goblins_at_random_moments_never_breaks_a_Task(int seed)
	{
		var sim = Simulation.NewWorld(seed);
		var s = sim.State;
		var dice = new SimRandom(seed * 7919 + 13);
		sim.Apply(new PaintPile(0, 6, 6, 8, 7));
		sim.Apply(new PaintRoom(RoomKind.GrubPit, 0, 20, 20, 21, 20));
		sim.Apply(new PaintRoom(RoomKind.SleepingHeap, 0, 22, 8, 23, 8));
		sim.Apply(new PaintRoom(RoomKind.Brewery, 0, 12, 22, 12, 22));
		s.AddItems(s.TileIndex(6, 6, 0), Material.Stone, 4);
		sim.Apply(new DesignateSpikes(0, 14, 14, 16, 14));
		sim.Apply(new Designate(DesignationKind.DigStairs, 0, 24, 24, 25, 25));

		for (var step = 0; step < 150; step++)
		{
			var living = Enumerable.Range(0, s.GoblinCount).Where(g => !s.IsDead(g)).ToList();
			switch (dice.NextInt(7))
			{
				case 0 when living.Count > 2:
					sim.DamageGoblin(living[dice.NextInt(living.Count)], HealthRules.BruteHealth, DeathCause.Spike);
					break;
				case 1:
					sim.Apply(new Designate(DesignationKind.DigStairs, 0, dice.NextInt(30), dice.NextInt(30), dice.NextInt(30), dice.NextInt(30)));
					break;
				case 2:
					sim.Apply(new DesignateSpikes(0, dice.NextInt(30), dice.NextInt(30), dice.NextInt(30), dice.NextInt(30)));
					break;
				case 3 when step > 20:
					sim.Apply(new SummonHeroes());
					break;
				case 4:
					s.AddItems(s.TileIndex(dice.NextInt(30), dice.NextInt(30), 0), (Material)(1 + dice.NextInt(SimState.CountedMaterials)), 1 + dice.NextInt(3));
					sim.RecheckReachability();
					break;
			}

			RunTicks(sim, 20);
		}

		Assert.Null(GoblinTasks.FindViolation(s));
		Assert.Contains(Enumerable.Range(0, s.GoblinCount), g => s.IsDead(g));
	}
}
