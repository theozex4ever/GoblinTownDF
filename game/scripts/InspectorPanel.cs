using System.Collections.Generic;
using System.Linq;
using Godot;
using Goblins.Sim;

namespace AThousandGoblinsDeep;

/// <summary>
/// Draws an <see cref="Inspection"/>: for a tile with goblins, one block per goblin in index order (name, what it is doing, Need and Chaos
/// meters, the words of its live Event icon); otherwise a title, what the tile is doing, and stock rows. Heroes on the tile get a
/// <see cref="HeroBlock"/> each, above any goblins. A goblin that has just fallen there gets the words of its death icon, above them all.
/// </summary>
public partial class InspectorPanel : VBoxContainer
{
	readonly Label _title;
	readonly Label _doing;
	readonly Label _refusal;
	readonly VBoxContainer _heroes;
	readonly List<HeroBlock> _heroBlocks = [];
	readonly VBoxContainer _fallen;
	readonly List<IncidentRow> _fallenRows = [];
	readonly VBoxContainer _goblins;
	readonly List<GoblinBlock> _blocks = [];
	readonly VBoxContainer _stock;
	readonly Label _note;
	readonly IncidentRow _trap = new() { Name = "TrapIncident" };
	Inspection _shown = Inspection.Nothing;

	public InspectorPanel()
	{
		AddThemeConstantOverride("separation", 4);
		_title = UiTheme.Text("", UiTheme.TitleLabel);
		AddChild(_title);
		_doing = UiTheme.Text("", wrap: true);
		AddChild(_doing);
		// The Trap Tool's answer for a tile that would not take a Spike, in the colour of a warning, under what the tile is.
		_refusal = UiTheme.Text("", wrap: true);
		_refusal.Name = "SpikeRefusal";
		_refusal.AddThemeColorOverride("font_color", UiTheme.WarningColor);
		AddChild(_refusal);
		// A death's words come first: they last only as long as its icon, and must not sit below the Heroes who caused it.
		_fallen = new VBoxContainer();
		_fallen.AddThemeConstantOverride("separation", 6);
		AddChild(_fallen);
		AddChild(_trap);
		_heroes = new VBoxContainer();
		_heroes.AddThemeConstantOverride("separation", 10);
		AddChild(_heroes);
		_goblins = new VBoxContainer();
		_goblins.AddThemeConstantOverride("separation", 6);
		AddChild(_goblins);
		_stock = new VBoxContainer();
		_stock.AddThemeConstantOverride("separation", 2);
		AddChild(_stock);
		_note = UiTheme.Text("", UiTheme.MutedLabel, wrap: true);
		AddChild(_note);
		Show(Inspection.Nothing);
	}

	/// <summary>How many goblin entries are shown: one per goblin on the inspected tile.</summary>
	public int EntryCount => _blocks.Count(block => block.Visible);

	/// <summary>The nth shown goblin entry, as laid out now; for checks on where it sits.</summary>
	public Control Entry(int index) => _blocks[index];

	/// <summary>The Hero entries shown, in index order.</summary>
	public IEnumerable<HeroBlock> HeroEntries => _heroBlocks.Where(block => block.Visible);

	void ShowHeroes(IReadOnlyList<HeroReading> heroes)
	{
		while (_heroBlocks.Count < heroes.Count)
		{
			var block = new HeroBlock();
			_heroBlocks.Add(block);
			_heroes.AddChild(block);
		}
		for (var i = 0; i < _heroBlocks.Count; i++)
		{
			_heroBlocks[i].Visible = i < heroes.Count;
			if (i < heroes.Count)
				_heroBlocks[i].Show(heroes[i]);
		}
		_heroes.Visible = heroes.Count > 0;
	}

	/// <summary>The captions of the death rows shown, in index order.</summary>
	public IEnumerable<string> FallenCaptions => _fallenRows.Where(row => row.Visible).Select(row => row.Caption);

	void ShowFallen(IReadOnlyList<IncidentReading> fallen)
	{
		while (_fallenRows.Count < fallen.Count)
		{
			var row = new IncidentRow();
			_fallenRows.Add(row);
			_fallen.AddChild(row);
		}
		for (var i = 0; i < _fallenRows.Count; i++)
			_fallenRows[i].Show(i < fallen.Count ? fallen[i] : null);
		_fallen.Visible = fallen.Count > 0;
	}

