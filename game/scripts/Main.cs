using System;
using Godot;
using Goblins.Sim;

namespace AThousandGoblinsDeep;

public partial class Main : Node
{
	Simulation _sim = null!;
	WarrenView _view = null!;
	Control _mapFrame = null!;
	bool _panning;
	Vector2 _panPointer;
	TopBar _topBar = null!;
	ToolPalette _palette = null!;
	InspectorPanel _inspector = null!;
	ScrollContainer _inspectorScroll = null!;
	// The tile the Inspector shows, or -1 for none; the Inspector's scroll goes back to the top when it changes.
	int _inspectedTile = -1;
	SummaryPanel _summaryPanel = null!;
	readonly WarrenSummary _summary = new();
	// The map cell under the cursor, from the last mouse motion; kept so the Inspector follows the sim as it changes the tile.
	Vector2I _hoverCell = new(-1, -1);
	// Where the pointer last was, and where the map stood then: the map can move under a still pointer (the window
	// resized, a panel grown), and the hovered cell must follow the pointer, not the map.
	Vector2 _pointer = new(-1, -1);
	Vector2 _hoverOrigin;
	SelectionGesture _selection = null!;
	SelectionGesture _removal = null!;
	int _viewZ;
	// The live Event icons: presentation of the sim's incident events, aged by unpaused real time. Never written to the sim.
	readonly EventIconBoard _icons = new();
	// A monotonic presentation clock: Godot may cap frame delta after a hitch. Never used by the sim.
	internal Func<ulong> IconClock { get; init; } = Time.GetTicksUsec;
	ulong _iconTimeUsec;
	// The tool stays picked until Escape or its own key puts it away.
	Tool _tool = Tool.None;
	// The game's own command line, after `--`. A check that wants a seed or a replay sets it.
	internal string[] Arguments { get; init; } = OS.GetCmdlineUserArgs();
	// Writes this run down; null in a replay and in the checks, which are no playtests.
	RunRecorder? _recorder;
	// The recorded run being shown, until it ends.
	RunReplay? _replay;

	public override void _Ready()
	{
		if (!StartRun())
			return;

		var s = _sim.State;
		_view = new WarrenView { Sim = _sim, Icons = _icons };
		BuildLayout(new Vector2(s.Width, s.Height) * WarrenView.CellSize);

		_selection = new SelectionGesture(MouseButton.Left, new Vector2I(s.Width, s.Height), CellAt);
		_removal = new SelectionGesture(MouseButton.Right, new Vector2I(s.Width, s.Height), CellAt);
		_selection.Selected += OnSelected;
		_removal.Selected += OnRemoved;
		_selection.Changed += UpdateSelection;
		_removal.Changed += UpdateSelection;
		GetViewport().SizeChanged += OnViewportResized;

		Refresh();
		_iconTimeUsec = IconClock();
	}

	// A new run, or the recorded one asked for. False, with the reason on the console, when what was asked for cannot be had.
	bool StartRun()
	{
		try
		{
			if (RunFile.Argument(Arguments, "replay") is { } name)
			{
				_replay = new RunReplay(RunFile.Load(name));
				_sim = _replay.Sim;
				GD.Print($"A Thousand Goblins Deep: replaying seed {_sim.State.Seed} to tick {_replay.EndTick}. Orders wait until it ends; speed, pause and the view are yours.");
				return true;
			}
			var seed = RunFile.Seed(Arguments);
			_sim = Simulation.NewWorld(seed);
			// Only the game itself: the checks put a Main inside their own scene.
			if (GetTree().CurrentScene == this)
				_recorder = new RunRecorder(_sim, RunFile.Writer(seed));
			GD.Print($"A Thousand Goblins Deep: boot ok (seed {seed})");
			return true;
		}
		catch (Exception error) when (error is FormatException or System.IO.IOException or UnauthorizedAccessException)
		{
			GD.PushError(error.Message);
			SetProcess(false);
			SetProcessInput(false);
			SetProcessUnhandledInput(false);
			SetProcessUnhandledKeyInput(false);
			GetTree().Quit(1);
			return false;
		}
	}

	/// <summary>Whether a recorded run is still being shown, and so gives the orders.</summary>
	public bool Replaying => _replay is not null;

