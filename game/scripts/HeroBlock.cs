using Godot;

namespace AThousandGoblinsDeep;

/// <summary>One Hero of the inspected tile in the Inspector: class, goal, and Health with its bar.</summary>
public partial class HeroBlock : VBoxContainer
{
	readonly Label _title = UiTheme.Text("", UiTheme.TitleLabel);
	readonly Label _goal = UiTheme.Text("", wrap: true);
	readonly Label _health = new();
	readonly Label _sack = UiTheme.Text("", wrap: true);
	readonly ProgressBar _bar = new() { ShowPercentage = false, CustomMinimumSize = new Vector2(0, 12), MouseFilter = MouseFilterEnum.Ignore };

	public HeroBlock()
	{
		AddThemeConstantOverride("separation", 4);
		AddChild(_title);
		AddChild(_goal);
		AddChild(_health);
		AddChild(_bar);
		AddChild(_sack);
		Fill("background", WarrenView.HealthBarBackColor);
	}

	/// <summary>What the block reads, as one line each; for checks.</summary>
	public (string Title, string Goal, string Health) Text => (_title.Text, _goal.Text, _health.Text);

	/// <summary>The sack line, empty while the block shows none; for checks.</summary>
	public string Sack => _sack.Visible ? _sack.Text : "";

	public void Show(HeroReading reading)
	{
		_title.Text = reading.Title;
		_goal.Text = reading.Goal;
		_health.Text = $"Health {reading.Health} of {reading.MaxHealth}";
		_bar.MaxValue = reading.MaxHealth;
		_bar.Value = reading.Health;
		_sack.Text = reading.Sack;
		_sack.Visible = reading.Sack != "";
		// Green while unhurt: a solid red bar would read as trouble. Below full it takes the map bar's red.
		Fill("fill", reading.Health < reading.MaxHealth ? WarrenView.HealthBarColor : UiTheme.AccentColor);
	}

	// The bar keeps its own reference to the box, so the wrapper is disposed at once.
	void Fill(string part, Color color)
	{
		using var box = new StyleBoxFlat { BgColor = color };
		_bar.AddThemeStyleboxOverride(part, box);
	}
}
