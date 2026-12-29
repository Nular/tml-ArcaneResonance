using System;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Glyphs;
using ArcaneResonance.Content.Research;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual
{
	/// <summary>
	/// M3 S3c (design 5.7.2, 5.7.4): the 5 rebinding tiers S3 left as "one more Register call" (铁/铜/汞/银/金).
	/// Shares <see cref="QiyaoAltarTile"/> and the <see cref="RiteOutput.Craft"/> plumbing with
	/// <see cref="RebindRite"/>; only the aspect, offerings, time/site and stage gate differ per tier.
	/// 金阶 (7) is registered like the rest, but its own gate (design 5.7.4: 教徒已击败且日耀柱已击破) is an M4
	/// condition, so it stayed unreachable in M3 play without any extra code (design's "按门槛不可用").
	/// M3 R3 (design 5.7.4 步骤 2-3): 铁/铜/汞/银 (3-6) now also need their M3cResearchIds note through
	/// <see cref="RiteRecipe.Research"/>, same mechanism as everywhere else in the ritual system (RiteDiagram's
	/// generic check, not special-cased here).
	/// M4 T2-F: 金 (7) gets its note 「金阶之礼」 too, and 精粹阶 (8) is registered here as RiteKind.Rebind8 (95):
	/// core = an 以太 crystal (tier 3), offerings 铅/锡/铁/铜/银/金锭 ×1 each + 魔化汞液 ×1 + 夜明锭 ×20, any time, in space,
	/// 120 s, 4 七曜台 per side and 20 chalk marks, gate NPC.downedMoonlord (BindingStage), note 「精粹阶之礼」.
	/// The kind of a tier is NOT computed for the 8th: 68 + 8 - 3 = 73 is RiteKind.Fuse, so Build takes the kind
	/// as an optional argument and tier 8 passes it explicitly (plan review M6; RiteRecipes.Register throws on a repeated kind).
	/// </summary>
	public sealed class RebindRiteTiers : ModSystem
	{
		// Evaluate these when the rite is inspected. A character can visit a different ore world without reloading the mod.
		internal static int CommonBar => WorldGen.SavedOreTiers.Copper == TileID.Tin ? ItemID.TinBar : ItemID.CopperBar;
		internal static int IronBar => WorldGen.SavedOreTiers.Iron == TileID.Lead ? ItemID.LeadBar : ItemID.IronBar;
		internal static int SilverBar => WorldGen.SavedOreTiers.Silver == TileID.Tungsten ? ItemID.TungstenBar : ItemID.SilverBar;
		internal static int GoldBar => WorldGen.SavedOreTiers.Gold == TileID.Platinum ? ItemID.PlatinumBar : ItemID.GoldBar;

		public override void OnModLoad()
		{
			// design 5.7.4 的祭品表；design 5.7.2 的星曜魔素；design 5.7.4 的天时/地利；design 5.7.3 的时长.
			RiteRecipes.Register(Build(3, "Magma",
				() => new (int, int)[] { (IronBar, 15), (ItemID.Bone, 40), (ModContent.ItemType<SoulSealUndead>(), 1) },
				time: () => !Main.dayTime, site: Underground, ticks: 60, note: M3cResearchIds.NoteRebindIron));
			RiteRecipes.Register(Build(4, "Growth",
				() => new (int, int)[] { (CommonBar, 20), (ItemID.SoulofLight, 5), (ItemID.SoulofNight, 5), (BiomeHerbs.Get("Smokedew").Herb.Type, 2) },
				time: DawnOrDusk, site: te => te.Position.Y < Main.worldSurface, ticks: 75, note: M3cResearchIds.NoteRebindCopper));
			RiteRecipes.Register(Build(5, "Mist",
				() => new (int, int)[] { (ModContent.ItemType<EnchantedMercury>(), 3), (ItemID.SoulofMight, 5), (ItemID.SoulofSight, 5), (ItemID.SoulofFright, 5) },
				time: () => true, site: NearWater, ticks: 90, note: M3cResearchIds.NoteRebindMercury));
			RiteRecipes.Register(Build(6, "Frost",
				() => new (int, int)[] { (SilverBar, 25), (ItemID.ChlorophyteBar, 15), (ItemID.Glass, 20) },
				time: NightFullMoon, site: te => te.Position.Y < Main.worldSurface, ticks: 105, note: M3cResearchIds.NoteRebindSilver));
			RiteRecipes.Register(Build(7, "Light",
				() => new (int, int)[] { (GoldBar, 30), (ItemID.FragmentSolar, 12), (ItemID.HallowedBar, 10) },
				// design 5.7.4 金阶: 正午 (noon, read as a ~50s window around Main.time 27000 on a 54000-tick day).
				time: () => Main.dayTime && Main.time > 24300 && Main.time < 27300,
				site: te => te.Position.Y < Main.worldSurface, ticks: 120, note: M3cResearchIds.NoteRebindGold));
			// M4 T2-F (design 5.7.4 精粹阶): 七金属各一份＝"合七为一"; 汞 is the 魔化汞液, the other six are the vanilla bars of the cauldron's ladder.
			RiteRecipes.Register(Build(8, "Aether",
				() => new (int, int)[] {
					(ItemID.LeadBar, 1), (ItemID.TinBar, 1), (ItemID.IronBar, 1), (ItemID.CopperBar, 1), (ItemID.SilverBar, 1), (ItemID.GoldBar, 1),
					(ModContent.ItemType<EnchantedMercury>(), 1), (ItemID.LunarBar, 20),
				},
				time: () => true, site: te => Craft.StarCore.StarCoreRite.InSpace(te.Position.Y), ticks: 120, note: M3cResearchIds.NoteRebindQuint,
				kind: RiteKind.Rebind8));
		}

		internal static int FirstTap(GlyphBook book, int tier)
		{
			int slot = book.ActiveSlot;
			var parsed = GlyphPage.Parse(book.PageOf(slot), SpellBalance.PageHeadSlotsFor(tier)).WithConvert(book.ConvertGlyphOf(slot));
			return SpellCaster.ManaCost(GlyphPage.PlanRelease(parsed, tier, 0), tier, 1, book.Core);
		}

		private static bool Underground(RiteCoreTE te) => te.Position.Y >= Main.worldSurface;

		private static bool NearWater(RiteCoreTE te)
		{
			// design 5.7.4 汞阶: "4 格内有水（至少 20 格液体）".
			int liquid = 0;
			for (int x = te.Position.X - 4; x <= te.Position.X + 4; x++)
				for (int y = te.Position.Y - 4; y <= te.Position.Y + 4; y++)
					if (WorldGen.InWorld(x, y) && Main.tile[x, y].LiquidType == LiquidID.Water)
						liquid += Main.tile[x, y].LiquidAmount;
			return liquid >= 20 * 255; // LiquidAmount is 0-255 per tile; "20 格" read as 20 full tiles
		}

		private static bool DawnOrDusk() => Main.dayTime && (Main.time < 7200 || Main.time >= Main.dayLength - 7200);

		private static bool NightFullMoon() => !Main.dayTime && Main.moonPhase == 0;

		/// <summary>
		/// One tier's recipe. <paramref name="aspectName"/> is the星曜魔素 the core must <see cref="CrystalData.Satisfies"/>
		/// at tier >= 3 (design 5.7.3).
		/// </summary>
		private static RiteRecipe Build(int newTier, string aspectName, Func<(int type, int stack)[]> offerings,
			Func<bool> time, Func<RiteCoreTE, bool> site, int ticks, string note, RiteKind? kind = null)
		{
			if (!AspectRegistry.TryGet(aspectName, out AspectDef aspect))
				throw new InvalidOperationException($"RebindRiteTiers: unknown aspect '{aspectName}'.");
			// Rebind3=68 .. Rebind7=72 (S5's Open1-3 took 65-67 first). The formula ends at tier 7: tier 8 would be 73 = Fuse, so it passes its kind (M4 T2-F).
			if (kind == null && newTier > 7)
				throw new InvalidOperationException($"RebindRiteTiers: tier {newTier} must pass its RiteKind (the number formula ends at tier 7).");
			RiteKind riteKind = kind ?? (RiteKind)(68 + newTier - 3);
			int fromTier = newTier - 1;
			return new RiteRecipe {
				Kind = riteKind,
				RebindTier = newTier,
				Key = "Rebind" + newTier,
				Research = note == null ? Array.Empty<string>() : new[] { note },
				Form = RiteForm.Qiyao,
				PedestalTile = ModContent.TileType<QiyaoAltarTile>,
				Part = RitePartKind.QiyaoAltar,
				PedestalItem = ModContent.ItemType<QiyaoAltarItem>,
				// design 5.7.3: 每侧七曜台数量随装订阶变多 (2-8 档: 1/1/2/2/3/3/4), 粉笔 8/10/12/14/16/18/20.
				// 3-7 档 = 1/2/2/3/3 (the default arms); the 8th is listed on its own (plan review M6): 4 per side, 20 chalk.
				MinPerSide = newTier switch { 3 => 1, 4 or 5 => 2, 8 => 4, _ => 3 },
				MinChalk = newTier switch { 3 => 10, 4 => 12, 5 => 14, 6 => 16, 8 => 20, _ => 18 },
				NeedsCore = true,
				CoreOk = core => core.Tier >= 3 && core.Satisfies(aspect.Id),
				WorkFilter = item => item.ModItem is GlyphBook book && book.Tier == fromTier,
				ResidualAllowed = false, // 5.7.3: 开始条件不满足就不能开始，不做"残封书"
				Output = RiteOutput.Craft,
				ReturnCore = true,
				Offerings = offerings,
				Time = time,
				Site = site,
				DurationTicks = ticks * 60,
				Aspect = aspect.Id,
				ExtraBlock = starter => BindingStage.Gate[fromTier - 1]() ? RiteBlock.None : RiteBlock.StageLocked,
				Produce = (te, p, residual) => {
					if (te.Work.ModItem is GlyphBook book && book.TryRebind(newTier))
						return new[] { te.Work };
					return Array.Empty<Item>(); // should not happen: WorkFilter already required tier == fromTier
				},
			};
		}
	}
}
