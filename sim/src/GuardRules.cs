namespace Goblins.Sim;

/// <summary>Guard Posts ask the warren to assign Brutes. A post and its occupant can be saved independently while the change is pending.</summary>
public static class GuardRules
{
	public const int AssignmentTicks = 100;

	public static bool IsMarked(SimState s, int tile) => (uint)tile < (uint)s.GuardPosts.Length && s.GuardPosts[tile] != 0;

	internal static void Mark(SimState s, SetGuardPosts command)
	{
		if (!JobSystem.TryClip(s, command.Z, command.X0, command.Y0, command.X1, command.Y1,
			out var x0, out var y0, out var x1, out var y1))
			return;

		for (var y = y0; y <= y1; y++)
		for (var x = x0; x <= x1; x++)
		{
			var tile = s.TileIndex(x, y, command.Z);
			if (IsMarked(s, tile) == command.Marked)
				continue;
			if (command.Marked && (!TileRules.IsWalkable(s.KindAt(tile)) || s.SpikeAt(tile) != SpikeState.None))
				continue;
			s.GuardPosts[tile] = command.Marked ? (byte)1 : (byte)0;
			s.GuardAssignmentTick = s.Tick + AssignmentTicks;
		}
	}

	internal static void Vacate(SimState s, int goblin)
	{
		if (s.GoblinGuardPost[goblin] < 0)
			return;
		s.GoblinGuardPost[goblin] = -1;
		s.GuardAssignmentTick = s.Tick + AssignmentTicks;
	}

	internal static void Assign(SimState s)
	{
		if (s.GuardAssignmentTick == 0 || s.Tick < s.GuardAssignmentTick || HeroSystem.PartyIsUp(s))
			return;

		s.GuardAssignmentTick = 0;
		for (var g = 0; g < s.GoblinCount; g++)
		{
			var post = s.GoblinGuardPost[g];
			if (post < 0 || IsMarked(s, post))
				continue;
			if (Available(s, g))
			{
				s.GoblinGuardPost[g] = -1;
				ChangeRole(s, g, Role.Grunt);
			}
			else
				Retry(s);
		}

		for (var post = 0; post < s.GuardPosts.Length; post++)
		{
			if (!IsMarked(s, post) || Occupied(s, post))
				continue;
			var region = s.HaulRegion[post];
			var assigned = false;
			for (var g = 0; g < s.GoblinCount; g++)
			{
				var at = s.TileIndex(s.GoblinX[g], s.GoblinY[g], s.GoblinZ[g]);
				if (s.GoblinGuardPost[g] >= 0 || !Available(s, g) || region == 0 || s.HaulRegion[at] != region)
					continue;
				ChangeRole(s, g, Role.Brute);
				s.GoblinGuardPost[g] = post;
				assigned = true;
				break;
			}
			if (!assigned)
				Retry(s);
		}
	}

	static void Retry(SimState s) => s.GuardAssignmentTick = s.Tick + 10;

	static bool Occupied(SimState s, int tile)
	{
		for (var g = 0; g < s.GoblinCount; g++)
			if (!s.IsDead(g) && s.GoblinGuardPost[g] == tile)
				return true;
		return false;
	}

	static bool Available(SimState s, int g)
	{
		var task = (GoblinTask)s.GoblinTask[g];
		return !s.IsDead(g) && (Material)s.GoblinCarry[g] == Material.None
			&& task != GoblinTask.Attacking && !GoblinTasks.IsFleeTask(task)
			&& !GoblinTasks.IsSatisfyingTask(task) && !GoblinTasks.IsActingOutTask(task);
	}

	static void ChangeRole(SimState s, int goblin, Role role)
	{
		var previous = (Role)s.GoblinRole[goblin];
		if (previous == role)
			return;
		GoblinTasks.Release(s, goblin);
		s.GoblinHealth[goblin] = (byte)Math.Max(1, s.GoblinHealth[goblin] * HealthRules.MaxOf(role) / HealthRules.MaxOf(previous));
		s.GoblinRole[goblin] = (byte)role;
	}
}
