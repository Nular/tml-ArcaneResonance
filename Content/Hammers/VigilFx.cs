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
using Terraria.ModLoader;
using Terraria.Graphics.CameraModifiers;

namespace ArcaneResonance.Content.Hammers
{
	internal static class VigilFx
	{
		internal static readonly Color Gold = new(255, 202, 109);
		private static readonly Color Blue = new(134, 240, 244);

		internal static Color Hue(GlyphId face) => face switch {
			GlyphId.Ignite => new(255, 125, 54), GlyphId.Soak => new(74, 166, 255),
			GlyphId.Freeze => Blue, GlyphId.Corrode => new(160, 244, 92),
			GlyphId.Pull => new(196, 137, 255), GlyphId.Shatter => new(255, 104, 116),
			_ => Gold
		};

		private static readonly MagicCircle Dial = new MagicCircle()
			.Ring(48, 4.8f).Ticks(24, 40, 46, 3f, spin: 0.5f)
			.Star(8, 3, 36, 3.2f, spin: -0.5f).Ring(18, 1.5f).Runes(8, 27, 0.65f, spin: 0.8f);
		private static readonly MagicCircle Seal = new MagicCircle()
			.Ring(80, 5).Ring(73, 2.5f).Runes(16, 62, 0.9f, spin: -0.55f)
			.Polygon(4, 51, 3.2f, spin: 0.45f).Polygon(4, 51, 3.2f, spin: 0.45f, phase: MathHelper.PiOver4)
			.Ticks(24, 34, 41, 3, spin: -0.7f).Ring(24, 3);
		private static float Time => (float)Main.timeForVisualEffects / 60;

		internal static void Chime(Vector2 at, int level, int owner, GlyphId face, bool full)
		{
			if (Main.dedServ)
				return;
			SoundEngine.PlaySound(SoundID.Item29 with { Pitch = -0.55f + 0.32f * level, Volume = 0.55f }, at);
			if (full)
				SoundEngine.PlaySound(SoundID.Item35 with { Pitch = 0.34f, Volume = 0.45f }, at);
			VigilPulse.Blow(at, 30 + level * 9, 1, face, owner);
			FxParticles.Burst(at, (int)((9 + level * 3) * FxSafety.ParticleScale(owner)), 3, Gold, 0.42f, 15,
				intensity: FxSafety.Intensity(owner, at, 36));
		}

		internal static void Gather(Vector2 at, Player p, int level, GlyphId face)
		{
			if (Main.dedServ)
				return;
			Color hue = Hue(face);
			Lighting.AddLight(at, hue.ToVector3() * (0.3f + 0.14f * level));
			int count = (int)(FxQuality.Particles(2 + level) * FxSafety.ParticleScale(p.whoAmI) + Main.rand.NextFloat());
			for (int i = 0; i < count; i++) {
				FxParticles.Spawn(new FxParticle {
					Anchor = at, Follow = FxParticles.FollowPlayer(p.whoAmI),
					Position = at + Main.rand.NextVector2CircularEdge(65, 65),
					Scale = Main.rand.NextFloat(0.12f, 0.31f), ScaleEnd = 0.04f,
					Color = Main.rand.NextBool() ? Gold : hue, Glow = true, MaxLife = 28,
					Motion = FxMotion.Converge, Sprite = i == 0 ? FxSprite.Spark : FxSprite.Glow,
					Layer = FxLayer.BehindProjectiles
				});
			}
		}

