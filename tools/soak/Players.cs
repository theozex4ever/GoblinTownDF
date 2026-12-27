using Goblins.Sim;

namespace Goblins.Soak;

/// <summary>A scripted player: its orders before the first tick, and before every tick after it. No cleverness, only a plausible warren.</summary>
sealed record Player(string Name, string About, Action<Simulation> Start, Action<Simulation> Tick)
{
	public static readonly Player[] All =
	[
		new("food", "food first, a 4-tile Grub Pit", s => Warren(s, pitWidth: 2), Grow),
		new("big-pit", "food first, a 12-tile Grub Pit", s => Warren(s, pitWidth: 6), Grow),
		new("spikes", "food first, 8 Spikes once there is Stone", s => Warren(s, pitWidth: 2), GrowWithSpikes),
		new("no-orders", "never gives an order", _ => { }, _ => { }),
	];

	static void Warren(Simulation sim, int pitWidth)
	{
		sim.Apply(new PaintPile(0, 12, 18, 17, 21));
		sim.Apply(new PaintRoom(RoomKind.GrubPit, 0, 10, 12, 9 + pitWidth, 13));
		sim.Apply(new PaintRoom(RoomKind.SleepingHeap, 0, 19, 12, 22, 13));
		sim.Apply(new PaintRoom(RoomKind.Brewery, 0, 19, 18, 20, 18));
		sim.Apply(new Designate(DesignationKind.DigStairs, 0, 18, 16, 18, 16));
		sim.Apply(new Designate(DesignationKind.DigStairs, 1, 18, 16, 18, 16));
		sim.Apply(new Designate(DesignationKind.Dig, 1, 15, 14, 21, 18));
	}

	// Paints the Rooms below as they are dug out, then goes on digging a little at a time.
	static void Grow(Simulation sim)
	{
		var tick = sim.State.Tick;
		if (tick == 0 || tick % 250 != 0)
			return;
		sim.Apply(new PaintRoom(RoomKind.FungusFarm, 1, 19, 14, 21, 18));
		if (tick >= 3000)
			sim.Apply(new PaintPile(1, 15, 14, 16, 18));
		if (tick == 3000)
			sim.Apply(new Designate(DesignationKind.DigStairs, 2, 18, 16, 18, 16));
		if (tick < 3500 || tick % 1500 != 500)
			return;
		var k = (int)(tick / 1500 % 8);
		sim.Apply(new Designate(DesignationKind.Dig, tick % 3000 < 1500 ? 2 : 1, 4 + k * 3, 4 + k, 9 + k * 3, 9 + k));
		sim.Apply(new Designate(DesignationKind.Dig, 2, 14, 13, 22, 19));
	}

	static void GrowWithSpikes(Simulation sim)
	{
		Grow(sim);
		// Stone lies two levels down, so the stairs go straight for it. The Spikes stand north and south of the Piles, where the Rogue walks.
		if (sim.State.Tick == 250)
		{
			sim.Apply(new Designate(DesignationKind.DigStairs, 2, 18, 16, 18, 16));
			sim.Apply(new Designate(DesignationKind.Dig, 2, 16, 15, 20, 17));
		}
		if (sim.State.Tick % 250 == 0)
		{
			sim.Apply(new DesignateSpikes(0, 13, 17, 16, 17));
			sim.Apply(new DesignateSpikes(0, 13, 22, 16, 22));
		}
	}
}
