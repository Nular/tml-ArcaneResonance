using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Research;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.TwinPrism
{
	/// <summary>Texts of this arcanum: Mods.ArcaneResonance.M3ArcanaTwinPrism.* from Localization/*_Mods.ArcaneResonance.M3ArcanaTwinPrism.hjson (F1Text style).</summary>
	public static class PrismText
	{
		public static LocalizedText Get(string key, string fallback) =>
			ModContent.GetInstance<ArcaneResonance>().GetLocalization("M3ArcanaTwinPrism." + key, () => fallback);
	}

	/// <summary>Retinazer's lasers turn back at the caster's guard or a prism while the counter is active.</summary>
	public sealed class PrismBeamDebuff : ModBuff
	{
		public override string LocalizationCategory => "M3ArcanaTwinPrism.Buffs";

		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = true;
			Main.buffNoSave[Type] = true;
		}
	}

	/// <summary>
	/// 双镜棱光 (chosen-design 5.3, the Twins; round3-plan 3.1 T5-a). Everything registers here:
	///   diagram part  镜座 (<see cref="MirrorPedestalTile"/>, the mirror form's pedestal, read only), 2 per side, 6 chalk: mirror form;
	///   core          <see cref="CoreOk"/>: a tier 3 crystal that matches the laser eye's signature in 2 aspects (火·律 by default, one crystal);
	///   offerings     5 soul of light, 5 crystal shard, 20 glass. 镜光帷幕 uses the same pedestal and also wants glass; the offerings tell them apart
	///                 (PickRecipe narrows by "carries every offering" first, docs/dev/m3/t5-a.md section 5);
	///   time / site   night / the surface; 45 s build; a wrong time or site makes a 残印;
	///   output        <see cref="TwinPrismSigil"/>;
	///   signature     Retinazer (125, the laser eye): 火 fixed + 律 or 风 (per world, random pool of 2), mirror form, 15 s. The fire eye (126) has none:
	///                 only the laser eye's shots are turned, and a sigil cast at the fire eye simply tries the next candidate (SigilSystem.CastOnNearest).
	///   counter       any matching mirror raises an arc facing Retinazer. Its shots (83, 100) striking that arc or one of the twin prisms turn back at half damage.
	///
	/// Basis (decompiled tML 1.4.4.9 Terraria.NPC and Projectile, docs/dev/m3/t5-a.md section 1): Retinazer 125 is aiStyle 30 and shoots EyeLaser 83 (phase 1) and
	/// DeathLaser 100 (phase 2, two places); Spazmatism 126 is aiStyle 31 and shoots CursedFlameHostile 96 and, in phase 2, EyeFire 101. Both are boss = true. The shots are
	/// made on the server with Projectile.NewProjectile(GetSpawnSource_ForProjectile() = GetSource_FromAI() = EntitySource_Parent(the eye), ...).
	/// </summary>
	public sealed class TwinPrismRite : ModSystem
	{
		public const string ArcanumId = "C.M3r.TwinPrism";
		public const int CounterTicks = 15 * 60;
		public const int BuildTicks = 45 * 60;

		/// <summary>Random part of the signature (chosen-design 4.6): the second aspect is 律 or 风 in this world.</summary>
		private static readonly int[] Pool = { AspectRegistry.Order, AspectRegistry.Air };

		public override void Load()
		{
			if (!Main.dedServ)
				FxSystem.DrawWorldBehindNPCs += RetinazerPrismFx.DrawGuards;
		}

		public override void Unload() => FxSystem.DrawWorldBehindNPCs -= RetinazerPrismFx.DrawGuards;

		public override void OnModLoad()
		{
			ResearchIds.RegisterM2(ArcanumId);
			RiteRecipes.Register(new RiteRecipe {
				Kind = RiteKind.TwinPrism,
				Key = "TwinPrism",
				Research = new[] { ResearchIds.DiagramMirror, ArcanumId },
				Form = RiteForm.Mirror,
				PedestalTile = ModContent.TileType<MirrorPedestalTile>,
				Part = RitePartKind.MirrorPedestal,
				PedestalItem = ModContent.ItemType<MirrorPedestalItem>,
				MinPerSide = 2,
				MinChalk = 6,
				NeedsCore = true,
				CoreOk = CoreOk,
				ResidualAllowed = true,
				Output = RiteOutput.Sigil,
				Offerings = () => new (int, int)[] { (ItemID.SoulofLight, 5), (ItemID.CrystalShard, 5), (ItemID.Glass, 20) },
				Time = () => !Main.dayTime,
				Site = te => te.Position.Y < Main.worldSurface,
				DurationTicks = BuildTicks,
				Aspect = AspectRegistry.Order,
				Complete = Complete,
			});

			int buff = ModContent.BuffType<PrismBeamDebuff>();
			Signatures.Register(NPCID.Retinazer, new Signature(
				new[] { AspectRegistry.Fire, AspectRegistry.Order }, RiteForm.Mirror, buff, CounterTicks,
				Mod.GetLocalization("M3ArcanaTwinPrism.Ritual.CounterLine", () => "The mirror turns Retinazer's lasers back!"), Pool));

			// Discovery (chosen-design 5.3): scanning the Mechanical Eye, or the laser eye itself, reads the fixed aspect (火). Each entry is only added when nobody did.
			if (!ResearchData.BossClues.ContainsKey(NPCID.Retinazer))
				ResearchData.AddBossClue(NPCID.Retinazer, AspectRegistry.Fire);
			if (!ResearchData.ItemClues.ContainsKey(ItemID.MechanicalEye))
				ResearchData.AddItemClue(ItemID.MechanicalEye, NPCID.Retinazer, -1);
			if (!ResearchData.Npcs.ContainsKey(NPCID.Retinazer))
				ResearchData.AddNpcPoints(NPCID.Retinazer, (AspectRegistry.Fire, 3), (AspectRegistry.Order, 1));
			if (!ResearchData.Npcs.ContainsKey(NPCID.Spazmatism))
				ResearchData.AddNpcPoints(NPCID.Spazmatism, (AspectRegistry.Fire, 3), (AspectRegistry.Chaos, 1));
			// The research hangs on A1's "True Name" note, which already opens the other mirror-form arcanum (真视之眼).
			ResearchData.RegisterUnlock(A1ResearchIds.NoteTrueName, ArcanumId);

			// Client handler of the one thing the server tells a sigil owner: "your prism turned a laser here" (round3-plan 0-7: the shared arcanum message).
			ArcanaNet.RegisterEvent(RiteKind.TwinPrism, PrismLaserGlobal.EventRefract, PrismLaserGlobal.ReceiveRefract);

			Mod.GetLocalization("Ritual.Recipes.TwinPrism.Name", () => "Twin Prism");
			Mod.GetLocalization("Ritual.Recipes.TwinPrism.Success", () => "The glass sings. A Twin Prism sigil settles in your hands.");
			Mod.GetLocalization("Research.Names." + ArcanumId.Replace('.', '_'), () => "Arcanum: Twin Prism");
		}

		/// <summary>A tier 3 crystal that matches the laser eye's signature in 2 aspects.</summary>
		public static bool CoreOk(CrystalData core) =>
			!core.IsEmpty && core.Tier >= 3
			&& Signatures.Get(NPCID.Retinazer) is Signature sig && Signatures.Match(sig, new SigilData(core, RiteForm.Mirror, false)) >= 2;

		private static void Complete(RiteCoreTE te, Player starter, bool residual)
		{
			if (starter != null && starter.active) {
				var item = new Item(ModContent.ItemType<TwinPrismSigil>());
				((TwinPrismSigil)item.ModItem).SetData(new SigilData(te.Core, RiteForm.Mirror, residual));
				starter.QuickSpawnItem(starter.GetSource_Misc("ArcaneRite"), item);
				te.Core = default;
			}
		}
	}
}
