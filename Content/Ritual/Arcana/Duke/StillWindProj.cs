using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.Duke
{
	/// <summary>
	/// 静风咒 base effect (chosen-design 5.3: "20 秒静风领域"). A still ring stands where the sigil was used for 20 s, radius 20 tiles. A hostile projectile that an enemy
	/// fires inside it leaves 10% slower (<see cref="StillWindZones"/>, decided on the server / single player in OnSpawn, so every side sees the same shot); a player's
	/// own projectiles are not touched. It deals no damage, so there is nothing for the 6% boss cap (chosen-design 4.7) to cap. It does not move, so its particles stay
	/// where they are born; they hang almost still, which is the picture of the spell. Timers run on the tick (<see cref="Age"/> from timeLeft); Draw only reads.
	/// </summary>
	public sealed class StillWindProj : ModProjectile
	{
		public const int Duration = StillWindRite.EffectTicks;
		public const float Radius = StillWindRite.FieldRadiusTiles * 16f;
		private const int FadeTicks = 40;
		private static readonly Vector2 Squash = new(1f, 0.26f);

		// Built at its real pixel radius and drawn at scale 1 (MagicCircle note, M1-4): rings that do not spin much (calm) and a small turning mark at the centre.
		private static readonly MagicCircle Rim = new MagicCircle()
			.Ring(Radius, 2.5f)
			.Ring(Radius - 26f, 1.5f, alpha: 0.7f)
			.Ticks(72, Radius - 14f, Radius - 5f, 1.2f, spin: 0.006f)
			.Runes(12, Radius - 54f, 1.2f, spin: 0.01f);

		private static readonly MagicCircle Hub = new MagicCircle()
			.Ring(96f, 1.8f, alpha: 0.85f)
			.Polygon(3, 70f, 1.8f, spin: 0.04f, alpha: 0.8f)
			.Polygon(3, 70f, 1.8f, spin: 0.04f, phase: MathHelper.Pi / 3f, alpha: 0.6f)
			.Ring(26f, 2f);

		public override string LocalizationCategory => "M4ArcanaDuke.Projectiles";

		public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.MagicMissile}";

		public override void SetDefaults()
		{
			Projectile.width = 16;
			Projectile.height = 16;
			Projectile.friendly = false;
			Projectile.penetrate = -1;
			Projectile.timeLeft = Duration;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.hide = true; // drawn through DrawBehind
			// A client that joins mid-effect gets the field only when the projectile is netImportant (MessageBuffer join sync).
			Projectile.netImportant = true;
		}

		private float Age => Duration - Projectile.timeLeft;

		private float Fade => Math.Clamp(MathF.Min(Age / FadeTicks, Projectile.timeLeft / (float)FadeTicks), 0f, 1f);

		private static Color Sea => AspectRegistry.Get(AspectRegistry.Water).Color;

		private static Color Wind => Color.Lerp(AspectRegistry.Get(AspectRegistry.Air).Color, Color.White, 0.45f);

		public override void AI()
		{
			Projectile.velocity = Vector2.Zero;
			// Server / single player, first AI call (a flag in localAI[0], not an age test: the first call may see age 0 or 1): the slow zone, the one decision that changes what an enemy fires.
			if (Projectile.localAI[0] == 0f && Main.netMode != NetmodeID.MultiplayerClient) {
				Projectile.localAI[0] = 1f;
				StillWindZones.Add(Projectile.Center, Radius, (uint)Duration);
			}
			SyncAge();
			Lighting.AddLight(Projectile.Center - new Vector2(0f, 20f), Wind.ToVector3() * 0.25f * Fade);
			if (Main.dedServ)
				return;
			if (Age == 1)
				CastFx();
			AmbientFx();
		}

		/// <summary>timeLeft is not in the projectile packet: the owner writes the age into ai[0] once a second, the others catch up when behind (as the rust field).</summary>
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
			Vector2 at = Projectile.Center - new Vector2(0f, 20f);
			// A breath goes out and stops: a ring of motes that fly out and are held at once.
			FxParticles.Burst(at, 56, 7f, Wind, 0.34f, 46, glow: true, FxLayer.BehindNPCs, k);
			FxParticles.Burst(at, 30, 4f, Sea, 0.3f, 46, glow: true, FxLayer.BehindNPCs, k);
			Terraria.Audio.SoundEngine.PlaySound(SoundID.Item45 with { Pitch = -0.4f, Volume = 0.7f }, Projectile.Center);
		}

		/// <summary>Pale motes hang in the air and barely drift, a few sink slowly; none is blown sideways, which is the point of the spell.</summary>
		private void AmbientFx()
		{
			float budget = FxSafety.ParticleScale(Projectile.owner) * Fade;
			float k = FxSafety.Intensity(Projectile.owner, Projectile.Center, Radius);
			float want = FxQuality.Particles(3) * budget;
			int count = (int)want + (Main.rand.NextFloat() < want % 1f ? 1 : 0);
			for (int i = 0; i < count; i++) {
				float a = Main.rand.NextFloat(MathHelper.TwoPi);
				float r = MathF.Sqrt(Main.rand.NextFloat()) * Radius * 0.95f;
				bool sea = Main.rand.NextBool(3);
				FxParticles.Spawn(new FxParticle {
					Position = Projectile.Center + new Vector2(MathF.Cos(a) * r, MathF.Sin(a) * r * 0.9f - Main.rand.NextFloat(0f, 90f)),
					Velocity = new Vector2(Main.rand.NextFloat(-0.05f, 0.05f), Main.rand.NextFloat(0.02f, 0.14f)),
					Drag = 1f,
					Scale = Main.rand.NextFloat(0.14f, 0.24f),
					ScaleEnd = 0.04f,
					Color = sea ? Sea : Wind,
					Glow = true,
					MaxLife = 60 + Main.rand.Next(30),
					Motion = FxMotion.Drift,
					Sprite = FxSprite.Glow,
					Layer = FxLayer.BehindNPCs,
					Intensity = k,
				});
			}
		}

		public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI)
		{
			behindNPCs.Add(index);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			if (!FxPrim.Ready)
				return false;
			float time = Age / 60f;
			Vector2 c = Projectile.Center - new Vector2(0f, 4f);
			float k = FxSafety.Intensity(Projectile.owner, c, Radius) * Fade;
			float progress = Math.Clamp(Age / 50f, 0f, 1f);
			// Glow layers sum to <= 1.0 of k: rim 0.4 + hub 0.3 + shock 0.1 + runes 0.2.
			Color rimColor = FxColor.Glow(Color.Lerp(Wind, Sea, 0.5f + 0.5f * MathF.Sin(time * 0.25f)), k * 0.4f);
			Color hubColor = FxColor.Glow(Color.Lerp(Sea, Wind, 0.5f + 0.5f * MathF.Sin(time * 0.25f)), k * 0.3f);
			float shockT = Math.Clamp(Age / 36f, 0f, 1f);

			FxDraw.BeginPrimsInProjectileDraw();
			{
				Rim.DrawLines(c, time, 1f, progress, rimColor, Squash);
				Hub.DrawLines(c, time, 1f, progress, hubColor, Squash);
				if (shockT < 1f)
					FxShapes.Ellipse(c, Radius * (0.1f + 0.9f * shockT), Squash, 6f * (1f - shockT) + 1f, FxColor.Glow(Color.White, k * 0.1f * (1f - shockT)));
			}
			FxDraw.EndPrimsInProjectileDraw();

			Rim.DrawRunes(Main.spriteBatch, c, time, 1f, progress, FxColor.Glow(Color.Lerp(Wind, Sea, 0.5f), k * 0.2f), Squash);
			return false;
		}
	}

	/// <summary>
	/// The spell's second half (server / single player): while a zone is on, a hostile projectile fired by an NPC inside it leaves at <see cref="StillWindRite.ShotSlow"/>
	/// of its speed. Decided in OnSpawn before the spawn is sent, like the counter kit's projectile rules, so clients get the slower projectile and no side recomputes it.
	/// A projectile that does no damage (the Duke's sharknado bolt) and one slower than 2 px per tick are left alone, so the counter's own bolts are not slowed twice.
	/// shortcut: zones are a plain list, checked on every hostile spawn; a few at a time (one per sigil, 20 s), so no spatial index. Upgrade if sigils ever number in the dozens.
	/// </summary>
	public sealed class StillWindZones : GlobalProjectile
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
				|| source is not EntitySource_Parent { Entity: NPC })
				return;
			if (projectile.velocity.LengthSquared() < 4f)
				return;
			foreach (Zone z in zones) {
				if (Main.GameUpdateCount < z.End && Vector2.DistanceSquared(projectile.Center, z.Center) <= z.Radius * z.Radius) {
					projectile.velocity *= StillWindRite.ShotSlow;
					return;
				}
			}
		}
	}

	public sealed class StillWindZoneSystem : ModSystem
	{
		public override void ClearWorld() => StillWindZones.Clear();

		public override void Unload() => StillWindZones.Clear();
	}

	/// <summary>
	/// The counter's second half. K3 (<see cref="ShortenBolt"/>, run by the counter kit when a counter-marked Duke fires a sharknado bolt) halves the bolt's life and
	/// marks it; a sharknado (384, or the big one, 386) that a marked bolt or a marked sharknado makes is marked too and lives half as long. This is the plan's
	/// "鲨鱼龙卷寿命 −50%": the Duke's own charge is not touched. All of it runs on the server / single player, where a projectile's owner decides; the server's early Kill
	/// reaches the clients (message 29). Only the projectile's own timeLeft is written, never an NPC's ai[].
	/// </summary>
	public sealed class StillWindShot : GlobalProjectile
	{
		public override bool InstancePerEntity => true;

		/// <summary>The bolt or the tornado piece that the counter shortened.</summary>
		public bool Marked;

		public override bool AppliesToEntity(Projectile entity, bool lateInstantiation) =>
			lateInstantiation && (entity.type == ProjectileID.SharknadoBolt || entity.type == ProjectileID.Sharknado || entity.type == StillWindRite.BigSharknado);

		/// <summary>K3 tweak: called once for each sharknado bolt the marked Duke fires (CounterKitProjectiles.OnSpawn).</summary>
		public static void ShortenBolt(Projectile bolt)
		{
			bolt.timeLeft = Math.Max(1, bolt.timeLeft / 2);
			if (bolt.TryGetGlobalProjectile(out StillWindShot shot))
				shot.Marked = true;
		}

		public override void OnSpawn(Projectile projectile, IEntitySource source)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient || projectile.type == ProjectileID.SharknadoBolt
				|| source is not EntitySource_Parent { Entity: Projectile parent }
				|| !parent.TryGetGlobalProjectile(out StillWindShot from) || !from.Marked)
				return;
			projectile.timeLeft = Math.Max(1, projectile.timeLeft / 2);
			Marked = true;
		}
	}
}
