using System;
using Godot;
using Goblins.Sim;

namespace AThousandGoblinsDeep;

/// <summary>
/// Pause, Speed and the viewed level as buttons, plus the clock and the Party's news. It only reports clicks; <see cref="Main"/> turns them into
/// the same Commands the keys send, then calls <see cref="Sync"/> so the buttons show the state whichever way it changed.
/// The bar is a row of groups with a rule between them, so a new group is a new rule and whatever it holds.
/// </summary>
public partial class TopBar : HBoxContainer
{
	static readonly int[] Speeds = [1, 2, 4];

	// Every button, sign and readout is this tall, and the cues share it, so the bar never grows and the map never moves.
	const int Tall = 46;

	readonly Button _pause;
	readonly Label _pauseWord;
	readonly Button[] _speeds = new Button[Speeds.Length];
	readonly Button _up;
	readonly Button _down;
	readonly Label _depth;
	readonly Label _clock;
	readonly Label _zoom;
	readonly Label _paused;
	readonly Label _news;
	public const string PausedLine = "PAUSED · the warren holds its breath";
	public const string WarningLine = "Heroes are coming. They have smelt lunch.";
	public const string ArrivalLine = "HEROES ARE IN · nobody wiped their feet";

	public event Action? PauseClicked;
	public event Action<int>? SpeedClicked;
	/// <summary>-1 to go up a level, 1 to go down.</summary>
	public event Action<int>? LevelClicked;
	public event Action? OverviewClicked;

	public TopBar()
	{
		AddThemeConstantOverride("separation", 4);

		_pauseWord = Word("Pause");
		// Wide enough for "Paused", so pausing moves nothing.
		_pause = Transport("Pause", 80, toggle: true, "icon-pause", _pauseWord, UiTheme.Keycap("Space"));
		_pause.TooltipText = "Stops the clock. The goblins stop too, mid-thought, and do not mind.";
		_pause.Pressed += () => PauseClicked?.Invoke();

		for (var i = 0; i < Speeds.Length; i++)
		{
			var speed = Speeds[i];
			_speeds[i] = Transport($"Speed{speed}", 40, toggle: true, $"icon-speed-{speed}", null, Word($"{speed}×"));
			_speeds[i].TooltipText = speed == 1 ? "The warren at its natural pace, which is unhurried. Key 1."
				: $"The warren at {speed}× speed. The goblins do not notice, and would not approve. Key {speed}.";
			_speeds[i].Pressed += () => SpeedClicked?.Invoke(speed);
		}

		AddChild(new VSeparator());
		_up = Transport("DepthUp", 54, toggle: false, "icon-up", Word("Up"), UiTheme.Keycap(","));
		_up.TooltipText = "Look one level up, towards the sky and its many disappointments.";
		_up.Pressed += () => LevelClicked?.Invoke(-1);

		var sign = new PanelContainer
		{
			Name = "DepthSign",
			ThemeTypeVariation = UiTheme.SignPanel,
			CustomMinimumSize = new Vector2(172, Tall),
			MouseFilter = MouseFilterEnum.Ignore,
		};
		AddChild(sign);
		_depth = UiTheme.Text("", UiTheme.SignLabel);
		_depth.HorizontalAlignment = HorizontalAlignment.Center;
		_depth.VerticalAlignment = VerticalAlignment.Center;
		sign.AddChild(_depth);

		_down = Transport("DepthDown", 66, toggle: false, "icon-down", Word("Down"), UiTheme.Keycap("."));
		_down.TooltipText = "Look one level down, where the good stuff is.";
		_down.Pressed += () => LevelClicked?.Invoke(1);

		AddChild(new VSeparator());
		_zoom = Word("Zoom 1×");
		var zoomReadout = Readout("icon-zoom", _zoom, 68);
		zoomReadout.TooltipText = "Wheel: zoom. Middle-drag: pan. Goblins prefer their good side.";
		var overview = Transport("Overview", 94, toggle: false, "icon-overview", Word("Overview"), UiTheme.Keycap("Home"));
		overview.TooltipText = "Show the whole warren. Every corner has an opinion.";
		overview.Pressed += () => OverviewClicked?.Invoke();

		// The cues take the spacer's place and its room, so they are always on screen whatever the zoom. With none to show, they are the
		// spacer. The Party's news stacks over the pause cue, within the buttons' height.
		var cues = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
		cues.AddThemeConstantOverride("separation", 2);
		AddChild(cues);
		_news = Cue("PartyNews", cues);
		_news.Visible = false;
		_paused = Cue("PausedBanner", cues);

		_clock = Word("");
		Readout("icon-hourglass", _clock, 82);
	}

