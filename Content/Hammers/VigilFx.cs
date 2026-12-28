using System;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Content.Glyphs;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;

namespace ArcaneResonance.Content.Hammers
{
	internal static class VigilFx
	{
		private static readonly Color Gold = new(255, 202, 109);
		private static readonly Color Blue = new(134, 240, 244);

		internal static void Wind(Vector2 at, bool slam)
		{
			if (!Main.dedServ)
				SoundEngine.PlaySound(SoundID.Item1 with { Pitch = slam ? -0.53f : -0.16f, Volume = slam ? 0.75f : 0.5f }, at);
		}

		internal static void Impact(Vector2 at, int dir, bool slam, bool stone, int owner)
		{
			if (Main.dedServ)
				return;
			var hit = stone ? SoundID.Dig : SoundID.DD2_MonkStaffGroundImpact;
			if (slam)
				SoundEngine.PlaySound(SoundID.DD2_OgreGroundPound with { Pitch = 0.14f, Volume = 0.38f }, at);
			SoundEngine.PlaySound(hit with { Pitch = slam ? -0.47f : -0.14f, Volume = slam ? 0.85f : 0.57f }, at);
			float intensity = FxSafety.Intensity(owner, at, 38) * FxSafety.FlashScale;
			int count = (int)((slam ? 16 : 9) * FxSafety.ParticleScale(owner));
			FxParticles.Burst(at, count, slam ? 5 : 3, stone ? Gold : Blue, 0.42f, 10, intensity: intensity);
			for (int i = 0; i < FxQuality.Particles(count / 2); i++) {
				var speed = new Vector2(dir * Main.rand.NextFloat(-1, 4), Main.rand.NextFloat(-4, -1));
				var d = Dust.NewDustPerfect(at, DustID.GoldFlame, speed, 120, Gold, 0.85f);
				d.noLight = true;
				d.scale *= intensity;
			}
		}

		internal static void Bell(Vector2 at, int owner)
		{
			if (Main.dedServ)
				return;
			SoundEngine.PlaySound(SoundID.Item35 with { Pitch = -0.36f, Volume = 0.85f }, at);
			FxParticles.Burst(at, (int)(22 * FxSafety.ParticleScale(owner)), 4f, Gold, 0.55f, 23,
				intensity: FxSafety.Intensity(owner, at, 60));
		}

		private static void Line(Vector2 a, Vector2 b, Color color, float width)
		{
			Vector2 delta = b - a;
			Main.EntitySpriteDraw(TextureAssets.MagicPixel.Value, a - Main.screenPosition, new Rectangle(0, 0, 1, 1),
				color, delta.ToRotation(), new Vector2(0, 0.5f), new Vector2(delta.Length() + 0.6f, width), SpriteEffects.None);
		}

		internal static void Ring(Vector2 at, float radius, float squash, int owner)
		{
			float tint = FxSafety.TeammateScale(owner);
			int segments = Math.Clamp(FxQuality.Segments(radius), 12, 42);
			Vector2 previous = at + Vector2.UnitX * radius;
			for (int i = 1; i <= segments; i++) {
				float a = MathHelper.TwoPi * i / segments;
				Vector2 next = at + new Vector2(MathF.Cos(a), MathF.Sin(a) * squash) * radius;
				Line(previous, next, Gold * (0.68f * tint), 2);
				if (i % 4 == 0)
					Line(next, next - Vector2.UnitY * 7, Blue * (0.8f * tint), 2);
				previous = next;
			}
		}

		internal static void FlightTrail(Vector2 head, Vector2[] trail, bool returning, int owner)
		{
			Color tint = (returning ? Blue : Gold) * FxSafety.TeammateScale(owner);
			foreach (var pt in trail) {
				Line(head, pt, tint * 0.28f, 10);
				Line(head, pt, tint * 0.85f, 2);
				head = pt;
				tint *= 0.68f;
			}
		}

		internal static void Projection(Projectile proj, Vector2 at, float rotation, float size, GlyphId face)
		{
			float brightness = FxSafety.TeammateScale(proj.owner);
			Texture2D tex = TextureAssets.Projectile[proj.type].Value;
			Vector2 center = at - Main.screenPosition;
			Vector2 pivot = new(59, 19);
			Color rim = face switch {
				GlyphId.Ignite => new Color(255, 148, 69), GlyphId.Freeze or GlyphId.Soak => Blue,
				GlyphId.Corrode => new Color(166, 240, 102), _ => Gold
			};
			if (FxTextures.Glow != null)
				Main.EntitySpriteDraw(FxTextures.Glow, center, null, FxColor.Glow(rim, 0.35f * brightness),
					rotation, FxTextures.Glow.Size() / 2, 0.85f * size, SpriteEffects.None);
			Main.EntitySpriteDraw(tex, center, null, rim * (0.48f * brightness), rotation, pivot, 1.12f * size, SpriteEffects.None);
			Main.EntitySpriteDraw(tex, center, null, Color.White * (0.82f * brightness), rotation, pivot, size, SpriteEffects.None);
			if (face != GlyphId.None)
				GlyphRunes.Draw(Main.spriteBatch, face, center, rim * brightness, rotation, size * 0.95f);
		}

