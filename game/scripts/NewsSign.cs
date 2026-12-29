using Godot;
using Goblins.Sim;

namespace AThousandGoblinsDeep;

/// <summary>
/// The board hanging over the map: the Party's news, and under it the pause cue. It hangs only while there is something on it. It is hung by
/// its foot, so a second line lifts the first and nothing comes further down over the map.
/// </summary>
public partial class NewsSign : PanelContainer
{
	public const string PausedLine = "PAUSED · the warren holds its breath";
	public const string WarningLine = "Heroes are coming. They have smelt lunch.";
	public const string ArrivalLine = "HEROES ARE IN · nobody wiped their feet";

	/// <summary>How far down the sign's foot hangs.</summary>
	public const int Foot = 68;

	readonly Texture2D _chain = GD.Load<Texture2D>(UiTheme.ArtPath("chain"));

	/// <summary>The Party's news: the warning line until the Party comes, then the arrival line for as long as any Hero is up in the warren.</summary>
	public Label News { get; } = Line("PartyNews");
	/// <summary>The pause cue: empty unless the warren is paused.</summary>
	public Label Paused { get; } = Line("PausedBanner");
	public Label Report { get; } = Line("InvasionReport");
	public Label Loot { get; } = Line("InvasionLoot");

	public NewsSign()
	{
		ThemeTypeVariation = UiTheme.SignPanel;
		TextureRepeat = TextureRepeatEnum.Enabled;
		TextureFilter = TextureFilterEnum.Nearest;
		var lines = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
		lines.AddThemeConstantOverride("separation", 0);
		AddChild(lines);
		lines.AddChild(News);
		lines.AddChild(Report);
		lines.AddChild(Loot);
		lines.AddChild(Paused);
		Show(null);
	}

	static Label Line(string name)
	{
		var label = UiTheme.Text("", UiTheme.SignLabel);
		label.Name = name;
		label.HorizontalAlignment = HorizontalAlignment.Center;
		return label;
	}

	/// <summary>Read from the state alone, so a loaded save shows what the run did.</summary>
	public void Show(SimState? s)
	{
		var arrived = s is not null && HeroSystem.PartyIsUp(s);
		var news = arrived ? ArrivalLine : s is { HeroCount: 0, PartyWarningTick: > 0 } ? WarningLine : "";
		var paused = s is { Paused: true } ? PausedLine : "";
		News.Text = news;
		News.Visible = news != "";
		News.AddThemeColorOverride("font_color", arrived ? UiTheme.WarningColor : UiTheme.AccentColor);
		Paused.Text = paused;
		var report = s is null ? null : PartyReport.Read(s);
		if (report is { } result)
		{
			Report.Text = $"Goblins lost {result.GoblinDeaths} · Downed {result.HeroesDowned} · Routed {result.HeroesRouted}";
			var heading = s!.Paused ? "PAUSED · Loot" : "Loot";
			Loot.Text = $"{heading} · {result.LootLost} lost · {result.LootSpilled} spilled"
				+ (result.LootHeld > 0 ? $" · {result.LootHeld} held" : "");
		}
		Report.Visible = Loot.Visible = report is not null;
		Paused.Visible = paused != "" && report is null;
		Visible = news != "" || paused != "" || report is not null;
		QueueRedraw();
	}

	// The chains run from the top of the screen to the board, whatever its height.
	public override void _Draw()
	{
		foreach (var x in new[] { 28, Size.X - 32 })
			DrawTextureRect(_chain, new Rect2(x, -Position.Y - 8, 4, Position.Y + 8), tile: true);
	}
}
