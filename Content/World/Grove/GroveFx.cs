using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.World.Grove
{
	/// <summary>
	/// Client visuals of the grove. Everything advances in game ticks (PostUpdateEverything and the packet handler); the particle system
	/// itself does the drawing, so 60 and 240 Hz look the same. Counts go through <see cref="FxQuality"/>, brightness through the
	/// additive glow colour (<see cref="FxColor.Glow"/>), and the particles sit on still ground or rise slowly, never over monsters.
	///   growth   each converted tile throws up a few leaf-green sparks (first <see cref="MaxBurstTiles"/> tiles of a batch);
	///   ambient  every <see cref="AmbientEvery"/> ticks a standing altar within <see cref="AmbientRange"/> of the local player lets one pale mote rise.
	/// The altar's own glow is drawn by <see cref="GroveAltarTile.PostDraw"/>.
	/// </summary>
	public sealed class GroveFx : ModSystem
	{
		public const int MaxBurstTiles = 6;
		public const int AmbientEvery = 6;
		public const float AmbientRange = 60 * 16f;
		private static readonly Color Pale = new(210, 255, 200);
		private static int ambientTimer;

		/// <summary>Client / single player: tiles that just turned into grove (from the altar directly, or its GrowFx packet).</summary>
		public static void PlayGrow(List<Point> tiles)
		{
			if (Main.dedServ)
				return;
			int per = FxQuality.Particles(4);
			int shown = Math.Min(tiles.Count, MaxBurstTiles);
			for (int n = 0; n < shown; n++) {
				Vector2 c = new(tiles[n].X * 16 + 8f, tiles[n].Y * 16 + 8f);
				for (int i = 0; i < per; i++) {
					float a = -MathHelper.PiOver2 + Main.rand.NextFloat(-1.2f, 1.2f);
					FxParticles.Spawn(new FxParticle {
						Position = c + Main.rand.NextVector2Square(-7f, 7f),
						Velocity = a.ToRotationVector2() * Main.rand.NextFloat(0.6f, 1.8f),
						Drag = 0.94f,
						Scale = 0.3f,
						ScaleEnd = 0f,
						Color = i % 3 == 0 ? Pale : GroveAltarTile.LeafGreen,
						Glow = true,
						MaxLife = 26 + Main.rand.Next(14),
						Sprite = i % 2 == 0 ? FxSprite.Spark : FxSprite.Glow,
						Intensity = 0.7f,
					});
				}
			}
		}

		public override void PostUpdateEverything()
		{
			if (Main.dedServ || Main.gamePaused || ++ambientTimer < AmbientEvery)
				return;
			ambientTimer = 0;
			List<GroveAltarTE> altars = GroveAltarTE.All;
			if (altars.Count == 0 || FxQuality.Particles(1) <= 0)
				return;
			Vector2 me = Main.LocalPlayer.Center;
			for (int i = 0; i < altars.Count && i < GroveAltarTE.MaxAltars; i++) {
				if (altars[i].Center.Distance(me) > AmbientRange)
					continue;
				FxParticles.Spawn(new FxParticle {
					Position = altars[i].Center + new Vector2(Main.rand.NextFloat(-14f, 14f), Main.rand.NextFloat(-6f, 10f)),
					Velocity = new Vector2(Main.rand.NextFloat(-0.25f, 0.25f), -Main.rand.NextFloat(0.3f, 0.9f)),
					Drag = 0.99f,
					Scale = 0.28f,
					ScaleEnd = 0f,
					Color = Pale,
					Glow = true,
					MaxLife = 70 + Main.rand.Next(40),
					Sprite = FxSprite.Glow,
					Intensity = 0.6f,
				});
			}
		}
	}

	/// <summary>
	/// 奥术林地 as a biome (M3 T2-B): active with at least <see cref="MinBlocks"/> grove blocks in the player's scene. Music is the vanilla forest
	/// theme, day or night. Surface background and water stay vanilla. Used for spawning the grove creatures (<see cref="GroveHare"/>, <see cref="GroveWisp"/>).
	/// shortcut: no biome buff and no bestiary art (GroveBiome_Icon.png 30x30 and GroveBiome_Background.png 115x65 are optional; tML falls back to a stock icon).
	/// </summary>
	public sealed class GroveBiome : ModBiome
	{
		public const int MinBlocks = 50;

		public override string LocalizationCategory => "M3B.Biomes";

		public override SceneEffectPriority Priority => SceneEffectPriority.BiomeLow;

		public override int Music => Main.dayTime ? MusicID.OverworldDay : MusicID.Night;

		public override bool IsBiomeActive(Player player) => ModContent.GetInstance<GroveTileCount>().Blocks >= MinBlocks;
	}

	/// <summary>Counts grove blocks in the scene for <see cref="GroveBiome"/> (tML hands the counts over once per scene refresh).</summary>
	public sealed class GroveTileCount : ModSystem
	{
		public int Blocks;

		public override void TileCountsAvailable(ReadOnlySpan<int> tileCounts) =>
			Blocks = tileCounts[ModContent.TileType<GroveGrassTile>()] + tileCounts[ModContent.TileType<GroveStoneTile>()] + tileCounts[ModContent.TileType<GroveLeafTile>()];
	}
}
