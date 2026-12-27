using Godot;
using Goblins.Sim;

namespace AThousandGoblinsDeep;

/// <summary>
/// One Need meter as ten pips in its Need's colour, with a mark at the Craving threshold; the lit pips turn red below it. With <see cref="IsChaos"/>
/// it is a Chaos meter instead: its own colour, a mark where a goblin may begin acting out, and red from there up.
/// </summary>
public partial class MeterBar : Control
{
	const int Pips = 10;
	static readonly Vector2 Pip = new(13, 16);
	const int Step = 15;

	public Need Need { get; set; }
	public bool IsChaos { get; set; }
	public int Value { get; private set; }

	public MeterBar() => Prepare(this);

	/// <summary>Gives <paramref name="bar"/> the room ten pips take.</summary>
	public static void Prepare(Control bar)
	{
		bar.CustomMinimumSize = new Vector2(Pips * Step, Pip.Y + 2);
		bar.SizeFlagsVertical = SizeFlags.ShrinkCenter;
		bar.MouseFilter = MouseFilterEnum.Ignore;
	}

	public void SetValue(int value)
	{
		if (value == Value)
			return;
		Value = value;
		QueueRedraw();
	}

	public override void _Draw()
	{
		var max = IsChaos ? ChaosRules.Max : NeedRules.MeterMax;
		var color = IsChaos
			? Value >= ChaosRules.ActingOutThreshold ? UiTheme.WarningColor : UiTheme.ChaosColor
			: NeedRules.IsCraving(Value) ? UiTheme.WarningColor : UiTheme.Subdued(WarrenView.NeedColor(Need));
		DrawPips(this, Value / (float)max, color);
		var x = Mathf.Round((IsChaos ? ChaosRules.ActingOutThreshold : NeedRules.CravingThreshold) * Pips / (float)max * Step) - 2;
		DrawRect(new Rect2(x, 0, 2, Pip.Y + 2), UiTheme.ThresholdColor);
	}

	/// <summary>Ten pips, <paramref name="fill"/> of them lit in <paramref name="color"/>. Any at all lights one, and the last lit is cut to what is left of it.</summary>
	public static void DrawPips(CanvasItem canvas, float fill, Color color)
	{
		for (var i = 0; i < Pips; i++)
		{
			var at = new Vector2(i * Step, 1);
			canvas.DrawRect(new Rect2(at, Pip), UiTheme.OutlineColor);
			var inside = new Rect2(at + Vector2.One * 2, Pip - Vector2.One * 4);
			canvas.DrawRect(inside, UiTheme.EmptyColor);
			var lit = Mathf.Clamp(fill * Pips - i, 0f, 1f);
			if (lit <= 0)
				continue;
			// In whole steps of three, so a pip that is going looks bitten and not blurred.
			var width = Mathf.Max(3, Mathf.Round(inside.Size.X * lit / 3) * 3);
			canvas.DrawRect(new Rect2(inside.Position, width, inside.Size.Y), color.Darkened(0.12f));
			canvas.DrawRect(new Rect2(inside.Position, width, 4), color.Lightened(0.22f));
		}
	}
}

/// <summary>Ten pips of any share and colour, for what is not a Need: a Hero's Health and Nerve.</summary>
public partial class Gauge : Control
{
	float _fill;
	Color _color;

	public Gauge() => MeterBar.Prepare(this);

	public void Set(int value, int max, Color color)
	{
		var fill = max > 0 ? value / (float)max : 0;
		if (fill == _fill && color == _color)
			return;
		(_fill, _color) = (fill, color);
		QueueRedraw();
	}

	public override void _Draw() => MeterBar.DrawPips(this, _fill, _color);
}
