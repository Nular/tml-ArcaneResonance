using System;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>
	/// Form "投射": a glyph bolt. Textured head (lit or glowing by aspect) inside a spinning hexagram,
	/// a tapered trail, trailing motes. Dig mines the tile it hits; Freeze freezes water it flies through.
	/// M2: Seek homes; Delay turns it into a mine that stops, then bursts after ~1.5 s or when an enemy comes close;
	/// Area (and Delay) end in a blast. localAI[0] = updates lived.
	/// </summary>
	public sealed class GlyphBoltProj : GlyphSpellProj
	{
		public const float Speed = 11f;
		private const int Life = 70;
		private const float MineTrigger = 16f * 3f;

		private static readonly MagicCircle Head = new MagicCircle()
			.Star(6, 2, 11f, 1.2f, spin: 4f)
			.Ring(13f, 1f, alpha: 0.7f);

		private static readonly MagicCircle MineCircle = new MagicCircle()
			.Ring(22f, 1.4f)
			.Runes(6, 17f, 0.55f, spin: 1.2f)
			.Ticks(12, 24f, 28f, 1f, spin: -0.8f, alpha: 0.7f);

		private FxTrail trail;
		/// <summary>Owner-side: water tiles already frozen (was ai[2] in M1; ai[2] now carries the spell code).</summary>
		private int frozen;
		private bool worldDone;
		/// <summary>M3-g3: 定时 already released its sub-clause (avoids re-checking GlyphPayloads every tick after it fired).</summary>
		private bool timerFired;

		protected override void Defaults()
		{
			Projectile.width = 14;
			Projectile.height = 14;
			Projectile.penetrate = 1;
			Projectile.timeLeft = Life;
			Projectile.tileCollide = true;
			Projectile.extraUpdates = 1;
		}

		private float Size => 0.85f + 0.15f * Code.Stage;

		private bool IsMine => Code.Chain.Has(GlyphId.Delay);

		/// <summary>Delay: the bolt has stopped and waits.</summary>
		private bool Armed => IsMine && Projectile.localAI[0] > 24f && Projectile.velocity.LengthSquared() < 0.25f;

		public override void AI()
		{
			CastFlashOnce();
			SpellCode code = Code;
			// M3-g5 相位: a phasing bolt flies through blocks (it still hits enemies and times out as usual).
			Projectile.tileCollide = !code.Chain.Has(GlyphId.Phase);
			if (Projectile.localAI[0] == 0f && IsMine)
				Projectile.timeLeft = Life + SpellBalance.DelayTicks * 2 + 60;
			Projectile.localAI[0]++;
			var look = new SpellLook(code);

			if (code.Chain.Has(GlyphId.Seek) && Projectile.localAI[0] > 8f && !IsMine)
				Home(SpellBalance.SeekRange, SpellBalance.SeekTurn);

			// M3-g3 (m3-glyph-combo 2.3, 3.4): 定时 — only 投射 may carry it — releases its sub-clause at its own
			// position after SpellBalance.TimerTicks, regardless of whether it ever hits anything.
			if (!timerFired && code.Chain.Has(GlyphId.Timer) && Projectile.localAI[0] >= SpellBalance.TimerTicks) {
				timerFired = true;
				if (Projectile.owner == Main.myPlayer)
					GlyphPayloads.FireTrigger(Owner, Projectile.whoAmI, Projectile.Center, Projectile.velocity);
			}
			if (IsMine && Projectile.localAI[0] > 16f) {
				Projectile.velocity *= 0.9f;
				if (Projectile.velocity.LengthSquared() < 0.25f)
					Projectile.velocity = Vector2.Zero;
				if (Armed && Projectile.owner == Main.myPlayer && EnemyNear(MineTrigger))
					Projectile.Kill();
			}
			if (Projectile.velocity != Vector2.Zero)
				Projectile.rotation = Projectile.velocity.ToRotation();
			look.AddLight(Projectile.Center, 0.55f);

			// Freeze: a bridge over the water the bolt passes through.
			if (code.Chain.Has(GlyphId.Freeze) && Projectile.owner == Main.myPlayer && InWater(Projectile.Center) && frozen < SpellBalance.FreezeTiles(code.Stage))
				frozen += GlyphWorld.FreezeWater(Owner, Projectile.Center, 1, SpellBalance.FreezeTiles(code.Stage) - frozen);

			if (Main.dedServ)
				return;
			trail ??= new FxTrail(18);
			trail.Push(Projectile.Center);

			float budget = FxSafety.ParticleScale(Projectile.owner);
			int motes = (int)(FxQuality.Particles(2 + code.Stage) * budget * (Armed ? 0.2f : 0.5f) + Main.rand.NextFloat());
			for (int i = 0; i < motes; i++) {
				FxParticles.Spawn(new FxParticle {
					Position = Projectile.Center + Main.rand.NextVector2Circular(6f, 6f),
					Velocity = -Projectile.velocity * 0.15f + Main.rand.NextVector2Circular(0.8f, 0.8f),
					Drag = 0.93f,
					Scale = Main.rand.NextFloat(0.18f, 0.3f) * Size,
					ScaleEnd = 0f,
					Color = Main.rand.NextBool(3) ? look.Accent : look.Main,
					Glow = true,
					MaxLife = 24,
					Motion = FxMotion.Drift,
					Sprite = Main.rand.NextBool(3) ? FxSprite.Spark : FxSprite.Glow,
					Layer = FxLayer.BehindProjectiles,
				});
			}
		}

		/// <summary>评审建议 13: a 定时 bolt that dies before its timer (hit, tile, timeout) still releases its sub-clause where it ended.</summary>
		protected override void BeforeForget()
		{
			if (!timerFired && Code.Chain.Has(GlyphId.Timer)) {
				timerFired = true;
				GlyphPayloads.FireTrigger(Owner, Projectile.whoAmI, Projectile.Center, Projectile.velocity);
			}
		}

		private bool EnemyNear(float range)
		{
			foreach (NPC n in Main.ActiveNPCs) {
				if (n.CanBeChasedBy(Projectile) && Vector2.DistanceSquared(n.Center, Projectile.Center) < range * range)
					return true;
			}
			return false;
		}

		private static bool InWater(Vector2 world)
		{
			Point p = world.ToTileCoordinates();
			if (!WorldGen.InWorld(p.X, p.Y, 10))
				return false;
			Tile t = Main.tile[p.X, p.Y];
			return t.LiquidAmount > 0 && t.LiquidType == LiquidID.Water;
		}

		public override bool OnTileCollide(Vector2 oldVelocity)
		{
			Point tile = (Projectile.Center + oldVelocity.SafeNormalize(Vector2.Zero) * 12f).ToTileCoordinates();
			// M3-g3 (m3-glyph-combo 3.4): 触发 fires on the bolt's first hit, and a solid block counts as a hit.
			if (Code.Chain.Has(GlyphId.Trigger) && Projectile.owner == Main.myPlayer)
				GlyphPayloads.FireTrigger(Owner, Projectile.whoAmI, Projectile.Center, Projectile.velocity);
			if (IsMine) {
				// A mine sticks where it lands.
				Projectile.velocity = Vector2.Zero;
				return false;
			}
			worldDone = true;
			ApplyWorld(Projectile.Center, 1 + Code.Stage / 2, tile);
			return true;
		}

		protected override Vector2 ShardDirection => Projectile.velocity.LengthSquared() > 0.01f ? Projectile.velocity : -Vector2.UnitY;

		protected override void OnLand(int timeLeft)
		{
			SpellCode code = Code;
			bool blast = code.Chain.Has(GlyphId.Area) || IsMine;
			float r = Scaled(code, SpellBalance.BoltBlastRadius) * (IsMine ? 1.25f : 1f);
			if (!worldDone)
				ApplyWorld(Projectile.Center, blast ? 2 : 1 + code.Stage / 2, Projectile.Center.ToTileCoordinates());
			if (blast && Projectile.owner == Main.myPlayer) {
				// Area / Delay: hit everything in the blast once (vanilla explosive pattern).
				Projectile.Resize((int)(r * 2f), (int)(r * 2f));
				Projectile.penetrate = Projectile.maxPenetrate = -1;
				Projectile.Damage();
			}
			GlyphFx.HitMark(Projectile.Center, code, Projectile.owner, (0.8f + 0.2f * code.Stage) * (blast ? 1.6f : 1f));
			if (blast)
				GlyphFx.Ring(Projectile.Center, r * 1.3f, code, Projectile.owner, 18);
			SoundEngine.PlaySound((blast ? SoundID.Item14 : SoundID.Item10) with { Volume = 0.5f, Pitch = 0.3f }, Projectile.Center);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			if (!FxPrim.Ready)
				return false;
			SpellCode code = Code;
			var look = new SpellLook(code);
			Vector2 c = Projectile.Center;
			float k = FxSafety.Intensity(Projectile.owner, c, 20f);
			float time = (float)Main.timeForVisualEffects / 60f;
			float size = Size;
			bool armed = Armed;
			float blink = armed ? 0.6f + 0.4f * MathF.Sin(Projectile.localAI[0] * 0.25f) : 1f;

			FxDraw.PrimsInsideProjectileDraw(() => {
				if (!armed) {
					trail?.Draw(7f * size, look.Glows ? look.Body(c, k * 0.8f) : look.AccentGlow(k * 0.45f), Color.Transparent);
					trail?.Draw(2.5f * size, look.Core(k * 0.7f), Color.Transparent);
				}
				else
					MineCircle.DrawLines(c, time, size, 1f, look.AccentGlow(k * 0.6f * blink), Vector2.One);
				Head.DrawLines(c, time + Projectile.whoAmI, size, 1f, look.AccentGlow(k * 0.6f), Vector2.One);
			});

			SpriteBatch sb = Main.spriteBatch;
			Vector2 s = c - Main.screenPosition;
			Texture2D tex = Terraria.GameContent.TextureAssets.Projectile[Type].Value;
			if (armed)
				MineCircle.DrawRunes(sb, c, time, size, 1f, look.Core(k * 0.8f * blink), Vector2.One);
			sb.Draw(FxTextures.Glow, s, null, look.Core(k * 0.35f * blink), 0f, FxTextures.Glow.Size() / 2f, 0.55f * size, SpriteEffects.None, 0f);
			// Body: placeholder shard sprite, lit for water / earth / air, glowing for fire / arcane.
			sb.Draw(tex, s, null, look.Body(c, k), Projectile.rotation, tex.Size() / 2f, size, SpriteEffects.None, 0f);
			sb.Draw(FxTextures.Spark, s, null, look.Core(k * 0.9f), time * 6f, FxTextures.Spark.Size() / 2f, 0.55f * size, SpriteEffects.None, 0f);
			return false;
		}
	}
}
