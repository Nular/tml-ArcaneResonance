using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Content.Debug;
using ArcaneResonance.Content.Hammers;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>Debugger action "铭痕全套": a tier 6 hammer with Etch on the grip, a book whose pages stack and detonate, and target dummies.</summary>
	public sealed class EtchDebug : ModSystem
	{
		public override void OnModLoad() => ArcaneDebugger.RegisterAction("铭痕全套（叠痕与引爆）", Kit);

		private static GlyphId[] Page(params GlyphId[] cells) => cells;

		private static void Kit(Player player)
		{
			var src = player.GetSource_Misc("EtchDebug");
			if (Main.netMode == NetmodeID.SinglePlayer) {
				ArcanePlayer ap = player.Arcane();
				foreach (GlyphDef def in GlyphTable.All)
					ap.Unlock(def.ResearchId);
			}
			var item = new Item(ModContent.ItemType<VigilHammer>());
			var hammer = (VigilHammer)item.ModItem;
			hammer.Tier = 6;
			hammer.Marks = new Carving(GlyphId.Ignite, GlyphId.Push, GlyphId.Etch, GlyphId.None, GlyphId.Foot, GlyphId.None, GlyphId.None);
			player.QuickSpawnItem(src, item);

			GlyphId[][] pages = {
				Page(GlyphId.Bolt, GlyphId.Ignite, GlyphId.Etch, GlyphId.Strike, GlyphId.Detonate, GlyphId.Push), // stack, then one burst
				Page(GlyphId.Etch, GlyphId.Bolt, GlyphId.Freeze, GlyphId.Bolt, GlyphId.Corrode, GlyphId.Bolt, GlyphId.Thunder), // three voices from the page head
				Page(GlyphId.Strike, GlyphId.Detonate, GlyphId.Light, GlyphId.Area),                              // charged finisher
			};
			var book = new Item(ModContent.ItemType<GlyphBook>());
			((GlyphBook)book.ModItem).DebugFill(6, pages, System.Array.Empty<GlyphId[]>());
			player.QuickSpawnItem(src, book);
			player.QuickSpawnItem(src, ItemID.TargetDummy, 5);
			ArcaneDebugger.Reply(player, "铭痕全套：6 阶铭痕战锤、字形书（第 1 页叠痕接引爆，第 2 页叠三种音，第 3 页引爆）、5 个木人桩");
		}
	}
}