		internal static void Charge(Vector2 head, Player p, int ticks, int max, GlyphId face)
		{
			if (ticks >= max * VigilRules.ChargeTicks)
				ChapelBell(head - Vector2.UnitY * (58 * p.gravDir), p.gravDir, FxSafety.TeammateScale(p.whoAmI));
			if (!FxPrim.Ready)
				return;
			float time = Time, k = FxSafety.Intensity(p.whoAmI, head, 64);
			float power = ticks / (float)VigilRules.ChargeTicks;
			Color color = FxColor.Glow(Hue(face), k);
			Vector2 bottom = p.Center + Vector2.UnitY * p.gravDir * (p.height * 0.5f - 1);
			Vector2 flat = new(1, 0.34f);
			FxDraw.BeginPrimsInProjectileDraw();
			Dial.DrawLines(head, -time * 1.4f, 0.65f + 0.08f * power, Math.Min(1, ticks / 10f), color, Vector2.One);
			for (int i = 0; i < max; i++) {
				float fill = Math.Clamp(power - i, 0, 1);
				float r = 42 + 18 * i;
				FxShapes.Ellipse(bottom, r, flat, 1.5f, color * 0.18f);
				if (fill <= 0)
					continue;
				Seal.DrawLines(bottom, (i == 1 ? -time : time), r / 80, fill, i == 1 ? color : FxColor.Glow(Gold, k), flat);
				float a = -MathHelper.PiOver2;
				FxShapes.Arc(head, 35 + 5 * i, a, a + MathHelper.TwoPi * fill, 4, FxColor.Glow(Gold, k));
			}
			FxDraw.EndPrimsInProjectileDraw();
			Bloom(head, 130 + power * 20, 130 + power * 20, Hue(face), k * 0.78f);
			Bloom(bottom, 210, 84, Hue(face), k * 0.48f);
			for (int i = 0; i < max; i++) {
				float a = time * 3 * (i == 1 ? -1 : 1) + i;
				Vector2 pt = bottom + a.ToRotationVector2() * flat * (42 + 18 * i);
				Glint(pt, Gold, 0.85f, k * Math.Clamp(power - i, 0, 1));
			}
			Dial.DrawRunes(Main.spriteBatch, head, -time * 1.4f, 0.65f + 0.08f * power, 1, color, Vector2.One);
			for (int i = 0; i < max; i++) {
				float fill = Math.Clamp(power - i, 0, 1);
				Vector2 pin = head + new Vector2((i - (max - 1) * 0.5f) * 14, -44);
				Glint(pin, fill >= 1 ? Gold : Hue(face), 0.48f + fill * 0.5f, k * (0.2f + 0.8f * fill));
			}
		}

		internal static void Sigil(Vector2 at, float radius, float progress, GlyphId face, int owner)
		{
			if (!FxPrim.Ready)
				return;
			float k = FxSafety.Intensity(owner, at, radius), time = Time, scale = radius / 80;
			Vector2 flat = new(1, 0.37f);
			Color hue = FxColor.Glow(Hue(face), k), rim = FxColor.Glow(Gold, k);
			FxDraw.BeginPrimsInProjectileDraw();
			Seal.DrawLines(at, time, scale, Math.Clamp(progress * 3, 0.3f, 1), hue, flat);
			FxShapes.Ellipse(at, radius * (1.25f - progress * 0.25f), flat, 3, rim);
			FxPrim.Line(at, at - Vector2.UnitY * (44 + 54 * progress), 21, hue * 0.6f, Color.Transparent);
			FxDraw.EndPrimsInProjectileDraw();
			Bloom(at, radius * 2.8f, radius * 1.15f, Hue(face), k * 0.7f);
			Bloom(at, radius * 2, 15, Gold, k * 0.65f);
			for (int i = 0; i < 8; i++) {
				float a = i * MathHelper.PiOver4 + time * 0.45f;
				Glint(at + a.ToRotationVector2() * radius * flat, Gold, 0.92f, k * progress);
			}
			Seal.DrawRunes(Main.spriteBatch, at, time, scale, Math.Min(1, progress * 3), rim, flat);
		}

		internal static void Bloom(Vector2 at, float w, float h, Color hue, float k, float rotation = 0)
		{
			if (FxTextures.Glow != null)
				Main.EntitySpriteDraw(FxTextures.Glow, at - Main.screenPosition, null, FxColor.Glow(hue, k),
					rotation, new Vector2(32), new Vector2(w / 64, h / 64), SpriteEffects.None);
		}

		internal static void Glint(Vector2 at, Color hue, float scale, float k)
		{
			if (FxTextures.Spark == null)
				return;
			Main.EntitySpriteDraw(FxTextures.Spark, at - Main.screenPosition, null, FxColor.Glow(hue, k),
				0f, new Vector2(16), scale, SpriteEffects.None);
		}

