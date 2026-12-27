using System;
using System.Collections.Generic;
using System.IO;
using Godot;
using Goblins.Sim;

namespace AThousandGoblinsDeep;

/// <summary>
/// Checks a recorded run as the game shows it: the seed and replay arguments, a replay through the real Main that ends where the run ended, the
/// player's orders held back until then, and a file that is no run refused.
/// </summary>
public partial class ReplayChecks : Node
{
	const int RunTicks = 1100;

	int _scenarios;

	public override void _Ready()
	{
		var path = Path.Combine(Path.GetTempPath(), $"goblins-{System.Environment.ProcessId}.run.jsonl");
		try
		{
			SeedArgument();
			ReplayThroughMain(path);
			RefusedFiles(path);
			GD.Print($"Replay checks passed ({_scenarios} scenarios).");
			GetTree().Quit();
		}
		catch (Exception error)
		{
			GD.PushError(error.ToString());
			GetTree().Quit(1);
		}
		finally
		{
			File.Delete(path);
		}
	}

	void SeedArgument()
	{
		Expect(RunFile.Seed(["--seed=42"]) == 42, "a seed on the command line is used");
		Expect(Refuses(() => RunFile.Seed(["--seed=many"])), "a seed that is no number is refused");
		var main = AddMain("--seed=42");
		Expect(main.View.Sim.State.Seed == 42 && !main.Replaying, "Main starts the asked-for seed");
		Remove(main);
	}

	void ReplayThroughMain(string path)
	{
		var sim = Simulation.NewWorld(9);
		var lines = new List<string>();
		var recorder = new RunRecorder(sim, lines.Add);
		sim.Apply(new PaintPile(0, 12, 18, 17, 21));
		sim.Apply(new SummonHeroes());
		while (sim.State.Tick < RunTicks)
			sim.Advance(0.1);
		recorder.Finish();
		File.WriteAllText(path, string.Join('\n', lines));

		var main = AddMain($"--replay={path}");
		var state = main.View.Sim.State;
		Expect(main.Replaying && state.Seed == 9, "Main shows the recorded run");
		Press(main, Key.Key4);
		Expect(state.Speed == 4, "the watcher sets the speed");
		var heroes = state.HeroCount;
		Expect(heroes == HeroRules.PartySize, "the run's own orders are given");

		for (var frame = 0; main.Replaying && frame < RunTicks; frame++)
			main._Process(0.25);
		Expect(!main.Replaying && state.Paused, "a finished replay hands the warren over, paused");
		Expect(state.Tick >= RunTicks && state.Tick < RunTicks + 10, "the replay ends with the run");
		Remove(main);

		// An order in the middle of a replay is held back, or it would be another run from there.
		File.WriteAllText(path, RunLog.HeaderText(9) + "\n" + RunLog.LineText(new RunLogLine(500, State: "")));
		var empty = AddMain($"--replay={path}");
		Press(empty, Key.I);
		Expect(empty.View.Sim.State.HeroCount == 0, "a summons during a replay is held back");
		Remove(empty);
	}

	void RefusedFiles(string path)
	{
		File.WriteAllText(path, "not a run");
		Expect(Refuses(() => RunFile.Load(path)), "a file that is no run is refused");
		File.Delete(path);
		Expect(Refuses(() => RunFile.Load(path)), "a missing file is refused");
	}

	static bool Refuses(Action load)
	{
		try
		{
			load();
			return false;
		}
		catch (Exception error) when (error is FormatException or IOException)
		{
			return true;
		}
	}

	Main AddMain(string argument)
	{
		var main = new Main { Arguments = [argument] };
		AddChild(main);
		main.SetProcess(false);
		return main;
	}

	void Remove(Main main)
	{
		RemoveChild(main);
		main.QueueFree();
	}

	static void Press(Main main, Key key) => main._UnhandledKeyInput(new InputEventKey { Keycode = key, Pressed = true });

	void Expect(bool holds, string what)
	{
		_scenarios++;
		if (!holds)
			throw new InvalidOperationException($"Failed: {what}.");
	}
}
