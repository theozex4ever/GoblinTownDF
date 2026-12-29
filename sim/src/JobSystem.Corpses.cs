namespace Goblins.Sim;

public sealed partial class JobSystem
{
	static int DeathTile(SimState s, int goblin) => s.TileIndex(s.GoblinX[goblin], s.GoblinY[goblin], s.GoblinZ[goblin]);

	public static int CorpseAt(SimState s, int tile)
	{
		for (var dead = 0; dead < s.GoblinCount; dead++)
			if (s.GoblinCorpse[dead] != 0 && DeathTile(s, dead) == tile)
				return dead;
		return -1;
	}

	void OfferCorpseJobs(SimState s)
	{
		if (HeroSystem.PartyIsUp(s))
			return;
		for (var dead = 0; dead < s.GoblinCount; dead++)
		{
			if (s.GoblinCorpse[dead] == 0)
				continue;
			var tile = DeathTile(s, dead);
			if (s.HaulRegion[tile] != 0 && s.SpikeAt(tile) != SpikeState.Armed &&
				CorpseAt(s, tile) == dead && !IsClaimed(s, tile, JobKind.DisposeCorpse))
				AddGoal(tile, tile, JobKind.DisposeCorpse);
		}
	}

	void ClearCorpse(SimState s, int worker)
	{
		var tile = s.GoblinJobTile[worker];
		var dead = CorpseAt(s, tile);
		if (dead < 0 || HeroSystem.PartyIsUp(s) || s.SpikeAt(tile) == SpikeState.Armed)
		{
			GoblinTasks.Release(s, worker);
			return;
		}
		if ((GoblinTask)s.GoblinTask[worker] == GoblinTask.ClearingCorpse)
		{
			if (!GoblinTasks.ClearCorpseTick(s, worker))
				return;
			s.GoblinCorpse[dead] = 0;
			_events.Add(new CorpseCleared(worker, dead));
			GoblinTasks.Release(s, worker);
			return;
		}
		if (!StepDue(s, worker))
			return;
		ClearGoals();
		AddGoal(tile, tile, JobKind.DisposeCorpse);
		switch (MoveToward(s, worker))
		{
			case Move.NoPath:
				GoblinTasks.Release(s, worker);
				break;
			case Move.Here or Move.Arrived:
				GoblinTasks.StartClearingCorpse(s, worker);
				break;
		}
	}
}
