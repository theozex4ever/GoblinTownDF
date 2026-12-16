using System;
using System.Collections.Generic;
using Godot;

namespace AThousandGoblinsDeep;

/// <summary>
/// One navigation row per Tool, grouped Dig, Rooms and Traps, with the picked Tool's hint beneath. It only reports clicks;
/// <see cref="Main"/> picks the Tool and calls <see cref="Sync"/>, so the rows follow the keys too.
/// </summary>
public partial class ToolPalette : VBoxContainer
{
	const int RowHeight = 31;

	readonly Dictionary<Tool, (Button Button, PanelContainer Keycap)> _rows = new();
	readonly Label _hint;

	public event Action<Tool>? ToolClicked;

	public ToolPalette()
	{
		AddThemeConstantOverride("separation", 1);
		AddSection("DIG", ToolInfo.DigTools);
		AddGap(5);
		AddSection("ROOMS", ToolInfo.RoomTools);
		AddGap(5);
		AddSection("TRAPS", ToolInfo.TrapTools);
		AddGap(7);
		var box = new PanelContainer { ThemeTypeVariation = UiTheme.WellPanel, MouseFilter = MouseFilterEnum.Ignore };
		AddChild(box);
		_hint = UiTheme.Text("", UiTheme.MutedLabel, wrap: true);
		_hint.AddThemeConstantOverride("line_spacing", 0);
		box.AddChild(_hint);
	}

	public string Hint => _hint.Text;

	void AddGap(int height) => AddChild(new Control { CustomMinimumSize = new Vector2(0, height), MouseFilter = MouseFilterEnum.Ignore });

	void AddSection(string title, Tool[] tools)
	{
		AddChild(UiTheme.Heading(title));
		foreach (var tool in tools)
		{
			var button = new Button
			{
				Name = $"Tool{tool}",
				Text = ToolInfo.Label(tool),
				TooltipText = ToolInfo.Tooltip(tool),
				ThemeTypeVariation = UiTheme.NavRow,
				ToggleMode = true,
				// No focus, or Space would press the last Tool clicked instead of pausing.
				FocusMode = FocusModeEnum.None,
				Alignment = HorizontalAlignment.Left,
				CustomMinimumSize = new Vector2(0, RowHeight),
				TextureFilter = TextureFilterEnum.Nearest,
			};
			using (var badge = Badge(tool))
				button.Icon = badge;
			button.Pressed += () => ToolClicked?.Invoke(tool);
			AddChild(button);

			var keycap = UiTheme.Keycap(OS.GetKeycodeString(ToolInfo.KeyOf(tool)));
			button.AddChild(keycap);
			keycap.SetAnchorsPreset(LayoutPreset.CenterRight);
			(keycap.OffsetLeft, keycap.OffsetRight, keycap.OffsetTop, keycap.OffsetBottom) = (-30, -6, -11, 11);
			_rows[tool] = (button, keycap);
		}
	}

	const int BadgeSize = 24;

	// The Tool's picture on a little tile. A Room's tile is its tint over Floor, as the map paints it, so the row and the Room match.
	static ImageTexture Badge(Tool tool)
	{
		var room = RoomSprites.ForTool(tool);
		var ground = room == Goblins.Sim.RoomKind.None ? UiTheme.BadgeColor : UiTheme.Subdued(ToolInfo.Swatch(tool)).Darkened(0.35f);
		using var image = Image.CreateEmpty(BadgeSize, BadgeSize, false, Image.Format.Rgba8);
		image.Fill(UiTheme.OutlineColor);
		image.FillRect(new Rect2I(1, 1, BadgeSize - 2, BadgeSize - 2), ground.Lightened(0.15f));
		image.FillRect(new Rect2I(2, 2, BadgeSize - 3, BadgeSize - 3), ground.Darkened(0.25f));
		image.FillRect(new Rect2I(2, 2, BadgeSize - 4, BadgeSize - 4), ground);

		// A Room or a Spike wears its map art, a clean half of the 36 px sprite.
		using var art = ToolInfo.IconName(tool) is { } icon ? UiTheme.Pixels(icon)
			: (tool == Tool.Trap ? SpikeSprites.Armed : RoomSprites.Get(room)).GetImage();
		art.Convert(Image.Format.Rgba8);
		if (art.GetWidth() > WarrenView.CellSize)
			art.Resize(WarrenView.CellSize, WarrenView.CellSize, Image.Interpolation.Bilinear);
		var corner = (BadgeSize - WarrenView.CellSize) / 2;
		image.BlendRect(art, new Rect2I(0, 0, art.GetWidth(), art.GetHeight()), new Vector2I(corner, corner));
		return ImageTexture.CreateFromImage(image);
	}

	public void Sync(Tool picked)
	{
		foreach (var (tool, row) in _rows)
		{
			row.Button.SetPressedNoSignal(tool == picked);
			row.Keycap.ThemeTypeVariation = tool == picked ? UiTheme.KeycapActivePanel : UiTheme.KeycapPanel;
		}
		_hint.Text = ToolInfo.Hint(picked);
	}
}
