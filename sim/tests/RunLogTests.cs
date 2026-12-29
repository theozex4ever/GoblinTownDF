using Goblins.Sim;
using Xunit;

namespace Goblins.Sim.Tests;

public class RunLogTests
{
	[Fact]
	public void A_run_with_orders_a_pause_and_an_invasion_replays_to_the_same_state()
	{
		var (sim, text) = Play(seed: 7);
		Assert.True(sim.State.HeroCount > 0);
		Assert.Contains(Enumerable.Range(0, sim.State.GoblinCount), g => sim.State.GoblinHealth[g] < HealthRules.MaxOf((Role)sim.State.GoblinRole[g]));

		var replay = new RunReplay(RunLog.Parse(text), withTime: true);
		replay.RunToEnd();

		Assert.Equal(-1, replay.DivergedAt);
		// The part of a tick the last frame left over belongs to the frames, not to the run.
		replay.Sim.State.TickDebt = sim.State.TickDebt;
		Assert.Equal(SimJson.Serialize(sim), SimJson.Serialize(replay.Sim));
	}

	[Fact]
	public void A_replay_watched_at_another_speed_lands_every_command_on_its_tick()
	{
		var (sim, text) = Play(seed: 7);
		var replay = new RunReplay(RunLog.Parse(text));
		replay.Sim.Apply(new SetSpeed(4));

		// Uneven frames, several ticks at a time, and past the end of the log.
		for (var frame = 0; !replay.Done; frame++)
		{
			replay.Sim.Advance(frame % 3 == 0 ? 0.25 : 0.07);
			if (replay.Sim.State.Tick >= sim.State.Tick)
				replay.Feed();
		}

		Assert.Equal(-1, replay.DivergedAt);
	}

	[Fact]
	public void Another_seed_or_other_orders_are_noticed()
	{
		var (_, text) = Play(seed: 7);
		var changed = new RunReplay(RunLog.Parse(text.Replace("\"Seed\":7", "\"Seed\":8")));
		changed.RunToEnd();
		Assert.Equal(RunLog.FingerprintTicks, changed.DivergedAt);
	}

	[Fact]
	public void Every_command_survives_the_text()
	{
		var commands = new Command[]
		{
			new SetPaused(true), new SetSpeed(4), new Designate(DesignationKind.DigStairs, 1, 2, 3, 4, 5), new CancelDesignation(1, 2, 3, 4, 5),
			new PaintRoom(RoomKind.Brewery, 1, 2, 3, 4, 5), new RemoveRoom(RoomKind.GrubPit, 1, 2, 3, 4, 5), new PaintPile(1, 2, 3, 4, 5),
			new RemovePile(1, 2, 3, 4, 5), new DesignateSpikes(1, 2, 3, 4, 5), new RemoveSpikes(1, 2, 3, 4, 5), new SetGuardPosts(true, 0, 2, 3, 4, 5), new SummonHeroes(),
		};
		// A Command added later must be named on Command, or a run that uses it could not be written down.
		var kinds = typeof(Command).Assembly.GetTypes().Where(t => t.IsSubclassOf(typeof(Command)));
		Assert.Equal(kinds.Select(k => k.Name).Order(), commands.Select(c => c.GetType().Name).Order());

		var text = string.Join('\n', commands.Select(c => RunLog.LineText(new RunLogLine(3, Do: c))).Prepend(RunLog.HeaderText(1)));
		Assert.Equal(commands, RunLog.Parse(text).Lines.Select(line => line.Do));
	}

	[Fact]
	public void A_line_cut_short_by_a_crash_is_dropped()
	{
		var text = RunLog.HeaderText(1) + "\n" + RunLog.LineText(new RunLogLine(3, Do: new SetSpeed(2))) + "\n{\"Tick\":9,\"Do\":{\"Comm";
		Assert.Single(RunLog.Parse(text).Lines);
	}

	[Theory]
	[InlineData("", "Line 1")]
	[InlineData("goblins", "Line 1")]
	[InlineData("{}", "not a recorded run")]
	[InlineData("{\"GoblinRun\":2,\"Seed\":1}", "format 2")]
	[InlineData("{\"GoblinRun\":1,\"Seed\":1}\nrubbish\n{\"Tick\":1,\"State\":\"A\"}", "Line 2")]
	[InlineData("{\"GoblinRun\":1,\"Seed\":1}\n{\"Tick\":1,\"Do\":{\"Command\":\"Dance\"}}\n{\"Tick\":1,\"State\":\"A\"}", "Line 2")]
	[InlineData("{\"GoblinRun\":1,\"Seed\":1}\n{\"Tick\":5,\"State\":\"A\"}\n{\"Tick\":4,\"State\":\"A\"}", "back in time")]
	[InlineData("{\"GoblinRun\":1,\"Seed\":1}\n{\"Tick\":5}\n", "neither")]
	public void A_file_that_is_no_run_is_refused_with_the_reason(string text, string reason) =>
		Assert.Contains(reason, Assert.Throws<FormatException>(() => RunLog.Parse(text)).Message);

	[Fact]
	public void Nothing_is_written_for_a_game_opened_and_closed_again()
	{
		var lines = new List<string>();
		var sim = Simulation.NewWorld(1);
		var recorder = new RunRecorder(sim, lines.Add);
		sim.Advance(0.1);
		recorder.Update();
		recorder.Finish();
		Assert.Empty(lines);
	}

	[Fact]
	public void A_refused_command_is_not_recorded()
	{
		var lines = new List<string>();
		var sim = Simulation.NewWorld(1);
		_ = new RunRecorder(sim, lines.Add);
		Assert.Throws<ArgumentOutOfRangeException>(() => sim.Apply(new SetSpeed(3)));
		Assert.Empty(lines);
	}

	// A short run with something of everything, in frames of uneven length.
	static (Simulation Sim, string Text) Play(int seed)
	{
		var lines = new List<string>();
		var sim = Simulation.NewWorld(seed);
		var recorder = new RunRecorder(sim, lines.Add);
		sim.Apply(new PaintPile(0, 12, 18, 17, 21));
		sim.Apply(new PaintRoom(RoomKind.GrubPit, 0, 10, 12, 12, 13));
		sim.Apply(new Designate(DesignationKind.DigStairs, 0, 18, 16, 18, 16));
		var summoned = false;
		for (var frame = 0; sim.State.Tick < 1100; frame++)
		{
			switch (frame)
			{
				case 50: sim.Apply(new SetSpeed(4)); break;
				case 90: sim.Apply(new SetPaused(true)); sim.Apply(new Designate(DesignationKind.Dig, 1, 15, 14, 21, 18)); break;
				case 95: sim.Apply(new SetPaused(false)); break;
			}
			if (!summoned && sim.State.Tick > 400)
			{
				sim.Apply(new SummonHeroes());
				sim.Apply(new SetSpeed(4));
				summoned = true;
			}
			sim.Advance(frame % 4 == 0 ? 0.13 : 0.031);
			sim.DrainEvents();
			recorder.Update();
		}
		recorder.Finish();
		return (sim, string.Join('\n', lines));
	}
}
