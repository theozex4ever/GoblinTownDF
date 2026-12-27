using Goblins.Sim;

namespace Goblins.Soak;

/// <summary>What one headless run came to.</summary>
sealed class RunResult
{
	public long Arrival, Gone;
	public int GruntsDead, BrutesDead, DeadBySpike, Alive;
	public int HeroesDowned, HeroesRouted, HeroesSpiked, LootOut, LowestNerve = NerveRules.Max;
	public long FleeTicks, SharedFleeTicks, GoblinTicks, HaulTicks, DigTicks;
	public double ChaosBefore, ChaosAfter;
	public int ActsBefore, ActsAfter;

	public static RunResult Play(Player player, int seed, int ticks, Action<string>? record = null)
	{
		var result = new RunResult();
		var sim = Simulation.NewWorld(seed);
		var recorder = record is null ? null : new RunRecorder(sim, record);
		var s = sim.State;
		var fleeing = new Dictionary<int, int>();
		var routed = new bool[HeroRules.PartySize];
		double chaosBefore = 0, chaosAfter = 0;
		long ticksBefore = 0, ticksAfter = 0;

		player.Start(sim);
		while (s.Tick < ticks)
		{
			player.Tick(sim);
			// One tick at whatever Speed the sim is at: the Party's arrival sets it back to 1x.
			sim.Advance(1.0 / (Simulation.TicksPerSecond * s.Speed));

			var before = s.HeroCount == 0;
			foreach (var e in sim.DrainEvents())
				switch (e)
				{
					case GoblinDied died:
						if ((Role)s.GoblinRole[died.Goblin] == Role.Brute) result.BrutesDead++;
						else result.GruntsDead++;
						if (died.Cause == DeathCause.Spike) result.DeadBySpike++;
						break;
					case HeroSpiked: result.HeroesSpiked++; break;
					case ShirkStarted or ScuffleStarted or TheftPickedUp when before: result.ActsBefore++; break;
					case ShirkStarted or ScuffleStarted or TheftPickedUp when result.Gone > 0: result.ActsAfter++; break;
				}

			fleeing.Clear();
			var living = 0;
			double chaos = 0;
			for (var g = 0; g < s.GoblinCount; g++)
			{
				if (s.IsDead(g))
					continue;
				living++;
				chaos += s.GoblinChaos[g];
				result.GoblinTicks++;
				switch ((GoblinTask)s.GoblinTask[g])
				{
					case GoblinTask.Digging: result.DigTicks++; break;
					case GoblinTask.Fetching or GoblinTask.PickingUp or GoblinTask.Carrying or GoblinTask.Dropping: result.HaulTicks++; break;
					case GoblinTask.Fleeing:
						var tile = s.TileIndex(s.GoblinX[g], s.GoblinY[g], s.GoblinZ[g]);
						fleeing[tile] = fleeing.GetValueOrDefault(tile) + 1;
						break;
				}
			}
			result.Alive = living;
			foreach (var count in fleeing.Values)
			{
				result.FleeTicks += count;
				result.SharedFleeTicks += count > 1 ? count : 0;
			}
			if (living > 0 && before) (chaosBefore, ticksBefore) = (chaosBefore + chaos / living, ticksBefore + 1);
			if (living > 0 && result.Gone > 0) (chaosAfter, ticksAfter) = (chaosAfter + chaos / living, ticksAfter + 1);

			if (!before && result.Arrival == 0)
				result.Arrival = s.PartyArrivalTick;
			var up = false;
			for (var h = 0; h < s.HeroCount; h++)
			{
				up |= HeroSystem.IsUp(s, h);
				routed[h] |= HeroSystem.IsRouted(s, h);
				result.LowestNerve = Math.Min(result.LowestNerve, s.HeroNerve[h]);
			}
			if (!before && !up && result.Gone == 0)
				result.Gone = s.Tick;
			recorder?.Update();
		}
		recorder?.Finish();

		result.HeroesRouted = routed.Count(r => r);
		for (var h = 0; h < s.HeroCount; h++)
			if ((HeroState)s.HeroState[h] == HeroState.Downed) result.HeroesDowned++;
			else if ((HeroState)s.HeroState[h] == HeroState.Gone) result.LootOut += s.SackTotal(h);
		result.ChaosBefore = ticksBefore == 0 ? 0 : chaosBefore / ticksBefore;
		result.ChaosAfter = ticksAfter == 0 ? 0 : chaosAfter / ticksAfter;
		return result;
	}
}
