using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Players;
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

namespace ArcaneResonance.Content.Ritual.Arcana.Golem
{
	/// <summary>Texts of this arcanum: Mods.ArcaneResonance.M4ArcanaGolem.* from Localization/*_Mods.ArcaneResonance.M4ArcanaGolem.hjson (F1Text style).</summary>
	public static class GolemText
	{
		public static LocalizedText Get(string key, string fallback) =>
			ModContent.GetInstance<ArcaneResonance>().GetLocalization("M4ArcanaGolem." + key, () => fallback);
	}

	/// <summary>古砖密令 counter on the Golem and its head and fists. Put on by the server (SigilSystem.TryApplyCounter); vanilla syncs NPC buffs.</summary>
	public sealed class LihzahrdEdictDebuff : ModBuff
	{
		public override string LocalizationCategory => "M4ArcanaGolem.Buffs";

		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = true;
			Main.buffNoSave[Type] = true;
		}
	}

	/// <summary>
	/// 古砖密令 (chosen-design 5.3, Golem; M4 plan 3.2, T4-a). Everything registers here:
	///   diagram part  锁链桩 (the seal form's pedestal, read only), 2 per side, 8 chalk marks (double ring), left and right mirrored;
	///   core          <see cref="CoreOk"/>: matches the Golem's signature (土·火·律) in 2 aspects or more; 熔·律 matches all three (熔 is 火 + 土);
	///   offerings     30 Lihzahrd bricks, 10 sunplate blocks, 1 Lihzahrd power cell (see the report, section 1: a sun stone is Golem loot, so it cannot be an offering);
	///   time / site   day / the core stands in front of a Lihzahrd temple wall (<see cref="InTemple"/>); 60 s; a wrong time or site makes a 残印;
	///   output        <see cref="LihzahrdEdictSigil"/>;
	///   signature     Golem body (245): 土·火·律 fixed, seal form, 15 s;
	///   counter       K1 links the head, the fists and the free head to the Golem (<see cref="NPC.golemBoss"/>); K3 drops 44% of every fireball (258) and
	///                 eye beam (259) that the head (246) or the free head (249) fires.
	///   research      the arcanum opens when the player has scanned a Lihzahrd altar or a Lihzahrd brick (<see cref="GolemScanGate"/>); the seal diagram is needed too.
	///
	/// Basis (decompiled tML 1.4.4.9 Terraria.NPC, docs/dev/m4/t4-a.md section 1):
	///   Golem 245 (aiStyle 45, boss) makes the two fists 247 / 248 and the head 246 on its first AI tick with NewNPC(GetSpawnSourceForNPCFromNPCAI(), ...) and
	///   writes NPC.golemBoss = its own index every tick. The body never fires. The attached head (246, aiStyle 46) fires fireball 258 and eye beam 259
	///   with Projectile.NewProjectile(GetSpawnSource_ForProjectile(), ...) = EntitySource_Parent(head). When it dies its HitEffect makes the free head 249 (aiStyle 48)
	///   with GetSpawnSource_NPCHurt() = EntitySource_Parent(the dying head), so 249 is not "spawned by" the Golem: the link test reads NPC.golemBoss instead.
	///   The free head fires 258 and 259 as well. The fists (aiStyle 47) fire nothing.
	/// </summary>
	public sealed class GolemEdictRite : ModSystem
	{
		public const string ArcanumId = "C.M4r.Golem";
		public const int CounterTicks = 15 * 60;
		public const int BuildTicks = 60 * 60;
		/// <summary>Share of the head's fireballs and eye beams that never leave it (≈ the plan's "interval x 1.8": 1 - 1/1.8).</summary>
		public const float DropChance = 0.44f;
		/// <summary>The sigil's own spell: how long the caster is safe from trap projectiles, and how far around the caster they are stopped.</summary>
		public const int EffectTicks = 15 * 60;
		public const int FieldRadiusTiles = 20;
		public const int BrickCount = 30, SunplateCount = 10, PowerCellCount = 1;

		/// <summary>Head (attached), the two fists, the free head: what the counter reaches (K1). The Golem body is the mother.</summary>
		public static readonly int[] Parts = { NPCID.GolemHead, NPCID.GolemFistLeft, NPCID.GolemFistRight, NPCID.GolemHeadFree };

		/// <summary>The two NPCs that fire, and the two projectiles they fire (decompiled NPC.AI aiStyle 46 and 48).</summary>
		public static readonly int[] Shooters = { NPCID.GolemHead, NPCID.GolemHeadFree };
		public static readonly int[] Shots = { ProjectileID.Fireball, ProjectileID.EyeBeam };

		public override void OnModLoad()
		{
			ResearchIds.RegisterM2(ArcanumId);
			RiteRecipes.Register(new RiteRecipe {
				Kind = RiteKind.GolemBrickWrit,
				Key = "GolemWrit",
				Research = new[] { R4aResearchIds.DiagramSeal, ArcanumId },
				Form = RiteForm.Seal,
				PedestalTile = ModContent.TileType<ChainStakeTile>,
				Part = RitePartKind.ChainStake,
				PedestalItem = ModContent.ItemType<ChainStakeItem>,
				MinPerSide = 2,
				MinChalk = 8,
				NeedsCore = true,
				CoreOk = CoreOk,
				ResidualAllowed = true,
				Output = RiteOutput.Sigil,
				Offerings = Offerings,
				Time = () => Main.dayTime,
				Site = InTemple,
				DurationTicks = BuildTicks,
				Aspect = AspectRegistry.Earth,
				Complete = Complete,
			});

			int buff = ModContent.BuffType<LihzahrdEdictDebuff>();
			Signatures.Register(NPCID.Golem, new Signature(
				new[] { AspectRegistry.Earth, AspectRegistry.Fire, AspectRegistry.Order }, RiteForm.Seal, buff, CounterTicks,
				GolemText.Get("Ritual.CounterLine", "The bricks light up - and its head dares not glare.")));

			// K1: the parts belong to the Golem by NPC.golemBoss (the free head is spawned by the dying head, so the spawn source alone would not say whose it is).
			CounterLinks.Register(NPCID.Golem, Parts, (boss, part) => NPC.golemBoss == boss.whoAmI);
			// K3: only the two heads fire, and only these two shots. A dropped shot is removed on the server (CounterKitProjectiles).
			foreach (int shooter in Shooters)
				foreach (int shot in Shots)
					CounterKit.ProjectileTweak(shooter, buff, shot, DropChance, null);

			// Discovery (chosen-design 5.3): scanning the Golem, or the power cell, reads the fixed aspect (土). The altar and the bricks are scannable tiles.
			if (!ResearchData.BossClues.ContainsKey(NPCID.Golem))
				ResearchData.AddBossClue(NPCID.Golem, AspectRegistry.Earth);
			if (!ResearchData.ItemClues.ContainsKey(ItemID.LihzahrdPowerCell))
				ResearchData.AddItemClue(ItemID.LihzahrdPowerCell, NPCID.Golem, -1);
			if (!ResearchData.Npcs.ContainsKey(NPCID.Golem))
				ResearchData.AddNpcPoints(NPCID.Golem, (AspectRegistry.Earth, 3), (AspectRegistry.Order, 1));
			ResearchData.Tiles.TryAdd(TileID.LihzahrdAltar, new[] { (AspectRegistry.Order, 3), (AspectRegistry.Earth, 2) });

			Mod.GetLocalization("Ritual.Recipes.GolemWrit.Name", () => "Ancient Brick Writ");
			Mod.GetLocalization("Ritual.Recipes.GolemWrit.Success", () => "The bricks speak once. An ancient brick writ drops into your hands.");
			Mod.GetLocalization("Research.Names." + ArcanumId.Replace('.', '_'), () => "Arcanum: Ancient Brick Writ");
			GolemText.Get("Ritual.Unlocked", "You can read the writing on the temple bricks: the arcanum \"Ancient Brick Writ\" is noted down.");
			GolemText.Get("Items.CoreLine", "Core: {0}");
			GolemText.Get("Items.ResidualLine", "Residual sigil: no counter effect");

			// The Scholar: one line while the Golem still stands, and the hint at its fixed aspect once the Plantera is down (RegisterBoss).
			ScholarRumors.Register("Mods.ArcaneResonance.M4ArcanaGolem.Rumor.Bricks", () => NPC.downedPlantBoss && !NPC.downedGolemBoss);
			ScholarRumors.RegisterBoss(() => NPCID.Golem, () => NPC.downedGolemBoss);
		}

		/// <summary>The offerings: bricks, sunplate, one power cell. Called again by the debugger.</summary>
		public static (int type, int stack)[] Offerings() => new (int, int)[] {
			(ItemID.LihzahrdBrick, BrickCount), (ItemID.SunplateBlock, SunplateCount), (ItemID.LihzahrdPowerCell, PowerCellCount),
		};

		public static bool CoreOk(CrystalData core) =>
			Signatures.Get(NPCID.Golem) is Signature sig && Signatures.Match(sig, new SigilData(core, RiteForm.Seal, false)) >= 2;

		/// <summary>
		/// Site: the temple's back wall (<see cref="WallID.LihzahrdBrickUnsafe"/>, the one vanilla's own ZoneLihzhardTemple tests) stands behind the core.
		/// Any of the core's four tiles will do. Tiles are synced, so the client preview and the server agree.
		/// </summary>
		public static bool InTemple(RiteCoreTE te)
		{
			for (int dx = 0; dx < 2; dx++) {
				for (int dy = 0; dy < 2; dy++) {
					int x = te.Position.X + dx, y = te.Position.Y + dy;
					if (WorldGen.InWorld(x, y, 1) && Main.tile[x, y].WallType == WallID.LihzahrdBrickUnsafe)
						return true;
				}
			}
			return false;
		}

		private static void Complete(RiteCoreTE te, Player starter, bool residual)
		{
			if (starter != null && starter.active) {
				var item = new Item(ModContent.ItemType<LihzahrdEdictSigil>());
				((LihzahrdEdictSigil)item.ModItem).SetData(new SigilData(te.Core, RiteForm.Seal, residual));
				starter.QuickSpawnItem(starter.GetSource_Misc("ArcaneRite"), item);
				te.Core = default; // the core crystal goes into the sigil
			}
		}
	}

	/// <summary>
	/// The research of 古砖密令 (plan 3.2: "神庙钥匙拓印改成研究门槛：扫描过蜥蜴祭坛"). Local player only, once a second: when the player's scan record holds a Lihzahrd altar
	/// or a Lihzahrd brick, the arcanum's research id is set (Unlock mirrors it to the server like every research id).
	/// </summary>
	public sealed class GolemScanGate : ModPlayer
	{
		public override void PostUpdate()
		{
			if (Player.whoAmI != Main.myPlayer || Main.GameUpdateCount % 60 != 0)
				return;
			ArcanePlayer ap = Player.Arcane();
			if (ap.IsUnlocked(GolemEdictRite.ArcanumId))
				return;
			List<string> keys = Player.Research().CodexKeys;
			if (!keys.Contains(ScanTargets.TileKey(TileID.LihzahrdAltar)) && !keys.Contains(ScanTargets.TileKey(TileID.LihzahrdBrick)))
				return;
			if (ap.Unlock(GolemEdictRite.ArcanumId))
				Main.NewText(GolemText.Get("Ritual.Unlocked", "").Value, new Color(214, 170, 96));
		}
	}

	/// <summary>
	/// 古砖密令 sigil. Base effect = for 15 s the caster is safe from trap projectiles and the traps around them are stopped (<see cref="LihzahrdEdictProj"/>,
	/// <see cref="LihzahrdEdictPlayer"/>, <see cref="LihzahrdEdictTraps"/>). No damage. Use rules, codex record and save live in <see cref="SigilItemBase"/>.
	/// </summary>
	public sealed class LihzahrdEdictSigil : SigilItemBase
	{
		/// <summary>What the debugger hands out and a perfect rite makes: a 熔·律 core (火·土·律 all three), seal form.</summary>
		public static SigilData Perfect
		{
			get {
				int magma = AspectRegistry.TryGet("Magma", out AspectDef def) ? def.Id : AspectRegistry.Fire;
				return new SigilData(new CrystalData(magma, AspectRegistry.Order, 80, CrystalData.MaxGrowTier), RiteForm.Seal, false);
			}
		}

		public override string LocalizationCategory => "M4ArcanaGolem.Items";

		protected override string ArcanumId => GolemEdictRite.ArcanumId;

		public override void SetDefaults()
		{
			base.SetDefaults();
			Item.damage = 0; // the writ does no damage: it silences traps
			Item.knockBack = 0f;
			Item.shoot = ModContent.ProjectileType<LihzahrdEdictProj>();
			Item.UseSound = SoundID.Item29;
			Item.rare = ItemRarityID.Lime;
		}

		protected override void SpawnBase(Player player, EntitySource_ItemUse_WithAmmo source, int type, int damage, float knockback)
		{
			player.GetModPlayer<LihzahrdEdictPlayer>().ImmuneTicks = GolemEdictRite.EffectTicks;
			Projectile.NewProjectile(source, player.Center, Vector2.Zero, type, 0, 0f, player.whoAmI);
		}

		public override void ModifyTooltips(List<TooltipLine> tooltips)
		{
			if (Data.Core.IsEmpty)
				return;
			tooltips.Add(new TooltipLine(Mod, "SigilCore", GolemText.Get("Items.CoreLine", "Core: {0}").Format(Data.Core.AspectText)) { OverrideColor = Data.Core.Color });
			if (Data.Residual)
				tooltips.Add(new TooltipLine(Mod, "SigilResidual", GolemText.Get("Items.ResidualLine", "Residual sigil: no counter effect").Value) { OverrideColor = Color.Gray });
		}
	}
}
