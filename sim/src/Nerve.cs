namespace Goblins.Sim;

/// <summary>
/// The Nerve numbers, kept together for playtest tuning. Every "within N tiles" here is Manhattan distance on one level, the measure
/// Hits and fights use for nearness. The Cleric's healing numbers are in <see cref="HealthRules"/>.
/// </summary>
public static class NerveRules
{
	/// <summary>The Nerve every Hero arrives with. It only ever goes down.</summary>
	public const int Max = 100;
	/// <summary>Nerve each other Hero loses when an ally is Downed.</summary>
	public const int AllyDownedDrain = 100;
	/// <summary>Nerve a Hero loses for stepping on a Spike.</summary>
	public const int SpikeDrain = 30;
	/// <summary>Nerve an outnumbered Hero loses every <see cref="OutnumberedTicks"/> ticks.</summary>
	public const int OutnumberedDrain = 1;
	public const int OutnumberedTicks = 2;
	/// <summary>A Hero is outnumbered while more living goblins than Heroes still up are this close to it.</summary>
	public const int OutnumberedRadius = 3;
	/// <summary>A standing Cleric halves every drain of the Heroes this close to it, itself included.</summary>
	public const int ClericRadius = 5;

	/// <summary>A one-off drain halved, rounding up, so that the Cleric never halves a drain to nothing.</summary>
	public static int Halved(int drain) => (drain + 1) / 2;
}

/// <summary>
/// What breaks a Hero's Nerve. At 0 the Hero is Routed: Leaving alone, for good. With Hits, the one thing that reads both the goblin
/// and the Hero arrays (ADR 0006). It draws nothing from the Rng.
/// </summary>
public static class NerveSystem
{
	/// <summary>
	/// Runs once per tick, after the Hits, on where everyone ends the tick: each outnumbered Hero still up loses
	/// <see cref="NerveRules.OutnumberedDrain"/> on every <see cref="NerveRules.OutnumberedTicks"/>th tick, or on every other one of those
	/// near a standing Cleric. The beat is the tick counter's, so no timer is kept: half of 1 Nerve is a beat twice as long, never a fraction.
	/// A Hero it breaks is told to <paramref name="events"/> as <see cref="HeroRouted"/>.
	/// </summary>
	public static void Step(SimState s, List<SimEvent> events)
	{
		for (var h = 0; h < s.HeroCount; h++)
		{
			var every = IsSteadied(s, h) ? 2 * NerveRules.OutnumberedTicks : NerveRules.OutnumberedTicks;
			if (s.Tick % every == 0 && HeroSystem.IsUp(s, h) && IsOutnumbered(s, h))
				Lose(s, h, NerveRules.OutnumberedDrain, events);
		}
	}

	/// <summary>A one-off drain of a Hero's Nerve, halved near a standing Cleric.</summary>
	internal static void Drain(SimState s, int hero, int amount, List<SimEvent> events) =>
		Lose(s, hero, IsSteadied(s, hero) ? NerveRules.Halved(amount) : amount, events);

	/// <summary>Drains every other Hero for the one just Downed.</summary>
	internal static void AllyDowned(SimState s, int downed, List<SimEvent> events)
	{
		for (var h = 0; h < s.HeroCount; h++)
			if (h != downed)
				Drain(s, h, NerveRules.AllyDownedDrain, events);
	}

	/// <summary>Whether a standing Cleric is close enough to halve the Hero's drains. A Cleric is close to itself.</summary>
	public static bool IsSteadied(SimState s, int hero)
	{
		for (var h = 0; h < s.HeroCount; h++)
			if (HeroSystem.IsStandingCleric(s, h) && HeroSystem.Distance(s, s.HeroTile[h], s.HeroTile[hero]) <= NerveRules.ClericRadius)
				return true;
		return false;
	}

	/// <summary>Whether more living goblins than Heroes still up, this one included, are near the Hero on its level.</summary>
	public static bool IsOutnumbered(SimState s, int hero)
	{
		var tile = s.HeroTile[hero];
		var heroes = 0;
		for (var h = 0; h < s.HeroCount; h++)
			if (HeroSystem.IsUp(s, h) && HeroSystem.Distance(s, tile, s.HeroTile[h]) <= NerveRules.OutnumberedRadius)
				heroes++;
		var goblins = 0;
		for (var g = 0; g < s.GoblinCount; g++)
			if (!s.IsDead(g) && HeroSystem.Distance(s, tile, s.TileIndex(s.GoblinX[g], s.GoblinY[g], s.GoblinZ[g])) <= NerveRules.OutnumberedRadius)
				goblins++;
		return goblins > heroes;
	}

	// The one way Nerve goes down. A Hero that is Downed, Gone or already broken has none left to lose.
	static void Lose(SimState s, int hero, int amount, List<SimEvent> events)
	{
		if (!HeroSystem.IsUp(s, hero) || s.HeroNerve[hero] == 0)
			return;
		s.HeroNerve[hero] = (byte)Math.Max(0, s.HeroNerve[hero] - amount);
		if (s.HeroNerve[hero] == 0)
		{
			events.Add(new HeroRouted(hero));
			HeroSystem.SendHome(s, hero);
		}
	}
}
