using System.Text.Json.Serialization;

namespace Goblins.Sim;

/// <summary>An input from Godot to the sim. Each kind is named here for <see cref="RunLog"/>, which writes it by that name.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "Command")]
[JsonDerivedType(typeof(SetPaused), "SetPaused")]
[JsonDerivedType(typeof(SetSpeed), "SetSpeed")]
[JsonDerivedType(typeof(Designate), "Designate")]
[JsonDerivedType(typeof(CancelDesignation), "CancelDesignation")]
[JsonDerivedType(typeof(PaintRoom), "PaintRoom")]
[JsonDerivedType(typeof(RemoveRoom), "RemoveRoom")]
[JsonDerivedType(typeof(PaintPile), "PaintPile")]
[JsonDerivedType(typeof(RemovePile), "RemovePile")]
[JsonDerivedType(typeof(DesignateSpikes), "DesignateSpikes")]
[JsonDerivedType(typeof(RemoveSpikes), "RemoveSpikes")]
[JsonDerivedType(typeof(SummonHeroes), "SummonHeroes")]
[JsonDerivedType(typeof(SetGuardPosts), "SetGuardPosts")]
public abstract record Command;

public sealed record SetPaused(bool Paused) : Command;

/// <summary>Speed is 1, 2 or 4. It changes ticks per second, never the tick length.</summary>
public sealed record SetSpeed(int Speed) : Command;

/// <summary>
/// Designates every tile in the rectangle from (X0, Y0) to (X1, Y1) on level Z, corners in any order,
/// clipped to the map. A single click is a 1×1 rectangle. Tiles that cannot take the designation are skipped.
/// </summary>
public sealed record Designate(DesignationKind Kind, int Z, int X0, int Y0, int X1, int Y1) : Command;

/// <summary>
/// Cancels every Designation in the rectangle from (X0, Y0) to (X1, Y1) on level Z, corners in any order,
/// clipped to the map. A single click is a 1×1 rectangle. Cancelling a tile mid-dig throws its progress away.
/// Tiles with no Designation are skipped.
/// </summary>
public sealed record CancelDesignation(int Z, int X0, int Y0, int X1, int Y1) : Command;

/// <summary>
/// Paints a Room on every Floor tile in the rectangle from (X0, Y0) to (X1, Y1) on level Z, corners in any order,
/// clipped to the map. A single click is a 1×1 rectangle. Stairs, Solid and Open air tiles are skipped, and so is a
/// tile that already holds a different Room. <c>PaintRoom(RoomKind.Pile, …)</c> is <see cref="PaintPile"/>.
/// </summary>
public sealed record PaintRoom(RoomKind Room, int Z, int X0, int Y0, int X1, int Y1) : Command;

/// <summary>
/// Removes the Room from every tile in the rectangle from (X0, Y0) to (X1, Y1) on level Z, corners in any order,
/// clipped to the map. A single click is a 1×1 rectangle. Tiles that hold no Room, or a different one, are skipped.
/// <c>RemoveRoom(RoomKind.Pile, …)</c> is <see cref="RemovePile"/>.
/// </summary>
public sealed record RemoveRoom(RoomKind Room, int Z, int X0, int Y0, int X1, int Y1) : Command;

/// <summary>
/// Paints a Pile on every Floor tile in the rectangle from (X0, Y0) to (X1, Y1) on level Z, corners in any order,
/// clipped to the map. A single click is a 1×1 rectangle. Stairs, Solid and Open air tiles are skipped, and so is
/// a tile holding more than <see cref="SimState.PileCapacity"/> of any material, whose items stay loose. Loose
/// items on a painted tile are stored on the spot.
/// </summary>
public sealed record PaintPile(int Z, int X0, int Y0, int X1, int Y1) : Command;

/// <summary>
/// Removes the Pile from every Pile tile in the rectangle from (X0, Y0) to (X1, Y1) on level Z, corners in any
/// order, clipped to the map. A single click is a 1×1 rectangle. The stock stays on the tile as loose items.
/// Tiles with no Pile are skipped.
/// </summary>
public sealed record RemovePile(int Z, int X0, int Y0, int X1, int Y1) : Command;

/// <summary>
/// Designates a Spike on every bare Floor tile in the rectangle from (X0, Y0) to (X1, Y1) on level Z, corners in any order, clipped
/// to the map. A single click is a 1×1 rectangle. A tile with a Room or a Spike, and any tile that is not Floor, is skipped.
/// </summary>
public sealed record DesignateSpikes(int Z, int X0, int Y0, int X1, int Y1) : Command;

/// <summary>
/// Removes the Spike, built or only designated, from every tile in the rectangle from (X0, Y0) to (X1, Y1) on level Z, corners in any
/// order, clipped to the map. An armed Spike leaves its Stone on the tile, loose.
/// </summary>
public sealed record RemoveSpikes(int Z, int X0, int Y0, int X1, int Y1) : Command;

/// <summary>Brings the Party of Heroes at once, for playtests. One Party per run, so it does nothing once one has come.</summary>
public sealed record SummonHeroes : Command;

