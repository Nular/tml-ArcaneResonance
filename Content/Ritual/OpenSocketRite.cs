using System;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Inlay;
using ArcaneResonance.Content.Mana;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual
{
	/// <summary>
	/// 开孔·壹/贰/叁 (M3 S5, design 4.7): three craft rites on the shared 七曜台, each opening one more socket (0 -> 1 -> 2 -> 3)
	/// on a magic weapon. <see cref="RiteRecipe.WorkFilter"/> tells them apart by the weapon's current socket count, the
	/// same way <see cref="RiteDiagram.PickRecipe"/> already tells 装订 tiers apart (design 5.6.6/5.7.3).
	/// 开孔·叁 is M4: registered (design 7 S5 asks for data only) but its stage gate (<see cref="NPC.downedAncientCultist"/>)
	/// is not reachable in M3, same shortcut as Rebind2 for the research-note pipeline (no note yet, gated by ExtraBlock).
	/// </summary>
	public sealed class OpenSocketRite : ModSystem
	{
		public override void OnModLoad()
		{
			RiteRecipes.Register(BuildOpen1());
			RiteRecipes.Register(BuildOpen2());
			RiteRecipes.Register(BuildOpen3());
		}

		/// <summary>Opens the socket just past the weapon's current count and hands the (cloned) weapon back for RiteCoreTE.Finish to drop.</summary>
		private static Item[] OpenNextSocket(RiteCoreTE te, Player p, bool residual)
		{
			if (!te.Work.IsAir && te.Work.TryGetGlobalItem(out InlayGlobalItem g)) {
				g.Inlay = g.Inlay.WithSocketOpened();
				return new[] { te.Work };
			}
			return Array.Empty<Item>(); // should not happen: WorkFilter already checked the socket count
		}

		private static bool WeaponWithSockets(Item item, int sockets) =>
			InlayGlobalItem.Inlayable(item) && InlayData.TryGetRaw(item, out InlayData d) && d.Sockets == sockets;

		private static RiteRecipe BuildOpen1() => new() {
			Kind = RiteKind.Open1,
			Key = "Open1",
			Research = new[] { B2ResearchIds.Inlay },
			Form = RiteForm.Qiyao,
			PedestalTile = ModContent.TileType<QiyaoAltarTile>,
			Part = RitePartKind.QiyaoAltar,
			PedestalItem = ModContent.ItemType<QiyaoAltarItem>,
			MinPerSide = 1,
			MinChalk = 6,
			NeedsCore = true,
			CoreOk = core => core.Tier >= 2, // design 4.7: 阶 >= 2，魔素不限
			WorkFilter = item => WeaponWithSockets(item, 0),
			ResidualAllowed = false,
			Output = RiteOutput.Craft,
			ReturnCore = true, // same reading as Rebind2 (design 5.6.7 "保留"): the core crystal goes back to the starter
			// shortcut: "任一魔法草药" simplified to one fixed herb (Offerings has no "any of" concept).
			Offerings = () => new (int, int)[] { (ItemID.IronBar, 5), (ItemID.Gel, 10), (ModContent.ItemType<EmberbloomHerb>(), 3) },
			Time = () => true, // design 4.7: 无
			Site = te => te.Position.Y >= Main.rockLayer, // 地下（洞穴层及以下）
			DurationTicks = 30 * 60,
			Aspect = AspectRegistry.Void,
			ExtraBlock = _ => SpellBalance.PreHardmodeTier ? RiteBlock.None : RiteBlock.StageLocked,
			Produce = OpenNextSocket,
		};

		private static RiteRecipe BuildOpen2() => new() {
			Kind = RiteKind.Open2,
			Key = "Open2",
			Research = new[] { B2ResearchIds.Inlay },
			Form = RiteForm.Qiyao,
			PedestalTile = ModContent.TileType<QiyaoAltarTile>,
			Part = RitePartKind.QiyaoAltar,
			PedestalItem = ModContent.ItemType<QiyaoAltarItem>,
			MinPerSide = 2,
			MinChalk = 10,
			NeedsCore = true,
			CoreOk = core => core.Tier >= 3 && core.Has(AspectRegistry.Void), // 阶 3，含"虚"
			WorkFilter = item => WeaponWithSockets(item, 1),
			ResidualAllowed = false,
			Output = RiteOutput.Craft,
			ReturnCore = true,
			// shortcut: "钴或钯锭" simplified to cobalt only (Offerings has no world-ore-alternation check).
			Offerings = () => new (int, int)[] { (ItemID.CobaltBar, 8), (ItemID.SoulofLight, 4), (ItemID.SoulofNight, 4) },
			Time = () => !Main.dayTime, // 夜晚
			Site = te => { // 地下，且本格灵气 >= 300
				if (te.Position.Y < Main.worldSurface)
					return false;
				Point cell = AuraGrid.CellOfTile(te.Position.X, te.Position.Y);
				return AuraSystem.GetAura(cell.X, cell.Y) >= 300;
			},
			DurationTicks = 60 * 60,
			Aspect = AspectRegistry.Void,
			ExtraBlock = _ => Main.hardMode ? RiteBlock.None : RiteBlock.StageLocked,
			Produce = OpenNextSocket,
		};

		/// <summary>
		/// M4 content (design 4.7 "开孔·叁"): registered per the task ("只登记数据，门槛未达不可用即可"), but
		/// downedAncientCultist does not happen in M3's content, so this recipe cannot actually run yet.
		/// CoreOk checks only "虚" (not the full "腐晶" composite, design's 生+虚): that composite is S4's aspect tree,
		/// out of scope here, and moot anyway since the stage gate already blocks this recipe in M3.
		/// </summary>
		private static RiteRecipe BuildOpen3() => new() {
			Kind = RiteKind.Open3,
			Key = "Open3",
			Research = new[] { B2ResearchIds.Inlay },
			Form = RiteForm.Qiyao,
			PedestalTile = ModContent.TileType<QiyaoAltarTile>,
			Part = RitePartKind.QiyaoAltar,
			PedestalItem = ModContent.ItemType<QiyaoAltarItem>,
			MinPerSide = 3,
			MinChalk = 14,
			NeedsCore = true,
			CoreOk = core => core.Tier >= 3 && core.Has(AspectRegistry.Void),
			WorkFilter = item => WeaponWithSockets(item, 2),
			ResidualAllowed = false,
			Output = RiteOutput.Craft,
			ReturnCore = true,
			Offerings = () => new (int, int)[] { (ItemID.FragmentStardust, 10), (ItemID.FragmentSolar, 5), (ItemID.FragmentVortex, 5), (ItemID.FragmentNebula, 5) },
			Time = () => true,
			Site = te => Craft.StarCore.StarCoreRite.InSpace(te.Position.Y), // 太空层: the same line as Player.ZoneSkyHeight (M4 T2-E; it was worldSurface / 5, a band much higher than the sky layer)
			DurationTicks = 90 * 60,
			Aspect = AspectRegistry.Void,
			ExtraBlock = _ => NPC.downedAncientCultist ? RiteBlock.None : RiteBlock.StageLocked,
			Produce = OpenNextSocket,
		};
	}
}
