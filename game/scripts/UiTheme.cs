using System.Collections.Generic;
using Godot;

namespace AThousandGoblinsDeep;

/// <summary>
/// The one Theme every HUD Control uses: near black iron panels with worn edges, stained wood signs and bone coloured words, out of the nine-patch
/// art in <c>res://art/ui</c>. A new piece of HUD takes a panel variation and the Label variations below, and needs no styling of its own.
/// Every colour of the HUD's words and bars is here; the colours of its frames are in the art (<c>tools/prototypes/goblin-town/generator/hud.py</c>).
/// Every Resource made or loaded here is handed to a node and its managed wrapper disposed at once: the node keeps its own reference, and no
/// wrapper is left for the garbage collector to race the engine's shutdown.
/// </summary>
public static class UiTheme
{
	// ── palette: bone words, one dim amber for what is picked, rust for danger ──

	public static readonly Color TextColor = new("d6cbb5");
	public static readonly Color MutedColor = new("938a7b");
	/// <summary>Titles and names, a shade brighter than the text.</summary>
	public static readonly Color TitleColor = new("e6dcc6");
	/// <summary>Headings, in worn bronze.</summary>
	public static readonly Color HeadingColor = new("a89169");
	/// <summary>What is picked or active.</summary>
	public static readonly Color AccentColor = new("c49a52");
	public static readonly Color WarningColor = new("cf6a45");
	/// <summary>The words on a trouble chip.</summary>
	public static readonly Color TroubleColor = new("d99a82");
	/// <summary>The bar of a Hero still whole.</summary>
	public static readonly Color WholeColor = new("7d8a52");
	public static readonly Color ChaosColor = new("8a6590");
	public static readonly Color OutlineColor = new("060505");
	public static readonly Color TrackColor = new("0d0c0b");
	public static readonly Color TrackLipColor = new("2f2b26");
	public static readonly Color ThresholdColor = new(0.84f, 0.80f, 0.71f, 0.75f);
	/// <summary>The little tile behind a Tool's picture, when the Tool has no Room's tint to wear.</summary>
	public static readonly Color BadgeColor = new("26231f");

	/// <summary>A map colour toned down to sit in a bar: the same hue, most of its shine gone.</summary>
	public static Color Subdued(Color color)
	{
		var grey = color.Luminance;
		return color.Lerp(new Color(grey, grey, grey), 0.35f).Darkened(0.2f);
	}

	// ── panel variations (PanelContainer) ──

	/// <summary>A panel as a bar: less room above and below, more at the ends, clear of the rivets.</summary>
	public const string BarPanel = "BarPanel";
	/// <summary>The title's plate: a panel with a brass line.</summary>
	public const string PlatePanel = "PlatePanel";
	/// <summary>A stained board held by two iron straps.</summary>
	public const string SignPanel = "SignPanel";
	/// <summary>A recess in a panel, for tables, chips and readouts.</summary>
	public const string WellPanel = "WellPanel";
	/// <summary>A table row in the lighter stripe.</summary>
	public const string StripeRow = "StripeRow";
	/// <summary>A table row with no stripe, the same size as <see cref="StripeRow"/>.</summary>
	public const string PlainRow = "PlainRow";
	/// <summary>The square frame round a portrait.</summary>
	public const string PortraitPanel = "PortraitPanel";
	public const string KeycapPanel = "KeycapPanel";
	/// <summary>A keycap whose row is the picked one.</summary>
	public const string KeycapActivePanel = "KeycapActivePanel";
	/// <summary>A rust chip for trouble.</summary>
	public const string TroublePanel = "TroublePanel";
	/// <summary>A Panel: the iron round the map.</summary>
	public const string MapFramePanel = "MapFramePanel";

	// ── Button variations ──

	/// <summary>A full-width navigation row: flat until hovered, lit amber while picked.</summary>
	public const string NavRow = "NavRow";

	// ── Label variations ──

	/// <summary>A small all-caps section heading.</summary>
	public const string HeaderLabel = "HeaderLabel";
	/// <summary>The large first line of a panel, such as the Inspector's title.</summary>
	public const string TitleLabel = "TitleLabel";
	/// <summary>Secondary text: hints, notes and captions.</summary>
	public const string MutedLabel = "MutedLabel";
	/// <summary>Small bold words and numbers, such as those on a transport button or in a table.</summary>
	public const string BoldLabel = "BoldLabel";
	public const string KeyLabel = "KeyLabel";
	/// <summary>Words on a wooden sign.</summary>
	public const string SignLabel = "SignLabel";
	public const string PlateSmallLabel = "PlateSmallLabel";
	public const string PlateBigLabel = "PlateBigLabel";
	public const string PausedCue = "PausedCue";
	public const string ArrivalCue = "ArrivalCue";
	public const string WarningCue = "WarningCue";

