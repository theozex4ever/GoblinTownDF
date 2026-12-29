using System;
using Godot;
using Goblins.Sim;

namespace AThousandGoblinsDeep;

public partial class Main : Node
{
	Simulation _sim = null!;
	WarrenView _view = null!;
	bool _panning;
	Vector2 _panPointer;
	// The window's size when the map was last placed in it, so that a resize can keep the same tile in the middle.
	Vector2 _screen;
	Hud _hud = null!;
	WarrenAudio? _audio;
	// The left button went down on a piece of the HUD and is still down: what it drags, such as the Inspector's scrollbar, has the pointer.
	bool _hudDrag;
	// The tile the Inspector shows, or -1 for none; the Inspector's scroll goes back to the top when it changes.
	int _inspectedTile = -1;
	int _pinnedTile = -1;
	int _selectedGoblin = -1;
	bool _followingGoblin;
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
		BuildLayout();
		if (GetTree().CurrentScene == this)
		{
			_audio = new WarrenAudio { Name = "WarrenAudio" };
			AddChild(_audio);
			_hud.AddAudioControls(_audio.MakeControls());
		}

		_selection = new SelectionGesture(MouseButton.Left, new Vector2I(s.Width, s.Height), CellAt);
		_removal = new SelectionGesture(MouseButton.Right, new Vector2I(s.Width, s.Height), CellAt);
		_selection.Selected += OnSelected;
		_removal.Selected += OnRemoved;
		_selection.Changed += UpdateSelection;
		_removal.Changed += UpdateSelection;
		GetViewport().SizeChanged += OnViewportResized;

		Refresh();
		_iconTimeUsec = IconClock();
		// The game itself opens close in on the goblins; the checks open on the whole map.
		if (GetTree().CurrentScene == this)
			LookAtGoblins();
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

	// A resize keeps the tile in the middle of the window there, and can move the pointer over the map without any motion.
	void OnViewportResized()
	{
		var screen = Screen;
		_view.Position += ((screen - _screen) / 2).Floor();
		_screen = screen;
		ClampMapPosition();
		Hover(GetViewport().GetMousePosition());
	}

	Vector2 Screen => GetViewport().GetVisibleRect().Size;

	/// <summary>The view of the warren, wherever it has been panned to.</summary>
	public WarrenView View => _view;

	// The map fills the screen, with the country round it, and the HUD hangs over it. Events the HUD does not stop come to _UnhandledInput.
	void BuildLayout()
	{
		// Past the end of the country round the map there is only the dark.
		var dark = new ColorRect { Color = MapSurround.FarDark, MouseFilter = Control.MouseFilterEnum.Ignore };
		dark.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		AddChild(dark);
		var window = new Control { Name = "MapFrame", MouseFilter = Control.MouseFilterEnum.Ignore };
		window.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		AddChild(window);
		window.AddChild(_view);
		_screen = Screen;
		_view.Position = OverviewPosition;

		_hud = new Hud { Name = "Hud" };
		_hud.PauseClicked += () => Apply(new SetPaused(!_sim.State.Paused));
		_hud.SpeedClicked += speed => Apply(new SetSpeed(speed));
		_hud.LevelClicked += ChangeLevel;
		_hud.OverviewClicked += ResetMapView;
		_hud.ToolClicked += PickTool;
		_hud.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		AddChild(_hud);
	}

	Vector2 MapSize => new Vector2(_sim.State.Width, _sim.State.Height) * WarrenView.CellSize;

	// The whole map at 1×: in the middle of the screen across, and of what the HUD leaves of it down.
	Vector2 OverviewPosition => new Vector2((Screen.X - MapSize.X) / 2, Hud.ReachTop + (Screen.Y - Hud.ReachTop - Hud.ReachFoot - MapSize.Y) / 2).Floor();

