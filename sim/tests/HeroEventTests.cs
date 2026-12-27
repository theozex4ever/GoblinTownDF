using Goblins.Sim;
using Xunit;
using static Goblins.Sim.Tests.SimTestHelpers;

namespace Goblins.Sim.Tests;

/// <summary>
/// P5's Hero events, the facts P6's Legends and the Event icons read: the Party's warning and arrival, a goblin's Hit on a Hero, a Hero Downed or
/// Routed, the Cleric's healing, the Rogue's looting, and a Hero leaving the map. Each is emitted at the moment it happens and changes nothing.
/// </summary>
public class HeroEventTests
{
	const int Knight = 0, Rogue = 1, Cleric = 2;

	static int At(SimState s, int x, int y, int z = 0) => s.TileIndex(x, y, z);

	/// <summary>A warren with no goblins and nothing lying about, the Party summoned and its arrival events drained. Nobody has a goal yet.</summary>
	static Simulation Summoned(int seed = 1)
	{
		var sim = Simulation.NewWorld(seed);
		sim.State.GoblinCount = 0;
		Array.Clear(sim.State.TileItems);
		sim.RecheckReachability();
		sim.Apply(new SummonHeroes());
		sim.DrainEvents();
		return sim;
	}

	/// <summary>
	/// Takes the Heroes out of the fight without a sound: Downed through the silent form of the damage rule. Whoever still stands gets back the
	/// Nerve their fall cost, so each test starts from a steady Hero.
	/// </summary>
	static void Sideline(SimState s, params int[] heroes)
	{
		foreach (var h in heroes)
			HeroSystem.Damage(s, h, 100);
		for (var h = 0; h < HeroRules.PartySize; h++)
			if (s.HeroState[h] != (byte)HeroState.Downed)
				(s.HeroState[h], s.HeroNerve[h]) = ((byte)HeroState.Visiting, NerveRules.Max);
	}

	static List<SimEvent> RunCollecting(Simulation sim, int ticks)
	{
		var events = new List<SimEvent>();
		for (var i = 0; i < ticks; i++)
		{
			RunTicks(sim, 1);
			events.AddRange(sim.DrainEvents());
		}
		return events;
	}

	/// <summary>Only the events of the given types, in the order they came.</summary>
	static List<SimEvent> Of(IEnumerable<SimEvent> events, params Type[] types) => events.Where(e => types.Contains(e.GetType())).ToList();

	// A Brute at each of the given tiles of z0, fed, watered and rested.
	static void Brutes(Simulation sim, params (int X, int Y)[] at)
	{
		var s = sim.State;
		s.GoblinCount = at.Length;
		for (var g = 0; g < at.Length; g++)
		{
			(s.GoblinX[g], s.GoblinY[g], s.GoblinZ[g]) = (at[g].X, at[g].Y, 0);
			(s.GoblinGrub[g], s.GoblinGrog[g], s.GoblinSleep[g]) = (100, 100, 100);
			(s.GoblinRole[g], s.GoblinHealth[g]) = ((byte)Role.Brute, HealthRules.BruteHealth);
		}
		sim.RecheckReachability();
	}

	// ---- the warning and the arrival ----

	static Simulation Still(int seed = 1)
	{
		var sim = Simulation.NewWorld(seed);
		sim.State.GoblinCount = 0;
		Array.Clear(sim.State.TileItems);
		sim.RecheckReachability();
		return sim;
	}

	static void Provision(Simulation sim)
	{
		var s = sim.State;
		var pile = At(s, 4, 4);
		s.Piles[pile] = 1;
		s.AddItems(pile, Material.Grub, HeroRules.LureUnits);
		sim.RecheckReachability();
	}

	[Fact]
	public void The_warning_is_one_event_on_the_tick_it_shows_and_names_the_tick_the_Party_will_arrive()
	{
		var sim = Still();
		RunCollecting(sim, 10);
		Provision(sim);

		var events = RunCollecting(sim, 1);

		Assert.Equal(11, sim.State.PartyWarningTick);
		Assert.Equal([new ArrivalWarned(ArrivalTick: 611)], Of(events, typeof(ArrivalWarned)));
		// Nothing more is said about it until the Party comes.
		Assert.Empty(Of(RunCollecting(sim, 598), typeof(ArrivalWarned)));
	}