		internal static void Wind(Vector2 at, bool slam)
		{
			if (!Main.dedServ)
				SoundEngine.PlaySound(SoundID.Item1 with { Pitch = slam ? -0.53f : -0.16f, Volume = slam ? 0.75f : 0.5f }, at);
		}

		internal static void Impact(Vector2 at, int dir, bool slam, bool stone, int owner, GlyphId face, float spread)
		{
			if (Main.dedServ)
				return;
			VigilPulse.Blow(at, (slam ? 58 : 34) * spread, dir, face, owner);
			if (slam && spread >= 1.15f && Main.myPlayer == owner && FxSafety.ShakeScale > 0)
				Main.instance.CameraModifiers.Add(new PunchCameraModifier(at, new Vector2(dir * 0.25f, 1),
					2.1f * spread * FxSafety.ShakeScale, 9, 7, 820, "VigilHammer"));
			var hit = stone ? SoundID.Dig : SoundID.DD2_MonkStaffGroundImpact;
			if (slam)
				SoundEngine.PlaySound(SoundID.DD2_OgreGroundPound with { Pitch = 0.14f, Volume = 0.38f }, at);
			SoundEngine.PlaySound(hit with { Pitch = slam ? -0.47f : -0.14f, Volume = slam ? 0.85f : 0.57f }, at);
			float intensity = FxSafety.Intensity(owner, at, 38) * FxSafety.FlashScale;
			int count = (int)((slam ? 16 : 9) * FxSafety.ParticleScale(owner));
			FxParticles.Burst(at, count, slam ? 5 : 3, Hue(face), 0.42f, 10, intensity: intensity);
			for (int i = 0; i < FxQuality.Particles(count / 2); i++) {
				var speed = new Vector2(dir * Main.rand.NextFloat(-1, 4), Main.rand.NextFloat(-4, -1));
				var d = Dust.NewDustPerfect(at, DustID.GoldFlame, speed, 120, Gold, 0.85f);
				d.noLight = true;
				d.scale *= intensity;
			}
		}

		internal static void Bell(Vector2 at, int owner, int range, int charge)
		{
			if (Main.dedServ)
				return;
			VigilPulse.Bell(at, range, owner);
			SoundEngine.PlaySound(SoundID.Item35 with { Pitch = -0.18f - charge * 0.10f, Volume = 0.85f }, at);
			FxParticles.Burst(at, (int)(22 * FxSafety.ParticleScale(owner)), 4f, Gold, 0.55f, 23,
				intensity: FxSafety.Intensity(owner, at, 60));
		}

		private static void Line(Vector2 a, Vector2 b, Color color, float width)
		{
			Vector2 delta = b - a;
			Main.EntitySpriteDraw(TextureAssets.MagicPixel.Value, a - Main.screenPosition, new Rectangle(0, 0, 1, 1),
				color, delta.ToRotation(), new Vector2(0, 0.5f), new Vector2(delta.Length() + 0.6f, width), SpriteEffects.None);
		}

		internal static void FlightTrail(Vector2 head, Vector2[] trail, bool returning, int owner, GlyphId face)
		{
			if (!FxPrim.Ready)
				return;
			float k = FxSafety.Intensity(owner, head, 42);
			Color tint = FxColor.Glow(returning ? Blue : Hue(face), k);
			Color rim = FxColor.Glow(returning ? Blue : Gold, k);
			FxDraw.BeginPrimsInProjectileDraw();
			foreach (var pt in trail) {
				Vector2 normal = (pt - head).SafeNormalize(Vector2.UnitX).RotatedBy(MathHelper.PiOver2) * 10;
				FxPrim.Line(head, pt, 42, tint * 0.72f, tint * 0.5f);
				FxPrim.Line(head, pt, 7, rim, rim * 0.6f);
				FxPrim.Line(head + normal, pt + normal, 5, rim, rim * 0.65f);
				FxPrim.Line(head - normal, pt - normal, 5, rim, rim * 0.65f);
				head = pt;
				tint *= 0.65f;
				rim *= 0.65f;
			}
			FxDraw.EndPrimsInProjectileDraw();
		}

