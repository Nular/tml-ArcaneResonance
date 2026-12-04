using System;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Configs;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>
	/// Form "召唤" (M3-g5 / T2-G, m3-glyph-combo 2.3, m3-systems 5.2 H3, 使灵): a small spirit that floats beside the caster for
	/// <see cref="SpellBalance.FamiliarLife"/> ticks and, every <see cref="SpellBalance.FamiliarInterval"/> ticks, throws a plain
	/// 投射 carrying the sentence's own effects at the nearest enemy. The projectile's own damage is already one shot's share
	/// (the sentence's total / <see cref="SpellBalance.FamiliarShots"/>), so the whole lifetime adds up to the sentence's damage,
	/// the same budget rule as the self aura. It does not hit anything itself.
	/// Only the owner's client spawns the shots (ordinary bolts, synced by vanilla); the spirit's own position is a pure function of
	/// the owner's and its age, so other clients draw it from the synced projectile alone. One per player. The bolts register with
	/// the release's ledger tag, so they count toward the 10% Boss cap and the world-use totals.
	/// ai[0], ai[2] = spell code; localAI[0] = ticks lived. Sprite: 4 frames of 28x32 with a 2 px gap (stride 34).
	/// </summary>
	public sealed class GlyphFamiliarProj : GlyphSpellProj
	{
		public override string LocalizationCategory => "M3G.Projectiles";
		public override string Texture => "ArcaneResonance/Content/Glyphs/GlyphFamiliar";

		private const int FrameW = 28, FrameH = 32, FrameStride = 34, Frames = 4;

		protected override void Defaults()
		{
			Projectile.width = 24;
			Projectile.height = 24;
			Projectile.friendly = false;
			Projectile.penetrate = -1;
			Projectile.timeLeft = SpellBalance.FamiliarLife;
			Projectile.tileCollide = false;
		}

		public override bool? CanDamage() => false;

		/// <summary>The spirit is a helper, not a spell landing: no <see cref="SpellEvents.SpellLanded"/>.</summary>
		protected override bool Lands => false;

		private float Age => Projectile.localAI[0];

		private float Fade => Math.Clamp(MathF.Min(Age / 12f, Projectile.timeLeft / 20f), 0f, 1f);

		/// <summary>Where the spirit hovers: behind the caster's shoulder, bobbing.</summary>
		private Vector2 HoverSpot => Owner.Center + new Vector2(-Owner.direction * 34f, -46f + 5f * MathF.Sin(Age * 0.08f));

		public override void AI()
		{
			SpellCode code = Code;
			if (Projectile.localAI[0] == 0f) {
				Projectile.timeLeft = SpellBalance.FamiliarLife;
				Projectile.Center = HoverSpot;
			}
			Projectile.localAI[0]++;
			CastFlashOnce();
			Player owner = Owner;
			if (!owner.active || owner.dead) {
				Projectile.Kill();
				return;
			}
			Projectile.Center = Vector2.Lerp(Projectile.Center, HoverSpot, 0.12f);
			var look = new SpellLook(code);
			look.AddLight(Projectile.Center, 0.4f * Fade);

			int age = (int)Age;
			if (Projectile.owner == Main.myPlayer && age >= 20 && (age - 20) % SpellBalance.FamiliarInterval == 0)
				Shoot(code);
		}

		/// <summary>The bolt chain a shot carries: 投射 plus every modifier of the sentence that a bolt can use (everything 召唤 may hold is valid on a bolt).</summary>
		private static SpellChain ShotChain(SpellChain c)
		{
			var shot = new SpellChain(GlyphId.Bolt, c.EffectA, c.EffectB, c.EffectC);
			return shot.IsValid ? shot : new SpellChain(GlyphId.Bolt);
		}

		private void Shoot(SpellCode code)
		{
			NPC target = null;
			float best = SpellBalance.FamiliarRange * SpellBalance.FamiliarRange;
			foreach (NPC n in Main.ActiveNPCs) {
				if (!n.CanBeChasedBy(Projectile))
					continue;
				float d = Vector2.DistanceSquared(n.Center, Projectile.Center);
				if (d < best && Collision.CanHitLine(Projectile.Center, 1, 1, n.position, n.width, n.height)) {
					best = d;
					target = n;
				}
			}
			if (target == null)
				return;
			// Same cap the sub-clauses obey: not past the live limit of the design or the server's setting.
			int liveCap = Math.Min(SpellBalance.MaxLiveProjectilesPerPlayer, Math.Max(1, ArcaneServerConfig.Instance.MaxProjectilesPerPlayer));
			if (Owner.Casting().LiveModProjectiles() >= liveCap)
				return;
			SpellChain chain = ShotChain(code.Chain);
			var shotCode = new SpellCode(chain, code.Stage, code.ColorAspect, lead: false, children: 0, child: true);
			Vector2 dir = (target.Center - Projectile.Center).SafeNormalize(Vector2.UnitX);
			int who = SpawnFrom<GlyphBoltProj>(Projectile, Projectile.Center, dir * GlyphBoltProj.Speed * SpellBalance.SpeedFactor(chain), Projectile.damage, shotCode);
			if (who >= 0 && who < Main.maxProjectiles && GlyphPayloads.TryGetReleaseTag(Projectile.whoAmI, out uint tag))
				GlyphPayloads.RegisterReleaseTag(who, tag);
			if (!Main.dedServ)
				SoundEngine.PlaySound(SoundID.Item8 with { Volume = 0.25f, Pitch = 0.5f }, Projectile.Center);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			if (!FxPrim.Ready)
				return false;
			SpellCode code = Code;
			var look = new SpellLook(code);
			Vector2 c = Projectile.Center;
			float k = FxSafety.Intensity(Projectile.owner, c, 30f) * Fade;
			Texture2D tex = Terraria.GameContent.TextureAssets.Projectile[Type].Value;
			SpriteBatch sb = Main.spriteBatch;
			int frame = (int)(Age / 6f) % Frames;
			var src = new Rectangle(0, frame * FrameStride, FrameW, FrameH);
			sb.Draw(FxTextures.Glow, c - Main.screenPosition, null, look.AccentGlow(k * 0.45f), 0f, FxTextures.Glow.Size() / 2f, 0.9f, SpriteEffects.None, 0f);
			SpriteEffects flip = Owner.direction >= 0 ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
			sb.Draw(tex, c - Main.screenPosition, src, Color.White * Fade, 0f, new Vector2(FrameW / 2f, FrameH / 2f), 1f, flip, 0f);
			return false;
		}
	}
}
