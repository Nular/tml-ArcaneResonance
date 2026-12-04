using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Debug;
using ArcaneResonance.Content.Mana;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Inlay
{
	/// <summary>
	/// The group's debugger action "镶嵌全套" (round3-plan 2.1, registered through <see cref="ArcaneDebugger.RegisterAction"/>). It runs on the
	/// server / single player, only with DebugTools on. It
	///   · sets the world to "Plantera down" (every effect is awake), and in single player also marks the inlay research done;
	///   · hands out two magic weapons with all 3 sockets already open (Amethyst Staff, Crystal Storm) and a target dummy;
	///   · hands out one tier 3 / quality 100 crystal for each of the 17 effect aspects (G1-G8, U1-U3, U5-U10), the six traits on tier 4 crystals,
	///     and the six rune shards.
	/// Hand-test path: docs/dev/m3/t2-f.md section 3.
	/// </summary>
	public sealed class InlayDebug : ModSystem
	{
		private static readonly string[] EffectAspects = {
			"Fire", "Water", "Earth", "Air", "Life", "Void", "Order", "Chaos",
			"Magma", "Crystalline", "Growth", "Mist", "Storm", "Decay", "Frost", "Light", "Spirit",
		};

		public override void OnModLoad() => ArcaneDebugger.RegisterAction("镶嵌全套（T2-F）", Kit);

		private static void Kit(Player player)
		{
			var src = player.GetSource_Misc("InlayDebug");
			Main.hardMode = true;
			NPC.downedMechBoss1 = NPC.downedMechBoss2 = NPC.downedMechBoss3 = NPC.downedMechBossAny = NPC.downedPlantBoss = true;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);
			if (Main.netMode == NetmodeID.SinglePlayer)
				player.Arcane().Unlock(B2ResearchIds.Inlay);

			foreach (int weapon in new[] { ItemID.AmethystStaff, ItemID.CrystalStorm }) {
				var item = new Item(weapon);
				if (item.TryGetGlobalItem(out InlayGlobalItem g)) {
					for (int i = 0; i < InlayData.MaxSockets; i++)
						g.Inlay = g.Inlay.WithSocketOpened();
				}
				player.QuickSpawnItem(src, item);
			}
			player.QuickSpawnItem(src, ItemID.TargetDummy);

			foreach (string name in EffectAspects) {
				if (AspectRegistry.TryGet(name, out AspectDef def))
					player.QuickSpawnItem(src, ArcaneCrystal.Make(new CrystalData(def.Id, AspectRegistry.None, 100, 3)));
			}
			for (int t = 1; t <= CrystalTraits.Count; t++)
				player.QuickSpawnItem(src, ArcaneCrystal.Make(new CrystalData(AspectRegistry.Life, AspectRegistry.None, 100, 4, (CrystalTrait)t)));
			for (int r = 0; r < RuneNames.Count; r++) {
				if (RuneNames.TryItemType(r, out int type))
					player.QuickSpawnItem(src, type);
			}
			ArcaneDebugger.Reply(player, "镶嵌全套：世纪之花后进度，两把 3 孔法杖，17 种效果晶体，6 枚特性晶体，6 枚符文片");
		}
	}
}
