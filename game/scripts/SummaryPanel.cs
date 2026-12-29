using Godot;
using Goblins.Sim;

namespace AThousandGoblinsDeep;

/// <summary>
/// Hangs the <see cref="WarrenSummary"/> along the top of the screen: the horde's banner, with the goblins by state and the dead, then a tag per
/// material with what is stored on Piles written large and what is loose written small.
/// </summary>
public partial class SummaryPanel : HBoxContainer
{
	static readonly Goblins.Sim.Material[] Shown =
		[Goblins.Sim.Material.Grub, Goblins.Sim.Material.Grog, Goblins.Sim.Material.Fungus, Goblins.Sim.Material.Dirt, Goblins.Sim.Material.Stone];
	static readonly Vector2 TagSize = new(76, 68);

	readonly PanelContainer _banner = new() { ThemeTypeVariation = UiTheme.BannerPanel, CustomMinimumSize = new Vector2(124, 0), SizeFlagsVertical = SizeFlags.ShrinkBegin };
	readonly Label _goblins = UiTheme.Text("", UiTheme.HordeLabel);
	readonly Label[] _states = new Label[4];
	readonly Label _guards = UiTheme.Text("");
	readonly PanelContainer[] _tags = new PanelContainer[Shown.Length];
	readonly Label[] _stored = new Label[Shown.Length];
	readonly Label[] _loose = new Label[Shown.Length];
	readonly bool[] _short = new bool[Shown.Length];
	/// <summary>The line counting the Starving, hidden while there are none.</summary>
	public Label StarvingLine { get; } = UiTheme.Text("");
	/// <summary>The line counting the dead, hidden while there are none.</summary>
	public Label DeadLine { get; } = UiTheme.Text("");

	public SummaryPanel()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		AddThemeConstantOverride("separation", 6);
		AddChild(_banner);
		var rows = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
		rows.AddThemeConstantOverride("separation", -4);
		_banner.AddChild(rows);

		var count = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
		count.AddThemeConstantOverride("separation", 4);
		rows.AddChild(count);
		count.AddChild(UiTheme.Picture("icon-goblin", 2));
		_goblins.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		_goblins.HorizontalAlignment = HorizontalAlignment.Center;
		count.AddChild(_goblins);
		foreach (var (color, i) in new[] { (UiTheme.TextColor, 0), (UiTheme.TextColor, 1), (UiTheme.AccentColor, 2), (UiTheme.SleepColor, 3) })
		{
			_states[i] = UiTheme.Text("");
			_states[i].AddThemeColorOverride("font_color", color);
			rows.AddChild(_states[i]);
		}
		StarvingLine.AddThemeColorOverride("font_color", UiTheme.WarningColor);
		rows.AddChild(StarvingLine);
		DeadLine.AddThemeColorOverride("font_color", UiTheme.MutedColor);
		rows.AddChild(DeadLine);
		rows.AddChild(_guards);

		for (var i = 0; i < Shown.Length; i++)
			AddChild(_tags[i] = Tag(Shown[i], out _stored[i], out _loose[i]));
		Show(new WarrenSummary());
	}

	static PanelContainer Tag(Goblins.Sim.Material material, out Label stored, out Label loose)
	{
		var tag = new PanelContainer { Name = $"Store{material}", ThemeTypeVariation = UiTheme.StorePanel, CustomMinimumSize = TagSize, SizeFlagsVertical = SizeFlags.ShrinkBegin };
		var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
		row.AddThemeConstantOverride("separation", 0);
		tag.AddChild(row);
		row.AddChild(UiTheme.Sized(MaterialSprites.Get(material), new Vector2(36, 36)));
		var numbers = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ExpandFill, Alignment = AlignmentMode.Center };
		numbers.AddThemeConstantOverride("separation", -8);
		row.AddChild(numbers);
		stored = UiTheme.Text("", UiTheme.CountLabel);
		loose = UiTheme.Text("", UiTheme.MutedLabel);
		foreach (var label in new[] { stored, loose })
		{
			label.HorizontalAlignment = HorizontalAlignment.Center;
			numbers.AddChild(label);
		}
		return tag;
	}

	public void Show(WarrenSummary summary)
	{
		SetText(_goblins, summary.Goblins.ToString());
		SetText(_guards, $"{summary.Brutes} / {summary.GuardPosts} Brutes");
		_guards.Visible = summary.GuardPosts > 0 || summary.Brutes > 0;
		SetText(_states[0], $"{summary.Working} working");
		SetText(_states[1], $"{summary.Idle} idle");
		SetText(_states[2], $"{summary.Craving} craving");
		SetText(_states[3], $"{summary.Asleep} asleep");
		SetText(StarvingLine, summary.Starving > 0 ? $"{summary.Starving} Starving" : "");
		StarvingLine.Visible = summary.Starving > 0;
		SetText(DeadLine, summary.Dead > 0 ? $"{summary.Dead} dead" : "");
		DeadLine.Visible = summary.Dead > 0;
		var words = $"{(summary.Goblins == 1 ? "1 goblin" : $"{summary.Goblins} goblins")}, each of them counted once, and each of them sure it was twice."
			+ (summary.Starving > 0 ? $"\n{summary.Starving} Starving, and very dignified about it." : "")
			+ (summary.Dead > 0 ? $"\n{summary.Dead} dead, and not pulling their weight." : "");
		words += $"\n{summary.Brutes} Brutes for {summary.GuardPosts} Guard Posts.";
		if (_banner.TooltipText != words)
			_banner.TooltipText = words;

		for (var i = 0; i < Shown.Length; i++)
		{
			var (material, stored, loose) = (Shown[i], summary.Stored(Shown[i]), summary.Loose(Shown[i]));
			var isShort = IsShort(summary, material);
			var changed = SetText(_stored[i], stored.ToString()) | SetText(_loose[i], loose > 0 ? $"+{loose}" : "") | isShort != _short[i];
			if (!changed)
				continue;
			_short[i] = isShort;
			// Red when there is not one each to eat or drink; a zero of anything else is muted, so the eye goes to what the warren has.
			_stored[i].AddThemeColorOverride("font_color", _short[i] ? UiTheme.WarningColor : stored == 0 ? UiTheme.MutedColor : UiTheme.TitleColor);
			_loose[i].Visible = loose > 0;
			_tags[i].TooltipText = $"{material}: {stored} stored on Piles, {loose} loose, on the floor or in somebody's hands."
				+ (_short[i] ? " Not enough to go round, and everyone has noticed." : "");
		}
	}

	static bool IsShort(WarrenSummary summary, Goblins.Sim.Material material) =>
		material is Goblins.Sim.Material.Grub or Goblins.Sim.Material.Grog && summary.Stored(material) + summary.Loose(material) < summary.Goblins;

	// Whether the words changed: a Label is laid out again each time it is set, even to the same.
	static bool SetText(Label label, string text)
	{
		if (label.Text == text)
			return false;
		label.Text = text;
		return true;
	}
}
