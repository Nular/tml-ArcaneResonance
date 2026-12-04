using System;
using System.Collections.Generic;
using ArcaneResonance.Common;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Glyphs;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual
{
	/// <summary>
	/// M3 R3 阵心回显: whatever sits in a 阵心 (RiteCoreTE.Core, a crystal) and whatever work item rests on it
	/// (RiteCoreTE.Work: a book being rebound, a weapon being inlaid...) floats and slowly turns just above the
	/// core, client-only. Both fields are already fully synced over NetSend/NetReceive (round2-plan-review.md 4),
	/// so this class only reads them and draws; nothing new goes over the network and nothing runs on a
	/// dedicated server (every entry point below is guarded by Main.dedServ, directly or through FxSystem).
	/// A crystal gets a slow planar turn (it is a flat placeholder sprite, Item.color-tinted, see ArcaneCrystal.cs);
	/// a book gets a pseudo-3D page-turn (X scale swings through cos, matching user's "绕竖轴的伪 3D 翻转");
	/// any other work item (a weapon mid-inlay) gets the same planar turn as the crystal. Running a rite speeds the
	/// turn up and brightens the glow a little (user: "仪式进行中可以加速旋转或变亮").
	/// </summary>
	public sealed class RiteCoreFx : ModSystem
	{
		/// <summary>Soft gold used for the work item's halo when there is no crystal in the core to take its colour from.</summary>
		private static readonly Color WorkFallbackGlow = new(225, 195, 130);

		private const float ViewRange = 2000f;
		private const float FloatHeight = 30f; // ~1.9 tile above the core, inside the user's 1.5-2 格 range
		private const float SideOffset = 14f; // keeps core and work apart when both are shown

		private static readonly List<RiteCoreTE> visible = new();

		// M3 R4: per core, a turn phase in seconds advanced by real time * speed, so the 1.6x speed of a running rite does not make the
		// sprites jump when it starts or ends (time * speed did: at time = 1000 s the step was hundreds of radians).
		private static readonly Dictionary<int, float> phases = new();
		private static float lastDraw;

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
			visible.Clear();
			phases.Clear();
		}

		private static Vector2 Camera => Main.screenPosition + new Vector2(Main.screenWidth, Main.screenHeight) / 2f;

		/// <summary>A light tint and the occasional glint; the floating sprites themselves are drawn in <see cref="Draw"/>.</summary>
		public override void PostUpdateEverything()
		{
			if (Main.dedServ)
				return;
			Vector2 camera = Camera;
			float boost = 1f;
			foreach (RiteCoreTE r in RiteCoreTE.All) {
				if (r.Core.IsEmpty && r.Work.IsAir)
					continue;
				if (r.Center.Distance(camera) > ViewRange)
					continue;
				bool both = !r.Core.IsEmpty && !r.Work.IsAir;
				boost = r.Running ? 1.4f : 1f;
				if (!r.Core.IsEmpty)
					SpawnHalo(r.Center + new Vector2(both ? -SideOffset : 0f, -FloatHeight), r.Core.Color, boost);
				if (!r.Work.IsAir)
					SpawnHalo(r.Center + new Vector2(both ? SideOffset : 0f, -FloatHeight), r.Core.IsEmpty ? WorkFallbackGlow : r.Core.Color, boost);
			}
		}

		/// <summary>A dim light plus a rare orbiting glint; counts follow FxQuality so it respects the effect quality setting.</summary>
		private static void SpawnHalo(Vector2 at, Color color, float boost)
		{
			Lighting.AddLight(at, color.ToVector3() * 0.22f * boost);
			if (Main.rand.NextFloat() >= FxQuality.Particles(4) / 60f * boost)
				return;
			FxParticles.Spawn(new FxParticle {
				Anchor = at,
				Angle = Main.rand.NextFloat(MathHelper.TwoPi),
				AngularSpeed = 0.04f,
				Radius = 14f,
				Scale = 0.16f,
				ScaleEnd = 0f,
				Color = color,
				Glow = true,
				MaxLife = 40,
				Motion = FxMotion.Orbit,
				Sprite = FxSprite.Spark,
			});
		}

		private static void Draw()
		{
			visible.Clear();
			Vector2 camera = Camera;
			foreach (RiteCoreTE r in RiteCoreTE.All) {
				if (r.Core.IsEmpty && r.Work.IsAir)
					continue;
				if (r.Center.Distance(camera) > ViewRange)
					continue;
				visible.Add(r);
			}
			if (visible.Count == 0)
				return;

			float dt = FrameClock.RealDelta(ref lastDraw);
			SpriteBatch sb = Main.spriteBatch;
			FxDraw.BeginWorld(sb);
			foreach (RiteCoreTE r in visible) {
				float speed = r.Running ? 1.6f : 1f;
				phases.TryGetValue(r.ID, out float phase);
				phase = (phase + dt * speed) % 3600f;
				phases[r.ID] = phase;
				float brightBoost = r.Running ? 0.15f : 0f;
				bool both = !r.Core.IsEmpty && !r.Work.IsAir;
				if (!r.Core.IsEmpty)
					DrawCrystal(sb, r, phase, brightBoost, both ? -SideOffset : 0f);
				if (!r.Work.IsAir)
					DrawWork(sb, r, phase, brightBoost, both ? SideOffset : 0f);
			}
			sb.End();
		}

		/// <summary>The crystal in the core: a slow planar spin, tinted by its aspect colour like the item icon is.</summary>
		private static void DrawCrystal(SpriteBatch sb, RiteCoreTE r, float phase, float brightBoost, float xOffset)
		{
			int type = ModContent.ItemType<ArcaneCrystal>();
			Main.instance.LoadItem(type);
			Texture2D tex = TextureAssets.Item[type].Value;
			Rectangle frame = Main.itemAnimations[type] != null ? Main.itemAnimations[type].GetFrame(tex) : tex.Frame();
			float bobY = MathF.Sin(phase * 1.3f + r.ID) * 4f;
			Vector2 world = r.Center + new Vector2(xOffset, -FloatHeight + bobY);
			float rotation = phase * 1.1f + r.ID;
			float scale = Math.Min(1f, 22f / Math.Max(frame.Width, frame.Height));
			Color tint = Color.Lerp(FxColor.Lit(r.Core.Color, world), r.Core.Color, 0.25f + brightBoost); // never pure black at night
			sb.Draw(tex, world - Main.screenPosition, frame, tint, rotation, frame.Size() / 2f, scale, SpriteEffects.None, 0f);
		}

		/// <summary>The work item on the core. A book gets a page-turn (X scale swings through 0); anything else spins flat.</summary>
		private static void DrawWork(SpriteBatch sb, RiteCoreTE r, float phase, float brightBoost, float xOffset)
		{
			int type = r.Work.type;
			Main.instance.LoadItem(type);
			Texture2D tex = TextureAssets.Item[type].Value;
			Rectangle frame = Main.itemAnimations[type] != null ? Main.itemAnimations[type].GetFrame(tex) : tex.Frame();
			float bobY = MathF.Sin(phase * 1.3f + r.ID + 1.7f) * 4f;
			Vector2 world = r.Center + new Vector2(xOffset, -FloatHeight + bobY);
			float scale = Math.Min(1f, 22f / Math.Max(frame.Width, frame.Height));
			// Its own colours stay (it is a real item sprite, not a tintable placeholder); only lighting dims it.
			Color tint = Color.Lerp(FxColor.Lit(Color.White, world), Color.White, 0.25f + brightBoost);

			if (r.Work.ModItem is GlyphBook) {
				float raw = MathF.Cos(phase * 0.9f + r.ID);
				float signedScaleX = (raw >= 0f ? 1f : -1f) * Math.Max(MathF.Abs(raw), 0.12f) * scale;
				sb.Draw(tex, world - Main.screenPosition, frame, tint, 0f, frame.Size() / 2f, new Vector2(signedScaleX, scale), SpriteEffects.None, 0f);
			}
			else {
				float rotation = phase * 1.0f + r.ID + 1.7f;
				sb.Draw(tex, world - Main.screenPosition, frame, tint, rotation, frame.Size() / 2f, scale, SpriteEffects.None, 0f);
			}
		}
	}
}
