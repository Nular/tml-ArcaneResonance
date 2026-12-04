using System;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.Cultist
{
	/// <summary>
	/// 真名点唱 base effect (chosen-design 5.3: "唱出一个名字：屏幕内所有敌人暴露真身，15 秒内隐身 / 分身类敌人被标记"). The projectile stays with the caster for 15 s and marks, on every
	/// client's own screen, each enemy within <see cref="RangeX"/> x <see cref="RangeY"/> pixels of the caster that hides (<see cref="Hides"/>: alpha of 100 or more, or one of the Lunatic Cultist's
	/// clones): a ring and a rune; the real Lunatic Cultist gets a gold ring and a rune of its own, so the one that is real is the one with gold. It does no damage and changes nothing in the fight (no stat, no
	/// AI); the counter (<see cref="TrueNameSongRite"/>) is the one that keeps the gold outline for two clone phases. Timers run on the tick; PreDraw only reads the NPCs.
	/// Who counts: nobody (a picture): every client draws it from its own NPC list. netImportant so a client that joins later gets it.
	/// </summary>
	public sealed class TrueNameCarolProj : ModProjectile
	{
		public const int Duration = 15 * 60;
		public const float RangeX = 60 * 16f, RangeY = 34 * 16f;
		private const int FadeTicks = 40;
		/// <summary>An enemy this see-through (NPC.alpha, 0 solid .. 255 gone) counts as hiding.</summary>
		public const int HiddenAlpha = 100;

		public override string LocalizationCategory => "M4ArcanaCultist.Projectiles";

		public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.MagicMissile}";

		public override void SetDefaults()
		{
			Projectile.width = 16;
			Projectile.height = 16;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.penetrate = -1;
			Projectile.timeLeft = Duration;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.hide = true;
			Projectile.netImportant = true;
		}

		private float Age => Duration - Projectile.timeLeft;

		private float Fade => Math.Clamp(MathF.Min(Age / FadeTicks, Projectile.timeLeft / (float)FadeTicks), 0f, 1f);

		private static Color Violet => AspectRegistry.Get(AspectRegistry.Void).Color;

		private static Color Gold => AspectRegistry.Get(AspectRegistry.Order).Color;

		public override void AI()
		{
			Projectile.velocity = Vector2.Zero;
			Player owner = Main.player[Projectile.owner];
			if (owner.active && !owner.dead)
				Projectile.Center = owner.Center;
			if (Projectile.owner == Main.myPlayer) {
				if (Age % 60 == 1) {
					Projectile.ai[0] = Age;
					Projectile.netUpdate = true;
				}
			}
			else if (Projectile.ai[0] > Age + 30)
				Projectile.timeLeft = Duration - (int)Projectile.ai[0];
			if (Main.dedServ)
				return;
			if (Age == 1)
				CastFx();
			// Runes rise round the caster, a few per tick.
			float n = FxQuality.Particles(2) * FxSafety.ParticleScale(Projectile.owner) * Fade;
			int count = (int)n + (Main.rand.NextFloat() < n % 1f ? 1 : 0);
			float k = FxSafety.Intensity(Projectile.owner, Projectile.Center, 120f);
			for (int i = 0; i < count; i++) {
				float a = Main.rand.NextFloat(MathHelper.TwoPi);
				FxParticles.Spawn(new FxParticle {
					Position = Projectile.Center + a.ToRotationVector2() * Main.rand.NextFloat(36f, 70f),
					Velocity = new Vector2(0f, -Main.rand.NextFloat(0.6f, 1.4f)),
					Drag = 0.99f,
					Scale = Main.rand.NextFloat(0.16f, 0.26f),
					ScaleEnd = 0.02f,
					Color = Color.Lerp(Main.rand.NextBool() ? Violet : Gold, Color.White, Main.rand.NextFloat(0.3f)),
					Glow = true,
					MaxLife = 50 + Main.rand.Next(30),
					Motion = FxMotion.Drift,
					Sprite = Main.rand.NextBool(3) ? FxSprite.Spark : FxSprite.Glow,
					Layer = FxLayer.BehindProjectiles,
					Intensity = k,
				});
			}
		}

		private void CastFx()
		{
			float k = FxSafety.Intensity(Projectile.owner, Projectile.Center, 120f);
			FxParticles.Burst(Projectile.Center, 56, 6f, Violet, 0.4f, 40, glow: true, FxLayer.BehindProjectiles, k);
			FxParticles.Burst(Projectile.Center, 30, 3.5f, Gold, 0.34f, 36, glow: true, FxLayer.BehindProjectiles, k);
			Terraria.Audio.SoundEngine.PlaySound(SoundID.Item4 with { Pitch = -0.3f, Volume = 0.8f }, Projectile.Center);
		}

		/// <summary>An enemy that hides: nearly see-through (alpha 100 or more), or a clone of the Lunatic Cultist.</summary>
		public static bool Hides(NPC npc) =>
			npc.active && !npc.friendly && !npc.townNPC && npc.lifeMax > 5 && !npc.IsABestiaryIconDummy && (npc.type == NPCID.CultistBossClone || npc.alpha >= HiddenAlpha);

		/// <summary>The marks go over the NPCs (and the players), so they are never hidden behind the thing they mark.</summary>
		public override void DrawBehind(int index, System.Collections.Generic.List<int> behindNPCsAndTiles, System.Collections.Generic.List<int> behindNPCs,
			System.Collections.Generic.List<int> behindProjectiles, System.Collections.Generic.List<int> overPlayers, System.Collections.Generic.List<int> overWiresUI) =>
			overPlayers.Add(index);

		public override bool PreDraw(ref Color lightColor)
		{
			if (!FxPrim.Ready || FxTextures.Runes == null || FxTextures.Spark == null)
				return false;
			float fade = Fade;
			float time = Main.GlobalTimeWrappedHourly;
			float k = FxSafety.MaxGlowOnEnemy * fade * FxSafety.TeammateScale(Projectile.owner); // the marks sit on enemies: the enemy cap applies; a teammate's marks are dimmed (M5 E: was missing)
			Vector2 c = Projectile.Center;
			SpriteBatch sb = Main.spriteBatch;
			foreach (NPC npc in Main.ActiveNPCs) {
				bool real = npc.type == NPCID.CultistBoss;
				if (!real && !Hides(npc))
					continue;
				if (MathF.Abs(npc.Center.X - c.X) > RangeX || MathF.Abs(npc.Center.Y - c.Y) > RangeY)
					continue;
				float r = Math.Max(npc.width, npc.height) * 0.65f + 6f;
				Color col = real ? Gold : Violet;
				float pulse = 0.7f + 0.3f * MathF.Sin(time * 5f + npc.whoAmI);
				Vector2 at = npc.Center - Main.screenPosition;
				int ring = FxQuality.Particles(8); // M5 E: the ring follows the effect tier (High = 8)
				for (int i = 0; i < ring; i++) {
					float a = time * (real ? 1.6f : -1.1f) + MathHelper.TwoPi * i / ring;
					sb.Draw(FxTextures.Spark, at + a.ToRotationVector2() * r, null, FxColor.Glow(col, k * 0.6f * pulse), a + MathHelper.PiOver2, FxTextures.Spark.Size() / 2f, real ? 0.55f : 0.4f, SpriteEffects.None, 0f);
				}
				// One rune over its head: the Cultist's own name (the same rune for every clone, a different one for the real one).
				Vector2 above = new Vector2(npc.Center.X, npc.Top.Y - 18f) - Main.screenPosition;
				sb.Draw(FxTextures.Runes, above, FxTextures.RuneFrame(real ? 6 : 2), FxColor.Glow(col, k * pulse), 0f, new Vector2(FxTextures.RuneSize / 2f), real ? 1.8f : 1.3f, SpriteEffects.None, 0f);
			}
			return false;
		}
	}
}
