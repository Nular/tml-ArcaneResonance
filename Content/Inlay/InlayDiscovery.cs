using ArcaneResonance.Common.Data;
using ArcaneResonance.Content.Npcs;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Inlay
{
	/// <summary>
	/// How a player finds out about the third door, the aether inlay and the accessories (M4 T2-E, plan S7; m3-systems 4.7 "发现方式 M4"):
	/// three Scholar rumors, registered in the scholar registry of M4 T0 (text: Localization/*_Mods.ArcaneResonance.M4E.hjson, "Rumor.*"),
	/// plus the riddle on a two-socket weapon's tooltip (<see cref="InlayGlobalItem"/>) and the codex pages in CodexData.M4E.cs.
	/// The Scholar says each line only while it still helps: the door rumor stops once the player carries a weapon with three sockets.
	/// </summary>
	public sealed class InlayDiscovery : ModSystem
	{
		public override void OnModLoad()
		{
			// After the Lunatic Cultist: the third door. Weight 2: the first thing a player who finished two doors should hear.
			ScholarRumors.Register("Mods.ArcaneResonance.M4E.Rumor.Gate3", () => NPC.downedAncientCultist && !HasThreeSockets(), 2);
			// After the Moon Lord: what the aether does in a socket.
			ScholarRumors.Register("Mods.ArcaneResonance.M4E.Rumor.Aether", () => NPC.downedMoonlord);
			// After Plantera: the three accessories.
			ScholarRumors.Register("Mods.ArcaneResonance.M4E.Rumor.Gear", () => NPC.downedPlantBoss);
		}

		private static bool HasThreeSockets()
		{
			foreach (Item item in Main.LocalPlayer.inventory)
				if (!item.IsAir && InlayData.TryGetRaw(item, out InlayData d) && d.Sockets >= InlayData.MaxSockets)
					return true;
			return false;
		}
	}
}
