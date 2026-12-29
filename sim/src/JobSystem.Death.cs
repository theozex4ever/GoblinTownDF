namespace Goblins.Sim;

// Damage and death. The Health arithmetic and the choice of where a dying goblin's unit goes are here; the Task side of dying is GoblinTasks'.
public sealed partial class JobSystem
{
	/// <summary>
	/// The one damage rule for goblins, which every source of violence calls: takes <paramref name="damage"/> off a goblin's Health, held at 0.
	/// True when that leaves it Downed, which kills it on the spot (ADR 0005): it drops what it carries, gives up every claim, ends any fight or
	/// theft, and raises <see cref="GoblinDied"/>. Throws for a goblin that does not exist or is already dead, and for damage that is not positive.
	/// Heroes are not killed but Downed, by their own rule, <see cref="HeroSystem.Damage"/>. Both kinds' maxima are in <see cref="HealthRules"/>.
	/// </summary>
	internal bool DamageGoblin(SimState s, int goblin, int damage, DeathCause cause, List<SimEvent> events)
	{
		if (goblin < 0 || goblin >= s.GoblinCount)
			throw new ArgumentOutOfRangeException(nameof(goblin), goblin, "No such goblin.");
		ArgumentOutOfRangeException.ThrowIfNegativeOrZero(damage);
		if (s.IsDead(goblin))
			throw new InvalidOperationException($"Goblin {goblin} is dead and cannot be damaged.");

		s.GoblinHealth[goblin] = (byte)Math.Max(0, s.GoblinHealth[goblin] - damage);
		if (s.GoblinHealth[goblin] > 0)
			return false;

		// The legal-drop rules of a Craving. With no legal place in reach (every tile is a Pile full of that material) the unit goes with the goblin.
		var carried = (Material)s.GoblinCarry[goblin];
		var dropTile = -1;
		if (carried != Material.None && !TryFindDropTile(s, goblin, carried, out dropTile))
			dropTile = -1;
		GoblinTasks.Die(s, goblin, dropTile);
		s.GoblinCorpse[goblin] = 1;
		GuardRules.Vacate(s, goblin);
		if (HeroSystem.PartyIsUp(s))
			s.PartyGoblinDeaths++;
		events.Add(new GoblinDied(goblin, cause));
		// The unit put down is a new loose Haul or has taken a Pile's last slot, and a region no living goblin stands in is out of reach.
		RecheckReachability(s);
		return true;
	}
}