	[Fact]
	public void The_warning_on_a_bare_warren_shows_at_tick_11400_for_an_arrival_at_12000()
	{
		var sim = Still();
		RunCollecting(sim, 11_399);

		var events = RunCollecting(sim, 1);

		Assert.Equal([new ArrivalWarned(ArrivalTick: 12_000)], Of(events, typeof(ArrivalWarned)));
	}

	[Fact]
	public void The_Party_arrives_on_the_tick_the_warning_promised_with_one_event_naming_its_edge()
	{
		var sim = Still();
		Provision(sim);
		// The warning shows on the first tick, for an arrival on tick 601.
		RunCollecting(sim, 1);

		var before = RunCollecting(sim, 599);
		Assert.Empty(Of(before, typeof(PartyArrived)));
		var events = RunCollecting(sim, 1);

		Assert.Equal(601, sim.State.Tick);
		Assert.Equal([new PartyArrived(sim.State.PartyEdge)], Of(events, typeof(PartyArrived)));
		Assert.Empty(Of(RunCollecting(sim, 100), typeof(PartyArrived), typeof(ArrivalWarned)));
	}

	[Fact]
	public void A_summoned_Party_arrives_with_no_warning_and_only_once()
	{
		var sim = Simulation.NewWorld(seed: 1);

		sim.Apply(new SummonHeroes());
		var events = sim.DrainEvents();

		Assert.Equal([new PartyArrived(sim.State.PartyEdge)], Of(events, typeof(PartyArrived)));
		Assert.Empty(Of(events, typeof(ArrivalWarned)));

		sim.Apply(new SummonHeroes());
		Assert.Empty(sim.DrainEvents());
	}

	[Fact]
	public void The_arrival_comes_before_a_Spike_it_lands_on_is_sprung()
	{
		var probe = Simulation.NewWorld(seed: 1);
		probe.Apply(new SummonHeroes());
		var landing = probe.State.HeroTile[0];
		var sim = Simulation.NewWorld(seed: 1);
		sim.State.Spikes[landing] = (byte)SpikeState.Armed;

		sim.Apply(new SummonHeroes());
		var events = Of(sim.DrainEvents(), typeof(PartyArrived), typeof(HeroSpiked));

		Assert.Equal([new PartyArrived(sim.State.PartyEdge), new HeroSpiked(0, landing)], events);
	}

	// ---- a goblin hits a Hero ----

	[Fact]
	public void A_Brute_hitting_a_Hero_is_one_event_naming_both_on_each_Hit()
	{
		var sim = Summoned();
		var s = sim.State;
		Sideline(s, Rogue, Cleric);
		Brutes(sim, (10, 10));
		s.HeroTile[Knight] = At(s, 11, 10);

		var first = RunCollecting(sim, 1);
		var between = RunCollecting(sim, 9);
		var again = RunCollecting(sim, 1);

		Assert.Equal([new HeroHit(Knight, 0)], Of(first, typeof(HeroHit)));
		Assert.Empty(Of(between, typeof(HeroHit)));
		Assert.Equal([new HeroHit(Knight, 0)], Of(again, typeof(HeroHit)));
	}

	[Fact]
	public void A_cornered_Grunt_hitting_back_is_an_event_too()
	{
		var sim = Summoned();
		var s = sim.State;
		Sideline(s, Rogue, Cleric);
		// A Grunt in a one-tile pocket, with nowhere to flee to.
		var pocket = At(s, 20, 20, 1);
		s.TileKinds[pocket] = (byte)TileKind.Floor;
		s.GoblinCount = 1;
		(s.GoblinX[0], s.GoblinY[0], s.GoblinZ[0]) = (20, 20, 1);
		(s.GoblinGrub[0], s.GoblinGrog[0], s.GoblinSleep[0]) = (100, 100, 100);
		s.HeroTile[Knight] = pocket;
		sim.RecheckReachability();

		var events = RunCollecting(sim, 30);

		Assert.Contains(new HeroHit(Knight, 0), events);
	}

