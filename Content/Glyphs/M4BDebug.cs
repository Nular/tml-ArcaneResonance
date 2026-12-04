using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Debug;
using ArcaneResonance.Content.Mana;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>
	/// The group's debugger action "字形全套（T2-B）" (M4 plan 2.4, registered through <see cref="ArcaneDebugger.RegisterAction"/>); runs on the server / single player.
	/// It sets the world to "Moon Lord down" (every T2-B stage is open), in single player marks the forbidden, ultimate and pool glyphs and their notes researched,
	/// hands out a tier 8 book with six demonstration pages (page 1 is the active one), the four ultimate glyph items (the book already carries 焚日, swap by hand),
	/// a mana pool, a target dummy, and fills a pool within 30 tiles. Hand-test path: docs/dev/m4/t2-b.md section 4.
	/// Set insight with the T0 action "洞见：设为…" to test the overflow tier (it reads the real <see cref="InsightApi"/>, T2-A's).
	/// </summary>
	public sealed class M4BDebug : ModSystem
	{
		public override void OnModLoad() => ArcaneDebugger.RegisterAction("字形全套（T2-B）", Kit);

		private static GlyphId[] Page(params GlyphId[] cells) => cells;

		private static void Kit(Player player)
		{
			var src = player.GetSource_Misc("M4BDebug");
			Main.hardMode = true;
			NPC.downedMechBoss1 = NPC.downedMechBoss2 = NPC.downedMechBoss3 = NPC.downedMechBossAny = NPC.downedPlantBoss = NPC.downedGolemBoss = true;
			NPC.downedAncientCultist = NPC.downedMoonlord = true;
			NPC.downedTowerSolar = NPC.downedTowerVortex = NPC.downedTowerNebula = NPC.downedTowerStardust = true;
			NPC.downedBoss1 = NPC.downedBoss2 = NPC.downedBoss3 = true;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);
			if (Main.netMode == NetmodeID.SinglePlayer) {
				ArcanePlayer ap = player.Arcane();
				foreach (GlyphDef def in GlyphTable.All)
					ap.Unlock(def.ResearchId);
				foreach (string note in M3GIds.Notes)
					ap.Unlock(note);
				foreach (string note in M4BIds.Notes)
					ap.Unlock(note);
			}

			GlyphId[][] pages = {
				Page(GlyphId.Rewind, GlyphId.Bolt, GlyphId.Ignite),                                  // 1: a bolt that comes again 3 s later from where it was cast (逆时)
				Page(GlyphId.VoidStep, GlyphId.Frost),                                               // 2: step to the end of the shot (虚步); a second step in 3 s costs 10% life
				Page(GlyphId.Eclipse, GlyphId.Blindcrowd),                                           // 3: a column of eclipse light, enemies in it confused (星蚀, 群盲)
				Page(GlyphId.Bolt, GlyphId.SoulEat, GlyphId.Blindcrowd),                             // 4: kill with it and collect the wisps (噬灵)
				Page(GlyphId.Strike, GlyphId.Thunder),                                               // 5: with the name seal: mana paid in life (名之缄)
				Page(GlyphId.Bolt, GlyphId.Ignite),                                                  // 6: with the pool seal beside a pool
			};
			GlyphId[][] seals = {
				new[] { GlyphId.Echo, GlyphId.Pact },                  // 1: echo and pact together (second seal slot at tier 8, body zone check)
				new[] { GlyphId.PoolSwallow, GlyphId.None },
				new[] { GlyphId.Sunfall, GlyphId.None },               // the one ultimate of the book: hold a full charge on page 3
				new[] { GlyphId.Overload, GlyphId.PoolSwallow },
				new[] { GlyphId.NameSeal, GlyphId.None },
				new[] { GlyphId.PoolSwallow, GlyphId.None },
			};
			var book = new Item(ModContent.ItemType<GlyphBook>());
			((GlyphBook)book.ModItem).DebugFill(8, pages, seals);
			player.QuickSpawnItem(src, book);
			foreach (GlyphId ult in new[] { GlyphId.Sunfall, GlyphId.Starshatter, GlyphId.NebulaFall, GlyphId.Starfall })
				player.QuickSpawnItem(src, UltimateItems.ItemTypeOf(ult));
			player.QuickSpawnItem(src, ModContent.ItemType<ManaPoolItem>());
			player.QuickSpawnItem(src, ItemID.TargetDummy);

			int filled = 0;
			foreach (ManaPoolTE pool in ManaPoolSystem.Pools) {
				if (player.DistanceSQ(pool.Center) < 16f * 30f * 16f * 30f) {
					pool.Stored = pool.Capacity;
					pool.Sync();
					filled++;
				}
			}
			ArcaneDebugger.Reply(player, $"字形全套（T2-B）：月总后进度，装订 8 阶字形书（6 页，第 3 页带焚日），四个终极字形物品，魔力池一座，木人桩；附近 {filled} 座池已灌满");
		}
	}
}
