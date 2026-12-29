using System;
using System.Collections.Generic;
using Godot;

namespace AThousandGoblinsDeep;

/// <summary>
/// The timber belt along the foot of the screen, with a slot per Tool: Dig, Rooms and Traps, a strap between each. It only reports clicks;
/// <see cref="Main"/> picks the Tool and calls <see cref="Sync"/>, so the slots follow the keys too. The picked Tool's slot stands out of the belt.
/// </summary>
public partial class ToolBelt : Control
{
	/// <summary>How far the timber stands up from the foot of the screen. The straps' ends stand a little higher, and are not in the way of anything.</summary>
	public const int Tall = 76;
	const int SlotTop = 8;
	const int PickedTop = 2;

	readonly Dictionary<Tool, SlotButton> _slots = new();

	public event Action<Tool>? ToolClicked;

	public ToolBelt()
	{
		var timber = UiTheme.Picture("belt");
		AddChild(timber);
		CustomMinimumSize = Size = new Vector2(timber.Size.X, Tall);
		timber.Position = new Vector2(0, Tall - timber.Size.Y);
		Hang(ToolInfo.DigTools, 26);
		Hang(ToolInfo.RoomTools, 186);
		Hang(ToolInfo.TrapTools, 548);
	}

	// A group's slots, side by side from x.
	void Hang(Tool[] tools, int x)
	{
		foreach (var tool in tools)
		{
			using var art = ToolInfo.IconName(tool) is { } icon ? GD.Load<Texture2D>(UiTheme.ArtPath(icon)) : null;
			var picture = art ?? (tool switch
			{
				Tool.Trap => SpikeSprites.Armed,
				Tool.Guard => GoblinSprites.Brute(0),
				_ => RoomSprites.Get(RoomSprites.ForTool(tool)),
			});
			var slot = new SlotButton($"Tool{tool}", SlotButton.Picture(picture), OS.GetKeycodeString(ToolInfo.KeyOf(tool)))
			{
				ToggleMode = true,
				TooltipText = $"{ToolInfo.Label(tool)}. {ToolInfo.Tooltip(tool)}",
				Position = new Vector2(x, SlotTop),
			};
			slot.Pressed += () => ToolClicked?.Invoke(tool);
			AddChild(slot);
			_slots[tool] = slot;
			x += SlotButton.Side + 4;
		}
	}

	public void Sync(Tool picked)
	{
		foreach (var (tool, slot) in _slots)
		{
			slot.SetPressedNoSignal(tool == picked);
			slot.Position = new Vector2(slot.Position.X, tool == picked ? PickedTop : SlotTop);
		}
	}
}

/// <summary>
/// The parchment over the belt: the picked Tool's name and how to use it. With no Tool picked it says how to begin, until the first one is.
/// It takes no clicks and goes faint when the pointer is by it, so it is never in the way of the tiles under it.
/// </summary>
public partial class ToolNote : PanelContainer
{
	// Room for the name, and beside it for two lines of the how-to.
	const int HintWidth = 400;

	readonly Label _name = UiTheme.Text("", UiTheme.InkTitleLabel);
	readonly Label _hint = UiTheme.Text("", UiTheme.InkLabel, wrap: true);
	bool _begun;

	public ToolNote()
	{
		ThemeTypeVariation = UiTheme.NotePanel;
		MouseFilter = MouseFilterEnum.Ignore;
		var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
		row.AddThemeConstantOverride("separation", 18);
		AddChild(row);
		row.AddChild(_name);
		_hint.CustomMinimumSize = new Vector2(HintWidth, 0);
		_hint.VerticalAlignment = VerticalAlignment.Center;
		row.AddChild(_hint);
	}

	public string Hint => _hint.Text;

	public void Sync(Tool picked)
	{
		_begun |= picked != Tool.None;
		_name.Text = ToolInfo.Label(picked);
		_name.Visible = picked != Tool.None;
		_hint.Text = ToolInfo.Hint(picked);
		Visible = picked != Tool.None || !_begun;
	}

	/// <summary>Faint while the pointer is on or by the note.</summary>
	public void MakeWay(Vector2 pointer) => Modulate = new Color(1, 1, 1, GetGlobalRect().Grow(12).HasPoint(pointer) ? 0.12f : 1);
}