	[Fact]
	public void Two_Heroes_hurt_in_one_tick_give_two_events_in_goblin_order()
	{
		var sim = Summoned();
		var s = sim.State;
		Sideline(s, Cleric);
		Brutes(sim, (10, 10), (20, 20));
		s.HeroTile[Knight] = At(s, 11, 10);
		s.HeroTile[Rogue] = At(s, 21, 20);

		var events = RunCollecting(sim, 1);

		Assert.Equal([new HeroHit(Knight, 0), new HeroHit(Rogue, 1)], Of(events, typeof(HeroHit)));
	}

	[Fact]
	public void A_Hit_that_Downs_a_Hero_is_followed_by_that_Hero_Downed()
	{
		var sim = Summoned();
		var s = sim.State;
		Sideline(s, Rogue, Cleric);
		Brutes(sim, (10, 10));
		s.HeroTile[Knight] = At(s, 11, 10);
		s.HeroHealth[Knight] = HealthRules.BruteHit;

		var events = RunCollecting(sim, 1);

		Assert.Equal([new HeroHit(Knight, 0), new HeroDowned(Knight)], Of(events, typeof(HeroHit), typeof(HeroDowned)));
		Assert.Equal((byte)HeroState.Downed, s.HeroState[Knight]);
		// A Downed Hero is no enemy: nothing more is hit.
		Assert.Empty(Of(RunCollecting(sim, 30), typeof(HeroHit), typeof(HeroDowned)));
	}

	[Fact]
	public void Two_Heroes_Downed_in_one_tick_are_each_Hit_then_Downed_in_order()
	{
		var sim = Summoned();
		var s = sim.State;
		Sideline(s, Cleric);
		Brutes(sim, (10, 10), (20, 20));
		s.HeroTile[Knight] = At(s, 11, 10);
		s.HeroTile[Rogue] = At(s, 21, 20);
		s.HeroHealth[Knight] = s.HeroHealth[Rogue] = HealthRules.BruteHit;

		var events = RunCollecting(sim, 1);

		Assert.Equal(
			[new HeroHit(Knight, 0), new HeroDowned(Knight), new HeroHit(Rogue, 1), new HeroDowned(Rogue)],
			Of(events, typeof(HeroHit), typeof(HeroDowned)));
	}

	// ---- a Hero Downed ----

	/// <summary>A Knight at (10, 10) with an armed Spike at (11, 10) between it and a goblin at (14, 10), in a corridor. The Rogue and Cleric are down.</summary>
	static Simulation KnightBeforeASpike(int health)
	{
		var sim = Summoned();
		var s = sim.State;
		Sideline(s, Rogue, Cleric);
		for (var x = 0; x < s.Width; x++)
			s.TileKinds[At(s, x, 9)] = s.TileKinds[At(s, x, 11)] = (byte)TileKind.Solid;
		s.GoblinCount = 1;
		(s.GoblinX[0], s.GoblinY[0], s.GoblinZ[0]) = (14, 10, 0);
		(s.GoblinGrub[0], s.GoblinGrog[0], s.GoblinSleep[0]) = (100, 100, 100);
		s.HeroTile[Knight] = At(s, 10, 10);
		s.HeroHealth[Knight] = (byte)health;
		s.Spikes[At(s, 11, 10)] = (byte)SpikeState.Armed;
		sim.RecheckReachability();
		return sim;
	}

	[Fact]
	public void A_Spike_that_Downs_a_Hero_gives_the_Spike_then_Downed_and_no_Hit()
	{
		var sim = KnightBeforeASpike(health: SpikeRules.Damage);

		var events = RunCollecting(sim, 6);

		Assert.Equal([new HeroSpiked(Knight, At(sim.State, 11, 10)), new HeroDowned(Knight)], Of(events, typeof(HeroSpiked), typeof(HeroDowned), typeof(HeroHit)));
		Assert.Equal((byte)HeroState.Downed, sim.State.HeroState[Knight]);
	}

	[Fact]
	public void A_Spike_that_only_hurts_a_Hero_does_not_Down_it()
	{
		var sim = KnightBeforeASpike(health: SpikeRules.Damage + 1);

		var events = RunCollecting(sim, 6);

		Assert.Single(Of(events, typeof(HeroSpiked)));
		Assert.Empty(Of(events, typeof(HeroDowned)));
	}

