using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>
	/// Effect "治疗" for teammates: a mote flies from the landing point to an ally (same team, within 25 tiles) and heals them
	/// on their own client, from their own budget (7.4 regen cap). Like the vanilla Spectre heal. ai[1] = target player.
	/// </summary>
	public sealed class GlyphHealProj : GlyphSpellProj
	{
		private const int MaxAllies = 2;
		private const float Range = 16f * 25f;

		protected override void Defaults()
		{
			Projectile.width = 10;
			Projectile.height = 10;
			Projectile.friendly = false;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 180;
			Projectile.tileCollide = false;
		}

		public override bool? CanDamage() => false;

		protected override bool Lands => false;

		/// <summary>Owner's client.</summary>
		public static void SendToAllies(GlyphSpellProj parent, Vector2 at, int stage)
		{
			Projectile p = parent.Projectile;
			Player owner = Main.player[p.owner];
			if (owner.team == 0)
				return;
			int sent = 0;
			SpellCode code = parent.Code.AsChild(0);
			foreach (Player ally in Main.ActivePlayers) {
				if (sent >= MaxAllies)
					break;
				if (ally.whoAmI == owner.whoAmI || ally.dead || ally.team != owner.team || Vector2.Distance(ally.Center, at) > Range)
					continue;
				SpawnFrom<GlyphHealProj>(p, at, new Vector2(0f, -3f), 0, code, ally.whoAmI);
				sent++;
			}
		}

		public override void AI()
		{
			Player t = Main.player[(int)Projectile.ai[1] & 255];
			if (!t.active || t.dead) {
				Projectile.Kill();
				return;
			}
			Vector2 to = t.Center - Projectile.Center;
			if (to.Length() < 20f) {
				if (t.whoAmI == Main.myPlayer)
					t.Glyphs().BudgetHeal(SpellBalance.HealAmount(Code.Stage));
				Projectile.Kill();
				return;
			}
			Projectile.velocity = Vector2.Lerp(Projectile.velocity, to.SafeNormalize(Vector2.Zero) * 9f, 0.08f);
			var look = new SpellLook(Code);
			look.AddLight(Projectile.Center, 0.4f);
			if (!Main.dedServ && Main.rand.NextBool(2)) {
				FxParticles.Spawn(new FxParticle {
					Position = Projectile.Center + Main.rand.NextVector2Circular(4f, 4f),
					Velocity = Main.rand.NextVector2Circular(0.5f, 0.5f),
					Drag = 0.94f,
					Scale = 0.16f,
					ScaleEnd = 0f,
					Color = look.Main,
					Glow = true,
					MaxLife = 20,
					Motion = FxMotion.Drift,
					Sprite = FxSprite.Glow,
				});
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			var look = new SpellLook(Code);
			float k = FxSafety.Intensity(Projectile.owner, Projectile.Center, 10f);
			Vector2 s = Projectile.Center - Main.screenPosition;
			float time = (float)Main.timeForVisualEffects / 60f;
			SpriteBatch sb = Main.spriteBatch;
			sb.Draw(FxTextures.Glow, s, null, look.Core(k * 0.5f), 0f, FxTextures.Glow.Size() / 2f, 0.35f, SpriteEffects.None, 0f);
			sb.Draw(FxTextures.Spark, s, null, look.Core(k), time * 5f, FxTextures.Spark.Size() / 2f, 0.5f, SpriteEffects.None, 0f);
			GlyphRunes.Draw(sb, GlyphId.Heal, s, look.AccentGlow(k * 0.8f), 0f, 0.6f);
			return false;
		}
	}
}
