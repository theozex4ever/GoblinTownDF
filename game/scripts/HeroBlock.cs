using Godot;
using Goblins.Sim;

namespace AThousandGoblinsDeep;

/// <summary>One Hero of the inspected tile in the Inspector: portrait, class, goal, and Health and Nerve with their bars.</summary>
public partial class HeroBlock : VBoxContainer
{
	readonly Portrait _portrait = new();
	readonly Label _title = UiTheme.Text("", UiTheme.TitleLabel, wrap: true);
	readonly Label _goal = UiTheme.Text("", wrap: true);
	readonly Label _health = UiTheme.Text("", UiTheme.BoldLabel);
	readonly Label _nerve = UiTheme.Text("", UiTheme.BoldLabel);
	readonly Gauge _healthBar = new();
	readonly Gauge _nerveBar = new();
	readonly Label _sack = UiTheme.Text("", UiTheme.MutedLabel, wrap: true);
	readonly InspectorPanel.IncidentRow _incident = new() { Name = "HeroIncident" };

	public HeroBlock()
	{
		AddThemeConstantOverride("separation", 4);
		AddChild(_portrait.Beside(_title));
		AddChild(_goal);
		AddChild(_health);
		AddChild(_healthBar);
		AddChild(_nerve);
		AddChild(_nerveBar);
		AddChild(_sack);
		AddChild(_incident);
	}

	/// <summary>What the block reads, as one line each; for checks.</summary>
	public (string Title, string Goal, string Health) Text => (_title.Text, _goal.Text, _health.Text);

	/// <summary>The Nerve line; for checks.</summary>
	public string Nerve => _nerve.Text;

	/// <summary>The sack line, empty while the block shows none; for checks.</summary>
	public string Sack => _sack.Visible ? _sack.Text : "";

	/// <summary>The caption of the Event icon's words the block shows, or empty while it shows none; for checks.</summary>
	public string Incident => _incident.Visible ? _incident.Caption : "";

	public void Show(HeroReading reading)
	{
		_incident.Show(reading.Incident);
		_portrait.Sprite = HeroSprites.Of(reading.Class, reading.Index);
		_title.Text = reading.Title;
		_goal.Text = reading.Goal;
		_health.Text = $"Health {reading.Health} of {reading.MaxHealth}";
		// Olive while unhurt: a solid red bar would read as trouble. Below full it takes the map bar's red.
		_healthBar.Set(reading.Health, reading.MaxHealth, reading.Health < reading.MaxHealth ? UiTheme.Subdued(WarrenView.HealthBarColor) : UiTheme.WholeColor);
		_nerve.Text = $"Nerve {reading.Nerve} of {NerveRules.Max}";
		_nerveBar.Set(reading.Nerve, NerveRules.Max, UiTheme.Subdued(WarrenView.RoutedColor));
		_sack.Text = reading.Sack;
		_sack.Visible = reading.Sack != "";
	}
}

/// <summary>The square frame a goblin's or a Hero's own sprite sits in, at its own size, beside its name.</summary>
public partial class Portrait : PanelContainer
{
	// A Brute's sprite is the largest.
	const int Room = 48;

	readonly TextureRect _picture = new()
	{
		TextureFilter = TextureFilterEnum.Nearest,
		ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
		StretchMode = TextureRect.StretchModeEnum.KeepCentered,
		CustomMinimumSize = new Vector2(Room, Room),
		MouseFilter = MouseFilterEnum.Ignore,
	};

	public Portrait()
	{
		ThemeTypeVariation = UiTheme.PortraitPanel;
		MouseFilter = MouseFilterEnum.Ignore;
		SizeFlagsVertical = SizeFlags.ShrinkBegin;
		AddChild(_picture);
	}

	public Texture2D? Sprite
	{
		get => _picture.Texture;
		set => _picture.Texture = value;
	}

	/// <summary>A row of this portrait and, to its right, <paramref name="words"/> one under another.</summary>
	public HBoxContainer Beside(params Control[] words)
	{
		var row = new HBoxContainer();
		row.AddThemeConstantOverride("separation", 8);
		row.AddChild(this);
		var column = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, Alignment = BoxContainer.AlignmentMode.Center };
		column.AddThemeConstantOverride("separation", 1);
		row.AddChild(column);
		foreach (var word in words)
			column.AddChild(word);
		return row;
	}
}
