using System.Collections.Generic;
using Godot;

namespace AThousandGoblinsDeep;

/// <summary>
/// The one Theme every HUD Control uses: timber, cloth, iron and parchment hung over the map, out of the art in <c>res://art/ui</c>, with words
/// in three pixel fonts. A new piece of HUD takes a panel variation and the Label variations below, and needs no styling of its own.
/// Every colour of the HUD's words, bars and flat boxes is here; the pieces are drawn by <c>tools/prototypes/goblin-town/generator/hud.py</c>.
/// Every Resource made or loaded here is handed to a node and its managed wrapper disposed at once: the node keeps its own reference, and no
/// wrapper is left for the garbage collector to race the engine's shutdown.
/// </summary>
public static class UiTheme
{
	// ── palette: bone words on dark timber, amber for what is picked, red for danger, brown ink on parchment ──

	public static readonly Color TextColor = new("e8dcc0");
	public static readonly Color MutedColor = new("c0ab7e");
	/// <summary>Titles, names and counts, a shade brighter than the text.</summary>
	public static readonly Color TitleColor = new("f3e8cd");
	/// <summary>What is picked, active or wants a look.</summary>
	public static readonly Color AccentColor = new("f0b05c");
	public static readonly Color WarningColor = new("ff7a5c");
	/// <summary>Sleep, and those asleep.</summary>
	public static readonly Color SleepColor = new("a9b8d8");
	public static readonly Color InkColor = new("2a1c10");
	/// <summary>The bar of a Hero still whole.</summary>
	public static readonly Color WholeColor = new("7d8a52");
	public static readonly Color ChaosColor = new("8d57a6");
	public static readonly Color OutlineColor = new("0e0b09");
	/// <summary>A pip with nothing in it.</summary>
	public static readonly Color EmptyColor = new("1d1713");
	public static readonly Color ThresholdColor = new("dccaa0");
	static readonly Color IronColor = new("4c4c52");
	static readonly Color IronDarkColor = new("151517");

	/// <summary>A map colour toned down to sit in a bar: the same hue, some of its shine gone.</summary>
	public static Color Subdued(Color color)
	{
		var grey = color.Luminance;
		return color.Lerp(new Color(grey, grey, grey), 0.2f).Darkened(0.08f);
	}

	// ── panel variations (PanelContainer) ──

	/// <summary>The horde's cloth: its middle repeats, so it hangs as long as what is written on it.</summary>
	public const string BannerPanel = "BannerPanel";
	/// <summary>A tag on two chains, for one material.</summary>
	public const string StorePanel = "StorePanel";
	/// <summary>A hanging board for news.</summary>
	public const string SignPanel = "SignPanel";
	/// <summary>A big board with a rivet in each corner.</summary>
	public const string BoardPanel = "BoardPanel";
	/// <summary>An iron plate.</summary>
	public const string IronPanel = "IronPanel";
	/// <summary>Torn parchment, for words in ink.</summary>
	public const string NotePanel = "NotePanel";
	/// <summary>A table row in the darker stripe.</summary>
	public const string StripeRow = "StripeRow";
	/// <summary>A table row with no stripe, the same size as <see cref="StripeRow"/>.</summary>
	public const string PlainRow = "PlainRow";
	/// <summary>The iron frame round a portrait.</summary>
	public const string PortraitPanel = "PortraitPanel";
	/// <summary>The bone tag a key's letter is written on.</summary>
	public const string TagPanel = "TagPanel";

	// ── Button variations ──

	/// <summary>A square iron socket with a picture in it: a Tool on the belt, or a slot in the corner.</summary>
	public const string SlotButton = "SlotButton";

	// ── Label variations ──

	/// <summary>A name, in the hand of whoever keeps the chronicle.</summary>
	public const string NameLabel = "NameLabel";
	/// <summary>The large first line of a panel, such as what a tile is.</summary>
	public const string TitleLabel = "TitleLabel";
	/// <summary>The one enormous number: how many goblins there are.</summary>
	public const string HordeLabel = "HordeLabel";
	/// <summary>A count, such as what is stored on Piles.</summary>
	public const string CountLabel = "CountLabel";
	/// <summary>Secondary text: notes and captions.</summary>
	public const string MutedLabel = "MutedLabel";
	/// <summary>The words on the hanging sign.</summary>
	public const string SignLabel = "SignLabel";
	/// <summary>A key's letter, in ink on its tag.</summary>
	public const string KeyLabel = "KeyLabel";
	public const string InkLabel = "InkLabel";
	public const string InkTitleLabel = "InkTitleLabel";

	public const int FontSize = 18;
	/// <summary>Nothing meant to be read is set smaller.</summary>
	public const int SmallSize = 16;

	/// <summary>The path of a piece of HUD art.</summary>
	public static string ArtPath(string name) => $"res://art/ui/{name}.png";

	/// <summary>Gives <paramref name="root"/>, and so every Control under it, this Theme.</summary>
	public static void ApplyTo(Control root)
	{
		var made = new List<Resource>();
		using var theme = Build(made);
		root.Theme = theme;
		foreach (var resource in made)
			resource.Dispose();
	}

