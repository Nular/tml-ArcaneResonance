using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Content.Accessories;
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

		public override void OnModLoad()
		{
			ArcaneDebugger.RegisterAction("镶嵌全套（T2-F）", Kit);
			ArcaneDebugger.RegisterAction("镶嵌与饰品全套（M4 T2-E）", KitM4);
			ArcaneDebugger.RegisterAction("核对：H4 装备区份额（M4 T2-E）", BudgetReport);
			ArcaneDebugger.RegisterAction("核对：减伤合计上限（开/关，M4 T2-E，单人）", ToggleReductionStress);
		}

		/// <summary>
		/// M4 T2-E set: the world after the Moon Lord (so the third door, the aether and every effect are awake), a two-socket staff (its tooltip shows the riddle
		/// of the third door) and a three-socket staff, two aether crystals, the three accessories, a mana pool, and the offerings of the third opening rite.
		/// </summary>
		private const float ClassAShares = 0.085f;

		private static void KitM4(Player player)
		{
			var src = player.GetSource_Misc("InlayDebug");
			Main.hardMode = true;
			NPC.downedMechBoss1 = NPC.downedMechBoss2 = NPC.downedMechBoss3 = NPC.downedMechBossAny = NPC.downedPlantBoss = true;
			NPC.downedAncientCultist = NPC.downedMoonlord = true;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);
			if (Main.netMode == NetmodeID.SinglePlayer)
				player.Arcane().Unlock(B2ResearchIds.Inlay);

			foreach ((int weapon, int sockets) in new[] { (ItemID.AmethystStaff, 2), (ItemID.CrystalStorm, InlayData.MaxSockets) }) {
				var item = new Item(weapon);
				if (item.TryGetGlobalItem(out InlayGlobalItem g)) {
					for (int i = 0; i < sockets; i++)
						g.Inlay = g.Inlay.WithSocketOpened();
				}
				player.QuickSpawnItem(src, item);
			}
			if (AspectRegistry.TryGet("Aether", out AspectDef aether)) {
				for (int i = 0; i < 2; i++)
					player.QuickSpawnItem(src, ArcaneCrystal.Make(new CrystalData(aether.Id, AspectRegistry.None, 100, 3)));
			}
			player.QuickSpawnItem(src, ModContent.ItemType<OrderRing>());
			player.QuickSpawnItem(src, ModContent.ItemType<PoolHeartPendant>());
			player.QuickSpawnItem(src, ModContent.ItemType<StillnessAmulet>());
			player.QuickSpawnItem(src, ModContent.ItemType<ManaPoolItem>());
			player.QuickSpawnItem(src, ItemID.FragmentStardust, 10);
			player.QuickSpawnItem(src, ItemID.FragmentSolar, 5);
			player.QuickSpawnItem(src, ItemID.FragmentVortex, 5);
			player.QuickSpawnItem(src, ItemID.FragmentNebula, 5);
			ArcaneDebugger.Reply(player, "镶嵌与饰品全套：月后进度，2 孔法杖（提示行有谜语）、3 孔法杖，2 颗以太晶，3 件饰品，魔力池，开孔·叁祭品。"
				+ "以太：握 3 孔法杖、镶以太晶，被打到致命时留 1 点生命。");
		}

		/// <summary>Prints the equipment zone budget of m4-systems 11.2 for H4 from the real constants, so the 18.5% claim can be read off a running game.</summary>
		private static void BudgetReport(Player player)
		{
			float flat = InlayData.MaxSockets * InlayGlobalItem.MaxBonus;
			float ring = OrderRing.GearBonus;
			// Design shares of the three class A effects of the plan's example (U8 夜凛 3, U9 圣辉 3, U1 熔心 2.5), at strength 1 and at the class A cap.
			float nominal = ClassAShares;
			float cap = ClassAShares * InlayLoadout.MaxClassAStrength;
			float stageCap = ArcaneZones.GearCapNow();
			ArcaneDebugger.Reply(player,
				$"装备区（H4 上限 {stageCap * 100f:0.#}%）：数值 {flat * 100f:0.#} + 律环 {ring * 100f:0.#} = {(flat + ring) * 100f:0.#}（这部分真的进 AddGear）；"
				+ $"三个 A 类效果按设计份额 {nominal * 100f:0.#}（强度 1）合计 {(flat + ring + nominal) * 100f:0.#}，"
				+ $"强度顶到 {InlayLoadout.MaxClassAStrength} 时 {(flat + ring + cap) * 100f:0.#}，被累加器夹到 {System.Math.Min(flat + ring + cap, ArcaneZones.GearTotalCap) * 100f:0.#}"
				+ $"（A 类强度乘 {player.Zones().ClassAScale(cap):0.###}，上限 {ArcaneZones.GearTotalCap * 100f:0.#}%）。");
		}

		private static void ToggleReductionStress(Player player)
		{
			AccessoryPlayer ap = player.GetModPlayer<AccessoryPlayer>();
			ap.StressReduction = !ap.StressReduction;
			ArcaneDebugger.Reply(player, ap.StressReduction
				? $"减伤压力测试已开：每刻另加 10%（当药剂和饰品的替身）。握一把镶了坚壁的法杖，合计应被截在 {ArcaneLimits.MaxDamageReduction() * 100f:0.#}%；当前合计 {player.Limits().DamageReductionNow * 100f:0.#}%。"
				: "减伤压力测试已关。");
		}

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
