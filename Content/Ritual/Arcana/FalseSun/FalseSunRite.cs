using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual.Counters;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.FalseSun
{
	/// <summary>Texts of this arcanum: Mods.ArcaneResonance.M3ArcanaFalseSun.* from Localization/*_Mods.ArcaneResonance.M3ArcanaFalseSun.hjson (F1Text style).</summary>
	public static class SunText
	{
		public static LocalizedText Get(string key, string fallback) =>
			ModContent.GetInstance<ArcaneResonance>().GetLocalization("M3ArcanaFalseSun." + key, () => fallback);
	}

	/// <summary>伪日轮 counter on the Mothron(s) the false sun shines on. Put on by the server (<see cref="SigilSystem.TryApplyArea"/>, K4); vanilla syncs NPC buffs.</summary>
	public sealed class FalseSunDebuff : ModBuff
	{
		public override string LocalizationCategory => "M3ArcanaFalseSun.Buffs";

		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = true;
			Main.buffNoSave[Type] = true;
		}
	}

	/// <summary>
	/// 伪日轮 (chosen-design 5.4, the solar eclipse; round3-plan 3.1 T5-a). Everything registers here:
	///   diagram part  镜座 (<see cref="MirrorPedestalTile"/>, mirror form, read only), 2 per side, 8 chalk;
	///   core          <see cref="CoreOk"/>: matches Mothron's signature in 2 aspects (火·律 by default), any tier;
	///   offerings     5 gold bars (platinum in a platinum world), 3 fireblossom, 1 Fire-Order Draught. 镜光帷幕 uses the same pedestal and the same draught; the
	///                 offerings (gold bars, fireblossom) and the time (day, where the veil is night) tell them apart, docs/dev/m3/t5-a.md section 5;
	///   time / site   day / the surface; 40 s build; a wrong time or site makes a 残印;
	///   output        <see cref="FalseSunSigil"/>;
	///   signature     Mothron 477 (the eclipse's representative): 火 fixed + 律 or 虚 (per world, random pool of 2), mirror form, 15 s;
	///   counter       K4: <see cref="SigilSystem.TryApplyArea"/> puts the counter on every Mothron within <see cref="FalseSunProj.LightRadius"/> of the false sun (and on
	///                 the ones that fly in while it lasts, a rescan every 10 ticks); CounterKit.SummonBlock(477, buff, 478, 0.5): half of the eggs Mothron lays are never born.
	///
	/// Basis (decompiled tML 1.4.4.9 Terraria.NPC, docs/dev/m3/t5-a.md section 1): Mothron 477 (aiStyle 88, not a boss) lays an egg in its ai[0] == 4.2 state with
	/// NewNPC(GetSpawnSourceForNPCFromNPCAI() = EntitySource_Parent(Mothron), ..., 478, whoAmI): CounterKitSummons sees that spawn. The egg (478, aiStyle 89)
	/// hatches by Transform(479) when ai[0] reaches 900 (expert 600); a Transform is not a spawn, so a hatching cannot be stopped from here, and nothing in this arcanum writes ai[].
	/// </summary>
	public sealed class FalseSunRite : ModSystem
	{
		public const string ArcanumId = "C.M3r.FalseSun";
		public const int CounterTicks = 15 * 60;
		public const int BuildTicks = 40 * 60;
		/// <summary>Share of Mothron's eggs that are stopped while the counter is on.</summary>
		public const float EggBlock = 0.5f;
		/// <summary>A cast sigil finds the sun it just made: the sun is at most this many ticks old when the server looks (a message takes a few).</summary>
		public const int FreshTicks = 180;

		/// <summary>Random part of the signature (chosen-design 4.6): the second aspect is 律 or 虚 in this world.</summary>
		private static readonly int[] Pool = { AspectRegistry.Order, AspectRegistry.Void };

		/// <summary>The gold bar of this world (gold or platinum). shortcut: a world has one of them, the other is not accepted as an offering; M5 can make Offerings take either.</summary>
		public static int Bar => WorldGen.SavedOreTiers.Gold == TileID.Platinum ? ItemID.PlatinumBar : ItemID.GoldBar;

		public override void OnModLoad()
		{
			ResearchIds.RegisterM2(ArcanumId);
			RiteRecipes.Register(new RiteRecipe {
				Kind = RiteKind.FalseSun,
				Key = "FalseSun",
				Research = new[] { ResearchIds.DiagramMirror, ArcanumId },
				Form = RiteForm.Mirror,
				PedestalTile = ModContent.TileType<MirrorPedestalTile>,
				Part = RitePartKind.MirrorPedestal,
				PedestalItem = ModContent.ItemType<MirrorPedestalItem>,
				MinPerSide = 2,
				MinChalk = 8,
				NeedsCore = true,
				CoreOk = CoreOk,
				ResidualAllowed = true,
				Output = RiteOutput.Sigil,
				Offerings = () => new (int, int)[] { (Bar, 5), (ItemID.Fireblossom, 3), (ModContent.ItemType<FireOrderDraught>(), 1) },
				Time = () => Main.dayTime,
				Site = te => te.Position.Y < Main.worldSurface,
				DurationTicks = BuildTicks,
				Aspect = AspectRegistry.Fire,
				Complete = Complete,
			});

			int buff = ModContent.BuffType<FalseSunDebuff>();
			Signatures.Register(NPCID.Mothron, new Signature(
				new[] { AspectRegistry.Fire, AspectRegistry.Order }, RiteForm.Mirror, buff, CounterTicks,
				Mod.GetLocalization("M3ArcanaFalseSun.Ritual.CounterLine", () => "Under the false sun the moth will not lay."), Pool));
			// 拦召唤: Mothron's egg (478) is made with NewNPC from Mothron's AI; half of them never appear.
			CounterKit.SummonBlock(NPCID.Mothron, buff, NPCID.MothronEgg, EggBlock);
			// K4: an eclipse has no boss, so the sigil is answered through the event cast.
			SigilSystem.RegisterEventCast(CastInEvent);

			// Discovery (chosen-design 5.4): scanning the Solar Tablet, or a Mothron, reads the fixed aspect (火).
			if (!ResearchData.BossClues.ContainsKey(NPCID.Mothron))
				ResearchData.AddBossClue(NPCID.Mothron, AspectRegistry.Fire);
			if (!ResearchData.ItemClues.ContainsKey(ItemID.SolarTablet))
				ResearchData.AddItemClue(ItemID.SolarTablet, NPCID.Mothron, -1);
			if (!ResearchData.Npcs.ContainsKey(NPCID.Mothron))
				ResearchData.AddNpcPoints(NPCID.Mothron, (AspectRegistry.Fire, 3), (AspectRegistry.Order, 1));
			ResearchData.RegisterUnlock(A1ResearchIds.NoteTrueName, ArcanumId);

			Mod.GetLocalization("Ritual.Recipes.FalseSun.Name", () => "False Sun");
			Mod.GetLocalization("Ritual.Recipes.FalseSun.Success", () => "The disc rises and holds. A False Sun sigil settles in your hands.");
			Mod.GetLocalization("Research.Names." + ArcanumId.Replace('.', '_'), () => "Arcanum: False Sun");
		}

		/// <summary>Matches Mothron's signature in 2 aspects.</summary>
		public static bool CoreOk(CrystalData core) =>
			!core.IsEmpty && Signatures.Get(NPCID.Mothron) is Signature sig && Signatures.Match(sig, new SigilData(core, RiteForm.Mirror, false)) >= 2;

		/// <summary>
		/// Server / single player, a sigil cast while an event runs and no boss counter landed (SigilSystem.ServerCast). The sun this caster just made is the centre of
		/// the counter; no sun of theirs that is still fresh, or no eclipse, means this cast is not ours (a 镜光帷幕 used in an eclipse is not answered here).
		/// </summary>
		private static bool CastInEvent(Player caster, SigilData sigil)
		{
			if (!Main.eclipse)
				return false;
			int type = ModContent.ProjectileType<FalseSunProj>();
			Projectile sun = null;
			foreach (Projectile p in Main.ActiveProjectiles) {
				if (p.type != type || p.owner != caster.whoAmI || FalseSunProj.Duration - p.timeLeft > FreshTicks)
					continue;
				if (sun == null || p.timeLeft > sun.timeLeft)
					sun = p;
			}
			return sun != null && SigilSystem.TryApplyArea(NPCID.Mothron, sun.Center, FalseSunProj.LightRadius, new int[] { NPCID.Mothron }, sigil, caster.whoAmI, CounterSource.Sigil);
		}

		private static void Complete(RiteCoreTE te, Player starter, bool residual)
		{
			if (starter != null && starter.active) {
				var item = new Item(ModContent.ItemType<FalseSunSigil>());
				((FalseSunSigil)item.ModItem).SetData(new SigilData(te.Core, RiteForm.Mirror, residual));
				starter.QuickSpawnItem(starter.GetSource_Misc("ArcaneRite"), item);
				te.Core = default;
			}
		}
	}
}