	// Godot's own default is 16. Nothing meant to be read goes under SmallSize.
	public const int FontSize = 15;
	public const int SmallSize = 14;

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
		var theme = new Theme { DefaultFontSize = FontSize };

		// A nine-patch: <patch> pixels of each edge keep their size, the rest stretches. The margins are the room left round the content.
		StyleBoxTexture Nine(string name, int patch, int left, int top, int right, int bottom)
		{
			var texture = GD.Load<Texture2D>(ArtPath(name));
			// Tiled, never scaled, so the wear on a face stays a pixel wide.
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

		theme.SetStylebox("panel", "PanelContainer", Nine("panel", 12, 8, 8, 8, 8));
		Panel(BarPanel, Nine("panel", 12, 12, 6, 12, 6));
		Panel(PlatePanel, Nine("plate", 12, 10, 6, 10, 6));
		Panel(SignPanel, Nine("sign", 14, 12, 6, 12, 6));
		Panel(WellPanel, Nine("well", 5, 4, 4, 4, 4));
		Panel(StripeRow, Nine("stripe", 3, 4, 0, 4, 0));
		Panel(PlainRow, Empty(4, 0, 4, 0));
		Panel(PortraitPanel, Nine("portrait", 8, 3, 3, 3, 3));
		Panel(KeycapPanel, Nine("keycap", 6, 5, 0, 5, 3));
		Panel(KeycapActivePanel, Nine("keycap-active", 6, 5, 0, 5, 3));
		Panel(TroublePanel, Nine("cue-warning", 4, 6, 3, 6, 4));
		theme.SetTypeVariation(MapFramePanel, "Panel");
		theme.SetStylebox("panel", MapFramePanel, Nine("map-frame", 14, 0, 0, 0, 0));

		var fallback = ThemeDB.FallbackFont;
		var bold = new FontVariation { BaseFont = fallback, VariationEmbolden = 0.7f };
		// The same, with the air above and below taken in, for the two lines of a transport button and for a keycap.
		var tight = new FontVariation { BaseFont = fallback, VariationEmbolden = 0.7f, SpacingTop = -2, SpacingBottom = -1 };
		made.Add(bold);
		made.Add(tight);
		made.Add(fallback);

		void Text(string variation, Color color, int size, Font? font = null)
		{
			theme.SetTypeVariation(variation, "Label");
			theme.SetColor("font_color", variation, color);
			theme.SetFontSize("font_size", variation, size);
			if (font is not null)
				theme.SetFont("font", variation, font);
		}

		theme.SetColor("font_color", "Label", TextColor);
		Text(HeaderLabel, HeadingColor, SmallSize, bold);
		Text(TitleLabel, TitleColor, 17, bold);
		Text(MutedLabel, MutedColor, SmallSize);
		Text(BoldLabel, TextColor, SmallSize, tight);
		Text(KeyLabel, TextColor, SmallSize, tight);
		Text(SignLabel, TitleColor, 16, bold);
		Text(PlateSmallLabel, HeadingColor, SmallSize, bold);
		Text(PlateBigLabel, TitleColor, 20, bold);
		foreach (var (variation, chip, ink) in new[] { (PausedCue, "cue-paused", AccentColor), (ArrivalCue, "cue-arrival", TitleColor), (WarningCue, "cue-warning", TroubleColor) })
		{
			Text(variation, ink, SmallSize, bold);
			theme.SetStylebox("normal", variation, Nine(chip, 4, 4, 0, 4, 1));
		}
		// Words stamped on the plate and the sign cast a shadow.
		foreach (var variation in new[] { PlateBigLabel, PlateSmallLabel, SignLabel })
		{
			theme.SetColor("font_shadow_color", variation, OutlineColor);
			theme.SetConstant("shadow_offset_x", variation, 1);
			theme.SetConstant("shadow_offset_y", variation, 2);
		}

		theme.SetStylebox("normal", "Button", Nine("button", 6, 4, 2, 4, 3));
		theme.SetStylebox("hover", "Button", Nine("button-hover", 6, 4, 2, 4, 3));
		var pressed = Nine("button-pressed", 6, 4, 2, 4, 3);
		theme.SetStylebox("pressed", "Button", pressed);
		theme.SetStylebox("hover_pressed", "Button", pressed);
		theme.SetStylebox("disabled", "Button", Nine("button-disabled", 6, 4, 2, 4, 3));
		var noFocus = Empty(0, 0, 0, 0);
		theme.SetStylebox("focus", "Button", noFocus);
		foreach (var name in new[] { "font_color", "font_focus_color" })
			theme.SetColor(name, "Button", TextColor);
		foreach (var name in new[] { "font_hover_color", "font_pressed_color", "font_hover_pressed_color" })
			theme.SetColor(name, "Button", TitleColor);
		theme.SetConstant("h_separation", "Button", 8);

		theme.SetTypeVariation(NavRow, "Button");
		theme.SetStylebox("normal", NavRow, Empty(8, 3, 8, 3));
		theme.SetStylebox("disabled", NavRow, Empty(8, 3, 8, 3));
		theme.SetStylebox("hover", NavRow, Nine("nav-hover", 6, 8, 3, 8, 3));
		var lit = Nine("nav-active", 6, 8, 3, 8, 3);
		theme.SetStylebox("pressed", NavRow, lit);
		theme.SetStylebox("hover_pressed", NavRow, lit);

		theme.SetStylebox("scroll", "VScrollBar", Nine("well", 5, 4, 0, 4, 0));
		theme.SetStylebox("grabber", "VScrollBar", Nine("grabber", 4, 4, 6, 4, 6));
		theme.SetStylebox("grabber_highlight", "VScrollBar", Nine("grabber-hover", 4, 4, 6, 4, 6));
		theme.SetStylebox("grabber_pressed", "VScrollBar", Nine("grabber-hover", 4, 4, 6, 4, 6));

		theme.SetStylebox("panel", "TooltipPanel", Nine("panel", 12, 10, 8, 10, 8));
		theme.SetColor("font_color", "TooltipLabel", TextColor);
		theme.SetFontSize("font_size", "TooltipLabel", SmallSize);

		var across = Nine("rule-h", 0, 0, 1, 0, 1);
		theme.SetStylebox("separator", "HSeparator", across);
		theme.SetConstant("separation", "HSeparator", 4);
		theme.SetStylebox("separator", "VSeparator", Nine("rule-v", 0, 1, 0, 1, 0));
		theme.SetConstant("separation", "VSeparator", 8);
		return theme;
	}

