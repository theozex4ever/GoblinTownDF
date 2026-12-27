using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Goblins.Sim;

/// <summary>One line of a <see cref="RunLog"/> after its first: a Command, or a fingerprint of the state, and the tick it belongs to.</summary>
public sealed record RunLogLine(
	long Tick,
	[property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Command? Do = null,
	[property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? State = null);

/// <summary>
/// A whole run as text: the seed, then every Command with the tick it was taken on (ADR 0003). One JSON object a line, only ever added to,
/// so a run that ends in a crash is still there up to its last line. In between lie fingerprints of the state, by which a replay on a
/// build with other rules can tell where it stopped being the same run.
/// </summary>
public sealed class RunLog
{
	/// <summary>The format this build writes, and the only one it reads.</summary>
	public const int Format = 1;
	/// <summary>Ticks between two fingerprints.</summary>
	public const int FingerprintTicks = 1000;

	static readonly JsonSerializerOptions Options = new() { Converters = { new JsonStringEnumConverter() } };

	sealed record Header(int GoblinRun, int Seed);

	RunLog(int seed, IReadOnlyList<RunLogLine> lines) => (Seed, Lines) = (seed, lines);

	public int Seed { get; }

	/// <summary>Every line after the first, in the order the run wrote them, so by tick.</summary>
	public IReadOnlyList<RunLogLine> Lines { get; }

	/// <summary>The last tick the log knows of.</summary>
	public long EndTick => Lines.Count == 0 ? 0 : Lines[^1].Tick;

	public static string HeaderText(int seed) => JsonSerializer.Serialize(new Header(Format, seed), Options);

	public static string LineText(RunLogLine line) => JsonSerializer.Serialize(line, Options);

	/// <summary>
	/// Reads a log. A last line cut short, as a crash leaves it, is dropped; anything else that is not a run of this build's
	/// <see cref="Format"/> is a <see cref="FormatException"/> that says which line is wrong.
	/// </summary>
	public static RunLog Parse(string text)
	{
		var rows = text.Split('\n');
		var header = Read<Header>(rows[0], 1);
		if (header.GoblinRun != Format)
			throw new FormatException(header.GoblinRun == 0
				? "This is not a recorded run."
				: $"This run is in format {header.GoblinRun}, and this build reads format {Format}.");

		var lines = new List<RunLogLine>();
		for (var i = 1; i < rows.Length; i++)
		{
			if (string.IsNullOrWhiteSpace(rows[i]))
				continue;
			RunLogLine line;
			try
			{
				line = Read<RunLogLine>(rows[i], i + 1);
			}
			catch (FormatException) when (i == rows.Length - 1)
			{
				break;
			}
			if (line.Tick < 0 || lines.Count > 0 && line.Tick < lines[^1].Tick)
				throw new FormatException($"Line {i + 1} goes back in time, to tick {line.Tick}.");
			if (line.Do is null == line.State is null)
				throw new FormatException($"Line {i + 1} holds neither one Command nor one fingerprint.");
			lines.Add(line);
		}
		return new RunLog(header.Seed, lines);
	}

	static T Read<T>(string row, int number) where T : class
	{
		try
		{
			return JsonSerializer.Deserialize<T>(row, Options) ?? throw new FormatException($"Line {number} is empty.");
		}
		// NotSupportedException is how a Command with no name, or an unknown one, is refused.
		catch (Exception error) when (error is JsonException or NotSupportedException)
		{
			throw new FormatException($"Line {number} cannot be read: {error.Message}", error);
		}
	}

	/// <summary>
	/// A short fingerprint of everything the rules decide. Speed, pause and the part of a tick a frame still owes are left out: they are how fast the
	/// run is watched, and a replay may be watched at another speed.
	/// </summary>
	public static string Fingerprint(SimState state)
	{
		var node = JsonSerializer.SerializeToNode(state)!.AsObject();
		node.Remove(nameof(SimState.Speed));
		node.Remove(nameof(SimState.Paused));
		node.Remove(nameof(SimState.TickDebt));
		return Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(node.ToJsonString())))[..16];
	}
}

/// <summary>
/// Writes a run down as it is played. It hears every Command from the sim itself, and hands each line to <paramref name="write"/>, which must
/// put it somewhere at once. Nothing is written before there is something to say, so a game opened and closed again leaves no log.
/// </summary>
public sealed class RunRecorder
{
	readonly Simulation _sim;
	readonly Action<string> _write;
	bool _begun;
	long _fingerprinted;

	/// <summary>Records <paramref name="sim"/> from now on. It must be a new world, since a log starts at tick 0.</summary>
	public RunRecorder(Simulation sim, Action<string> write)
	{
		if (sim.State.Tick != 0)
			throw new ArgumentException("A run is recorded from its first tick.", nameof(sim));
		(_sim, _write) = (sim, write);
		sim.CommandApplied += command => Add(new RunLogLine(sim.State.Tick, Do: command));
	}

	/// <summary>Call after each frame's ticks: adds a fingerprint when one is due.</summary>
	public void Update()
	{
		if (_sim.State.Tick - _fingerprinted >= RunLog.FingerprintTicks)
			AddFingerprint();
	}

	/// <summary>Call when the run is closed, so that the log knows how long it was. A run that wrote nothing stays unwritten.</summary>
	public void Finish()
	{
		if (_begun)
			AddFingerprint();
	}

	void AddFingerprint()
	{
		_fingerprinted = _sim.State.Tick;
		Add(new RunLogLine(_sim.State.Tick, State: RunLog.Fingerprint(_sim.State)));
	}

	void Add(RunLogLine line)
	{
		if (!_begun)
			_write(RunLog.HeaderText(_sim.State.Seed));
		_begun = true;
		_write(RunLog.LineText(line));
	}
}

/// <summary>
/// Plays a <see cref="RunLog"/> back into a new world. Each Command lands on the tick the run took it on, whatever the frames are like. The run's own
/// speed and pauses are skipped, so the watcher's are free, unless <paramref name="withTime"/> asks for them.
/// </summary>
public sealed class RunReplay
{
	readonly RunLog _log;
	readonly bool _withTime;
	int _next;

	public RunReplay(RunLog log, bool withTime = false)
	{
		(_log, _withTime) = (log, withTime);
		Sim = Simulation.NewWorld(log.Seed);
		Sim.BeforeTick = Feed;
		Feed();
	}

	public Simulation Sim { get; }

	/// <summary>The last tick of the recorded run.</summary>
	public long EndTick => _log.EndTick;

	/// <summary>True once the run's last tick is reached and all it held has been applied.</summary>
	public bool Done => _next >= _log.Lines.Count;

	/// <summary>The first tick whose fingerprint did not match, or -1. After it, this is a different run: the rules have changed since it was recorded.</summary>
	public long DivergedAt { get; private set; } = -1;

	/// <summary>Applies everything the run did on the tick the sim now stands on. The sim calls this before every tick; call it after a frame too, for the last one.</summary>
	public void Feed()
	{
		while (_next < _log.Lines.Count && _log.Lines[_next].Tick <= Sim.State.Tick)
		{
			var line = _log.Lines[_next++];
			if (line.State is not null)
			{
				if (DivergedAt < 0 && RunLog.Fingerprint(Sim.State) != line.State)
					DivergedAt = line.Tick;
			}
			else if (_withTime || line.Do is not (SetSpeed or SetPaused))
				Sim.Apply(line.Do!);
		}
	}

	/// <summary>Runs the rest of the log at once, tick by tick, and leaves the sim on its last tick.</summary>
	public void RunToEnd()
	{
		while (!Done)
		{
			Sim.Step();
			Feed();
		}
	}
}
