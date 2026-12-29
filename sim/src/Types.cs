namespace Goblins.Sim;

public enum TileKind : byte
{
	Solid,
	Floor,
	OpenAir,
	Stairs,
}

public enum Material : byte
{
	None,
	Dirt,
	Stone,
	Grub,
	Fungus,
	Grog,
}

/// <summary>A painted zone. A tile holds at most one Room.</summary>
public enum RoomKind : byte
{
	None,
	Pile,
	GrubPit,
	SleepingHeap,
	FungusFarm,
	Brewery,
}

/// <summary>
/// What a goblin can crave. Grub and Grog are met with a Material of the same name; Sleep is met with no supply at all,
/// only a place to lie down. The order is the tie-break when meters are equal: Grub, then Grog, then Sleep.
/// </summary>
public enum Need : byte
{
	None,
	Grub,
	Grog,
	Sleep,
}

public enum Role : byte
{
	Grunt,
	Brute,
}

public enum HeroClass : byte
{
	Knight,
	Rogue,
	Cleric,
}

public enum HeroState : byte
{
	/// <summary>In the warren, walking after its goal.</summary>
	Visiting,
	/// <summary>Walking back to the Party's edge to leave the map.</summary>
	Leaving,
	/// <summary>At 0 Health: it stays where it fell and does nothing more.</summary>
	Downed,
	/// <summary>Has left the map. It stays in the arrays, since a Hero's index is never reused.</summary>
	Gone,
}

/// <summary>A side of z0, where a Party arrives and leaves.</summary>
public enum MapEdge : byte
{
	North,
	East,
	South,
	West,
}

/// <summary>The Spike on a tile. A tile with any but None holds no Room.</summary>
public enum SpikeState : byte
{
	None,
	/// <summary>Designated: waiting for a goblin to set a Stone there.</summary>
	Marked,
	/// <summary>Built: a Hero stepping onto the tile springs it; a goblin rarely does.</summary>
	Armed,
	/// <summary>Sprung: waiting to be re-armed with another Stone.</summary>
	Spent,
}

public enum DesignationKind : byte
{
	None,
	DigStairs,
	Dig,
}

public enum GoblinTask : byte
{
	Idle,
	Walking,
	Digging,
	Wandering,
	Fetching,
	PickingUp,
	Carrying,
	Dropping,
	Seeking,
	Eating,
	SeekingGrog,
	Drinking,
	Approaching,
	Tending,
	SeekingHeap,
	Sleeping,
	Gathering,
	Taking,
	Bringing,
	Brewing,
	Shirking,
	Pursuing,
	Scuffling,
	Scuffled,
	Recovering,
	Sneaking,
	Pilfering,
	MakingOff,
	Scoffing,
	Stalled,
	/// <summary>Craving or Collapsing with no sleeping space in reach: waiting in place, restoring no Sleep, for a tile with no sleeper.</summary>
	AwaitingBed,
	// The four stages of building or re-arming a Spike.
	/// <summary>Walking to a Pile for a Stone, with a Spike tile claimed.</summary>
	ToStone,
	TakingStone,
	/// <summary>Carrying the Stone to the claimed Spike tile.</summary>
	BringingStone,
	SettingSpike,
	/// <summary>A Brute going after the Hero it targets and hitting it, while one it can reach is in the warren.</summary>
	Attacking,
	/// <summary>A Grunt running from a Hero close by on its level, a step at a time, keeping whatever it carries.</summary>
	Fleeing,
	/// <summary>A fleeing Grunt with no step that gets it farther away: it stays put and hits a Hero in reach.</summary>
	Cornered,
	ToCorpse,
	ClearingCorpse,
}