	public void Show(Inspection inspection)
	{
		var goblins = inspection.Goblins;
		_trap.Show(inspection.Trap);
		ShowHeroes(inspection.Heroes);
		ShowFallen(inspection.Fallen);
		var figures = goblins.Count + inspection.Heroes.Count;
		_title.Text = inspection.Title;
		_title.Visible = inspection.Title != "" && figures == 0;
		_doing.Text = inspection.Title == "" ? "Point at a goblin or a tile." : inspection.Doing;
		_doing.ThemeTypeVariation = inspection.Title == "" ? UiTheme.MutedLabel : "";
		_doing.Visible = figures == 0 && _doing.Text != "";
		_refusal.Text = inspection.Refusal;
		_refusal.Visible = inspection.Refusal != "";

		// One block per goblin, made once and reused; the note is left off when several share the tile, to keep the panel short.
		while (_blocks.Count < goblins.Count)
		{
			var block = new GoblinBlock();
			_blocks.Add(block);
			_goblins.AddChild(block);
		}
		for (var i = 0; i < _blocks.Count; i++)
		{
			_blocks[i].Visible = i < goblins.Count;
			if (i < goblins.Count)
				_blocks[i].Show(goblins[i], withNote: goblins.Count == 1, ruled: i > 0);
		}
		_goblins.Visible = goblins.Count > 0;

		// Rows are rebuilt only when the stock changes, not on every tick the cursor rests.
		if (!inspection.Stock.SequenceEqual(_shown.Stock))
		{
			foreach (var row in _stock.GetChildren())
				row.QueueFree();
			for (var i = 0; i < inspection.Stock.Count; i++)
				_stock.AddChild(StockRow(inspection.Stock[i], striped: i % 2 == 0));
		}
		_stock.Visible = inspection.Stock.Count > 0;

		_note.Text = inspection.Note;
		_note.Visible = inspection.Note != "" && figures == 0;
		_shown = inspection;
	}

	static PanelContainer StockRow(StockLine line, bool striped)
	{
		var stripe = new PanelContainer { ThemeTypeVariation = striped ? UiTheme.StripeRow : UiTheme.PlainRow, MouseFilter = MouseFilterEnum.Ignore };
		var row = new HBoxContainer();
		stripe.AddChild(row);
		row.AddThemeConstantOverride("separation", 8);
		row.AddChild(MaterialSprites.Icon(line.Material, line.Waiting));
		row.AddChild(new Label { Text = line.Material.ToString(), SizeFlagsHorizontal = SizeFlags.ExpandFill });
		var tag = line.Full ? "full" : line.Waiting ? "waiting" : "";
		if (tag != "")
		{
			var label = UiTheme.Text(tag, UiTheme.MutedLabel);
			if (line.Full)
				label.AddThemeColorOverride("font_color", WarrenView.FullCountChipColor);
			row.AddChild(label);
		}
		row.AddChild(new Label { Text = line.Count.ToString(), CustomMinimumSize = new Vector2(34, 0), HorizontalAlignment = HorizontalAlignment.Right });
		return stripe;
	}

	/// <summary>The words of one Event icon: its symbol beside a caption and a line. Hidden while there is none.</summary>
	internal sealed partial class IncidentRow : HBoxContainer
	{
		readonly TextureRect _icon = EventIcons.Icon(EventIconKind.Shirk);
		readonly Label _caption = UiTheme.Text("", UiTheme.MutedLabel, wrap: true);
		readonly Label _line = UiTheme.Text("", wrap: true);

		public IncidentRow()
		{
			Name = "Incident";
			AddThemeConstantOverride("separation", 8);
			AddChild(_icon);
			var words = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
			words.AddThemeConstantOverride("separation", 0);
			AddChild(words);
			words.AddChild(_caption);
			words.AddChild(_line);
		}

		public string Caption => _caption.Text;

