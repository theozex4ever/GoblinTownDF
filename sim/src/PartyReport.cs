namespace Goblins.Sim;

/// <summary>The outcome of P5's one Party, once its last Hero has fallen or left.</summary>
public readonly record struct PartyReport(int GoblinDeaths, int HeroesDowned, int HeroesRouted, int LootLost, int LootSpilled, int LootHeld)
{
	public static PartyReport? Read(SimState state)
	{
		if (state.HeroCount == 0 || HeroSystem.PartyIsUp(state))
			return null;

		var downed = 0;
		var routed = 0;
		var lost = 0;
		var held = 0;
		for (var hero = 0; hero < state.HeroCount; hero++)
		{
			if (state.HeroNerve[hero] == 0)
				routed++;
			if ((HeroState)state.HeroState[hero] == HeroState.Downed)
			{
				downed++;
				held += state.SackTotal(hero);
			}
			else
				lost += state.SackTotal(hero);
		}
		return new PartyReport(state.PartyGoblinDeaths, downed, routed, lost, state.PartyLootSpilled, held);
	}
}
