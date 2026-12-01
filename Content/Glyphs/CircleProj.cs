using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>
	/// Form "阵": a circle placed at the cursor (<see cref="CircleCaster"/>). The kind comes from the chain's form glyph.
	///   Trap: ground circle, arms after 0.5 s, bursts once (full damage + effects) when an enemy steps in.
	///   Amp:  upright ring in the air. Allies inside get the environment zone; magic projectiles that fly through
	///         hit harder once (<see cref="CircleAmpGlobal"/>). Deals no damage itself.
	///   Zone: ground circle. Allies inside regenerate and take less damage (<see cref="CirclePlayer"/>); with effects in
	///         the chain, enemies inside take a small pulse every second.
	/// Everything is drawn behind NPCs, lines only (no filled areas), brightness through FxSafety.Intensity.
	/// ai[0] = SpellCode, ai[1] = spawn tick (oldest is replaced first), ai[2] = trap: age when it fired (0 = waiting).
	/// </summary>
	public sealed class CircleProj : GlyphSpellProj
	{
		private const float Ref = 64f;
		private const float GroundSquash = 0.38f;
		private const int TrapBurstTicks = 6;
		private const int TrapAfterTicks = 36;

		private static readonly MagicCircle TrapCircle = new MagicCircle()
			.Ring(64f, 2.5f)
			.Ticks(24, 66f, 74f, 1.5f, spin: 0.5f, alpha: 0.8f)
			.Star(6, 2, 58f, 1.6f, spin: -0.7f)
			.Runes(8, 46f, 0.8f, spin: -0.4f)
			.Polygon(3, 34f, 1.3f, spin: 1.1f)
			.Ring(16f, 1.2f);

		private static readonly MagicCircle AmpCircle = new MagicCircle()
			.Ring(64f, 3f)
			.Ring(57f, 1.4f, alpha: 0.7f)
			.Ticks(36, 58f, 63f, 1.2f, spin: 0.8f)
			.Runes(12, 47f, 0.9f, spin: -0.6f)
			.Star(8, 3, 38f, 1.3f, spin: 0.5f)
			.Polygon(4, 24f, 1.2f, spin: -1.2f);

		private static readonly MagicCircle ZoneCircle = new MagicCircle()
			.Ring(64f, 2.5f)
			.Ring(58f, 1.1f, alpha: 0.6f)
			.Star(12, 5, 56f, 1.1f, spin: 0.25f, alpha: 0.8f)
			.Runes(12, 46f, 0.8f, spin: 0.3f)
			.Star(6, 2, 34f, 1.4f, spin: -0.4f)
			.Ring(12f, 1.2f);

		private static Asset<Texture2D>[] marks;

		private static Texture2D MarkTexture(CircleKind kind)
		{
			marks ??= new[] {
				ModContent.Request<Texture2D>("ArcaneResonance/Content/Glyphs/CircleTrapMark"),
				ModContent.Request<Texture2D>("ArcaneResonance/Content/Glyphs/CircleAmpMark"),
				ModContent.Request<Texture2D>("ArcaneResonance/Content/Glyphs/CircleZoneMark"),
			};
			return marks[(int)kind].Value;
		}

		public override void Unload() => marks = null;

		protected override void Defaults()
		{
			Projectile.width = 16;
			Projectile.height = 16;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 2;
			Projectile.tileCollide = false;
			Projectile.localNPCHitCooldown = -1;
		}

		public CircleKind Kind => CircleGlyphs.KindOf(Code.Chain.Form);

		public float Radius => CircleGlyphs.Radius(Kind, Code.Stage);

		/// <summary>localAI[1] = timeLeft at start; set on the first tick on every client (timeLeft is not synced).</summary>
		private float Age => Projectile.localAI[1] - Projectile.timeLeft;

		private float Fired => Projectile.ai[2];

		private float Fade
		{
			get {
				float f = MathF.Min(Age / 15f, Projectile.timeLeft / 30f);
				if (Kind == CircleKind.Trap && Fired > 0f)
					f = MathF.Min(f, 1f - (Age - Fired) / TrapAfterTicks);
				return Math.Clamp(f, 0f, 1f);
			}
		}

		/// <summary>
		/// True while the circle is formed (used by CirclePlayer / CircleAmpGlobal). The cached list in CircleAmpSystem may
		/// outlive a killed circle within a tick, hence the active / slot check.
		/// </summary>
		public bool Working => Projectile.active && Projectile.ModProjectile == this && Age >= 15f && Projectile.timeLeft > 10;

		public override void AI()
		{
			SpellCode code = Code;
			CircleKind kind = Kind;
			if (Projectile.localAI[1] == 0f) {
				Projectile.timeLeft = CircleGlyphs.LifeTicks(kind, code.Stage);
				Projectile.localAI[1] = Projectile.timeLeft + 1;
				Projectile.localNPCHitCooldown = kind == CircleKind.Zone ? CircleGlyphs.ZonePulseTicks : -1;
				OnPlaced(code, kind);
			}
			Projectile.velocity = Vector2.Zero;
			var look = new SpellLook(code);
			float age = Age;
			look.AddLight(Projectile.Center, (kind == CircleKind.Amp ? 0.55f : 0.35f) * Fade);

			if (kind == CircleKind.Trap) {
				if (Fired <= 0f && age >= CircleGlyphs.TrapArmTicks && Projectile.owner == Main.myPlayer && Projectile.damage > 0 && EnemyInside()) {
					Projectile.ai[2] = age;
					Projectile.netUpdate = true;
				}
				if (Fired > 0f && Projectile.localAI[0] == 0f) {
					Projectile.localAI[0] = 1f; // every client plays the burst once, when it sees ai[2] set
					OnTrapFired(code, look);
				}
				if (Fired > 0f && age - Fired >= TrapAfterTicks)
					Projectile.Kill();
			}
			else if (kind == CircleKind.Zone && Projectile.damage > 0 && code.Chain.Length > 1 && age > 15f && (int)age % CircleGlyphs.ZonePulseTicks == 0 && !Main.dedServ) {
				GlyphFx.Ring(Projectile.Center, Radius, code, Projectile.owner, 24);
			}

			if (!Main.dedServ)
				Particles(code, kind, look);
		}

		private void OnPlaced(SpellCode code, CircleKind kind)
		{
			// World use of the effects (freeze water, cut webs, dig the floor): at once for the ring and the zone, when it fires for the trap.
			if (kind != CircleKind.Trap)
				WorldUse(kind);
			if (Main.dedServ)
				return;
			SoundEngine.PlaySound((kind == CircleKind.Amp ? SoundID.Item29 : SoundID.Item8) with { Volume = 0.45f, Pitch = -0.2f + 0.15f * code.Stage }, Projectile.Center);
			var look = new SpellLook(code);
			float budget = FxSafety.ParticleScale(Projectile.owner);
			FxParticles.Burst(Projectile.Center, (int)(30 * budget), 3f, look.Main, 0.3f, 24, glow: true, FxLayer.BehindNPCs, FxSafety.Intensity(Projectile.owner, Projectile.Center, Radius));
			GlyphFx.Ring(Projectile.Center, Radius * 1.3f, code, Projectile.owner, 22);
		}

		private void WorldUse(CircleKind kind)
		{
			Point ground = (Projectile.Center + new Vector2(0f, 10f)).ToTileCoordinates();
			ApplyWorld(Projectile.Center, (int)(Radius / 16f), kind == CircleKind.Amp ? null : ground);
		}

		private void OnTrapFired(SpellCode code, SpellLook look)
		{
			WorldUse(CircleKind.Trap);
			look.AddLight(Projectile.Center, 1.3f);
			if (Main.dedServ)
				return;
			SoundEngine.PlaySound(SoundID.Item14 with { Volume = 0.5f, Pitch = 0.2f + 0.1f * code.Stage }, Projectile.Center);
			float budget = FxSafety.ParticleScale(Projectile.owner);
			float k = FxSafety.Intensity(Projectile.owner, Projectile.Center, Radius);
			FxParticles.Burst(Projectile.Center, (int)(70 * budget), 7f, look.Main, 0.45f, 26, glow: true, FxLayer.BehindNPCs, k);
			FxParticles.Burst(Projectile.Center, (int)(30 * budget), 3.5f, look.Accent, 0.6f, 22, glow: true, FxLayer.BehindNPCs, k);
			GlyphFx.Ring(Projectile.Center, Radius * 1.8f, code, Projectile.owner, 22);
			GlyphFx.Ring(Projectile.Center, Radius * 1.1f, code, Projectile.owner, 16);
			// Sparks thrown up from the rim.
			int n = FxQuality.Particles((int)(24 * budget));
			for (int i = 0; i < n; i++) {
				float a = MathHelper.TwoPi * i / n;
				Vector2 rim = Projectile.Center + new Vector2(MathF.Cos(a) * Radius, MathF.Sin(a) * Radius * GroundSquash);
				FxParticles.Spawn(new FxParticle {
					Position = rim,
					Velocity = new Vector2(MathF.Cos(a) * 1.2f, -4f - Main.rand.NextFloat(3f)),
					Drag = 0.93f,
					Scale = 0.4f,
					ScaleEnd = 0f,
					Spin = 0.2f,
					Color = i % 2 == 0 ? look.Main : look.Accent,
					Glow = true,
					MaxLife = 30,
					Motion = FxMotion.Drift,
					Sprite = FxSprite.Spark,
					Intensity = k,
				});
			}
		}

		private bool EnemyInside()
		{
			float r = Radius;
			foreach (NPC npc in Main.ActiveNPCs) {
				if (npc.CanBeChasedBy(Projectile) && Touches(npc.Hitbox, r))
					return true;
			}
			return false;
		}

		private bool Touches(Rectangle box, float r)
		{
			Vector2 c = Projectile.Center;
			Vector2 near = new(Math.Clamp(c.X, box.Left, box.Right), Math.Clamp(c.Y, box.Top, box.Bottom));
			return Vector2.DistanceSquared(near, c) <= r * r;
		}

		/// <summary>Is a world point inside this circle (amp ring: the upright disc; ground circles: the radius around the centre).</summary>
		public bool Contains(Vector2 p) => Vector2.DistanceSquared(p, Projectile.Center) <= Radius * Radius;

		public bool Contains(Rectangle box) => Touches(box, Radius);

		public override bool? CanDamage()
		{
			if (Projectile.damage <= 0)
				return false;
			switch (Kind) {
				case CircleKind.Trap:
					return Fired > 0f && Age - Fired < TrapBurstTicks ? null : false;
				case CircleKind.Zone:
					// Pulse only when the chain carries effects; a bare zone is a pure buff.
					return Code.Chain.Length > 1 && Age > 15f && (int)Age % CircleGlyphs.ZonePulseTicks < 2 ? null : false;
				default:
					return false;
			}
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) => Touches(targetHitbox, Radius);

		protected override Vector2 PushOrigin => Projectile.Center;

		protected override float HitMarkSize => Kind == CircleKind.Trap ? 1.1f : 0.7f;

		// ---------- particles ----------

		private void Particles(SpellCode code, CircleKind kind, SpellLook look)
		{
			float fade = Fade;
			if (fade <= 0f)
				return;
			float budget = FxSafety.ParticleScale(Projectile.owner) * fade;
			float k = FxSafety.Intensity(Projectile.owner, Projectile.Center, Radius);
			Vector2 c = Projectile.Center;
			float r = Radius;
			switch (kind) {
				case CircleKind.Trap: {
					if (Fired > 0f)
						return;
					// Embers crawl along the rim; more of them once armed.
					float armed = Age >= CircleGlyphs.TrapArmTicks ? 1f : 0.4f;
					for (int i = 0, n = Count(budget * armed, 3); i < n; i++)
						FxParticles.Spawn(new FxParticle {
						Anchor = c,
						Squash = new Vector2(1f, GroundSquash),
						Angle = Main.rand.NextFloat(MathHelper.TwoPi),
						AngularSpeed = Main.rand.NextBool() ? 0.03f : -0.03f,
						Radius = r * Main.rand.NextFloat(0.9f, 1.02f),
						Scale = Main.rand.NextFloat(0.1f, 0.18f),
						ScaleEnd = 0f,
						Color = Main.rand.NextBool(3) ? look.Accent : look.Main,
						Glow = true,
						MaxLife = 36,
						Motion = FxMotion.Orbit,
						Sprite = FxSprite.Glow,
						Intensity = k,
					});
					break;
				}
				case CircleKind.Amp: {
					// Two streams of motes running round the ring in opposite directions, and sparks drawn into the centre.
					for (int i = 0, n = Count(budget, 6); i < n; i++)
						FxParticles.Spawn(new FxParticle {
						Anchor = c,
						Angle = Main.rand.NextFloat(MathHelper.TwoPi),
						AngularSpeed = Main.rand.NextBool() ? 0.05f : -0.05f,
						Radius = r * Main.rand.NextFloat(0.92f, 1.04f),
						Scale = Main.rand.NextFloat(0.12f, 0.2f),
						ScaleEnd = 0f,
						Color = Main.rand.NextBool(3) ? look.Accent : look.Main,
						Glow = true,
						MaxLife = 40,
						Motion = FxMotion.Orbit,
						Sprite = FxSprite.Glow,
						Intensity = k,
					});
					for (int i = 0, n = Count(budget, 2); i < n; i++)
						FxParticles.Spawn(new FxParticle {
						Position = c + Main.rand.NextVector2CircularEdge(r, r),
						Anchor = c,
						Scale = 0.25f,
						ScaleEnd = 0.05f,
						Spin = 0.15f,
						Color = look.Main,
						Glow = true,
						MaxLife = 40,
						Motion = FxMotion.Converge,
						Sprite = FxSprite.Spark,
						Intensity = k,
					});
					break;
				}
				default: {
					// Motes spiralling up from the rim, and soft glows rising inside.
					for (int i = 0, n = Count(budget, 4); i < n; i++)
						FxParticles.Spawn(new FxParticle {
						Anchor = c,
						Squash = new Vector2(1f, GroundSquash),
						Velocity = new Vector2(0f, -0.8f),
						Angle = Main.rand.NextFloat(MathHelper.TwoPi),
						AngularSpeed = 0.03f,
						Radius = r * Main.rand.NextFloat(0.85f, 1f),
						Scale = Main.rand.NextFloat(0.15f, 0.25f),
						ScaleEnd = 0f,
						Color = Main.rand.NextBool(3) ? look.Accent : look.Main,
						Glow = true,
						MaxLife = 50,
						Motion = FxMotion.Spiral,
						Sprite = FxSprite.Glow,
						Intensity = k,
					});
					for (int i = 0, n = Count(budget, 2); i < n; i++)
						FxParticles.Spawn(new FxParticle {
						Position = c + new Vector2(Main.rand.NextFloat(-r, r) * 0.8f, Main.rand.NextFloat(-6f, 2f)),
						Velocity = new Vector2(0f, -Main.rand.NextFloat(0.6f, 1.4f)),
						Drag = 0.99f,
						Scale = 0.35f,
						ScaleEnd = 0.1f,
						Color = Color.Lerp(look.Main, Color.White, 0.3f),
						Glow = true,
						MaxLife = 60,
						Motion = FxMotion.Drift,
						Sprite = Main.rand.NextBool(4) ? FxSprite.Spark : FxSprite.Glow,
						Intensity = k,
					});
					break;
				}
			}
		}

		/// <summary>Particles to spawn this tick: FxQuality.Particles(countAtHigh) * budget, rounded randomly (no closure per tick).</summary>
		private static int Count(float budget, int countAtHigh)
		{
			float want = FxQuality.Particles(countAtHigh) * budget;
			return (int)want + (Main.rand.NextFloat() < want - (int)want ? 1 : 0);
		}

		// ---------- drawing ----------

		public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI)
		{
			behindNPCs.Add(index); // enemies and every projectile stay on top
		}

		public override bool PreDraw(ref Color lightColor)
		{
			if (!FxPrim.Ready || Projectile.localAI[1] == 0f)
				return false;
			SpellCode code = Code;
			CircleKind kind = Kind;
			var look = new SpellLook(code);
			Vector2 c = Projectile.Center;
			float r = Radius;
			float fade = Fade;
			float k = FxSafety.Intensity(Projectile.owner, c, r) * fade;
			if (k <= 0f)
				return false;
			float time = (float)Main.timeForVisualEffects / 60f + Projectile.identity * 0.37f;
			float age = Age;
			float progress = Math.Clamp(age / 30f, 0f, 1f);
			float scale = r / Ref;
			MagicCircle circle = kind switch { CircleKind.Amp => AmpCircle, CircleKind.Zone => ZoneCircle, _ => TrapCircle };
			Vector2 squash = kind == CircleKind.Amp ? Vector2.One : new Vector2(1f, GroundSquash);

			float swell = 1f;
			float armedPulse = 0f;
			if (kind == CircleKind.Trap) {
				if (Fired > 0f)
					swell = 1f + 0.5f * MathF.Sqrt(Math.Clamp((age - Fired) / TrapAfterTicks, 0f, 1f));
				else if (age >= CircleGlyphs.TrapArmTicks)
					armedPulse = 0.5f + 0.5f * MathF.Sin(time * 5f);
			}
			else if (kind == CircleKind.Zone) {
				swell = 1f + 0.05f * MathF.Max(0f, 1f - ((int)age % CircleGlyphs.ZonePulseTicks) / 10f);
			}
			// Trap waits dim (it should read as a hidden mine) and brightens when armed.
			float lineK = kind == CircleKind.Trap && Fired <= 0f ? k * (0.4f + 0.25f * armedPulse) : k * 0.7f;

			FxDraw.BeginPrimsInProjectileDraw();
			circle.DrawLines(c, time, scale * swell, progress, look.Glows ? look.Body(c, lineK) : look.AccentGlow(lineK * 0.85f), squash);
			switch (kind) {
				case CircleKind.Trap:
					if (Fired > 0f) {
						// Burst: spikes shoot up from the rim.
						float t = Math.Clamp((age - Fired) / 14f, 0f, 1f);
						int spikes = 10;
						for (int i = 0; i < spikes; i++) {
							float a = MathHelper.TwoPi * i / spikes + time;
							Vector2 p = c + new Vector2(MathF.Cos(a) * r * 0.8f, MathF.Sin(a) * r * 0.8f * GroundSquash);
							float h = (30f + 12f * code.Stage) * MathF.Sin(t * MathHelper.Pi);
							FxPrim.Beam(p, p - new Vector2(0f, h), 3f, look.Core(k * 0.8f));
						}
					}
					break;
				case CircleKind.Amp: {
					// Chevrons pointing inward on the rim: "fly through here".
					int marks = 6;
					for (int i = 0; i < marks; i++) {
						float a = MathHelper.TwoPi * i / marks - time * 0.6f;
						Vector2 dir = a.ToRotationVector2();
						Vector2 tip = c + dir * (r * 0.78f);
						Vector2 side = new(-dir.Y, dir.X);
						Vector2 back = tip + dir * 10f * scale;
						FxPrim.Line(back + side * 6f * scale, tip, 1.5f, look.Core(k * 0.7f), look.Core(k * 0.7f));
						FxPrim.Line(back - side * 6f * scale, tip, 1.5f, look.Core(k * 0.7f), look.Core(k * 0.7f));
					}
					break;
				}
				default: {
					// Light pillars rising from the rim.
					int rays = 10;
					for (int i = 0; i < rays; i++) {
						float a = time * 0.3f + MathHelper.TwoPi * i / rays;
						Vector2 p = c + new Vector2(MathF.Cos(a) * r, MathF.Sin(a) * r * GroundSquash);
						float h = (16f + 10f * MathF.Sin(time * 3f + i)) * progress * (0.8f + 0.2f * code.Stage);
						FxPrim.Beam(p, p - new Vector2(0f, h), 2.5f, look.AccentGlow(k * 0.45f));
					}
					break;
				}
			}
			FxDraw.EndPrimsInProjectileDraw();

			SpriteBatch sb = Main.spriteBatch;
			float runeK = kind == CircleKind.Trap && Fired <= 0f ? 0.45f + 0.35f * armedPulse : 0.9f;
			circle.DrawRunes(sb, c, time, scale * swell, progress, look.Core(k * runeK), squash);
			Vector2 s = c - Main.screenPosition;
			float coreK = kind == CircleKind.Trap ? (Fired > 0f ? 0.5f : 0.08f + 0.08f * armedPulse) : 0.18f;
			sb.Draw(FxTextures.Glow, s, null, look.Core(k * coreK), 0f, FxTextures.Glow.Size() / 2f, new Vector2(r * 2f, r * 2f * squash.Y) / 64f * swell, SpriteEffects.None, 0f);
			// Centre mark (placeholder art, greyscale, tinted here).
			Texture2D mark = MarkTexture(kind);
			sb.Draw(mark, s, null, look.Core(k * runeK), kind == CircleKind.Amp ? time * 0.5f : 0f, mark.Size() / 2f, new Vector2(1f, squash.Y), SpriteEffects.None, 0f);

			// The chain's runes stand above the centre (ground circles) or circle inside the ring.
			Span<GlyphId> g = stackalloc GlyphId[3];
			int n = code.Chain.Glyphs3(g);
			for (int i = 0; i < n; i++) {
				int rune = CircleGlyphs.Get(g[i])?.Rune ?? 0;
				Vector2 p;
				if (kind == CircleKind.Amp) {
					float a = time * 1.2f + MathHelper.TwoPi * i / n;
					p = s + a.ToRotationVector2() * r * 0.5f;
				}
				else {
					p = s + new Vector2((i - (n - 1) / 2f) * 20f, -18f - 4f * MathF.Sin(time * 2f + i));
				}
				sb.Draw(FxTextures.Runes, p, FxTextures.RuneFrame(rune), look.Core(k * runeK), 0f, new Vector2(FxTextures.RuneSize / 2f), 0.9f, SpriteEffects.None, 0f);
			}
			return false;
		}
	}
}