		public void Show(IncidentReading? reading)
		{
			Visible = reading is not null;
			if (reading is not { } incident)
				return;
			_icon.Texture = EventIcons.TextureOf(incident.Kind);
			_caption.Text = incident.Caption;
			_line.Text = $"\u201c{incident.Line}\u201d";
		}
	}

	/// <summary>
	/// One goblin of the tile: its portrait over its Role, its name, what it is doing (in the colour of its ring on the map while it wears one), its
	/// three Need meters and its Chaos.
	/// </summary>
	sealed partial class GoblinBlock : VBoxContainer
	{
		// Between one goblin of a crowd and the next.
		readonly HSeparator _rule = new();
		readonly Portrait _portrait = new();
		readonly Label _name = UiTheme.Text("", UiTheme.NameLabel, wrap: true);
		readonly Label _doing = UiTheme.Text("", wrap: true);
		readonly IncidentRow _incident = new();
		readonly MeterBar[] _bars = new MeterBar[4];
		readonly Label[] _values = new Label[4];
		readonly Label _note = UiTheme.Text("", UiTheme.MutedLabel, wrap: true);

		public GoblinBlock()
		{
			AddThemeConstantOverride("separation", 2);
			AddChild(_rule);
			var meters = new VBoxContainer();
			meters.AddThemeConstantOverride("separation", 1);
			// Whose meter it is, in a picture and, on the pointer, in a word.
			(string Name, Need Need, Control Mark)[] kinds =
			[
				("Grub", Need.Grub, MaterialSprites.Icon(Goblins.Sim.Material.Grub)), ("Grog", Need.Grog, MaterialSprites.Icon(Goblins.Sim.Material.Grog)),
				("Sleep", Need.Sleep, Snore()), ("Chaos", Need.None, UiTheme.Picture("icon-skull")),
			];
			for (var i = 0; i < kinds.Length; i++)
			{
				var row = new HBoxContainer { TooltipText = kinds[i].Name };
				row.AddThemeConstantOverride("separation", 6);
				meters.AddChild(row);
				kinds[i].Mark.CustomMinimumSize = new Vector2(18, 18);
				row.AddChild(kinds[i].Mark);
				_bars[i] = new MeterBar { Need = kinds[i].Need, IsChaos = i == 3 };
				row.AddChild(_bars[i]);
				_values[i] = new Label { SizeFlagsHorizontal = SizeFlags.ExpandFill, HorizontalAlignment = HorizontalAlignment.Right };
				row.AddChild(_values[i]);
			}
			AddChild(_portrait.Beside(_name, _doing, meters));
			AddChild(_incident);
			AddChild(_note);
		}

		static Label Snore()
		{
			var snore = UiTheme.Text("Zz");
			snore.AddThemeColorOverride("font_color", UiTheme.SleepColor);
			return snore;
		}

		public void Show(GoblinReading reading, bool withNote, bool ruled)
		{
			_rule.Visible = ruled;
			_portrait.Show(reading.Role == Role.Brute ? GoblinSprites.Brute(reading.Goblin) : GoblinSprites.Grunt(reading.Goblin), reading.Role.ToString());
			_name.Text = GoblinNames.For(reading.Goblin);
			_doing.Text = reading.Doing;
			_doing.AddThemeColorOverride("font_color", reading.Shirking ? WarrenView.ShirkColor.Lightened(0.25f) : reading.Fighting ? WarrenView.FightColor.Lightened(0.15f)
				: reading.Stealing ? WarrenView.ThiefColor.Lightened(0.4f) : reading.Fleeing ? WarrenView.FleeColor : reading.Cornered ? WarrenView.CorneredColor : UiTheme.TextColor);
			_incident.Show(reading.Incident);
			for (var i = 0; i < _bars.Length; i++)
			{
				var value = i < reading.Meters.Count ? reading.Meters[i].Value : reading.Chaos;
				var warn = i < reading.Meters.Count ? NeedRules.IsCraving(value) : value >= ChaosRules.ActingOutThreshold;
				_bars[i].SetValue(value);
				_values[i].Text = value.ToString();
				_values[i].AddThemeColorOverride("font_color", warn ? UiTheme.WarningColor : UiTheme.TextColor);
			}
			_note.Text = reading.Note;
			_note.Visible = withNote && reading.Note != "";
		}
	}
}
