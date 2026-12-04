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
	/// Form "射线" (M3-g5 / T2-G, m3-systems 5.2 H1): a beam from the caster's hand along the aim for
	/// <see cref="SpellBalance.RayLife"/> ticks, hitting every enemy on the line once per <see cref="SpellBalance.RayHitTicks"/> ticks
	/// (local immunity). Stops at the first solid block unless the sentence carries 相位. Area widens it. The owner keeps it
	/// pointed at the cursor (velocity = unit aim, synced every 6 ticks); every client computes the length from the
	/// same tiles, so nothing but the vanilla projectile sync is needed (客户端权威).
	/// Landing effects (dig, freeze water, ...) run once, at the beam's end point, when it dies.
	/// ai[0], ai[2] = spell code; localAI[0] = ticks lived; localAI[1] = beam length in pixels (each client's own).
	/// </summary>
	public sealed class GlyphRayProj : GlyphSpellProj
	{
		public override string LocalizationCategory => "M3G.Projectiles";
		public override string Texture => "ArcaneResonance/Content/Glyphs/GlyphRayStrip";

		private const int StripW = 32, StripH = 14;

		protected override void Defaults()
		{
			Projectile.width = 16;
			Projectile.height = 16;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 40;
			Projectile.tileCollide = false;
			Projectile.localNPCHitCooldown = SpellBalance.RayHitTicks;
		}

		private float Age => Projectile.localAI[0];

		private int Life => SpellBalance.RayLife(Code.Stage);

		private float HalfWidth => Scaled(Code, SpellBalance.RayWidth);

		private Vector2 Dir => Projectile.velocity.SafeNormalize(Vector2.UnitX * Owner.direction);

		private Vector2 Start => Owner.MountedCenter + Dir * 12f;

		private float Length => Projectile.localAI[1] > 0f ? Projectile.localAI[1] : SpellBalance.RayLength;

		private Vector2 End => Start + Dir * Length;

		protected override Vector2 LandPosition => End;

		public override void AI()
		{
			SpellCode code = Code;
			if (Projectile.localAI[0] == 0f)
				Projectile.timeLeft = Life;
			Projectile.localAI[0]++;
			CastFlashOnce();
			Player owner = Owner;
			if (!owner.active || owner.dead) {
				Projectile.Kill();
				return;
			}
			if (Projectile.owner == Main.myPlayer) {
				Vector2 aim = (Main.MouseWorld - owner.MountedCenter).SafeNormalize(Dir);
				if (Vector2.DistanceSquared(aim, Projectile.velocity) > 0.0004f) {
					Projectile.velocity = aim;
					if (Main.GameUpdateCount % 6 == 0)
						Projectile.netUpdate = true;
				}
			}
			Projectile.Center = owner.MountedCenter;
			Projectile.localAI[1] = Scan(Start, Dir, code.Chain.Has(GlyphId.Phase));
			var look = new SpellLook(code);
			look.AddLight(Start + Dir * Length * 0.5f, 0.6f * Fade);
			// keep the owner's arm pointing along the beam while it lives
			owner.ChangeDir(Dir.X >= 0f ? 1 : -1);
		}

		/// <summary>Length until the first solid block (8 px steps), or the full reach; <paramref name="phase"/> ignores blocks.</summary>
		private static float Scan(Vector2 from, Vector2 dir, bool phase)
		{
			if (phase)
				return SpellBalance.RayLength;
			for (float d = 8f; d < SpellBalance.RayLength; d += 8f) {
				Point p = (from + dir * d).ToTileCoordinates();
				if (!WorldGen.InWorld(p.X, p.Y, 4))
					return d;
				Tile t = Main.tile[p.X, p.Y];
				if (t.HasTile && !t.IsActuated && Main.tileSolid[t.TileType] && !Main.tileSolidTop[t.TileType])
					return d;
			}
			return SpellBalance.RayLength;
		}

		private float Fade => Math.Clamp(MathF.Min(Age / 4f, Projectile.timeLeft / 6f), 0f, 1f);

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			float point = 0f;
			return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), Start, End, HalfWidth * 2f, ref point);
		}

		protected override Vector2 PushOrigin => Start;

		protected override float HitMarkSize => 0.7f;

		protected override void OnLand(int timeLeft)
		{
			if (Projectile.owner != Main.myPlayer)
				return;
			Vector2 end = End;
			ApplyWorld(end, 1 + Code.Stage / 2, end.ToTileCoordinates());
			GlyphFx.HitMark(end, Code, Projectile.owner, 1f);
			SoundEngine.PlaySound(SoundID.Item10 with { Volume = 0.4f, Pitch = 0.2f }, end);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			if (!FxPrim.Ready)
				return false;
			SpellCode code = Code;
			var look = new SpellLook(code);
			Vector2 a = Start, b = End;
			float k = FxSafety.Intensity(Projectile.owner, (a + b) / 2f, Length) * Fade;
			float time = Age / 60f;
			float w = HalfWidth * (0.85f + 0.15f * MathF.Sin(Age * 0.9f));

			// M5 E (S3): three layers on High and Ultra, two on Low and Medium (the wide outer glow goes first). Count from FxQuality.TrailLength (3 -> 2/2/3/4), no own factor.
			bool outerGlow = FxQuality.TrailLength(3) >= 3;
			FxDraw.PrimsInsideProjectileDraw(() => {
				if (outerGlow)
					FxPrim.Beam(a, b, w * 2.4f, look.AccentGlow(k * 0.35f));
				FxPrim.Beam(a, b, w * 1.3f, look.Body(a, k * 0.8f));
				FxPrim.Beam(a, b, w * 0.5f, look.Core(k * 0.9f));
			});

			// The art strip (one seamless 32 px piece, tinted by the aspect) tiled along the beam.
			Texture2D tex = Terraria.GameContent.TextureAssets.Projectile[Type].Value;
			SpriteBatch sb = Main.spriteBatch;
			float rot = Dir.ToRotation();
			float scrollPx = (time * 160f) % StripW;
			Color tint = look.Core(k * 0.8f);
			float scaleY = w * 2f / StripH;
			for (float x = -scrollPx; x < Length; x += StripW) {
				float from = MathF.Max(0f, x);
				float to = MathF.Min(Length, x + StripW);
				int srcX = (int)(from - x);
				int srcW = (int)(to - from);
				if (srcW <= 0)
					continue;
				Vector2 at = a + Dir * from - Main.screenPosition;
				sb.Draw(tex, at, new Rectangle(srcX, 0, srcW, StripH), tint, rot, new Vector2(0f, StripH / 2f), new Vector2(1f, scaleY), SpriteEffects.None, 0f);
			}
			sb.Draw(FxTextures.Glow, a - Main.screenPosition, null, look.Core(k * 0.6f), 0f, FxTextures.Glow.Size() / 2f, 0.5f + 0.1f * code.Stage, SpriteEffects.None, 0f);
			if (FxQuality.Particles(2) >= 2) // the far-end glow: High and Ultra only
				sb.Draw(FxTextures.Glow, b - Main.screenPosition, null, look.AccentGlow(k * 0.5f), 0f, FxTextures.Glow.Size() / 2f, 0.4f + 0.1f * code.Stage, SpriteEffects.None, 0f);
			return false;
		}
	}
}