	// After the ticks of a frame. A replay that has shown everything hands the warren over, paused.
	void FollowRun()
	{
		_recorder?.Update();
		if (_replay is null)
			return;
		_replay.Feed();
		if (!_replay.Done)
			return;
		GD.Print(_replay.DivergedAt < 0
			? $"The replay ended on tick {_sim.State.Tick}, the same run throughout. The warren is yours."
			: $"The replay ended on tick {_sim.State.Tick}, but was no longer the same run by tick {_replay.DivergedAt}: the rules have changed since it was recorded.");
		_replay = null;
		Apply(new SetPaused(true));
	}

	public override void _ExitTree()
	{
		_recorder?.Finish();
		if (_view is not null)
			GetViewport().SizeChanged -= OnViewportResized;
	}

	// A resize can rescale the viewport, so the pointer's position in it changes without any motion.
	void OnViewportResized() => Hover(GetViewport().GetMousePosition());

	/// <summary>The view of the warren, wherever the layout has put it.</summary>
	public WarrenView View => _view;

	// A top bar over three columns: the left panel, the map centred in what is left, and the right panel. Panels stop the
	// mouse, so a click on one never reaches the map; everything else lets it through to _UnhandledInput.
	void BuildLayout(Vector2 mapSize)
	{
		var root = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
		UiTheme.ApplyTo(root);
		root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		AddChild(root);

		var background = new TextureRect
		{
			StretchMode = TextureRect.StretchModeEnum.Tile,
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
			MouseFilter = Control.MouseFilterEnum.Ignore,
		};
		using (var flagstones = GD.Load<Texture2D>(UiTheme.ArtPath("backdrop")))
			background.Texture = flagstones;
		background.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		root.AddChild(background);

		var margin = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
		margin.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		foreach (var side in new[] { "left", "top", "right", "bottom" })
			margin.AddThemeConstantOverride($"margin_{side}", 8);
		root.AddChild(margin);

		var column = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
		column.AddThemeConstantOverride("separation", 8);
		margin.AddChild(column);

		var topBar = new PanelContainer { Name = "TopPanel", ThemeTypeVariation = UiTheme.BarPanel };
		column.AddChild(topBar);
		_topBar = new TopBar();
		_topBar.PauseClicked += () => Apply(new SetPaused(!_sim.State.Paused));
		_topBar.SpeedClicked += speed => Apply(new SetSpeed(speed));
		_topBar.LevelClicked += ChangeLevel;
		_topBar.OverviewClicked += ResetMapView;
		topBar.AddChild(_topBar);

		var body = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
		body.AddThemeConstantOverride("separation", 8);
		column.AddChild(body);

		var left = SideColumn(LeftPanelWidth, 6);
		body.AddChild(left);
		left.AddChild(TitlePlate());
		var navigation = new PanelContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
		left.AddChild(navigation);
		// The column scrolls rather than pushing the map down when the colour key is unfolded in a short window.
		var leftScroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
		navigation.AddChild(leftScroll);
		var leftColumn = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
		leftScroll.AddChild(leftColumn);
		_palette = new ToolPalette();
		_palette.ToolClicked += PickTool;
		leftColumn.AddChild(_palette);
		leftColumn.AddChild(new Control { SizeFlagsVertical = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore });
		leftColumn.AddChild(new ColourKey());

		// The map area clips the scenery round the map, which runs far past it.
		var mapArea = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, ClipContents = true };
		body.AddChild(mapArea);
		// The iron sits behind the map's own frame, not in it, so a zoomed map's clipping leaves it alone. At the overview the scenery that meets the
		// map's edge covers it; zoomed, it frames the window against the still backdrop.
		_mapFrame = new Control { Name = "MapFrame", MouseFilter = Control.MouseFilterEnum.Ignore, CustomMinimumSize = mapSize, Size = mapSize };
		var mount = new Control { MouseFilter = Control.MouseFilterEnum.Ignore, CustomMinimumSize = mapSize };
		mapArea.AddChild(mount);
		mount.AddChild(MapSurround.Backdrop(_mapFrame, _view));
		var band = new Panel { ThemeTypeVariation = UiTheme.MapFramePanel, MouseFilter = Control.MouseFilterEnum.Ignore };
		mount.AddChild(band);
		(band.Position, band.Size) = (Vector2.One * -MapBorder, mapSize + Vector2.One * 2 * MapBorder);
		mount.AddChild(_mapFrame);
		_mapFrame.AddChild(_view);

