namespace Goblins.Sim;

/// <summary>
/// Every number of Health, goblin and Hero, kept together so they can be tuned after play. Damage takes two paths, both bound by these maxima:
/// <see cref="JobSystem.DamageGoblin"/>, where a Downed goblin dies, and <see cref="HeroSystem.Damage"/>, where a Downed Hero stays where it fell.
/// </summary>
public static class HealthRules
{
	public const int GruntHealth = 10;
	public const int BruteHealth = 30;
	public const int KnightHealth = 30;
	public const int RogueHealth = 15;
	public const int ClericHealth = 20;
	/// <summary>A goblin regains 1 Health on every this many sim ticks, unless an enemy is beside it.</summary>
	public const int HealTicks = 50;

	/// <summary>A fighter with an enemy beside it hits once, then again this many ticks later while it still has one.</summary>
	public const int HitTicks = 10;
	public const int KnightHit = 4;
	public const int RogueHit = 2;
	public const int ClericHit = 1;
	/// <summary>The Health one Hit of a Brute takes.</summary>
	public const int BruteHit = 3;

	/// <summary>The Health one Hit of a cornered Grunt takes.</summary>
	public const int GruntHit = 1;

	/// <summary>The Health one Hit of a Hero of the class takes.</summary>
	public static int HitOf(HeroClass heroClass) => heroClass switch
	{
		HeroClass.Knight => KnightHit,
		HeroClass.Rogue => RogueHit,
		HeroClass.Cleric => ClericHit,
		_ => throw new ArgumentOutOfRangeException(nameof(heroClass), heroClass, "Unknown Hero class."),
	};

	/// <summary>The most Health a goblin of the Role can have.</summary>
	public static int MaxOf(Role role) => role == Role.Brute ? BruteHealth : GruntHealth;

	/// <summary>The most Health a Hero of the class can have.</summary>
	public static int MaxOf(HeroClass heroClass) => heroClass switch
	{
		HeroClass.Knight => KnightHealth,
		HeroClass.Rogue => RogueHealth,
		HeroClass.Cleric => ClericHealth,
		_ => throw new ArgumentOutOfRangeException(nameof(heroClass), heroClass, "Unknown Hero class."),
	};

	// ---- The Cleric's healing

	/// <summary>A standing Cleric heals on every this many ticks, counted from its arrival.</summary>
	public const int ClericHealTicks = 20;
	public const int ClericHeal = 3;
	/// <summary>How far the Cleric's healing reaches, in tiles (Manhattan) on its level.</summary>
	public const int ClericHealRadius = 3;
}

/// <summary>The Cleric's healing of Heroes. Damage is <see cref="HeroSystem.Damage"/>.</summary>
public static class ClericSystem
{
	/// <summary>
	/// Runs once per tick, after the Hits. Every <see cref="HealthRules.ClericHealTicks"/>th tick a standing Cleric heals the Hero still up,
	/// itself included, that is missing the most Health within reach, ties to the lowest index. A beat with nobody hurt is not saved up.
	/// Each heal is told to <paramref name="events"/> as <see cref="HeroHealed"/>.
	/// </summary>
	public static void Heal(SimState s, List<SimEvent> events)
	{
		for (var cleric = 0; cleric < s.HeroCount; cleric++)
		{
			if (!HeroSystem.IsStandingCleric(s, cleric) || ++s.HeroHealTicks[cleric] < HealthRules.ClericHealTicks)
				continue;
			s.HeroHealTicks[cleric] = 0;

			var target = -1;
			var worst = 0;
			for (var h = 0; h < s.HeroCount; h++)
			{
				var missing = HealthRules.MaxOf((HeroClass)s.HeroClass[h]) - s.HeroHealth[h];
				if (missing > worst && HeroSystem.IsUp(s, h)
					&& HeroSystem.Distance(s, s.HeroTile[cleric], s.HeroTile[h]) <= HealthRules.ClericHealRadius)
					(target, worst) = (h, missing);
			}
			if (target >= 0)
			{
				var given = Math.Min(HealthRules.ClericHeal, worst);
				s.HeroHealth[target] += (byte)given;
				events.Add(new HeroHealed(cleric, target, given));
			}
		}
	}
}

/// <summary>A goblin's slow way back to full Health. Its damage is <see cref="JobSystem.DamageGoblin"/>.</summary>
public static class HealthSystem
{
	/// <summary>
	/// Runs once per tick, after the tick counter has advanced: on every <see cref="HealthRules.HealTicks"/>th tick each hurt, living goblin
	/// with no enemy in reach regains 1 Health. It reads where everyone ended the tick before. Nothing is stored beyond Health, so a save
	/// taken at any tick heals the same.
	/// </summary>
	public static void Heal(SimState s)
	{
		if (s.Tick % HealthRules.HealTicks != 0)
			return;
		for (var g = 0; g < s.GoblinCount; g++)
			if (!s.IsDead(g) && s.GoblinHealth[g] < HealthRules.MaxOf((Role)s.GoblinRole[g]) && !CombatSystem.HasEnemyInReach(s, g))
				s.GoblinHealth[g]++;
	}
}