	void LookAtGoblins()
	{
		var s = _sim.State;
		var middle = Vector2.Zero;
		for (var g = 0; g < s.GoblinCount; g++)
			middle += new Vector2(s.GoblinX[g] + 0.5f, s.GoblinY[g] + 0.5f) * WarrenView.CellSize / s.GoblinCount;
		SetZoom(2, (Screen / 2).Floor(), middle);
	}

	public override void _Process(double delta)
	{
		if (_view.GlobalPosition != _hoverOrigin)
			Hover(_pointer);
		var ticks = _sim.Advance(delta);
		FollowRun();
		UpdateFollow();
		if (ticks > 0)
		{
			_view.QueueRedraw();
			UpdateHover();
			_hud.SyncClock(_sim.State);
		}
		// Age existing icons before observing new incidents, which start with their whole lifetime.
		var iconsChanged = AgeIcons();
		var events = _sim.DrainEvents();
		if (events.Count > 0)
		{
			iconsChanged |= _icons.Observe(events, _sim.State);
			_audio?.PlayEvents(events, _sim.State, _viewZ);
			SyncHud();
		}
		if (iconsChanged)
			ShowIcons();
		// Counted every frame, so changes made outside a tick (a Pile painted while paused) show at once.
		_summary.Count(_sim.State);
		_hud.ShowSummary(_summary);
	}

	/// <summary>The Warren summary as of the last frame.</summary>
	public WarrenSummary Summary => _summary;

	/// <summary>The live Event icons. Presentation only: the sim neither reads nor knows them.</summary>
	public EventIconBoard Icons => _icons;

	/// <summary>The HUD over the map.</summary>
	public Hud Hud => _hud;

	/// <summary>What the Inspector shows: the goblin or tile under the cursor on the viewed level, or <see cref="Inspection.Nothing"/> off the map.</summary>
	public Inspection Inspection { get; private set; } = Inspection.Nothing;

