using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>
	/// Form "星蚀" (forbidden, M4 T2-B, m4-systems 2.2): a column of eclipse light stands on the ground under the cursor for 3 s and hits everything within 4 tiles of it
	/// every 20 ticks (9 hits, the sentence's total divided by 9). It rises for 0.4 s first. One per player at a time (a new one replaces the old).
	/// localAI[0] = age (every client).
	/// </summary>
	public sealed class GlyphEclipseProj : GlyphSpellProj
	{
		private const float Squash = 0.38f;

		private static readonly MagicCircle Base = new MagicCircle()
			.Ring(64f, 2.5f)
			.Ring(58f, 1.2f, alpha: 0.7f)
			.Runes(10, 52f, 0.8f, spin: 0.4f)
			.Star(6, 2, 44f, 1.5f, spin: -0.3f)
			.Polygon(3, 30f, 1.3f, spin: 0.8f)
			.Polygon(3, 30f, 1.3f, spin: 0.8f, phase: MathHelper.Pi)
			.Ring(10f, 1.3f);

		protected override void Defaults()
		{
			Projectile.width = 16;
			Projectile.height = 16;
			Projectile.penetrate = -1;
			Projectile.timeLeft = SpellBalance.EclipseArm + SpellBalance.EclipseLife + 30;
			Projectile.tileCollide = false;
			Projectile.localNPCHitCooldown = SpellBalance.EclipseHitTicks;
		}

		private float Age => Projectile.localAI[0];

		private bool Standing => Age >= SpellBalance.EclipseArm && Age < SpellBalance.EclipseArm + SpellBalance.EclipseLife;

		protected override Vector2 PushOrigin => Projectile.Center;

		protected override float HitMarkSize => 0.9f;

		public override bool? CanDamage() => Standing ? null : false;

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			// The column and the circle at its foot: 8 tiles wide, from the ground up the height of the column.
			Vector2 c = Projectile.Center;
			var area = new Rectangle((int)(c.X - SpellBalance.EclipseRadius), (int)(c.Y - SpellBalance.EclipseHeight), (int)(SpellBalance.EclipseRadius * 2f), (int)(SpellBalance.EclipseHeight + 24f));
			return area.Intersects(targetHitbox);
		}

		public override void AI()
		{
			CastFlashOnce();
			Projectile.localAI[0]++;
			Projectile.velocity = Vector2.Zero;
			SpellCode code = Code;
			var look = new SpellLook(code);
			look.AddLight(Projectile.Center - new Vector2(0f, 60f), Standing ? 1f : 0.4f);
			if (Age == SpellBalance.EclipseArm) {
				if (Projectile.owner == Main.myPlayer)
					ApplyWorld(Projectile.Center, 4, (Projectile.Center + new Vector2(0f, 8f)).ToTileCoordinates());
				if (!Main.dedServ) {
					SoundEngine.PlaySound(SoundID.Item122 with { Volume = 0.6f, Pitch = -0.4f }, Projectile.Center);
					FxParticles.Burst(Projectile.Center, (int)(40 * FxSafety.ParticleScale(Projectile.owner)), 6f, look.Main, 0.4f, 28, glow: true, FxLayer.BehindProjectiles);
				}
			}
			if (Standing && Age % SpellBalance.EclipseHitTicks == 0f && !Main.dedServ)
				GlyphFx.Ring(Projectile.Center, SpellBalance.EclipseRadius * 1.3f, code, Projectile.owner, 16);
			if (!Main.dedServ && Standing && Main.rand.NextFloat() < FxQuality.Particles(10) / 10f * FxSafety.ParticleScale(Projectile.owner)) {
				FxParticles.Spawn(new FxParticle {
					Position = Projectile.Center + new Vector2(Main.rand.NextFloat(-SpellBalance.EclipseRadius, SpellBalance.EclipseRadius) * 0.7f, 0f),
					Velocity = new Vector2(Main.rand.NextFloat(-0.4f, 0.4f), -Main.rand.NextFloat(2f, 5f)),
					Drag = 0.97f,
					Scale = Main.rand.NextFloat(0.16f, 0.3f),
					ScaleEnd = 0f,
					Color = Main.rand.NextBool(3) ? Color.White : look.Main,
					Glow = true,
					MaxLife = 34,
					Motion = FxMotion.Drift,
					Sprite = Main.rand.NextBool(2) ? FxSprite.Spark : FxSprite.Glow,
				});
			}
			if (Age >= SpellBalance.EclipseArm + SpellBalance.EclipseLife + 12)
				Projectile.Kill();
		}

		public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI)
		{
			behindNPCs.Add(index);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			if (!FxPrim.Ready)
				return false;
			SpellCode code = Code;
			var look = new SpellLook(code);
			Vector2 c = Projectile.Center;
			float age = Age;
			float rise = Math.Clamp(age / SpellBalance.EclipseArm, 0f, 1f);
			float fade = Math.Clamp((SpellBalance.EclipseArm + SpellBalance.EclipseLife + 12 - age) / 12f, 0f, 1f);
			float k = FxSafety.Intensity(Projectile.owner, c, SpellBalance.EclipseHeight) * fade;
			float time = (float)Main.timeForVisualEffects / 60f;
			var squash = new Vector2(1f, Squash);
			float beat = Standing ? 0.75f + 0.25f * MathF.Sin(age * 0.5f) : 0.3f * rise;
			float h = SpellBalance.EclipseHeight * rise;
			float w = SpellBalance.EclipseRadius * 0.6f;
			FxDraw.PrimsInsideProjectileDraw(() => {
				Base.DrawLines(c, time, 1f, rise, look.Glows ? look.Body(c, k * 0.8f) : look.AccentGlow(k * 0.7f), squash);
				FxPrim.Beam(c, c - new Vector2(0f, h), w * 1.8f * beat, look.AccentGlow(k * 0.2f));
				FxPrim.Beam(c, c - new Vector2(0f, h), w * 0.9f * beat, look.AccentGlow(k * 0.4f));
				FxPrim.Beam(c, c - new Vector2(0f, h), w * 0.3f, look.Core(k * 0.8f * beat));
			});
			SpriteBatch sb = Main.spriteBatch;
			Base.DrawRunes(sb, c, time, 1f, rise, look.Core(k * 0.9f), squash);
			// M4 T4: the art session's column (EclipsePillar 24x96, repeats every 16 px vertically) stacked from the foot up to the height h, stretched to the beam width.
			Texture2D col = GlyphFxArt.Pillar;
			float colWidth = w * 1.6f * (0.9f + 0.1f * beat);
			for (float y = 0f; y < h; y += col.Height) {
				int seg = (int)Math.Min(col.Height, h - y);
				if (seg <= 0)
					break;
				Vector2 at = c - Main.screenPosition + new Vector2(-colWidth / 2f, -y - seg);
				sb.Draw(col, at, new Rectangle(0, col.Height - seg, col.Width, seg), Color.White * Math.Min(1f, k * 0.9f), 0f, Vector2.Zero, new Vector2(colWidth / col.Width, 1f), SpriteEffects.None, 0f);
			}
			// The eclipse itself: a dark disc ringed by light at the top of the column.
			Vector2 top = c - new Vector2(0f, h);
			sb.Draw(FxTextures.Glow, top - Main.screenPosition, null, look.AccentGlow(k * 0.7f * beat), 0f, FxTextures.Glow.Size() / 2f, 1.5f * rise, SpriteEffects.None, 0f);
			sb.Draw(FxTextures.Glow, top - Main.screenPosition, null, look.Core(k * 0.9f), 0f, FxTextures.Glow.Size() / 2f, 0.5f * rise, SpriteEffects.None, 0f);
			GlyphRunes.Draw(sb, GlyphId.Eclipse, top - Main.screenPosition, look.Core(k), time, 1.3f * rise);
			return false;
		}
	}
}