		internal static void OrbitTrail(Vector2 center, Vector2 head, int dir, int owner, GlyphId face)
		{
			if (!FxPrim.Ready)
				return;
			float k = FxSafety.Intensity(owner, head, 32), radius = Vector2.Distance(center, head);
			float end = (head - center).ToRotation();
			FxDraw.BeginPrimsInProjectileDraw();
			FxShapes.Arc(center, radius, end - dir * 1.72f, end, 32, FxColor.Glow(Hue(face), k * 0.7f));
			FxShapes.Arc(center, radius + 9, end - dir * 1.4f, end, 6, FxColor.Glow(Gold, k));
			FxDraw.EndPrimsInProjectileDraw();
		}

		internal static void Projection(Projectile proj, Vector2 at, float rotation, float size, GlyphId face)
		{
			float brightness = FxSafety.TeammateScale(proj.owner);
			Texture2D tex = TextureAssets.Projectile[proj.type].Value;
			Vector2 center = at - Main.screenPosition;
			Vector2 pivot = new(59, 19);
			Color rim = Hue(face);
			if (FxTextures.Glow != null)
				Main.EntitySpriteDraw(FxTextures.Glow, center, null, FxColor.Glow(rim, 0.35f * brightness),
					rotation, FxTextures.Glow.Size() / 2, 0.85f * size, SpriteEffects.None);
			Main.EntitySpriteDraw(tex, center, null, rim * (0.48f * brightness), rotation, pivot, 1.12f * size, SpriteEffects.None);
			Main.EntitySpriteDraw(tex, center, null, Color.White * (0.82f * brightness), rotation, pivot, size, SpriteEffects.None);
			if (face != GlyphId.None)
				GlyphRunes.Draw(Main.spriteBatch, face, center, rim * brightness, rotation, size * 0.95f);
		}

		private static void SwingTrail(Vector2 center, Vector2[] trail, int count, float length, float opacity,
			bool slam, Color tint, float size)
		{
			if (count < 2 || opacity <= 0 || !FxPrim.Ready)
				return;
			Span<Vector2> ribbon = stackalloc Vector2[(count - 1) * 3 + 1];
			Span<Vector2> rim = stackalloc Vector2[ribbon.Length];
			Span<Vector2> inlay = stackalloc Vector2[ribbon.Length];
			for (int j = 0; j < ribbon.Length; j++) {
				int i = j / 3;
				Vector2 sample = Vector2.CatmullRom(trail[Math.Max(0, i - 1)], trail[i],
					trail[Math.Min(i + 1, count - 1)], trail[Math.Min(i + 2, count - 1)], j % 3 / 3f);
				Vector2 radius = (sample - center) * length;
				ribbon[j] = center + radius * 0.88f;
				rim[j] = center + radius * 1.08f;
				inlay[j] = center + radius * 0.66f;
			}
			Color glow = FxColor.Glow(tint, opacity), edge = FxColor.Glow(Color.Lerp(Gold, Color.White, 0.5f), opacity);
			float width = size * (slam ? 53 : 43);
			FxDraw.BeginPrimsInProjectileDraw();
			FxPrim.Polyline(ribbon, false, t => width * (1 - t * t), t => glow * (0.65f * (1 - t)));
			FxPrim.Polyline(ribbon, false, t => width * 0.32f * (1 - t), t => glow * (0.8f * (1 - t)));
			FxPrim.Polyline(rim, false, t => 11 * size * (1 - t), t => edge * (1 - t * t));
			FxPrim.Polyline(inlay, false, t => 6 * size * (1 - t), t => glow * (1 - t * t));
			FxDraw.EndPrimsInProjectileDraw();
			for (int i = 3; i < rim.Length; i += 6)
				Glint(rim[i], Gold, 0.75f * size, opacity * (1 - i / (float)rim.Length));
		}

