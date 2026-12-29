using System;
using System.Collections.Generic;
using ArcaneResonance.Common;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Content.Ritual.Arcana.GenericArcana;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.BasicAnchor
{
	/// <summary>
	/// 稳足锚 base effect: an anchor drops out of the air onto the ground at the caster's feet and holds there for 20 s, a ring of 20 tiles round it.
	///   enemies inside that are not bosses are slowed by a fifth (<see cref="AnchorDebuff"/>, put on once every 20 ticks on the server / in single player; vanilla syncs it);
	///   players inside are immune to knockback and fall damage (<see cref="AnchorPlayer"/>, read on each client for its own player).
	/// It slows ordinary enemies (chosen-design 4.7). The two colours are the core's two aspects
	/// (ai[1], ai[2] = aspect + 1, see <see cref="GenericTint"/>); ai[0] carries the age for a client that joins in the middle (the owner writes it once a second).
	/// Drawn behind NPCs and every projectile: lines, sprites and particles only, no filled area (chosen-design 6.3). Timers run in AI; PreDraw only reads, so the speed is the same
	/// at 60 and 240 Hz.
	/// </summary>
	public sealed class AnchorProj : ModProjectile
	{
		public const int Duration = 20 * 60;
		public const float Radius = 20 * 16f;
		private const int FadeTicks = 40;
		private const int DropTicks = 18;
		private const int SlowEvery = 20;
		private static readonly Vector2 Squash = new(1f, 0.26f);

		private static readonly MagicCircle Rim = new MagicCircle()
			.Ring(Radius, 3f)
			.Ticks(72, Radius - 16f, Radius - 4f, 1.5f, spin: 0.02f)
			.Runes(16, Radius - 34f, 1.2f, spin: -0.05f)
			.Ring(Radius - 52f, 2f, alpha: 0.8f);

		private static readonly MagicCircle Hub = new MagicCircle()
			.Ring(110f, 2f, alpha: 0.85f)
			.Star(8, 3, 96f, 2f, spin: -0.1f)
			.Polygon(8, 70f, 2f, spin: 0.12f, alpha: 0.8f)
			.Ring(36f, 2.5f);

		public override string LocalizationCategory => "M4ArcanaBasicAnchor.Projectiles";

		public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.MagicMissile}";

		public override void SetDefaults()
		{
			Projectile.width = 16;
			Projectile.height = 16;
			Projectile.friendly = false; // no damage: it only holds ground
			Projectile.penetrate = -1;
			Projectile.timeLeft = Duration;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.hide = true; // drawn through DrawBehind
			// A client that joins mid-field gets the anchor only when the projectile is netImportant (the same note as the universal domain's field).
			Projectile.netImportant = true;
		}

		private float Age => Duration - Projectile.timeLeft;

		private float Fade => Math.Clamp(MathF.Min(Age / FadeTicks, Projectile.timeLeft / (float)FadeTicks), 0f, 1f);

		public override void AI()
		{
			Projectile.velocity = Vector2.Zero;
			SyncAge();
			Color a = GenericTint.A(Projectile);
			Lighting.AddLight(Projectile.Center - new Vector2(0f, 16f), a.ToVector3() * 0.4f * Fade);
			if (Main.netMode != NetmodeID.MultiplayerClient && Age % SlowEvery == 1)
				SlowEnemies();
			if (Main.dedServ)
				return;
			if (Age == 1)
				CastFx();
			if (Age == DropTicks)
				LandFx();
			AmbientFx();
		}

		/// <summary>The age is not part of the projectile packet, so a client that joins mid-field would start the visual again (same fix as the universal domain's field).</summary>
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

		/// <summary>Server / single player: every non-boss enemy in the ring gets the slow for two beats (so it ends quickly after it leaves).</summary>
		private void SlowEnemies()
		{
			int buff = ModContent.BuffType<AnchorDebuff>();
			foreach (NPC npc in Main.ActiveNPCs) {
				if (npc.friendly || npc.townNPC || npc.lifeMax <= 5 || npc.boss || BossFight.Counts(npc))
					continue;
				if (Vector2.DistanceSquared(npc.Center, Projectile.Center) <= Radius * Radius)
					SigilSystem.MarkCounter(npc, buff, SlowEvery * 2);
			}
		}

		private void CastFx()
		{
			float k = FxSafety.Intensity(Projectile.owner, Projectile.Center, Radius);
			Terraria.Audio.SoundEngine.PlaySound(SoundID.Item37 with { Pitch = -0.4f, Volume = 0.7f }, Projectile.Center);
			FxParticles.Burst(Projectile.Center - new Vector2(0f, 60f), 20, 2f, GenericTint.B(Projectile), 0.3f, 24, glow: true, FxLayer.BehindNPCs, k);
		}

		/// <summary>The anchor lands: a ring of sparks runs out along the ground and a puff of motes goes up.</summary>
		private void LandFx()
		{
			float k = FxSafety.Intensity(Projectile.owner, Projectile.Center, Radius);
			Terraria.Audio.SoundEngine.PlaySound(SoundID.Item14 with { Pitch = -0.6f, Volume = 0.6f }, Projectile.Center);
			int n = FxQuality.Particles(36);
			for (int i = 0; i < n; i++) {
				float ang = MathHelper.TwoPi * i / n;
				FxParticles.Spawn(new FxParticle {
					Position = Projectile.Center,
					Velocity = new Vector2(MathF.Cos(ang) * 7f, MathF.Sin(ang) * 7f * Squash.Y),
					Drag = 0.93f,
					Scale = 0.3f,
					ScaleEnd = 0.04f,
					Color = i % 2 == 0 ? GenericTint.A(Projectile) : GenericTint.B(Projectile),
					Glow = true,
					MaxLife = 34,
					Motion = FxMotion.Drift,
					Sprite = i % 3 == 0 ? FxSprite.Spark : FxSprite.Glow,
					Layer = FxLayer.BehindNPCs,
					Intensity = k,
				});
			}
			FxParticles.Burst(Projectile.Center - new Vector2(0f, 8f), 24, 3f, Color.Lerp(GenericTint.A(Projectile), Color.White, 0.4f), 0.35f, 30, glow: true, FxLayer.BehindNPCs, k);
		}

		/// <summary>Motes sink slowly onto the ground over the whole disc (the anchor holds it down); a few circle the shank.</summary>
		private void AmbientFx()
		{
			float budget = FxSafety.ParticleScale(Projectile.owner) * Fade;
			float k = FxSafety.Intensity(Projectile.owner, Projectile.Center, Radius);
			float sink = FxQuality.Particles(2) * budget;
			int sinkCount = (int)sink + (Main.rand.NextFloat() < sink % 1f ? 1 : 0);
			for (int i = 0; i < sinkCount; i++) {
				float ang = Main.rand.NextFloat(MathHelper.TwoPi);
				float r = MathF.Sqrt(Main.rand.NextFloat()) * Radius * 0.92f;
				bool first = Main.rand.NextBool();
				FxParticles.Spawn(new FxParticle {
					Position = Projectile.Center + new Vector2(MathF.Cos(ang) * r, MathF.Sin(ang) * r * Squash.Y) - new Vector2(0f, Main.rand.NextFloat(30f, 80f)),
					Velocity = new Vector2(Main.rand.NextFloat(-0.15f, 0.15f), Main.rand.NextFloat(0.7f, 1.5f)),
					Drag = 0.99f,
					Scale = Main.rand.NextFloat(0.18f, 0.28f),
					ScaleEnd = 0.02f,
					Color = Color.Lerp(first ? GenericTint.A(Projectile) : GenericTint.B(Projectile), Color.White, Main.rand.NextFloat(0.3f)),
					Glow = true,
					MaxLife = 45 + Main.rand.Next(25),
					Motion = FxMotion.Drift,
					Sprite = first ? FxSprite.Glow : FxSprite.Spark,
					Layer = FxLayer.BehindNPCs,
					Intensity = k,
				});
			}
			if (Main.rand.NextFloat() < FxQuality.Particles(2) / 2f * budget) {
				bool first = Main.rand.NextBool();
				FxParticles.Spawn(new FxParticle {
					Anchor = Projectile.Center - new Vector2(0f, 8f),
					Velocity = new Vector2(0f, -Main.rand.NextFloat(0.6f, 1.1f)),
					Radius = Main.rand.NextFloat(10f, 26f),
					Angle = Main.rand.NextFloat(MathHelper.TwoPi),
					AngularSpeed = Main.rand.NextFloat(0.05f, 0.09f) * (first ? 1f : -1f),
					Scale = Main.rand.NextFloat(0.2f, 0.3f),
					ScaleEnd = 0.02f,
					Color = first ? GenericTint.A(Projectile) : GenericTint.B(Projectile),
					Glow = true,
					MaxLife = 50 + Main.rand.Next(25),
					Motion = FxMotion.Spiral,
					Sprite = FxSprite.Spark,
					Layer = FxLayer.BehindNPCs,
					Intensity = k,
				});
			}
		}

		public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI) =>
			behindNPCs.Add(index);

		public override bool PreDraw(ref Color lightColor)
		{
			if (!FxPrim.Ready)
				return false;
			float time = Age / 60f;
			Vector2 c = Projectile.Center;
			float k = FxSafety.Intensity(Projectile.owner, c, Radius) * Fade;
			float progress = Math.Clamp(Age / 50f, 0f, 1f);
			Color a = GenericTint.A(Projectile), b = GenericTint.B(Projectile);
			// Glow layers sum to <= 1.0 of k: rim 0.3 + hub 0.2 + anchor 0.4 + pulse 0.1.
			Color rimColor = FxColor.Glow(Color.Lerp(a, b, 0.5f + 0.5f * MathF.Sin(time * 0.5f)), k * 0.3f);
			Color hubColor = FxColor.Glow(Color.Lerp(b, a, 0.5f + 0.5f * MathF.Sin(time * 0.5f)), k * 0.2f);

			// The anchor: it falls for DropTicks (fast at the end), then stands. Built from lines: a ring on top, the shank, the stock, the two arms and their flukes.
			float drop = Math.Clamp(Age / (float)DropTicks, 0f, 1f);
			float fall = (1f - drop * drop) * 170f;
			Vector2 foot = c + new Vector2(0f, 4f - fall);
			Color body = FxColor.Glow(Color.Lerp(a, Color.White, 0.5f), k * 0.4f);
			float landed = Age >= DropTicks ? 1f - Math.Clamp((Age - DropTicks) / 24f, 0f, 1f) : 0f;

			FxDraw.BeginPrimsInProjectileDraw();
			{
				Rim.DrawLines(c, time, 1f, progress, rimColor, Squash);
				Hub.DrawLines(c, time, 1f, progress, hubColor, Squash);
				if (landed > 0f)
					FxShapes.Ellipse(c, Radius * (0.15f + 0.85f * (1f - landed)), Squash, 3f * landed + 1f, FxColor.Glow(a, k * 0.1f * landed));

				FxShapes.Ellipse(foot + new Vector2(0f, -66f), 8f, Vector2.One, 2.5f, body);                                        // the ring on top
				FxPrim.Line(foot + new Vector2(0f, -58f), foot + new Vector2(0f, -4f), 3.5f, body, body);                          // shank
				FxPrim.Line(foot + new Vector2(-15f, -48f), foot + new Vector2(15f, -48f), 3f, body, body);                         // stock
				FxShapes.Arc(foot + new Vector2(0f, -14f), 30f, MathHelper.Pi * 0.08f, MathHelper.Pi * 0.92f, 3.5f, body);          // the two arms
				FxPrim.Line(foot + new Vector2(-29f, -23f), foot + new Vector2(-20f, -36f), 3f, body, body);                       // flukes
				FxPrim.Line(foot + new Vector2(29f, -23f), foot + new Vector2(20f, -36f), 3f, body, body);
			}
			FxDraw.EndPrimsInProjectileDraw();

			Rim.DrawRunes(Main.spriteBatch, c, time, 1f, progress, FxColor.Glow(Color.Lerp(a, b, 0.5f), k * 0.1f), Squash);
			return false;
		}
	}

	/// <summary>Players inside the ring resist knockback and can land without injury. Read on each client for its own player (and on the server for all), every tick, after the equipment.</summary>
	public sealed class AnchorPlayer : ModPlayer
	{
		public override void PostUpdateEquips()
		{
			int type = ModContent.ProjectileType<AnchorProj>();
			foreach (Projectile p in Main.ActiveProjectiles) {
				if (p.type == type && Vector2.DistanceSquared(p.Center, Player.Center) <= AnchorProj.Radius * AnchorProj.Radius) {
					Player.noKnockback = true;
					Player.noFallDmg = true;
					return;
				}
			}
		}
	}
}
