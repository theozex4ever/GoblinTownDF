using System;
using System.Collections.Generic;
using Goblins.Sim;

namespace AThousandGoblinsDeep;

/// <summary>One live Event icon: the goblin or Hero it shows over (or, for a trap, the tile it shows at), its kind, the words the hover shows with it, and how long it has left.</summary>
public sealed class EventIcon
{
	/// <summary>The goblin the icon shows over; -1 for an icon over a Hero or at a tile.</summary>
	public required int Goblin { get; init; }
	/// <summary>The tile a trap's icon shows at, whose <see cref="Goblin"/> is -1; -1 for an icon over a goblin or a Hero.</summary>
	public int Tile { get; init; } = -1;
	/// <summary>The Hero the icon shows over, whose <see cref="Goblin"/> is -1; -1 for an icon over a goblin or at a tile.</summary>
	public int Hero { get; init; } = -1;
	public required EventIconKind Kind { get; init; }
	public required string Caption { get; set; }
	public required string Line { get; init; }
	public double Remaining { get; set; }
}

/// <summary>
/// The live Event icons, presentation of the sim's incident events. An icon is born from a sim event (<see cref="Observe"/>), ages by unpaused
/// real time (<see cref="Advance"/>) and is gone after <see cref="LifetimeSeconds"/>; a goblin or a Hero has at most one, the newest replacing the older.
/// A Hero's icon of the kind it already wears is not made again but kept alive, so that a fight or a looting, which repeat every second or two, hold one icon
/// and its words steady instead of stacking them or blinking.
/// A death therefore clears whatever a goblin had, and its own icon stays over the tile where the goblin fell; no other shows over the dead.
/// It holds no history, is not saved, reads the sim but never writes it, and draws nothing from the sim's RNG. An icon is made whichever level the
/// viewer is on and ages the same off-level; it follows its goblin's current tile and level, and is drawn only while that level is viewed.
/// </summary>
public sealed class EventIconBoard
{
	public const double LifetimeSeconds = 3.0;
	// Frame times are sums of doubles, so an icon whose time is up to rounding is up.
	const double Epsilon = 1e-9;

	readonly List<EventIcon> _active = [];

	/// <summary>The live icons, oldest first.</summary>
	public IReadOnlyList<EventIcon> Active => _active;

	/// <summary>How many icons have been made, ever: also the count that picks each icon's line.</summary>
	public int Made { get; private set; }

	/// <summary>The goblin's live icon, or null when it has none.</summary>
	public EventIcon? Of(int goblin)
	{
		foreach (var icon in _active)
			if (icon.Goblin == goblin && icon.Hero < 0)
				return icon;
		return null;
	}

	/// <summary>The Hero's live icon, or null when it has none.</summary>
	public EventIcon? OfHero(int hero)
	{
		foreach (var icon in _active)
			if (icon.Hero == hero && hero >= 0)
				return icon;
		return null;
	}

	/// <summary>The live icon at the tile itself, a trap's, or null when it has none.</summary>
	public EventIcon? OnTile(int tile)
	{
		foreach (var icon in _active)
			if (icon.Tile == tile)
				return icon;
		return null;
	}

	/// <summary>
	/// Makes an icon for each event in <paramref name="events"/> that <see cref="EventIcons.Read"/> gives one, in order, so a later fact
	/// replaces an earlier one. Returns whether the live icons changed.
	/// </summary>
	public bool Observe(IReadOnlyList<SimEvent> events, SimState s)
	{
		var changed = false;
		foreach (var simEvent in events)
		{
			if (EventIcons.Read(simEvent, s) is not { } incident || !IsAnchored(incident, s))
				continue;

			// Let an ongoing fight's Hit remain readable while the Cleric heals between blows.
			if (incident.Kind == EventIconKind.HeroHealed && OfHero(incident.HeroIndex) is { Kind: EventIconKind.HeroHit })
				continue;
			var caption = EventIcons.Caption(incident.Kind, incident.Victim, incident.Supply, incident.Hero);
			// The same thing happening again to the same Hero: the live icon lives on, with the words of the latest.
			if (incident.HeroIndex >= 0 && OfHero(incident.HeroIndex) is { } live && live.Kind == incident.Kind)
			{
				live.Remaining = LifetimeSeconds;
				live.Caption = caption;
				continue;
			}

			_active.RemoveAll(icon => icon.Goblin == incident.Goblin && icon.Tile == incident.Tile && icon.Hero == incident.HeroIndex);
			_active.Add(new EventIcon
			{
				Goblin = incident.Goblin,
				Tile = incident.Tile,
				Hero = incident.HeroIndex,
				Kind = incident.Kind,
				Caption = caption,
				Line = EventIcons.Line(incident.Kind, Math.Max(incident.Goblin, incident.HeroIndex) + Made, incident.Victim, incident.Supply, incident.Hero),
				Remaining = LifetimeSeconds,
			});
			Made++;
			changed = true;
		}
		return changed;
	}

	// An icon needs something to show over: a tile, a Hero, or a goblin that exists.
	static bool IsAnchored(Incident incident, SimState s) =>
		incident.Tile >= 0 || (incident.HeroIndex >= 0 ? incident.HeroIndex < s.HeroCount : incident.Goblin >= 0 && incident.Goblin < s.GoblinCount);

	/// <summary>Ages every icon by <paramref name="seconds"/> of unpaused real time and drops those whose time is up. Returns whether any went.</summary>
	public bool Advance(double seconds)
	{
		if (!(seconds > 0) || _active.Count == 0)
			return false;
		foreach (var icon in _active)
			icon.Remaining -= seconds;
		return _active.RemoveAll(icon => icon.Remaining <= Epsilon) > 0;
	}
}
