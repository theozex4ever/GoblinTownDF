using Godot;
using Goblins.Sim;

namespace AThousandGoblinsDeep;

/// <summary>
/// Spikes on the map (see <see cref="SpikeSprites"/>). One that is only designated wears the Designation outline, and one whose Job waits
/// for Stone is greyed, as an unreachable Designation is. Reads sim state; never writes it.
/// </summary>
public partial class WarrenView
{
	/// <summary>Where a tile's Spike is drawn, inside its <paramref name="cell"/>.</summary>
	public static Rect2 SpikeRect(Rect2 cell) => cell.Grow(-(CellSize - SpikeSprites.Size) / 2);

	void DrawSpike(SimState s, int tile, Rect2 cell)
	{
		var state = s.SpikeAt(tile);
		if (state == SpikeState.None)
			return;
		var waiting = SpikeRules.IsWaitingForStone(s, tile) || SpikeRules.IsBlockedByItems(s, tile);
		DrawTextureRect(SpikeSprites.Of(state, waiting), SpikeRect(cell), tile: false);
		if (state == SpikeState.Marked || waiting)
			DrawRect(cell.Grow(-1), waiting ? UnreachableColor : DesignationColor, filled: false, width: 2);
	}
}
