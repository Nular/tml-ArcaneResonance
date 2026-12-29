using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual.Arcana.VeinChain;
using ArcaneResonance.Content.Ritual.Counters;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.RustRain
{
	/// <summary>Texts of this arcanum: Mods.ArcaneResonance.M3ArcanaRustRain.* from Localization/*_Mods.ArcaneResonance.M3ArcanaRustRain.hjson (F1Text style).</summary>
	public static class RustText
	{
		public static LocalizedText Get(string key, string fallback) =>
			ModContent.GetInstance<ArcaneResonance>().GetLocalization("M3ArcanaRustRain." + key, () => fallback);
	}

	/// <summary>锈蚀雨 counter on the Destroyer. Put on by the server (SigilSystem.TryApplyCounter) and spread to every segment by K1; vanilla syncs NPC buffs.</summary>
	public sealed class RustRainDebuff : ModBuff
	{
		public override string LocalizationCategory => "M3ArcanaRustRain.Buffs";

		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = true;
			Main.buffNoSave[Type] = true;
			BuffID.Sets.IsATagBuff[Type] = true; // This target rejects ordinary debuffs, including counter indicators.
		}
	}

	/// <summary>
	/// 锈蚀雨 (chosen-design 5.3, the Destroyer; round3-plan 3.1 T4-a). Everything registers here:
	///   diagram part  M1 重岩基座 (<see cref="RitePartKind.StonePedestal"/>, read only), 2 per side, 6 chalk marks (round = domain);
	///   core          <see cref="CoreOk"/>: matches the Destroyer's signature in 2 aspects (土·水 by default, the M1 water-edge-stone crystal);
	///   offerings     20 bars of the world's iron (iron or lead, see <see cref="Bar"/>), one 锈药 (T2-D's RustTonic), 5 soul of might;
	///   time / site   a rainy night / underground (below the surface layer); 45 s build; a wrong time or site makes a 残印;
	///   output        <see cref="RustRainSigil"/>;
	///   signature     the Destroyer head (134): 土 fixed + 水 or 火 (per world, random pool of 2), domain form, 20 s.
	///   counter       K1 (<see cref="CounterLinks"/>, RealLife) carries the counter to every segment:
	///                 segments take 15 less armour (CounterKit.Mark, defense loss only) and the segment that spawns probes
	///                 loses half of its probes (CounterKit.SummonBlock 135 -> 139, 0.5).
	///
	/// Basis (decompiled tML 1.4.4.9 Terraria.NPC, docs/dev/m3/t4-a.md section 1):
	///   TheDestroyer 134 (head, boss, defense 0), 135 (body, defense 30), 136 (tail), all aiStyle 37 (AI_037_Destroyer). The head spawns
	///   the segments with NewNPC(GetSpawnSourceForNPCFromNPCAI(), ...) and sets ai[3] = realLife = head, so every segment has realLife == head.
	///   Probe 139 is made in NPC.HitEffect: only a body segment (type 135) with life > 0, on the server, when ai[2] == 0 and
	///   Main.rand.Next(25) == 0 (50 while the Mechdusa is up); it sets ai[2] = 1 first, then NewNPC(GetSpawnSource_NPCHurt(), ..., 139),
	///   and GetSpawnSource_NPCHurt() is new EntitySource_Parent(this): the source is the segment that was hit, not the head.
	///   So the rule is SummonBlock on 135, and the buff has to be on that segment (K1 spreads it).
	/// </summary>
	public sealed class RustRainRite : ModSystem
	{
		public const string ArcanumId = "C.M3r.RustRain";
		public const int CounterTicks = 20 * 60;
		public const int BuildTicks = 45 * 60;
		/// <summary>Armour taken off every segment (CounterKit's cap is 15).</summary>
		public const int ArmorLoss = 15;
		/// <summary>Share of probes that are dropped. Each blocked probe also keeps its segment from ever making another (ai[2] is 1 already).</summary>
		public const float ProbeDrop = 0.5f;

		/// <summary>Random part of the signature (chosen-design 4.6): the second aspect is 水 or 火 in this world.</summary>
		private static readonly int[] Pool = { AspectRegistry.Water, AspectRegistry.Fire };

		public static readonly int[] Segments = { NPCID.TheDestroyer, NPCID.TheDestroyerBody, NPCID.TheDestroyerTail };

		public override void OnModLoad()
		{
			ResearchIds.RegisterM2(ArcanumId);
			RiteRecipes.Register(new RiteRecipe {
				Kind = RiteKind.RustRain,
				Key = "RustRain",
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
				Offerings = () => new (int, int)[] { (Bar, 20), (ModContent.ItemType<Potions2.RustTonic>(), 1), (ItemID.SoulofMight, 5) },
				Time = () => Main.raining && !Main.dayTime,
				Site = te => te.Position.Y > (int)Main.worldSurface,
				DurationTicks = BuildTicks,
				Aspect = AspectRegistry.Water,
				Complete = Complete,
			});

			int buff = ModContent.BuffType<RustRainDebuff>();
			Signatures.Register(NPCID.TheDestroyer, new Signature(
				new[] { AspectRegistry.Earth, AspectRegistry.Water }, RiteForm.Domain, buff, CounterTicks,
				Mod.GetLocalization("M3ArcanaRustRain.Ritual.CounterLine", () => "Water and earth work into the iron - the serpent rusts!"), Pool));

			// K1: the counter lands on the head and reaches the body and the tail (vanilla gives every segment realLife = the head).
			CounterLinks.Register(NPCID.TheDestroyer, new int[] { NPCID.TheDestroyerBody, NPCID.TheDestroyerTail }, CounterLinks.RealLife);
			foreach (int type in Segments)
				CounterKit.Mark(type, buff, 0f, ArmorLoss);
			// The probe's source is the body segment that was hit, so the rule names 135 (not the head).
			CounterKit.SummonBlock(NPCID.TheDestroyerBody, buff, NPCID.Probe, ProbeDrop);

			// Discovery (chosen-design 5.3): scanning the mechanical worm, or its summon item, reads the fixed aspect (土).
			if (!ResearchData.BossClues.ContainsKey(NPCID.TheDestroyer))
				ResearchData.AddBossClue(NPCID.TheDestroyer, AspectRegistry.Earth);
			if (!ResearchData.ItemClues.ContainsKey(ItemID.MechanicalWorm))
				ResearchData.AddItemClue(ItemID.MechanicalWorm, NPCID.TheDestroyer, -1);
			if (!ResearchData.Npcs.ContainsKey(NPCID.TheDestroyer))
				ResearchData.AddNpcPoints(NPCID.TheDestroyer, (AspectRegistry.Earth, 3), (AspectRegistry.Order, 1));
			// The research: hangs on A1's brewing note ("嬗变" in the design; iron under water and earth rusts).
			ResearchData.RegisterUnlock(A1ResearchIds.NoteBrewing, ArcanumId);

			Mod.GetLocalization("Ritual.Recipes.RustRain.Name", () => "Rust Rain");
			Mod.GetLocalization("Ritual.Recipes.RustRain.Success", () => "The rain turns red. A sigil of rust settles in your hands.");
			Mod.GetLocalization("Research.Names." + ArcanumId.Replace('.', '_'), () => "Arcanum: Rust Rain");
		}

		/// <summary>The iron bar of this world (iron or lead). shortcut: a world has one of them, the other is not accepted as an offering; M5 can make Offerings take either.</summary>
		public static int Bar => WorldGen.SavedOreTiers.Iron == TileID.Lead ? ItemID.LeadBar : ItemID.IronBar;

		public static bool CoreOk(CrystalData core) =>
			Signatures.Get(NPCID.TheDestroyer) is Signature sig && Signatures.Match(sig, new SigilData(core, RiteForm.Domain, false)) >= 2;

		private static void Complete(RiteCoreTE te, Player starter, bool residual)
		{
			if (starter != null && starter.active) {
				var item = new Item(ModContent.ItemType<RustRainSigil>());
				((RustRainSigil)item.ModItem).SetData(new SigilData(te.Core, RiteForm.Domain, residual));
				starter.QuickSpawnItem(starter.GetSource_Misc("ArcaneRite"), item);
				te.Core = default;
			}
		}
	}

	/// <summary>
	/// 锈蚀雨 sigil. Base effect = a 20 s rust rain at the caster's feet (<see cref="RustRainFieldProj"/>): metal and machine enemies inside lose 15 armour.
	/// Use rules, codex record and save live in <see cref="SigilItemBase"/>.
	/// </summary>
	public sealed class RustRainSigil : SigilItemBase
	{
		/// <summary>What the debugger hands out and a perfect rite makes in this world: a core matching the Destroyer's signature, domain form.</summary>
		public static SigilData Perfect =>
			new(ArcanaAspects.PerfectCore(NPCID.TheDestroyer, AspectRegistry.Earth, AspectRegistry.Water), RiteForm.Domain, false);

		public override string LocalizationCategory => "M3ArcanaRustRain.Items";

		protected override string ArcanumId => RustRainRite.ArcanumId;

		public override void SetStaticDefaults()
		{
			RustText.Get("Items.RustRainSigil.CoreLine", "Core: {0}");
			RustText.Get("Items.RustRainSigil.ResidualLine", "Residual sigil: no counter effect");
		}

		public override void SetDefaults()
		{
			base.SetDefaults();
			Item.damage = 0; // the field does no damage: it takes armour away
			Item.knockBack = 0f;
			Item.shoot = ModContent.ProjectileType<RustRainFieldProj>();
			Item.UseSound = SoundID.Item29;
		}

		protected override void SpawnBase(Player player, EntitySource_ItemUse_WithAmmo source, int type, int damage, float knockback) =>
			Projectile.NewProjectile(source, player.Bottom - new Vector2(0f, 4f), Vector2.Zero, type, 0, 0f, player.whoAmI);

		public override void ModifyTooltips(List<TooltipLine> tooltips)
		{
			if (Data.Core.IsEmpty)
				return;
			tooltips.Add(new TooltipLine(Mod, "SigilCore", RustText.Get("Items.RustRainSigil.CoreLine", "Core: {0}").Format(Data.Core.AspectText)) { OverrideColor = Data.Core.Color });
			if (Data.Residual)
				tooltips.Add(new TooltipLine(Mod, "SigilResidual", RustText.Get("Items.RustRainSigil.ResidualLine", "Residual sigil: no counter effect").Value) { OverrideColor = Color.Gray });
		}
	}
}
