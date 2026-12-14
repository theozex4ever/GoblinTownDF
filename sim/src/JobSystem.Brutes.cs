namespace Goblins.Sim;

// Brutes against the Party: when one turns on a Hero, which Hero, and the walk to it. The Task transitions are GoblinTasks' and the Hits CombatSystem's.
public sealed partial class JobSystem
{
	// Called at the start of a goblin's turn, ahead of its Cravings and its Chaos. True when it is a Brute with a Hero to go after, which it is then Attacking:
	// whatever it was doing is dropped as a Craving drops it, and a Brute with nowhere legal for its unit keeps it and its Task, and looks again next tick. A
	// Brute that was Attacking and has no Hero left to go after is Idle again, for ordinary behaviour from this same turn.
	// Two things outrank a Hero: a Collapse (Sleep 0), and a sleep not yet slept off, so a sleeper gets up once its Sleep is no longer a Craving. A Hit wakes it sooner.
	bool TryAttack(SimState s, int goblin)
	{
		if ((Role)s.GoblinRole[goblin] != Role.Brute)
			return false;

		var task = (GoblinTask)s.GoblinTask[goblin];
		var spent = s.GoblinSleep[goblin] == 0 || task == GoblinTask.Sleeping && NeedRules.IsCraving(s.GoblinSleep[goblin]);
		var hero = spent ? -1 : NearestHero(s, goblin);
		if (hero < 0)
		{
			if (task == GoblinTask.Attacking)
				GoblinTasks.Release(s, goblin);
			return false;
		}

		if (task == GoblinTask.Attacking)
		{
			GoblinTasks.Retarget(s, goblin, hero);
			return true;
		}

		var carried = (Material)s.GoblinCarry[goblin];
		var dropTile = -1;
		if (carried != Material.None && !TryFindDropTile(s, goblin, carried, out dropTile))
			return false;
		GoblinTasks.BeginAttack(s, goblin, hero, dropTile);
		// The unit put down is a new loose Haul, or has taken a Pile tile's last slot of its material.
		if (carried != Material.None)
			RecheckReachability(s);
		return true;
	}

	// The Hero a Brute goes after: the lowest-indexed one already in its reach, so it is the one it hits, else the nearest it can walk to, by path
	// length, ties to the lowest index. Only Heroes still up count. -1 when there is none.
	int NearestHero(SimState s, int goblin)
	{
		var inReach = CombatSystem.EnemyInReach(s, goblin);
		if (inReach >= 0)
			return inReach;

		ClearGoals();
		for (var h = 0; h < s.HeroCount; h++)
			if (HeroSystem.IsUp(s, h))
				AddGoal(s.HeroTile[h], h);
		if (_goals.Count == 0)
			return -1;

		var start = s.TileIndex(s.GoblinX[goblin], s.GoblinY[goblin], s.GoblinZ[goblin]);
		return _pathfinder.TryFindPath(s, start, System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_goals), _path, out var goalIndex, SpikeRouting.AvoidIfPossible)
			? _goalJobs[goalIndex]
			: -1;
	}

	// One turn of an attack: a Brute in reach of its Hero stands and hits; otherwise it takes the next step toward it, a Starving one at half pace.
	void Attack(SimState s, int goblin)
	{
		var hero = s.GoblinHeroTarget[goblin];
		if (CombatSystem.InReach(s, goblin, hero) || !NeedRules.ActsThisTick(s.GoblinGrub[goblin], s.Tick) || !StepDue(s, goblin))
			return;

		ClearGoals();
		AddGoal(s.HeroTile[hero], hero);
		// Routed as any goblin on an errand is (AvoidIfPossible): round an armed Spike unless there is no other way.
		MoveToward(s, goblin);
	}
}
