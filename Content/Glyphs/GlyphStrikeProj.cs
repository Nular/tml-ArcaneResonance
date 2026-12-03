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
	/// Form "落雷": a ground circle telegraphs for 0.4 s at the target, then a glyph bolt falls from the sky and hits
	/// everything within the blast radius. Everything is drawn behind NPCs so the bolt never hides an enemy.
	/// ai[1] = extra delay in ticks (staggered strikes of a charged cast).
	/// </summary>
	public sealed class GlyphStrikeProj : GlyphSpellProj
	{
		public const int Telegraph = 24;

		/// <summary>M2 Delay: the mark charges longer and the strike lands harder (damage set by the caster).</summary>
		private int TelegraphTicks => Telegraph + (Code.Chain.Has(GlyphId.Delay) ? SpellBalance.DelayTicks : 0);
		private const int HitTicks = 6;
		private const int AfterGlow = 14;
		private const float SkyHeight = 560f;
		private const float Squash = 0.38f;

		private static readonly MagicCircle Mark = new MagicCircle()
			.Ring(48f, 2.5f)
			.Runes(10, 40f, 0.8f, spin: 0.8f)
			.Ring(32f, 1.5f, alpha: 0.8f)
			.Star(5, 2, 30f, 1.5f, spin: -1.2f)
			.Ticks(20, 50f, 55f, 1f, spin: -0.5f, alpha: 0.7f);

		protected override void Defaults()
		{
			Projectile.width = 16;
			Projectile.height = 16;
			Projectile.penetrate = -1;
			Projectile.timeLeft = Telegraph + SpellBalance.DelayTicks + HitTicks + AfterGlow + 40; // kills itself at the end
			Projectile.tileCollide = false;
			Projectile.localNPCHitCooldown = -1;
		}

		/// <summary>Blast radius in pixels; the main strike is larger than the side strikes of a charged cast.</summary>
		private float Radius => Scaled(Code, 16f * (Code.Stage == 1 ? 3f : 2.5f + 0.5f * Code.Stage));

		/// <summary>Ticks since spawn minus the stagger delay; negative = still waiting.</summary>
		private float Phase => Projectile.localAI[0] - Projectile.ai[1];

		private bool Striking => Phase >= TelegraphTicks && Phase < TelegraphTicks + HitTicks;

		public override void AI()
		{
			CastFlashOnce();
			Projectile.localAI[0]++;
			Projectile.velocity = Vector2.Zero;
			SpellCode code = Code;
			var look = new SpellLook(code);
			float phase = Phase;

			if (phase == TelegraphTicks) {
				// M3-g3 (m3-glyph-combo 3.4): 落雷 counts its own landing as a hit for 触发, whether or not it actually
				// strikes an enemy there.
				if (code.Chain.Has(GlyphId.Trigger) && Projectile.owner == Main.myPlayer)
					GlyphPayloads.FireTrigger(Owner, Projectile.whoAmI, Projectile.Center, Vector2.UnitY);
				look.AddLight(Projectile.Center, 1.2f);
				if (!Main.dedServ) {
					SoundEngine.PlaySound(SoundID.Item94 with { Volume = 0.55f, Pitch = 0.1f * code.Stage }, Projectile.Center);
					float budget = FxSafety.ParticleScale(Projectile.owner);
					FxParticles.Burst(Projectile.Center, (int)(40 * budget), 6f, look.Main, 0.4f, 24, glow: true, FxLayer.BehindNPCs);
					FxParticles.Burst(Projectile.Center, (int)(20 * budget), 3f, look.Accent, 0.6f, 20, glow: true, FxLayer.BehindNPCs);
					GlyphFx.Ring(Projectile.Center, Radius * 1.6f, code, Projectile.owner, 20);
				}
				Point ground = (Projectile.Center + new Vector2(0f, 10f)).ToTileCoordinates();
				ApplyWorld(Projectile.Center, (int)(Radius / 16f), ground);
			}
			else if (phase > 0f && phase < TelegraphTicks) {
				look.AddLight(Projectile.Center, 0.3f * phase / TelegraphTicks);
				if (!Main.dedServ && Main.rand.NextFloat() < FxQuality.Particles(10) / 10f * FxSafety.ParticleScale(Projectile.owner)) {
					// Motes gather into the mark while it charges.
					FxParticles.Spawn(new FxParticle {
						Position = Projectile.Center + Main.rand.NextVector2CircularEdge(Radius * 1.5f, Radius * 1.5f * Squash),
						Anchor = Projectile.Center,
						Scale = 0.15f,
						ScaleEnd = 0.05f,
						Color = look.Main,
						Glow = true,
						MaxLife = 40,
						Motion = FxMotion.Converge,
						Sprite = FxSprite.Glow,
					});
				}
			}
			else if (phase > TelegraphTicks) {
				look.AddLight(Projectile.Center, 0.8f * MathF.Max(0f, 1f - (phase - TelegraphTicks) / (HitTicks + AfterGlow)));
			}
			if (phase >= TelegraphTicks + HitTicks + AfterGlow)
				Projectile.Kill();
		}

		public override bool? CanDamage() => Striking ? null : false;

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			Vector2 c = Projectile.Center;
			Vector2 near = new(Math.Clamp(c.X, targetHitbox.Left, targetHitbox.Right), Math.Clamp(c.Y, targetHitbox.Top, targetHitbox.Bottom));
			if (Vector2.DistanceSquared(near, c) <= Radius * Radius)
				return true;
			// The bolt column itself also hits.
			return targetHitbox.Left <= c.X + 10f && targetHitbox.Right >= c.X - 10f && targetHitbox.Bottom >= c.Y - SkyHeight && targetHitbox.Top <= c.Y;
		}

		protected override Vector2 PushOrigin => Projectile.Center;

		protected override float HitMarkSize => 1.2f;

		public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI)
		{
			behindNPCs.Add(index);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			float phase = Phase;
			if (!FxPrim.Ready || phase <= 0f)
				return false;
			SpellCode code = Code;
			var look = new SpellLook(code);
			Vector2 c = Projectile.Center;
			float r = Radius;
			float time = (float)Main.timeForVisualEffects / 60f;
			float charge = Math.Clamp(phase / TelegraphTicks, 0f, 1f);
			float after = phase < TelegraphTicks ? 0f : (phase - TelegraphTicks) / (HitTicks + AfterGlow);
			float fade = phase < TelegraphTicks ? 1f : 1f - after;
			float k = FxSafety.Intensity(Projectile.owner, c, r) * fade;
			var squash = new Vector2(1f, Squash);
			float scale = r / 48f;
			int seed = Projectile.identity * 31 + (int)Projectile.ai[1];

			FxDraw.PrimsInsideProjectileDraw(() => {
				Mark.DrawLines(c, time, scale * (0.7f + 0.3f * charge), charge, look.AccentGlow(k * 0.7f), squash);
				if (phase >= TelegraphTicks) {
					// Main bolt: jagged, bright core over a wide soft body; two short branches.
					float flicker = 0.75f + 0.25f * MathF.Sin(phase * 2.7f);
					Vector2 top = c - new Vector2(0f, SkyHeight);
					Span<Vector2> pts = stackalloc Vector2[17];
					FxShapes.Lightning(pts, top, c, 26f, seed + (int)(phase / 3f));
					FxPrim.Polyline(pts, false, t => 10f * (0.4f + 0.6f * t), _ => look.Glows ? look.Body(c, k * 0.8f * flicker) : look.AccentGlow(k * 0.7f * flicker));
					FxPrim.Polyline(pts, false, t => 3f, _ => look.Core(k * flicker));
					Span<Vector2> br = stackalloc Vector2[7];
					for (int b = 0; b < 2; b++) {
						Vector2 from = pts[6 + b * 5];
						Vector2 to = from + new Vector2((b == 0 ? -1 : 1) * 60f, 70f);
						FxShapes.Lightning(br, from, to, 12f, seed + 7 * b);
						FxPrim.Polyline(br, false, t => 3f * (1f - t), _ => look.AccentGlow(k * 0.6f * flicker));
					}
				}
			});

			SpriteBatch sb = Main.spriteBatch;
			Mark.DrawRunes(sb, c, time, scale * (0.7f + 0.3f * charge), charge, look.Core(k * 0.9f), squash);
			Vector2 s = c - Main.screenPosition;
			sb.Draw(FxTextures.Glow, s, null, look.Core(k * (phase >= TelegraphTicks ? 0.55f : 0.2f * charge)), 0f, FxTextures.Glow.Size() / 2f, new Vector2(r * 2.2f, r * 2.2f * Squash) / 64f, SpriteEffects.None, 0f);
			if (phase >= TelegraphTicks) {
				// Glyph runes of the chain stacked in the bolt.
				Span<GlyphId> g = stackalloc GlyphId[SpellChain.MaxLength];
				int n = code.Chain.Glyphs(g);
				for (int i = 0; i < n; i++) {
					Vector2 p = s - new Vector2(0f, 40f + 34f * i + 20f * after);
					GlyphRunes.Draw(sb, g[i], p, look.Core(k), 0f, 1.3f);
				}
				sb.Draw(FxTextures.Spark, s, null, look.Core(k), time * 5f, FxTextures.Spark.Size() / 2f, 2.2f * (1f - after * 0.6f), SpriteEffects.None, 0f);
			}
			return false;
		}
	}
}
