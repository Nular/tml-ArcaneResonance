using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.World.DiscordTide;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.World.Tuning
{
	/// <summary>
	/// Client-only visuals of the tuning towers (M3 T2-A): the beams between towers (the 32x10 strip art, tiled along the line and scrolled by real
	/// time, tinted from the colour of one tower to the other), a glow on every crystal ball, the crystal floating over a tower that holds one, and
	/// motes that run along each beam. Behind NPCs, glow through <see cref="FxSafety.Intensity"/>, counts through <see cref="FxQuality"/>.
	/// Ticks: the brightness of each beam and the motes are worked out in <see cref="PostUpdateEverything"/>; <see cref="Draw"/> only reads them
	/// (the scroll and the pulse are motion that exists on screen only, from Main.GlobalTimeWrappedHourly, the same at 60 and 240 Hz).
	/// </summary>
	public sealed class TuningFx : ModSystem
	{
		private static readonly Color Pale = new(190, 215, 255);
		private const float BeamHeight = 10f, SegmentLength = 32f;

		private static Asset<Texture2D> beamTexture;
		private static float[] beamLight = Array.Empty<float>();

		public override void Load()
		{
			if (Main.dedServ)
				return;
			beamTexture = ModContent.Request<Texture2D>("ArcaneResonance/Content/World/Tuning/TuningBeam");
			FxSystem.DrawWorldBehindNPCs += Draw;
		}

		public override void Unload()
		{
			if (!Main.dedServ)
				FxSystem.DrawWorldBehindNPCs -= Draw;
			beamTexture = null;
		}

		private static Rectangle ScreenWorld => new((int)Main.screenPosition.X - 300, (int)Main.screenPosition.Y - 300, Main.screenWidth + 600, Main.screenHeight + 600);

		/// <summary>A challenged tower tints its own end of the beam until the tide ends.</summary>
		public static Color ColorOf(TuningTowerTE t)
		{
			if (DiscordTideSystem.Tower == t.CenterTile.ToPoint())
				return Color.Lerp(new Color(190, 96, 255), new Color(202, 242, 87), 0.5f + 0.5f * MathF.Sin(Main.GameUpdateCount * 0.07f));
			return t.Crystal.IsEmpty ? Pale : t.Crystal.Color;
		}

		public override void PostUpdateEverything()
		{
			if (Main.dedServ || Main.gamePaused || Main.gameMenu)
				return;
			IReadOnlyList<TowerBeam> beams = TuningNetwork.Beams;
			if (beamLight.Length != beams.Count)
				beamLight = new float[beams.Count];
			Rectangle view = ScreenWorld;
			for (int i = 0; i < beams.Count; i++) {
				TowerBeam b = beams[i];
				Vector2 mid = (b.From + b.To) / 2f;
				beamLight[i] = 0f;
				if (!view.Contains(mid.ToPoint()) && !view.Contains(b.From.ToPoint()) && !view.Contains(b.To.ToPoint()))
					continue;
				beamLight[i] = FxSafety.Intensity(Main.myPlayer, mid, b.Length / 2f);
				Lighting.AddLight(mid, Color.Lerp(ColorOf(b.A), ColorOf(b.B), 0.5f).ToVector3() * 0.25f);
				// Motes running along the line.
				if (Main.rand.NextFloat() < FxQuality.Particles(10) / 60f) {
					bool forward = Main.rand.NextBool();
					Vector2 from = forward ? b.From : b.To, to = forward ? b.To : b.From;
					FxParticles.Spawn(new FxParticle {
						Position = Vector2.Lerp(from, to, Main.rand.NextFloat(0.1f, 0.5f)),
						Velocity = Vector2.Normalize(to - from) * 2.4f,
						Scale = 0.3f,
						ScaleEnd = 0f,
						Color = Color.Lerp(ColorOf(b.A), ColorOf(b.B), Main.rand.NextFloat()),
						Glow = true,
						MaxLife = 70,
						Sprite = FxSprite.Spark,
						Intensity = beamLight[i],
					});
				}
			}
			foreach (TuningTowerTE t in TuningNetwork.Towers) {
				if (!view.Contains(t.Orb.ToPoint()))
					continue;
				Lighting.AddLight(t.Orb, ColorOf(t).ToVector3() * 0.3f);
				if (!t.Crystal.IsEmpty && Main.rand.NextFloat() < FxQuality.Particles(6) / 60f) {
					FxParticles.Spawn(new FxParticle {
						Position = t.Orb + new Vector2(Main.rand.NextFloat(-6f, 6f), -26f),
						Velocity = new Vector2(0f, -0.5f),
						Scale = 0.3f,
						ScaleEnd = 0f,
						Color = t.Crystal.Color,
						Glow = true,
						MaxLife = 60,
						Sprite = FxSprite.Glow,
						Intensity = FxSafety.Intensity(Main.myPlayer, t.Orb, 20f),
					});
				}
			}
		}

		private static void Draw()
		{
			IReadOnlyList<TowerBeam> beams = TuningNetwork.Beams;
			IReadOnlyList<TuningTowerTE> towers = TuningNetwork.Towers;
			if (beamTexture == null || !beamTexture.IsLoaded || (beams.Count == 0 && towers.Count == 0))
				return;
			Rectangle view = ScreenWorld;
			SpriteBatch sb = Main.spriteBatch;
			float time = Main.GlobalTimeWrappedHourly;
			Texture2D strip = beamTexture.Value;
			float scroll = time * 28f % SegmentLength;
			FxDraw.BeginWorld(sb);

			for (int i = 0; i < beams.Count && i < beamLight.Length; i++) {
				if (beamLight[i] <= 0f)
					continue;
				TowerBeam b = beams[i];
				Vector2 d = b.To - b.From;
				float length = d.Length();
				if (length < 1f)
					continue;
				Vector2 dir = d / length;
				float rotation = d.ToRotation();
				Color a = ColorOf(b.A), c = ColorOf(b.B);
				float pulse = 0.8f + 0.2f * MathF.Sin(time * 3f + i);
				for (float x = -scroll; x < length; x += SegmentLength) {
					float start = Math.Max(x, 0f), end = Math.Min(x + SegmentLength, length);
					int w = (int)MathF.Ceiling(end - start);
					if (w <= 0)
						continue;
					Color tint = FxColor.Glow(Color.Lerp(a, c, (start + end) / (2f * length)), beamLight[i] * pulse);
					sb.Draw(strip, b.From + dir * start - Main.screenPosition, new Rectangle((int)(start - x), 0, w, strip.Height), tint, rotation,
						new Vector2(0f, strip.Height / 2f), new Vector2(1f, BeamHeight / strip.Height * 0.8f), SpriteEffects.None, 0f);
				}
			}

			Texture2D glow = FxTextures.Glow;
			foreach (TuningTowerTE t in towers) {
				if (!view.Contains(t.Orb.ToPoint()))
					continue;
				float k = FxSafety.Intensity(Main.myPlayer, t.Orb, 24f);
				float pulse = 0.65f + 0.35f * MathF.Sin(time * 2.2f + t.Position.X);
				if (glow != null)
					sb.Draw(glow, t.Orb - Main.screenPosition, null, FxColor.Glow(ColorOf(t), k * pulse * 0.8f), 0f, glow.Size() / 2f, 0.9f, SpriteEffects.None, 0f);
				if (!t.Crystal.IsEmpty)
					DrawCrystal(sb, t, time);
			}
			sb.End();
		}

		/// <summary>The held crystal turns slowly over the ball, tinted like its item icon.</summary>
		private static void DrawCrystal(SpriteBatch sb, TuningTowerTE t, float time)
		{
			int type = ModContent.ItemType<ArcaneCrystal>();
			Main.instance.LoadItem(type);
			Texture2D tex = TextureAssets.Item[type].Value;
			Rectangle frame = Main.itemAnimations[type] != null ? Main.itemAnimations[type].GetFrame(tex) : tex.Frame();
			float bob = MathF.Sin(time * 1.6f + t.Position.X) * 3f;
			Vector2 world = t.Orb + new Vector2(0f, -26f + bob);
			float scale = Math.Min(1f, 22f / Math.Max(frame.Width, frame.Height));
			Color tint = Color.Lerp(FxColor.Lit(t.Crystal.Color, world), t.Crystal.Color, 0.35f);
			sb.Draw(tex, world - Main.screenPosition, frame, tint, time * 0.9f, frame.Size() / 2f, scale, SpriteEffects.None, 0f);
		}
	}
}
