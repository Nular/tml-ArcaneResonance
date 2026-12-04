using System;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Ritual.Counters;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.Hearth
{
	/// <summary>R4b research ids (prefix C.M2r., plan.md 2.3).</summary>
	public static class HearthResearchIds
	{
		/// <summary>The 炉心篝火 arcanum (the diagram is M1's domain diagram, <see cref="ResearchIds.DiagramDomain"/>).</summary>
		public const string ArcanumHearth = "C.M2r.ArcanumHearth";
	}

	/// <summary>炉心篝火 counter on Deerclops. Applied by the server (SigilSystem.TryApplyCounter); vanilla syncs NPC buffs.</summary>
	public sealed class HearthfireDebuff : ModBuff
	{
		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = true;
			Main.buffNoSave[Type] = true;
		}
	}

	/// <summary>
	/// 炉心篝火 (chosen-design 5.3, Deerclops; plan.md 5 batch 1). Everything registers here (plan.md 2.1):
	///   diagram part  M1 重岩基座 (<see cref="RitePartKind.StonePedestal"/>, read only), 2 per side, 6 chalk marks (round = domain);
	///   core          Fire and the boss's second aspect (Life in a fixed world). Any other core still runs and makes a 残印.
	///                 CoreOk is also what tells this recipe from 重山印 on the same pedestal (RiteDiagram.PickRecipe tie-break, 需集成);
	///   offerings     wood x100, fireblossom x3, 热汤药剂 x1 (B1);
	///   time / site   snowing (raining while in the snow) / snow biome: at least <see cref="SnowTilesNeeded"/> snow or ice tiles near the core;
	///   output        a sigil (<see cref="HearthSigil"/>);
	///   signature     Deerclops: Fire (fixed) + 1 from Life / Air / Order (per world; Life when random signatures are off),
	///                 domain form, 20 s.
	/// The counter only registers CounterKit rules (the executor lives in CounterKit, R3); nothing here writes Deerclops' ai[].
	/// Basis: decompiled tML 1.4.4.9 NPC.AI_123_Deerclops (see docs/dev/m2/m2-r4b.md section 2):
	///   shadow hands = ProjectileID.InsanityShadowHostile (965), from SpawnPassiveShadowHands (expert, every 40-80 ticks per player)
	///   and state ai[0] == 5 (6 hands); ice spikes = ProjectileID.DeerclopsIceSpike (961) from states 1 and 4. All of them are
	///   spawned with GetSpawnSource_ForProjectile() = GetSource_FromAI() = new EntitySource_Parent(deerclops), server / single player only.
	/// </summary>
	public sealed class HearthRite : ModSystem
	{
		public const int CounterTicks = 20 * 60;
		public const int SnowTilesNeeded = 40;
		private const int SiteHalfWidth = 20;
		private const int SiteHalfHeight = 15;

		/// <summary>Hands while Deerclops or its target stands in a hearth's light: removed. Elsewhere: half damage.</summary>
		public const float HandKeepOutside = 0.5f;
		/// <summary>Ice spikes: -25% damage (chosen-design 5.3).</summary>
		public const float SpikeKeep = 0.75f;

		/// <summary>Random part of the signature (chosen-design 4.6): warmth and life against the cold dark (theme pool).</summary>
		private static readonly int[] Pool = { AspectRegistry.Life, AspectRegistry.Air, AspectRegistry.Order };

		public override void OnModLoad()
		{
			ResearchIds.RegisterM2(HearthResearchIds.ArcanumHearth);
			Mod.GetLocalization("Research.Names." + HearthResearchIds.ArcanumHearth.Replace('.', '_'), () => "Arcanum: Hearthfire");

			RiteRecipes.Register(new RiteRecipe {
				Kind = RiteKind.Hearth,
				Key = "Hearth",
				Research = new[] { ResearchIds.DiagramDomain, HearthResearchIds.ArcanumHearth },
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
				Offerings = () => new (int, int)[] { (ItemID.Wood, 100), (ItemID.Fireblossom, 3), (ModContent.ItemType<HeartyBroth>(), 1) },
				Time = () => Main.raining,
				Site = te => SnowAround(te.Position.X, te.Position.Y),
				DurationTicks = 40 * 60,
				Aspect = AspectRegistry.Fire,
				Complete = Complete,
			});

			int buff = ModContent.BuffType<HearthfireDebuff>();
			Signatures.Register(NPCID.Deerclops, new Signature(
				new[] { AspectRegistry.Fire, AspectRegistry.Life }, RiteForm.Domain, buff, CounterTicks,
				Mod.GetLocalization("Ritual.Hearth.CounterLine", () => "The hearth burns - your shadows cannot reach the fire!"), Pool));

			// 拦弹幕 (chosen-design 4.9). Two complementary rules for the hands, so at most one applies to any hand.
			CounterKit.ProjectileBlock(NPCID.Deerclops, buff, ProjectileID.InsanityShadowHostile, 0f, HearthLight.CoversBossOrTarget);
			CounterKit.ProjectileBlock(NPCID.Deerclops, buff, ProjectileID.InsanityShadowHostile, HandKeepOutside, npc => !HearthLight.CoversBossOrTarget(npc));
			CounterKit.ProjectileBlock(NPCID.Deerclops, buff, ProjectileID.DeerclopsIceSpike, SpikeKeep);

			Mod.GetLocalization("Ritual.Recipes.Hearth.Name", () => "Hearthfire");
			Mod.GetLocalization("Ritual.Recipes.Hearth.Success", () => "The hearth catches. A warm sigil settles in your hands.");
		}

		/// <summary>Fire plus the signature's other aspect in this world (Fire·Life by default). Runs on every side (signatures are synced).</summary>
		public static bool CoreOk(CrystalData core)
		{
			if (!core.Has(AspectRegistry.Fire))
				return false;
			Signature sig = Signatures.Get(NPCID.Deerclops);
			int second = sig != null && sig.Aspects.Length > 1 ? sig.Aspects[1] : AspectRegistry.Life;
			return core.Has(second);
		}

		private static bool IsSnow(ushort type) =>
			type == TileID.SnowBlock || type == TileID.IceBlock || type == TileID.CorruptIce || type == TileID.FleshIce
			|| type == TileID.HallowedIce || type == TileID.SnowBrick || type == TileID.IceBrick;

		/// <summary>Snow biome near the core: counts snow and ice tiles in a 41 x 31 box (about 1300 tiles, only on a check).</summary>
		public static bool SnowAround(int x0, int y0)
		{
			int n = 0;
			for (int x = x0 - SiteHalfWidth; x <= x0 + 1 + SiteHalfWidth; x++) {
				for (int y = y0 - SiteHalfHeight; y <= y0 + SiteHalfHeight; y++) {
					if (!WorldGen.InWorld(x, y))
						continue;
					Tile t = Main.tile[x, y];
					if (t.HasTile && IsSnow(t.TileType) && ++n >= SnowTilesNeeded)
						return true;
				}
			}
			return false;
		}

		/// <summary>Server / single player: the rite finished. The core crystal goes into the sigil.</summary>
		private static void Complete(RiteCoreTE te, Player starter, bool residual)
		{
			if (starter != null && starter.active) {
				var item = new Item(ModContent.ItemType<HearthSigil>());
				((HearthSigil)item.ModItem).SetData(new SigilData(te.Core, RiteForm.Domain, residual));
				starter.QuickSpawnItem(starter.GetSource_Misc("ArcaneRite"), item);
				te.Core = default;
			}
		}
	}

	/// <summary>
	/// 炉心篝火 sigil. Base effect = a 20 s hearth at the caster's feet (<see cref="HearthfireProj"/>).
	/// Use rules, codex record and save live in <see cref="SigilItemBase"/>.
	/// </summary>
	public sealed class HearthSigil : SigilItemBase
	{
		/// <summary>The sigil the debugger hands out and a perfect rite makes in a fixed world: Fire·Life core, domain form.</summary>
		public static SigilData Perfect => new(new CrystalData(AspectRegistry.Fire, AspectRegistry.Life, 80, 3), RiteForm.Domain, false);

		protected override string ArcanumId => HearthResearchIds.ArcanumHearth;

		public override void SetStaticDefaults()
		{
			this.GetLocalization("CoreLine", () => "Core: {0}");
			this.GetLocalization("ResidualLine", () => "Residual sigil: no counter effect");
		}

		public override void SetDefaults()
		{
			base.SetDefaults();
			Item.damage = 24;
			Item.knockBack = 1f;
			Item.shoot = ModContent.ProjectileType<HearthfireProj>();
			Item.UseSound = SoundID.Item74;
		}

		protected override void SpawnBase(Player player, EntitySource_ItemUse_WithAmmo source, int type, int damage, float knockback) =>
			Projectile.NewProjectile(source, player.Bottom - new Vector2(0f, 4f), Vector2.Zero, type, damage, knockback, player.whoAmI);
	}

	/// <summary>
	/// Counter look on Deerclops: six embers circling its body and a fire rune over its head, drawn with the NPC
	/// (no world particles on a moving boss, no trail; M1-2). Drawing only: the counter itself is CounterKit's.
	/// </summary>
	public sealed class DeerclopsHearthGlobalNPC : GlobalNPC
	{
		private const int Embers = 6;

		public override bool AppliesToEntity(NPC npc, bool lateInstantiation) => npc.type == NPCID.Deerclops;

		public override bool PreDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			if (!npc.HasBuff(ModContent.BuffType<HearthfireDebuff>()) || FxTextures.Spark == null)
				return true;
			float time = Main.GlobalTimeWrappedHourly;
			float k = FxSafety.MaxGlowOnEnemy * 0.5f;
			Color fire = AspectRegistry.Get(AspectRegistry.Fire).Color;
			Color life = AspectRegistry.Get(AspectRegistry.Life).Color;
			var squash = new Vector2(npc.width * 0.75f, npc.height * 0.45f);
			int embers = FxQuality.Particles(Embers); // M5 E: the ring follows the effect tier (High = Embers)
			for (int s = 0; s < embers; s++) {
				float a = time * 1.8f + MathHelper.TwoPi * s / embers;
				float pulse = 0.6f + 0.4f * MathF.Sin(time * 7f + s * 1.7f);
				Vector2 p = npc.Center + new Vector2(MathF.Cos(a) * squash.X, MathF.Sin(a) * squash.Y) - screenPos;
				Color c = FxColor.Glow(Color.Lerp(fire, Color.White, 0.2f), k * pulse);
				spriteBatch.Draw(FxTextures.Spark, p, null, c, a, FxTextures.Spark.Size() / 2f, 0.6f * pulse, SpriteEffects.None, 0f);
			}
			if (FxTextures.Runes != null) {
				Vector2 head = new Vector2(npc.Center.X, npc.Top.Y - 18f + 3f * MathF.Sin(time * 3f)) - screenPos;
				spriteBatch.Draw(FxTextures.Runes, head, FxTextures.RuneFrame(0), FxColor.Glow(Color.Lerp(fire, life, 0.3f), k), 0f,
					new Vector2(FxTextures.RuneSize / 2f), 1.6f, SpriteEffects.None, 0f);
			}
			return true;
		}
	}
}
