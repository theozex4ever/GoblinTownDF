using System;
using System.IO;
using Godot;
using Goblins.Sim;

namespace AThousandGoblinsDeep;

/// <summary>
/// Where a run comes from and where it is written down. The game takes <c>--seed=123</c>, <c>--replay=file</c> and <c>--replay=last</c> after a
/// <c>--</c> on its command line; with neither, the clock picks the seed. Runs are written to <c>user://runs</c>, a line at a time as they are played.
/// </summary>
public static class RunFile
{
	const string Folder = "user://runs";
	const string Suffix = ".run.jsonl";

	/// <summary>The value of <c>--name=value</c> among the game's own arguments, or null.</summary>
	public static string? Argument(string[] arguments, string name)
	{
		foreach (var argument in arguments)
			if (argument.StartsWith($"--{name}=", StringComparison.Ordinal))
				return argument[(name.Length + 3)..];
		return null;
	}

	/// <summary>The seed asked for, or the clock's. Text that is no whole number is refused rather than replaced.</summary>
	public static int Seed(string[] arguments)
	{
		if (Argument(arguments, "seed") is not { } text)
			return (int)Time.GetUnixTimeFromSystem();
		return int.TryParse(text, out var seed) ? seed : throw new FormatException($"--seed takes a whole number, not '{text}'.");
	}

	/// <summary>Reads the run <c>--replay</c> names; <c>last</c> is the newest one written.</summary>
	public static RunLog Load(string name)
	{
		var path = name == "last" ? Newest() : name;
		return RunLog.Parse(File.ReadAllText(path));
	}

	static string Newest()
	{
		var folder = ProjectSettings.GlobalizePath(Folder);
		// Names begin with the date and time, so the last by name is the newest.
		var files = Directory.Exists(folder) ? Directory.GetFiles(folder, "*" + Suffix) : [];
		if (files.Length == 0)
			throw new FileNotFoundException($"No run has been recorded in {folder} yet.");
		Array.Sort(files, StringComparer.Ordinal);
		return files[^1];
	}

	/// <summary>A writer for a new run's lines. The file is made with its first line, and each line is on the disk before the next tick.</summary>
	public static Action<string> Writer(int seed)
	{
		var folder = ProjectSettings.GlobalizePath(Folder);
		var path = Path.Combine(folder, $"{DateTime.Now:yyyy-MM-dd-HHmmss}-seed-{seed}{Suffix}");
		var begun = false;
		var failed = false;
		return line =>
		{
			if (failed)
				return;
			try
			{
				if (!begun)
				{
					Directory.CreateDirectory(folder);
					GD.Print($"Recording this run to {path}");
				}
				begun = true;
				File.AppendAllText(path, line + "\n");
			}
			// A full or read-only disk costs the recording, never the game.
			catch (Exception error) when (error is IOException or UnauthorizedAccessException)
			{
				failed = true;
				GD.PushWarning($"This run is no longer being recorded: {error.Message}");
			}
		};
	}
}
