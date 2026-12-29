using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.SkySeal
{
	/// <summary>Four seals close on the firing eye, then scatter from the point of impact.
	/// Drawn above the boss, below hostile shots. The cancelled ray is already gone.</summary>
	public sealed class SkySealFracture : ModSystem
	{
		private const int CloseTicks = 10, Life = 44;
		// Same four corners as the pillar spread: Solar, Vortex, Nebula, Stardust.
		private static readonly Color[] colors = { new(255, 155, 64), new(82, 240, 205), new(246, 120, 223), new(115, 181, 255) };
		private static readonly List<Seal> seals = new();

		private sealed class Seal
		{
			internal int Owner, Age;
			internal NPC Eye;
			internal Vector2 Center, Offset;
		}

		internal static void Break(Projectile ray, int caster)
		{
			NPC eye = Main.npc[(int)ray.ai[1]];
			Vector2 offset = ray.velocity.SafeNormalize(Vector2.UnitY) * (eye.type == NPCID.MoonLordHead ? 54f : 30f);
			seals.Add(new Seal { Owner = caster, Eye = eye, Center = ray.Center + offset, Offset = offset });
		}

		public override void OnWorldUnload() => seals.Clear();

		public override void PostUpdateEverything()
		{
			for (int i = seals.Count - 1; i >= 0; i--) {
				Seal seal = seals[i];
				if (++seal.Age >= Life) {
					seals.RemoveAt(i);
					continue;
				}
				if (seal.Age <= CloseTicks && seal.Eye.active)
					seal.Center = seal.Eye.Center + seal.Offset;
				if (seal.Age == CloseTicks)
					Scatter(seal);
			}
		}

		private static float Corner(int i) => (i % 2 == 0 ? 3f : 1f) * (i < 2 ? -MathHelper.PiOver4 : MathHelper.PiOver4);

		private static void Scatter(Seal seal)
		{
			SoundEngine.PlaySound(SoundID.Item27 with { Volume = 0.85f, Pitch = -0.3f }, seal.Center);
			float k = FxSafety.Intensity(seal.Owner, seal.Center, 140f);
			if (k <= 0f)
				return;
			int n = FxQuality.Particles((int)(10 * FxSafety.ParticleScale(seal.Owner)));
			for (int i = 0; i < colors.Length; i++) {
				for (int j = 0; j < n; j++) {
					Vector2 dir = (Corner(i) + Main.rand.NextFloat(-0.65f, 0.65f)).ToRotationVector2();
					FxParticles.Spawn(new FxParticle {
						Position = seal.Center + dir * Main.rand.NextFloat(8f, 28f),
						Velocity = dir * Main.rand.NextFloat(3f, 11f),
						Drag = 0.94f,
						Color = Color.Lerp(colors[i], Color.White, Main.rand.NextFloat(0.35f)),
						Glow = true,
						Scale = Main.rand.NextFloat(0.2f, 0.55f),
						Rotation = dir.ToRotation() + MathHelper.PiOver2,
						Spin = Main.rand.NextFloat(-0.08f, 0.08f),
						MaxLife = Main.rand.Next(16, 34),
						Sprite = FxSprite.Spark,
						Layer = FxLayer.BehindProjectiles,
						Intensity = k,
					});
				}
			}
		}

		public override void PostDrawTiles()
		{
			if (seals.Count == 0 || !FxPrim.Ready)
				return;
			FxPrim.Begin();
			foreach (Seal seal in seals)
				Draw(seal);
			FxPrim.Flush();
		}

		private static void Draw(Seal seal)
		{
			Vector2 c = seal.Center;
			float close = Math.Clamp(1f - seal.Age / (float)CloseTicks, 0f, 1f);
			float burst = Math.Clamp((seal.Age - CloseTicks) / (float)(Life - CloseTicks), 0f, 1f);
			float k = FxSafety.Intensity(seal.Owner, c, 140f) * (1f - burst * burst) * (1f - 0.18f * close);
			float radius = 62f + 66f * close * close + 64f * burst * (2f - burst);
			float flash = MathF.Max(0f, 1f - Math.Abs(seal.Age - CloseTicks) / 8f) * FxSafety.FlashScale;
			Color light = FxColor.Glow(Color.White, k * 0.84f);
			// A short glint shows exactly where the beam was caught. It never extends beyond the seal.
			if (seal.Age < CloseTicks + 4) {
				Vector2 from = c - seal.Offset;
				Vector2 end = Vector2.Lerp(from, c, MathHelper.SmoothStep(0f, 1f, seal.Age / (float)CloseTicks));
				float fade = MathF.Min(1f, (CloseTicks + 4 - seal.Age) / 4f);
				Color spark = FxColor.Glow(new Color(114, 243, 255), k * fade);
				FxPrim.Line(from, end, 12f, spark * 0.22f, spark * 0.45f);
				FxPrim.Line(from, end, 4f, spark * 0.5f, light * (fade * 0.65f));
			}
			if (flash > 0f)
				FxShapes.Ellipse(c, 26f + 110f * burst, Vector2.One, 5f, light * flash);
			for (int i = 0; i < colors.Length; i++) {
				float angle = Corner(i) + 0.4f * close + 0.65f * burst;
				Vector2 dir = angle.ToRotationVector2();
				Vector2 tip = c + dir * radius;
				Vector2 side = new Vector2(-dir.Y, dir.X) * (11f + 4f * flash);
				Color edge = FxColor.Glow(colors[i], k);
				float arc = MathHelper.PiOver4 * (1f - 0.72f * burst);
				FxShapes.Arc(c, radius, angle - arc, angle + arc, 10f, edge);
				FxShapes.Arc(c, radius - 10f, angle - arc, angle + arc, 4f, edge * 0.8f);
				Vector2 inner = tip - dir * (22f + 10f * flash);
				Vector2 outer = tip + dir * (15f + 25f * burst);
				FxPrim.Line(outer, tip - side, 4f, edge, light);
				FxPrim.Line(outer, tip + side, 4f, edge, light);
				FxPrim.Line(tip - side, inner, 4f, light, edge);
				FxPrim.Line(tip + side, inner, 4f, light, edge);
				FxPrim.Beam(outer, inner, 8f, edge);
				FxPrim.Beam(inner, c, 6f + 7f * flash, edge * (1f - burst));
				for (int sign = -1; sign <= 1; sign += 2) {
					Vector2 tick = (angle + sign * arc * 0.45f).ToRotationVector2();
					FxPrim.Line(c + tick * (radius - 6f), c + tick * (radius + 12f), 4f, light, edge);
				}
			}
		}
	}
}
