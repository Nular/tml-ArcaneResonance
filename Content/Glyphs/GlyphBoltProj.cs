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
	/// Form "投射": a glyph bolt. Textured head (lit or glowing by aspect) inside a spinning hexagram,
	/// a tapered trail, trailing motes. Dig mines the tile it hits; Freeze freezes water it flies through.
	/// ai[2] = water tiles already frozen.
	/// </summary>
	public sealed class GlyphBoltProj : GlyphSpellProj
	{
		public const float Speed = 11f;

		private static readonly MagicCircle Head = new MagicCircle()
			.Star(6, 2, 11f, 1.2f, spin: 4f)
			.Ring(13f, 1f, alpha: 0.7f);

		private FxTrail trail;

		protected override void Defaults()
		{
			Projectile.width = 14;
			Projectile.height = 14;
			Projectile.penetrate = 1;
			Projectile.timeLeft = 70;
			Projectile.tileCollide = true;
			Projectile.extraUpdates = 1;
		}

		private float Size => 0.85f + 0.15f * Code.Stage;

		public override void AI()
		{
			CastFlashOnce();
			SpellCode code = Code;
			var look = new SpellLook(code);
			Projectile.rotation = Projectile.velocity.ToRotation();
			look.AddLight(Projectile.Center, 0.55f);

			// Freeze: a bridge over the water the bolt passes through.
			if (code.Chain.Has(GlyphId.Freeze) && Projectile.owner == Main.myPlayer && InWater(Projectile.Center) && Projectile.ai[2] < SpellBalance.FreezeTiles(code.Stage))
				Projectile.ai[2] += GlyphWorld.FreezeWater(Owner, Projectile.Center, 1, SpellBalance.FreezeTiles(code.Stage) - (int)Projectile.ai[2]);

			if (Main.dedServ)
				return;
			trail ??= new FxTrail(18);
			trail.Push(Projectile.Center);

			float budget = FxSafety.ParticleScale(Projectile.owner);
			int motes = (int)(FxQuality.Particles(2 + code.Stage) * budget * 0.5f + Main.rand.NextFloat());
			for (int i = 0; i < motes; i++) {
				FxParticles.Spawn(new FxParticle {
					Position = Projectile.Center + Main.rand.NextVector2Circular(6f, 6f),
					Velocity = -Projectile.velocity * 0.15f + Main.rand.NextVector2Circular(0.8f, 0.8f),
					Drag = 0.93f,
					Scale = Main.rand.NextFloat(0.18f, 0.3f) * Size,
					ScaleEnd = 0f,
					Color = Main.rand.NextBool(3) ? look.Accent : look.Main,
					Glow = true,
					MaxLife = 24,
					Motion = FxMotion.Drift,
					Sprite = Main.rand.NextBool(3) ? FxSprite.Spark : FxSprite.Glow,
					Layer = FxLayer.BehindProjectiles,
				});
			}
		}

		private static bool InWater(Vector2 world)
		{
			Point p = world.ToTileCoordinates();
			if (!WorldGen.InWorld(p.X, p.Y, 10))
				return false;
			Tile t = Main.tile[p.X, p.Y];
			return t.LiquidAmount > 0 && t.LiquidType == LiquidID.Water;
		}

		public override bool OnTileCollide(Vector2 oldVelocity)
		{
			Point tile = (Projectile.Center + oldVelocity.SafeNormalize(Vector2.Zero) * 12f).ToTileCoordinates();
			ApplyWorld(Projectile.Center, 1 + Code.Stage / 2, tile);
			return true;
		}

		public override void OnKill(int timeLeft)
		{
			SpellCode code = Code;
			GlyphFx.HitMark(Projectile.Center, code, Projectile.owner, 0.8f + 0.2f * code.Stage);
			SoundEngine.PlaySound(SoundID.Item10 with { Volume = 0.5f, Pitch = 0.3f }, Projectile.Center);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			if (!FxPrim.Ready)
				return false;
			SpellCode code = Code;
			var look = new SpellLook(code);
			Vector2 c = Projectile.Center;
			float k = FxSafety.Intensity(Projectile.owner, c, 20f);
			float time = (float)Main.timeForVisualEffects / 60f;
			float size = Size;

			FxDraw.PrimsInsideProjectileDraw(() => {
				trail?.Draw(7f * size, look.Glows ? look.Body(c, k * 0.8f) : look.AccentGlow(k * 0.45f), Color.Transparent);
				trail?.Draw(2.5f * size, look.Core(k * 0.7f), Color.Transparent);
				Head.DrawLines(c, time + Projectile.whoAmI, size, 1f, look.AccentGlow(k * 0.6f), Vector2.One);
			});

			SpriteBatch sb = Main.spriteBatch;
			Vector2 s = c - Main.screenPosition;
			Texture2D tex = Terraria.GameContent.TextureAssets.Projectile[Type].Value;
			sb.Draw(FxTextures.Glow, s, null, look.Core(k * 0.35f), 0f, FxTextures.Glow.Size() / 2f, 0.55f * size, SpriteEffects.None, 0f);
			// Body: placeholder shard sprite, lit for water / earth / air, glowing for fire / arcane.
			sb.Draw(tex, s, null, look.Body(c, k), Projectile.rotation, tex.Size() / 2f, size, SpriteEffects.None, 0f);
			sb.Draw(FxTextures.Spark, s, null, look.Core(k * 0.9f), time * 6f, FxTextures.Spark.Size() / 2f, 0.55f * size, SpriteEffects.None, 0f);
			return false;
		}
	}
}
