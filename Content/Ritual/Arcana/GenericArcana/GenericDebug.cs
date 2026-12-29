using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Debug;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.GenericArcana
{
	/// <summary>Use the actual recipe so the kit always reflects the currently selected world's metal.</summary>
	internal static class GenericDebug
	{
		internal static void Kit<T>(Player player, RiteKind kind, string label) where T : GenericSigilBase
		{
			var src = player.GetSource_Misc("ArcaneDebugger");
			var recipe = RiteRecipes.Get(kind);
			player.QuickSpawnItem(src, ModContent.ItemType<RiteCoreItem>());
			player.QuickSpawnItem(src, recipe.PedestalItem(), 2 * recipe.MinPerSide);
			player.QuickSpawnItem(src, ModContent.ItemType<ChalkItem>(), recipe.MinChalk);
			foreach (var (type, count) in recipe.Offerings())
				player.QuickSpawnItem(src, type, count);
			player.QuickSpawnItem(src, ArcaneCrystal.Make(new CrystalData(AspectRegistry.Water, AspectRegistry.Life, 80, 2)));
			player.QuickSpawnItem(src, GenericRite.Make<T>(default), GenericRite.BatchSize);
			if (Main.netMode == NetmodeID.SinglePlayer)
				foreach (string id in recipe.Research)
					player.Arcane().Unlock(id);
			string tail = Main.netMode == NetmodeID.Server ? "多人时请先学对应笔记。" : "";
			ArcaneDebugger.Reply(player, $"{label}：每边摆 {recipe.MinPerSide} 座基座，画 {recipe.MinChalk} 枚粉笔印。可以空着阵核槽，再试插入晶体给秘印上色。{tail}");
		}
	}
}