	// A drag in progress owns the mouse before the panels see it, so dragging off the map over a panel still sweeps and
	// still ends; the gesture clamps the far corner to the map. Motion also moves the hover here, so leaving the map for
	// any piece of the HUD but the Inspector clears it.
	public override void _Input(InputEvent @event)
	{
		if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left } left)
			_hudDrag = left.Pressed && _hud.Covers(left.Position);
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
		// A piece of the HUD keeps its clicks, but Godot hands the wheel on when whatever is under it has nothing to scroll.
		if (@event is InputEventMouseButton { ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } wheeled && _hud.Covers(wheeled.Position))
			return;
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
		if (HandleInspectionClick(@event) || HandleMouse(@event))
			GetViewport().SetInputAsHandled();
	}

	// The tile under a piece of the HUD is hidden, and not hovered.
	void Hover(Vector2 position)
	{
		_pointer = position;
		_hoverOrigin = _view.GlobalPosition;
		if (_hudDrag)
			return;
		_hud.PointAt(position);
		var covered = _hud.Covers(position);
		var cell = covered ? new Vector2I(-1, -1) : CellAt(position);
		// A pointer on its way from a tile to the Inspector, to scroll it, keeps the tile; any other way off the map clears it.
		if (IsOnMap(cell) || !IsReachingInspector(position, covered))
			_hoverCell = cell;
		UpdateHover();
	}

	// Shift-wheel keeps the Inspector shortcut available while the ordinary wheel zooms the map.
	bool ScrollInspector(InputEventMouseButton wheel)
	{
		if (!wheel.ShiftPressed || _selection.Dragging || _removal.Dragging)
			return false;
		var scroll = _hud.InspectorScroll;
		var bar = scroll.GetVScrollBar();
		if (bar.MaxValue <= bar.Page)
			return false;
		var notch = (int)Math.Max(1, bar.Page / 8 * Math.Max(1f, wheel.Factor));
		scroll.ScrollVertical += wheel.ButtonIndex == MouseButton.WheelUp ? -notch : notch;
		return true;
	}

	bool IsOnMap(Vector2I cell) => cell.X >= 0 && cell.Y >= 0 && cell.X < _sim.State.Width && cell.Y < _sim.State.Height;

	// True over the Inspector's board, and on the ground left of the map, clear of any other piece: where a pointer goes on its way from the map's
	// edge to the board.
	bool IsReachingInspector(Vector2 position, bool covered)
	{
		if (!IsOnMap(_hoverCell))
			return false;
		var board = _hud.InspectorScroll.GetParent<Control>().GetGlobalRect();
		return board.HasPoint(position) || (!covered && position.X < _view.GlobalPosition.X && position.Y >= _view.GlobalPosition.Y);
	}

	// Only one button owns a drag; removal is available with no tool picked.
	bool HandleMouse(InputEvent @event)
	{
		if (_selection.Dragging)
			return _selection.Handle(@event);
		if (_removal.Dragging)
			return _removal.Handle(@event);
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
		if (_selection.Dragging || _removal.Dragging || input is not InputEventMouseButton { Pressed: true } button)
			return false;
		if (button.ButtonIndex == MouseButton.Middle)
		{
			_followingGoblin = false;
			_panning = true;
			_panPointer = button.Position;
			return true;
		}
		if (button.ShiftPressed || button.ButtonIndex is not (MouseButton.WheelUp or MouseButton.WheelDown))
			return false;

		// Zoom doubles and halves, so the art, drawn at twice the tile, always lands on whole pixels: 1×, 2× and 4×.
		var zoom = Math.Clamp(button.ButtonIndex == MouseButton.WheelUp ? _view.Scale.X * 2 : _view.Scale.X / 2, 1, 4);
		SetZoom(zoom, button.Position, _view.ToLocal(button.Position));
		Hover(button.Position);
		return true;
	}

	// Zooms so that the map's own point lies at that place on the screen, or as near as the map's edges allow.
	void SetZoom(float zoom, Vector2 at, Vector2 point)
	{
		_view.Scale = Vector2.One * zoom;
		_view.TextureFilter = WarrenView.FilterFor(zoom);
		_view.Position = at - point * zoom;
		ClampMapPosition();
		_hud.SyncZoom(zoom);
	}

	// The map may be panned until its edge is clear of the HUD that hangs over it and, zoomed, a little further, to look at what grows there.
	void ClampMapPosition()
	{
		var size = MapSize * _view.Scale;
		var past = _view.Scale.X > 1 ? MapSurround.PanMargin * _view.Scale.X : 0;
		var overview = OverviewPosition;
		_view.Position = new Vector2(
			Math.Clamp(_view.Position.X, Math.Min(overview.X, Screen.X - size.X - Hud.ReachRight - past), Math.Max(overview.X, Hud.ReachLeft + past)),
			Math.Clamp(_view.Position.Y, Math.Min(overview.Y, Screen.Y - size.Y - Hud.ReachFoot - past), Math.Max(overview.Y, Hud.ReachTop + past)));
	}

	void ResetMapView()
	{
		_followingGoblin = false;
		CancelSelection();
		_panning = false;
		_view.Scale = Vector2.One;
		_view.TextureFilter = WarrenView.FilterFor(1);
		_view.Position = OverviewPosition;
		_hud.SyncZoom(1);
		Hover(_pointer);
	}

	void UpdateHover()
	{
		var s = _sim.State;
		var inMap = IsOnMap(_hoverCell);
		var tile = _pinnedTile >= 0 ? _pinnedTile : inMap ? s.TileIndex(_hoverCell.X, _hoverCell.Y, _viewZ) : -1;
		if (_selectedGoblin >= 0)
			tile = GoblinTile(s, _selectedGoblin);
		Inspection = _selectedGoblin >= 0 ? Inspector.InspectGoblin(s, _selectedGoblin, _icons)
			: tile >= 0 ? Inspector.Inspect(s, tile, _icons, trapTool: _tool == Tool.Trap) : Inspection.Nothing;
		_view.PinnedTile = _pinnedTile;
		_view.SelectedGoblin = _selectedGoblin;
		if (tile != _inspectedTile)
		{
			_inspectedTile = tile;
			_hud.InspectorScroll.ScrollVertical = 0;
		}
		_hud.ShowInspection(Inspection);
		Vector2I? hover = inMap ? _hoverCell : null;
		if (_view.Hover != hover)
		{
			_view.Hover = hover;
			_view.QueueRedraw();
		}
	}

	bool HandleInspectionClick(InputEvent input)
	{
		if (_tool != Tool.None || _selection.Dragging || _removal.Dragging ||
			input is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } click ||
			_hud.Covers(click.Position))
			return false;
		var cell = CellAt(click.Position);
		if (!IsOnMap(cell))
			return false;

		var s = _sim.State;
		var tile = s.TileIndex(cell.X, cell.Y, _viewZ);
		if (click.ShiftPressed)
		{
			var goblins = GoblinHover.GoblinsAt(s, tile);
			var next = goblins.IndexOf(_selectedGoblin) + 1;
			ClearInspection();
			if (next < goblins.Count)
				_selectedGoblin = goblins[next];
		}
		else
		{
			var alreadyPinned = _pinnedTile == tile;
			ClearInspection();
			if (!alreadyPinned)
				_pinnedTile = tile;
		}
		UpdateHover();
		_view.QueueRedraw();
		return true;
	}

	void ClearInspection()
	{
		_pinnedTile = -1;
		_selectedGoblin = -1;
		_followingGoblin = false;
	}

	static int GoblinTile(SimState s, int g) => s.TileIndex(s.GoblinX[g], s.GoblinY[g], s.GoblinZ[g]);

	void ToggleFollow()
	{
		if (_selectedGoblin < 0)
			return;
		_followingGoblin = !_followingGoblin;
		UpdateFollow();
	}

	void UpdateFollow()
	{
		if (_selectedGoblin < 0)
			return;
		var s = _sim.State;
		var goblin = _selectedGoblin;
		if (s.IsDead(goblin))
		{
			ClearInspection();
			UpdateHover();
			_view.QueueRedraw();
			return;
		}
		if (!_followingGoblin)
			return;
		var center = new Vector2(s.GoblinX[goblin] + 0.5f, s.GoblinY[goblin] + 0.5f) * WarrenView.CellSize;
		_view.Position = (Screen / 2 - center * _view.Scale).Floor();
		ClampMapPosition();
		if (_viewZ != s.GoblinZ[goblin])
		{
			_viewZ = s.GoblinZ[goblin];
			Refresh();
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
		// A drag that leaves the window ends at its edge, rather than painting what cannot be seen.
		if (_selection?.Dragging == true || _removal?.Dragging == true)
			position = position.Clamp(Vector2.Zero, Screen - Vector2.One * 0.001f);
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
			Tool.Guard => new SetGuardPosts(true, _viewZ, from.X, from.Y, to.X, to.Y),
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
			: _tool == Tool.Guard ? new SetGuardPosts(false, _viewZ, from.X, from.Y, to.X, to.Y)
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

	void PickTool(Tool tool)
	{
		CancelSelection();
		ClearInspection();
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
			case Key.D or Key.S or Key.P or Key.G or Key.F or Key.B or Key.H or Key.T or Key.U: PickTool(ToolOf(key.Keycode)); break;
			case Key.L: ToggleFollow(); break;
			case Key.M: _hud.ToggleAudio(); break;
			case Key.Escape: CancelSelection(); ClearInspection(); _tool = Tool.None; SyncHud(); UpdateHover(); break;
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
		ClearInspection();
		_viewZ = Math.Clamp(_viewZ + dz, 0, _sim.State.Depth - 1);
		Refresh();
	}

	void Refresh()
	{
		_view.ViewZ = _viewZ;
		_audio?.SetDepth(_viewZ);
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
		_hud.Sync(_sim.State, _viewZ, _tool);
		_view.QueueRedraw();
	}
}