		internal static void Draw(Projectile proj, Player player, GlyphId face, bool slam, int facing, Vector2[] trail,
			int count, int tailAge, Color light, float size, float length)
		{
			float brightness = FxSafety.TeammateScale(proj.owner);
			Color tint = Hue(face);
			float alpha = MathHelper.Clamp(1 - tailAge / 9f, 0, 1) * FxSafety.Intensity(proj.owner, proj.Center, 64);
			SwingTrail(player.MountedCenter, trail, count, length, alpha, slam, tint, size);
			Texture2D tex = TextureAssets.Projectile[proj.type].Value;
			Vector2 center = proj.Center - Main.screenPosition;
			SpriteEffects flip = (facing * player.gravDir < 0) ^ slam ? SpriteEffects.FlipVertically : SpriteEffects.None;
			float shaft = (proj.Distance(player.MountedCenter) + 9 - 15 * size) / 44f;
			if (FxTextures.Glow != null)
				Main.EntitySpriteDraw(FxTextures.Glow, center, null, FxColor.Glow(tint, 0.55f * brightness),
					0, new Vector2(32), 1.4f * size, SpriteEffects.None);
			Glint(proj.Center + proj.rotation.ToRotationVector2() * (14 * size), Gold, size * 0.9f, alpha);
			// The forged head stays rigid even as the upgraded handle grows longer.
			Main.EntitySpriteDraw(tex, center - proj.rotation.ToRotationVector2() * (15 * size), new Rectangle(0, 0, 44, 38),
				light, proj.rotation, new Vector2(44, 19), new Vector2(shaft, 1.28f), flip);
			Main.EntitySpriteDraw(tex, center, new Rectangle(44, 0, 32, 38), Color.Lerp(light, tint, 0.24f),
				proj.rotation, new Vector2(15, 19), size, flip);
			if (player.HeldItem.ModItem is VigilHammer { Tier: >= 5 }) {
				float angle = proj.rotation + ((flip == SpriteEffects.None) ? 1 : -1) * MathHelper.PiOver2;
				Vector2 pin = proj.Center + angle.ToRotationVector2() * (12 * size);
				float sway = 0.38f * MathF.Sin(tailAge * 0.76f) * MathHelper.Clamp(1 - Math.Abs(tailAge) / 12f, 0, 1);
				Line(pin, pin + (angle + sway).ToRotationVector2() * 6, Gold, 2);
			}
			if (player.GetModPlayer<VigilPlayer>().Echo > 0) {
				Vector2 edge = proj.rotation.ToRotationVector2() * 6;
				Line(proj.Center - edge, proj.Center + edge, Gold * (0.8f * brightness), 3);
			}
			if (face != GlyphId.None)
				GlyphRunes.Draw(Main.spriteBatch, face, center, Color.White * brightness, proj.rotation, 0.7f * size);
		}

		private static Texture2D Ward => ModContent.Request<Texture2D>("ArcaneResonance/Content/Hammers/VigilWard").Value;

		private static void ChapelBell(Vector2 at, float gravity, float alpha)
		{
			Bloom(at, 52, 48, Gold, 0.33f * alpha);
			Main.EntitySpriteDraw(Ward, (at - Main.screenPosition).Floor(), new Rectangle(40, 0, 30, 30),
				Color.White * alpha, 0, new Vector2(15), 1f, gravity < 0 ? SpriteEffects.FlipVertically : SpriteEffects.None);
			Glint(at - Vector2.UnitY * (2 * gravity), Blue, 0.58f, alpha * (0.62f + 0.2f * MathF.Sin(Time * 5)));
		}

		internal static void Block(Player p)
		{
			if (!Main.dedServ)
				SoundEngine.PlaySound(SoundID.Item37 with { Pitch = -0.32f, Volume = 0.68f * FxSafety.TeammateScale(p.whoAmI) }, p.Center);
		}

