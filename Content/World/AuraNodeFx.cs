using System;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.World
{
	/// <summary>
	/// Client-only look of aura nodes: a small upright magic circle slowly turning around a soft core in the node's aspect colour,
	/// with a few motes orbiting it. Behind NPCs, glow capped by FxSafety; glowing aspects also add a little light.
	/// </summary>
	public sealed class AuraNodeFx : ModSystem
	{
		private const float Radius = 26f;
		private const float ViewRange = 1400f;

		private static readonly MagicCircle Circle = new MagicCircle()
			.Ring(Radius, 1.5f)
			.Ticks(12, Radius - 5f, Radius - 1f, 1f, spin: 0.3f)
			.Star(6, 2, Radius - 6f, 1.2f, spin: -0.4f)
			.Runes(6, Radius + 8f, 0.6f, spin: 0.2f, alpha: 0.7f)
			.Ring(7f, 1.5f);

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

		private static Vector2 ScreenCenter => Main.screenPosition + new Vector2(Main.screenWidth, Main.screenHeight) / 2f;

		private static Vector2 Bob(AuraNode n) => n.World + new Vector2(0f, MathF.Sin(Main.GlobalTimeWrappedHourly * 1.3f + n.X) * 4f);

		public override void PostUpdateEverything()
		{
			if (Main.dedServ)
				return;
			Vector2 sc = ScreenCenter;
			foreach (AuraNode n in AuraNodeSystem.Nodes) {
				if (Vector2.Distance(n.World, sc) > ViewRange)
					continue;
				AspectDef a = AspectRegistry.Get(n.Aspect);
				if (a.Glows)
					Lighting.AddLight(n.World, a.Color.ToVector3() * 0.35f);
				if (Main.rand.NextFloat() < FxQuality.Particles(4) / 10f)
					FxParticles.Spawn(new FxParticle {
						Anchor = n.World,
						Angle = Main.rand.NextFloat(MathHelper.TwoPi),
						AngularSpeed = Main.rand.NextFloat(0.02f, 0.05f),
						Radius = Radius * Main.rand.NextFloat(0.8f, 1.6f),
						RadiusSpeed = 0.15f,
						Scale = 0.14f,
						ScaleEnd = 0f,
						Color = a.Color,
						Glow = a.Glows,
						MaxLife = 90,
						Motion = FxMotion.Orbit,
					});
			}
		}

		private static void Draw()
		{
			if (!FxPrim.Ready || AuraNodeSystem.Nodes.Count == 0)
				return;
			float time = Main.GlobalTimeWrappedHourly;
			Vector2 sc = ScreenCenter;
			FxPrim.Begin();
			int shown = 0;
			foreach (AuraNode n in AuraNodeSystem.Nodes) {
				if (Vector2.Distance(n.World, sc) > ViewRange)
					continue;
				shown++;
				float k = FxSafety.Intensity(Main.myPlayer, n.World, Radius) * 0.6f;
				Circle.DrawLines(Bob(n), time, 1f, 1f, FxColor.Glow(AspectRegistry.Get(n.Aspect).Color, k), Vector2.One);
			}
			FxPrim.Flush();
			if (shown == 0)
				return;
			SpriteBatch sb = Main.spriteBatch;
			FxDraw.BeginWorld(sb);
			foreach (AuraNode n in AuraNodeSystem.Nodes) {
				if (Vector2.Distance(n.World, sc) > ViewRange)
					continue;
				Color col = AspectRegistry.Get(n.Aspect).Color;
				float k = FxSafety.Intensity(Main.myPlayer, n.World, Radius) * 0.6f;
				Vector2 at = Bob(n);
				Circle.DrawRunes(sb, at, time, 1f, 1f, FxColor.Glow(col, k), Vector2.One);
				float pulse = 0.8f + 0.2f * MathF.Sin(time * 2f + n.Y);
				sb.Draw(FxTextures.Glow, at - Main.screenPosition, null, FxColor.Glow(col, k * pulse), 0f, FxTextures.Glow.Size() / 2f, 0.7f, SpriteEffects.None, 0f);
				sb.Draw(FxTextures.Glow, at - Main.screenPosition, null, FxColor.Glow(Color.White, k * 0.5f), 0f, FxTextures.Glow.Size() / 2f, 0.25f, SpriteEffects.None, 0f);
			}
			sb.End();
		}
	}
}
