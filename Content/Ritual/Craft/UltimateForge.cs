using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Content.Glyphs;
using ArcaneResonance.Content.Ritual.Craft.StarCore;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Craft
{
	/// <summary>
	/// 铸终 (C8, M4 T2-F, m4-systems 3.2): four crafting rites on the 七曜台 (RiteKind 98-101), one per pillar. Each makes the ultimate glyph item of T2-B
	/// (<see cref="UltimateItems.ItemTypeOf"/>, found by <see cref="GlyphId"/>):
	///   core       a tier 3 crystal with the pillar's aspect (solar 火, vortex 风, nebula 乱, stardust 律; a composite that has it as a part counts, a star core does not),
	///              given back when the rite ends; there is no work item;
	///   offerings  20 fragments of that pillar and 10 souls of light;
	///   site       space, and the work slot empty (so a diagram with a crystal in the slot, a fusing rite's, is never read as this); any time; 60 seconds;
	///              the diagram is a small one (2 七曜台 per side, 12 chalk marks);
	///   gate       that pillar has fallen (<c>NPC.downedTowerSolar</c> etc.). There is no note: the gate is the research (m4-systems 3.2, "不另设笔记").
	/// Which of the four a diagram makes is told by the offerings (RiteDiagram narrows by what the starter carries), then by the core.
	/// The rite has no work item (<see cref="RiteRecipe.WorkFilter"/> null), but a Craft rite clears the work slot after <see cref="RiteRecipe.Produce"/>, so Produce hands back
	/// whatever lay there. The server runs it (RiteCoreTE), clients only draw; the glyph is learnt by right-clicking the item (T2-B), per player.
	/// shortcut: the rite does not refuse when the player already knows the glyph (the item then dissolves into dust on right-click, T2-B); a refusal text would need
	/// the starter's research on the server. Upgrade when a player makes a second one by mistake in play.
	/// </summary>
	public sealed class UltimateForge : ModSystem
	{
		public const int Seconds = 60;
		public const int FragmentCount = 20;
		public const int SoulCount = 10;

		/// <summary>One pillar's row: the rite, the glyph, the aspect of the core, the fragment, the colour aspect of the circle, and the pillar's flag.</summary>
		private readonly record struct Row(RiteKind Kind, string Key, GlyphId Glyph, int Core, int Fragment, int Circle, System.Func<bool> Down);

		private static Row[] Rows => new[] {
			new Row(RiteKind.ForgeUltSolar, "ForgeUltSolar", GlyphId.Sunfall, AspectRegistry.Fire, ItemID.FragmentSolar, AspectRegistry.Fire, () => NPC.downedTowerSolar),
			new Row(RiteKind.ForgeUltVortex, "ForgeUltVortex", GlyphId.Starshatter, AspectRegistry.Air, ItemID.FragmentVortex, AspectRegistry.Air, () => NPC.downedTowerVortex),
			new Row(RiteKind.ForgeUltNebula, "ForgeUltNebula", GlyphId.NebulaFall, AspectRegistry.Chaos, ItemID.FragmentNebula, AspectRegistry.Chaos, () => NPC.downedTowerNebula),
			new Row(RiteKind.ForgeUltStardust, "ForgeUltStardust", GlyphId.Starfall, AspectRegistry.Order, ItemID.FragmentStardust, AspectRegistry.Order, () => NPC.downedTowerStardust),
		};

		/// <summary>The core a forging rite takes: a tier 3 crystal (or better) that has the aspect, as itself or as a part of a composite one; never a star core.</summary>
		public static bool CoreFits(in CrystalData core, int aspect) =>
			!core.IsEmpty && !core.IsStarCore && core.Tier >= CrystalData.MaxGrowTier && core.HasPart(aspect);

		public override void OnModLoad()
		{
			foreach (Row row in Rows)
				RiteRecipes.Register(Recipe(row));
		}

		private static RiteRecipe Recipe(Row row) => new() {
			Kind = row.Kind,
			Key = row.Key,
			Research = System.Array.Empty<string>(),
			Form = RiteForm.Qiyao,
			PedestalTile = ModContent.TileType<QiyaoAltarTile>,
			Part = RitePartKind.QiyaoAltar,
			PedestalItem = ModContent.ItemType<QiyaoAltarItem>,
			MinPerSide = 2,
			MinChalk = 12,
			NeedsCore = true,
			CoreOk = core => CoreFits(core, row.Core),
			ResidualAllowed = false,
			Output = RiteOutput.Craft,
			ReturnCore = true,
			Offerings = () => new (int, int)[] { (row.Fragment, FragmentCount), (ItemID.SoulofLight, SoulCount) },
			Time = () => true,
			// An empty work slot is part of the site on purpose: with a crystal in the slot the diagram is a fusing rite's, and the two never read as each other (matrix, T2-F).
			Site = te => te.Work.IsAir && StarCoreRite.InSpace(te.Position.Y),
			DurationTicks = Seconds * 60,
			Aspect = row.Circle,
			ExtraBlock = starter => row.Down() ? RiteBlock.None : RiteBlock.StageLocked,
			Produce = (te, p, residual) => {
				int type = UltimateItems.ItemTypeOf(row.Glyph);
				var made = new System.Collections.Generic.List<Item>();
				if (type <= 0)
					return System.Array.Empty<Item>();
				made.Add(new Item(type));
				if (!te.Work.IsAir)
					made.Add(te.Work); // nothing was asked of the work slot: whatever lay there goes back
				return made.ToArray();
			},
		};
	}
}
