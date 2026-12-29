using System;
using System.Linq;
using Godot;
using Goblins.Sim;

namespace AThousandGoblinsDeep;

/// <summary>
/// Everything that hangs over the map: the banner and the store tags, the news, the time plate, the shaft, the Inspector's board, the Tools' belt
/// and the two slots in the corner. It lays the pieces out and passes their clicks on; it reads the sim's state and never writes it.
/// The pieces stop the mouse, so a click on one never reaches the map; everything else lets it through to <see cref="Main"/>.
/// </summary>
public partial class Hud : Control
{
	const int Edge = 14;
	const int BoardWide = 338, BoardTall = 236;
	// The board with nothing to show: a plank with one line on it.
	const int PlankTall = 46;

	/// <summary>
	/// How far in from the left, top, right and foot of the screen the pieces reach over the map. The whole map at 1× lies clear of them all in the
	/// default window, and in any view the map can be panned until its edge is.
	/// </summary>
	public const int ReachLeft = Edge + BoardWide, ReachTop = NewsSign.Foot, ReachRight = Edge + DepthGauge.Wide, ReachFoot = ToolBelt.Tall;

	readonly SummaryPanel _summary = new() { Name = "Summary" };
	readonly NewsSign _news = new() { Name = "News" };
	readonly TimePlate _time = new() { Name = "Time" };
	readonly DepthGauge _depth = new() { Name = "Depth" };
	readonly PanelContainer _board = new() { Name = "InspectorBoard", ThemeTypeVariation = UiTheme.BoardPanel };
	readonly InspectorPanel _inspector = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
	readonly ToolBelt _belt = new() { Name = "Belt" };
	readonly ToolNote _note = new() { Name = "Note" };
	readonly ColourKey _key = new() { Name = "ColourKey", Visible = false };
	readonly SlotButton _overview;
	readonly SlotButton _keySlot;
	Control? _audioPanel;
	Button? _audioButton;
	readonly Label _zoom = UiTheme.Text("1×");

	public event Action? PauseClicked;
	public event Action<int>? SpeedClicked;
	/// <summary>How many levels to go down: -1 for one up.</summary>
	public event Action<int>? LevelClicked;
	public event Action? OverviewClicked;
	public event Action<Tool>? ToolClicked;

	/// <summary>The Inspector's scroll area. A tile of seven goblins scrolls inside it and never grows the board.</summary>
	public ScrollContainer InspectorScroll { get; } = new() { Name = "InspectorScroll", HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };

	public Hud()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		UiTheme.ApplyTo(this);

		AddChild(_summary);
		Pin(_summary, LayoutPreset.TopLeft, Edge, 0);

		// The news hangs in what the tags and the time plate leave between them, and the belt in what the board and the corner slots do.
		var top = Space(LayoutPreset.TopWide, Edge + 124 + 5 * 82 + 4, Edge + TimePlate.Wide + 4);
		top.AddChild(_news);
		Pin(_news, LayoutPreset.CenterTop, 0, 0);
		_news.GrowVertical = GrowDirection.Begin;
		(_news.OffsetTop, _news.OffsetBottom) = (NewsSign.Foot, NewsSign.Foot);

		AddChild(_time);
		Pin(_time, LayoutPreset.TopRight, -Edge, 10);
		AddChild(_depth);
		Pin(_depth, LayoutPreset.TopRight, -Edge, 108);

		AddChild(_board);
		_board.CustomMinimumSize = new Vector2(BoardWide, PlankTall);
		Pin(_board, LayoutPreset.BottomLeft, Edge, -Edge);
		_board.AddChild(InspectorScroll);
		InspectorScroll.AddChild(_inspector);

		const int corner = Edge + 2 * SlotButton.Side + 6;
		var foot = Space(LayoutPreset.BottomWide, ReachLeft, corner);
		foot.AddChild(_belt);
		Pin(_belt, LayoutPreset.CenterBottom, 0, 0);
		foot.AddChild(_note);
		Pin(_note, LayoutPreset.CenterBottom, 0, -ToolBelt.Tall - 14);

		_keySlot = new SlotButton("ColourKeyToggle", Mark("?"))
		{
			ToggleMode = true,
			TooltipText = "What the colours mean, as far as anybody has agreed.",
		};
		_keySlot.Toggled += shown => _key.Visible = shown;
		AddChild(_keySlot);
		Pin(_keySlot, LayoutPreset.BottomRight, -Edge, -4);
		_overview = new SlotButton("Overview", UiTheme.Picture("icon-overview", 2), "Home")
		{
			TooltipText = "Show the whole warren. Every corner has an opinion. Wheel: zoom. Middle-drag: pan.",
		};
		_overview.Pressed += () => OverviewClicked?.Invoke();
		_overview.AddChild(_zoom);
		_zoom.Position = new Vector2(8, 2);
		AddChild(_overview);
		Pin(_overview, LayoutPreset.BottomRight, -Edge - SlotButton.Side - 4, -4);

