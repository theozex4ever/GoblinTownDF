using System;
using Godot;
using Goblins.Sim;

namespace AThousandGoblinsDeep;

/// <summary>
/// Pause, Speed and the viewed level as buttons, plus the clock and the Party's news. It only reports clicks; <see cref="Main"/> turns them into
/// the same Commands the keys send, then calls <see cref="Sync"/> so the buttons show the state whichever way it changed.
/// </summary>
public partial class TopBar : HBoxContainer
{
	static readonly int[] Speeds = [1, 2, 4];

	readonly Button _pause;
	readonly Button[] _speeds = new Button[Speeds.Length];
	readonly Button _up;
	readonly Button _down;
	readonly Label _depth;
	readonly Label _clock;
	readonly Label _zoom;
	readonly Label _paused;
	readonly Label _news;
	public const string PausedLine = "PAUSED · the warren holds its breath";
	public static readonly Color PausedColor = new(0.95f, 0.72f, 0.25f);
	static readonly StyleBoxFlat PausedStyle = CueStyle(PausedColor);
	public const string WarningLine = "Heroes are coming. They have smelt lunch.";
	public const string ArrivalLine = "HEROES ARE IN · nobody wiped their feet";
	public static readonly Color ArrivalColor = UiTheme.WarningColor;
	static readonly StyleBoxFlat ArrivalStyle = CueStyle(ArrivalColor);
	static readonly Color CueInkColor = new(0.12f, 0.10f, 0.06f);

	public event Action? PauseClicked;
	public event Action<int>? SpeedClicked;
	/// <summary>-1 to go up a level, 1 to go down.</summary>
	public event Action<int>? LevelClicked;
	public event Action? OverviewClicked;

	public TopBar()
	{
		AddThemeConstantOverride("separation", 6);

		_pause = MakeButton("Pause", "Pause · Space", toggle: true);
		_pause.TooltipText = "Stops the clock. The goblins stop too, mid-thought, and do not mind.";
		_pause.CustomMinimumSize = new Vector2(132, 0);
		_pause.Pressed += () => PauseClicked?.Invoke();

		for (var i = 0; i < Speeds.Length; i++)
		{
			var speed = Speeds[i];
			_speeds[i] = MakeButton($"Speed{speed}", $"{speed}×", toggle: true);
			_speeds[i].TooltipText = speed == 1 ? "The warren at its natural pace, which is unhurried. Key 1."
				: $"The warren at {speed}× speed. The goblins do not notice, and would not approve. Key {speed}.";
			_speeds[i].Pressed += () => SpeedClicked?.Invoke(speed);
		}

		AddChild(new VSeparator());
		_up = MakeButton("DepthUp", "Up · ,", toggle: false);
		_up.TooltipText = "Look one level up, towards the sky and its many disappointments.";
		_up.Pressed += () => LevelClicked?.Invoke(-1);
		_depth = new Label { CustomMinimumSize = new Vector2(130, 0), HorizontalAlignment = HorizontalAlignment.Center };
		AddChild(_depth);
		_down = MakeButton("DepthDown", "Down · .", toggle: false);
		_down.TooltipText = "Look one level down, where the good stuff is.";
		_down.Pressed += () => LevelClicked?.Invoke(1);

		AddChild(new VSeparator());
		_zoom = UiTheme.Text("Zoom 1×", UiTheme.MutedLabel);
		_zoom.SizeFlagsVertical = SizeFlags.ShrinkCenter;
		_zoom.TooltipText = "Wheel: zoom. Middle-drag: pan. Goblins prefer their good side.";
		AddChild(_zoom);
		var overview = MakeButton("Overview", "Overview · Home", toggle: false);
		overview.TooltipText = "Show the whole warren. Every corner has an opinion.";
		overview.Pressed += () => OverviewClicked?.Invoke();

		// The cues take the spacer's place and its room, so they are always on screen whatever the zoom. With none to show, they are the
		// spacer. The Party's news stacks over the pause cue, within the buttons' height, so the bar never grows and the map never moves.
		var cues = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
		cues.AddThemeConstantOverride("separation", 0);
		AddChild(cues);
		_news = Cue("PartyNews", cues);
		_news.Visible = false;
		_paused = Cue("PausedBanner", cues);
		_paused.AddThemeColorOverride("font_color", CueInkColor);
		_clock = UiTheme.Text("", UiTheme.MutedLabel);
		_clock.SizeFlagsVertical = SizeFlags.ShrinkCenter;
		AddChild(_clock);
	}

