# Soak

Plays the headless sim with scripted players over many seeds and prints what came of it: when the Party arrives, who dies, whether a Hero is routed, whether the loot gets away, how much Chaos there is before and after. About half a minute for the defaults.

```bash
dotnet run -c Release --project tools/soak
dotnet run -c Release --project tools/soak -- --seeds=100 --player=food
```

To watch one of the runs in the game:

```bash
dotnet run -c Release --project tools/soak -- --player=spikes --seed=7 --record=/tmp/seven.run.jsonl
godot-mono --path game -- --replay=/tmp/seven.run.jsonl
```

The players are in [`Players.cs`](Players.cs). They follow a fixed plan and never react, so the numbers compare two sets of rules; they do not say whether the game is fun. That is the [fun check](../../docs/playtests/). Run the soak before and after changing any number of P5.
