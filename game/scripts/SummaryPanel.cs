using Godot;
using Goblins.Sim;

namespace AThousandGoblinsDeep;

/// <summary>Draws the <see cref="WarrenSummary"/>: a stored and loose count per material, then the goblins by state and the dead.</summary>
public partial class SummaryPanel : VBoxContainer
{
	static readonly Goblins.Sim.Material[] Shown =
		[Goblins.Sim.Material.Grub, Goblins.Sim.Material.Grog, Goblins.Sim.Material.Fungus, Goblins.Sim.Material.Dirt, Goblins.Sim.Material.Stone];

	const int ColumnWidth = 54;
	const int RowHeight = 21;

	readonly Label[] _stored = new Label[Shown.Length];
	readonly Label[] _loose = new Label[Shown.Length];
	readonly Label _goblins;
	readonly Label[] _states = new Label[4];
	readonly Label _starving;
	readonly Control _starvingRow;
	readonly Control _deadRow;
	/// <summary>The line counting the dead, hidden while there are none.</summary>
	public Label DeadLine { get; }

	public SummaryPanel()
	{
		AddThemeConstantOverride("separation", 5);
		AddChild(UiTheme.Heading("WARREN"));

		var table = new PanelContainer { ThemeTypeVariation = UiTheme.WellPanel, MouseFilter = MouseFilterEnum.Ignore };
		AddChild(table);
		var rows = new VBoxContainer();
		rows.AddThemeConstantOverride("separation", 0);
		table.AddChild(rows);
		var head = Row(rows, UiTheme.PlainRow);
		head.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
		head.AddChild(Column("stored"));
		head.AddChild(Column("loose"));
		for (var i = 0; i < Shown.Length; i++)
		{
			var row = Row(rows, i % 2 == 0 ? UiTheme.StripeRow : UiTheme.PlainRow);
			row.AddChild(MaterialSprites.Icon(Shown[i]));
			row.AddChild(new Label { Text = Shown[i].ToString(), SizeFlagsHorizontal = SizeFlags.ExpandFill });
			_stored[i] = Number();
			row.AddChild(_stored[i]);
			_loose[i] = Number();
			row.AddChild(_loose[i]);
		}

		var count = new HBoxContainer();
		count.AddThemeConstantOverride("separation", 6);
		AddChild(count);
		count.AddChild(UiTheme.Picture("icon-goblin"));
		_goblins = UiTheme.Text("", UiTheme.TitleLabel);
		count.AddChild(_goblins);

		var states = new GridContainer { Columns = 2 };
		states.AddThemeConstantOverride("h_separation", 4);
		states.AddThemeConstantOverride("v_separation", 3);
		AddChild(states);
		string[] names = ["working", "idle", "craving", "asleep"];
		for (var i = 0; i < names.Length; i++)
		{
			var chip = new PanelContainer { ThemeTypeVariation = UiTheme.WellPanel, SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
			states.AddChild(chip);
			var words = new HBoxContainer();
			chip.AddChild(words);
			var name = UiTheme.Text(names[i], UiTheme.MutedLabel);
			name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
			words.AddChild(name);
			_states[i] = Number();
			words.AddChild(_states[i]);
		}

		DeadLine = UiTheme.Text("", UiTheme.MutedLabel, wrap: true);
		_deadRow = Trouble(this, "icon-skull", DeadLine, UiTheme.PlainRow);
		DeadLine.Visible = false;
		// Wrapped, so a long line grows the panel down, never sideways into the map.
		_starving = UiTheme.Text("", UiTheme.MutedLabel, wrap: true);
		_starving.AddThemeColorOverride("font_color", UiTheme.TroubleColor);
		_starvingRow = Trouble(this, "icon-bowl", _starving, UiTheme.TroublePanel);
	}

	static HBoxContainer Row(Container rows, string variation)
	{
		var stripe = new PanelContainer { ThemeTypeVariation = variation, CustomMinimumSize = new Vector2(0, RowHeight), MouseFilter = MouseFilterEnum.Ignore };
		rows.AddChild(stripe);
		var row = new HBoxContainer();
		row.AddThemeConstantOverride("separation", 8);
		stripe.AddChild(row);
		return row;
	}

	// A line of bad news with its mark beside it, hidden until there is some.
	static Control Trouble(Container parent, string mark, Label words, string variation)
	{
		var box = new PanelContainer { ThemeTypeVariation = variation, Visible = false, MouseFilter = MouseFilterEnum.Ignore };
		parent.AddChild(box);
		var row = new HBoxContainer();
		row.AddThemeConstantOverride("separation", 6);
		box.AddChild(row);
		row.AddChild(UiTheme.Picture(mark));
		words.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		words.VerticalAlignment = VerticalAlignment.Center;
		row.AddChild(words);
		return box;
	}

	static Label Column(string text)
	{
		var label = UiTheme.Text(text, UiTheme.MutedLabel);
		label.HorizontalAlignment = HorizontalAlignment.Right;
		label.CustomMinimumSize = new Vector2(ColumnWidth, 0);
		return label;
	}

	static Label Number()
	{
		var label = UiTheme.Text("", UiTheme.BoldLabel);
		label.HorizontalAlignment = HorizontalAlignment.Right;
		label.CustomMinimumSize = new Vector2(ColumnWidth, 0);
		return label;
	}

	public void Show(WarrenSummary summary)
	{
		for (var i = 0; i < Shown.Length; i++)
		{
			SetCount(_stored[i], summary.Stored(Shown[i]));
			SetCount(_loose[i], summary.Loose(Shown[i]));
		}
		_goblins.Text = summary.Goblins == 1 ? "1 goblin" : $"{summary.Goblins} goblins";
		SetCount(_states[0], summary.Working);
		SetCount(_states[1], summary.Idle);
		SetCount(_states[2], summary.Craving);
		SetCount(_states[3], summary.Asleep);
		DeadLine.Text = summary.Dead > 0 ? $"{summary.Dead} dead, and not pulling their weight." : "";
		DeadLine.Visible = _deadRow.Visible = summary.Dead > 0;
		_starving.Text = summary.Starving > 0 ? $"{summary.Starving} Starving, and very dignified about it." : "";
		_starvingRow.Visible = summary.Starving > 0;
	}

	// A zero is muted, so the eye goes to what the warren actually has.
	static void SetCount(Label label, int count)
	{
		var text = count.ToString();
		if (label.Text == text)
			return;
		label.Text = text;
		label.AddThemeColorOverride("font_color", count == 0 ? UiTheme.MutedColor : UiTheme.TextColor);
	}
}
