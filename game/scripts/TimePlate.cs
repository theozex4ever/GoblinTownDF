using System;
using Godot;
using Goblins.Sim;

namespace AThousandGoblinsDeep;

/// <summary>
/// The iron plate in the corner: the Day, the tick, and Pause and Speed as buttons. It only reports clicks; <see cref="Main"/> turns them into the
/// same Commands the keys send, then calls <see cref="Sync"/>, so the buttons show the state whichever way it changed.
/// </summary>
public partial class TimePlate : PanelContainer
{
	public const int Wide = 212;

	/// <summary>How many ticks the HUD calls a Day: four minutes at 1×. Only the HUD counts Days; the sim has never heard of them.</summary>
	public const int TicksPerDay = 2400;

	static readonly int[] Speeds = [1, 2, 4];
	static readonly string[] Hours = ["early", "noon", "late"];

	readonly Button _pause;
	readonly Button[] _speeds = new Button[Speeds.Length];
	readonly Label _day = UiTheme.Text("", UiTheme.TitleLabel);
	readonly Label _tick = UiTheme.Text("", UiTheme.MutedLabel);

	public event Action? PauseClicked;
	public event Action<int>? SpeedClicked;

	public TimePlate()
	{
		ThemeTypeVariation = UiTheme.IronPanel;
		CustomMinimumSize = new Vector2(Wide, 0);
		TooltipText = "The Day, for goblins, who only count to a few. The tick, for anyone who must be exact.";
		var rows = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
		rows.AddThemeConstantOverride("separation", 4);
		AddChild(rows);

		var clock = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
		clock.AddThemeConstantOverride("separation", 8);
		rows.AddChild(clock);
		clock.AddChild(UiTheme.Picture("icon-hourglass", 2));
		_day.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		clock.AddChild(_day);
		_tick.SizeFlagsVertical = SizeFlags.ShrinkCenter;
		clock.AddChild(_tick);

		var buttons = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
		buttons.AddThemeConstantOverride("separation", 5);
		rows.AddChild(buttons);
		_pause = Key(buttons, "Pause", "icon-pause", "Stops the clock. The goblins stop too, mid-thought, and do not mind. Key Space.");
		_pause.Pressed += () => PauseClicked?.Invoke();
		for (var i = 0; i < Speeds.Length; i++)
		{
			var speed = Speeds[i];
			_speeds[i] = Key(buttons, $"Speed{speed}", $"icon-speed-{speed}", speed == 1 ? "1×: the warren at its natural pace, which is unhurried. Key 1."
				: $"{speed}×: the goblins do not notice, and would not approve. Key {speed}.");
			_speeds[i].Pressed += () => SpeedClicked?.Invoke(speed);
		}
	}

	/// <summary>The Day and the hour, such as "Day 3, late".</summary>
	public string DayText => _day.Text;
	/// <summary>The clock in ticks.</summary>
	public string TickText => _tick.Text;

	static Button Key(Container row, string name, string icon, string tooltip)
	{
		var button = new Button
		{
			Name = name,
			ToggleMode = true,
			// No focus, or Space would press whichever button was clicked last instead of pausing.
			FocusMode = FocusModeEnum.None,
			TooltipText = tooltip,
			CustomMinimumSize = new Vector2(0, 30),
			SizeFlagsHorizontal = SizeFlags.ExpandFill,
		};
		row.AddChild(button);
		var middle = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
		button.AddChild(middle);
		middle.SetAnchorsPreset(LayoutPreset.FullRect);
		middle.AddChild(UiTheme.Picture(icon));
		return button;
	}

	public void Sync(SimState s)
	{
		_pause.SetPressedNoSignal(s.Paused);
		for (var i = 0; i < Speeds.Length; i++)
			_speeds[i].SetPressedNoSignal(s.Speed == Speeds[i]);
		_day.Text = DayOf(s.Tick);
		_tick.Text = s.Tick.ToString();
	}

	/// <summary>The Day a tick falls on, and which third of it.</summary>
	public static string DayOf(long tick) => $"Day {tick / TicksPerDay + 1}, {Hours[tick % TicksPerDay * Hours.Length / TicksPerDay]}";
}