	static Theme Build(List<Resource> made)
	{
		FontFile Font(string name)
		{
			var font = GD.Load<FontFile>($"res://art/fonts/{name}.ttf");
			// Whole-pixel steps and no hinting, so that every copy of a letter is the same letter.
			font.Hinting = TextServer.Hinting.None;
			font.SubpixelPositioning = TextServer.SubpixelPositioning.Disabled;
			made.Add(font);
			return font;
		}

		var plain = Font("Jersey15");
		var stout = Font("Jersey20");
		var gothic = Font("Jacquard24");
		var theme = new Theme { DefaultFont = plain, DefaultFontSize = FontSize };

		// A nine-patch: <patch> pixels of each edge keep their size, the rest repeats. The margins are the room left round the content.
		StyleBoxTexture Nine(string name, int patch, int left, int top, int right, int bottom)
		{
			var texture = GD.Load<Texture2D>(ArtPath(name));
			var box = new StyleBoxTexture
			{
				Texture = texture,
				AxisStretchHorizontal = StyleBoxTexture.AxisStretchMode.Tile,
				AxisStretchVertical = StyleBoxTexture.AxisStretchMode.Tile,
			};
			box.SetTextureMarginAll(patch);
			Margins(box, left, top, right, bottom);
			made.Add(texture);
			made.Add(box);
			return box;
		}

		StyleBoxFlat Flat(Color face, Color rim, int width, int left, int top, int right, int bottom)
		{
			var box = new StyleBoxFlat { BgColor = face, BorderColor = rim, AntiAliasing = false };
			box.SetBorderWidthAll(width);
			Margins(box, left, top, right, bottom);
			made.Add(box);
			return box;
		}

		StyleBoxEmpty Empty(int left, int top, int right, int bottom)
		{
			var box = new StyleBoxEmpty();
			Margins(box, left, top, right, bottom);
			made.Add(box);
			return box;
		}

		void Panel(string variation, StyleBox box)
		{
			theme.SetTypeVariation(variation, "PanelContainer");
			theme.SetStylebox("panel", variation, box);
		}

		var cloth = Nine("banner", 8, 20, 14, 16, 18);
		cloth.SetTextureMargin(Side.Top, 16);
		// The torn hem, and the plain cloth above it for the middle to repeat.
		cloth.SetTextureMargin(Side.Bottom, 28);
		Panel(BannerPanel, cloth);
		Panel(StorePanel, Nine("store", 12, 6, 22, 4, 4));
		Panel(SignPanel, Nine("sign", 14, 16, 8, 16, 8));
		Panel(BoardPanel, Nine("board", 14, 14, 12, 12, 12));
		Panel(IronPanel, Nine("iron", 14, 12, 8, 12, 10));
		Panel(NotePanel, Nine("note", 10, 18, 8, 18, 8));
		Panel(TagPanel, Nine("tag", 4, 4, 0, 4, 0));
		Panel(StripeRow, Flat(new Color(OutlineColor, 0.35f), Colors.Transparent, 0, 6, 1, 6, 1));
		Panel(PlainRow, Empty(6, 1, 6, 1));
		Panel(PortraitPanel, Flat(new Color("17130f"), IronColor, 2, 2, 2, 2, 2));

		void Text(string variation, Color color, int size, Font? font = null, int shadow = 2)
		{
			theme.SetTypeVariation(variation, "Label");
			theme.SetColor("font_color", variation, color);
			theme.SetFontSize("font_size", variation, size);
			theme.SetColor("font_shadow_color", variation, shadow > 0 ? OutlineColor : Colors.Transparent);
			theme.SetConstant("shadow_offset_x", variation, shadow);
			theme.SetConstant("shadow_offset_y", variation, shadow);
			theme.SetConstant("line_spacing", variation, -1);
			if (font is not null)
				theme.SetFont("font", variation, font);
		}

		theme.SetColor("font_color", "Label", TextColor);
		theme.SetColor("font_shadow_color", "Label", OutlineColor);
		theme.SetConstant("shadow_offset_x", "Label", 1);
		theme.SetConstant("shadow_offset_y", "Label", 1);
		theme.SetConstant("line_spacing", "Label", -1);
		Text(NameLabel, TitleColor, 30, gothic);
		Text(TitleLabel, TitleColor, 24, stout);
		Text(HordeLabel, TitleColor, 46, stout, shadow: 3);
		Text(CountLabel, TitleColor, 25, stout);
		Text(MutedLabel, MutedColor, 17, shadow: 1);
		Text(SignLabel, AccentColor, 20);
		Text(KeyLabel, InkColor, SmallSize, shadow: 0);
		Text(InkLabel, InkColor, 19, shadow: 0);
		Text(InkTitleLabel, InkColor, 27, stout, shadow: 0);

		theme.SetStylebox("normal", "Button", Flat(IronDarkColor, IronColor, 2, 4, 2, 4, 2));
		theme.SetStylebox("hover", "Button", Flat(new Color("232326"), new Color("8b8b92"), 2, 4, 2, 4, 2));
		var pressed = Flat(new Color("8a5a1c"), new Color("d59a3a"), 2, 4, 2, 4, 2);
		theme.SetStylebox("pressed", "Button", pressed);
		theme.SetStylebox("hover_pressed", "Button", pressed);
		theme.SetStylebox("disabled", "Button", Flat(new Color(IronDarkColor, 0.7f), new Color("2a2a2e"), 2, 4, 2, 4, 2));
		var noFocus = Empty(0, 0, 0, 0);
		theme.SetStylebox("focus", "Button", noFocus);

		theme.SetTypeVariation(SlotButton, "Button");
		theme.SetStylebox("normal", SlotButton, Nine("slot", 12, 0, 0, 0, 0));
		theme.SetStylebox("hover", SlotButton, Nine("slot-hover", 12, 0, 0, 0, 0));
		var lit = Nine("slot-on", 12, 0, 0, 0, 0);
		theme.SetStylebox("pressed", SlotButton, lit);
		theme.SetStylebox("hover_pressed", SlotButton, lit);

		theme.SetStylebox("scroll", "VScrollBar", Flat(new Color(OutlineColor, 0.6f), Colors.Transparent, 0, 5, 0, 5, 0));
		theme.SetStylebox("grabber", "VScrollBar", Flat(IronColor, OutlineColor, 2, 5, 8, 5, 8));
		foreach (var state in new[] { "grabber_highlight", "grabber_pressed" })
			theme.SetStylebox(state, "VScrollBar", Flat(new Color("8b8b92"), OutlineColor, 2, 5, 8, 5, 8));

		theme.SetStylebox("panel", "TooltipPanel", Nine("note", 10, 14, 8, 14, 8));
		theme.SetColor("font_color", "TooltipLabel", InkColor);
		theme.SetColor("font_shadow_color", "TooltipLabel", Colors.Transparent);
		theme.SetFontSize("font_size", "TooltipLabel", FontSize);

		theme.SetStylebox("separator", "HSeparator", Flat(new Color(OutlineColor, 0.8f), Colors.Transparent, 0, 0, 1, 0, 1));
		theme.SetConstant("separation", "HSeparator", 6);
		return theme;
	}

