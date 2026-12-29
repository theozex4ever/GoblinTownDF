namespace Goblins.Sim;

public sealed partial class JobSystem
{
	static readonly (int X, int Y)[] PatrolSteps = [(0, -1), (1, 0), (0, 1), (-1, 0)];

	bool TryPatrol(SimState s, int goblin)
	{
		var post = s.GoblinGuardPost[goblin];
		if (post < 0 || (Role)s.GoblinRole[goblin] != Role.Brute)
			return false;
		if ((GoblinTask)s.GoblinTask[goblin] == GoblinTask.Wandering)
			GoblinTasks.Release(s, goblin);
		if (!StepDue(s, goblin))
			return true;

		var here = s.TileIndex(s.GoblinX[goblin], s.GoblinY[goblin], s.GoblinZ[goblin]);
		if (here == post)
		{
			var beat = s.Tick / GoblinTasks.WalkTicksPerTile + goblin;
			if (beat % 6 != 0)
				return true;
			var (dx, dy) = PatrolSteps[(int)(beat / 6 % PatrolSteps.Length)];
			var x = post % s.Width + dx;
			var y = post / s.Width % s.Height + dy;
			if (x >= 0 && y >= 0 && x < s.Width && y < s.Height)
			{
				var neighbour = s.TileIndex(x, y, s.GoblinZ[goblin]);
				if (TileRules.IsWalkable(s.KindAt(neighbour)) && s.SpikeAt(neighbour) != SpikeState.Armed)
					Enter(s, goblin, neighbour);
			}
			return true;
		}

		ClearGoals();
		AddGoal(post, post);
		MoveToward(s, goblin);
		return true;
	}
}