	[Fact]
	public void A_Hero_is_Downed_once_however_often_it_is_hurt_after()
	{
		var s = Summoned().State;
		var events = new List<SimEvent>();

		HeroSystem.Damage(s, Knight, 29, events);
		Assert.Empty(events);
		HeroSystem.Damage(s, Knight, 1, events);
		HeroSystem.Damage(s, Knight, 5, events);
		HeroSystem.Damage(s, Knight, 100, events);

		Assert.Equal([new HeroDowned(Knight)], Of(events, typeof(HeroDowned)));
	}

	[Fact]
	public void A_Hero_that_has_left_the_map_cannot_be_Downed()
	{
		var s = Summoned().State;
		s.HeroState[Rogue] = (byte)HeroState.Gone;
		var events = new List<SimEvent>();

		HeroSystem.Damage(s, Rogue, 100, events);

		Assert.Empty(events);
	}

	[Fact]
	public void Damage_with_or_without_a_list_to_tell_changes_exactly_the_same_state()
	{
		var told = Summoned();
		var silent = Summoned();
		var events = new List<SimEvent>();

		foreach (var (hero, damage) in new[] { (Knight, 12), (Rogue, 100), (Knight, 100), (Cleric, 4) })
		{
			HeroSystem.Damage(told.State, hero, damage, events);
			HeroSystem.Damage(silent.State, hero, damage);
		}

		Assert.Equal(SimJson.Serialize(silent), SimJson.Serialize(told));
		Assert.NotEmpty(events);
	}

	// ---- a Hero Routed ----

	[Fact]
	public void A_Spike_that_breaks_a_Heros_Nerve_gives_the_Spike_then_Routed()
	{
		var sim = KnightBeforeASpike(health: 30);
		sim.State.HeroNerve[Knight] = NerveRules.SpikeDrain;

		var events = RunCollecting(sim, 6);

		Assert.Equal([new HeroSpiked(Knight, At(sim.State, 11, 10)), new HeroRouted(Knight)], Of(events, typeof(HeroSpiked), typeof(HeroRouted)));
		Assert.True(HeroSystem.IsRouted(sim.State, Knight));
	}

	[Fact]
	public void A_Spike_that_Downs_a_Hero_does_not_Rout_it_but_may_Rout_an_ally_by_the_fall()
	{
		var sim = KnightBeforeASpike(health: SpikeRules.Damage);
		var s = sim.State;
		// The Rogue is up again, with so little Nerve that a Hero falling takes the last of it, far from the Cleric.
		(s.HeroState[Rogue], s.HeroHealth[Rogue], s.HeroNerve[Rogue]) = ((byte)HeroState.Visiting, 15, 1);
		s.HeroTile[Rogue] = At(s, 28, 28);

		var events = RunCollecting(sim, 6);

		Assert.Equal(
			[new HeroSpiked(Knight, At(s, 11, 10)), new HeroDowned(Knight), new HeroRouted(Rogue)],
			Of(events, typeof(HeroSpiked), typeof(HeroDowned), typeof(HeroRouted)));
	}

	[Fact]
	public void An_ally_Downed_that_takes_the_last_of_a_Heros_Nerve_Routes_it_and_only_it()
	{
		var s = Summoned().State;
		// The Cleric steadies the Rogue, so a fall costs it at least the 20 it has.
		s.HeroNerve[Rogue] = 20;
		var events = new List<SimEvent>();

		HeroSystem.Damage(s, Knight, 100, events);

		Assert.Equal([new HeroDowned(Knight), new HeroRouted(Rogue)], events);
		Assert.Equal((byte)HeroState.Leaving, s.HeroState[Rogue]);
	}

	[Fact]
	public void A_Hero_is_Routed_once_however_much_Nerve_it_loses_after()
	{
		var s = Summoned().State;
		s.HeroNerve[Rogue] = 1;
		var events = new List<SimEvent>();

		HeroSystem.Damage(s, Knight, 100, events);
		HeroSystem.Damage(s, Cleric, 100, events);

		Assert.Equal([new HeroRouted(Rogue)], Of(events, typeof(HeroRouted)));
	}

	[Fact]
	public void A_Hero_already_Downed_is_never_Routed()
	{
		var s = Summoned().State;
		s.HeroNerve[Rogue] = 1;
		Sideline(s, Rogue);
		var events = new List<SimEvent>();

		HeroSystem.Damage(s, Knight, 100, events);

		Assert.Equal([new HeroDowned(Knight)], events);
	}

