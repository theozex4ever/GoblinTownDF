using System;
using System.Collections.Generic;
using Godot;
using Goblins.Sim;

namespace AThousandGoblinsDeep;

/// <summary>
/// The mine shaft down the edge of the screen: a stratum per level, the lantern in the one on view, and beside it what that level is. A click on a
/// stratum looks at it, and the buttons at either end go a level up or down. It only reports clicks; <see cref="Main"/> calls <see cref="Sync"/>.
/// </summary>
public partial class DepthGauge : Control
{
	/// <summary>How wide the shaft is, frame and all.</summary>
	public const int Wide = 96;
	// The most levels shown at once; a deeper embark scrolls past the lantern.
	const int Shown = 5;
	const int StratumTall = 76;
	const int Step = StratumTall + 2;
	const int ButtonTall = 28;
	const int ShaftTop = ButtonTall + 4;
	static readonly string[] Numbers = ["no", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten"];

	readonly Button _up;
	readonly Button _down;
	readonly ColorRect _backing = new() { Color = UiTheme.OutlineColor, MouseFilter = MouseFilterEnum.Ignore };
	readonly List<TextureButton> _strata = [];
	readonly Panel _frame = new() { MouseFilter = MouseFilterEnum.Ignore };
	readonly TextureRect _lantern = UiTheme.Picture("lantern");
	readonly Label _level = UiTheme.Text("", UiTheme.TitleLabel);
	readonly Label _depth = UiTheme.Text("", UiTheme.MutedLabel);
	int _top;
	int _viewZ;

	/// <summary>How many levels to go down: -1 for one up.</summary>
	public event Action<int>? LevelClicked;

	public DepthGauge()
	{
		AddChild(_backing);
		_up = End("DepthUp", "icon-up", ",", "Look one level up, towards the sky and its many disappointments.");
		_up.Pressed += () => LevelClicked?.Invoke(-1);
		_down = End("DepthDown", "icon-down", ".", "Look one level down, where the good stuff is.");
		_down.Pressed += () => LevelClicked?.Invoke(1);
		AddChild(_frame);
		using (var rim = new StyleBoxFlat { DrawCenter = false, BorderColor = new Color("d59a3a"), AntiAliasing = false })
		{
			rim.SetBorderWidthAll(3);
			_frame.AddThemeStyleboxOverride("panel", rim);
		}
		AddChild(_lantern);
		foreach (var label in new[] { _level, _depth })
		{
			label.HorizontalAlignment = HorizontalAlignment.Right;
			label.Size = new Vector2(180, 24);
			AddChild(label);
		}
	}

	/// <summary>What the level on view is and how deep it lies.</summary>
	public string Text => $"{_level.Text}, {_depth.Text}";

	Button End(string name, string icon, string key, string tooltip)
	{
		var button = new Button { Name = name, FocusMode = FocusModeEnum.None, TooltipText = tooltip, Size = new Vector2(Wide, ButtonTall) };
		AddChild(button);
		var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
		row.AddThemeConstantOverride("separation", 10);
		button.AddChild(row);
		row.SetAnchorsPreset(LayoutPreset.FullRect);
		var arrow = UiTheme.Picture(icon);
		row.AddChild(arrow);
		var tag = UiTheme.Keytag(key);
		tag.SizeFlagsVertical = SizeFlags.ShrinkCenter;
		row.AddChild(tag);
		return button;
	}

	// A button that cannot be used fades what is on it, as well as taking the disabled box.
	static void Enable(Button button, bool enabled)
	{
		button.Disabled = !enabled;
		button.GetChild<Control>(0).Modulate = enabled ? Colors.White : new Color(1, 1, 1, 0.35f);
	}

	public void Sync(SimState s, int viewZ)
	{
		_viewZ = viewZ;
		var levels = Math.Min(s.Depth, Shown);
		if (_strata.Count == 0)
			Dig(levels);
		_top = Math.Clamp(viewZ - levels / 2, 0, s.Depth - levels);
		for (var i = 0; i < levels; i++)
		{
			_strata[i].TextureNormal = Stratum(s, _top + i);
			_strata[i].TooltipText = $"{LevelName(s, _top + i)}, {DepthWords(_top + i)}.";
			// The levels the lantern is not in lie in the dark.
			_strata[i].SelfModulate = _top + i == viewZ ? Colors.White : new Color(0.5f, 0.48f, 0.45f);
		}
		var at = ShaftTop + (viewZ - _top) * Step;
		(_frame.Position, _frame.Size) = (new Vector2(0, at - 2), new Vector2(Wide, StratumTall + 4));
		_lantern.Position = new Vector2((Wide - _lantern.Size.X) / 2, at + 22);
		_level.Text = LevelName(s, viewZ);
		_depth.Text = DepthWords(viewZ);
		_level.Position = new Vector2(-190, at + 14);
		_depth.Position = new Vector2(-190, at + 38);
		Enable(_up, viewZ > 0);
		Enable(_down, viewZ < s.Depth - 1);
	}

	void Dig(int levels)
	{
		for (var i = 0; i < levels; i++)
		{
			var row = i;
			var stratum = new TextureButton { FocusMode = FocusModeEnum.None, Position = new Vector2(4, ShaftTop + i * Step), TextureFilter = TextureFilterEnum.Nearest };
			stratum.Pressed += () =>
			{
				if (_top + row != _viewZ)
					LevelClicked?.Invoke(_top + row - _viewZ);
			};
			AddChild(stratum);
			// Under the frame, the lantern and the words.
			MoveChild(stratum, _backing.GetIndex() + 1);
			_strata.Add(stratum);
		}
		(_backing.Position, _backing.Size) = (new Vector2(0, ShaftTop - 2), new Vector2(Wide, levels * Step + 2));
		_down.Position = new Vector2(0, ShaftTop + levels * Step + 2);
		CustomMinimumSize = new Vector2(Wide, _down.Position.Y + ButtonTall);
	}

	static Texture2D Stratum(SimState s, int z) =>
		GD.Load<Texture2D>(UiTheme.ArtPath(z == 0 ? "shaft-surface" : MaterialOf(s, z) == Goblins.Sim.Material.Stone ? "shaft-stone" : "shaft-dirt"));

	static Goblins.Sim.Material MaterialOf(SimState s, int z) => s.MaterialAt(s.TileIndex(0, 0, z));

	static string LevelName(SimState s, int z) => z == 0 ? "Surface" : MaterialOf(s, z).ToString();

	static string DepthWords(int z) => z switch
	{
		0 => "under the open sky",
		1 => "one level down",
		_ => $"{(z < Numbers.Length ? Numbers[z] : z.ToString())} levels down",
	};
}
