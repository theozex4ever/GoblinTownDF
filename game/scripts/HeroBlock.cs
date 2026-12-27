using Godot;
using Goblins.Sim;

namespace AThousandGoblinsDeep;

/// <summary>One Hero of the inspected tile in the Inspector: portrait, class, goal, and Health and Nerve with their pips.</summary>
public partial class HeroBlock : VBoxContainer
{
	readonly Portrait _portrait = new();
	readonly Label _name = UiTheme.Text("", UiTheme.NameLabel, wrap: true);
	readonly Label _goal = UiTheme.Text("", wrap: true);
	readonly Label _health = UiTheme.Text("");
	readonly Label _nerve = UiTheme.Text("");
	readonly Gauge _healthBar = new();
	readonly Gauge _nerveBar = new();
	readonly Label _sack = UiTheme.Text("", UiTheme.MutedLabel, wrap: true);
	readonly InspectorPanel.IncidentRow _incident = new() { Name = "HeroIncident" };
	string _title = "";

	public HeroBlock()
	{
		AddThemeConstantOverride("separation", 4);
		var meters = new VBoxContainer();
		meters.AddThemeConstantOverride("separation", 0);
		foreach (var each in new Control[] { _health, _healthBar, _nerve, _nerveBar })
			meters.AddChild(each);
		AddChild(_portrait.Beside(_name, _goal, meters));
		AddChild(_sack);
		AddChild(_incident);
	}

	/// <summary>What the block reads, as one line each; for checks.</summary>
	public (string Title, string Goal, string Health) Text => (_title, _goal.Text, _health.Text);

	/// <summary>The Nerve line; for checks.</summary>
	public string Nerve => _nerve.Text;

	/// <summary>The sack line, empty while the block shows none; for checks.</summary>
	public string Sack => _sack.Visible ? _sack.Text : "";

	/// <summary>The caption of the Event icon's words the block shows, or empty while it shows none; for checks.</summary>
	public string Incident => _incident.Visible ? _incident.Caption : "";

	public void Show(HeroReading reading)
	{
		_incident.Show(reading.Incident);
		_title = reading.Title;
		_portrait.Show(HeroSprites.Of(reading.Class, reading.Index), "Hero");
		_name.Text = reading.Class.ToString();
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

/// <summary>A goblin or a Hero sitting for its picture in an iron frame, its own sprite at twice its size, with what it is written underneath.</summary>
public partial class Portrait : VBoxContainer
{
	// A Grunt from its hat to its feet. Whoever is larger is cut off at the knee.
	static readonly Vector2 Room = new(82, 98);

	readonly Control _window = new() { CustomMinimumSize = Room, ClipContents = true, MouseFilter = MouseFilterEnum.Ignore };
	readonly TextureRect _picture = new() { TextureFilter = TextureFilterEnum.Nearest, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, MouseFilter = MouseFilterEnum.Ignore };
	readonly Label _kind = UiTheme.Text("", UiTheme.MutedLabel);

	public Portrait()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		SizeFlagsVertical = SizeFlags.ShrinkBegin;
		AddThemeConstantOverride("separation", 0);
		var frame = new PanelContainer { ThemeTypeVariation = UiTheme.PortraitPanel, MouseFilter = MouseFilterEnum.Ignore };
		AddChild(frame);
		frame.AddChild(_window);
		_window.AddChild(_picture);
		_kind.HorizontalAlignment = HorizontalAlignment.Center;
		AddChild(_kind);
	}

	public Texture2D? Sprite => _picture.Texture;

	public void Show(Texture2D sprite, string kind)
	{
		_kind.Text = kind;
		if (sprite == _picture.Texture)
			return;
		_picture.Texture = sprite;
		_picture.Size = sprite.GetSize() * 2;
		_picture.Position = new Vector2(((Room.X - _picture.Size.X) / 2), Mathf.Max(0, Room.Y - _picture.Size.Y)).Round();
	}

	/// <summary>A row of this portrait and, to its right, <paramref name="parts"/> one under another.</summary>
	public HBoxContainer Beside(params Control[] parts)
	{
		var row = new HBoxContainer();
		row.AddThemeConstantOverride("separation", 10);
		row.AddChild(this);
		var column = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
		column.AddThemeConstantOverride("separation", 2);
		row.AddChild(column);
		foreach (var part in parts)
			column.AddChild(part);
		return row;
	}
}