		AddChild(_key);
		_key.SetAnchorsAndOffsetsPreset(LayoutPreset.RightWide);
		(_key.OffsetLeft, _key.OffsetTop, _key.OffsetRight, _key.OffsetBottom) = (-ReachRight - 8 - 330, 108, -ReachRight - 8, -ToolBelt.Tall - 8);

		_time.PauseClicked += () => PauseClicked?.Invoke();
		_time.SpeedClicked += speed => SpeedClicked?.Invoke(speed);
		_depth.LevelClicked += levels => LevelClicked?.Invoke(levels);
		_belt.ToolClicked += tool => ToolClicked?.Invoke(tool);
	}

	// A piece at its own size, held by the corner or edge the preset names. Its offsets leave it no room of its own, so it is always just as large as
	// what is on it needs, and grows and shrinks away from where it is held.
	static void Pin(Control piece, LayoutPreset preset, int x, int y)
	{
		piece.SetAnchorsAndOffsetsPreset(preset, LayoutPresetMode.KeepSize);
		var (right, bottom) = (preset is LayoutPreset.TopRight or LayoutPreset.BottomRight, preset is LayoutPreset.BottomLeft or LayoutPreset.BottomRight or LayoutPreset.CenterBottom);
		piece.GrowHorizontal = right ? GrowDirection.Begin : preset is LayoutPreset.CenterTop or LayoutPreset.CenterBottom ? GrowDirection.Both : GrowDirection.End;
		piece.GrowVertical = bottom ? GrowDirection.Begin : GrowDirection.End;
		(piece.OffsetLeft, piece.OffsetRight, piece.OffsetTop, piece.OffsetBottom) = (x, x, y, y);
	}

	// A strip along the top or the foot of the screen, between pieces that far in from its ends.
	Control Space(LayoutPreset preset, int left, int right)
	{
		var space = new Control { MouseFilter = MouseFilterEnum.Ignore };
		AddChild(space);
		space.SetAnchorsAndOffsetsPreset(preset);
		(space.OffsetLeft, space.OffsetRight) = (left, -right);
		return space;
	}

	static Label Mark(string text)
	{
		var mark = UiTheme.Text(text, UiTheme.HordeLabel);
		mark.CustomMinimumSize = new Vector2(SlotButton.Side, SlotButton.Side);
		mark.HorizontalAlignment = HorizontalAlignment.Center;
		mark.VerticalAlignment = VerticalAlignment.Center;
		return mark;
	}

	/// <summary>The pieces the pointer cannot reach the map through.</summary>
	public Control[] Pieces => [.. _summary.GetChildren().Cast<Control>(), _news, _time, _depth, _board, _belt, _overview, _keySlot, _key];

	/// <summary>Whether the pointer at <paramref name="position"/> is on a piece, and not on the map.</summary>
	public bool Covers(Vector2 position) => Pieces.Any(piece => piece.Visible && piece.GetGlobalRect().HasPoint(position))
		|| Covers(_audioButton, position) || Covers(_audioPanel, position);

	static bool Covers(Control? piece, Vector2 position) => piece is { Visible: true } && piece.GetGlobalRect().HasPoint(position);

	public void AddAudioControls(Control panel)
	{
		_audioButton = new Button
		{
			Name = "AudioToggle", Text = "Audio", ToggleMode = true, FocusMode = FocusModeEnum.None,
			TooltipText = "Volume controls (M)",
		};
		AddChild(_audioButton);
		Pin(_audioButton, LayoutPreset.TopRight, -Edge, 79);
		_audioPanel = panel;
		AddChild(panel);
		Pin(panel, LayoutPreset.TopRight, -Edge - DepthGauge.Wide - 8, 108);
		panel.Visible = false;
		_audioButton.Toggled += opened => panel.Visible = opened;
	}

	public void ToggleAudio()
	{
		if (_audioButton is not null)
			_audioButton.ButtonPressed = !_audioButton.ButtonPressed;
	}

	public string DepthText => _depth.Text;
	public string DayText => _time.DayText;
	public string TickText => _time.TickText;
	public string ToolHint => _note.Hint;
	/// <summary>The hanging sign's two lines, for layout checks.</summary>
	public Label NewsBanner => _news.News;
	public Label PausedBanner => _news.Paused;

	/// <summary>Every button and readout shows the sim and view as they are now, however they got that way.</summary>
	public void Sync(SimState s, int viewZ, Tool tool)
	{
		SyncClock(s);
		_depth.Sync(s, viewZ);
		_belt.Sync(tool);
		_note.Sync(tool);
	}

	public void SyncClock(SimState s)
	{
		_time.Sync(s);
		_news.Show(s);
	}

	public void SyncZoom(float zoom) => _zoom.Text = $"{zoom:0}×";
	public void ShowSummary(WarrenSummary summary) => _summary.Show(summary);

	public void ShowInspection(Inspection inspection)
	{
		_inspector.Show(inspection);
		_board.CustomMinimumSize = new Vector2(BoardWide, inspection.Title == "" ? PlankTall : BoardTall);
	}

	/// <summary>The note over the belt gets out of the pointer's way.</summary>
	public void PointAt(Vector2 pointer) => _note.MakeWay(pointer);
}
