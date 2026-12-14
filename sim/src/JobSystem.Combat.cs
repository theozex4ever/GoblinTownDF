namespace Goblins.Sim;

// What a Hit does to a goblin. Who lands one, and when, is CombatSystem's.
public sealed partial class JobSystem
{
	/// <summary>
	/// A Hero's Hit on a goblin: <see cref="GoblinHit"/>, then the one damage rule, under which a Downed goblin dies. One that
	/// survives stops what it is doing: a Grunt flees, and anyone else goes back to ordinary behaviour from its next turn.
	/// </summary>
	internal void Hit(SimState s, int goblin, int hero, List<SimEvent> events)
	{
		events.Add(new GoblinHit(goblin, hero));
		if (!DamageGoblin(s, goblin, HealthRules.HitOf((HeroClass)s.HeroClass[hero]), DeathCause.HeroHit, events))
			Interrupt(s, goblin);
	}

	// Work is otherwise abandoned by the rules a Craving uses: a carried unit goes down on a legal tile, and a goblin with none in reach keeps
	// its unit and its Task, except that a thief stops eating it. An idle or wandering goblin has nothing to stop, and a Brute that is
	// Attacking is already doing what a Hit would have it do.
	void Interrupt(SimState s, int goblin)
	{
		var task = (GoblinTask)s.GoblinTask[goblin];
		// ---- A Grunt's answer to a Hit is to flee, keeping what it carries. One at Sleep 0 stops like anyone, and Collapses.
		if ((Role)s.GoblinRole[goblin] == Role.Grunt && s.GoblinSleep[goblin] > 0)
		{
			if (!GoblinTasks.IsFleeTask(task))
				GoblinTasks.BeginFlee(s, goblin);
			return;
		}
		if (task is GoblinTask.Idle or GoblinTask.Wandering or GoblinTask.Attacking)
			return;

		var carried = (Material)s.GoblinCarry[goblin];
		var dropTile = -1;
		if (carried != Material.None && !TryFindDropTile(s, goblin, carried, out dropTile))
		{
			if (task is GoblinTask.MakingOff or GoblinTask.Scoffing)
				GoblinTasks.StallTheft(s, goblin);
			return;
		}
		GoblinTasks.Interrupt(s, goblin, dropTile);
		// The unit put down is a new loose Haul, or has taken a Pile tile's last slot of its material.
		if (carried != Material.None)
			RecheckReachability(s);
	}
}