	[Fact]
	public void Being_outnumbered_that_breaks_a_Heros_Nerve_Routes_it_on_the_beat_it_reaches_0()
	{
		var sim = Summoned();
		var s = sim.State;
		Sideline(s, Rogue, Cleric);
		// Two Grunts at the Knight's side, and only the Knight to answer them.
		s.GoblinCount = 2;
		for (var g = 0; g < 2; g++)
		{
			(s.GoblinX[g], s.GoblinY[g], s.GoblinZ[g]) = (10 + g, 11, 0);
			(s.GoblinGrub[g], s.GoblinGrog[g], s.GoblinSleep[g]) = (100, 100, 100);
		}
		s.HeroTile[Knight] = At(s, 10, 10);
		s.HeroNerve[Knight] = 1;
		sim.RecheckReachability();

		var events = RunCollecting(sim, 2);

		Assert.Equal([new HeroRouted(Knight)], Of(events, typeof(HeroRouted)));
	}

	[Fact]
	public void A_Routed_Hero_later_Downed_gives_Routed_then_Downed()
	{
		var sim = Summoned();
		var s = sim.State;
		s.HeroNerve[Rogue] = 20;
		var events = new List<SimEvent>();
		HeroSystem.Damage(s, Knight, 100, events);
		Assert.True(HeroSystem.IsRouted(s, Rogue));

		// A Brute catches the fleeing Rogue.
		Sideline(s, Cleric);
		Brutes(sim, (10, 10));
		s.HeroTile[Rogue] = At(s, 11, 10);
		s.HeroHealth[Rogue] = HealthRules.BruteHit;
		sim.DrainEvents();
		events.AddRange(RunCollecting(sim, 1));

		Assert.Equal(
			[new HeroDowned(Knight), new HeroRouted(Rogue), new HeroHit(Rogue, 0), new HeroDowned(Rogue)],
			Of(events, typeof(HeroDowned), typeof(HeroRouted), typeof(HeroHit)));
		Assert.Equal((byte)HeroState.Downed, s.HeroState[Rogue]);
	}

	// ---- the Cleric heals ----

	[Fact]
	public void The_Cleric_healing_a_Hero_is_one_event_with_the_Health_given()
	{
		var sim = Summoned();
		var s = sim.State;
		Sideline(s, Rogue);
		(s.HeroTile[Knight], s.HeroTile[Cleric]) = (At(s, 10, 10), At(s, 11, 10));
		s.HeroHealth[Knight] = 20;

		var before = RunCollecting(sim, HealthRules.ClericHealTicks - 1);
		var first = RunCollecting(sim, 1);
		var second = RunCollecting(sim, HealthRules.ClericHealTicks);

		Assert.Empty(Of(before, typeof(HeroHealed)));
		Assert.Equal([new HeroHealed(Cleric, Knight, HealthRules.ClericHeal)], Of(first, typeof(HeroHealed)));
		Assert.Equal(26, s.HeroHealth[Knight]);
		Assert.Equal([new HeroHealed(Cleric, Knight, HealthRules.ClericHeal)], Of(second, typeof(HeroHealed)));
	}

	[Fact]
	public void A_heal_names_what_was_given_not_what_was_offered()
	{
		var sim = Summoned();
		var s = sim.State;
		Sideline(s, Rogue);
		(s.HeroTile[Knight], s.HeroTile[Cleric]) = (At(s, 10, 10), At(s, 11, 10));
		s.HeroHealth[Knight] = 28;

		var events = RunCollecting(sim, HealthRules.ClericHealTicks);

		Assert.Equal([new HeroHealed(Cleric, Knight, 2)], Of(events, typeof(HeroHealed)));
	}

	[Fact]
	public void A_Cleric_that_heals_itself_names_itself_twice()
	{
		var sim = Summoned();
		var s = sim.State;
		Sideline(s, Rogue);
		(s.HeroTile[Knight], s.HeroTile[Cleric]) = (At(s, 10, 10), At(s, 11, 10));
		s.HeroHealth[Cleric] = 15;

		var events = RunCollecting(sim, HealthRules.ClericHealTicks);

		Assert.Equal([new HeroHealed(Cleric, Cleric, HealthRules.ClericHeal)], Of(events, typeof(HeroHealed)));
	}

