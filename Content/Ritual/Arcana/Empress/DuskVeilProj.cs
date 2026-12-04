using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.Empress
{
	/// <summary>
	/// 暮帘 base effect (chosen-design 5.3: "15 秒暮帘：周围变暗，敌弹飞行速度 −10%"). A flat ring of dusk settles where the caster stands, radius 30 tiles, and does not move.
	/// Inside it the light dims (a soft dark disc under the NPCs, at most 30% dark, so enemies and players stay as readable as before) and, for 15 s, every hostile projectile an enemy
	/// fires inside it leaves 10% slower (<see cref="VeilSlowGlobal"/>, decided on the server / single player in OnSpawn, like the sky seal's zone). It does no damage.
	/// Timers run on the tick (age from timeLeft); PreDraw only reads. Who counts: the owner's client spawns it (netImportant, so a client that joins later gets it), the
	/// zone is made by the server / single player on the first AI call.
	/// </summary>
	public sealed class DuskVeilProj : ModProjectile
	{
		public const int Duration = 15 * 60;
		public const float Radius = 30 * 16f;
		public const float SlowFactor = 0.9f;
		private const int FadeTicks = 60;
		private static readonly Vector2 Squash = new(1f, 0.3f);
		/// <summary>The veil's own colour: dusk violet; gold (order) and pale blue (air) are the aspect colours of the signature.</summary>
		private static readonly Color Dusk = new(150, 95, 210);

		private static readonly MagicCircle Rim = new MagicCircle()
			.Ring(Radius, 3f)
			.Ticks(64, Radius - 16f, Radius - 4f, 1.5f, spin: 0.03f)
			.Runes(16, Radius - 34f, 1.2f, spin: 0.05f)
			.Ring(Radius * 0.62f, 2f, alpha: 0.7f)
			.Star(5, 2, Radius * 0.5f, 2f, spin: -0.08f, alpha: 0.7f);

		public override string LocalizationCategory => "M4ArcanaEmpress.Projectiles";

		public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.MagicMissile}";

		public override void SetDefaults()
		{
			Projectile.width = 16;
			Projectile.height = 16;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.penetrate = -1;
			Projectile.timeLeft = Duration;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.hide = true; // drawn through DrawBehind
			Projectile.netImportant = true;
		}

		private float Age => Duration - Projectile.timeLeft;

		private float Fade => Math.Clamp(MathF.Min(Age / FadeTicks, Projectile.timeLeft / (float)FadeTicks), 0f, 1f);

		private static Color Gold => AspectRegistry.Get(AspectRegistry.Order).Color;

		private static Color Sky => AspectRegistry.Get(AspectRegistry.Air).Color;

		public override void AI()
		{
			Projectile.velocity = Vector2.Zero;
			SyncAge();
			// Server / single player, first AI call (a flag in localAI[0]): the slow zone, the one decision that changes what an enemy fires.
			if (Projectile.localAI[0] == 0f && Main.netMode != NetmodeID.MultiplayerClient) {
				Projectile.localAI[0] = 1f;
				VeilSlowGlobal.Add(Projectile.Center, Radius, (uint)Projectile.timeLeft);
			}
			Lighting.AddLight(Projectile.Center, Dusk.ToVector3() * 0.12f * Fade);
			if (Main.dedServ)
				return;
			if (Age == 1)
				CastFx();
			AmbientFx();
		}

		/// <summary>timeLeft is not part of the projectile packet: the owner writes the age into ai[0] once a second and every other client pulls its own in line when it is behind (as the universal domain does).</summary>
		private void SyncAge()
		{
			if (Projectile.owner == Main.myPlayer) {
				if (Age % 60 == 1) {
					Projectile.ai[0] = Age;
					Projectile.netUpdate = true;
				}
			}
			else if (Projectile.ai[0] > Age + 30)
				Projectile.timeLeft = Duration - (int)Projectile.ai[0];
		}

		private void CastFx()
		{
			float k = FxSafety.Intensity(Projectile.owner, Projectile.Center, Radius);
			FxParticles.Burst(Projectile.Center, 60, 7f, Dusk, 0.4f, 44, glow: true, FxLayer.BehindNPCs, k);
			FxParticles.Burst(Projectile.Center, 32, 4f, Gold, 0.34f, 40, glow: true, FxLayer.BehindNPCs, k);
			Terraria.Audio.SoundEngine.PlaySound(SoundID.Item29 with { Pitch = -0.6f, Volume = 0.8f }, Projectile.Center);
		}

		/// <summary>The curtain: motes of three colours let down from above the ring, slowly, over the whole disc. World particles stay where they are born (the veil does not move).</summary>
		private void AmbientFx()
		{
			float budget = FxSafety.ParticleScale(Projectile.owner) * Fade;
			float k = FxSafety.Intensity(Projectile.owner, Projectile.Center, Radius);
			float n = FxQuality.Particles(3) * budget;
			int count = (int)n + (Main.rand.NextFloat() < n % 1f ? 1 : 0);
			for (int i = 0; i < count; i++) {
				float a = Main.rand.NextFloat(MathHelper.TwoPi);
				float r = MathF.Sqrt(Main.rand.NextFloat()) * Radius * 0.95f;
				Color c = Main.rand.Next(3) switch { 0 => Dusk, 1 => Gold, _ => Sky };
				FxParticles.Spawn(new FxParticle {
					Position = Projectile.Center + new Vector2(MathF.Cos(a) * r, MathF.Sin(a) * r * Squash.Y) - new Vector2(0f, Main.rand.NextFloat(140f, 260f)),
					Velocity = new Vector2(Main.rand.NextFloat(-0.15f, 0.15f), Main.rand.NextFloat(0.7f, 1.5f)),
					Drag = 0.995f,
					Scale = Main.rand.NextFloat(0.16f, 0.28f),
					ScaleEnd = 0.02f,
					Color = Color.Lerp(c, Color.White, Main.rand.NextFloat(0.25f)),
					Glow = true,
					MaxLife = 90 + Main.rand.Next(50),
					Motion = FxMotion.Drift,
					Sprite = Main.rand.NextBool(3) ? FxSprite.Spark : FxSprite.Glow,
					Layer = FxLayer.BehindNPCs,
					Intensity = k,
				});
			}
		}

		public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI) =>
			behindNPCs.Add(index);

		public override bool PreDraw(ref Color lightColor)
		{
			if (!FxPrim.Ready || FxTextures.Glow == null)
				return false;
			float time = Age / 60f;
			Vector2 c = Projectile.Center;
			float fade = Fade;
			float k = FxSafety.Intensity(Projectile.owner, c, Radius) * fade;
			float progress = Math.Clamp(Age / 50f, 0f, 1f);

			// The dimming: a soft dark disc (alpha blended, not glow). Drawn under the NPCs, so nothing that fights is darkened with the ground.
			float dim = 0.30f * fade;
			Main.spriteBatch.Draw(FxTextures.Glow, c - Main.screenPosition, null, new Color(14, 6, 34, 255) * dim, 0f,
				FxTextures.Glow.Size() / 2f, Radius * 2.4f / FxTextures.Glow.Width, Microsoft.Xna.Framework.Graphics.SpriteEffects.None, 0f);

			float mix = 0.5f + 0.5f * MathF.Sin(time * 0.6f);
			// Glow layers sum to <= 1.0 of k: rim 0.4 + rings 0.3 + runes 0.1.
			Color rimColor = FxColor.Glow(Color.Lerp(Dusk, Gold, mix * 0.5f), k * 0.4f);
			FxDraw.BeginPrimsInProjectileDraw();
			{
				Rim.DrawLines(c, time, 1f, progress, rimColor, Squash);
				for (int n = 0; n < 2; n++) {
					float t = ((Age + n * 90f) % 180f) / 180f;
					FxShapes.Ellipse(c, Radius * (0.15f + 0.85f * t), Squash, 2f + 3f * (1f - t), FxColor.Glow(Color.Lerp(Sky, Dusk, t), k * 0.15f * MathF.Sin(t * MathF.PI)));
				}
			}
			FxDraw.EndPrimsInProjectileDraw();
			Rim.DrawRunes(Main.spriteBatch, c, time, 1f, progress, FxColor.Glow(Color.Lerp(Dusk, Sky, 0.5f), k * 0.1f), Squash);
			return false;
		}
	}

	/// <summary>
	/// The veil's second half (server / single player): while a veil zone is on, a hostile projectile fired by an NPC inside it is slowed to <see cref="DuskVeilProj.SlowFactor"/>.
	/// Decided in OnSpawn before the spawn is sent, so clients get the slower projectile and no side recomputes it. Anything slower than 2 px per tick is left alone.
	/// shortcut: zones are a plain list checked on every hostile spawn; a few at a time (one per sigil, 15 s). Upgrade if sigils ever number in the dozens.
	/// </summary>
	public sealed class VeilSlowGlobal : GlobalProjectile
	{
		private sealed record Zone(Vector2 Center, float Radius, uint End);

		private static readonly List<Zone> zones = new();

		/// <summary>Server / single player. A zone that lasts <paramref name="ticks"/> from now.</summary>
		public static void Add(Vector2 center, float radius, uint ticks)
		{
			zones.RemoveAll(z => Main.GameUpdateCount >= z.End);
			zones.Add(new Zone(center, radius, Main.GameUpdateCount + ticks));
		}

		internal static void Clear() => zones.Clear();

		public override void OnSpawn(Projectile projectile, IEntitySource source)
		{
			if (zones.Count == 0 || Main.netMode == NetmodeID.MultiplayerClient || !projectile.hostile || projectile.damage <= 0
				|| source is not EntitySource_Parent { Entity: NPC } || projectile.velocity.LengthSquared() < 4f)
				return;
			foreach (Zone z in zones) {
				if (Main.GameUpdateCount < z.End && Vector2.DistanceSquared(projectile.Center, z.Center) <= z.Radius * z.Radius) {
					projectile.velocity *= DuskVeilProj.SlowFactor;
					return;
				}
			}
		}
	}

	public sealed class VeilSlowSystem : ModSystem
	{
		public override void ClearWorld() => VeilSlowGlobal.Clear();

		public override void Unload() => VeilSlowGlobal.Clear();
	}
}
