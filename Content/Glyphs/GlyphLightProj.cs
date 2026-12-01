using System.Collections.Generic;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>
	/// Effect "辉光" world use: a floating light glyph where the spell landed, 15 / 20 / 25 s, one per player.
	/// Drawn behind NPCs; lights the area like a strong torch. No damage.
	/// </summary>
	public sealed class GlyphLightProj : GlyphSpellProj
	{
		private static readonly MagicCircle Circle = new MagicCircle()
			.Ring(18f, 1.4f)
			.Star(6, 2, 15f, 1.1f, spin: 0.8f)
			.Runes(6, 24f, 0.55f, spin: -0.5f)
			.Ticks(16, 27f, 30f, 1f, spin: 0.3f, alpha: 0.6f);

		protected override void Defaults()
		{
			Projectile.width = 16;
			Projectile.height = 16;
			Projectile.friendly = false;
			Projectile.penetrate = -1;
			Projectile.timeLeft = SpellBalance.LightOrbTicks(1);
			Projectile.tileCollide = false;
		}

		public override bool? CanDamage() => false;

		protected override bool Lands => false;

		/// <summary>Owner's client: replaces the owner's previous light glyph.</summary>
		public static void Place(GlyphSpellProj parent, Vector2 at, SpellCode code)
		{
			int type = Terraria.ModLoader.ModContent.ProjectileType<GlyphLightProj>();
			foreach (Projectile p in Main.ActiveProjectiles) {
				if (p.owner == parent.Projectile.owner && p.type == type)
					p.Kill();
			}
			SpawnFrom<GlyphLightProj>(parent.Projectile, at - new Vector2(0f, 24f), Vector2.Zero, 0, code.AsChild(0));
		}

		public override void AI()
		{
			if (Projectile.localAI[1] == 0f) {
				Projectile.timeLeft = SpellBalance.LightOrbTicks(Code.Stage);
				Projectile.localAI[1] = Projectile.timeLeft + 1;
			}
			Projectile.velocity = Vector2.Zero;
			float fade = MathHelper.Clamp(Projectile.timeLeft / 60f, 0f, 1f);
			var look = new SpellLook(Code);
			Lighting.AddLight(Projectile.Center, Color.Lerp(look.Main, Color.White, 0.5f).ToVector3() * 1.1f * fade);
			if (!Main.dedServ && Main.rand.NextFloat() < FxQuality.Particles(10) / 10f * 0.3f * fade) {
				FxParticles.Spawn(new FxParticle {
					Anchor = Projectile.Center,
					Angle = Main.rand.NextFloat(MathHelper.TwoPi),
					AngularSpeed = 0.03f,
					Radius = 30f,
					RadiusSpeed = 0.15f,
					Squash = Vector2.One,
					Scale = 0.14f,
					ScaleEnd = 0f,
					Color = look.Main,
					Glow = true,
					MaxLife = 50,
					Motion = FxMotion.Orbit,
					Sprite = FxSprite.Glow,
				});
			}
		}

		public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI)
		{
			behindNPCs.Add(index);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			if (!FxPrim.Ready)
				return false;
			var look = new SpellLook(Code);
			Vector2 c = Projectile.Center + new Vector2(0f, System.MathF.Sin((float)Main.timeForVisualEffects / 40f) * 3f);
			float fade = MathHelper.Clamp(Projectile.timeLeft / 60f, 0f, 1f);
			float k = FxSafety.Intensity(Projectile.owner, c, 30f) * fade;
			float time = (float)Main.timeForVisualEffects / 60f;
			FxDraw.PrimsInsideProjectileDraw(() => Circle.DrawLines(c, time, 1f, 1f, look.AccentGlow(k * 0.55f), Vector2.One));
			SpriteBatch sb = Main.spriteBatch;
			Circle.DrawRunes(sb, c, time, 1f, 1f, look.Core(k * 0.7f), Vector2.One);
			Vector2 s = c - Main.screenPosition;
			sb.Draw(FxTextures.Glow, s, null, look.Core(k * 0.55f), 0f, FxTextures.Glow.Size() / 2f, 0.7f, SpriteEffects.None, 0f);
			GlyphRunes.Draw(sb, GlyphId.Light, s, look.Core(k), 0f, 1f);
			return false;
		}
	}
}
