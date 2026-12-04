using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Debug;
using ArcaneResonance.Content.Glyphs;
using ArcaneResonance.Content.Research;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Craft
{
	/// <summary>
	/// Debugger actions of group F (M4 T2-F), registered through <see cref="ArcaneDebugger.RegisterAction"/>; server or single player, DebugTools on only:
	///   装订：一路到精粹阶   sets every world flag the eight tiers read (King Slime ... the Solar Pillar, the Moon Lord), gives a lead-tier book with a
	///                        marked page (chain) and seal and the altars, chalk, the rite core, the crystals of every tier's core and the offerings of tiers 2-8;
	///                        in single player it also finishes the two M4 notes (the iron to silver notes are done by the debugger's RebindStagesAll mode);
	///   铸终：全套           sets the four pillars as defeated, gives the altars, chalk, the rite core, a crystal for each pillar and the offerings of all four rites.
	/// Space is not reachable by a command: fly up first. Tier 8 and the forging rites only run in space.
	/// </summary>
	public sealed class BindingDebug : ModSystem
	{
		public override void OnModLoad()
		{
			ArcaneDebugger.RegisterAction("装订：一路到精粹阶（旗标、铅阶书、阵材、各档阵核与祭品）", Binding);
			ArcaneDebugger.RegisterAction("铸终：全套（四柱已倒、七曜台、四种晶体、四套祭品）", Forge);
		}

		private static Item Crystal(string aspect, int quality = 80) =>
			ArcaneCrystal.Make(new CrystalData(CrystalCraft.IdOf(aspect), AspectRegistry.None, quality, CrystalData.MaxGrowTier));

		private static void Give(Player player, int type, int stack = 1) => player.QuickSpawnItem(player.GetSource_Misc("ArcaneDebugger"), type, stack);

		private static void Give(Player player, Item item) => player.QuickSpawnItem(player.GetSource_Misc("ArcaneDebugger"), item, item.stack);

		private static void Binding(Player player)
		{
			NPC.downedSlimeKing = true;
			NPC.downedBoss1 = NPC.downedBoss2 = NPC.downedBoss3 = true;
			Main.hardMode = true;
			NPC.downedMechBoss1 = NPC.downedMechBoss2 = NPC.downedMechBoss3 = NPC.downedMechBossAny = true;
			NPC.downedPlantBoss = true;
			NPC.downedAncientCultist = true;
			NPC.downedTowerSolar = true;
			NPC.downedMoonlord = true;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);

			// The book: tier 1 with the default page, so the claim "the chain, the core and the seals do not change" can be read before and after each tier.
			Item book = new(ModContent.ItemType<GlyphBook>());
			Give(player, book);

			Give(player, ModContent.ItemType<QiyaoAltarItem>(), 10);
			Give(player, ModContent.ItemType<RiteCoreItem>());
			Give(player, ModContent.ItemType<ChalkItem>(), 30);

			// Cores: 律 (tier 2), 熔, 育, 雾, 霜, 光, and the 以太 crystal (tier 8); a pair 光 + 灵 to fuse the aether crystal in space (needs aura 500 and bars: see the 注魔 kit).
			foreach (string name in new[] { "Order", "Magma", "Growth", "Mist", "Frost", "Light", "Aether", "Spirit" })
				Give(player, Crystal(name));

			// Offerings of the tiers 2-8 (RebindRite.cs, RebindRiteTiers.cs). The six bars of tier 8 are inside the larger counts of the lower tiers.
			Give(player, ItemID.TinBar, 13);
			Give(player, ItemID.Gel, 30);
			Give(player, ModContent.ItemType<FireOrderDraught>());
			Give(player, ItemID.IronBar, 16);
			Give(player, ItemID.Bone, 40);
			Give(player, ModContent.ItemType<SoulSealUndead>());
			Give(player, ItemID.CopperBar, 21);
			Give(player, ItemID.SoulofLight, 5);
			Give(player, ItemID.SoulofNight, 5);
			Give(player, ItemID.ManaFlower, 8);
			Give(player, ModContent.ItemType<EnchantedMercury>(), 4);
			Give(player, ItemID.SoulofMight, 5);
			Give(player, ItemID.SoulofSight, 5);
			Give(player, ItemID.SoulofFright, 5);
			Give(player, ItemID.SilverBar, 26);
			Give(player, ItemID.ChlorophyteBar, 15);
			Give(player, ItemID.Glass, 20);
			Give(player, ItemID.GoldBar, 31);
			Give(player, ItemID.FragmentSolar, 12);
			Give(player, ItemID.HallowedBar, 10);
			Give(player, ItemID.LeadBar, 1);
			Give(player, ItemID.LunarBar, 20);

			string tail = "研究要自己做（多人时研究在你自己的客户端，服务器改不了）。";
			if (player.whoAmI == Main.myPlayer && Main.netMode == NetmodeID.SinglePlayer) {
				ArcanePlayer ap = player.GetModPlayer<ArcanePlayer>();
				ap.Unlock(M3cResearchIds.NoteRebindGold);
				ap.Unlock(M3cResearchIds.NoteRebindQuint);
				tail = "两张新笔记「金阶之礼」「精粹阶之礼」已解锁；铁到银的笔记用调试器的 RebindStagesAll 模式，锡阶笔记自己做。";
			}
			ArcaneDebugger.Reply(player, "装订全套：已把八档的世界旗标设好，并发放铅阶书、阵材、各档阵核与祭品。" + tail
				+ "每档：七曜台每边按档位摆（金阶 3 座、精粹阶 4 座，粉笔 18 与 20 枚），阵核放对应魔素晶体，书放工件格，再开始。"
				+ "金阶要正午前后、地表；精粹阶要太空层、阵核是以太晶；每升一档，书的页、书芯、印位都不该变。");
		}

		private static void Forge(Player player)
		{
			NPC.downedTowerSolar = NPC.downedTowerVortex = NPC.downedTowerNebula = NPC.downedTowerStardust = true;
			Main.hardMode = true;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);

			Give(player, ModContent.ItemType<QiyaoAltarItem>(), 6);
			Give(player, ModContent.ItemType<RiteCoreItem>());
			Give(player, ModContent.ItemType<ChalkItem>(), 14);
			Give(player, Crystal("Light")); // 火·律 part: fire
			Give(player, ArcaneCrystal.Make(new CrystalData(AspectRegistry.Air, AspectRegistry.None, 80, CrystalData.MaxGrowTier)));
			Give(player, ArcaneCrystal.Make(new CrystalData(AspectRegistry.Chaos, AspectRegistry.None, 80, CrystalData.MaxGrowTier)));
			Give(player, ArcaneCrystal.Make(new CrystalData(AspectRegistry.Order, AspectRegistry.None, 80, CrystalData.MaxGrowTier)));
			Give(player, ItemID.FragmentSolar, 20);
			Give(player, ItemID.FragmentVortex, 20);
			Give(player, ItemID.FragmentNebula, 20);
			Give(player, ItemID.FragmentStardust, 20);
			Give(player, ItemID.SoulofLight, 40);
			ArcaneDebugger.Reply(player, "铸终全套：已把四根柱设为已击破，并发放七曜台、四种阵核晶体（光＝含火、风、乱、律）和四套祭品。"
				+ "做法：太空层里七曜台每边 2 座、粉笔 12 枚，阵心放对应魔素的晶体，不放工件，开始；60 秒后得到一枚终极字形物品，右键学会。"
				+ "带哪一种碎片就是哪一条；阵核留下。");
		}
	}
}