	static void Margins(StyleBox box, int left, int top, int right, int bottom)
	{
		box.SetContentMargin(Side.Left, left);
		box.SetContentMargin(Side.Top, top);
		box.SetContentMargin(Side.Right, right);
		box.SetContentMargin(Side.Bottom, bottom);
	}

	/// <summary>A piece of HUD art as a TextureRect, each of its pixels <paramref name="scale"/> of the screen's.</summary>
	public static TextureRect Picture(string name, int scale = 1)
	{
		using var texture = GD.Load<Texture2D>(ArtPath(name));
		return Sized(texture, texture.GetSize() * scale);
	}

	/// <summary><paramref name="texture"/> at a set size, its pixels kept square, as a TextureRect.</summary>
	public static TextureRect Sized(Texture2D texture, Vector2 size) => new()
	{
		Texture = texture,
		TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
		ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
		StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
		CustomMinimumSize = size,
		Size = size,
		MouseFilter = Control.MouseFilterEnum.Ignore,
	};

	/// <summary>A 14 px mark of <paramref name="color"/> with a dark rim: solid or, with <paramref name="outline"/>, a two-pixel ring, as a TextureRect.</summary>
	public static TextureRect Swatch(Color color, bool outline = false)
	{
		const int size = 14;
		using var image = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
		image.Fill(OutlineColor);
		image.FillRect(new Rect2I(1, 1, size - 2, size - 2), color);
		if (outline)
		{
			image.FillRect(new Rect2I(3, 3, size - 6, size - 6), OutlineColor);
			image.FillRect(new Rect2I(4, 4, size - 8, size - 8), Colors.Transparent);
		}
		using var texture = ImageTexture.CreateFromImage(image);
		return new TextureRect { Texture = texture, StretchMode = TextureRect.StretchModeEnum.KeepCentered };
	}

	/// <summary>A Label in one of this Theme's type variations.</summary>
	public static Label Text(string text, string variation = "", bool wrap = false)
	{
		var label = new Label { Text = text, ThemeTypeVariation = variation };
		if (wrap)
			label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		return label;
	}

	/// <summary>A bone tag with a key's name on it, 20 px tall and as wide as the name needs.</summary>
	public static PanelContainer Keytag(string key)
	{
		var tag = new PanelContainer { ThemeTypeVariation = TagPanel, CustomMinimumSize = new Vector2(18, 20), MouseFilter = Control.MouseFilterEnum.Ignore };
		var label = Text(key, KeyLabel);
		label.HorizontalAlignment = HorizontalAlignment.Center;
		label.VerticalAlignment = VerticalAlignment.Center;
		tag.AddChild(label);
		return tag;
	}
}
