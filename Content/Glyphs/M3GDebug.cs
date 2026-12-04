using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Debug;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>
	/// The group's debugger action "字形全套（T2-G）" (round3-plan 2.1, registered through <see cref="ArcaneDebugger.RegisterAction"/>).
	/// It runs on the server / single player, only with DebugTools on. It
	///   · sets the world to "Plantera down" (every T2-G stage is open) and, in single player, marks all glyphs and the three notes researched;
	///   · hands out a glyph book bound to tier 8 (精粹阶) with six demonstration pages and seals already in place (page 1 is the active one);
	///   · hands out one tier 3 crystal each of fire, frost, storm and spirit for the book core (转魔 needs a core), and a target dummy.
	/// Hand-test path: docs/dev/m3/t2-g.md section 3.
	/// </summary>
	public sealed class M3GDebug : ModSystem
	{
		public override void OnModLoad() => ArcaneDebugger.RegisterAction("字形全套（T2-G）", Kit);

		private static GlyphId[] Page(params GlyphId[] cells) => cells;

		private static void Kit(Player player)
		{
			var src = player.GetSource_Misc("M3GDebug");
			Main.hardMode = true;
			NPC.downedMechBoss1 = NPC.downedMechBoss2 = NPC.downedMechBoss3 = NPC.downedMechBossAny = NPC.downedPlantBoss = true;
			NPC.downedBoss1 = NPC.downedBoss2 = NPC.downedBoss3 = true;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);
			if (Main.netMode == NetmodeID.SinglePlayer) {
				ArcanePlayer ap = player.Arcane();
				foreach (GlyphDef def in GlyphTable.All)
					ap.Unlock(def.ResearchId);
				foreach (string note in M3GIds.Notes)
					ap.Unlock(note);
			}

			// The demonstration pages. Cells are in page order, head cells first (tier 8 has 2 head slots).
			GlyphId[][] pages = {
				Page(GlyphId.Ray, GlyphId.Ignite, GlyphId.Phase),                                                         // 1: a beam through the wall
				Page(GlyphId.Orbit, GlyphId.Frost, GlyphId.Mist),                                                         // 2: runes that chill and blind
				Page(GlyphId.Summon, GlyphId.Thunder, GlyphId.Area),                                                      // 3: a familiar that charges targets
				Page(GlyphId.Bolt, GlyphId.Decay, GlyphId.Phase, GlyphId.Bolt, GlyphId.Bind),                             // 4: phasing bolt, then a binding bolt
				Page(GlyphId.Bolt, GlyphId.Thorn, GlyphId.Haste, GlyphId.Strike, GlyphId.Thunder),                        // 5: thorn pin, then a charged strike
				Page(GlyphId.Bolt, GlyphId.Frost, GlyphId.Soak),                                                          // 6: frost on a soaked enemy freezes it
			};
			GlyphId[][] seals = {
				new[] { GlyphId.Echo, GlyphId.Pact },
				new[] { GlyphId.Overload, GlyphId.Convert },
				new[] { GlyphId.Echo, GlyphId.Overload },
				new[] { GlyphId.Convert, GlyphId.None },
				new[] { GlyphId.Echo, GlyphId.None },
				new[] { GlyphId.None, GlyphId.None },
			};
			var book = new Item(ModContent.ItemType<GlyphBook>());
			((GlyphBook)book.ModItem).DebugFill(8, pages, seals);
			player.QuickSpawnItem(src, book);

			foreach (string name in new[] { "Fire", "Frost", "Storm", "Spirit" }) {
				if (Common.Aspects.AspectRegistry.TryGet(name, out Common.Aspects.AspectDef def))
					player.QuickSpawnItem(src, ArcaneCrystal.Make(new CrystalData(def.Id, Common.Aspects.AspectRegistry.None, 100, 3)));
			}
			player.QuickSpawnItem(src, ItemID.TargetDummy);
			ArcaneDebugger.Reply(player, "字形全套：世纪之花后进度，精粹阶字形书（6 页带印位），火、霜、暴、灵晶体各一，木人桩");
		}
	}
}
