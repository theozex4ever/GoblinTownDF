using Godot;
using Goblins.Sim;

namespace AThousandGoblinsDeep;

/// <summary>What the map's colours mean, on a board the "?" slot hangs up and takes down. Not a Legend: those are chronicle entries.</summary>
public partial class ColourKey : PanelContainer
{
	readonly VBoxContainer _rows = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };

	public ColourKey()
	{
		ThemeTypeVariation = UiTheme.BoardPanel;
		var column = new VBoxContainer();
		column.AddThemeConstantOverride("separation", 6);
		AddChild(column);
		column.AddChild(UiTheme.Text("What the colours mean", UiTheme.TitleLabel));
		var scroll = new ScrollContainer { Name = "ColourKeyScroll", HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = SizeFlags.ExpandFill };
		column.AddChild(scroll);
		scroll.AddChild(_rows);
		_rows.AddThemeConstantOverride("separation", 3);

		Row("A Grunt. Does the digging, eventually", Sprite(GoblinSprites.Grunt(0)));
		Row("A Brute. Does the hitting, immediately", Sprite(GoblinSprites.Brute(0)));
		Row("Click pins the Inspector. Shift-click picks a goblin. L follows it", new Color(1f, 0.8f, 0.36f), outline: true);
		Row("Guard Post. One Brute, as the paperwork allows", WarrenView.GuardColor, outline: true);
		Row("A goblin one level off", WarrenView.FaintGoblinColor);
		Row("Starving", WarrenView.StarvingGoblinColor);
		Row("Pip: craving Grub", WarrenView.NeedColor(Need.Grub));
		Row("Pip: craving Grog", WarrenView.NeedColor(Need.Grog));
		Row("Pip: craving a lie-down", WarrenView.NeedColor(Need.Sleep));
		Row("Ring: shirking", WarrenView.ShirkColor, outline: true);
		Row("Ring: in a fight (crossed mid-scuffle)", WarrenView.FightColor, outline: true);
		Row("Ring: getting over a fight", WarrenView.FightRestColor, outline: true);
		Row("Ring and mask: stealing", WarrenView.ThiefColor, outline: true);
		Row("Spike, designated (grey: no Stone)", SpikeSprites.Icon(SpikeSprites.Marked));
		Row("Spike, armed. Mind your feet", SpikeSprites.Icon(SpikeSprites.Armed));
		Row("Spike, sprung. Wants another Stone", SpikeSprites.Icon(SpikeSprites.Spent));
		Row("Ring and !: a Grunt fleeing a Hero", WarrenView.FleeColor, outline: true);
		Row("Ring and !!: cornered, and hitting back", WarrenView.CorneredColor, outline: true);
		foreach (var kind in System.Enum.GetValues<EventIconKind>())
			Row($"Icon: {char.ToLowerInvariant(EventIcons.Label(kind)[0])}{EventIcons.Label(kind)[1..]}", EventIcons.Icon(kind));
		Row("A Knight. Shiny, noble, rude (I summons the Party)", Sprite(HeroSprites.Of(HeroClass.Knight, 0)));
		Row("A Rogue. Here for your Grub", Sprite(HeroSprites.Of(HeroClass.Rogue, 0)));
		Row("A Cleric. Undoes all your good work", Sprite(HeroSprites.Of(HeroClass.Cleric, 0)));
		Row("Bar: a Hero short of full Health. Lying flat: Downed", WarrenView.HealthBarColor);
		Row("Ringed and sweating: a Hero fleeing, its Nerve gone", WarrenView.RoutedColor, outline: true);
		MaterialRow();
		Row("Loose, no Pile has room for it", WarrenView.WaitingHaulColor);
		Row("A full Pile count: thirty", WarrenView.FullCountChipColor);
		Row("Marked for digging", WarrenView.DesignationColor, outline: true);
		Row("Marked, out of reach", WarrenView.UnreachableColor, outline: true);
	}

	// Match the map's loose and carried items, in Material order.
	void MaterialRow()
	{
		var row = new HBoxContainer();
		row.AddThemeConstantOverride("separation", 2);
		for (var material = Goblins.Sim.Material.Dirt; (int)material <= SimState.CountedMaterials; material++)
			row.AddChild(MaterialSprites.Icon(material));
		row.AddChild(new Control { CustomMinimumSize = new Vector2(4, 0) });
		row.AddChild(UiTheme.Text("Materials"));
		_rows.AddChild(row);
	}

	// Map art at map size: a clean half of the 36 px sprite.
	static TextureRect Sprite(Texture2D texture) => new()
	{
		Texture = texture,
		TextureFilter = TextureFilterEnum.Linear,
		ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
		StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
		CustomMinimumSize = new Vector2(WarrenView.CellSize, WarrenView.CellSize),
		MouseFilter = MouseFilterEnum.Ignore,
	};

	void Row(string text, Color color, bool outline = false) => Row(text, UiTheme.Swatch(color, outline));

	void Row(string text, Control mark)
	{
		var row = new HBoxContainer();
		row.AddThemeConstantOverride("separation", 8);
		// Every mark takes the same room, so the words line up; and the words wrap, so none of them widens the board.
		var slot = new CenterContainer { CustomMinimumSize = new Vector2(WarrenView.CellSize, WarrenView.CellSize), SizeFlagsVertical = SizeFlags.ShrinkBegin, MouseFilter = MouseFilterEnum.Ignore };
		slot.AddChild(mark);
		row.AddChild(slot);
		var words = UiTheme.Text(text, wrap: true);
		words.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		row.AddChild(words);
		_rows.AddChild(row);
	}
}