	public string DepthText => _depth.Text;
	public string PausedText => _paused.Text;
	public Label PausedBanner => _paused;
	public string NewsText => _news.Text;
	public Label NewsBanner => _news;
	public string ClockText => _clock.Text;
	public void SyncZoom(float zoom) => _zoom.Text = $"Zoom {zoom:0}×";

	static Label Word(string text)
	{
		var label = UiTheme.Text(text, UiTheme.BoldLabel);
		label.HorizontalAlignment = HorizontalAlignment.Center;
		label.VerticalAlignment = VerticalAlignment.Center;
		label.CustomMinimumSize = new Vector2(0, 17);
		return label;
	}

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
		parent.AddChild(label);
		return label;
	}

	// A transport button: its picture and word on the top line, its key (or, for a speed, its number) on the bottom one.
	Button Transport(string name, int width, bool toggle, string icon, Label? word, Control under)
	{
		// No focus, or Space would press whichever button was clicked last instead of pausing.
		var button = new Button { Name = name, ToggleMode = toggle, FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(width, Tall) };
		AddChild(button);

		var content = new VBoxContainer { Name = "Content", MouseFilter = MouseFilterEnum.Ignore, Alignment = AlignmentMode.Center };
		content.AddThemeConstantOverride("separation", 0);
		button.AddChild(content);
		content.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		(content.OffsetTop, content.OffsetBottom) = (1, -1);

		var top = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Alignment = AlignmentMode.Center, CustomMinimumSize = new Vector2(0, 19) };
		top.AddThemeConstantOverride("separation", 4);
		content.AddChild(top);
		top.AddChild(UiTheme.Picture(icon));
		if (word is not null)
			top.AddChild(word);
		content.AddChild(under);
		return button;
	}

	// A readout in a recess: its picture above its words.
	PanelContainer Readout(string icon, Label words, int width)
	{
		var well = new PanelContainer { ThemeTypeVariation = UiTheme.WellPanel, CustomMinimumSize = new Vector2(width, Tall) };
		AddChild(well);
		var column = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Alignment = AlignmentMode.Center };
		column.AddThemeConstantOverride("separation", 2);
		well.AddChild(column);
		var picture = UiTheme.Picture(icon);
		column.AddChild(picture);
		column.AddChild(words);
		return well;
	}

	// A button that cannot be used fades what is written on it, as well as taking the disabled box.
	static void Enable(Button button, bool enabled)
	{
		button.Disabled = !enabled;
		button.GetNode<Control>("Content").Modulate = enabled ? Colors.White : new Color(1, 1, 1, 0.35f);
	}

	public void Sync(SimState s, int viewZ)
	{
		_pause.SetPressedNoSignal(s.Paused);
		_pauseWord.Text = s.Paused ? "Paused" : "Pause";
		for (var i = 0; i < Speeds.Length; i++)
			_speeds[i].SetPressedNoSignal(s.Speed == Speeds[i]);
		_paused.Text = s.Paused ? PausedLine : "";
		_paused.ThemeTypeVariation = s.Paused ? UiTheme.PausedCue : "";
		Enable(_up, viewZ > 0);
		Enable(_down, viewZ < s.Depth - 1);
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
			_news.ThemeTypeVariation = arrived ? UiTheme.ArrivalCue : UiTheme.WarningCue;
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