/// <summary>Adds or removes Guard Posts across a rectangle of walkable tiles.</summary>
public sealed record SetGuardPosts(bool Marked, int Z, int X0, int Y0, int X1, int Y1) : Command;

/// <summary>An output from the sim to Godot.</summary>
public abstract record SimEvent;

public sealed record PausedChanged(bool Paused) : SimEvent;

public sealed record SpeedChanged(int Speed) : SimEvent;

/// <summary>What killed a goblin. Only violence kills: starving only slows.</summary>
public enum DeathCause : byte
{
	HeroHit,
	Spike,
}

/// <summary>A goblin was Downed and died. A transient fact for the view.</summary>
public sealed record GoblinDied(int Goblin, DeathCause Cause) : SimEvent;

/// <summary>A survivor disposed of a dead goblin's body.</summary>
public sealed record CorpseCleared(int Worker, int Goblin) : SimEvent;

/// <summary>A goblin stepped onto an armed Spike on <paramref name="Tile"/> and sprang it; a <see cref="GoblinDied"/> follows if that killed it. A transient fact for the view; nothing is logged.</summary>
public sealed record GoblinSpiked(int Goblin, int Tile) : SimEvent;

/// <summary>A Hero stepped onto an armed Spike on <paramref name="Tile"/> and sprang it. A transient fact for the view; nothing is logged.</summary>
public sealed record HeroSpiked(int Hero, int Tile) : SimEvent;

/// <summary>A Hero hit a goblin: the goblin and the Hero, by their own indices. A Hit that kills is followed by <see cref="GoblinDied"/>. A transient fact for the view; nothing is logged.</summary>
public sealed record GoblinHit(int Goblin, int Hero) : SimEvent;

/// <summary>A tile was dug out. It carries the material the tile is made of; P2 turns that into hauling.</summary>
public sealed record TileDug(int X, int Y, int Z, Material Material) : SimEvent;

/// <summary>A goblin began to shirk: it abandoned its Job to loaf on the spot. A transient fact for the view; nothing is logged.</summary>
public sealed record ShirkStarted(int Goblin) : SimEvent;

/// <summary>Another goblin consumed supplies and so cancelled this goblin's claimed Haul, which annoyed it. A transient fact for the view; nothing is logged.</summary>
public sealed record HaulCancelled(int Goblin) : SimEvent;

/// <summary>A goblin made contact with its target and a scuffle began: the instigator and the victim, by goblin index. A transient fact for the view; nothing is logged.</summary>
public sealed record ScuffleStarted(int Instigator, int Victim) : SimEvent;

/// <summary>A thief took its unit of Grub or Grog off a Pile: the goblin and the supply it now carries. A transient fact for the view; nothing is logged.</summary>
public sealed record TheftPickedUp(int Goblin, Material Supply) : SimEvent;

/// <summary>
/// The Arrival warning showed: a Party is coming, and will arrive on tick <paramref name="ArrivalTick"/>, whatever the stores do meanwhile. A summoned Party gives
/// none. A transient fact for the view and, from P6, for Legends; nothing is logged.
/// </summary>
public sealed record ArrivalWarned(long ArrivalTick) : SimEvent;

/// <summary>The Party stands on its <paramref name="Edge"/> of z0, summoned or drawn by the stores. Comes before any <see cref="HeroSpiked"/> from landing on a Spike. A transient fact for the view; nothing is logged.</summary>
public sealed record PartyArrived(MapEdge Edge) : SimEvent;

/// <summary>A goblin hit a Hero: the Hero and the goblin, by their own indices. A Hit that Downs the Hero is followed by <see cref="HeroDowned"/>. The goblin's own Hit on a Hero is this; a Hero's on a goblin is <see cref="GoblinHit"/>. A transient fact for the view; nothing is logged.</summary>
public sealed record HeroHit(int Hero, int Goblin) : SimEvent;

/// <summary>A Hero's Health reached 0, from a Hit or a Spike, and it is Downed where it stands. Said once per Hero. A transient fact for the view; nothing is logged.</summary>
public sealed record HeroDowned(int Hero) : SimEvent;

/// <summary>A Hero's Nerve reached 0 while it was still up: it is Routed and sets off home alone. Said once per Hero. A transient fact for the view; nothing is logged.</summary>
public sealed record HeroRouted(int Hero) : SimEvent;

/// <summary>A standing Cleric healed a Hero (itself, possibly) for <paramref name="Amount"/> Health: the Health given, not the most it could give. A transient fact for the view; nothing is logged.</summary>
public sealed record HeroHealed(int Healer, int Healed, int Amount) : SimEvent;

/// <summary>The Rogue took one unit of <paramref name="Supply"/> off a Pile into its Sack. A transient fact for the view; nothing is logged.</summary>
public sealed record HeroLooted(int Hero, Material Supply) : SimEvent;

/// <summary>A Hero reached its Entry edge and is off the map for good: whether it was <paramref name="Routed"/>, and the Grog and Grub its Sack held. A Downed Hero never leaves. A transient fact for the view; nothing is logged.</summary>
public sealed record HeroLeft(int Hero, bool Routed, int Grog, int Grub) : SimEvent;
