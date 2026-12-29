using System;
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
	/// Form "环绕" (M3-g5 / T2-G, m3-systems 5.2 H1): 3 / 4 / 5 runes circling the caster for 3 / 4 / 5 s. One projectile owns
	/// all the runes: their positions are a pure function of its age (ticks), so every client draws and hit-tests the same
	/// ring from the vanilla-synced projectile alone (客户端权威). Each enemy can be hit once per
	/// <see cref="SpellBalance.OrbitHitTicks"/> ticks by any rune (local immunity); the sentence's damage is spread over
	/// life / interval hits. Area widens the ring.
	/// ai[0], ai[2] = spell code; localAI[0] = ticks lived.
	/// </summary>
	public sealed class GlyphOrbitProj : GlyphSpellProj
	{
		public override string LocalizationCategory => "M3G.Projectiles";
		public override string Texture => "ArcaneResonance/Content/Glyphs/GlyphOrbitRune";

		private const float RuneHit = 11f;
		/// <summary>Radians per tick, about one lap per 70 ticks.</summary>
		private const float Spin = 0.09f;

		protected override void Defaults()
		{
			Projectile.width = 24;
			Projectile.height = 24;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 120;
			Projectile.tileCollide = false;
			Projectile.localNPCHitCooldown = SpellBalance.OrbitHitTicks;
		}

		private float Age => Projectile.localAI[0];

		private float Fade => Math.Clamp(MathF.Min(Age / 12f, Projectile.timeLeft / 20f), 0f, 1f);

		private int Runes => SpellBalance.OrbitRunes(Code.Stage);

		/// <summary>The ring grows out to its radius over the first 12 ticks.</summary>
		private float Radius => Scaled(Code, SpellBalance.OrbitRadius) * Math.Clamp(Age / 12f, 0.2f, 1f);

		private Vector2 RunePos(int i)
		{
			// 用同步的弹幕编号错开同时召出的符文圈。
			float phase = Projectile.identity * 0.381966f % 1f;
			float a = Age * Spin + MathHelper.TwoPi * (i + phase) / Runes;
			return Owner.Center + a.ToRotationVector2() * Radius;
		}

		public override void AI()
		{
			SpellCode code = Code;
			if (Projectile.localAI[0] == 0f)
				Projectile.timeLeft = SpellBalance.OrbitLife(code.Stage);
			Projectile.localAI[0]++;
			CastFlashOnce();
			Player owner = Owner;
			if (!owner.active || owner.dead) {
				Projectile.Kill();
				return;
			}
			Projectile.Center = owner.Center;
			var look = new SpellLook(code);
			for (int i = 0; i < Runes; i++)
				look.AddLight(RunePos(i), 0.35f * Fade);
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			float reach = RuneHit + (Code.Chain.Has(GlyphId.Area) ? 6f : 0f);
			for (int i = 0; i < Runes; i++) {
				Vector2 c = RunePos(i);
				Vector2 near = new(Math.Clamp(c.X, targetHitbox.Left, targetHitbox.Right), Math.Clamp(c.Y, targetHitbox.Top, targetHitbox.Bottom));
				if (Vector2.DistanceSquared(near, c) <= reach * reach)
					return true;
			}
			return false;
		}

		protected override float HitMarkSize => 0.6f;

		protected override Vector2 LandPosition => Owner.Center;

		protected override void OnLand(int timeLeft)
		{
			if (Projectile.owner != Main.myPlayer)
				return;
			ApplyWorld(Owner.Center, 2 + Code.Stage / 2, Owner.Center.ToTileCoordinates());
			SoundEngine.PlaySound(SoundID.Item8 with { Volume = 0.3f, Pitch = 0.3f }, Owner.Center);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			if (!FxPrim.Ready)
				return false;
			SpellCode code = Code;
			var look = new SpellLook(code);
			Vector2 c = Owner.Center;
			float r = Radius;
			float k = FxSafety.Intensity(Projectile.owner, c, r) * Fade;
			int n = Runes;
			// M5 E (S3): every rune is always drawn (it is the hitbox); the comet tail and the glow under a rune are layers, so only the first
			// FxQuality.Particles(n) runes get them (all of them on High, fewer below).
			int layered = Math.Min(n, FxQuality.Particles(n));

			FxDraw.PrimsInsideProjectileDraw(() => {
				FxShapes.Ellipse(c, r, Vector2.One, 1.2f, look.AccentGlow(k * 0.35f));
				for (int i = 0; i < layered; i++) {
					// a short comet tail behind each rune
					Vector2 p = RunePos(i);
					Vector2 behind = c + (p - c).RotatedBy(-0.35f);
					FxPrim.Line(p, behind, 5f, look.Body(p, k * 0.8f), Color.Transparent);
				}
			});

			Texture2D tex = Terraria.GameContent.TextureAssets.Projectile[Type].Value;
			SpriteBatch sb = Main.spriteBatch;
			for (int i = 0; i < n; i++) {
				Vector2 p = RunePos(i) - Main.screenPosition;
				if (i < layered)
					sb.Draw(FxTextures.Glow, p, null, look.AccentGlow(k * 0.5f), 0f, FxTextures.Glow.Size() / 2f, 0.55f, SpriteEffects.None, 0f);
				sb.Draw(tex, p, null, look.Core(k * 0.95f), Age * 0.05f, tex.Size() / 2f, 1.1f, SpriteEffects.None, 0f);
			}
			return false;
		}
	}
}