	[Fact]
	public void A_beat_with_nobody_hurt_is_silent_and_so_is_a_Hero_out_of_reach()
	{
		var sim = Summoned();
		var s = sim.State;
		Sideline(s, Rogue);
		(s.HeroTile[Knight], s.HeroTile[Cleric]) = (At(s, 4, 4), At(s, 4, 4));
		Assert.Empty(Of(RunCollecting(sim, 3 * HealthRules.ClericHealTicks), typeof(HeroHealed)));

		// Hurt, and on the far side of a wall of rock, out of the Cleric's three tiles.
		s.HeroTile[Knight] = At(s, 20, 20, 1);
		s.HeroHealth[Knight] = 10;
		var events = RunCollecting(sim, HealthRules.ClericHealTicks);

		Assert.Empty(Of(events, typeof(HeroHealed)));
		Assert.Equal(10, s.HeroHealth[Knight]);
	}

	[Fact]
	public void A_Cleric_that_is_Downed_or_Routed_heals_no_one()
	{
		var sim = Summoned();
		var s = sim.State;
		(s.HeroTile[Knight], s.HeroTile[Cleric]) = (At(s, 10, 10), At(s, 11, 10));
		s.HeroHealth[Knight] = 10;
		HeroSystem.Damage(s, Cleric, 100);
		Assert.Empty(Of(RunCollecting(sim, 2 * HealthRules.ClericHealTicks), typeof(HeroHealed)));

		var routed = Summoned();
		var r = routed.State;
		(r.HeroTile[Knight], r.HeroTile[Cleric]) = (At(r, 10, 10), At(r, 11, 10));
		r.HeroHealth[Knight] = 10;
		r.HeroNerve[Cleric] = 0;
		HeroSystem.SendHome(r, Cleric);
		Assert.Empty(Of(RunCollecting(routed, 2 * HealthRules.ClericHealTicks), typeof(HeroHealed)));
	}

	// ---- the Rogue loots ----

	/// <summary>An empty warren with one Pile two tiles east of the Rogue, who reaches it on the sixth tick and takes its first unit on the eleventh.</summary>
	static (Simulation Sim, int Pile) RogueBesideAPile(int grub = 0, int grog = 0)
	{
		var sim = Summoned();
		var s = sim.State;
		var pile = At(s, 12, 10);
		s.Piles[pile] = 1;
		s.AddItems(pile, Material.Grub, grub);
		s.AddItems(pile, Material.Grog, grog);
		s.HeroTile[Rogue] = At(s, 10, 10);
		sim.RecheckReachability();
		return (sim, pile);
	}

	[Fact]
	public void The_Rogue_taking_a_unit_is_one_event_naming_the_Material_each_5_ticks_Grog_first()
	{
		var (sim, _) = RogueBesideAPile(grub: 20, grog: 1);

		var walking = RunCollecting(sim, 10);
		var loot = RunCollecting(sim, 10);

		Assert.Empty(Of(walking, typeof(HeroLooted)));
		Assert.Equal([new HeroLooted(Rogue, Material.Grog), new HeroLooted(Rogue, Material.Grub)], Of(loot, typeof(HeroLooted)));
		Assert.Equal((1, 1), (sim.State.HeroSackGrog[Rogue], sim.State.HeroSackGrub[Rogue]));
	}

	[Fact]
	public void The_Rogue_gives_an_event_for_every_unit_until_the_sack_is_full()
	{
		var (sim, _) = RogueBesideAPile(grub: 30);

		var events = RunCollecting(sim, 10 + 5 * HeroRules.SackCapacity);

		Assert.Equal(HeroRules.SackCapacity, Of(events, typeof(HeroLooted)).Count);
		Assert.Equal(HeroRules.SackCapacity, sim.State.SackTotal(Rogue));
	}

	[Fact]
	public void A_Rogue_at_an_empty_Pile_loots_nothing_and_says_nothing()
	{
		var (sim, pile) = RogueBesideAPile(grub: 1);
		RunCollecting(sim, 6);
		sim.State.RemoveItems(pile, Material.Grub, 1);

		Assert.Empty(Of(RunCollecting(sim, 30), typeof(HeroLooted)));
	}

	// ---- a Hero leaves the map ----

