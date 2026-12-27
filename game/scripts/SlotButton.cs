using Godot;

namespace AThousandGoblinsDeep;

/// <summary>A square iron socket with a picture in the middle and, on its lower right corner, the key that does the same.</summary>
public partial class SlotButton : Button
{
	/// <summary>How wide and tall a slot is.</summary>
	public const int Side = 64;
	const int PictureSide = 36;

	public SlotButton(string name, Control picture, string key = "")
	{
		Name = name;
		ThemeTypeVariation = UiTheme.SlotButton;
		// No focus, or Space would press whichever slot was clicked last instead of pausing.
		FocusMode = FocusModeEnum.None;
		CustomMinimumSize = Size = new Vector2(Side, Side);
		AddChild(picture);
		picture.Position = ((Size - picture.CustomMinimumSize) / 2).Round();
		if (key == "")
			return;
		var tag = UiTheme.Keytag(key);
		AddChild(tag);
		tag.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight);
		(tag.GrowHorizontal, tag.GrowVertical) = (GrowDirection.Begin, GrowDirection.Begin);
		(tag.OffsetRight, tag.OffsetBottom) = (-2, -1);
	}

	/// <summary>A picture at the size a slot shows one.</summary>
	public static TextureRect Picture(Texture2D texture) => UiTheme.Sized(texture, new Vector2(PictureSide, PictureSide));
}
