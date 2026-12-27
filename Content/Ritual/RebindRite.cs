using System;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Glyphs;
using ArcaneResonance.Content.Research;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual
{
	/// <summary>
	/// 重装订 (M3 S3b, design 5.7): a craft rite that raises a glyph book's binding tier by exactly one, on the shared
	/// 七曜台 pedestal (<see cref="QiyaoAltarTile"/>). S3 registers only 装订2 (锡阶, the teaching tier, design 5.7.4);
	/// the other 7 rebinding tiers (and the 3 opening rites, S3b/S4+) share the same pedestal and are each "one more
	/// RiteRecipes.Register call" once their own aspect/material/site requirements are written (design 5.7.7).
	/// M3 R3: gated by <see cref="M3cResearchIds.NoteRebindTin"/> through <see cref="RiteRecipe.Research"/> (checked
	/// generically by RiteDiagram.CheckStart before ExtraBlock, design 5.7.4's "完成后...下一阶"); the world-stage
	/// check (<see cref="NPC.downedSlimeKing"/>) stays in ExtraBlock as a second, independent gate (the note itself
	/// is already only offered once the stage is met, ResearchData.cs's WorldGate, so this is belt and suspenders).
	/// </summary>
	public sealed class RebindRite : ModSystem
	{
		public override void OnModLoad() => RiteRecipes.Register(BuildTier2());

		private static RiteRecipe BuildTier2() => new() {
			Kind = RiteKind.Rebind2,
			RebindTier = 2,
			Key = "Rebind2",
			Research = new[] { M3cResearchIds.NoteRebindTin },
			Form = RiteForm.Qiyao,
			PedestalTile = ModContent.TileType<QiyaoAltarTile>,
			Part = RitePartKind.QiyaoAltar,
			PedestalItem = ModContent.ItemType<QiyaoAltarItem>,
			MinPerSide = 1,
			MinChalk = 8,
			NeedsCore = true,
			// 阵核须含"律"（design 5.7.2 装订2锡阶的星曜魔素）；阶 >= 2 由祭品和仪式本身的难度把关，这里不重复检查阶.
			CoreOk = core => core.Has(AspectRegistry.Order),
			WorkFilter = item => item.ModItem is GlyphBook book && book.Tier == 1,
			// 5.7.3: 开始条件不满足就不能开始，不做"残封书".
			ResidualAllowed = false,
			Output = RiteOutput.Craft,
			ReturnCore = true, // 5.7.2: 阵核不消耗，仪式结束退还
			Offerings = () => new (int, int)[] { (ItemID.TinBar, 12), (ItemID.Gel, 30), (ModContent.ItemType<FireOrderDraught>(), 1) },
			Time = () => Main.dayTime, // design 5.7.4: 木星是日间行星
			Site = te => te.Position.Y < Main.worldSurface, // 地表
			DurationTicks = 45 * 60,
			Aspect = AspectRegistry.Order,
			ExtraBlock = starter => NPC.downedSlimeKing ? RiteBlock.None : RiteBlock.StageLocked,
			Produce = (te, p, residual) => {
				if (te.Work.ModItem is GlyphBook book && book.TryRebind(2))
					return new[] { te.Work };
				return Array.Empty<Item>(); // should not happen: WorkFilter already required tier == 1
			},
		};
	}
}
