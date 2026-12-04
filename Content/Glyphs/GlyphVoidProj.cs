using System;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>
	/// Form "虚步" (forbidden, M4 T2-B, m4-systems 2.2): a point of void shot toward the aim. Where it ends (30 tiles flown, a wall, or a hit) the caster steps to it:
	/// the landing spot must not be inside a block, else the caster does not move. The point still carries the sentence's effects and a form factor of 0.6.
	/// A second step while the chaos state of the first is running costs <see cref="SpellBalance.VoidStepChaosCost"/> of max life (never lethal), the rule of the vanilla chaos staff.
	/// The caster's client does the stepping (a player owns their position); the other clients get it as the vanilla teleport message, like the Rod of Discord's.
	/// </summary>
	public sealed class GlyphVoidProj : GlyphSpellProj
	{
		private FxTrail trail;

		protected override void Defaults()
		{
			Projectile.width = 12;
			Projectile.height = 12;
			Projectile.penetrate = 1;
			Projectile.timeLeft = (int)(SpellBalance.VoidStepRange / SpellBalance.VoidStepSpeed);
			Projectile.tileCollide = true;
		}

		protected override float HitMarkSize => 0.8f;

		public override void AI()
		{
			CastFlashOnce();
			SpellCode code = Code;
			var look = new SpellLook(code);
			Projectile.rotation += 0.3f;
			look.AddLight(Projectile.Center, 0.4f);
			if (Main.dedServ)
				return;
			trail ??= new FxTrail(12);
			trail.Push(Projectile.Center);
			if (Main.rand.NextFloat() < FxQuality.Particles(10) / 10f * FxSafety.ParticleScale(Projectile.owner)) {
				FxParticles.Spawn(new FxParticle {
					Position = Projectile.Center + Main.rand.NextVector2Circular(6f, 6f),
					Velocity = Main.rand.NextVector2Circular(0.8f, 0.8f),
					Drag = 0.92f,
					Scale = Main.rand.NextFloat(0.12f, 0.24f),
					ScaleEnd = 0f,
					Color = Main.rand.NextBool(3) ? look.Accent : look.Main,
					Glow = true,
					MaxLife = 20,
					Motion = FxMotion.Drift,
					Sprite = FxSprite.Glow,
				});
			}
		}

		/// <summary>Owner side, when the point ends (OnKill reaches here through <see cref="GlyphSpellProj.OnLand"/>).</summary>
		protected override void OnLand(int timeLeft)
		{
			if (Projectile.owner != Main.myPlayer)
				return;
			Player owner = Owner;
			if (owner.dead || !owner.active)
				return;
			Vector2 dir = Projectile.velocity.SafeNormalize(Vector2.UnitX * owner.direction);
			// The point may be stopped inside a block's edge: walk back along its path until the player's box fits (at most 8 steps of half a tile).
			Vector2 spot = Projectile.Center;
			bool found = false;
			for (int i = 0; i < 8; i++) {
				Vector2 topLeft = spot - owner.Size / 2f;
				if (!Collision.SolidCollision(topLeft, owner.width, owner.height) && Terraria.ModLoader.CombinedHooks.CanBeTeleportedTo(owner, topLeft, (int)(spot.X / 16f), (int)(spot.Y / 16f), "GlyphVoidStep")) {
					found = true;
					spot = topLeft;
					break;
				}
				spot -= dir * 8f;
			}
			if (!found || Vector2.Distance(owner.Center, spot + owner.Size / 2f) > SpellBalance.VoidStepRange + 64f)
				return;
			Vector2 from = owner.Center;
			if (owner.chaosState) {
				// Chaos staff rule: a step during the chaos state of the last one costs life. Never lethal here (no forbidden glyph kills its own caster).
				int cost = Math.Min(Math.Max(1, (int)(owner.statLifeMax2 * SpellBalance.VoidStepChaosCost)), Math.Max(0, owner.statLife - 1));
				owner.statLife -= cost;
				owner.netLife = true;
				if (cost > 0)
					CombatText.NewText(owner.Hitbox, new Color(190, 60, 80), -cost);
			}
			owner.Teleport(spot, 1);
			if (Main.netMode == NetmodeID.MultiplayerClient)
				NetMessage.SendData(MessageID.TeleportEntity, -1, -1, null, 0, owner.whoAmI, spot.X, spot.Y, 1);
			owner.velocity = Vector2.Zero;
			owner.AddBuff(BuffID.ChaosState, SpellBalance.VoidStepChaosTicks);
			var look = new SpellLook(Code);
			SoundEngine.PlaySound(SoundID.Item8 with { Volume = 0.6f, Pitch = -0.3f }, from);
			FxParticles.Burst(from, 30, 5f, look.Main, 0.4f, 22, glow: true, FxLayer.BehindProjectiles);
			FxParticles.Burst(owner.Center, 30, 5f, look.Accent, 0.4f, 22, glow: true, FxLayer.BehindProjectiles);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			if (!FxPrim.Ready)
				return false;
			var look = new SpellLook(Code);
			Vector2 c = Projectile.Center;
			float k = FxSafety.Intensity(Projectile.owner, c, 16f);
			FxDraw.PrimsInsideProjectileDraw(() => {
				trail?.Draw(7f, look.AccentGlow(k * 0.55f), Color.Transparent);
				trail?.Draw(2f, look.Core(k * 0.7f), Color.Transparent);
			});
			SpriteBatch sb = Main.spriteBatch;
			Vector2 s = c - Main.screenPosition;
			sb.Draw(FxTextures.Glow, s, null, look.AccentGlow(k * 0.6f), 0f, FxTextures.Glow.Size() / 2f, 0.7f, SpriteEffects.None, 0f);
			// M4 T4: the art session's void point (VoidDotProj 16x16: dark core, bright violet ring) instead of the rune, so it reads on a dark background too.
			Texture2D dot = GlyphFxArt.VoidDot;
			sb.Draw(dot, s, null, Color.White * Math.Min(1f, k * 1.2f), Projectile.rotation, dot.Size() / 2f, 1f, SpriteEffects.None, 0f);
			return false;
		}
	}
}
