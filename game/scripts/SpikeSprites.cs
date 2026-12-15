using Godot;
using Goblins.Sim;

namespace AThousandGoblinsDeep;

/// <summary>
/// The Spike on the map, the Trap Tool and the colour key. Armed is sharpened stone stakes in a pit, Spent is snapped, bloodied stubs, and a
/// Spike that is only designated is a faint yellow ghost of the armed one, grey while its Job waits.
/// </summary>
internal static class SpikeSprites
{
	/// <summary>The size a Spike is drawn on the map: its whole tile.</summary>
	public const int Size = WarrenView.CellSize;

	static Texture2D? _armed, _spent, _marked, _waiting;

	public static Texture2D Armed => _armed ??= GD.Load<Texture2D>("res://art/traps/spike-armed.png");
	public static Texture2D Spent => _spent ??= GD.Load<Texture2D>("res://art/traps/spike-spent.png");
	public static Texture2D Marked => _marked ??= Ghost(WarrenView.DesignationColor, 0.75f);
	public static Texture2D Waiting => _waiting ??= Ghost(WarrenView.UnreachableColor, 0.8f);

	public static Texture2D Of(SpikeState state, bool waiting) => state switch
	{
		SpikeState.Armed => Armed,
		SpikeState.Spent => Spent,
		_ => waiting ? Waiting : Marked,
	};

	/// <summary>A Spike sprite as a HUD Control, at map size.</summary>
	public static TextureRect Icon(Texture2D sprite) => new()
	{
		Texture = sprite,
		TextureFilter = CanvasItem.TextureFilterEnum.Linear,
		ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
		StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
		CustomMinimumSize = new Vector2(Size, Size),
		MouseFilter = Control.MouseFilterEnum.Ignore,
	};

	// The armed Spike's stakes alone, in one colour, lightest where the art is lightest; the pit is left out so the ghost reads as a plan.
	static Texture2D Ghost(Color colour, float opacity)
	{
		using var image = Armed.GetImage();
		image.Decompress();
		for (var y = 0; y < image.GetHeight(); y++)
		for (var x = 0; x < image.GetWidth(); x++)
		{
			var pixel = image.GetPixel(x, y);
			var stake = pixel.A > 0 && pixel.Luminance > 0.3f;
			image.SetPixel(x, y, stake ? new Color(colour.Lerp(Colors.White, pixel.Luminance - 0.3f), opacity) : Colors.Transparent);
		}
		return ImageTexture.CreateFromImage(image);
	}
}
