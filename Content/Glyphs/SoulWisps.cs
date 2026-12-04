using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>
	/// 噬灵 (forbidden effect, M4 T2-B, m4-systems 2.2): the wisps an enemy leaves when a sentence with the glyph kills it. Purely local: a list on the caster's own
	/// client (no NPC, no projectile, nothing sent), drawn as particles. A wisp lives 8 s; touching it gives <see cref="SpellBalance.SoulWispMana"/> mana through the
	/// glyph budget that refills at the mana-regen cap (so it can never out-regenerate the cap), and at most <see cref="SpellBalance.SoulWispPerSecond"/> wisps are taken per second.
	/// </summary>
	public sealed class SoulWisps : ModSystem
	{
		private struct Wisp
		{
			public Vector2 Pos;
			public int Life;
			public float Phase;
		}

		private static readonly List<Wisp> wisps = new();
		private static uint bucket;
		private static int takenThisSecond;

		/// <summary>Owner's client: an enemy of this sentence died at <paramref name="at"/>.</summary>
		public static void Leave(Vector2 at)
		{
			if (Main.dedServ)
				return;
			if (wisps.Count >= SpellBalance.SoulWispMax)
				wisps.RemoveAt(0);
			wisps.Add(new Wisp { Pos = at, Life = SpellBalance.SoulWispTicks, Phase = Main.rand.NextFloat(MathHelper.TwoPi) });
			Color tint = AspectRegistry.Get(GlyphTable.Get(GlyphId.SoulEat).Aspect).Color;
			FxParticles.Burst(at, (int)(10 * FxSafety.ParticleScale(Main.myPlayer)), 2.5f, tint, 0.3f, 20, glow: true, FxLayer.BehindProjectiles);
		}

		public override void PostUpdateEverything()
		{
			if (wisps.Count == 0 || Main.dedServ)
				return;
			Player me = Main.LocalPlayer;
			uint now = Main.GameUpdateCount / 60;
			if (now != bucket) {
				bucket = now;
				takenThisSecond = 0;
			}
			Color tint = AspectRegistry.Get(GlyphTable.Get(GlyphId.SoulEat).Aspect).Color;
			float scale = FxQuality.Particles(10) / 10f * FxSafety.ParticleScale(me.whoAmI);
			for (int i = wisps.Count - 1; i >= 0; i--) {
				Wisp w = wisps[i];
				w.Life--;
				w.Phase += 0.08f;
				// Drifts up a little and leans toward the caster once close, so touching one is not a matter of pixels.
				w.Pos.Y += MathF.Sin(w.Phase) * 0.15f - 0.05f;
				Vector2 toMe = me.Center - w.Pos;
				float d = toMe.Length();
				if (!me.dead && d < 16f * 4f && d > 1f)
					w.Pos += toMe / d * 1.2f;
				bool taken = false;
				if (!me.dead && d < 22f && takenThisSecond < SpellBalance.SoulWispPerSecond) {
					takenThisSecond++;
					me.Glyphs().BudgetMana(SpellBalance.SoulWispMana);
					SoundEngine.PlaySound(SoundID.Item4 with { Volume = 0.3f, Pitch = 0.6f }, w.Pos);
					FxParticles.Burst(w.Pos, (int)(8 * scale), 2f, tint, 0.3f, 16, glow: true, FxLayer.BehindProjectiles);
					taken = true;
				}
				if (taken || w.Life <= 0) {
					wisps.RemoveAt(i);
					continue;
				}
				wisps[i] = w;
				Lighting.AddLight(w.Pos, tint.ToVector3() * 0.25f);
				if (Main.rand.NextFloat() < scale * 0.6f) {
					FxParticles.Spawn(new FxParticle {
						Position = w.Pos + Main.rand.NextVector2Circular(3f, 3f),
						Velocity = new Vector2(0f, -0.3f),
						Drag = 0.96f,
						Scale = w.Life < 90 && w.Life % 10 < 5 ? 0.08f : 0.2f, // blinks in its last 1.5 s
						ScaleEnd = 0.02f,
						Color = Main.rand.NextBool(3) ? Color.White : tint,
						Glow = true,
						MaxLife = 14,
						Motion = FxMotion.Drift,
						Sprite = FxSprite.Glow,
					});
				}
			}
		}

		public override void OnWorldUnload() => wisps.Clear();

		public override void Unload() => wisps.Clear();
	}
}
