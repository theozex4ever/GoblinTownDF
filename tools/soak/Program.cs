using Goblins.Sim;
using Goblins.Soak;

// Plays many seeds with each scripted player and prints what came of them. See README.md.
var options = args.Where(a => a.StartsWith("--") && a.Contains('=')).ToDictionary(a => a[2..a.IndexOf('=')], a => a[(a.IndexOf('=') + 1)..]);
if (options.Count != args.Length || options.Keys.Except(["seeds", "ticks", "player", "seed", "record"]).Any())
{
	Console.Error.WriteLine("Usage: dotnet run -c Release --project tools/soak -- [--seeds=40] [--ticks=14000] [--player=NAME] [--seed=N --player=NAME --record=FILE]");
	foreach (var p in Player.All)
		Console.Error.WriteLine($"  {p.Name,-10} {p.About}");
	return 2;
}
int Number(string name, int otherwise) => options.TryGetValue(name, out var text) ? int.Parse(text) : otherwise;
var seeds = Number("seeds", 40);
var ticks = Number("ticks", 14_000);
var players = options.TryGetValue("player", out var wanted) ? Player.All.Where(p => p.Name == wanted).ToArray() : Player.All;
if (players.Length == 0)
{
	Console.Error.WriteLine($"No player is called {wanted}. There are: {string.Join(", ", Player.All.Select(p => p.Name))}.");
	return 2;
}

if (options.TryGetValue("record", out var file))
{
	using var log = new StreamWriter(file);
	RunResult.Play(players[0], Number("seed", 1), ticks, line => log.Write(line + "\n"));
	Console.WriteLine($"Recorded {players[0].Name}, seed {Number("seed", 1)}. Watch it: godot-mono --path game -- --replay={Path.GetFullPath(file)}");
	return 0;
}

var results = players.Select(_ => new RunResult[seeds]).ToArray();
Parallel.For(0, players.Length * seeds, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount - 4) },
	i => results[i / seeds][i % seeds] = RunResult.Play(players[i / seeds], i % seeds + 1, ticks));

Console.WriteLine($"{seeds} seeds, {ticks:N0} ticks each. Averages per run unless it says runs.\n");
Row("", p => p.Name);
Stat("arrival, median tick", r => Median(r, x => x.Arrival), "F0");
Stat("invasion, ticks", r => r.Average(x => x.Gone == 0 ? ticks - x.Arrival : x.Gone - x.Arrival), "F0");
Stat("Grunts dead of 5", r => r.Average(x => x.GruntsDead));
Stat("Brutes dead of 2", r => r.Average(x => x.BrutesDead));
Stat("  by a Spike", r => r.Average(x => x.DeadBySpike));
Stat("runs, nobody died", r => Share(r, x => x.GruntsDead + x.BrutesDead == 0), "P0");
Stat("runs, all died", r => Share(r, x => x.Alive == 0), "P0");
Stat("Heroes Downed of 3", r => r.Average(x => x.HeroesDowned));
Stat("Heroes on a Spike", r => r.Average(x => x.HeroesSpiked));
Stat("runs with a rout", r => Share(r, x => x.HeroesRouted > 0), "P0");
Stat("lowest Nerve, median", r => Median(r, x => x.LowestNerve), "F0");
Stat("runs, loot escaped", r => Share(r, x => x.LootOut > 0), "P0");
Stat("fleeing on a shared tile", r => r.Sum(x => x.SharedFleeTicks) / Math.Max(1.0, r.Sum(x => x.FleeTicks)), "P0");
Stat("Chaos before / 100", r => r.Average(x => x.ChaosBefore), "F1");
Stat("Chaos after / 100", r => r.Average(x => x.ChaosAfter), "F1");
Stat("acting out, before", r => r.Average(x => x.ActsBefore), "F1");
Stat("acting out, after", r => r.Average(x => x.ActsAfter), "F1");
Stat("time hauling", r => r.Sum(x => x.HaulTicks) / (double)r.Sum(x => x.GoblinTicks), "P0");
Stat("time digging", r => r.Sum(x => x.DigTicks) / (double)r.Sum(x => x.GoblinTicks), "P1");
return 0;

double Median(RunResult[] runs, Func<RunResult, long> of) => runs.Select(of).Order().ElementAt(runs.Length / 2);
double Share(RunResult[] runs, Func<RunResult, bool> of) => runs.Count(of) / (double)runs.Length;
void Stat(string name, Func<RunResult[], double> of, string format = "F2")
{
	var i = 0;
	Row(name, _ => of(results[i++]).ToString(format, System.Globalization.CultureInfo.InvariantCulture));
}
void Row(string name, Func<Player, string> cell) => Console.WriteLine($"{name,-26}{string.Concat(players.Select(p => $"{cell(p),12}"))}");
