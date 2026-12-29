using System;
using System.Collections.Generic;
using Godot;
using Goblins.Sim;

namespace AThousandGoblinsDeep;

/// <summary>Turns view changes and simulation events into sound without changing the run.</summary>
public partial class WarrenAudio : Node
{
	internal string PreferencesPath { get; init; } = "user://audio.cfg";
	static readonly string[] Channels = ["Master", "Music", "Ambience", "Effects"];
	static readonly float[] Defaults = [0.85f, 0.42f, 0.60f, 0.62f];
	static readonly string[] Effects = ["dig", "spike", "hit", "death", "arrival", "clear"];

	readonly ConfigFile _settings = new();
	readonly float[] _levels = (float[])Defaults.Clone();
	readonly AudioStreamPlayer[] _effects = new AudioStreamPlayer[Effects.Length];
	AudioStreamPlayer _music = null!;
	AudioStreamPlayer _surface = null!;
	AudioStreamPlayer _underground = null!;
	float _depthMix, _targetMix;
	bool _hasAudioDevice;

	public override void _Ready()
	{
		_hasAudioDevice = DisplayServer.GetName() != "headless";
		_settings.Load(PreferencesPath);
		for (var channel = 0; channel < Channels.Length; channel++)
			_levels[channel] = Math.Clamp((float)_settings.GetValue("audio", Channels[channel], Defaults[channel]), 0, 1);

		_music = Player("lanterns-under-earth", loop: true);
		_surface = Player("surface", loop: true);
		_underground = Player("underground", loop: true);
		for (var effect = 0; effect < Effects.Length; effect++)
			_effects[effect] = Player(Effects[effect], loop: false);
		Mix();
		if (_hasAudioDevice)
		{
			_music.Play();
			_surface.Play();
			_underground.Play();
		}
	}

	public override void _ExitTree()
	{
		foreach (var node in GetChildren())
			if (node is AudioStreamPlayer player)
			{
				player.Stop();
				player.Stream = null;
			}
		_settings.Dispose();
	}

	AudioStreamPlayer Player(string name, bool loop)
	{
		using var stream = GD.Load<AudioStreamOggVorbis>($"res://audio/{name}.ogg");
		stream.Loop = loop;
		var player = new AudioStreamPlayer { Name = name, Stream = stream };
		AddChild(player);
		return player;
	}

	public Control MakeControls()
	{
		var panel = new PanelContainer { Name = "AudioPanel", ThemeTypeVariation = UiTheme.BoardPanel };
		var rows = new VBoxContainer();
		panel.AddChild(rows);
		rows.AddChild(UiTheme.Text("Audio", UiTheme.TitleLabel));
		for (var channel = 0; channel < Channels.Length; channel++)
		{
			var index = channel;
			var row = new HBoxContainer();
			rows.AddChild(row);
			var label = UiTheme.Text(Channels[channel]);
			label.CustomMinimumSize = new Vector2(100, 0);
			row.AddChild(label);
			var slider = new HSlider
			{
				Name = $"{Channels[channel]}Volume", MaxValue = 1, Step = 0.01, Value = _levels[channel],
				CustomMinimumSize = new Vector2(145, 30), FocusMode = Control.FocusModeEnum.None,
				TooltipText = $"{Channels[channel]} volume. Left is quiet as a sleeping goblin.",
			};
			slider.ValueChanged += value =>
			{
				_levels[index] = (float)value;
				Mix();
				_settings.SetValue("audio", Channels[index], value);
				_settings.Save(PreferencesPath);
			};
			row.AddChild(slider);
		}
		return panel;
	}

	public void SetDepth(int level) => _targetMix = level == 0 ? 0 : 1;

	public override void _Process(double delta)
	{
		if (Mathf.IsEqualApprox(_depthMix, _targetMix))
			return;
		_depthMix = Mathf.MoveToward(_depthMix, _targetMix, (float)delta * 1.4f);
		Mix();
	}

	void Mix()
	{
		var master = _levels[0];
		_music.VolumeLinear = master * _levels[1];
		_surface.VolumeLinear = master * _levels[2] * (1 - _depthMix);
		_underground.VolumeLinear = master * _levels[2] * _depthMix;
		foreach (var player in _effects)
			player.VolumeLinear = master * _levels[3];
	}

	public void PlayEvents(IReadOnlyList<SimEvent> events, SimState state, int level)
	{
		if (!_hasAudioDevice)
			return;
		var played = 0;
		foreach (var incident in events)
		{
			var effect = incident switch
			{
				TileDug e when e.Z == level => 0,
				GoblinSpiked e when e.Tile / (state.Width * state.Height) == level => 1,
				HeroSpiked e when e.Tile / (state.Width * state.Height) == level => 1,
				HeroHit e when state.HeroTile[e.Hero] / (state.Width * state.Height) == level => 2,
				GoblinHit e when state.GoblinZ[e.Goblin] == level => 2,
				GoblinDied e when state.GoblinZ[e.Goblin] == level => 3,
				PartyArrived => 4,
				CorpseCleared e when state.GoblinZ[e.Goblin] == level => 5,
				_ => -1,
			};
			if (effect < 0 || (played & (1 << effect)) != 0)
				continue;
			played |= 1 << effect;
			_effects[effect].Play();
		}
	}
}
