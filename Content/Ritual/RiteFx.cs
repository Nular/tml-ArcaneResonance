using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual
{
	/// <summary>
	/// Client-only visuals of running rites, drawn behind NPCs through FxSystem.DrawWorldBehindNPCs:
	/// a large flat magic circle at the core that forms with progress, light threads from each pedestal to the core,
	/// rising sparks, a red flicker on imbalance, and a light pillar on success (chosen-design 4.4 / 6.2).
	/// Brightness goes through FxSafety.Intensity, so it dims to 60% where an enemy stands in it.
	/// </summary>
	public sealed class RiteFx : ModSystem
	{
		private const float CircleRadius = 150f;
		private static readonly Vector2 Squash = new(1f, 0.32f);

		private static readonly MagicCircle Outer = new MagicCircle()
			.Ring(CircleRadius, 3f)
			.Ticks(48, CircleRadius - 10f, CircleRadius - 2f, 1.5f, spin: 0.15f)
			.Runes(16, CircleRadius - 22f, 1.1f, spin: -0.2f)
			.Ring(CircleRadius - 34f, 2f, alpha: 0.8f)
			.Star(8, 3, CircleRadius - 34f, 2f, spin: 0.25f)
			.Polygon(4, 60f, 2f, spin: -0.5f, alpha: 0.9f)
			.Polygon(4, 60f, 2f, spin: -0.5f, phase: MathHelper.PiOver4, alpha: 0.9f)
			.Ring(26f, 2.5f);

		private struct Pillar
		{
			public Vector2 Pos;
			public int Life;
			public Color Color;
		}

		private static readonly List<Pillar> pillars = new();
		private static readonly Dictionary<int, (int tick, List<Point> pedestals)> pedestalCache = new();
		private static readonly Dictionary<int, int> flicker = new();

		public override void Load()
		{
			if (!Main.dedServ)
				FxSystem.DrawWorldBehindNPCs += Draw;
		}

		public override void Unload()
		{
			if (!Main.dedServ)
				FxSystem.DrawWorldBehindNPCs -= Draw;
		}

		public override void OnWorldUnload()
		{
			pillars.Clear();
			pedestalCache.Clear();
			flicker.Clear();
		}

		/// <summary>Client: called when the server reports a rite event at center.</summary>
		public static void OnResult(Vector2 center, RiteResult result)
		{
			Color gold = AspectRegistry.Get(AspectRegistry.Order).Color;
			switch (result) {
				case RiteResult.Success:
				case RiteResult.Residual:
					pillars.Add(new Pillar { Pos = center, Life = 90, Color = result == RiteResult.Success ? gold : Color.LightGray });
					FxParticles.Burst(center, 120, 8f, gold, 0.45f, 50, layer: FxLayer.BehindProjectiles);
					SoundEngine.PlaySound(SoundID.Item4, center);
					break;
				case RiteResult.Failed:
					FxParticles.Burst(center, 60, 5f, new Color(255, 70, 70), 0.35f, 40, glow: true);
					SoundEngine.PlaySound(SoundID.Item14, center);
					break;
				case RiteResult.Imbalance:
					foreach (TileEntity te in TileEntity.ByID.Values)
						if (te is RiteCoreTE r && r.Center == center)
							flicker[r.ID] = 40;
					SoundEngine.PlaySound(SoundID.Item8, center);
					break;
			}
		}

		public override void PostUpdateEverything()
		{
			if (Main.dedServ)
				return;
			for (int k = pillars.Count - 1; k >= 0; k--) {
				Pillar p = pillars[k];
				if (--p.Life <= 0)
					pillars.RemoveAt(k);
				else
					pillars[k] = p;
			}
			foreach (int id in new List<int>(flicker.Keys))
				if (--flicker[id] <= 0)
					flicker.Remove(id);

			foreach (TileEntity te in TileEntity.ByID.Values) {
				if (te is not RiteCoreTE r || !r.Running || r.Center.Distance(Main.LocalPlayer.Center) > 2000f)
					continue;
				Lighting.AddLight(r.Center, AspectRegistry.Get(AspectRegistry.Order).Color.ToVector3() * (0.4f + 0.6f * r.ProgressFraction));
				SpawnRiteParticles(r);
			}
		}

		private static List<Point> Pedestals(RiteCoreTE r)
		{
			if (!pedestalCache.TryGetValue(r.ID, out var entry) || Main.GameUpdateCount - entry.tick > 30) {
				var list = new List<Point>();
				RiteDiagram.ScanPedestals(r.Position.X, r.Position.Y, list);
				entry = ((int)Main.GameUpdateCount, list);
				pedestalCache[r.ID] = entry;
			}
			return entry.pedestals;
		}

		private static void SpawnRiteParticles(RiteCoreTE r)
		{
			Color gold = AspectRegistry.Get(AspectRegistry.Order).Color;
			Color core = r.Core.IsEmpty ? gold : r.Core.Color;
			float k = 0.4f + 0.6f * r.ProgressFraction;
			// Motes running along the threads from pedestals to the core.
			foreach (Point p in Pedestals(r)) {
				if (Main.rand.NextFloat() > FxQuality.Particles(3) / 10f * k)
					continue;
				FxParticles.Spawn(new FxParticle {
					Position = new Vector2(p.X * 16 + 8, p.Y * 16 + 2),
					Anchor = r.Center + new Vector2(0f, -12f),
					Velocity = new Vector2(0f, -1f),
					Scale = 0.14f,
					ScaleEnd = 0.05f,
					Color = gold,
					Glow = true,
					MaxLife = 90,
					Motion = FxMotion.Converge,
				});
			}
			// Sparks spiralling up from the circle.
			if (Main.rand.NextFloat() < FxQuality.Particles(10) / 10f * k) {
				FxParticles.Spawn(new FxParticle {
					Anchor = r.Center + new Vector2(0f, 16f),
					Squash = Squash,
					Velocity = new Vector2(0f, -1.6f),
					Angle = Main.rand.NextFloat(MathHelper.TwoPi),
					AngularSpeed = 0.05f,
					Radius = CircleRadius * Main.rand.NextFloat(0.4f, 0.95f),
					Scale = 0.35f,
					ScaleEnd = 0f,
					Spin = 0.1f,
					Color = core,
					Glow = true,
					MaxLife = 70,
					Motion = FxMotion.Spiral,
					Sprite = FxSprite.Spark,
				});
			}
		}

		private static void Draw()
		{
			if (!FxPrim.Ready)
				return;
			float time = Main.GlobalTimeWrappedHourly;
			FxPrim.Begin();
			var runes = new List<(Vector2 c, float k, float progress, Color color)>();
			foreach (TileEntity te in TileEntity.ByID.Values) {
				if (te is not RiteCoreTE r || !r.Running)
					continue;
				Vector2 floor = r.Center + new Vector2(0f, 16f);
				if (floor.Distance(Main.screenPosition + new Vector2(Main.screenWidth, Main.screenHeight) / 2f) > 2000f)
					continue;
				float k = FxSafety.Intensity(r.Starter < 0 ? Main.myPlayer : r.Starter, floor, CircleRadius);
				Color gold = AspectRegistry.Get(AspectRegistry.Order).Color;
				if (flicker.TryGetValue(r.ID, out int f) && f % 10 < 5)
					gold = new Color(255, 70, 70);
				Color c = FxColor.Glow(gold, k * 0.7f);
				float progress = Math.Clamp(r.ProgressFraction * 3f, 0f, 1f); // fully formed after a third of the build
				Outer.DrawLines(floor, time, 1f, progress, c, Squash);
				// Threads from each pedestal top to the core, pulsing.
				foreach (Point p in Pedestals(r)) {
					Vector2 top = new(p.X * 16 + 8, p.Y * 16 + 2);
					float pulse = 0.5f + 0.5f * MathF.Sin(time * 4f + p.X);
					FxPrim.Line(top, r.Center + new Vector2(0f, -12f), 2f, FxColor.Glow(gold, k * 0.35f * pulse), FxColor.Glow(gold, k * 0.15f));
				}
				// A rising core beam whose height follows progress.
				FxPrim.Beam(r.Center, r.Center - new Vector2(0f, 40f + 260f * r.ProgressFraction), 10f, FxColor.Glow(gold, k * 0.4f));
				runes.Add((floor, k, progress, c));
			}
			foreach (Pillar p in pillars) {
				float a = p.Life / 90f;
				// Outer 0.55 + core 0.3 = the 85% cap of chosen-design 6.3.
				FxPrim.Beam(p.Pos + new Vector2(0f, 16f), p.Pos - new Vector2(0f, 900f), 40f * a + 8f, FxColor.Glow(p.Color, 0.55f * a));
				FxPrim.Beam(p.Pos + new Vector2(0f, 16f), p.Pos - new Vector2(0f, 900f), 10f, FxColor.Glow(Color.White, 0.3f * a));
			}
			FxPrim.Flush();

			if (runes.Count == 0)
				return;
			SpriteBatch sb = Main.spriteBatch;
			FxDraw.BeginWorld(sb);
			foreach (var r in runes) {
				Outer.DrawRunes(sb, r.c, time, 1f, r.progress, r.color, Squash);
				sb.Draw(FxTextures.Glow, r.c - Main.screenPosition, null, r.color * 0.4f, 0f, FxTextures.Glow.Size() / 2f,
					new Vector2(CircleRadius * 2f, CircleRadius * 2f * Squash.Y) / 64f, SpriteEffects.None, 0f);
			}
			sb.End();
		}
	}
}
