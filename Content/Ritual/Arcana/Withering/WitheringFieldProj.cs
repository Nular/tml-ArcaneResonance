using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Content.Ritual.Arcana.VeinChain;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.Withering
{
	/// <summary>Enemies the field hits twice as hard: plants (round3-plan 2.3 step 5, "名单写在本目录"). Vanilla ids; other mods' plants are not listed.</summary>
	public static class WitherPlants
	{
		private static readonly HashSet<int> list = new() {
			NPCID.ManEater, NPCID.Snatcher, NPCID.AngryTrapper, NPCID.FungiBulb, NPCID.GiantFungiBulb,
			NPCID.Plantera, NPCID.PlanterasHook, NPCID.PlanterasTentacle, NPCID.Spore,
			NPCID.Splinterling, NPCID.MourningWood,
		};

		public static bool Is(NPC npc) => list.Contains(npc.type);
	}

	/// <summary>
	/// 枯荣轮转 base effect (chosen-design 5.4): a field that stays where it was cast for 20 s, radius 25 tiles.
	///   players inside: +3 life per second (<see cref="WitherPlayer"/>), the "bloom" side;
	///   enemies inside: hit once per second for the sigil's damage, twice that for plants (<see cref="WitherPlants"/>), the "wither" side;
	///     damage to a boss is capped at 6% of its max life (chosen-design 4.7, <see cref="ArcanaBossCap"/>);
	///   the healing is a short sigil effect and is not part of the 7.4 regeneration cap (round3-plan 6.2).
	/// Drawn behind NPCs and every projectile; lines, sprites and particles only, no filled area (chosen-design 6.3). Timers run on the tick
	/// (<see cref="Age"/> from timeLeft), so the speed is the same at 60 and 240 Hz; the field does not move, so its particles stay where they are born.
	/// Who counts: the owner's client (hits are client-authoritative); healing is applied by each player's own client.
	/// </summary>
	public sealed class WitheringFieldProj : ModProjectile
	{
		public const int Duration = 20 * 60;
		public const float Radius = 25 * 16f;
		private const int FadeTicks = 40;
		private static readonly Vector2 Squash = new(1f, 0.24f);
		private const int Petals = 12;

		private readonly ArcanaBossCap bossCap = new();

		// Built at its real pixel radius and drawn at scale 1 (MagicCircle note, M1-4). Two wheels turn against each other.
		private static readonly MagicCircle Rim = new MagicCircle()
			.Ring(Radius, 3f)
			.Ticks(96, Radius - 20f, Radius - 6f, 1.5f, spin: 0.03f)
			.Runes(24, Radius - 42f, 1.3f, spin: 0.06f)
			.Ring(Radius - 64f, 2f, alpha: 0.8f);

		private static readonly MagicCircle Hub = new MagicCircle()
			.Ring(190f, 2f, alpha: 0.85f)
			.Star(6, 2, 170f, 2f, spin: -0.1f)
			.Polygon(6, 110f, 2f, spin: 0.18f, alpha: 0.8f)
			.Ring(62f, 2.5f)
			.Polygon(3, 44f, 2f, spin: -0.3f, alpha: 0.9f);

		public override string LocalizationCategory => "M3ArcanaWithering.Projectiles";

		public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.MagicMissile}";

		public override void SetDefaults()
		{
			Projectile.width = 16;
			Projectile.height = 16;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = Duration;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 60;
			Projectile.hide = true; // drawn through DrawBehind
			// A client that joins mid-fight gets the field only when the projectile is netImportant (MessageBuffer join sync: pets and netImportant projectiles).
			Projectile.netImportant = true;
		}

		private float Age => Duration - Projectile.timeLeft;

		private float Fade => Math.Clamp(MathF.Min(Age / FadeTicks, Projectile.timeLeft / (float)FadeTicks), 0f, 1f);

		private static Color Life => AspectRegistry.Get(AspectRegistry.Life).Color;

		private static Color Rot => AspectRegistry.Get(AspectRegistry.Void).Color;

		public static bool Inside(Projectile p, Vector2 worldPos) => Vector2.DistanceSquared(p.Center, worldPos) <= Radius * Radius;

		public override void AI()
		{
			Projectile.velocity = Vector2.Zero;
			SyncAge();
			// A soft green light at the heart, violet at the rim: the field is half bloom, half rot, and the two turn.
			float breath = 0.85f + 0.15f * MathF.Sin(Age * 0.09f);
			Lighting.AddLight(Projectile.Center - new Vector2(0f, 20f), Life.ToVector3() * 0.55f * Fade * breath);
			if (Age % 4 == 0) {
				for (int s = 0; s < 6; s++) {
					float a = MathHelper.TwoPi * s / 6f + Age * 0.01f;
					Vector2 rim = Projectile.Center + new Vector2(MathF.Cos(a) * Radius * 0.9f, MathF.Sin(a) * Radius * 0.9f * Squash.Y);
					Color c = (s & 1) == 0 ? Life : Rot;
					Lighting.AddLight(rim - new Vector2(0f, 12f), c.ToVector3() * 0.25f * Fade);
				}
			}
			if (Main.dedServ)
				return;
			if (Age == 1)
				CastFx();
			AmbientFx();
		}

		/// <summary>
		/// timeLeft is not part of the projectile packet, so a client that joins mid-field would start the visual again. The owner writes the age into ai[0]
		/// once a second (netUpdate sends it, the server keeps it for late joiners) and every other client pulls its own timeLeft in line when it is behind.
		/// </summary>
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
			FxParticles.Burst(at, 60, 6f, Life, 0.4f, 40, glow: true, FxLayer.BehindNPCs, k);
			FxParticles.Burst(at, 40, 4f, Rot, 0.35f, 40, glow: true, FxLayer.BehindNPCs, k);
			Terraria.Audio.SoundEngine.PlaySound(SoundID.Item29 with { Pitch = -0.4f, Volume = 0.8f }, Projectile.Center);
		}

		/// <summary>Bloom motes rise from the ground on one half, rot motes sink and fade on the other; the halves swap every 8 s.</summary>
		private void AmbientFx()
		{
			float budget = FxSafety.ParticleScale(Projectile.owner) * Fade;
			float k = FxSafety.Intensity(Projectile.owner, Projectile.Center, Radius);

			float rise = FxQuality.Particles(4) * budget;
			int riseCount = (int)rise + (Main.rand.NextFloat() < rise % 1f ? 1 : 0);
			for (int i = 0; i < riseCount; i++) {
				float a = Main.rand.NextFloat(MathHelper.TwoPi);
				float r = MathF.Sqrt(Main.rand.NextFloat()) * Radius * 0.92f;
				bool bloomSide = BloomSide(a);
				Vector2 at = Projectile.Center + new Vector2(MathF.Cos(a) * r, MathF.Sin(a) * r * Squash.Y);
				FxParticles.Spawn(new FxParticle {
					Position = at,
					Velocity = bloomSide ? new Vector2(Main.rand.NextFloat(-0.2f, 0.2f), -Main.rand.NextFloat(0.8f, 1.8f))
						: new Vector2(Main.rand.NextFloat(-0.3f, 0.3f), Main.rand.NextFloat(0.2f, 0.7f)),
					Drag = 0.985f,
					Scale = bloomSide ? Main.rand.NextFloat(0.22f, 0.36f) : Main.rand.NextFloat(0.16f, 0.28f),
					ScaleEnd = bloomSide ? 0.05f : 0.01f,
					Color = bloomSide ? Color.Lerp(Life, Color.White, Main.rand.NextFloat(0.3f)) : Color.Lerp(Rot, Color.Gray, Main.rand.NextFloat(0.3f)),
					Glow = bloomSide,
					MaxLife = 60 + Main.rand.Next(40),
					Motion = FxMotion.Drift,
					Sprite = bloomSide ? FxSprite.Glow : FxSprite.Spark,
					Layer = FxLayer.BehindNPCs,
					Intensity = k,
				});
			}

			// Spiral of petals from the heart (the wheel turning), one per two ticks at High.
			if (Main.rand.NextFloat() < FxQuality.Particles(2) / 2f * budget) {
				bool green = Main.rand.NextBool();
				FxParticles.Spawn(new FxParticle {
					Anchor = Projectile.Center - new Vector2(0f, 8f),
					Velocity = new Vector2(0f, -Main.rand.NextFloat(1f, 2f)),
					Radius = Main.rand.NextFloat(6f, 40f),
					Angle = Main.rand.NextFloat(MathHelper.TwoPi),
					AngularSpeed = Main.rand.NextFloat(0.05f, 0.1f) * (green ? 1f : -1f),
					Scale = Main.rand.NextFloat(0.2f, 0.3f),
					ScaleEnd = 0.02f,
					Color = green ? Life : Rot,
					Glow = true,
					MaxLife = 55 + Main.rand.Next(30),
					Motion = FxMotion.Spiral,
					Sprite = FxSprite.Spark,
					Layer = FxLayer.BehindNPCs,
					Intensity = k,
				});
			}
		}

		/// <summary>The half of the field that blooms now (the other half rots). Flips every 480 ticks, so a spot does both in one cast.</summary>
		private bool BloomSide(float angle)
		{
			bool firstHalf = MathF.Sin(angle) >= 0f;
			return firstHalf == ((int)(Age / 480f) % 2 == 0);
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			Vector2 nearest = Vector2.Clamp(Projectile.Center, targetHitbox.TopLeft(), targetHitbox.BottomRight());
			return Inside(Projectile, nearest);
		}

		public override bool? CanHitNPC(NPC target)
		{
			if (bossCap.Spent(target))
				return false;
			return null;
		}

		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
		{
			modifiers.HitDirectionOverride = 0;
			if (WitherPlants.Is(target))
				modifiers.FinalDamage *= 2f;
			int allow = bossCap.Allow(target, int.MaxValue);
			if (allow < int.MaxValue)
				modifiers.SetMaxDamage(Math.Max(1, allow));
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			target.AddBuff(BuffID.Poisoned, 120);
			bossCap.Add(target, damageDone);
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
			Vector2 c = Projectile.Center;
			float k = FxSafety.Intensity(Projectile.owner, c, Radius) * Fade;
			float progress = Math.Clamp(Age / 50f, 0f, 1f);
			// Glow layers sum to <= 1.0 of k: rim 0.3 + hub 0.2 + petals 0.3 + shock 0.1 + runes 0.1.
			Color rimColor = FxColor.Glow(Color.Lerp(Life, Rot, 0.5f + 0.5f * MathF.Sin(time * 0.4f)), k * 0.3f);
			Color hubColor = FxColor.Glow(Color.Lerp(Rot, Life, 0.5f + 0.5f * MathF.Sin(time * 0.4f)), k * 0.2f);
			float shockT = Math.Clamp(Age / 36f, 0f, 1f);

			FxDraw.BeginPrimsInProjectileDraw();
			{
				Rim.DrawLines(c, time, 1f, progress, rimColor, Squash);
				Hub.DrawLines(c, time, 1f, progress, hubColor, Squash);
				if (shockT < 1f)
					FxShapes.Ellipse(c, Radius * (0.1f + 0.9f * shockT), Squash, 7f * (1f - shockT) + 1f, FxColor.Glow(Color.White, k * 0.1f * (1f - shockT)));

				// The wheel: twelve petals turning round the hub. Neighbours are always opposite (one opens while the next rots),
				// and every one swaps from bloom to rot and back about every 8 s, so the wheel never settles into one half.
				float spin = time * 0.14f;
				int petals = FxQuality.Particles(Petals); // M5 E: follows the effect tier (High = Petals); keeps the even/odd bloom pairing only for an even count
				for (int s = 0; s < petals; s++) {
					float a = MathHelper.TwoPi * s / petals + spin;
					float bloom = 0.5f + 0.5f * MathF.Sin(time * 0.8f + s * MathHelper.Pi);
					Color petal = FxColor.Glow(Color.Lerp(Rot, Life, bloom), k * 0.3f * (0.4f + 0.6f * bloom));
					Vector2 dir = new(MathF.Cos(a), MathF.Sin(a) * Squash.Y);
					Vector2 side = new(-MathF.Sin(a), MathF.Cos(a) * Squash.Y);
					float r0 = 70f, len = 40f + 110f * (0.3f + 0.7f * bloom) * (Radius / 400f);
					Vector2 root = c + dir * r0;
					Vector2 tip = c + dir * (r0 + len) - new Vector2(0f, 30f * bloom - 14f * (1f - bloom)); // a bloom lifts, a rot droops
					Vector2 mid = Vector2.Lerp(root, tip, 0.55f);
					float width = 12f * bloom + 3f;
					FxPrim.Line(root, mid + side * width, 2f, petal * 0.4f, petal);
					FxPrim.Line(mid + side * width, tip, 2f, petal, petal * 0.5f);
					FxPrim.Line(root, mid - side * width, 2f, petal * 0.4f, petal);
					FxPrim.Line(mid - side * width, tip, 2f, petal, petal * 0.5f);
				}
			}
			FxDraw.EndPrimsInProjectileDraw();

			SpriteBatch sb = Main.spriteBatch;
			Rim.DrawRunes(sb, c, time, 1f, progress, FxColor.Glow(Color.Lerp(Life, Rot, 0.5f), k * 0.1f), Squash);
			if (FxTextures.Runes != null)
				sb.Draw(FxTextures.Runes, c - new Vector2(0f, 74f + 4f * MathF.Sin(time * 2f)) - Main.screenPosition, FxTextures.RuneFrame(0),
					FxColor.Glow(Color.Lerp(Life, Rot, 0.5f + 0.5f * MathF.Sin(time * 0.8f)), k * 0.2f), 0f, new Vector2(FxTextures.RuneSize / 2f), 2f, SpriteEffects.None, 0f);
			return false;
		}
	}

	/// <summary>Active fields this tick (cached once per tick), for the healing.</summary>
	public static class WitherField
	{
		private static readonly List<Projectile> fields = new();
		private static uint cachedTick = uint.MaxValue;

		public static List<Projectile> Active()
		{
			if (cachedTick != Main.GameUpdateCount) {
				cachedTick = Main.GameUpdateCount;
				fields.Clear();
				int type = ModContent.ProjectileType<WitheringFieldProj>();
				foreach (Projectile p in Main.ActiveProjectiles)
					if (p.type == type)
						fields.Add(p);
			}
			return fields;
		}

		public static bool Covers(Vector2 world)
		{
			foreach (Projectile p in Active())
				if (WitheringFieldProj.Inside(p, world))
					return true;
			return false;
		}
	}

	/// <summary>Players inside a field: +3 life per second (lifeRegen counts half points). Short sigil effect, outside the regeneration cap of chosen-design 7.4.</summary>
	public sealed class WitherPlayer : ModPlayer
	{
		public const int ExtraRegen = 6;

		public override void UpdateLifeRegen()
		{
			if (WitherField.Covers(Player.Center))
				Player.lifeRegen += ExtraRegen;
		}
	}
}
