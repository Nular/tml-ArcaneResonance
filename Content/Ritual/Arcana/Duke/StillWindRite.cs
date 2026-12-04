using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Npcs;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual.Arcana.VeinChain;
using ArcaneResonance.Content.Ritual.Counters;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.Duke
{
	/// <summary>Texts of this arcanum: Mods.ArcaneResonance.M4ArcanaDuke.* from Localization/*_Mods.ArcaneResonance.M4ArcanaDuke.hjson (F1Text style).</summary>
	public static class DukeText
	{
		public static LocalizedText Get(string key, string fallback) =>
			ModContent.GetInstance<ArcaneResonance>().GetLocalization("M4ArcanaDuke." + key, () => fallback);
	}

	/// <summary>静风咒 counter on Duke Fishron. Put on by the server (SigilSystem.TryApplyCounter); vanilla syncs NPC buffs.</summary>
	public sealed class StillWindDebuff : ModBuff
	{
		public override string LocalizationCategory => "M4ArcanaDuke.Buffs";

		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = true;
			Main.buffNoSave[Type] = true;
		}
	}

	/// <summary>
	/// 静风咒 (chosen-design 5.3, Duke Fishron; M4 plan 3.2, T4-a). Everything registers here:
	///   diagram part  M1 重岩基座 (read only), 2 per side, 6 chalk marks (round = domain form);
	///   core          <see cref="CoreOk"/>: matches the Duke's signature (水·风) in 2 aspects;
	///   offerings     1 truffle worm, 2 water buckets, 5 soul of flight (a "sea water potion" does not exist in this mod; plan 3.2 names the buckets as the stand-in);
	///   time / site   the wind must be still (<see cref="Calm"/>), and it is a start condition, not only a time: a core in the core slot and wind above the
	///                 limit gives a refusal text instead of a 残印 (<see cref="RiteRecipe.Refusal"/>) / the core stands in the ocean (<c>WorldGen.oceanDepths</c>); 60 s;
	///   output        <see cref="StillWindSigil"/>;
	///   signature     Duke Fishron (370): 水·风 fixed, domain form, 20 s;
	///   counter       K3 <see cref="CounterKit.ProjectileTweak"/>: a sharknado bolt (385) that the Duke fires lives half as long, and the sharknado
	///                 (384, and 386 of the homing bolt) that such a bolt makes lives half as long (<see cref="StillWindShot"/>).
	///
	/// Basis (decompiled tML 1.4.4.9, docs/dev/m4/t4-a.md section 1):
	///   Duke Fishron 370 (AI_069_DukeFishron) fires the sharknado bolt 385 (ProjectileID.SharknadoBolt, damage 0) with NewProjectile(GetSpawnSource_ForProjectile(), ...):
	///   two bolts at (±2, 8) when ai[0] == 3, one homing bolt (ai[0] = 1, ai[1] = target + 1) when ai[0] == 8. The bolt's timeLeft is 300. When a bolt dies
	///   (in water, in reach of its target, or when its time is out) Projectile.Kill makes the sharknado 384 (damage 25 / 40, timeLeft 540) from a plain bolt, or the 386
	///   (damage 50 / 80) from a homing one, with GetProjectileSource_FromThis() = EntitySource_Parent(the bolt); each of those stacks further pieces the same way.
	///   The Sharkrons (372 / 373) are NPCs made by the sharknado, not the Duke's own. Projectile.Kill sends the kill to every client (message 29), so a
	///   timeLeft that only the server shortened ends the clients' copies too.
	/// </summary>
	public sealed class StillWindRite : ModSystem
	{
		public const string ArcanumId = "C.M4r.StillWind";
		public const int CounterTicks = 20 * 60;
		public const int BuildTicks = 60 * 60;
		/// <summary>|windSpeedTarget| below this is "no wind" (vanilla rolls reach 0.85; the called-wind rite uses 0.8 and the calming rite 0).</summary>
		public const float CalmBelow = 0.1f;
		/// <summary>The sigil's own spell: how long the still air stands, how far it reaches, and how much slower a shot fired inside it leaves.</summary>
		public const int EffectTicks = 20 * 60;
		public const int FieldRadiusTiles = 20;
		public const float ShotSlow = 0.9f;
		/// <summary>The big sharknado of a homing bolt (decompiled Projectile.Kill; not named in ProjectileID).</summary>
		public const int BigSharknado = 386;

		public static int Buff => ModContent.BuffType<StillWindDebuff>();

		public override void OnModLoad()
		{
			ResearchIds.RegisterM2(ArcanumId);
			RiteRecipes.Register(new RiteRecipe {
				Kind = RiteKind.StillWind,
				Key = "StillWind",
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
				Time = Calm,
				Site = te => WorldGen.oceanDepths(te.Position.X, te.Position.Y),
				DurationTicks = BuildTicks,
				Aspect = AspectRegistry.Water,
				// Same pedestal and same signature as the sea veil (a pirate ward): the wind is what parts them (matrix: no wind -> this rite; rain -> the sea veil). When neither
				// time holds and both sites do, the registration order of two ModSystems would decide, so this one is the preferred (RiteRecipe.Preferred).
				Preferred = true,
				Refusal = te => Calm() ? null : DukeText.Get("Refusal.Wind",
					"The still-wind curse is only cast when the air is still. The wind blows now; calm it first.").Value,
				Complete = Complete,
			});

			int buff = Buff;
			Signatures.Register(NPCID.DukeFishron, new Signature(
				new[] { AspectRegistry.Water, AspectRegistry.Air }, RiteForm.Domain, buff, CounterTicks,
				DukeText.Get("Ritual.CounterLine", "The air goes still - the tornado cannot find its feet.")));

			// K3: the Duke's own bolts. The shortening runs in OnSpawn on the server / single player, before the spawn is sent.
			CounterKit.ProjectileTweak(NPCID.DukeFishron, buff, ProjectileID.SharknadoBolt, 0f, StillWindShot.ShortenBolt);

			// Discovery (chosen-design 5.3): scanning the Duke, or a truffle worm, reads the fixed aspect (水); a sharkron is a piece of the tornado (风).
			if (!ResearchData.BossClues.ContainsKey(NPCID.DukeFishron))
				ResearchData.AddBossClue(NPCID.DukeFishron, AspectRegistry.Water);
			if (!ResearchData.ItemClues.ContainsKey(ItemID.TruffleWorm))
				ResearchData.AddItemClue(ItemID.TruffleWorm, NPCID.DukeFishron, -1);
			if (!ResearchData.Npcs.ContainsKey(NPCID.DukeFishron))
				ResearchData.AddNpcPoints(NPCID.DukeFishron, (AspectRegistry.Water, 3), (AspectRegistry.Air, 1));
			if (!ResearchData.Npcs.ContainsKey(NPCID.Sharkron))
				ResearchData.AddNpcPoints(NPCID.Sharkron, (AspectRegistry.Air, 2), (AspectRegistry.Water, 1));
			// The research: hangs on A1's "Ley" note, like the wind and weather rites it follows from.
			ResearchData.RegisterUnlock(A1ResearchIds.NoteLey, ArcanumId);

			Mod.GetLocalization("Ritual.Recipes.StillWind.Name", () => "Still Wind");
			Mod.GetLocalization("Ritual.Recipes.StillWind.Success", () => "The wind holds its breath. A still-wind sigil settles in your hands.");
			Mod.GetLocalization("Research.Names." + ArcanumId.Replace('.', '_'), () => "Arcanum: Still Wind");
			DukeText.Get("Items.CoreLine", "Core: {0}");
			DukeText.Get("Items.ResidualLine", "Residual sigil: no counter effect");

			// The Scholar: a line while the Duke is not yet down in a hard-mode world, and the hint at its fixed aspect (RegisterBoss).
			ScholarRumors.Register("Mods.ArcaneResonance.M4ArcanaDuke.Rumor.Calm", () => Main.hardMode && !NPC.downedFishron);
			ScholarRumors.RegisterBoss(() => NPCID.DukeFishron, () => NPC.downedFishron);
		}

		/// <summary>
		/// No wind: |windSpeedTarget| below <see cref="CalmBelow"/>. windSpeedTarget is part of the world data the server sends, so a client's preview and the
		/// server's check read the same value. The calming weather rite sets it to 0 and holds it for four game hours.
		/// </summary>
		public static bool Calm() => Math.Abs(Main.windSpeedTarget) < CalmBelow;

		/// <summary>The offerings: a truffle worm, two buckets of water, five souls of flight. Called again by the debugger.</summary>
		public static (int type, int stack)[] Offerings() => new (int, int)[] { (ItemID.TruffleWorm, 1), (ItemID.WaterBucket, 2), (ItemID.SoulofFlight, 5) };

		public static bool CoreOk(CrystalData core) =>
			Signatures.Get(NPCID.DukeFishron) is Signature sig && Signatures.Match(sig, new SigilData(core, RiteForm.Domain, false)) >= 2;

		private static void Complete(RiteCoreTE te, Player starter, bool residual)
		{
			if (starter != null && starter.active) {
				var item = new Item(ModContent.ItemType<StillWindSigil>());
				((StillWindSigil)item.ModItem).SetData(new SigilData(te.Core, RiteForm.Domain, residual));
				starter.QuickSpawnItem(starter.GetSource_Misc("ArcaneRite"), item);
				te.Core = default; // the core crystal goes into the sigil
			}
		}
	}

	/// <summary>
	/// 静风咒 sigil. Base effect = a still-air field at the caster's feet for 20 s (<see cref="StillWindProj"/>): a hostile projectile an enemy fires inside it
	/// leaves 10% slower (<see cref="StillWindZones"/>). No damage. Use rules, codex record and save live in <see cref="SigilItemBase"/>.
	/// </summary>
	public sealed class StillWindSigil : SigilItemBase
	{
		/// <summary>What the debugger hands out and a perfect rite makes in this world: a core matching the Duke's signature, domain form.</summary>
		public static SigilData Perfect =>
			new(ArcanaAspects.PerfectCore(NPCID.DukeFishron, AspectRegistry.Water, AspectRegistry.Air), RiteForm.Domain, false);

		public override string LocalizationCategory => "M4ArcanaDuke.Items";

		protected override string ArcanumId => StillWindRite.ArcanumId;

		public override void SetDefaults()
		{
			base.SetDefaults();
			Item.damage = 0; // the field does no damage: it quiets the air
			Item.knockBack = 0f;
			Item.shoot = ModContent.ProjectileType<StillWindProj>();
			Item.UseSound = SoundID.Item45;
			Item.rare = ItemRarityID.Lime;
		}

		protected override void SpawnBase(Player player, EntitySource_ItemUse_WithAmmo source, int type, int damage, float knockback) =>
			Projectile.NewProjectile(source, player.Bottom - new Vector2(0f, 4f), Vector2.Zero, type, 0, 0f, player.whoAmI);

		public override void ModifyTooltips(List<TooltipLine> tooltips)
		{
			if (Data.Core.IsEmpty)
				return;
			tooltips.Add(new TooltipLine(Mod, "SigilCore", DukeText.Get("Items.CoreLine", "Core: {0}").Format(Data.Core.AspectText)) { OverrideColor = Data.Core.Color });
			if (Data.Residual)
				tooltips.Add(new TooltipLine(Mod, "SigilResidual", DukeText.Get("Items.ResidualLine", "Residual sigil: no counter effect").Value) { OverrideColor = Color.Gray });
		}
	}
}
