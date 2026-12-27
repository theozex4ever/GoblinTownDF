namespace Goblins.Sim;

/// <summary>
/// Who is within reach of whom, and the Hits that follow. With <see cref="NerveSystem"/>, one of the two things that read both the goblin and the Hero arrays (ADR 0006).
/// A fighter with an enemy on its own tile or an orthogonal neighbour of it, on its level, lands a fixed Hit, then waits
/// <see cref="HealthRules.HitTicks"/> ticks; there are no misses and nothing is drawn from the Rng. Heroes' goals only decide where they walk.
/// Order is fixed: Heroes hit first, in index order, then goblins in index order. A Hero with several goblins in reach hits the lowest
/// index, and one killed is out of reach for every Hero after, and hits no more.
/// Goblins then take their turns in one index order, Brutes and Grunts together: only an Attacking Brute or a Cornered Grunt hits, the lowest-indexed
/// Hero still up in its reach, and a Hero one of them Downs is out of reach for every goblin after. Both wait on the one timer, <see cref="SimState.GoblinHitTicks"/>.
/// </summary>
public static class CombatSystem
{
	/// <summary>Whether a goblin and a Hero are close enough to hit one another: the same tile or an orthogonal neighbour, on one level.</summary>
	public static bool InReach(SimState s, int goblin, int hero)
	{
		var tile = s.HeroTile[hero];
		var x = tile % s.Width;
		var y = tile / s.Width % s.Height;
		var z = tile / (s.Width * s.Height);
		return s.GoblinZ[goblin] == z && Math.Abs(s.GoblinX[goblin] - x) + Math.Abs(s.GoblinY[goblin] - y) <= 1;
	}

	/// <summary>Whether a Hero still up is within reach of the goblin. A Downed or Gone Hero is no enemy.</summary>
	public static bool HasEnemyInReach(SimState s, int goblin) => EnemyInReach(s, goblin) >= 0;

	/// <summary>The lowest-indexed Hero still up within reach of the goblin, or -1.</summary>
	public static int EnemyInReach(SimState s, int goblin)
	{
		for (var h = 0; h < s.HeroCount; h++)
			if (HeroSystem.IsUp(s, h) && InReach(s, goblin, h))
				return h;
		return -1;
	}

	/// <summary>Runs once per tick, after everyone has moved: each Hero still up, then each living goblin, counts down its Hit timer and, at 0, hits an enemy in reach.</summary>
	internal static void Step(SimState s, JobSystem jobs, List<SimEvent> events)
	{
		for (var h = 0; h < s.HeroCount; h++)
		{
			if (!HeroSystem.IsUp(s, h))
				continue;
			if (s.HeroHitTicks[h] > 0)
				s.HeroHitTicks[h]--;
			if (s.HeroHitTicks[h] > 0)
				continue;

			for (var g = 0; g < s.GoblinCount; g++)
				if (!s.IsDead(g) && InReach(s, g, h))
				{
					s.HeroHitTicks[h] = HealthRules.HitTicks;
					jobs.Hit(s, g, h, events);
					break;
				}
		}

		// ---- Goblins
		for (var g = 0; g < s.GoblinCount; g++)
		{
			if (s.IsDead(g))
				continue;
			if (s.GoblinHitTicks[g] > 0)
				s.GoblinHitTicks[g]--;
			// ---- The one goblin Hit rule: the Task says whether the goblin fights, and how hard.
			var hit = (GoblinTask)s.GoblinTask[g] switch
			{
				GoblinTask.Attacking => HealthRules.BruteHit,
				GoblinTask.Cornered => HealthRules.GruntHit,
				_ => 0,
			};
			if (s.GoblinHitTicks[g] > 0 || hit == 0)
				continue;

			var enemy = EnemyInReach(s, g);
			if (enemy < 0)
				continue;
			s.GoblinHitTicks[g] = HealthRules.HitTicks;
			events.Add(new HeroHit(enemy, g));
			HeroSystem.Damage(s, enemy, hit, events);
		}
	}
}
