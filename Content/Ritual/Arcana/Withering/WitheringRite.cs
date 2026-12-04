using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Research.Dualism;
using ArcaneResonance.Content.Ritual.Counters;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.Withering
{
	/// <summary>Texts of this arcanum: Mods.ArcaneResonance.M3ArcanaWithering.* from Localization/*_Mods.ArcaneResonance.M3ArcanaWithering.hjson (F1Text style).</summary>
	public static class WitherText
	{
		public static LocalizedText Get(string key, string fallback) =>
			ModContent.GetInstance<ArcaneResonance>().GetLocalization("M3ArcanaWithering." + key, () => fallback);
	}

	/// <summary>枯荣轮转 counter on Plantera. Applied by the server (SigilSystem.TryApplyCounter) and spread to the hooks by K1; vanilla syncs NPC buffs.</summary>
	public sealed class WitheringDebuff : ModBuff
	{
		public override string LocalizationCategory => "M3ArcanaWithering.Buffs";

		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = true;
			Main.buffNoSave[Type] = true;
		}
	}

	/// <summary>
	/// 枯荣轮转 (chosen-design 5.4, Plantera; round3-plan 2.3 steps 4 to 6). Everything registers here:
	///   diagram part  M1 重岩基座 (<see cref="RitePartKind.StonePedestal"/>, read only), 2 per side, 6 chalk marks (round = domain);
	///   core          <see cref="CoreOk"/>: matches Plantera's signature in at least 2 aspects (生·虚 by default). The 生·虚 crystal grows
	///                 where jungle meets the evil biomes (Crystals.cs, <c>TryWithering</c>). Another core still runs and makes a 残印;
	///   offerings     枯荣花 x3 (bred, Garden.cs), chlorophyte bar x5, one 骸骨药剂 (T2-D's BoneDraught, swapped in at T3 for the stand-in 30 bones);
	///   time / site   any time / underground jungle: below the surface layer with at least <see cref="JungleTilesNeeded"/> jungle tiles near the core
	///                 (the vanilla ZoneJungle test needs a player, a recipe only has the core's tile);
	///   output        <see cref="WitheringSigil"/>; 60 s build;
	///   signature     Plantera: 生 (fixed) + 虚 or 混 (per world, random pool of 2), domain form, 15 s.
	///   counter       hooks (263) move 35% slower (K1 links the counter to them), tentacles (264) are dropped half the time.
	///
	/// Basis (decompiled tML 1.4.4.9 Terraria.NPC.AI, aiStyle 51 / 52 / 53; docs/dev/m3/t1-slice.md section 1):
	///   Plantera = NPCID.Plantera 262, aiStyle 51. Its first AI tick (localAI[0] 0 -> 1, server) spawns three 263 hooks with
	///   NewNPC(GetSpawnSourceForNPCFromNPCAI(), ..., 263, whoAmI); at half life (localAI[0] 1 -> 2) it spawns 8 tentacles 264 the same way
	///   (+6 in the good-for-the-worthy world), and in expert mode 3 more per hook (ai[3] = hook + 1); later only expert mode tops up the
	///   free tentacles (ai[3] == 0) with chance 1/60 per tick while fewer than 8 live. GetSpawnSourceForNPCFromNPCAI() is
	///   GetSource_FromAI() = EntitySource_Parent(Plantera). Hooks have aiStyle 52 and no realLife, so CounterLinks.SpawnedBy is the test.
	/// </summary>
	public sealed class WitheringRite : ModSystem
	{
		public const int CounterTicks = 15 * 60;
		public const int BuildTicks = 60 * 60;
		public const int JungleTilesNeeded = 200;

		/// <summary>
		/// Hooks move at this share of their speed while the counter is on. Design said 0.65 (-35%); the simulation in tools/hook_sim shows the body of Plantera
		/// then also loses 3 to 7% of its average speed (it chases the hooks' centroid), so the plan's rule applies: 0.8.
		/// shortcut: simulated, not measured in game; set it back to 0.65 here if the integrator finds the body's slowdown negligible.
		/// </summary>
		public const float HookSpeed = 0.8f;
		/// <summary>Tentacles (264) are dropped with this chance in the batch at half life and in the expert top-up.</summary>
		public const float TentacleDrop = 0.5f;

		/// <summary>Random part of the signature (chosen-design 4.6): the second aspect is 虚 or 混 in this world.</summary>
		private static readonly int[] Pool = { AspectRegistry.Void, AspectRegistry.Chaos };

		public override void OnModLoad()
		{
			RiteRecipes.Register(new RiteRecipe {
				Kind = RiteKind.Withering,
				Key = "Withering",
				Research = new[] { ResearchIds.DiagramDomain, DualismResearch.ArcanumWithering },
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
				Offerings = () => new (int, int)[] { (WitherbloomType, 3), (ItemID.ChlorophyteBar, 5), (ModContent.ItemType<Potions2.BoneDraught>(), 1) },
				Time = () => true,
				Site = te => UndergroundJungle(te.Position.X, te.Position.Y),
				DurationTicks = BuildTicks,
				Aspect = AspectRegistry.Life,
				Complete = Complete,
			});

			int buff = ModContent.BuffType<WitheringDebuff>();
			Signatures.Register(NPCID.Plantera, new Signature(
				new[] { AspectRegistry.Life, AspectRegistry.Void }, RiteForm.Domain, buff, CounterTicks,
				Mod.GetLocalization("M3ArcanaWithering.Ritual.CounterLine", () => "Bloom and rot turn together - the vines forget their pace!"), Pool));

			// Discovery (chosen-design 4.6): scanning Plantera's body reads the fixed aspect of its signature (生); the note gives the hint.
			// shortcut: the design also lets a scan of the bulb (a tile) give 生; ScanTargets has no tile clue, so that is left to the integrator.
			ResearchData.AddBossClue(NPCID.Plantera, AspectRegistry.Life);

			// K1: the counter lands on Plantera and reaches the hooks it spawned (vanilla gives them no realLife).
			CounterLinks.Register(NPCID.Plantera, new int[] { NPCID.PlanterasHook }, CounterLinks.SpawnedBy);
			CounterKit.Slow(NPCID.PlanterasHook, buff, HookSpeed);
			// Tentacles: straight on Plantera, no When (the batch comes in one tick at half life; the player casts before that).
			CounterKit.SummonBlock(NPCID.Plantera, buff, NPCID.PlanterasTentacle, TentacleDrop);

			Mod.GetLocalization("Ritual.Recipes.Withering.Name", () => "Wheel of Wither and Bloom");
			Mod.GetLocalization("Ritual.Recipes.Withering.Success", () => "The wheel turns once. A sigil of bloom and rot settles in your hands.");
		}

		private static int WitherbloomType => BiomeHerbs.Get("Witherbloom")?.Herb?.Type ?? ItemID.Daybloom;

		/// <summary>The crystal matches Plantera's signature in 2 or more aspects as a domain core (runs on every side; signatures are synced).</summary>
		public static bool CoreOk(CrystalData core) =>
			Signatures.Get(NPCID.Plantera) is Signature sig && Signatures.Match(sig, new SigilData(core, RiteForm.Domain, false)) >= 2;

		private static bool IsJungleTile(int type) =>
			type == TileID.JungleGrass || type == TileID.Mud || type == TileID.JungleVines || type == TileID.JunglePlants || type == TileID.JunglePlants2;

		/// <summary>Below the surface layer, with enough jungle in a 81 x 61 box around the core. Only runs on rite checks, not per tick.</summary>
		public static bool UndergroundJungle(int x0, int y0)
		{
			if (y0 <= Main.worldSurface)
				return false;
			int n = 0;
			for (int x = x0 - 40; x <= x0 + 41; x++) {
				for (int y = y0 - 30; y <= y0 + 30; y++) {
					if (!WorldGen.InWorld(x, y))
						continue;
					Tile t = Main.tile[x, y];
					if (t.HasTile && IsJungleTile(t.TileType) && ++n >= JungleTilesNeeded)
						return true;
				}
			}
			return false;
		}

		/// <summary>Server / single player: the rite finished. The core crystal goes into the sigil.</summary>
		private static void Complete(RiteCoreTE te, Player starter, bool residual)
		{
			if (starter != null && starter.active) {
				var item = new Item(ModContent.ItemType<WitheringSigil>());
				((WitheringSigil)item.ModItem).SetData(new SigilData(te.Core, RiteForm.Domain, residual));
				starter.QuickSpawnItem(starter.GetSource_Misc("ArcaneRite"), item);
				te.Core = default;
			}
		}
	}

	/// <summary>
	/// 枯荣轮转 sigil. Base effect = a 20 s withering field at the caster's feet (<see cref="WitheringFieldProj"/>).
	/// Use rules, codex record and save live in <see cref="SigilItemBase"/>; the tooltip lines are read from this arcanum's own hjson.
	/// </summary>
	public sealed class WitheringSigil : SigilItemBase
	{
		/// <summary>What the debugger hands out and a perfect rite makes in a fixed world: 生·虚 core, domain form.</summary>
		public static SigilData Perfect => new(new CrystalData(AspectRegistry.Life, AspectRegistry.Void, 80, 3), RiteForm.Domain, false);

		public override string LocalizationCategory => "M3ArcanaWithering.Items";

		protected override string ArcanumId => DualismResearch.ArcanumWithering;

		public override void SetStaticDefaults()
		{
			WitherText.Get("Items.WitheringSigil.CoreLine", "Core: {0}");
			WitherText.Get("Items.WitheringSigil.ResidualLine", "Residual sigil: no counter effect");
		}

		public override void SetDefaults()
		{
			base.SetDefaults();
			Item.damage = 24;
			Item.knockBack = 0f;
			Item.shoot = ModContent.ProjectileType<WitheringFieldProj>();
			Item.UseSound = SoundID.Item29;
		}

		protected override void SpawnBase(Player player, EntitySource_ItemUse_WithAmmo source, int type, int damage, float knockback) =>
			Projectile.NewProjectile(source, player.Bottom - new Vector2(0f, 4f), Vector2.Zero, type, damage, knockback, player.whoAmI);

		public override void ModifyTooltips(List<TooltipLine> tooltips)
		{
			if (Data.Core.IsEmpty)
				return;
			tooltips.Add(new TooltipLine(Mod, "SigilCore", WitherText.Get("Items.WitheringSigil.CoreLine", "Core: {0}").Format(Data.Core.AspectText)) { OverrideColor = Data.Core.Color });
			if (Data.Residual)
				tooltips.Add(new TooltipLine(Mod, "SigilResidual", WitherText.Get("Items.WitheringSigil.ResidualLine", "Residual sigil: no counter effect").Value) { OverrideColor = Color.Gray });
		}
	}

	/// <summary>
	/// Counter look on Plantera and its hooks: six petals circling the body, alternately bloom (green) and rot (violet), and a rune over the head,
	/// drawn with the NPC (no world particles on a moving boss, no trail; M1-2). Drawing only: the counter itself is CounterKit's.
	/// </summary>
	public sealed class PlanteraWitherGlobalNPC : GlobalNPC
	{
		private const int Petals = 6;

		public override bool AppliesToEntity(NPC npc, bool lateInstantiation) => npc.type == NPCID.Plantera || npc.type == NPCID.PlanterasHook;

		public override bool PreDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			if (!npc.HasBuff(ModContent.BuffType<WitheringDebuff>()) || FxTextures.Spark == null)
				return true;
			bool boss = npc.type == NPCID.Plantera;
			float time = Main.GlobalTimeWrappedHourly;
			float k = FxSafety.MaxGlowOnEnemy * (boss ? 0.5f : 0.35f);
			Color life = AspectRegistry.Get(AspectRegistry.Life).Color;
			Color rot = AspectRegistry.Get(AspectRegistry.Void).Color;
			float reach = boss ? 0.75f : 1.1f;
			var squash = new Vector2(Math.Max(npc.width, 24) * reach, Math.Max(npc.height, 24) * reach * 0.6f);
			int petals = FxQuality.Particles(Petals); // M5 E: the ring follows the effect tier (High = Petals)
			for (int s = 0; s < petals; s++) {
				float a = time * 1.4f + MathHelper.TwoPi * s / petals;
				float bloom = 0.5f + 0.5f * MathF.Sin(time * 1.6f + s * MathHelper.Pi); // even petals open while odd ones rot, then they swap
				Vector2 p = npc.Center + new Vector2(MathF.Cos(a) * squash.X, MathF.Sin(a) * squash.Y) - screenPos;
				Color c = FxColor.Glow(Color.Lerp(rot, life, bloom), k * (0.5f + 0.5f * bloom));
				spriteBatch.Draw(FxTextures.Spark, p, null, c, a, FxTextures.Spark.Size() / 2f, 0.55f + 0.2f * bloom, SpriteEffects.None, 0f);
			}
			if (boss && FxTextures.Runes != null) {
				Vector2 head = new Vector2(npc.Center.X, npc.Top.Y - 18f + 3f * MathF.Sin(time * 3f)) - screenPos;
				spriteBatch.Draw(FxTextures.Runes, head, FxTextures.RuneFrame(0), FxColor.Glow(Color.Lerp(life, rot, 0.5f + 0.5f * MathF.Sin(time)), k), 0f,
					new Vector2(FxTextures.RuneSize / 2f), 1.6f, SpriteEffects.None, 0f);
			}
			return true;
		}
	}
}