		var right = SideColumn(RightPanelWidth, 8);
		body.AddChild(right);
		var warren = new PanelContainer();
		right.AddChild(warren);
		_summaryPanel = new SummaryPanel();
		warren.AddChild(_summaryPanel);
		var under = new PanelContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
		right.AddChild(under);
		// The Inspector scrolls within the space the Warren summary leaves, so a tile of seven goblins never grows the panel or moves the map.
		_inspectorScroll = new ScrollContainer
		{
			Name = "InspectorScroll",
			HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
			SizeFlagsVertical = Control.SizeFlags.ExpandFill,
			CustomMinimumSize = new Vector2(0, InspectorMinHeight),
		};
		under.AddChild(_inspectorScroll);
		_inspector = new InspectorPanel { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
		_inspectorScroll.AddChild(_inspector);
	}

	// A column of panels, one over another; a new panel is another child.
	static VBoxContainer SideColumn(int width, int gap)
	{
		var side = new VBoxContainer { CustomMinimumSize = new Vector2(width, 0), MouseFilter = Control.MouseFilterEnum.Ignore };
		side.AddThemeConstantOverride("separation", gap);
		return side;
	}

	// The game's name, over the Tools.
	static PanelContainer TitlePlate()
	{
		var plate = new PanelContainer { Name = "TitlePlate", ThemeTypeVariation = UiTheme.PlatePanel };
		var words = new VBoxContainer();
		words.AddThemeConstantOverride("separation", -4);
		plate.AddChild(words);
		foreach (var (text, variation) in new[] { ("A THOUSAND", UiTheme.PlateSmallLabel), ("GOBLINS DEEP", UiTheme.PlateBigLabel) })
		{
			var line = UiTheme.Text(text, variation);
			line.HorizontalAlignment = HorizontalAlignment.Center;
			words.AddChild(line);
		}
		return plate;
	}

	const int MapBorder = 6;
	const int InspectorMinHeight = 120;

	const int LeftPanelWidth = 230;
	const int RightPanelWidth = 290;

	public override void _Process(double delta)
	{
		if (_view.GlobalPosition != _hoverOrigin)
			Hover(_pointer);
		var ticks = _sim.Advance(delta);
		FollowRun();
		if (ticks > 0)
		{
			_view.QueueRedraw();
			UpdateHover();
			_topBar.SyncClock(_sim.State);
		}
		// Age existing icons before observing new incidents, which start with their whole lifetime.
		var iconsChanged = AgeIcons();
		var events = _sim.DrainEvents();
		if (events.Count > 0)
		{
			iconsChanged |= _icons.Observe(events, _sim.State);
			SyncHud();
		}
		if (iconsChanged)
			ShowIcons();
		// Counted every frame, so changes made outside a tick (a Pile painted while paused) show at once.
		_summary.Count(_sim.State);
		_summaryPanel.Show(_summary);
	}

	/// <summary>The Warren summary as of the last frame.</summary>
	public WarrenSummary Summary => _summary;

	/// <summary>The live Event icons. Presentation only: the sim neither reads nor knows them.</summary>
	public EventIconBoard Icons => _icons;

	/// <summary>The depth readout in the top bar: the viewed level and its Band.</summary>
	public string DepthText => _topBar.DepthText;

	/// <summary>The clock in the top bar.</summary>
	public string ClockText => _topBar.ClockText;

	/// <summary>The pause cue in the top bar: empty unless the warren is paused.</summary>
	public string PausedText => _topBar.PausedText;

	/// <summary>The top bar's pause cue, for layout checks.</summary>
	public Label PausedBanner => _topBar.PausedBanner;

	/// <summary>The Party's news in the top bar: the warning line, then the arrival banner; empty otherwise.</summary>
	public string NewsText => _topBar.NewsText;

	/// <summary>The top bar's news label, for layout checks.</summary>
	public Label NewsBanner => _topBar.NewsBanner;

	/// <summary>What the Inspector shows: the goblin or tile under the cursor on the viewed level, or <see cref="Inspection.Nothing"/> off the map.</summary>
	public Inspection Inspection { get; private set; } = Inspection.Nothing;

