namespace Goblins.Sim;

/// <summary>Every number of goblin Health, kept together so they can be tuned after play.</summary>
public static class HealthRules
{
	public const int GruntHealth = 10;
	public const int BruteHealth = 20;
	/// <summary>A goblin regains 1 Health on every this many sim ticks.</summary>
	public const int HealTicks = 50;

	/// <summary>The most Health a goblin of the Role can have.</summary>
	public static int MaxOf(Role role) => role == Role.Brute ? BruteHealth : GruntHealth;
}

/// <summary>Health's own system: the slow way back. Damage is <see cref="JobSystem.DamageGoblin"/>.</summary>
public static class HealthSystem
{
	/// <summary>
	/// Runs once per tick, after the tick counter has advanced: on every <see cref="HealthRules.HealTicks"/>th tick each hurt, living goblin
	/// regains 1 Health. Nothing is stored beyond Health, so a save taken at any tick heals the same.
	/// </summary>
	public static void Heal(SimState s)
	{
		if (s.Tick % HealthRules.HealTicks != 0)
			return;
		for (var g = 0; g < s.GoblinCount; g++)
			if (!s.IsDead(g) && s.GoblinHealth[g] < HealthRules.MaxOf((Role)s.GoblinRole[g]))
				s.GoblinHealth[g]++;
	}
}
