using System.Collections.Generic;
using Godot;
using Goblins.Sim;

namespace AThousandGoblinsDeep;

/// <summary>
/// Ground plants on the Surface: ferns, flowers, mushrooms, grass and pebbles, sparse and in patches. Each stays inside its own tile, is drawn
/// right after the terrain so that everything else lies over it, and grows only on ground nothing has been done to. Which plant grows where
/// comes from coordinates alone. Reads sim state; never writes it.
/// </summary>
public partial class WarrenView
{
	// Patches are this many tiles across.
	const int Patch = 4;
	// Held for good: a canvas command keeps only the texture's id, so a texture nothing else holds would be freed under it.
	static readonly Dictionary<string, Texture2D> PlantTextures = new();

	static int PlantHash(int x, int y, int salt) =>
		(int)((((uint)x * 73856093u) ^ ((uint)y * 19349663u) ^ ((uint)salt * 83492791u)) * 2654435761u >> 8);

	/// <summary>The art of the plant that belongs on the tile at (<paramref name="x"/>, <paramref name="y"/>) while its ground is left alone, or null.</summary>
	public static string? PlantAt(int x, int y)
	{
		// Each patch has its own two kinds and how thickly they grow; a few strays grow between.
		var shifted = x + (PlantHash(y / 3, 0, 11) % 3);
		var patch = PlantHash(shifted / Patch, y / Patch, 12);
		var tile = PlantHash(x, y, 13);
		var thick = patch % 100 < 32;
		if (tile % 100 >= (thick ? 42 : 4))
			return null;

		var (common, other) = thick
			? ((patch >> 8) % 6) switch
			{
				0 => ("flowers-white", "grass-a"),
				1 => ("flowers-gold", "clover"),
				2 => ("flowers-red", "grass-b"),
				3 => ("fern-a", "fern-b"),
				4 => ("mushrooms", "fern-b"),
				_ => ("grass-a", "grass-b"),
			}
			: ((tile >> 12) % 2 == 0 ? ("grass-b", "pebbles-a") : ("pebbles-b", "grass-a"));
		return (tile >> 8) % 5 < 3 ? common : other;
	}

	/// <summary>Whether a plant may show on <paramref name="tile"/>: Surface Floor with no Room, Designation, Spike, item or stone on it.</summary>
	public static bool IsBareGround(SimState s, int tile)
	{
		if (tile / (s.Width * s.Height) != 0 || s.KindAt(tile) != TileKind.Floor || s.MaterialAt(tile) == Goblins.Sim.Material.Stone)
			return false;
		if (s.DesignationAt(tile) != DesignationKind.None || s.IsPile(tile) || s.RoomAt(tile) != RoomKind.None || s.SpikeAt(tile) != SpikeState.None)
			return false;
		for (var material = Goblins.Sim.Material.Dirt; (int)material <= SimState.CountedMaterials; material++)
			if (s.ItemCount(tile, material) > 0)
				return false;
		return true;
	}

	void DrawPlant(SimState s, int tile, int x, int y, Rect2 rect)
	{
		if (!IsBareGround(s, tile) || PlantAt(x, y) is not { } art)
			return;
		if (!PlantTextures.TryGetValue(art, out var texture))
			PlantTextures[art] = texture = GD.Load<Texture2D>($"res://art/scenery/{art}.png");
		DrawTextureRect(texture, rect, tile: false);
	}
}
