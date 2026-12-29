using System.Text.Json;

namespace Goblins.Sim;

/// <summary>Saves: the whole sim state as JSON. A save plus the command log replays a run (ADR 0003).</summary>
public static class SimJson
{
	// Bump when the save layout or simulation rules change, including balance changes.
	const int RulesVersion = 1;

	public static string Serialize(Simulation sim)
	{
		// Keep save metadata out of SimState so it never changes a Run log fingerprint.
		var save = JsonSerializer.SerializeToNode(sim.State)!;
		save[nameof(RulesVersion)] = RulesVersion;
		return save.ToJsonString();
	}

	/// <summary>Throws <see cref="JsonException"/> for a save no sim could have written.</summary>
	public static Simulation Deserialize(string json)
	{
		using var save = JsonDocument.Parse(json);
		var root = save.RootElement;
		if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty(nameof(RulesVersion), out var version))
			throw new JsonException($"Invalid save: missing a rules version, expected {RulesVersion}.");
		if (version.ValueKind != JsonValueKind.Number || !version.TryGetInt32(out var number))
			throw new JsonException($"Invalid save: rules version must be an integer, expected {RulesVersion}.");
		Require(number == RulesVersion, $"Save has rules version {number}, expected {RulesVersion}.");

		var state = root.Deserialize<SimState>()
			?? throw new JsonException("Sim state was null.");
		Validate(state);
		return new Simulation(state);
	}

	static void Validate(SimState s)
	{
		Require(s.Tick >= 0, "Tick is negative.");
		Require(Simulation.IsValidSpeed(s.Speed), $"Speed {s.Speed} is not 1, 2 or 4.");
		Require(s.TickDebt >= 0 && s.TickDebt < 1, $"TickDebt {s.TickDebt} is outside [0, 1).");
		Require(s.Rng is not null, "Rng is missing.");

		Require(s.Width > 0 && s.Height > 0 && s.Depth > 0, "Map size must be positive.");
		var tiles = (long)s.Width * s.Height * s.Depth;
		Require(s.TileKinds is not null && s.TileKinds.LongLength == tiles, "TileKinds does not match the map size.");
		Require(s.TileMaterials is not null && s.TileMaterials.LongLength == tiles, "TileMaterials does not match the map size.");
		Require(s.Designations is not null && s.Designations.LongLength == tiles, "Designations does not match the map size.");
		Require(s.DigProgress is not null && s.DigProgress.LongLength == tiles, "DigProgress does not match the map size.");
		Require(s.TileItems is not null && s.TileItems.LongLength == tiles * SimState.CountedMaterials, "TileItems does not match the map size.");
		Require(s.Piles is not null && s.Piles.LongLength == tiles, "Piles does not match the map size.");
		for (var tile = 0; tile < s.Piles!.Length; tile++)
		{
			Require(s.Piles[tile] <= 1, $"Tile {tile} has Pile flag {s.Piles[tile]}.");
			Require(s.Piles[tile] == 0 || s.KindAt(tile) == TileKind.Floor, $"Tile {tile} is a Pile but not Floor.");
		}
		Require(s.Rooms is not null && s.Rooms.LongLength == tiles, "Rooms does not match the map size.");
		Require(s.FarmUnspawned is not null && s.FarmUnspawned.LongLength == tiles, "FarmUnspawned does not match the map size.");
		Require(s.FarmTicks is not null && s.FarmTicks.LongLength == tiles, "FarmTicks does not match the map size.");
		// Rooms holds every Room but the Pile, which Piles keeps; a tile holds one Room.
		for (var tile = 0; tile < s.Rooms!.Length; tile++)
		{
			var room = (RoomKind)s.Rooms[tile];
			Require(room is RoomKind.None or RoomKind.GrubPit or RoomKind.SleepingHeap or RoomKind.FungusFarm or RoomKind.Brewery, $"Tile {tile} has unknown Room {s.Rooms[tile]}.");
			Require(room != RoomKind.FungusFarm || tile / (s.Width * s.Height) >= ProductionRules.FungusFarmMinZ, $"Tile {tile} is a {room} on the Surface.");
			Require(room == RoomKind.None || s.KindAt(tile) == TileKind.Floor, $"Tile {tile} is a {room} but not Floor.");
			Require(room == RoomKind.None || s.Piles[tile] == 0, $"Tile {tile} is both a Pile and a {room}.");
			Require(s.FarmUnspawned![tile] <= FarmSystem.YieldPerTend(room), $"Tile {tile} has {s.FarmUnspawned[tile]} units to spawn, past the {FarmSystem.YieldPerTend(room)} a {room} yields.");
			Require(s.FarmTicks![tile] == 0 || s.FarmTicks[tile] < FarmSystem.SpawnTicks(room), $"Tile {tile} has spawn ticks {s.FarmTicks[tile]}, past the {FarmSystem.SpawnTicks(room)} of a {room}.");
			Require(s.FarmTicks[tile] == 0 || s.FarmUnspawned[tile] > 0, $"Tile {tile} counts spawn ticks with nothing to spawn.");
		}
		foreach (var count in s.TileItems!)
			Require(count >= 0, $"Item count {count} is negative.");
		// No save is migrated: a Pile tile over capacity is rejected, while loose items are uncapped.
		for (var tile = 0; tile < s.Piles.Length; tile++)
			Require(s.Piles[tile] == 0 || !PileRules.IsOverCapacity(s, tile), $"Pile tile {tile} holds more than {SimState.PileCapacity} units of a material.");
		foreach (var kind in s.TileKinds!)
			Require(Enum.IsDefined((TileKind)kind), $"Unknown tile kind {kind}.");
		foreach (var material in s.TileMaterials!)
			Require(Enum.IsDefined((Material)material), $"Unknown material {material}.");

		for (var tile = 0; tile < s.Designations!.Length; tile++)
		{
			var designation = s.Designations[tile];
			Require(Enum.IsDefined((DesignationKind)designation), $"Unknown designation {designation}.");
			if (designation != (byte)DesignationKind.None)
			{
				var digTicks = MaterialRules.DigTicks(s.MaterialAt(tile));
				Require(TileRules.CanDesignate((DesignationKind)designation, s.KindAt(tile)) && digTicks > 0,
					$"Tile {tile} is designated but cannot be dug.");
				Require(s.DigProgress![tile] < digTicks, $"Tile {tile} has dig progress {s.DigProgress![tile]}, past its dig time.");
			}
			else
				Require(s.DigProgress![tile] == 0, $"Tile {tile} has dig progress but no designation.");
		}

		ValidateSpikes(s);
		Require(s.GuardPosts is not null && s.GuardPosts.LongLength == tiles, "Guard Posts do not match the map size.");
		for (var tile = 0; tile < tiles; tile++)
			Require(s.GuardPosts![tile] == 0 || s.GuardPosts[tile] == 1 && TileRules.IsWalkable(s.KindAt(tile)),
				$"Invalid Guard Post on tile {tile}.");
		Require(s.GuardAssignmentTick >= 0 && s.GuardAssignmentTick <= s.Tick + GuardRules.AssignmentTicks, "Invalid Guard Post assignment tick.");

		// The capacity grows with the goblins born and never shrinks; every goblin array holds the same number.
		var capacity = s.GoblinX?.Length ?? 0;
		Require(capacity >= SimState.InitialGoblinCapacity, $"Goblin arrays hold {capacity}, under the {SimState.InitialGoblinCapacity} a world starts with.");
		Require(s.GoblinCount >= 0 && s.GoblinCount <= capacity, $"GoblinCount {s.GoblinCount} is outside 0..{capacity}.");
		bool Sized(Array? array) => array?.Length == capacity;
		Require(Sized(s.GoblinX)
			&& Sized(s.GoblinY)
			&& Sized(s.GoblinZ)
			&& Sized(s.GoblinRole)
			&& Sized(s.GoblinTask)
			&& Sized(s.GoblinJobTile)
			&& Sized(s.GoblinStepTicks)
			&& Sized(s.GoblinWanderTile)
			&& Sized(s.GoblinWanderTicks)
			&& Sized(s.GoblinCarry)
			&& Sized(s.GoblinWorkTicks)
			&& Sized(s.GoblinGrub)
			&& Sized(s.GoblinGrog)
			&& Sized(s.GoblinSleep)
			&& Sized(s.GoblinChaos)
			&& Sized(s.GoblinActCooldown)
			&& Sized(s.GoblinFightPartner)
			&& Sized(s.GoblinFightTicks)
			&& Sized(s.GoblinTheftDestination)
			&& Sized(s.GoblinTheftSupply)
			&& Sized(s.GoblinHealth)
			&& Sized(s.GoblinDead)
			&& Sized(s.GoblinCorpse)
			&& Sized(s.GoblinGuardPost)
			&& Sized(s.GoblinHitTicks)
			&& Sized(s.GoblinHeroTarget),
			$"Goblin arrays must hold {capacity} entries each.");
		for (var g = 0; g < s.GoblinCount; g++)
		{
			Require(s.GoblinX![g] >= 0 && s.GoblinX[g] < s.Width
				&& s.GoblinY[g] >= 0 && s.GoblinY[g] < s.Height
				&& s.GoblinZ[g] >= 0 && s.GoblinZ[g] < s.Depth,
				$"Goblin {g} is off the map.");
			Require(Enum.IsDefined((Role)s.GoblinRole[g]), $"Goblin {g} has unknown role {s.GoblinRole[g]}.");
			Require(s.GoblinGrub[g] <= NeedRules.MeterMax, $"Goblin {g} has Grub meter {s.GoblinGrub[g]}, past {NeedRules.MeterMax}.");
			Require(s.GoblinGrog[g] <= NeedRules.MeterMax, $"Goblin {g} has Grog meter {s.GoblinGrog[g]}, past {NeedRules.MeterMax}.");
			Require(s.GoblinSleep[g] <= NeedRules.MeterMax, $"Goblin {g} has Sleep meter {s.GoblinSleep[g]}, past {NeedRules.MeterMax}.");
			Require(s.GoblinChaos[g] <= ChaosRules.Max, $"Goblin {g} has Chaos {s.GoblinChaos[g]}, past {ChaosRules.Max}.");
			Require(s.GoblinActCooldown[g] <= ChaosRules.CooldownTicks, $"Goblin {g} has a cooldown of {s.GoblinActCooldown[g]}, past {ChaosRules.CooldownTicks}.");
			// ---- Health and death
			Require(s.GoblinGuardPost[g] >= -1 && s.GoblinGuardPost[g] < tiles, $"Goblin {g} has an invalid Guard Post.");
			Require(s.GoblinCorpse[g] <= s.GoblinDead[g], $"Goblin {g} has an invalid corpse flag.");
			Require(s.GoblinDead[g] <= 1, $"Goblin {g} has dead flag {s.GoblinDead[g]}.");
			var most = HealthRules.MaxOf((Role)s.GoblinRole[g]);
			Require(s.GoblinDead[g] == 0 ? s.GoblinHealth[g] >= 1 && s.GoblinHealth[g] <= most : s.GoblinHealth[g] == 0,
				s.GoblinDead[g] == 0 ? $"Goblin {g} has Health {s.GoblinHealth[g]}, outside 1 to {most}." : $"Goblin {g} is dead with Health {s.GoblinHealth[g]}.");
		}

		Require(s.PartyGoblinDeaths >= 0 && s.PartyGoblinDeaths <= s.GoblinCount && s.PartyLootSpilled >= 0 && s.PartyLootSpilled <= HeroRules.SackCapacity,
			"Invalid invasion totals.");
		ValidateHeroes(s);
		ValidateCombat(s);
		ValidateNerve(s);

		// The structure is sound, so the Task rules can read it.
		if (GoblinTasks.FindViolation(s) is { } violation)
			Require(false, violation);
	}

	// Reads the tiles and Rooms, so it runs once they have passed.
	static void ValidateSpikes(SimState s)
	{
		Require(s.Spikes?.Length == s.TileKinds.Length, "Spikes does not match the map size.");
		for (var tile = 0; tile < s.Spikes!.Length; tile++)
		{
			var spike = s.SpikeAt(tile);
			Require(Enum.IsDefined(spike), $"Tile {tile} has unknown Spike state {s.Spikes[tile]}.");
			if (spike == SpikeState.None)
				continue;
			Require(s.KindAt(tile) == TileKind.Floor, $"Tile {tile} has a Spike but is not Floor.");
			Require(s.RoomAt(tile) == RoomKind.None, $"Tile {tile} has both a Spike and a {s.RoomAt(tile)}.");
		}
	}

	// Reads the tiles, so it runs once they have passed.
	static void ValidateHeroes(SimState s)
	{
		Require(s.HeroCount is 0 or HeroRules.PartySize, $"HeroCount {s.HeroCount} is neither 0 nor one Party of {HeroRules.PartySize}.");
		Require(s.HeroTile?.Length == s.HeroCount
			&& s.HeroClass?.Length == s.HeroCount
			&& s.HeroHealth?.Length == s.HeroCount
			&& s.HeroState?.Length == s.HeroCount
			&& s.HeroStepTicks?.Length == s.HeroCount
			&& s.HeroSackGrog?.Length == s.HeroCount
			&& s.HeroSackGrub?.Length == s.HeroCount
			&& s.HeroLootTicks?.Length == s.HeroCount,
			$"Hero arrays must hold {s.HeroCount} entries.");
		Require(Enum.IsDefined(s.PartyEdge), $"Unknown map edge {s.PartyEdge}.");
		Require(s.PartyArrivalTick >= 0 && s.PartyArrivalTick <= s.Tick, $"PartyArrivalTick {s.PartyArrivalTick} is outside 0..{s.Tick}.");
		// Until a Party comes, its arrival and edge are as a new world leaves them.
		Require(s.HeroCount > 0 || (s.PartyArrivalTick == 0 && s.PartyEdge == default), "There is no Party, but it has an arrival tick or an edge.");
		ValidateArrival(s);
		for (var h = 0; h < s.HeroCount; h++)
		{
			var tile = s.HeroTile![h];
			Require(tile >= 0 && tile < s.TileKinds.Length, $"Hero {h} is off the map.");
			Require(TileRules.IsWalkable(s.KindAt(tile)), $"Hero {h} is not on an open tile.");
			Require(s.HeroClass![h] == HeroRules.PartyClasses[h], $"Hero {h} has class {s.HeroClass[h]}, not the {(HeroClass)HeroRules.PartyClasses[h]} a Party has there.");
			var heroClass = (HeroClass)s.HeroClass[h];
			var health = s.HeroHealth![h];
			Require(health <= HealthRules.MaxOf(heroClass), $"Hero {h} has Health {health}, past {HealthRules.MaxOf(heroClass)}.");
			var state = (HeroState)s.HeroState![h];
			Require(Enum.IsDefined(state), $"Hero {h} has unknown state {s.HeroState[h]}.");
			Require(state == HeroState.Downed == (health == 0), $"Hero {h} is {state} with Health {health}.");
			Require(state != HeroState.Gone || HeroSystem.IsOnEdge(s, tile, s.PartyEdge), $"Hero {h} has left, but not by the Party's edge.");
			Require(s.HeroStepTicks![h] < GoblinTasks.WalkTicksPerTile, $"Hero {h} has step ticks {s.HeroStepTicks[h]}, past a step.");

			// ---- The sack. A Gone Rogue keeps what it left with; a Downed one holds its sack until the next tick spills it.
			var sack = s.SackTotal(h);
			var loot = s.HeroLootTicks![h];
			Require(heroClass == HeroClass.Rogue || (sack == 0 && loot == 0), $"Hero {h} is a {heroClass} but has a sack.");
			Require(sack <= HeroRules.SackCapacity, $"Hero {h} has {sack} units in its sack, past {HeroRules.SackCapacity}.");
			Require(sack < HeroRules.SackCapacity || state != HeroState.Visiting, $"Hero {h} has a full sack and is still visiting.");
			Require(loot <= HeroRules.LootTicks, $"Hero {h} has loot ticks {loot}, past {HeroRules.LootTicks}.");
			Require(loot == 0 || state == HeroState.Visiting, $"Hero {h} is {state} but looting.");
		}
	}

	// The warning comes before the arrival, and no run goes past either without it.
	static void ValidateArrival(SimState s)
	{
		var warning = s.PartyWarningTick;
		Require(warning >= 0 && warning <= s.Tick && warning <= HeroRules.WarningDeadline,
			$"PartyWarningTick {warning} is outside 0..{Math.Min(s.Tick, HeroRules.WarningDeadline)}.");
		// The latest tick the Party can have come on: before the deadline's warning, or when its warning runs out.
		var latest = warning == 0 ? HeroRules.WarningDeadline - 1 : warning + HeroRules.WarningTicks;
		if (s.HeroCount == 0)
			Require(warning == 0 ? s.Tick <= latest : s.Tick < latest, $"Tick {s.Tick} has passed with no {(warning == 0 ? "warning" : "Party")}.");
		else
			Require(s.PartyArrivalTick >= warning && s.PartyArrivalTick <= latest, $"PartyArrivalTick {s.PartyArrivalTick} does not fit a warning at {warning}.");
	}

	// Runs once the Heroes have passed, so HeroCount is a Party's or 0.
	static void ValidateCombat(SimState s)
	{
		Require(s.HeroHitTicks?.Length == s.HeroCount, $"HeroHitTicks must hold {s.HeroCount} entries.");
		for (var h = 0; h < s.HeroCount; h++)
			Require(s.HeroHitTicks![h] <= HealthRules.HitTicks, $"Hero {h} waits {s.HeroHitTicks[h]} ticks to hit, past {HealthRules.HitTicks}.");
		// Every Role fights, a Brute Attacking and a Grunt Cornered, so any goblin may wait on the timer, but only once there is a Party to have hit.
		for (var g = 0; g < s.GoblinCount; g++)
		{
			Require(s.GoblinHitTicks[g] <= HealthRules.HitTicks, $"Goblin {g} waits {s.GoblinHitTicks[g]} ticks to hit, past {HealthRules.HitTicks}.");
			Require(s.HeroCount > 0 || s.GoblinHitTicks[g] == 0, $"Goblin {g} waits to hit again, but there is no Party to have hit.");
		}
	}

	// Runs once the Heroes have passed, as above.
	static void ValidateNerve(SimState s)
	{
		Require(s.HeroNerve?.Length == s.HeroCount && s.HeroHealTicks?.Length == s.HeroCount,
			$"HeroNerve and HeroHealTicks must hold {s.HeroCount} entries each.");
		for (var h = 0; h < s.HeroCount; h++)
		{
			var nerve = s.HeroNerve![h];
			Require(nerve <= NerveRules.Max, $"Hero {h} has Nerve {nerve}, past {NerveRules.Max}.");
			Require(nerve > 0 || (HeroState)s.HeroState[h] != HeroState.Visiting, $"Hero {h} has no Nerve left and is still visiting.");
			var beat = s.HeroHealTicks![h];
			Require(beat < HealthRules.ClericHealTicks, $"Hero {h} has heal ticks {beat}, past {HealthRules.ClericHealTicks}.");
			Require(beat == 0 || (HeroClass)s.HeroClass[h] == HeroClass.Cleric, $"Hero {h} is no Cleric but has heal ticks.");
		}
	}

	static void Require(bool condition, string message)
	{
		if (!condition)
			throw new JsonException($"Invalid save: {message}");
	}
}
