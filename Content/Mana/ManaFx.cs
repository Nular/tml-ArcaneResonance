using System;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Content.Alchemy;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Mana
{
	/// <summary>
	/// Client-only visuals of the mana pool (chosen-design 6.2 / 6.3; plan.md 8):
	///   pool     a flat, turning circle (ring, ticks, hexagon, star, runes) over the basin; brightness follows the fill;
	///            motes spiral up from it; light at the water line.
	///   streams  mature blooms in range send small motes that home in on the pool.
	///   drink    a player being served gets a thin sagging tether of flowing dashes and motes that home in on them (they follow the player).
	/// Lines and sprites only, all behind NPCs; glow goes through FxSafety.Intensity (60% where an enemy stands, teammates dimmer),
	/// particle counts through FxQuality. Only pools on screen are drawn or updated.
	/// </summary>
	public sealed class ManaFx : ModSystem
	{
		public static readonly Color ManaColor = new(110, 170, 255);
		private static readonly Color Deep = new(160, 120, 255);
		private static readonly Vector2 Squash = new(1f, 0.3f);
		private const float CircleRadius = 40f;
		private const int TetherPoints = 14;

		private static readonly MagicCircle PoolCircle = new MagicCircle()
			.Ring(CircleRadius, 2f)
			.Ticks(18, CircleRadius - 7f, CircleRadius - 2f, 1.5f, spin: 0.4f)
			.Polygon(6, CircleRadius - 10f, 1.5f, spin: -0.3f)
			.Star(6, 2, CircleRadius - 10f, 1.2f, spin: 0.2f)
			.Runes(6, CircleRadius - 20f, 0.7f, spin: -0.5f)
			.Ring(8f, 1.5f);

		private static readonly Vector2[] tether = new Vector2[TetherPoints];
		private static int scanTimer;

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

		private static Rectangle ScreenWorld => new((int)Main.screenPosition.X - 200, (int)Main.screenPosition.Y - 200, Main.screenWidth + 400, Main.screenHeight + 400);

		public override void PostUpdateEverything()
		{
			if (Main.dedServ || Main.gamePaused)
				return;
			bool rescan = --scanTimer <= 0;
			if (rescan)
				scanTimer = 120;
			Rectangle view = ScreenWorld;
			foreach (ManaPoolTE pool in ManaPoolSystem.Pools) {
				Vector2 s = pool.Surface;
				if (!view.Contains(s.ToPoint()))
					continue;
				if (rescan && Main.netMode == Terraria.ID.NetmodeID.MultiplayerClient)
					pool.ScanBlooms(); // the server scans its own copy when it fills
				float fill = pool.Fill;
				float k = FxSafety.Intensity(Main.myPlayer, s, CircleRadius);
				Lighting.AddLight(s, ManaColor.ToVector3() * (0.2f + 0.5f * fill));

				// Motes spiralling up out of the basin.
				if (Main.rand.NextFloat() < FxQuality.Particles(12) / 60f * (0.2f + fill)) {
					FxParticles.Spawn(new FxParticle {
						Anchor = s,
						Squash = Squash,
						Velocity = new Vector2(0f, -0.8f),
						Angle = Main.rand.NextFloat(MathHelper.TwoPi),
						AngularSpeed = 0.05f,
						Radius = CircleRadius * Main.rand.NextFloat(0.3f, 0.9f),
						Scale = 0.3f,
						ScaleEnd = 0f,
						Color = Main.rand.NextBool(3) ? Deep : ManaColor,
						Glow = true,
						MaxLife = 70,
						Motion = FxMotion.Spiral,
						Sprite = FxSprite.Spark,
						Intensity = k,
					});
				}

				// Bloom -> pool streams.
				if (pool.Stored < pool.Capacity) {
					foreach (Point16 b in pool.BloomSpots) {
						if (Main.rand.NextFloat() >= FxQuality.Particles(4) / 120f)
							continue;
						Vector2 from = new(b.X * 16 + 8, b.Y * 16 + 2);
						FxParticles.Spawn(new FxParticle {
							Position = from,
							Velocity = new Vector2(Main.rand.NextFloat(-1f, 1f), -2f),
							Anchor = s,
							Scale = 0.3f,
							ScaleEnd = 0.15f,
							Color = ManaColor,
							Glow = true,
							MaxLife = 150,
							Motion = FxMotion.Converge,
							Sprite = FxSprite.Glow,
							Intensity = k,
						});
					}
				}

				// Pool -> player motes for each player it serves.
				foreach (Player p in Main.ActivePlayers) {
					if (!pool.Serves(p))
						continue;
					if (Main.rand.NextFloat() >= FxQuality.Particles(8) / 60f * FxSafety.ParticleScale(p.whoAmI))
						continue;
					FxParticles.Spawn(new FxParticle {
						Position = s + new Vector2(Main.rand.NextFloat(-20f, 20f), 0f),
						Velocity = new Vector2(0f, -2.5f),
						Anchor = p.Center,
						Scale = 0.35f,
						ScaleEnd = 0.1f,
						Color = Main.rand.NextBool(2) ? ManaColor : Color.White,
						Glow = true,
						MaxLife = 90,
						Motion = FxMotion.Converge,
						Sprite = FxSprite.Spark,
						Follow = FxParticles.FollowPlayer(p.whoAmI),
						Intensity = FxSafety.Intensity(p.whoAmI, p.Center, 24f),
					});
				}
			}
		}

		private static void Draw()
		{
			if (!FxPrim.Ready || ManaPoolSystem.Pools.Count == 0)
				return;
			float time = Main.GlobalTimeWrappedHourly;
			Rectangle view = ScreenWorld;
			bool any = false;

			FxPrim.Begin();
			foreach (ManaPoolTE pool in ManaPoolSystem.Pools) {
				Vector2 s = pool.Surface;
				if (!view.Contains(s.ToPoint()))
					continue;
				any = true;
				float fill = pool.Fill;
				float k = FxSafety.Intensity(Main.myPlayer, s, CircleRadius) * (0.3f + 0.6f * fill);
				float pulse = 0.85f + 0.15f * MathF.Sin(time * 2.5f + pool.Position.X);
				PoolCircle.DrawLines(s, time * (0.3f + fill), 1f, 1f, FxColor.Glow(ManaColor, k * pulse), Squash);
				foreach (Player p in Main.ActivePlayers)
					if (pool.Serves(p))
						DrawTether(s, p, time);
			}
			FxPrim.Flush();
			if (!any)
				return;

			SpriteBatch sb = Main.spriteBatch;
			FxDraw.BeginWorld(sb);
			foreach (ManaPoolTE pool in ManaPoolSystem.Pools) {
				Vector2 s = pool.Surface;
				if (!view.Contains(s.ToPoint()))
					continue;
				float k = FxSafety.Intensity(Main.myPlayer, s, CircleRadius) * (0.3f + 0.6f * pool.Fill);
				PoolCircle.DrawRunes(sb, s, time * (0.3f + pool.Fill), 1f, 1f, FxColor.Glow(Deep, k), Squash);
				for (int slot = 0; slot < pool.Slots; slot++)
					if (!pool.Tune[slot].IsEmpty)
						DrawTuneCrystal(sb, pool, slot, time);
			}
			sb.End();
		}

		/// <summary>M3 T2-A: a crystal in a tuning slot floats over the water (one slot: in the middle; two: side by side), tinted like its item icon. Motion from real time, drawn only.</summary>
		private static void DrawTuneCrystal(SpriteBatch sb, ManaPoolTE pool, int slot, float time)
		{
			int type = ModContent.ItemType<ArcaneCrystal>();
			Main.instance.LoadItem(type);
			Texture2D tex = TextureAssets.Item[type].Value;
			Rectangle frame = Main.itemAnimations[type] != null ? Main.itemAnimations[type].GetFrame(tex) : tex.Frame();
			float side = pool.Level >= 1 ? (slot == 0 ? -12f : 12f) : 0f;
			float bob = MathF.Sin(time * 1.5f + slot * 1.7f + pool.Position.X) * 2.5f;
			Vector2 world = pool.Surface + new Vector2(side, -14f + bob);
			CrystalData data = pool.Tune[slot];
			float scale = Math.Min(1f, 20f / Math.Max(frame.Width, frame.Height));
			Color tint = Color.Lerp(FxColor.Lit(data.Color, world), data.Color, 0.35f);
			sb.Draw(tex, world - Main.screenPosition, frame, tint, time * 0.8f + slot, frame.Size() / 2f, scale, SpriteEffects.None, 0f);
		}

		/// <summary>A sagging line from the water to the player's chest; bright dashes run along it toward the player.</summary>
		private static void DrawTether(Vector2 from, Player p, float time)
		{
			Vector2 to = p.Center;
			Vector2 mid = (from + to) / 2f + new Vector2(0f, Math.Min(60f, Vector2.Distance(from, to) * 0.25f));
			for (int i = 0; i < TetherPoints; i++) {
				float t = i / (float)(TetherPoints - 1);
				float u = 1f - t;
				tether[i] = u * u * from + 2f * u * t * mid + t * t * to;
			}
			float k = FxSafety.Intensity(p.whoAmI, mid, Vector2.Distance(from, to) / 2f) * 0.5f;
			for (int i = 0; i < TetherPoints - 1; i++) {
				float wave = 0.35f + 0.65f * MathF.Max(0f, MathF.Sin(time * 9f - i * 0.9f));
				Color c = FxColor.Glow(Color.Lerp(Deep, ManaColor, i / (float)TetherPoints), k * wave);
				FxPrim.Line(tether[i], tether[i + 1], 1.5f, c, c);
			}
		}
	}
}