		// The halves of the gate leave the player's silhouette open. A hit knocks off the gold
		// plating; the blue inlay stays until the knockback ward itself fades.
		private static void Guard(Player p, VigilPlayer state, float scale)
		{
			Vector2 center = p.MountedCenter;
			float age = VigilRules.Recovery - state.Cooldown;
			float arrive = VigilMotion.Ease(age / 12);
			float fade = VigilMotion.Ease(state.Guard / 30f);
			float flash = state.BlockFlash / 15f;
			float glow = FxSafety.Intensity(p.whoAmI, center, 40);
			if (age < 28)
				ChapelBell(center - Vector2.UnitY * (p.gravDir * ((state.Echo > 0 ? 59 : 52) + age * 0.56f)), p.gravDir,
					scale * VigilMotion.Ease((28 - age) / 14));
			Texture2D texture = Ward;
			for (int side = -1; side <= 1; side += 2) {
				float pulse = MathF.Sin(Time * 4 + side * 0.35f);
				Vector2 at = center + new Vector2(side * (22 + 10 * (1 - arrive) + 7 * (1 - fade)), pulse * 1.75f);
				SpriteEffects flip = side < 0 ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
				if (p.gravDir < 0)
					flip |= SpriteEffects.FlipVertically;
				Bloom(at, 32, 54, state.Braced ? Gold : Blue, glow * fade * (0.24f + 0.06f * pulse));
				Main.EntitySpriteDraw(texture, (at - Main.screenPosition).Floor(), new Rectangle(20, 0, 20, 40),
					Color.White * (scale * fade), 0, new Vector2(10, 20), 1f, flip);
				if (state.Braced || flash > 0) {
					float breakAway = state.Braced ? 0 : 1 - flash;
					Vector2 plate = at + new Vector2(side * 16, -p.gravDir * 10) * breakAway;
					Main.EntitySpriteDraw(texture, (plate - Main.screenPosition).Floor(), new Rectangle(0, 0, 20, 40),
						Color.White * (scale * fade * (1 - breakAway)), side * breakAway * 0.65f, new Vector2(10, 20), 1f, flip);
				}
				Glint(at, state.Braced ? Gold : Blue, 0.55f + flash, glow * fade * (0.46f + 0.16f * pulse));
				if (flash > 0) {
					for (int i = -1; i <= 1; i++) {
						Vector2 shard = at + new Vector2(side * (1 - flash) * (22 - i * i * 11), i * (25 - flash * 15));
						Glint(shard, Gold, 0.32f + flash * 0.6f, glow * flash * FxSafety.FlashScale);
					}
				}
			}
		}

		// Draw in world space, including when the player has switched away after receiving a ward.
		internal static void Signs(Player p, VigilPlayer state)
		{
			float scale = FxSafety.TeammateScale(p.whoAmI);
			Vector2 center = p.MountedCenter;
			if (state.Guard > 0 && !p.hostile && scale > 0)
				Guard(p, state, scale);
			if (state.Delay > 0) {
				float w = 8 + state.Delay * 0.4f;
				Line(state.Mark - Vector2.UnitX * w, state.Mark + Vector2.UnitX * w, Gold * scale, 2f);
				Line(state.Mark - Vector2.UnitY * 6, state.Mark + Vector2.UnitY * 6, Blue * scale, 2f);
			}
			if (p.whoAmI != Main.myPlayer || p.HeldItem.ModItem is not VigilHammer || state.Echo == 0 && state.Cooldown == 0)
				return;
			Vector2 left = center + new Vector2(-12, -32 * p.gravDir);
			Main.EntitySpriteDraw(Ward, (left - Main.screenPosition).Floor(), new Rectangle(40, 30, 32, 8),
				Color.White, 0, new Vector2(4, 4), 1f, SpriteEffects.None);
			if (state.Echo > 0) {
				Line(left - Vector2.UnitY, left - Vector2.UnitY + Vector2.UnitX * 24 * state.Echo / VigilRules.EchoTicks, Gold, 2);
				for (int i = 0; i < state.Stacks; i++) {
					Vector2 slot = left + new Vector2(4 + i * 8, -8 * p.gravDir);
					Line(slot - Vector2.UnitY * 3, slot + Vector2.UnitY * 3, Hue(state.EchoGlyph), 3);
					Glint(slot, Gold, 0.54f, 0.8f);
				}
			}
			if (state.Cooldown > 0) {
				Vector2 end = left + Vector2.UnitY + Vector2.UnitX * 24 * state.Cooldown / VigilRules.Recovery;
				Line(left + Vector2.UnitY, end, new Color(76, 148, 213), 2);
				if (state.Guard > 0)
					Line(end - Vector2.UnitX * 24 * state.Guard / VigilRules.Recovery, end, Blue, 2);
			}
		}
	}
}
