using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>
	/// The held charge of a glyph book (chosen-design 9, A.1 picture). While the owner holds left click it charges
	/// stage 1 -> 3; releasing casts through <see cref="SpellCaster"/>. A hit drops one stage.
	/// Picture: the ground circle gains a ring per stage, the chain's glyphs light up one by one in front of the hand,
	/// motes gather to the hand; at release the chain flashes (GlyphFx.ChainFlash, by the spell's lead projectile).
	/// ai[0] = SpellCode (stage unused), ai[1] = charge ticks, velocity = aim direction (unit).
	/// Owner-driven; others draw from the synced ai.
	/// </summary>
	public sealed class GlyphChargeProj : GlyphSpellProj, IChargeable
	{
		private const float Squash = 0.38f;

		private static readonly MagicCircle[] StageCircles = {
			new MagicCircle().Ring(36f, 2f).Runes(8, 29f, 0.7f, spin: 0.8f).Star(5, 2, 22f, 1.4f, spin: -1f),
			new MagicCircle().Ring(58f, 2f).Ticks(32, 50f, 55f, 1.2f, spin: -0.5f).Star(6, 2, 46f, 1.4f, spin: 0.6f),
			new MagicCircle().Ring(82f, 2.5f).Runes(14, 74f, 0.85f, spin: -0.35f).Polygon(8, 66f, 1.4f, spin: 0.4f).Ring(88f, 1f, alpha: 0.6f),
		};

		private static readonly MagicCircle HandCircle = new MagicCircle()
			.Ring(13f, 1.4f)
			.Star(6, 2, 11f, 1.1f, spin: 3f)
			.Ticks(12, 14f, 17f, 1f, spin: -2f, alpha: 0.7f);

		private int lastStage = 1;

		protected override void Defaults()
		{
			Projectile.width = 8;
			Projectile.height = 8;
			Projectile.friendly = false;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 2;
			Projectile.tileCollide = false;
		}

		public override bool? CanDamage() => false;

		protected override bool Lands => false;

		/// <summary>Stage 1-3 as drawn (circles, particles). The 4th stage of 超载 only adds a glow, see <see cref="CastStage"/>.</summary>
		public int Stage => SpellBalance.StageFor((int)Projectile.ai[1]);

		/// <summary>M3-g5: the owner's held book has 超载 on its active page (the held item's data reaches every client through SyncEquipment).</summary>
		private bool OverloadSeal => Owner.HeldItem?.ModItem is GlyphBook b && b.ActiveHasSeal(GlyphId.Overload);

		/// <summary>1-3 normally, 4 once 超载 is on the page and <see cref="SpellBalance.OverloadTicks"/> have been held: what <see cref="SpellCaster.CastGroup"/> receives.</summary>
		private int CastStage => SpellBalance.StageFor((int)Projectile.ai[1], OverloadSeal);

		private float Ticks => Projectile.ai[1];

		public void DropStage()
		{
			int stage = CastStage;
			if (stage <= 1)
				return;
			Projectile.ai[1] = stage == 4 ? SpellBalance.StageTicks[2] : SpellBalance.StageTicks[stage - 2];
			lastStage = Stage;
			Projectile.netUpdate = true;
			Player owner = Owner;
			CombatText.NewText(owner.Hitbox, Color.OrangeRed, GlyphText.StageLost.Value);
			SoundEngine.PlaySound(SoundID.Item27 with { Volume = 0.6f }, owner.Center);
			var look = new SpellLook(Code);
			FxParticles.Burst(owner.MountedCenter, 30, 5f, look.Main, 0.35f, 20, glow: true, FxLayer.BehindProjectiles);
		}

		public override void AI()
		{
			Player owner = Owner;
			if (!owner.active || owner.dead) {
				Projectile.Kill();
				return;
			}
			owner.Casting().MarkCharging(Projectile.whoAmI);
			Projectile.Center = owner.MountedCenter;
			Projectile.timeLeft = 2;
			owner.heldProj = Projectile.whoAmI;

			if (Projectile.owner == Main.myPlayer)
				OwnerUpdate(owner);
			if (!Projectile.active)
				return;

			Vector2 aim = Projectile.velocity.SafeNormalize(Vector2.UnitX * owner.direction);
			owner.ChangeDir(aim.X >= 0f ? 1 : -1);
			owner.itemRotation = MathF.Atan2(aim.Y * owner.direction, aim.X * owner.direction);
			owner.itemTime = owner.itemAnimation = 2;

			var look = new SpellLook(Code);
			look.AddLight(owner.MountedCenter, 0.25f + 0.15f * Stage);
			int stage = Stage;
			if (stage > lastStage) {
				lastStage = stage;
				StageUpFx(owner, stage, look);
			}
			else if (stage < lastStage)
				lastStage = stage;
			if (!Main.dedServ)
				Particles(owner, stage, look);
		}

		private void OwnerUpdate(Player owner)
		{
			if (owner.HeldItem.ModItem is not GlyphBook book) {
				Projectile.Kill();
				return;
			}
			Vector2 aim = (Main.MouseWorld - owner.MountedCenter).SafeNormalize(Vector2.UnitX * owner.direction);
			if (Vector2.DistanceSquared(aim, Projectile.velocity) > 0.01f) {
				Projectile.velocity = aim;
				if (Main.GameUpdateCount % 6 == 0)
					Projectile.netUpdate = true;
			}

			bool holding = owner.channel && !owner.noItems && !owner.CCed;
			// M3-g1: the mana-affordability check (and the actual cast below) now looks at the whole release the
			// page's cursor would read, not a single chain; peeking does not move the cursor (SpellCaster.PeekRelease).
			GlyphPage.Release rel = SpellCaster.PeekRelease(owner, book, out _);
			if (holding) {
				// Stop at the next stage threshold when its mana cannot be paid.
				int before = CastStage;
				bool overload = book.ActiveHasSeal(GlyphId.Overload);
				int top = overload ? 4 : 3;
				int nextTicks = before < 3 ? SpellBalance.StageTicks[before] : SpellBalance.OverloadTicks;
				bool blocked = before < top && Ticks + 1 >= nextTicks && rel.Sentences.Length > 0
					&& !SpellCaster.Affordable(owner, book, rel, before + 1);
				if (Ticks < (overload ? SpellBalance.OverloadTicks : SpellBalance.StageTicks[2]) && !blocked)
					Projectile.ai[1] += 1f / BookCore.StageTimeMult(book.Core); // 明辉 (T2-E): each stage takes 10% less time; 1 without the trait
				if (CastStage != before)
					Projectile.netUpdate = true;
				return;
			}

			// Released: cast the active page's next release (m3-glyph-combo 10 step 1).
			if (SpellCaster.CastGroup(owner, book.Item, book, CastStage, book.Core, aim))
				owner.SetDummyItemTime(Math.Max(1, rel.Final ? Math.Max(rel.Delay, SpellBalance.MinCycle) : rel.Delay));
			Projectile.Kill();
		}

		private void StageUpFx(Player owner, int stage, SpellLook look)
		{
			if (Main.dedServ)
				return;
			SoundEngine.PlaySound(SoundID.Item29 with { Volume = 0.45f, Pitch = -0.3f + 0.3f * stage }, owner.Center);
			float budget = FxSafety.ParticleScale(Projectile.owner);
			FxParticles.Burst(owner.MountedCenter, (int)(18 * stage * budget), 3f + stage, look.Main, 0.3f, 22, glow: true, FxLayer.BehindProjectiles);
			GlyphFx.Ring(owner.Bottom, StageCircles[stage - 1].OuterRadius * 1.15f, Code, Projectile.owner, 16);
			if (Projectile.owner == Main.myPlayer)
				CombatText.NewText(owner.Hitbox, look.Main, GlyphText.StageUp.Format(stage));
		}

		private void Particles(Player owner, int stage, SpellLook look)
		{
			float budget = FxSafety.ParticleScale(Projectile.owner);
			Vector2 hand = owner.MountedCenter + Projectile.velocity.SafeNormalize(Vector2.UnitX) * 20f;
			// Motes gather to the hand, more per stage.
			int n = (int)(FxQuality.Particles(1 + stage) * budget + Main.rand.NextFloat());
			for (int i = 0; i < n; i++) {
				FxParticles.Spawn(new FxParticle {
					Position = hand + Main.rand.NextVector2CircularEdge(70f, 70f) * Main.rand.NextFloat(0.6f, 1f),
					Anchor = hand,
					Follow = FxParticles.FollowPlayer(owner.whoAmI),
					Scale = Main.rand.NextFloat(0.1f, 0.18f),
					ScaleEnd = 0.04f,
					Color = Main.rand.NextBool(3) ? look.Accent : look.Main,
					Glow = true,
					MaxLife = 50,
					Motion = FxMotion.Converge,
					Sprite = FxSprite.Glow,
					Layer = FxLayer.BehindProjectiles,
				});
			}
			// Motes riding the outermost lit ground ring.
			float r = StageCircles[stage - 1].OuterRadius;
			if (Main.rand.NextFloat() < FxQuality.Particles(10) / 10f * budget * (0.4f + 0.3f * stage)) {
				FxParticles.Spawn(new FxParticle {
					Anchor = owner.Bottom,
					Follow = FxParticles.FollowPlayer(owner.whoAmI),
					Squash = new Vector2(1f, Squash),
					Angle = Main.rand.NextFloat(MathHelper.TwoPi),
					AngularSpeed = 0.04f * (stage % 2 == 0 ? -1f : 1f),
					Radius = r,
					RadiusSpeed = 0.2f,
					Scale = 0.14f,
					ScaleEnd = 0f,
					Color = look.Main,
					Glow = true,
					MaxLife = 36,
					Motion = FxMotion.Orbit,
					Sprite = FxSprite.Glow,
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
			Player owner = Owner;
			SpellCode code = Code;
			var look = new SpellLook(code);
			Vector2 foot = owner.Bottom;
			Vector2 aim = Projectile.velocity.SafeNormalize(Vector2.UnitX * owner.direction);
			Vector2 hand = owner.MountedCenter + aim * 20f;
			float ticks = Ticks;
			int stage = Stage;
			float time = (float)Main.timeForVisualEffects / 60f;
			float k = FxSafety.Intensity(Projectile.owner, foot, StageCircles[stage - 1].OuterRadius);
			var squash = new Vector2(1f, Squash);

			// Fill of each stage's circle: stage 1 draws in over its first 0.5 s, stages 2 / 3 over their own window.
			Span<float> fill = stackalloc float[3];
			fill[0] = Math.Clamp((ticks + 1f) / SpellBalance.StageTicks[1], 0f, 1f);
			fill[1] = Math.Clamp((ticks - SpellBalance.StageTicks[1]) / 14f, 0f, 1f);
			fill[2] = Math.Clamp((ticks - SpellBalance.StageTicks[2]) / 14f, 0f, 1f);
			// Ready glint: the next ring sketches itself faintly while it charges.
			float pre2 = Math.Clamp(ticks / SpellBalance.StageTicks[1], 0f, 1f);
			float pre3 = Math.Clamp((ticks - SpellBalance.StageTicks[1]) / (SpellBalance.StageTicks[2] - SpellBalance.StageTicks[1]), 0f, 1f);
			float f0 = fill[0], f1 = fill[1], f2 = fill[2];

			FxDraw.PrimsInsideProjectileDraw(() => {
				StageCircles[0].DrawLines(foot, time, 1f, f0, look.AccentGlow(k * 0.75f), squash);
				if (f1 > 0f)
					StageCircles[1].DrawLines(foot, -time, 1f, f1, look.Glows ? look.Body(foot, k * 0.7f) : look.AccentGlow(k * 0.6f), squash);
				else
					FxShapes.Ellipse(foot, 58f, squash, 1f, look.Core(k * 0.15f * pre2));
				if (f2 > 0f)
					StageCircles[2].DrawLines(foot, time, 1f, f2, look.Core(k * 0.6f), squash);
				else if (stage >= 2)
					FxShapes.Ellipse(foot, 82f, squash, 1f, look.Core(k * 0.15f * pre3));
				HandCircle.DrawLines(hand, time, 0.8f + 0.25f * stage, 1f, look.AccentGlow(k * 0.7f), new Vector2(0.5f, 1f));
				// Rays climbing from the outer ring at stage 3.
				if (stage == 3) {
					for (int i = 0; i < 10; i++) {
						float a = time * 0.5f + MathHelper.TwoPi * i / 10f;
						Vector2 p = foot + new Vector2(MathF.Cos(a) * 82f, MathF.Sin(a) * 82f * Squash);
						float h = (26f + 18f * MathF.Sin(time * 5f + i * 1.3f)) * f2;
						FxPrim.Beam(p, p - new Vector2(0f, h), 2.5f, look.AccentGlow(k * 0.55f));
					}
				}
			});

			SpriteBatch sb = Main.spriteBatch;
			StageCircles[0].DrawRunes(sb, foot, time, 1f, f0, look.Core(k * 0.9f), squash);
			if (f2 > 0f)
				StageCircles[2].DrawRunes(sb, foot, time, 1f, f2, look.Core(k * 0.8f), squash);
			sb.Draw(FxTextures.Glow, hand - Main.screenPosition, null, look.Core(k * (0.2f + 0.12f * stage)), 0f, FxTextures.Glow.Size() / 2f, 0.4f + 0.2f * stage, SpriteEffects.None, 0f);
			// 超载 (M3-g5): the 4th stage shows as a second, larger pulsing glow at the hand and a wide faint halo on the ground.
			if (CastStage == 4) {
				float pulse = 0.8f + 0.2f * MathF.Sin(time * 9f);
				sb.Draw(FxTextures.Glow, hand - Main.screenPosition, null, look.AccentGlow(k * 0.5f * pulse), 0f, FxTextures.Glow.Size() / 2f, 1.5f, SpriteEffects.None, 0f);
				sb.Draw(FxTextures.Glow, foot - Main.screenPosition, null, look.AccentGlow(k * 0.25f * pulse), 0f, FxTextures.Glow.Size() / 2f, new Vector2(7f, 7f * Squash), SpriteEffects.None, 0f);
			}

			if (Projectile.owner == Main.myPlayer && CastStage >= SpellBalance.UltimateMinStage
				&& Owner.HeldItem?.ModItem is GlyphBook ultBook && Owner.GetModPlayer<UltimatePlayer>().Ready) {
				Span<GlyphId> ultimates = stackalloc GlyphId[SpellBalance.MaxSealSlots];
				int count = ultBook.ActiveUltimates(ultimates);
				float beat = 0.75f + 0.25f * MathF.Sin(time * 8f);
				for (int i = 0; i < count; i++) {
					Vector2 above = hand + new Vector2((i - (count - 1) * 0.5f) * 30f, -34f);
					sb.Draw(FxTextures.Glow, above - Main.screenPosition, null, look.AccentGlow(k * 0.6f * beat), 0f, FxTextures.Glow.Size() / 2f, 0.9f, SpriteEffects.None, 0f);
					GlyphRunes.Draw(sb, ultimates[i], above - Main.screenPosition, look.Core(k), time, 1.2f);
				}
			}

			// The chain's glyphs, standing in a row in front of the hand, light up one after another.
			Span<GlyphId> g = stackalloc GlyphId[SpellChain.MaxLength];
			int n = code.Chain.Glyphs(g);
			float charge = Math.Clamp((ticks + 1f) / SpellBalance.StageTicks[2], 0f, 1f);
			for (int i = 0; i < n; i++) {
				float lit = Math.Clamp(charge * n - i, 0f, 1f);
				Vector2 p = hand + aim * (14f + 20f * i) + new Vector2(0f, MathF.Sin(time * 4f + i) * 2f);
				float pop = 1f + 0.35f * lit;
				sb.Draw(FxTextures.Glow, p - Main.screenPosition, null, look.AccentGlow(k * 0.35f * lit), 0f, FxTextures.Glow.Size() / 2f, 0.4f * pop, SpriteEffects.None, 0f);
				GlyphRunes.Draw(sb, g[i], p - Main.screenPosition, look.Core(k * (0.25f + 0.75f * lit)), 0f, 0.9f * pop);
			}
			return false;
		}
	}
}
