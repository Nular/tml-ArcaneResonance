using System;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>
	/// Enhancement "分裂": a shard released when a spell lands. Shards carry the chain's effects but never split or chain again
	/// (chosen-design 9). How many: <see cref="SpellBalance.ChildrenPerPrimary"/>, so a cast stays within 12 projectiles.
	/// </summary>
	public sealed class GlyphShardProj : GlyphSpellProj
	{
		private const float Speed = 8.5f;
		private const float Fan = 0.55f;

		private FxTrail trail;

		protected override void Defaults()
		{
			Projectile.width = 10;
			Projectile.height = 10;
			Projectile.penetrate = 1;
			Projectile.timeLeft = 50;
			Projectile.tileCollide = true;
			Projectile.extraUpdates = 1;
		}

		protected override bool Lands => false;

		/// <summary>Owner's client. Shards fan out around dir; damage is a share of the parent's.</summary>
		public static void Release(GlyphSpellProj parent, Vector2 at, Vector2 dir, SpellCode code)
		{
			Projectile p = parent.Projectile;
			int n = code.Children;
			int damage = Math.Max(1, (int)(p.damage * SpellBalance.SplitDamage));
			float baseAngle = dir.SafeNormalize(-Vector2.UnitY).ToRotation();
			SpellCode child = code.AsChild(0);
			// M3-g3: a shard still counts toward its release's Boss 10% ledger (m3-glyph-combo 6.1), even though it
			// never carries a sub-clause of its own (RegisterReleaseTag only, never Register) — it is a split
			// fragment, and 3.4's "分裂碎片...不触发" is exactly what leaving it unregistered-with-a-sub guarantees.
			bool hasTag = GlyphPayloads.TryGetReleaseTag(p.whoAmI, out uint tag);
			for (int i = 0; i < n; i++) {
				float a = baseAngle + (n == 1 ? 0f : (i - (n - 1) / 2f) * Fan);
				int who = SpawnFrom<GlyphShardProj>(p, at, a.ToRotationVector2() * Speed, damage, child);
				if (hasTag && who >= 0)
					GlyphPayloads.RegisterReleaseTag(who, tag);
			}
		}

		public override void AI()
		{
			SpellCode code = Code;
			var look = new SpellLook(code);
			Projectile.rotation = Projectile.velocity.ToRotation();
			if (code.Chain.Has(GlyphId.Seek) && Projectile.localAI[0]++ > 6f)
				Home(SpellBalance.SeekRange * 0.7f, SpellBalance.SeekTurn * 1.2f);
			else
				Projectile.velocity.Y += 0.06f;
			look.AddLight(Projectile.Center, 0.35f);
			if (Main.dedServ)
				return;
			trail ??= new FxTrail(10);
			trail.Push(Projectile.Center);
			if (Main.rand.NextFloat() < FxQuality.Particles(10) / 10f * FxSafety.ParticleScale(Projectile.owner) * 0.6f) {
				FxParticles.Spawn(new FxParticle {
					Position = Projectile.Center,
					Velocity = -Projectile.velocity * 0.1f + Main.rand.NextVector2Circular(0.6f, 0.6f),
					Drag = 0.92f,
					Scale = 0.18f,
					ScaleEnd = 0f,
					Color = look.Accent,
					Glow = true,
					MaxLife = 18,
					Motion = FxMotion.Drift,
					Sprite = FxSprite.Spark,
				});
			}
		}

		protected override float HitMarkSize => 0.6f;

		public override bool PreDraw(ref Color lightColor)
		{
			if (!FxPrim.Ready)
				return false;
			var look = new SpellLook(Code);
			Vector2 c = Projectile.Center;
			float k = FxSafety.Intensity(Projectile.owner, c, 12f);
			FxDraw.PrimsInsideProjectileDraw(() => {
				trail?.Draw(4f, look.Glows ? look.Body(c, k * 0.7f) : look.AccentGlow(k * 0.45f), Color.Transparent);
				trail?.Draw(1.5f, look.Core(k * 0.6f), Color.Transparent);
			});
			SpriteBatch sb = Main.spriteBatch;
			Vector2 s = c - Main.screenPosition;
			Texture2D tex = Terraria.GameContent.TextureAssets.Projectile[Type].Value;
			sb.Draw(tex, s, null, look.Body(c, k), Projectile.rotation, tex.Size() / 2f, 0.6f, SpriteEffects.None, 0f);
			sb.Draw(FxTextures.Spark, s, null, look.Core(k * 0.8f), Projectile.rotation, FxTextures.Spark.Size() / 2f, 0.4f, SpriteEffects.None, 0f);
			return false;
		}
	}
}
