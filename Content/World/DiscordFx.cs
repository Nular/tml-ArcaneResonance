using System.Collections.Generic;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Content.Ritual.Purify;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.World
{
	/// <summary>
	/// Client visuals of discord land (chosen-design 6.2 / 6.3). Particles sit on still tiles only (M1-2), behind NPCs,
	/// counts through FxQuality:
	///   change   each tile that turns discord throws up purple sparks and a dark puff; each one purified, gold-white sparks;
	///   ambient  a few purple motes rise from exposed discord blocks on screen (sampled, never a scan of every tile).
	/// The veins on the blocks themselves are drawn by <see cref="DiscordTileBase.PostDraw"/>.
	/// </summary>
	public sealed class DiscordFx : ModSystem
	{
		private static readonly Color Smoke = new(60, 30, 80);
		private const int AmbientEvery = 6;
		private static int ambientTimer;

		/// <summary>Client / single player: tiles that just changed (from DiscordLand directly, or its LandFx packet).</summary>
		public static void PlayLand(List<Point> tiles, bool purify)
		{
			if (Main.dedServ)
				return;
			int per = FxQuality.Particles(6);
			foreach (Point t in tiles) {
				Vector2 c = new(t.X * 16 + 8f, t.Y * 16 + 8f);
				for (int i = 0; i < per; i++) {
					float a = -MathHelper.PiOver2 + Main.rand.NextFloat(-1.1f, 1.1f);
					FxParticles.Spawn(new FxParticle {
						Position = c + Main.rand.NextVector2Square(-7f, 7f),
						Velocity = a.ToRotationVector2() * Main.rand.NextFloat(0.8f, 2.4f),
						Drag = 0.93f,
						Scale = 0.3f,
						ScaleEnd = 0f,
						Color = purify ? (i % 3 == 0 ? Color.White : PurifyFx.Gold) : DiscordTileBase.VeinColor,
						Glow = true,
						MaxLife = 28 + Main.rand.Next(14),
						Sprite = i % 2 == 0 ? FxSprite.Spark : FxSprite.Glow,
						Intensity = 0.7f,
					});
				}
				if (!purify) {
					// A lit (not glowing) puff: darkens in a dark cave like real smoke.
					FxParticles.Spawn(new FxParticle {
						Position = c,
						Velocity = new Vector2(0f, -0.5f),
						Drag = 0.97f,
						Scale = 0.9f,
						ScaleEnd = 1.4f,
						Color = Smoke * 0.6f,
						Glow = false,
						MaxLife = 45,
						Sprite = FxSprite.Glow,
					});
				}
			}
		}

		public override void PostUpdateEverything()
		{
			if (Main.dedServ || Main.gameMenu || ++ambientTimer < AmbientEvery)
				return;
			ambientTimer = 0;
			int samples = FxQuality.Particles(30);
			int x0 = (int)(Main.screenPosition.X / 16f), y0 = (int)(Main.screenPosition.Y / 16f);
			int w = Main.screenWidth / 16 + 2, h = Main.screenHeight / 16 + 2;
			for (int s = 0; s < samples; s++) {
				int x = x0 + Main.rand.Next(w), y = y0 + Main.rand.Next(h);
				if (!WorldGen.InWorld(x, y, 2))
					continue;
				Tile t = Main.tile[x, y];
				if (!t.HasTile || DiscordLand.OriginalOf(t.TileType) <= 0)
					continue;
				Tile above = Main.tile[x, y - 1];
				if (above.HasTile && Main.tileSolid[above.TileType])
					continue; // buried: nothing to rise into
				FxParticles.Spawn(new FxParticle {
					Position = new Vector2(x * 16 + Main.rand.NextFloat(16f), y * 16),
					Velocity = new Vector2(Main.rand.NextFloat(-0.25f, 0.25f), -Main.rand.NextFloat(0.4f, 0.9f)),
					Drag = 0.995f,
					Scale = Main.rand.NextFloat(0.18f, 0.3f),
					ScaleEnd = 0f,
					Spin = 0.05f,
					Color = DiscordTileBase.VeinColor,
					Glow = true,
					MaxLife = 70 + Main.rand.Next(40),
					Sprite = Main.rand.NextBool(3) ? FxSprite.Spark : FxSprite.Glow,
					Intensity = 0.5f,
				});
			}
		}
	}
}