	// A drag in progress owns the mouse before the panels see it, so dragging off the map over a panel still sweeps and
	// still ends; the gesture clamps the far corner to the map. Motion also moves the hover here, so leaving the map for
	// anywhere but the Inspector clears it.
	public override void _Input(InputEvent @event)
	{
		if (@event is InputEventMouseMotion motion)
			Hover(motion.Position);
		if (_panning && @event is InputEventMouse && HandleMapNavigation(@event))
		{
			GetViewport().SetInputAsHandled();
			return;
		}
		if (@event is InputEventMouse && (_selection.Dragging || _removal.Dragging) && HandleMouse(@event))
			GetViewport().SetInputAsHandled();
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (@event is InputEventMouseMotion motion)
			Hover(motion.Position);
		if (HandleMapNavigation(@event))
		{
			GetViewport().SetInputAsHandled();
			return;
		}
		if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } wheel && ScrollInspector(wheel))
		{
			GetViewport().SetInputAsHandled();
			return;
		}
		if (HandleMouse(@event))
			GetViewport().SetInputAsHandled();
	}

	void Hover(Vector2 position)
	{
		_pointer = position;
		_hoverOrigin = _view.GlobalPosition;
		var cell = _mapFrame.GetGlobalRect().HasPoint(position) ? CellAt(position) : new Vector2I(-1, -1);
		// A pointer on its way from a tile to the Inspector, to scroll it, keeps the tile; any other way off the map clears it.
		if (IsOnMap(cell) || !IsReachingInspector(position))
			_hoverCell = cell;
		UpdateHover();
	}

	// Shift-wheel keeps the Inspector shortcut available while the ordinary wheel zooms the map.
	bool ScrollInspector(InputEventMouseButton wheel)
	{
		if (!wheel.ShiftPressed || _selection.Dragging || _removal.Dragging || !_mapFrame.GetGlobalRect().HasPoint(wheel.Position))
			return false;
		var bar = _inspectorScroll.GetVScrollBar();
		if (bar.MaxValue <= bar.Page)
			return false;
		var notch = (int)Math.Max(1, bar.Page / 8 * Math.Max(1f, wheel.Factor));
		_inspectorScroll.ScrollVertical += wheel.ButtonIndex == MouseButton.WheelUp ? -notch : notch;
		return true;
	}

	bool IsOnMap(Vector2I cell) => cell.X >= 0 && cell.Y >= 0 && cell.X < _sim.State.Width && cell.Y < _sim.State.Height;

	// True right of the map, from the map's top (or the Inspector's, if higher) down and out, and over the Inspector wherever it lies: the ground a
	// pointer covers going to the Inspector or dragging its scrollbar, which a drag can take past the window.
	bool IsReachingInspector(Vector2 position)
	{
		if (!IsOnMap(_hoverCell))
			return false;
		var inspector = _inspectorScroll.GetGlobalRect();
		var east = _mapFrame.GetGlobalRect().End.X;
		var top = Math.Min(_mapFrame.GlobalPosition.Y, inspector.Position.Y);
		return inspector.HasPoint(position) || (position.X >= east && position.Y >= top);
	}

	// Only one button owns a drag; removal is available with no tool picked.
	bool HandleMouse(InputEvent @event)
	{
		if (_selection.Dragging)
			return _selection.Handle(@event);
		if (_removal.Dragging)
			return _removal.Handle(@event);
		if (@event is InputEventMouseButton { Pressed: true } press && !_mapFrame.GetGlobalRect().HasPoint(press.Position))
			return false;
		return _removal.Handle(@event) || (_tool != Tool.None && _selection.Handle(@event));
	}

	bool HandleMapNavigation(InputEvent input)
	{
		if (input is InputEventMouseMotion motion && _panning)
		{
			_view.Position += motion.Position - _panPointer;
			_panPointer = motion.Position;
			ClampMapPosition();
			Hover(motion.Position);
			return true;
		}
		if (input is InputEventMouseButton { ButtonIndex: MouseButton.Middle, Pressed: false } && _panning)
		{
			_panning = false;
			return true;
		}
		if (_panning)
			return input is InputEventMouse;
		if (_selection.Dragging || _removal.Dragging || input is not InputEventMouseButton { Pressed: true } button
			|| !_mapFrame.GetGlobalRect().HasPoint(button.Position))
			return false;
		if (button.ButtonIndex == MouseButton.Middle && _view.Scale.X > 1)
		{
			_panning = true;
			_panPointer = button.Position;
			return true;
		}
		if (button.ShiftPressed || button.ButtonIndex is not (MouseButton.WheelUp or MouseButton.WheelDown))
			return false;

		var point = _view.ToLocal(button.Position);
		// Zoom doubles and halves, so the art, drawn at twice the tile, always lands on whole pixels: 1×, 2× and 4×.
		var zoom = Math.Clamp(button.ButtonIndex == MouseButton.WheelUp ? _view.Scale.X * 2 : _view.Scale.X / 2, 1, 4);
		_view.Scale = Vector2.One * zoom;
		_view.TextureFilter = WarrenView.FilterFor(zoom);
		_view.Position = button.Position - _mapFrame.GlobalPosition - point * zoom;
		_mapFrame.ClipContents = zoom > 1;
		ClampMapPosition();
		_topBar.SyncZoom(zoom);
		Hover(button.Position);
		return true;
	}

	void ClampMapPosition()
	{
		var size = new Vector2(_sim.State.Width, _sim.State.Height) * WarrenView.CellSize * _view.Scale;
		// A zoomed view may be panned a little past the map's edge, to look at what grows there.
		var past = _view.Scale.X > 1 ? MapSurround.PanMargin * _view.Scale.X : 0;
		_view.Position = new Vector2(Math.Clamp(_view.Position.X, _mapFrame.Size.X - size.X - past, past),
			Math.Clamp(_view.Position.Y, _mapFrame.Size.Y - size.Y - past, past));
	}

	void ResetMapView()
	{
		CancelSelection();
		_panning = false;
		_view.Scale = Vector2.One;
		_view.TextureFilter = WarrenView.FilterFor(1);
		_view.Position = Vector2.Zero;
		_mapFrame.ClipContents = false;
		_topBar.SyncZoom(1);
		Hover(_pointer);
	}

	void UpdateHover()
	{
		var s = _sim.State;
		var inMap = IsOnMap(_hoverCell);
		var tile = inMap ? s.TileIndex(_hoverCell.X, _hoverCell.Y, _viewZ) : -1;
		Inspection = inMap ? Inspector.Inspect(s, tile, _icons, trapTool: _tool == Tool.Trap) : Inspection.Nothing;
		if (tile != _inspectedTile)
		{
			_inspectedTile = tile;
			_inspectorScroll.ScrollVertical = 0;
		}
		_inspector.Show(Inspection);
		Vector2I? hover = inMap ? _hoverCell : null;
		if (_view.Hover != hover)
		{
			_view.Hover = hover;
			_view.QueueRedraw();
		}
	}

	void UpdateSelection()
	{
		_view.Selection = _removal.Dragging ? _removal.Rectangle
			: _selection.Dragging ? _selection.Rectangle : null;
		_view.SelectionColor = _removal.Dragging ? WarrenView.RemovalColor : ToolInfo.Swatch(_tool);
		_view.QueueRedraw();
	}

	void CancelSelection()
	{
		_selection.Cancel();
		_removal.Cancel();
	}

	Vector2I CellAt(Vector2 position)
	{
		// A drag leaving the clipped close view ends at its visible edge, rather than painting beneath the HUD.
		if (_view.Scale.X > 1 && (_selection?.Dragging == true || _removal?.Dragging == true))
		{
			var frame = _mapFrame.GetGlobalRect();
			position = position.Clamp(frame.Position, frame.End - Vector2.One * 0.001f);
		}
		var cell = _view.ToLocal(position) / WarrenView.CellSize;
		return new Vector2I(Mathf.FloorToInt(cell.X), Mathf.FloorToInt(cell.Y));
	}

	// The sim clips the rectangle to the map, so a drag that ran off the edge still lands.
	void OnSelected(Vector2I from, Vector2I to)
	{
		Command command = _tool switch
		{
			Tool.Dig => new Designate(DesignationKind.Dig, _viewZ, from.X, from.Y, to.X, to.Y),
			Tool.DigStairs => new Designate(DesignationKind.DigStairs, _viewZ, from.X, from.Y, to.X, to.Y),
			Tool.Pile or Tool.GrubPit or Tool.FungusFarm or Tool.Brewery or Tool.Heap => new PaintRoom(RoomOf(_tool), _viewZ, from.X, from.Y, to.X, to.Y),
			Tool.Trap => new DesignateSpikes(_viewZ, from.X, from.Y, to.X, to.Y),
			_ => throw new InvalidOperationException("A selection needs a tool."),
		};
		Order(command);
		_view.QueueRedraw();
		UpdateHover();
	}

	// Right-drag removes what the active Tool makes: Designations for Dig and Dig stairs (and with no Tool), that Room for a Room's Tool,
	// Spikes for the Trap Tool.
	void OnRemoved(Vector2I from, Vector2I to)
	{
		Command command = _tool is Tool.Pile or Tool.GrubPit or Tool.FungusFarm or Tool.Brewery or Tool.Heap
			? new RemoveRoom(RoomOf(_tool), _viewZ, from.X, from.Y, to.X, to.Y)
			: _tool == Tool.Trap ? new RemoveSpikes(_viewZ, from.X, from.Y, to.X, to.Y)
			: new CancelDesignation(_viewZ, from.X, from.Y, to.X, to.Y);
		Order(command);
		_view.QueueRedraw();
		UpdateHover();
	}

	static RoomKind RoomOf(Tool tool) => tool switch
	{
		Tool.Pile => RoomKind.Pile,
		Tool.GrubPit => RoomKind.GrubPit,
		Tool.FungusFarm => RoomKind.FungusFarm,
		Tool.Brewery => RoomKind.Brewery,
		Tool.Heap => RoomKind.SleepingHeap,
		_ => throw new ArgumentOutOfRangeException(nameof(tool), tool, "This Tool makes no Room."),
	};

	static Tool ToolOf(Key key)
	{
		foreach (var tool in Enum.GetValues<Tool>())
			if (tool != Tool.None && ToolInfo.KeyOf(tool) == key)
				return tool;
		throw new ArgumentOutOfRangeException(nameof(key), key, "No Tool has this key.");
	}

	/// <summary>The how-to under the Tool palette, for the picked Tool or for none.</summary>
	public string ToolHint => _palette.Hint;

	void PickTool(Tool tool)
	{
		CancelSelection();
		_tool = _tool == tool ? Tool.None : tool;
		SyncHud();
		// The Trap Tool's answer for the tile under the cursor comes and goes with the Tool.
		UpdateHover();
	}

	public override void _UnhandledKeyInput(InputEvent @event)
	{
		if (@event is not InputEventKey { Pressed: true, Echo: false } key)
			return;

		switch (key.Keycode)
		{
			case Key.Space: Apply(new SetPaused(!_sim.State.Paused)); break;
			case Key.Key1 or Key.Kp1: Apply(new SetSpeed(1)); break;
			case Key.Key2 or Key.Kp2: Apply(new SetSpeed(2)); break;
			case Key.Key4 or Key.Kp4: Apply(new SetSpeed(4)); break;
			case Key.D or Key.S or Key.P or Key.G or Key.F or Key.B or Key.H or Key.T: PickTool(ToolOf(key.Keycode)); break;
			case Key.Escape: CancelSelection(); _tool = Tool.None; SyncHud(); UpdateHover(); break;
			case Key.Comma: ChangeLevel(-1); break;
			case Key.Period: ChangeLevel(1); break;
			case Key.Home: ResetMapView(); break;
			// For playtests: the Party at once. The hover follows now, in case the warren is paused.
			case Key.I: Apply(new SummonHeroes()); UpdateHover(); break;
			default: return;
		}
		GetViewport().SetInputAsHandled();
	}

	void ChangeLevel(int dz)
	{
		// A drag belongs to the level it started on.
		CancelSelection();
		_viewZ = Math.Clamp(_viewZ + dz, 0, _sim.State.Depth - 1);
		Refresh();
	}

	void Refresh()
	{
		_view.ViewZ = _viewZ;
		_view.QueueRedraw();
		SyncHud();
		UpdateHover();
	}

	// A player's Command, from a key or a button: the HUD shows its effect at once rather than next frame.
	void Apply(Command command)
	{
		// Settle time on the old side of a pause transition, including input between frames.
		var iconsChanged = AgeIcons();
		Order(command);
		SyncHud();
		if (iconsChanged)
			ShowIcons();
	}

	// The one way the player's Commands reach the sim. A replay gives its own orders, and one more would make it another run; its speed is the watcher's.
	void Order(Command command)
	{
		if (_replay is null || command is SetSpeed or SetPaused)
			_sim.Apply(command);
	}

	bool AgeIcons()
	{
		var now = IconClock();
		var seconds = (now - _iconTimeUsec) / 1_000_000.0;
		_iconTimeUsec = now;
		return !_sim.State.Paused && _icons.Advance(seconds);
	}

	// An icon that came or went redraws the map and takes its line into or out of the hover, tick or no tick.
	void ShowIcons()
	{
		_view.QueueRedraw();
		UpdateHover();
	}

	// Every button and readout shows the sim and view as they are now, however they got that way.
	void SyncHud()
	{
		_topBar.Sync(_sim.State, _viewZ);
		_view.QueueRedraw();
		_palette.Sync(_tool);
	}
}
