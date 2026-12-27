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

	public NewsSign()
	{
		ThemeTypeVariation = UiTheme.SignPanel;
		TextureRepeat = TextureRepeatEnum.Enabled;
		TextureFilter = TextureFilterEnum.Nearest;
		var lines = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
		lines.AddThemeConstantOverride("separation", 0);
		AddChild(lines);
		lines.AddChild(News);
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
		var arrived = false;
		for (var h = 0; h < (s?.HeroCount ?? 0); h++)
			arrived |= HeroSystem.IsUp(s!, h);
		var news = arrived ? ArrivalLine : s is { HeroCount: 0, PartyWarningTick: > 0 } ? WarningLine : "";
		var paused = s is { Paused: true } ? PausedLine : "";
		News.Text = news;
		News.Visible = news != "";
		News.AddThemeColorOverride("font_color", arrived ? UiTheme.WarningColor : UiTheme.AccentColor);
		Paused.Text = paused;
		Paused.Visible = paused != "";
		Visible = news != "" || paused != "";
		QueueRedraw();
	}

	// The chains run from the top of the screen to the board, whatever its height.
	public override void _Draw()
	{
		foreach (var x in new[] { 28, Size.X - 32 })
			DrawTextureRect(_chain, new Rect2(x, -Position.Y - 8, 4, Position.Y + 8), tile: true);
	}
}