		internal static void Draw(Projectile proj, Player player, GlyphId face, bool slam, int facing, Vector2[] trail,
			int count, int tailAge, Color light)
		{
			float brightness = FxSafety.TeammateScale(proj.owner);
			Color tint = slam ? Gold : Blue;
			float alpha = MathHelper.Clamp(1 - tailAge / 5f, 0, 1) * brightness;
			for (int i = 1; i < count && alpha > 0; i++) {
				float t = 1f - i / (float)count;
				Line(trail[i - 1], trail[i], tint * (alpha * 0.32f * t), (slam ? 16 : 10) * t);
				Line(trail[i - 1], trail[i], Color.LightYellow * (alpha * 0.76f * t), 3 * t);
			}
			Texture2D tex = TextureAssets.Projectile[proj.type].Value;
			Vector2 center = proj.Center - Main.screenPosition;
			SpriteEffects flip = (facing * player.gravDir < 0) ^ slam ? SpriteEffects.FlipVertically : SpriteEffects.None;
			float shaft = Math.Clamp((proj.Distance(player.MountedCenter) - 4) / 44f, 0.6f, 1.8f);
			// The forged head stays rigid even as the upgraded handle grows longer.
			Main.EntitySpriteDraw(tex, center - proj.rotation.ToRotationVector2() * 15, new Rectangle(0, 0, 44, 38),
				light, proj.rotation, new Vector2(44, 19), new Vector2(shaft, 1), flip);
			Main.EntitySpriteDraw(tex, center, new Rectangle(44, 0, 32, 38), Color.Lerp(light, tint, 0.24f),
				proj.rotation, new Vector2(15, 19), 1f, flip);
			if (player.HeldItem.ModItem is VigilHammer { Tier: >= 5 }) {
				float angle = proj.rotation + ((flip == SpriteEffects.None) ? 1 : -1) * MathHelper.PiOver2;
				Vector2 pin = proj.Center + angle.ToRotationVector2() * 12;
				float sway = 0.38f * MathF.Sin(tailAge * 0.76f) * MathHelper.Clamp(1 - Math.Abs(tailAge) / 12f, 0, 1);
				Line(pin, pin + (angle + sway).ToRotationVector2() * 6, Gold, 2);
			}
			if (player.GetModPlayer<VigilPlayer>().Echo > 0) {
				Vector2 edge = proj.rotation.ToRotationVector2() * 6;
				Line(proj.Center - edge, proj.Center + edge, Gold * (0.8f * brightness), 3);
			}
			if (face != GlyphId.None)
				GlyphRunes.Draw(Main.spriteBatch, face, center, Color.White * brightness, proj.rotation, 0.7f);
		}

		// Draw in world space, including when the player has switched away after receiving a ward.
		internal static void Signs(Player p, VigilPlayer state)
		{
			float scale = FxSafety.TeammateScale(p.whoAmI);
			Vector2 center = p.MountedCenter;
			if (state.Field > 0 && !p.hostile) {
				Ring(center + new Vector2(0, 15), 76 + 4 * MathF.Sin(state.Field * 0.12f), 0.3f, p.whoAmI);
				Vector2 apex = center - Vector2.UnitY * 58;
				for (int j = -1; j <= 1; j += 2) {
					Vector2 shoulder = apex + new Vector2(24 * j, 8), rim = apex + new Vector2(30 * j, 35);
					Line(apex, shoulder, Gold * (0.65f * scale), 2);
					Line(shoulder, rim, Gold * (0.65f * scale), 2);
					Line(rim, rim + new Vector2(7 * j, 5), Gold * scale, 2);
				}
			}
			if (state.Guard > 0 && !p.hostile) {
				Color c = Gold * (Math.Min(1, state.Guard / 15f) * scale);
				for (int j = -1; j <= 1; j += 2) {
					Vector2 at = center + new Vector2(j * 16, 4);
					Line(at, at - new Vector2(0, 14), c, 2);
					Line(at - new Vector2(0, 14), at - new Vector2(j * 8, 22), c, 2);
					Line(at, at + new Vector2(-j * 6, 5), c, 2);
				}
			}
			if (state.Delay > 0) {
				float w = 8 + state.Delay * 0.4f;
				Line(state.Mark - Vector2.UnitX * w, state.Mark + Vector2.UnitX * w, Gold * scale, 2f);
				Line(state.Mark - Vector2.UnitY * 6, state.Mark + Vector2.UnitY * 6, Blue * scale, 2f);
			}
			if (p.whoAmI != Main.myPlayer || p.HeldItem.ModItem is not VigilHammer)
				return;
			Vector2 left = center + new Vector2(-12, -31 * p.gravDir);
			if (state.Echo > 0 || state.Cooldown > 0)
				Line(left - Vector2.UnitX, left + Vector2.UnitX * 25, new Color(22, 21, 39), 6);
			if (state.Echo > 0)
				Line(left - Vector2.UnitY, left - Vector2.UnitY + Vector2.UnitX * 24 * state.Echo / VigilRules.EchoTicks, Gold, 2);
			if (state.Cooldown > 0)
				Line(left + Vector2.UnitY, left + Vector2.UnitY + Vector2.UnitX * 24 * state.Cooldown / VigilRules.Recovery, Blue, 2);
		}
	}
}
