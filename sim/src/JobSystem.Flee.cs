namespace Goblins.Sim;

// Grunts against the Party: when one runs, the step it takes and when it stops. The Task transitions are GoblinTasks' and a cornered Grunt's Hit is CombatSystem's.
public sealed partial class JobSystem
{
	// Called at the start of a goblin's turn, ahead of its Cravings and its Chaos. True when it is a Grunt running from a Hero, or cornered by one, and so has
	// had its turn. It drops its work as a Hit does, but keeps what it carries. Two things outrank a Hero: a Collapse (Sleep 0, once there is somewhere to put
	// a unit down), and a sleep not yet slept off, so a sleeper stirs once its Sleep is no longer a Craving. A Hit wakes it sooner.
	bool TryFlee(SimState s, int goblin)
	{
		if ((Role)s.GoblinRole[goblin] != Role.Grunt)
			return false;

		var task = (GoblinTask)s.GoblinTask[goblin];
		if (task == GoblinTask.Sleeping && NeedRules.IsCraving(s.GoblinSleep[goblin]))
			return false;
		var carried = (Material)s.GoblinCarry[goblin];
		// TryCraving, which runs next, puts it to sleep.
		if (s.GoblinSleep[goblin] == 0 && (carried == Material.None || TryFindDropTile(s, goblin, carried, out _)))
			return false;

		var fleeing = GoblinTasks.IsFleeTask(task);
		var here = s.TileIndex(s.GoblinX[goblin], s.GoblinY[goblin], s.GoblinZ[goblin]);
		var distance = FleeRules.HeroDistance(s, here);
		if (distance > (fleeing ? FleeRules.CalmRadius : FleeRules.FleeRadius))
		{
			if (!fleeing)
				return false;
			// Safe, but still shaking. Going back to work at once would walk it straight into the same Hero, or up the Stairs it just ran down.
			if (GoblinTasks.CatchBreath(s, goblin))
				return true;
			GoblinTasks.StopFleeing(s, goblin);
			return false;
		}
		if (!fleeing)
			GoblinTasks.BeginFlee(s, goblin);

		var next = FleeStep(s, here, distance);
		if (next < 0)
		{
			GoblinTasks.Corner(s, goblin);
			return true;
		}
		GoblinTasks.RunAgain(s, goblin);
		if (NeedRules.ActsThisTick(s.GoblinGrub[goblin], s.Tick) && StepDue(s, goblin))
			Enter(s, goblin, next);
		return true;
	}

	// The neighbour of a tile, one walking step off (orthogonal on its level, or by Stairs to the Stairs above or below), that is farthest from the nearest
	// Hero, and farther than the tile itself; a level with no Hero is farthest of all. Among equals the one farthest in a straight line wins, so a Grunt runs
	// directly away: without that it sidesteps, and a Knight walking after it sidesteps back, for ever. Any tie left goes to the lowest tile index, the order
	// they are weighed in. A tile another fleeing Grunt stands on comes after every free one that gains, so that Grunts who start together spread out instead of
	// running as one stack; with no free one they share. A neighbour with an armed Spike counts only when no other gains: solid unless there is no other way, as on any errand.
	// -1 when no step gains. No path is searched.
	static int FleeStep(SimState s, int here, int distance)
	{
		var width = s.Width;
		var layer = s.Width * s.Height;
		var x = here % width;
		var y = here / width % s.Height;
		var z = here / layer;
		var stairs = s.KindAt(here) == TileKind.Stairs;
		var clear = (Tile: -1, Steps: distance, Straight: 0);
		var shared = clear;
		var spiked = clear;
		if (stairs && z > 0 && s.KindAt(here - layer) == TileKind.Stairs) Weigh(here - layer);
		if (y > 0) Weigh(here - width);
		if (x > 0) Weigh(here - 1);
		if (x < width - 1) Weigh(here + 1);
		if (y < s.Height - 1) Weigh(here + width);
		if (stairs && z < s.Depth - 1 && s.KindAt(here + layer) == TileKind.Stairs) Weigh(here + layer);
		return clear.Tile >= 0 ? clear.Tile : shared.Tile >= 0 ? shared.Tile : spiked.Tile;

		void Weigh(int tile)
		{
			if (!TileRules.IsWalkable(s.KindAt(tile)))
				return;
			var (steps, straight) = FleeRules.Nearest(s, tile);
			ref var best = ref s.SpikeAt(tile) == SpikeState.Armed ? ref spiked : ref HoldsFleeingGrunt(s, tile) ? ref shared : ref clear;
			if (steps > best.Steps || best.Tile >= 0 && steps == best.Steps && straight > best.Straight)
				best = (tile, steps, straight);
		}
	}

	static bool HoldsFleeingGrunt(SimState s, int tile)
	{
		for (var g = 0; g < s.GoblinCount; g++)
			if (!s.IsDead(g) && GoblinTasks.IsFleeTask((GoblinTask)s.GoblinTask[g]) && s.TileIndex(s.GoblinX[g], s.GoblinY[g], s.GoblinZ[g]) == tile)
				return true;
		return false;
	}
}