	public string DepthText => _depth.Text;
	public string PausedText => _paused.Text;
	public Label PausedBanner => _paused;
	public string NewsText => _news.Text;
	public Label NewsBanner => _news;
	public string ClockText => _clock.Text;
	public void SyncZoom(float zoom) => _zoom.Text = $"Zoom {zoom:0}×";

	static StyleBoxFlat CueStyle(Color fill) =>
		new() { BgColor = fill, CornerRadiusTopLeft = 3, CornerRadiusTopRight = 3, CornerRadiusBottomLeft = 3, CornerRadiusBottomRight = 3 };

	static Label Cue(string name, Container parent)
	{
		var label = new Label
		{
			Name = name,
			SizeFlagsVertical = SizeFlags.ExpandFill,
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center,
			ClipText = true,
			MouseFilter = MouseFilterEnum.Ignore,
		};
		label.AddThemeFontSizeOverride("font_size", 12);
		parent.AddChild(label);
		return label;
	}

	Button MakeButton(string name, string text, bool toggle)
	{
		// No focus, or Space would press whichever button was clicked last instead of pausing.
		var button = new Button { Name = name, Text = text, ToggleMode = toggle, FocusMode = FocusModeEnum.None };
		AddChild(button);
		return button;
	}

	public void Sync(SimState s, int viewZ)
	{
		_pause.SetPressedNoSignal(s.Paused);
		_pause.Text = s.Paused ? "Paused · Space" : "Pause · Space";
		for (var i = 0; i < Speeds.Length; i++)
			_speeds[i].SetPressedNoSignal(s.Speed == Speeds[i]);
		_paused.Text = s.Paused ? PausedLine : "";
		if (s.Paused)
			_paused.AddThemeStyleboxOverride("normal", PausedStyle);
		else
			_paused.RemoveThemeStyleboxOverride("normal");
		_up.Disabled = viewZ <= 0;
		_down.Disabled = viewZ >= s.Depth - 1;
		_depth.Text = $"Depth {viewZ} · {BandName(viewZ)}";
		SyncClock(s);
	}

	public void SyncClock(SimState s)
	{
		_clock.Text = $"Tick {s.Tick}";
		SyncNews(s);
	}

	// Read from the state alone, so a loaded save shows what the run did: the warning line until the Party comes, then the
	// arrival banner for as long as any Hero is up in the warren.
	void SyncNews(SimState s)
	{
		var arrived = false;
		for (var h = 0; h < s.HeroCount; h++)
			arrived |= HeroSystem.IsUp(s, h);
		var news = arrived ? ArrivalLine : s.HeroCount == 0 && s.PartyWarningTick > 0 ? WarningLine : "";

		if (_news.Text != news)
		{
			_news.Text = news;
			_news.Visible = news != "";
			_news.AddThemeColorOverride("font_color", arrived ? CueInkColor : ArrivalColor);
			if (arrived)
				_news.AddThemeStyleboxOverride("normal", ArrivalStyle);
			else
				_news.RemoveThemeStyleboxOverride("normal");
		}
		// An empty pause cue only holds the room open while there is no news to fill it.
		_paused.Visible = s.Paused || news == "";
	}

	// The bands from the GDD's World and z-levels table.
	public static string BandName(int z) => z switch
	{
		0 => "Surface",
		<= 3 => "Dirt",
		<= 9 => "Stone",
		<= 13 => "Ore",
		_ => "The Deep",
	};
}
