using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual.Arcana.Burst;
using ArcaneResonance.Content.Ritual.Counters;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.CrystalFork
{
	/// <summary>Texts of this arcanum: Mods.ArcaneResonance.M3ArcanaCrystalFork.* from Localization/*_Mods.ArcaneResonance.M3ArcanaCrystalFork.hjson (F1Text style).</summary>
	public static class ForkText
	{
		public static LocalizedText Get(string key, string fallback) =>
			ModContent.GetInstance<ArcaneResonance>().GetLocalization("M3ArcanaCrystalFork." + key, () => fallback);
	}

	/// <summary>碎晶音叉 counter on the Queen Slime. Applied by the server (SigilSystem.TryApplyCounter); vanilla syncs NPC buffs.</summary>
	public sealed class ShardChimeDebuff : ModBuff
	{
		public override string LocalizationCategory => "M3ArcanaCrystalFork.Buffs";

		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = true;
			Main.buffNoSave[Type] = true;
		}
	}

	/// <summary>
	/// 碎晶音叉 (chosen-design 5.4, Queen Slime; round3-plan 2.6 and 3.1). Everything registers here:
	///   diagram part  M2 三角基座 (<see cref="RitePartKind.BurstPedestal"/>, read only), 2 per side, 4 chalk marks (burst form: triangle);
	///   core          <see cref="CoreOk"/>: tier 3 or more and matching the Queen Slime's signature in both aspects (乱·律). The 乱·律 crystal grows on
	///                 pearlstone in dense aura (Crystals.cs: pearlstone = 乱, aura 400 = 律), so no new growth rule is needed. Another core still runs and makes a 残印;
	///   offerings     pink gel x20, crystal shard x10;
	///   time / site   day / hallow: at least <see cref="HallowTilesNeeded"/> hallowed tiles near the core (vanilla ZoneHallow needs a player, a recipe only has the core's tile);
	///   output        <see cref="QueenSlimeSigil"/>; 45 s build;
	///   signature     Queen Slime: 乱 + 律, burst form, 15 s. Fixed, no random pool (see the shortcut below).
	///   counter       crystal slimes (658 / 659 / 660) are shattered the moment they are born (<see cref="CrystalShatter"/>), and half of the
	///                 gel-shard rings (projectile 926) are dropped (K3, CounterKit.ProjectileTweak).
	///
	/// Basis (decompiled tML 1.4.4.9 Terraria.NPC, docs/dev/m3/t4-b.md section 1): Queen Slime = NPCID.QueenSlimeBoss 657, aiStyle 121. At every 2% of its life
	/// (1.5% in phase 2) it spawns 1 or 2 crystal slimes with NewNPC(GetSpawnSourceForNPCFromNPCAI(), ..., 658 / 659 / 660) and then calls SetDefaults on the
	/// new slot AGAIN, which sets active = true. A block that only sets active = false in OnSpawn is therefore undone; <see cref="CrystalShatter"/> finishes it in SetDefaults.
	/// Projectile 926 (QueenSlimeGelAttack) is the ring of 6 (phase 1) or 10 (phase 2), spawned with GetSpawnSource_ForProjectile() = GetSource_FromAI().
	///
	/// shortcut: the signature has no random pool. The plan wants a fixed first aspect and a random pool of 2, but the plan's own core is 乱·律 and that is the only
	/// crystal the existing growth rules give on pearlstone; a rolled second aspect would leave worlds where the core cannot be grown. Give the pool to T2-E's rules first.
	/// </summary>
	public sealed class CrystalForkRite : ModSystem
	{
		public const string ArcanumId = "C.M3r.ArcanumCrystalFork";
		public const int CounterTicks = 15 * 60;
		public const int BuildTicks = 45 * 60;
		public const int HallowTilesNeeded = 100;
		/// <summary>Share of the gel-shard ring that is dropped while the counter is on.</summary>
		public const float SpikeDrop = 0.5f;

		public override void OnModLoad()
		{
			ResearchIds.RegisterM2(ArcanumId);
			Mod.GetLocalization("Research.Names." + ArcanumId.Replace('.', '_'), () => "Arcanum: Shard Chime");

			RiteRecipes.Register(new RiteRecipe {
				Kind = RiteKind.CrystalFork,
				Key = "CrystalFork",
				Research = new[] { BurstResearchIds.DiagramBurst, ArcanumId },
				Form = RiteForm.Burst,
				PedestalTile = ModContent.TileType<BurstPedestalTile>,
				Part = RitePartKind.BurstPedestal,
				PedestalItem = ModContent.ItemType<BurstPedestalItem>,
				MinPerSide = 2,
				MinChalk = 4,
				NeedsCore = true,
				CoreOk = CoreOk,
				ResidualAllowed = true,
				Output = RiteOutput.Sigil,
				Offerings = () => new (int, int)[] { (ItemID.PinkGel, 20), (ItemID.CrystalShard, 10) },
				Time = () => Main.dayTime,
				Site = te => OnHallow(te.Position.X, te.Position.Y),
				DurationTicks = BuildTicks,
				Aspect = AspectRegistry.Chaos,
				Complete = Complete,
			});

			int buff = ModContent.BuffType<ShardChimeDebuff>();
			Signatures.Register(NPCID.QueenSlimeBoss, new Signature(
				new[] { AspectRegistry.Chaos, AspectRegistry.Order }, RiteForm.Burst, buff, CounterTicks,
				Mod.GetLocalization("M3ArcanaCrystalFork.Ritual.CounterLine", () => "The fork rings once, and the crystals break the moment they are born.")));

			// Discovery (chosen-design 4.6 "扫描明胶晶得混"): the Gelatin Crystal (her summon item) and her body both read 乱.
			ResearchData.AddBossClue(NPCID.QueenSlimeBoss, AspectRegistry.Chaos);
			ResearchData.AddItemClue(ItemID.QueenSlimeCrystal, NPCID.QueenSlimeBoss, AspectRegistry.Chaos);

			// K3: half of the gel-shard ring never leaves her (server / single player, decided in OnSpawn). The crystal slimes are CrystalShatter's, not CounterKit.SummonBlock's:
			// vanilla calls SetDefaults on the child after NewNPC, which undoes the block (docs/dev/m3/t4-b.md section 1).
			CounterKit.ProjectileTweak(NPCID.QueenSlimeBoss, buff, ProjectileID.QueenSlimeGelAttack, SpikeDrop, null);

			Mod.GetLocalization("Ritual.Recipes.CrystalFork.Name", () => "Shard Chime");
			Mod.GetLocalization("Ritual.Recipes.CrystalFork.Success", () => "The triangle rings once. A sigil of struck crystal settles in your hands.");
		}

		public override void PostSetupContent()
		{
			// Same note as the basic burst: the burst diagram and arcana of M2 hang on "阵学二层".
			ResearchData.RegisterUnlock(A1ResearchIds.NoteCircles, ArcanumId);
		}

		/// <summary>Tier 3 or more and both aspects of the signature (乱 and 律), as a burst core. Runs on every side; signatures are synced.</summary>
		public static bool CoreOk(CrystalData core) =>
			core.Tier >= 3 && Signatures.Get(NPCID.QueenSlimeBoss) is Signature sig && Signatures.Match(sig, new SigilData(core, RiteForm.Burst, false)) >= 2;

		private static bool IsHallowTile(int type) =>
			type == TileID.HallowedGrass || type == TileID.Pearlstone || type == TileID.Pearlsand || type == TileID.HallowHardenedSand
			|| type == TileID.HallowSandstone || type == TileID.HallowedIce;

		/// <summary>Enough hallowed tiles in a 81 x 61 box around the core. Only runs on rite checks, not per tick.</summary>
		public static bool OnHallow(int x0, int y0)
		{
			int n = 0;
			for (int x = x0 - 40; x <= x0 + 41; x++) {
				for (int y = y0 - 30; y <= y0 + 30; y++) {
					if (!WorldGen.InWorld(x, y))
						continue;
					Tile t = Main.tile[x, y];
					if (t.HasTile && IsHallowTile(t.TileType) && ++n >= HallowTilesNeeded)
						return true;
				}
			}
			return false;
		}

		/// <summary>Server / single player: the rite finished. The core crystal goes into the sigil.</summary>
		private static void Complete(RiteCoreTE te, Player starter, bool residual)
		{
			if (starter != null && starter.active) {
				var item = new Item(ModContent.ItemType<QueenSlimeSigil>());
				((QueenSlimeSigil)item.ModItem).SetData(new SigilData(te.Core, RiteForm.Burst, residual));
				starter.QuickSpawnItem(starter.GetSource_Misc("ArcaneRite"), item);
				te.Core = default;
			}
		}
	}

	/// <summary>
	/// 碎晶音叉 sigil. Base effect = one struck chime at the caster, radius 30 tiles, crystal-type enemies take double (<see cref="ForkChimeProj"/>).
	/// Use rules, codex record and save live in <see cref="SigilItemBase"/>; the tooltip lines are read from this arcanum's own hjson.
	/// </summary>
	public sealed class QueenSlimeSigil : SigilItemBase
	{
		/// <summary>What the debugger hands out and a perfect rite makes in a fixed world: 乱·律 core at tier 3, burst form.</summary>
		public static SigilData Perfect => new(new CrystalData(AspectRegistry.Chaos, AspectRegistry.Order, 80, 3), RiteForm.Burst, false);

		public override string LocalizationCategory => "M3ArcanaCrystalFork.Items";

		protected override string ArcanumId => CrystalForkRite.ArcanumId;

		public override void SetStaticDefaults()
		{
			ForkText.Get("Items.QueenSlimeSigil.CoreLine", "Core: {0}");
			ForkText.Get("Items.QueenSlimeSigil.ResidualLine", "Residual sigil: no counter effect");
		}

		public override void SetDefaults()
		{
			base.SetDefaults();
			Item.damage = 150;
			Item.knockBack = 5f;
			Item.shoot = ModContent.ProjectileType<ForkChimeProj>();
			Item.UseSound = SoundID.Item29;
		}

		protected override void SpawnBase(Player player, EntitySource_ItemUse_WithAmmo source, int type, int damage, float knockback) =>
			Projectile.NewProjectile(source, player.Center, Vector2.Zero, type, damage, knockback, player.whoAmI);

		public override void ModifyTooltips(List<TooltipLine> tooltips)
		{
			if (Data.Core.IsEmpty)
				return;
			tooltips.Add(new TooltipLine(Mod, "SigilCore", ForkText.Get("Items.QueenSlimeSigil.CoreLine", "Core: {0}").Format(Data.Core.AspectText)) { OverrideColor = Data.Core.Color });
			if (Data.Residual)
				tooltips.Add(new TooltipLine(Mod, "SigilResidual", ForkText.Get("Items.QueenSlimeSigil.ResidualLine", "Residual sigil: no counter effect").Value) { OverrideColor = Color.Gray });
		}
	}
}
