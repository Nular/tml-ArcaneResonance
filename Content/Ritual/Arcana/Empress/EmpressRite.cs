using System;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Npcs;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Research.Dualism;
using ArcaneResonance.Content.Ritual.Arcana.CrystalFork;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.Empress
{
	/// <summary>Texts of this arcanum: Mods.ArcaneResonance.M4ArcanaEmpress.* from Localization/*_Mods.ArcaneResonance.M4ArcanaEmpress.hjson (F1Text style).</summary>
	public static class EmpressText
	{
		public static LocalizedText Get(string key, string fallback) =>
			ModContent.GetInstance<ArcaneResonance>().GetLocalization("M4ArcanaEmpress." + key, () => fallback);
	}

	/// <summary>暮帘 counter on the Empress of Light. Put on by the server (SigilSystem.TryApplyCounter); vanilla syncs NPC buffs. The effect is <see cref="RainbowSlowGlobal"/>.</summary>
	public sealed class DuskVeilDebuff : ModBuff
	{
		public override string LocalizationCategory => "M4ArcanaEmpress.Buffs";

		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = true;
			Main.buffNoSave[Type] = true;
		}
	}

	/// <summary>
	/// 暮帘 (chosen-design 5.3, m4-systems 10, plan 3.2; M4 T4-b), the Empress of Light's arcanum. Everything registers here (plan 2.1):
	///   diagram part  M1 stone pedestals (<see cref="StonePedestalTile"/>, the domain form's pedestal, read only), 2 per side, 6 chalk;
	///   core          <see cref="CoreOk"/>: matches the signature 律·火·风 in 2 aspects or more (光 = 火 + 律 plus 风 makes 3); anything else is a 残印;
	///   offerings     1 Prismatic Lacewing, 10 souls of light, 3 moonglow;
	///   time / site   the middle third of the night (<see cref="MidnightFrom"/> to <see cref="MidnightTo"/> on Main.time) / hallowed ground (CrystalForkRite.OnHallow); 60 s;
	///                 Plantera is down (the Empress only comes after it). A wrong time or site makes a 残印;
	///   output        <see cref="DuskVeilSigil"/>;
	///   signature     Empress of Light 636: 律·火·风 fixed, domain form, 15 s;
	///   counter       <see cref="RainbowSlowGlobal"/>: the rainbow shots that fly on their own velocity move at 80% (hostile 872 and 873 only), and NOT at all while she is enraged
	///                 (day: <see cref="NPC.ShouldEmpressBeEnraged"/>, or her own ai[3] says so). The counter is applied by the shared path either way (its line is neutral),
	///                 <see cref="EmpressNpcFx"/> then says whether it works.
	///
	/// Basis (decompiled tML 1.4.4.9, docs/dev/m4/t4-b.md section 1): she is NPC 636 (aiStyle in NPC.AI_120_HallowBoss); enraged means NPC.AI_120_HallowBoss_IsGenuinelyEnraged() (ai[3] is 2 or 3)
	/// or, live, NPC.ShouldEmpressBeEnraged() (Main.dayTime; it also puts every attack at 9999 damage); the rainbow shots are HallowBossRainbowStreak 873 (aiStyle 171) and
	/// HallowBossLastingRainbow 872 (aiStyle 173), both tileCollide off and moved by Projectile.velocity; the lances 919, the sun dance 923, the pellet storm 871 and the aurora 874
	/// are made with zero velocity and do not move that way.
	/// </summary>
	public sealed class EmpressRite : ModSystem
	{
		public const string ArcanumId = "C.M4r.TwilightVeil";
		public const int CounterTicks = 15 * 60;
		public const int BuildTicks = 60 * 60;
		/// <summary>The rainbow shots keep this share of their movement while the counter is on (plan 3.2: x0.8).</summary>
		public const float RainbowKeep = 0.8f;
		/// <summary>Night runs 0..32400 ticks on Main.time; midnight is 16200. The window is the middle third, 3 in-game hours.</summary>
		public const double MidnightFrom = 10800.0, MidnightTo = 21600.0;

		public static bool IsMidnight() => !Main.dayTime && Main.time >= MidnightFrom && Main.time <= MidnightTo;

		/// <summary>She is enraged: it is day, or she has been since the start (vanilla ai[3] 2 or 3). The counter does nothing then.</summary>
		public static bool Enraged(NPC empress) => NPC.ShouldEmpressBeEnraged() || empress.AI_120_HallowBoss_IsGenuinelyEnraged();

		public override void OnModLoad()
		{
			ResearchIds.RegisterM2(ArcanumId);
			RiteRecipes.Register(new RiteRecipe {
				Kind = RiteKind.TwilightVeil,
				Key = "TwilightVeil",
				Research = new[] { ResearchIds.DiagramDomain, ArcanumId },
				Form = RiteForm.Domain,
				PedestalTile = ModContent.TileType<StonePedestalTile>,
				Part = RitePartKind.StonePedestal,
				PedestalItem = ModContent.ItemType<StonePedestalItem>,
				MinPerSide = 2,
				MinChalk = 6,
				NeedsCore = true,
				CoreOk = CoreOk,
				ResidualAllowed = true,
				Output = RiteOutput.Sigil,
				Offerings = Offerings,
				Time = IsMidnight,
				Site = te => CrystalForkRite.OnHallow(te.Position.X, te.Position.Y),
				DurationTicks = BuildTicks,
				Aspect = AspectRegistry.Order,
				ExtraBlock = starter => NPC.downedPlantBoss ? RiteBlock.None : RiteBlock.StageLocked,
				Complete = Complete,
			});

			int buff = ModContent.BuffType<DuskVeilDebuff>();
			Signatures.Register(NPCID.HallowBoss, new Signature(
				new[] { AspectRegistry.Order, AspectRegistry.Fire, AspectRegistry.Air }, RiteForm.Domain, buff, CounterTicks,
				EmpressText.Get("Ritual.CounterLine", "The veil comes down.")));

			// Discovery (chosen-design 5.3): scanning the Prismatic Lacewing (item or critter) and the Empress reads her fixed aspect. Each entry is only added when nobody did.
			if (!ResearchData.BossClues.ContainsKey(NPCID.HallowBoss))
				ResearchData.AddBossClue(NPCID.HallowBoss, -1);
			if (!ResearchData.ItemClues.ContainsKey(ItemID.EmpressButterfly))
				ResearchData.AddItemClue(ItemID.EmpressButterfly, NPCID.HallowBoss, -1);
			if (!ResearchData.Npcs.ContainsKey(NPCID.HallowBoss))
				ResearchData.AddNpcPoints(NPCID.HallowBoss, (AspectRegistry.Order, 3), (AspectRegistry.Fire, 1));
			if (!ResearchData.Npcs.ContainsKey(NPCID.EmpressButterfly))
				ResearchData.AddNpcPoints(NPCID.EmpressButterfly, (AspectRegistry.Air, 2), (AspectRegistry.Fire, 1));

			ScholarRumors.Register("Mods.ArcaneResonance.M4ArcanaEmpress.Rumor.Night", () => NPC.downedPlantBoss && !NPC.downedEmpressOfLight, 2);

			Mod.GetLocalization("Ritual.Recipes.TwilightVeil.Name", () => "Twilight Veil");
			Mod.GetLocalization("Ritual.Recipes.TwilightVeil.Success", () => "Dusk settles over the circle. A twilight veil sigil drops into your hands.");
			Mod.GetLocalization("Research.Names." + ArcanumId.Replace('.', '_'), () => "Arcanum: Twilight Veil");
		}

		public override void SetStaticDefaults()
		{
			EmpressText.Get("Rumor.Night", "She cannot be touched by day. Wait for the middle of her own night; the account is only settled then.");
			EmpressText.Get("Notice.Works", "The rainbow slows.");
			EmpressText.Get("Notice.Sun", "Too much sun. The veil is useless.");
		}

		/// <summary>
		/// The unlock hangs on the Light Law note (anchors fire, order, air = this signature). It is registered by another group's OnModLoad, so this waits for PostSetupContent
		/// (adding an unlock to a note that is not registered yet throws, and the load order of ModSystems is not a promise).
		/// </summary>
		public override void PostSetupContent() => ResearchData.RegisterUnlock(DualismResearch.NoteLightLaw, ArcanumId);

		public static (int type, int stack)[] Offerings() => new (int, int)[] {
			(ItemID.EmpressButterfly, 1), (ItemID.SoulofLight, 10), (ItemID.Moonglow, 3),
		};

		/// <summary>Matches the Empress's signature in 2 aspects or more (a star core, or 光 + 风 as a composite and a base, gives 3).</summary>
		public static bool CoreOk(CrystalData core) =>
			!core.IsEmpty && Signatures.Get(NPCID.HallowBoss) is Signature sig && Signatures.Match(sig, new SigilData(core, RiteForm.Domain, false)) >= 2;

		private static void Complete(RiteCoreTE te, Player starter, bool residual)
		{
			if (starter != null && starter.active) {
				var item = new Item(ModContent.ItemType<DuskVeilSigil>());
				((DuskVeilSigil)item.ModItem).SetData(new SigilData(te.Core, RiteForm.Domain, residual));
				starter.QuickSpawnItem(starter.GetSource_Misc("ArcaneRite"), item);
				te.Core = default; // the core crystal goes into the sigil
			}
		}
	}
}
