using System.Collections.Generic;
using Goblins.Sim;

namespace AThousandGoblinsDeep;

/// <summary>One Hero on an inspected tile: its class, what it is after in plain words, its Health and its Nerve.</summary>
public readonly record struct HeroReading(HeroClass Class, string Title, string Goal, int Health, int MaxHealth)
{
	/// <summary>The Hero's index, which picks the sprite in its portrait.</summary>
	public int Index { get; init; }

	/// <summary>Nerve left, of <see cref="NerveRules.Max"/>.</summary>
	public int Nerve { get; init; }

	/// <summary>What the sack holds, for the Rogue; empty for a Hero that has none.</summary>
	public string Sack { get; init; } = "";

	/// <summary>The words of the Hero's live Event icon, or null when it has none.</summary>
	public IncidentReading? Incident { get; init; }
}

/// <summary>Reads the Heroes under the cursor for the Inspector. Reads sim state; never writes it.</summary>
public static class HeroReadings
{
	/// <summary>Every Hero still on the map and on the tile, in index order, each with the words of its live Event icon in <paramref name="icons"/>.</summary>
	public static IReadOnlyList<HeroReading> At(SimState s, int tile, EventIconBoard? icons = null)
	{
		var heroes = new List<HeroReading>();
		for (var h = 0; h < s.HeroCount; h++)
		{
			if (s.HeroTile[h] != tile || (HeroState)s.HeroState[h] == HeroState.Gone)
				continue;
			var heroClass = (HeroClass)s.HeroClass[h];
			heroes.Add(new HeroReading(heroClass, $"{heroClass}, Hero", GoalWords(s, h), s.HeroHealth[h], HealthRules.MaxOf(heroClass))
			{
				Index = h,
				Nerve = s.HeroNerve[h],
				Sack = heroClass == HeroClass.Rogue ? SackWords(s, h) : "",
				Incident = icons?.OfHero(h) is { } icon ? new IncidentReading(icon.Kind, icon.Caption, icon.Line) : null,
			});
		}
		return heroes;
	}

	/// <summary>A Hero's goal in plain words; once it is Leaving, fleeing or Downed, that instead.</summary>
	public static string GoalWords(SimState s, int hero) => (HeroState)s.HeroState[hero] switch
	{
		HeroState.Downed => "Downed. Staying exactly where it fell, very heroically.",
		HeroState.Leaving when HeroSystem.IsRouted(s, hero) => "Fleeing home alone, having remembered something urgent.",
		HeroState.Leaving => "Going home the way it came, calling this a victory.",
		_ => (HeroClass)s.HeroClass[hero] switch
		{
			HeroClass.Knight => "Seeking the nearest goblin, to be noble at it.",
			HeroClass.Rogue => s.HeroLootTicks[hero] > 0 ? "Filling its sack, with the air of one collecting a debt." : "Eyeing the fattest Pile of Grub and Grog.",
			_ => ClericGoalWords(s, hero),
		},
	};

	static string SackWords(SimState s, int rogue) => s.SackTotal(rogue) == 0
		? "Sack: nothing in it, though not for want of hope."
		: $"Sack: {s.HeroSackGrog[rogue]} Grog and {s.HeroSackGrub[rogue]} Grub, out of {HeroRules.SackCapacity}.";

	static string ClericGoalWords(SimState s, int hero)
	{
		var target = HeroSystem.ClericTarget(s);
		if (target < 0)
			return "Looking for a Knight to stand behind.";
		if (target == hero)
			return "Standing still, being the most hurt of all.";
		var followed = (HeroClass)s.HeroClass[target];
		return s.HeroHealth[target] < HealthRules.MaxOf(followed)
			? $"Hurrying after the {followed}, who is hurt."
			: $"Trailing the {followed}, in case of bruises.";
	}
}
