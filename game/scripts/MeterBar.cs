using Godot;
using Goblins.Sim;

namespace AThousandGoblinsDeep;

/// <summary>
/// One Need meter as a framed bar in its Need's colour, with a tick at the Craving threshold; the bar turns red below it. With <see cref="IsChaos"/> it
/// is a Chaos meter instead: its own colour, a tick where a goblin may begin acting out, and red from there up.
/// </summary>
public partial class MeterBar : Control
{
	/// <summary>How tall a framed bar stands.</summary>
	public const int BarHeight = 14;

	public Need Need { get; set; }
	public bool IsChaos { get; set; }
	public int Value { get; private set; }

	public MeterBar()
	{
		CustomMinimumSize = new Vector2(0, BarHeight);
		SizeFlagsHorizontal = SizeFlags.ExpandFill;
		SizeFlagsVertical = SizeFlags.ShrinkCenter;
		MouseFilter = MouseFilterEnum.Ignore;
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
		DrawFramed(this, Size, Value / (float)max, color);
		var x = Mathf.Round(2 + (Size.X - 4) * (IsChaos ? ChaosRules.ActingOutThreshold : NeedRules.CravingThreshold) / max);
		DrawRect(new Rect2(x - 1, 0, 3, Size.Y), UiTheme.OutlineColor);
		DrawRect(new Rect2(x, 0, 1, Size.Y), UiTheme.ThresholdColor);
	}

	/// <summary>A bar <paramref name="fill"/> full in <paramref name="color"/>, in a dark frame, shaded along its bottom edge.</summary>
	public static void DrawFramed(CanvasItem canvas, Vector2 size, float fill, Color color)
	{
		canvas.DrawRect(new Rect2(Vector2.Zero, size), UiTheme.OutlineColor);
		canvas.DrawRect(new Rect2(1, 1, size.X - 2, size.Y - 2), UiTheme.TrackLipColor);
		canvas.DrawRect(new Rect2(1, 1, size.X - 3, size.Y - 3), UiTheme.TrackColor);
		var width = Mathf.Round((size.X - 4) * Mathf.Clamp(fill, 0f, 1f));
		if (width <= 0)
			return;
		var height = size.Y - 4;
		canvas.DrawRect(new Rect2(2, 2, width, height), color);
		canvas.DrawRect(new Rect2(2, 2, width, 1), color.Lightened(0.15f));
		canvas.DrawRect(new Rect2(2, size.Y - 4, width, 2), color.Darkened(0.3f));
	}
}

/// <summary>A framed bar of any share and colour, for what is not a Need: a Hero's Health and Nerve.</summary>
public partial class Gauge : Control
{
	float _fill;
	Color _color;

	public Gauge()
	{
		CustomMinimumSize = new Vector2(0, MeterBar.BarHeight);
		SizeFlagsHorizontal = SizeFlags.ExpandFill;
		SizeFlagsVertical = SizeFlags.ShrinkCenter;
		MouseFilter = MouseFilterEnum.Ignore;
	}

	public void Set(int value, int max, Color color)
	{
		var fill = max > 0 ? value / (float)max : 0;
		if (fill == _fill && color == _color)
			return;
		(_fill, _color) = (fill, color);
		QueueRedraw();
	}

	public override void _Draw() => MeterBar.DrawFramed(this, Size, _fill, _color);
}