	static void Margins(StyleBox box, int left, int top, int right, int bottom)
	{
		box.SetContentMargin(Side.Left, left);
		box.SetContentMargin(Side.Top, top);
		box.SetContentMargin(Side.Right, right);
		box.SetContentMargin(Side.Bottom, bottom);
	}

	/// <summary>The pixels of a piece of HUD art, for a picture that is put together from several.</summary>
	public static Image Pixels(string name)
	{
		using var texture = GD.Load<Texture2D>(ArtPath(name));
		return texture.GetImage();
	}

	/// <summary>A piece of HUD art at its own size, as a TextureRect.</summary>
	public static TextureRect Picture(string name)
	{
		using var texture = GD.Load<Texture2D>(ArtPath(name));
		return new TextureRect
		{
			Texture = texture,
			TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
			StretchMode = TextureRect.StretchModeEnum.KeepCentered,
			MouseFilter = Control.MouseFilterEnum.Ignore,
		};
	}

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

	/// <summary>A section heading: a mark, the words in bronze, and a rule to the edge of the panel.</summary>
	public static HBoxContainer Heading(string title, string mark = "icon-mark")
	{
		var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
		row.AddThemeConstantOverride("separation", 6);
		row.AddChild(Picture(mark));
		row.AddChild(Text(title, HeaderLabel));
		row.AddChild(new HSeparator { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter });
		return row;
	}

	/// <summary>A key drawn as a key.</summary>
	public static PanelContainer Keycap(string key)
	{
		var cap = new PanelContainer
		{
			ThemeTypeVariation = KeycapPanel,
			CustomMinimumSize = new Vector2(22, 20),
			SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter,
			SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
			MouseFilter = Control.MouseFilterEnum.Ignore,
		};
		var label = Text(key, KeyLabel);
		label.HorizontalAlignment = HorizontalAlignment.Center;
		label.VerticalAlignment = VerticalAlignment.Center;
		cap.AddChild(label);
		return cap;
	}
}
