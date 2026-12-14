using System.Collections.Generic;
using Goblins.Sim;

namespace AThousandGoblinsDeep;

/// <summary>One Hero on an inspected tile: its class, what it is after in plain words, and its Health.</summary>
public readonly record struct HeroReading(HeroClass Class, string Title, string Goal, int Health, int MaxHealth);

/// <summary>Reads the Heroes under the cursor for the Inspector. Reads sim state; never writes it.</summary>
public static class HeroReadings
{
	/// <summary>Every Hero still on the map and on the tile, in index order.</summary>
	public static IReadOnlyList<HeroReading> At(SimState s, int tile)
	{
		var heroes = new List<HeroReading>();
		for (var h = 0; h < s.HeroCount; h++)
		{
			if (s.HeroTile[h] != tile || (HeroState)s.HeroState[h] == HeroState.Gone)
				continue;
			var heroClass = (HeroClass)s.HeroClass[h];
			heroes.Add(new HeroReading(heroClass, $"{heroClass}, Hero", GoalWords(s, h), s.HeroHealth[h], HeroRules.MaxHealth(heroClass)));
		}
		return heroes;
	}

	/// <summary>A Hero's goal in plain words; once it is Leaving or Downed, that instead.</summary>
	public static string GoalWords(SimState s, int hero) => (HeroState)s.HeroState[hero] switch
	{
		HeroState.Downed => "Downed. Staying exactly where it fell, very heroically.",
		HeroState.Leaving => "Going home the way it came, calling this a victory.",
		_ => (HeroClass)s.HeroClass[hero] switch
		{
			HeroClass.Knight => "Seeking the nearest goblin, to be noble at it.",
			HeroClass.Rogue => "Eyeing the fattest Pile of Grub and Grog.",
			_ => ClericGoalWords(s, hero),
		},
	};

	static string ClericGoalWords(SimState s, int hero)
	{
		var target = HeroSystem.ClericTarget(s);
		if (target < 0)
			return "Looking for a Knight to stand behind.";
		if (target == hero)
			return "Standing still, being the most hurt of all.";
		var followed = (HeroClass)s.HeroClass[target];
		return s.HeroHealth[target] < HeroRules.MaxHealth(followed)
			? $"Hurrying after the {followed}, who is hurt."
			: $"Trailing the {followed}, in case of bruises.";
	}
}
