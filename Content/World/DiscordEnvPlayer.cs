using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.World
{
	/// <summary>
	/// Environment zone from the player's aura cell (plan.md 4.2 C1, M1 review 2.4, chosen-design 8.3):
	/// <see cref="AuraSystem.SpellFactor"/> - 1 goes into <see cref="ArcaneZones.AddEnv"/> every tick (drained -10%,
	/// dense up to +12%, high dissonance -10%, scaled by the AuraAffectsSpells setting). ArcaneZones adds it to the other
	/// environment sources, clamps the zone and the stage cap, so nothing here multiplies damage directly.
	/// shortcut: a multiplayer client skips a cell that is still all zero (aura 0, dissonance 0, no tendency): that is a cell the
	/// server has not sent yet, and reading it as "drained" would cut damage by 10% for a moment after joining or teleporting.
	/// A truly drained-to-0 cell with nothing else in it is skipped too until it changes; rare, and it only loses the -10%.
	/// </summary>
	public sealed class DiscordEnvPlayer : ModPlayer
	{
		public override void PostUpdateEquips()
		{
			AuraGrid g = AuraSystem.Grid;
			if (g == null)
				return;
			Point c = AuraGrid.CellOfWorld(Player.Center);
			if (!g.InBounds(c.X, c.Y))
				return;
			if (Main.netMode == NetmodeID.MultiplayerClient) {
				int i = g.Index(c.X, c.Y);
				if (g.Aura[i] == 0 && g.Dissonance[i] == 0 && g.Tendency[i] == Common.Aspects.AspectRegistry.None)
					return;
			}
			float f = AuraSystem.SpellFactor(c.X, c.Y) - 1f;
			if (f != 0f)
				Player.Zones().AddEnv(f);
		}
	}
}
