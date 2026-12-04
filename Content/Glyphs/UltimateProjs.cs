using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Content.Ritual.Arcana.VeinChain;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>
	/// The 6% side of an ultimate's two Boss ceilings (M4 T2-B, review M10): one <see cref="ArcanaBossCap"/> per cast, found by the release tag the ultimate's projectiles
	/// carry (the same tag the 10% ledger <see cref="GlyphPayloads"/> uses, so the ultimate and the release it rode on share that ledger too). Owner-local, never synced.
	/// </summary>
	public static class UltimateLedger
	{
		private static readonly Dictionary<uint, (ArcanaBossCap cap, uint born)> caps = new();

		public static ArcanaBossCap CapOf(uint tag)
		{
			if (caps.TryGetValue(tag, out var e))
				return e.cap;
			uint now = Main.GameUpdateCount;
			if (caps.Count > 16) {
				var stale = new List<uint>();
				foreach (var kv in caps) {
					if (now - kv.Value.born > 1800)
						stale.Add(kv.Key);
				}
				foreach (uint k in stale)
					caps.Remove(k);
			}
			var cap = new ArcanaBossCap();
			caps[tag] = (cap, now);
			return cap;
		}

		internal static void Unload() => caps.Clear();
	}

	/// <summary>
	/// Common part of the four ultimate shapes: friendly magic projectiles of the caster's client (client authority, like every spell), drawn behind enemy projectiles,
	/// whose every hit is clamped to the smaller of the release's 10% ledger and the ultimate's own 6% (<see cref="SpellBalance.UltimateBossShare"/>), and never crits
	/// (a crit would be the one thing that lets a single hit pass the number the clamp was sized against).
	/// </summary>
	public abstract class UltimateProj : ModProjectile
	{
		public override string Texture => "ArcaneResonance/Content/Glyphs/GlyphBoltProj";

		protected abstract GlyphId Glyph { get; }

		protected Player Owner => Main.player[Projectile.owner];

		protected Color Tint => AspectRegistry.Get(GlyphTable.Get(Glyph).Aspect).Color;

		/// <summary>Ticks since it appeared, counted on every client (the spawn is synced, the counter is local like the foot circle's).</summary>
		protected float Age => Projectile.localAI[0];

		public override void SetDefaults()
		{
			Projectile.DamageType = DamageClass.Magic;
			Projectile.friendly = true;
			Projectile.hostile = false;
			Projectile.ignoreWater = true;
			Projectile.hide = true;
			Projectile.tileCollide = false;
			Projectile.penetrate = -1;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 10;
			Defaults();
		}

		protected abstract void Defaults();

		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
		{
			if (Projectile.owner != Main.myPlayer || !GlyphPayloads.TryGetReleaseTag(Projectile.whoAmI, out uint tag))
				return;
			modifiers.DisableCrit();
			float estimate = Math.Max(1f, Projectile.damage);
			float keep = 1f;
			float allowed = GlyphPayloads.BossAllowance(tag, target);
			if (allowed < float.MaxValue)
				keep = allowed <= 0f ? 0f : Math.Min(1f, allowed / estimate);
			int own = UltimateLedger.CapOf(tag).Allow(target, (int)estimate);
			if (own < estimate)
				keep = Math.Min(keep, own / estimate);
			modifiers.SourceDamage *= keep;
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			if (Projectile.owner != Main.myPlayer || !GlyphPayloads.TryGetReleaseTag(Projectile.whoAmI, out uint tag))
				return;
			GlyphPayloads.AddBossDamage(tag, target, damageDone);
			UltimateLedger.CapOf(tag).Add(target, damageDone);
		}

		public override void OnKill(int timeLeft)
		{
			if (Projectile.owner == Main.myPlayer)
				GlyphPayloads.Forget(Projectile.whoAmI);
		}

		public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI)
		{
			behindProjectiles.Add(index);
		}

		protected static void Sparks(Vector2 at, int count, float speed, Color color, int life = 24)
		{
			if (Main.dedServ)
				return;
			// M5 E: Burst already scales its count by the tier (FxQuality.Particles); scaling here too counted the tier twice (Low spawned about 1% of High, Ultra 4 times).
			FxParticles.Burst(at, count, speed, color, 0.35f, life, glow: true, FxLayer.BehindProjectiles);
		}
	}

	/// <summary>
	/// 焚日: a small sun forms in the sky above the cursor, then lets a column of light fall, 6 tiles wide, about 14 tiles below the cursor.
	/// Arms for 0.4 s, then hits everything in the column every 10 ticks for 6 hits; the total is divided by those 6.
	/// </summary>
	public sealed class UltimateSunfallProj : UltimateProj
	{
		protected override GlyphId Glyph => GlyphId.Sunfall;

		protected override void Defaults()
		{
			Projectile.width = (int)(SpellBalance.SunfallHalfWidth * 2f);
			Projectile.height = (int)SpellBalance.SunfallHeight;
			Projectile.timeLeft = SpellBalance.SunfallLife;
			Projectile.localNPCHitCooldown = SpellBalance.SunfallHitTicks;
		}

		private bool Beaming => Age >= SpellBalance.SunfallArm && Age < SpellBalance.SunfallArm + SpellBalance.SunfallHits * SpellBalance.SunfallHitTicks;

		public override bool? CanDamage() => Beaming ? null : false;

		public override void AI()
		{
			Projectile.localAI[0]++;
			Projectile.velocity = Vector2.Zero;
			Lighting.AddLight(SunPos, Tint.ToVector3() * (0.8f + (Beaming ? 0.8f : 0f)));
			if (Main.dedServ)
				return;
			if (Age == SpellBalance.SunfallArm) {
				SoundEngine.PlaySound(SoundID.Item122 with { Volume = 0.7f, Pitch = -0.1f }, Projectile.Center);
				Sparks(Projectile.Bottom, 40, 6f, Tint, 30);
			}
			if (Beaming && Main.rand.NextFloat() < FxQuality.Particles(10) / 10f * FxSafety.ParticleScale(Projectile.owner)) {
				float x = Projectile.Center.X + Main.rand.NextFloat(-SpellBalance.SunfallHalfWidth, SpellBalance.SunfallHalfWidth);
				FxParticles.Spawn(new FxParticle {
					Position = new Vector2(x, Projectile.Top.Y + Main.rand.NextFloat(SpellBalance.SunfallHeight)),
					Velocity = new Vector2(Main.rand.NextFloat(-0.4f, 0.4f), Main.rand.NextFloat(2f, 5f)),
					Drag = 0.98f,
					Scale = Main.rand.NextFloat(0.16f, 0.3f),
					ScaleEnd = 0f,
					Color = Main.rand.NextBool(3) ? Color.White : Tint,
					Glow = true,
					MaxLife = 26,
					Motion = FxMotion.Drift,
					Sprite = Main.rand.NextBool(2) ? FxSprite.Spark : FxSprite.Glow,
				});
			}
		}

		private Vector2 SunPos => Projectile.Top + new Vector2(0f, 8f);

		public override bool PreDraw(ref Color lightColor)
		{
			if (!FxPrim.Ready)
				return false;
			float age = Age;
			float grow = Math.Clamp(age / SpellBalance.SunfallArm, 0f, 1f);
			float fade = Math.Clamp((SpellBalance.SunfallLife - age) / 16f, 0f, 1f);
			float k = FxSafety.Intensity(Projectile.owner, Projectile.Center, SpellBalance.SunfallHeight * 0.5f) * fade;
			float beam = Beaming ? 1f : Math.Clamp((age - SpellBalance.SunfallArm) / 8f, 0f, 1f) * fade;
			float pulse = 0.85f + 0.15f * MathF.Sin(age * 0.9f);
			Vector2 top = SunPos, bottom = Projectile.Bottom;
			float half = SpellBalance.SunfallHalfWidth;
			Color tint = Tint;
			FxDraw.PrimsInsideProjectileDraw(() => {
				if (beam > 0f) {
					FxPrim.Beam(top, bottom, half * 2f * pulse, FxColor.Glow(tint, k * 0.22f * beam));
					FxPrim.Beam(top, bottom, half * 1.2f * pulse, FxColor.Glow(Color.Lerp(tint, Color.White, 0.3f), k * 0.35f * beam));
					FxPrim.Beam(top, bottom, half * 0.45f, FxColor.Glow(Color.White, k * 0.7f * beam));
				}
				FxShapes.Ellipse(bottom, half * 1.4f * (0.6f + 0.4f * beam), new Vector2(1f, 0.3f), 3f, FxColor.Glow(tint, k * 0.8f * beam));
				FxShapes.Ellipse(bottom, half * 0.9f * (0.6f + 0.4f * beam), new Vector2(1f, 0.3f), 1.5f, FxColor.Glow(Color.White, k * 0.6f * beam));
			});
			SpriteBatch sb = Main.spriteBatch;
			Vector2 s = top - Main.screenPosition;
			float size = (0.5f + 0.9f * grow) * pulse;
			sb.Draw(FxTextures.Glow, s, null, FxColor.Glow(tint, k * 0.7f), 0f, FxTextures.Glow.Size() / 2f, size * 2.2f, SpriteEffects.None, 0f);
			sb.Draw(FxTextures.Glow, s, null, FxColor.Glow(Color.White, k * 0.9f), 0f, FxTextures.Glow.Size() / 2f, size * 0.9f, SpriteEffects.None, 0f);
			// M4 T4: the art session's small sun (UltSunProj 30x30) instead of the rune; the glow, beam and rings above stay code.
			Texture2D sun = GlyphFxArt.Sun;
			sb.Draw(sun, s, null, Color.White * Math.Min(1f, k * 1.2f), 0f, sun.Size() / 2f, (0.35f + 0.65f * grow) * (0.95f + 0.05f * pulse), SpriteEffects.None, 0f);
			return false;
		}
	}

	/// <summary>碎星: one of 16 star-dust shards that leave the cursor in every direction, then turn toward the nearest enemy. Each hit once or twice, 1/16 of the total each.</summary>
	public sealed class UltimateShardProj : UltimateProj
	{
		protected override GlyphId Glyph => GlyphId.Starshatter;

		private FxTrail trail;

		protected override void Defaults()
		{
			Projectile.width = 12;
			Projectile.height = 12;
			Projectile.penetrate = 2;
			Projectile.timeLeft = SpellBalance.ShatterLife;
			Projectile.tileCollide = true;
			Projectile.extraUpdates = 1;
			Projectile.localNPCHitCooldown = 30;
		}

		public override bool OnTileCollide(Vector2 oldVelocity)
		{
			Sparks(Projectile.Center, 6, 2f, Tint, 16);
			return true;
		}

		public override void AI()
		{
			Projectile.localAI[0]++;
			Projectile.rotation = Projectile.velocity.ToRotation();
			// extraUpdates = 1 runs AI twice a tick, so 24 AI steps are 12 ticks. Only the owner and the side that owns the world steer it; the others follow the synced position.
			if (Age > 24f && (Projectile.owner == Main.myPlayer || Main.netMode != NetmodeID.MultiplayerClient))
				Home();
			Lighting.AddLight(Projectile.Center, Tint.ToVector3() * 0.4f);
			if (Main.dedServ)
				return;
			trail ??= new FxTrail(12);
			trail.Push(Projectile.Center);
			if (Age == 1f)
				Sparks(Projectile.Center, 8, 3f, Tint, 18);
			if (Main.rand.NextFloat() < FxQuality.Particles(10) / 10f * FxSafety.ParticleScale(Projectile.owner) * 0.5f) {
				FxParticles.Spawn(new FxParticle {
					Position = Projectile.Center,
					Velocity = -Projectile.velocity * 0.08f + Main.rand.NextVector2Circular(0.5f, 0.5f),
					Drag = 0.92f,
					Scale = 0.16f,
					ScaleEnd = 0f,
					Color = Main.rand.NextBool(3) ? Color.White : Tint,
					Glow = true,
					MaxLife = 16,
					Motion = FxMotion.Drift,
					Sprite = FxSprite.Spark,
				});
			}
		}

		/// <summary>Turns toward the nearest enemy that can be chased; every client runs it on the same synced position, like a vanilla homing shot.</summary>
		private void Home()
		{
			NPC best = null;
			float bestD = SpellBalance.ShatterHomeRange * SpellBalance.ShatterHomeRange;
			foreach (NPC n in Main.ActiveNPCs) {
				if (!n.CanBeChasedBy(Projectile))
					continue;
				float d = Vector2.DistanceSquared(n.Center, Projectile.Center);
				if (d < bestD) {
					bestD = d;
					best = n;
				}
			}
			if (best == null)
				return;
			float speed = Projectile.velocity.Length();
			float want = (best.Center - Projectile.Center).ToRotation();
			float now = Projectile.velocity.ToRotation();
			Projectile.velocity = (now + MathHelper.Clamp(MathHelper.WrapAngle(want - now), -0.12f, 0.12f)).ToRotationVector2() * speed;
		}

		public override bool PreDraw(ref Color lightColor)
		{
			if (!FxPrim.Ready)
				return false;
			Vector2 c = Projectile.Center;
			float k = FxSafety.Intensity(Projectile.owner, c, 14f);
			Color tint = Tint;
			FxDraw.PrimsInsideProjectileDraw(() => {
				trail?.Draw(5f, FxColor.Glow(tint, k * 0.6f), Color.Transparent);
				trail?.Draw(1.6f, FxColor.Glow(Color.White, k * 0.7f), Color.Transparent);
			});
			SpriteBatch sb = Main.spriteBatch;
			Vector2 s = c - Main.screenPosition;
			sb.Draw(FxTextures.Glow, s, null, FxColor.Glow(tint, k * 0.5f), 0f, FxTextures.Glow.Size() / 2f, 0.4f, SpriteEffects.None, 0f);
			// M4 T4: the art session's star-dust shard (UltStarProj 18x18), spinning with the age.
			Texture2D shard = GlyphFxArt.Star;
			sb.Draw(shard, s, null, Color.White * Math.Min(1f, k * 1.2f), Age * 0.2f, shard.Size() / 2f, 0.9f, SpriteEffects.None, 0f);
			return false;
		}
	}

	/// <summary>
	/// 星云坠: a cloud of nebula at the cursor. For 2 s it pulls every non-Boss enemy within 20 tiles toward its centre (done by the side that owns NPC movement: the server,
	/// or single player), then bursts once, 8 tiles in radius, for the whole total.
	/// </summary>
	public sealed class UltimateNebulaProj : UltimateProj
	{
		private static readonly MagicCircle Cloud = new MagicCircle()
			.Ring(120f, 2.5f)
			.Runes(12, 104f, 0.8f, spin: -0.3f)
			.Star(5, 2, 92f, 1.6f, spin: 0.5f)
			.Polygon(7, 70f, 1.2f, spin: -0.7f, alpha: 0.8f)
			.Ring(40f, 1.4f);

		protected override GlyphId Glyph => GlyphId.NebulaFall;

		protected override void Defaults()
		{
			Projectile.width = 40;
			Projectile.height = 40;
			Projectile.timeLeft = SpellBalance.NebulaPullTicks + SpellBalance.NebulaBlastTicks + 24;
			Projectile.localNPCHitCooldown = 60;
		}

		private bool Blasting => Age >= SpellBalance.NebulaPullTicks && Age < SpellBalance.NebulaPullTicks + SpellBalance.NebulaBlastTicks;

		public override bool? CanDamage() => Blasting ? null : false;

		public override void AI()
		{
			Projectile.localAI[0]++;
			Projectile.velocity = Vector2.Zero;
			Lighting.AddLight(Projectile.Center, Tint.ToVector3() * 0.9f);
			if (Age < SpellBalance.NebulaPullTicks && Main.netMode != NetmodeID.MultiplayerClient)
				Pull();
			if (Age == SpellBalance.NebulaPullTicks) {
				Projectile.Resize((int)(SpellBalance.NebulaBlastRadius * 2f), (int)(SpellBalance.NebulaBlastRadius * 2f));
				if (!Main.dedServ) {
					SoundEngine.PlaySound(SoundID.Item74 with { Volume = 0.8f, Pitch = -0.2f }, Projectile.Center);
					Sparks(Projectile.Center, 90, 9f, Tint, 34);
					Sparks(Projectile.Center, 40, 5f, Color.White, 26);
				}
			}
			if (Main.dedServ)
				return;
			if (Age < SpellBalance.NebulaPullTicks && Main.rand.NextFloat() < FxQuality.Particles(10) / 10f * FxSafety.ParticleScale(Projectile.owner)) {
				FxParticles.Spawn(new FxParticle {
					Position = Projectile.Center + Main.rand.NextVector2CircularEdge(SpellBalance.NebulaPullRadius, SpellBalance.NebulaPullRadius) * Main.rand.NextFloat(0.5f, 1f),
					Anchor = Projectile.Center,
					Scale = Main.rand.NextFloat(0.16f, 0.3f),
					ScaleEnd = 0.04f,
					Color = Main.rand.NextBool(3) ? Color.White : Tint,
					Glow = true,
					MaxLife = 44,
					Motion = FxMotion.Converge,
					Sprite = FxSprite.Glow,
				});
			}
		}

		private void Pull()
		{
			float r2 = SpellBalance.NebulaPullRadius * SpellBalance.NebulaPullRadius;
			foreach (NPC n in Main.ActiveNPCs) {
				// A Boss, a segmented body and anything that cannot be pushed stay where they are (the cloud only gathers the small).
				if (!n.CanBeChasedBy() || n.boss || n.realLife >= 0 || n.knockBackResist <= 0f || Vector2.DistanceSquared(n.Center, Projectile.Center) > r2)
					continue;
				Vector2 d = Projectile.Center - n.Center;
				float dist = d.Length();
				if (dist < 6f)
					continue;
				n.velocity = Vector2.Lerp(n.velocity, d / dist * Math.Min(SpellBalance.NebulaPullSpeed, dist / 6f), 0.3f);
				if (Age % 4f == 0f)
					n.netUpdate = true;
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			if (!FxPrim.Ready)
				return false;
			float age = Age;
			float draw = Math.Clamp(age / 30f, 0f, 1f);
			float fade = Math.Clamp((Projectile.timeLeft) / 18f, 0f, 1f);
			Vector2 c = Projectile.Center;
			float k = FxSafety.Intensity(Projectile.owner, c, 120f) * fade;
			float time = (float)Main.timeForVisualEffects / 60f;
			float blast = Math.Clamp((age - SpellBalance.NebulaPullTicks) / 10f, 0f, 1f);
			float scale = (1f - 0.55f * Math.Clamp(age / SpellBalance.NebulaPullTicks, 0f, 1f)) + 1.1f * blast;
			Color tint = Tint;
			FxDraw.PrimsInsideProjectileDraw(() => {
				Cloud.DrawLines(c, time, scale, draw, FxColor.Glow(tint, k * 0.85f), Vector2.One);
				FxShapes.Ellipse(c, SpellBalance.NebulaPullRadius * (age < SpellBalance.NebulaPullTicks ? 1f - age / SpellBalance.NebulaPullTicks : 0f), new Vector2(1f, 0.55f), 1.5f, FxColor.Glow(tint, k * 0.4f));
			});
			SpriteBatch sb = Main.spriteBatch;
			Cloud.DrawRunes(sb, c, time, scale, draw, FxColor.Glow(Color.Lerp(tint, Color.White, 0.5f), k * 0.9f), Vector2.One);
			float core = 0.6f + 0.5f * Math.Clamp(age / SpellBalance.NebulaPullTicks, 0f, 1f) + 2.5f * blast;
			sb.Draw(FxTextures.Glow, c - Main.screenPosition, null, FxColor.Glow(tint, k * 0.6f), 0f, FxTextures.Glow.Size() / 2f, core * 1.6f, SpriteEffects.None, 0f);
			sb.Draw(FxTextures.Glow, c - Main.screenPosition, null, FxColor.Glow(Color.White, k * 0.7f), 0f, FxTextures.Glow.Size() / 2f, core * 0.7f, SpriteEffects.None, 0f);
			// M4 T4: the art session's cloud (UltNebulaProj 40x40): it draws in with the pull and swells with the burst, then goes with the fade.
			Texture2D cloud = GlyphFxArt.Nebula;
			sb.Draw(cloud, c - Main.screenPosition, null, Color.White * Math.Min(1f, k * 1.1f) * (1f - 0.7f * blast), time * 0.4f, cloud.Size() / 2f, scale * (1f + 1.6f * blast) * Math.Max(0.2f, draw), SpriteEffects.None, 0f);
			return false;
		}
	}

	/// <summary>
	/// 星陨: one of five stars that fall diagonally from the sky onto points scattered within 12 tiles of the cursor and burst there (4 tiles radius, 1/5 of the total each).
	/// ai[0], ai[1] = the point it falls to (world pixels, exact in a float), ai[2] = ticks it waits first so the five arrive one after another.
	/// </summary>
	public sealed class UltimateStarProj : UltimateProj
	{
		protected override GlyphId Glyph => GlyphId.Starfall;

		private FxTrail trail;
		private const int BurstTicks = 6;

		protected override void Defaults()
		{
			Projectile.width = 20;
			Projectile.height = 20;
			Projectile.timeLeft = 300;
			Projectile.localNPCHitCooldown = 30;
		}

		private Vector2 Target => new(Projectile.ai[0], Projectile.ai[1]);

		/// <summary>localAI[1]: 0 waiting, 1 falling, 2 bursting. localAI[2]: the age at which it burst.</summary>
		private int State => (int)Projectile.localAI[1];

		public override bool? CanDamage() => State == 2 && Age - Projectile.localAI[2] < BurstTicks ? null : false;

		public override void AI()
		{
			Projectile.localAI[0]++;
			if (State == 0) {
				Projectile.velocity = Vector2.Zero;
				if (Age > Projectile.ai[2]) {
					Projectile.localAI[1] = 1f;
					Projectile.velocity = (Target - Projectile.Center).SafeNormalize(Vector2.UnitY) * SpellBalance.StarfallSpeed;
					if (!Main.dedServ)
						SoundEngine.PlaySound(SoundID.Item9 with { Volume = 0.45f, Pitch = 0.2f }, Projectile.Center);
				}
			}
			else if (State == 1) {
				Projectile.rotation = Projectile.velocity.ToRotation();
				if (Vector2.Distance(Projectile.Center, Target) <= SpellBalance.StarfallSpeed) {
					Projectile.Center = Target;
					Projectile.velocity = Vector2.Zero;
					Projectile.localAI[1] = 2f;
					Projectile.localAI[2] = Age;
					Projectile.Resize((int)(SpellBalance.StarfallBlastRadius * 2f), (int)(SpellBalance.StarfallBlastRadius * 2f));
					Projectile.timeLeft = 24;
					if (!Main.dedServ) {
						SoundEngine.PlaySound(SoundID.Item14 with { Volume = 0.6f, Pitch = 0.1f }, Projectile.Center);
						Sparks(Projectile.Center, 50, 7f, Tint, 28);
						Sparks(Projectile.Center, 20, 4f, Color.White, 20);
					}
				}
			}
			Lighting.AddLight(Projectile.Center, Tint.ToVector3() * (State == 2 ? 1.1f : 0.6f));
			if (Main.dedServ || State == 0)
				return;
			trail ??= new FxTrail(16);
			if (State == 1)
				trail.Push(Projectile.Center);
			if (State == 1 && Main.rand.NextFloat() < FxQuality.Particles(10) / 10f * FxSafety.ParticleScale(Projectile.owner)) {
				FxParticles.Spawn(new FxParticle {
					Position = Projectile.Center,
					Velocity = -Projectile.velocity * 0.05f + Main.rand.NextVector2Circular(1f, 1f),
					Drag = 0.93f,
					Scale = Main.rand.NextFloat(0.15f, 0.28f),
					ScaleEnd = 0f,
					Color = Main.rand.NextBool(3) ? Color.White : Tint,
					Glow = true,
					MaxLife = 22,
					Motion = FxMotion.Drift,
					Sprite = FxSprite.Spark,
				});
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			if (!FxPrim.Ready || State == 0)
				return false;
			Vector2 c = Projectile.Center;
			float k = FxSafety.Intensity(Projectile.owner, c, 60f);
			Color tint = Tint;
			SpriteBatch sb = Main.spriteBatch;
			if (State == 1) {
				FxDraw.PrimsInsideProjectileDraw(() => {
					trail?.Draw(9f, FxColor.Glow(tint, k * 0.7f), Color.Transparent);
					trail?.Draw(3f, FxColor.Glow(Color.White, k * 0.8f), Color.Transparent);
				});
				Vector2 s = c - Main.screenPosition;
				sb.Draw(FxTextures.Glow, s, null, FxColor.Glow(tint, k * 0.7f), 0f, FxTextures.Glow.Size() / 2f, 0.9f, SpriteEffects.None, 0f);
				// M4 T4: the art session's meteor (UltMeteorProj 32x36): head at the lower left, tail at the upper right, so it turns by the flight angle minus 135 degrees.
				Texture2D rock = GlyphFxArt.Meteor;
				sb.Draw(rock, s, null, Color.White * Math.Min(1f, k * 1.2f), Projectile.rotation - MathHelper.PiOver4 * 3f, rock.Size() / 2f, 1f, SpriteEffects.None, 0f);
				return false;
			}
			float t = Math.Clamp((Age - Projectile.localAI[2]) / 16f, 0f, 1f);
			float fade = 1f - t;
			float r = SpellBalance.StarfallBlastRadius * (0.4f + 0.8f * MathF.Sqrt(t));
			FxDraw.PrimsInsideProjectileDraw(() => {
				FxShapes.Ellipse(c, r, Vector2.One, 3f * fade + 1f, FxColor.Glow(tint, k * 0.9f * fade));
				FxShapes.Ellipse(c, r * 0.6f, Vector2.One, 1.5f, FxColor.Glow(Color.White, k * 0.7f * fade));
			});
			sb.Draw(FxTextures.Glow, c - Main.screenPosition, null, FxColor.Glow(tint, k * 0.7f * fade), 0f, FxTextures.Glow.Size() / 2f, r / 28f, SpriteEffects.None, 0f);
			return false;
		}
	}
}