	[Fact]
	public void When_the_stay_is_up_each_Hero_still_up_leaves_with_one_event_in_Hero_order()
	{
		var sim = Summoned();
		var s = sim.State;
		Sideline(s, Knight);

		var early = RunCollecting(sim, HeroRules.StayTicks - 1);
		var events = RunCollecting(sim, 1);

		Assert.Empty(Of(early, typeof(HeroLeft)));
		Assert.Equal([new HeroLeft(Rogue, Routed: false, Grog: 0, Grub: 0), new HeroLeft(Cleric, Routed: false, Grog: 0, Grub: 0)], Of(events, typeof(HeroLeft)));
		// A Downed Hero stays where it fell, and does not leave later either.
		Assert.Empty(Of(RunCollecting(sim, 200), typeof(HeroLeft)));
		Assert.Equal((byte)HeroState.Downed, s.HeroState[Knight]);
	}

	[Fact]
	public void A_Rogue_leaving_with_a_full_sack_says_what_it_carried_off_and_the_Party_follows()
	{
		var (sim, _) = RogueBesideAPile(grub: 20, grog: 2);
		var s = sim.State;

		var events = RunCollecting(sim, 400);

		var left = Of(events, typeof(HeroLeft)).Cast<HeroLeft>().ToList();
		Assert.Equal([Knight, Rogue, Cleric], left.Select(l => l.Hero).Order().ToList());
		var rogue = left.Single(l => l.Hero == Rogue);
		Assert.False(rogue.Routed);
		Assert.Equal(HeroRules.SackCapacity, rogue.Grog + rogue.Grub);
		Assert.Equal((s.HeroSackGrog[Rogue], s.HeroSackGrub[Rogue]), (rogue.Grog, rogue.Grub));
		Assert.All(left.Where(l => l.Hero != Rogue), l => Assert.Equal(new HeroLeft(l.Hero, false, 0, 0), l));
		Assert.All(s.HeroState, state => Assert.Equal((byte)HeroState.Gone, state));
	}

	[Fact]
	public void A_Routed_Hero_that_makes_it_to_the_edge_says_it_was_Routed_and_what_it_still_held()
	{
		var (sim, _) = RogueBesideAPile(grub: 20, grog: 2);
		var s = sim.State;
		RunCollecting(sim, 16);
		Assert.True(s.SackTotal(Rogue) >= 2);
		s.HeroNerve[Rogue] = 20;
		HeroSystem.Damage(s, Knight, 100, []);

		var events = RunCollecting(sim, 300);

		var rogue = Assert.Single(Of(events, typeof(HeroLeft)).Cast<HeroLeft>(), l => l.Hero == Rogue);
		Assert.True(rogue.Routed);
		Assert.Equal((s.HeroSackGrog[Rogue], s.HeroSackGrub[Rogue]), (rogue.Grog, rogue.Grub));
		Assert.True(rogue.Grog + rogue.Grub >= 2);
		Assert.Equal((byte)HeroState.Gone, s.HeroState[Rogue]);
	}

	[Fact]
	public void A_Hero_leaves_once()
	{
		var sim = Summoned();

		var events = RunCollecting(sim, HeroRules.StayTicks + 300);

		Assert.Equal(3, Of(events, typeof(HeroLeft)).Count);
	}

	// ---- no effect on the run ----

	[Fact]
	public void Listening_changes_nothing_a_run_that_drains_every_event_matches_one_that_never_does()
	{
		static Simulation Run(bool drain)
		{
			var sim = Simulation.NewWorld(seed: 5);
			sim.Apply(new PaintPile(0, 16, 16, 17, 16));
			for (var tick = 0; tick < 1700; tick++)
			{
				if (tick == 100)
					sim.Apply(new SummonHeroes());
				RunTicksQuiet(sim);
				if (drain)
					sim.DrainEvents();
			}
			return sim;
		}

		var listening = Run(drain: true);
		var deaf = Run(drain: false);

		Assert.Equal(SimJson.Serialize(deaf), SimJson.Serialize(listening));
		Assert.Equal(deaf.State.Rng.State, listening.State.Rng.State);
		// A Party that came and fought left its mark in the events, so the comparison is not of two empty runs.
		Assert.Contains(deaf.DrainEvents(), e => e is HeroHit or HeroLooted or HeroLeft);
	}

	static void RunTicksQuiet(Simulation sim) => Assert.Equal(1, sim.Advance(0.1));
}
