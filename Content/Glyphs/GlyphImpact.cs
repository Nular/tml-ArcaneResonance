using ArcaneResonance.Common.Casting;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Glyphs
{
	// Only the effects common to a hammer face and a spell. Each weapon owns its own area damage.
	internal static class GlyphImpact
	{
		internal enum WetCombo { None, Freeze, Splash }

		internal static WetCombo Wet(bool wet, SpellChain c) => !wet ? WetCombo.None :
			c.Has(GlyphId.Freeze) || c.Has(GlyphId.Frost) ? WetCombo.Freeze :
			c.Has(GlyphId.Ignite) ? WetCombo.Splash : WetCombo.None;

		internal static bool BreakIce(bool chilled, SpellChain c) => chilled && c.Has(GlyphId.Push);
		internal const float IceBonus = 1.15f;

		internal static void Modify(NPC target, SpellChain c, int stage, Vector2 origin,
			ref NPC.HitModifiers modifiers, bool combos = true)
		{
			bool push = c.Has(GlyphId.Push);
			if (!push && !c.Has(GlyphId.Pull))
				return;
			modifiers.Knockback.Base += push ? SpellBalance.PushKnockback(stage) : SpellBalance.PullKnockback(stage);
			modifiers.HitDirectionOverride = (target.Center.X >= origin.X ? 1 : -1) * (push ? 1 : -1);
			if (combos && BreakIce(target.HasBuff<GlyphChill>(), c))
				modifiers.SourceDamage *= IceBonus;
		}

		// Resolve before applying this strike's own statuses, even on a page with several effects.
		internal static bool React(NPC target, SpellChain c)
		{
			if (BreakIce(target.HasBuff<GlyphChill>(), c)) {
				target.DelBuff(target.FindBuffIndex(ModContent.BuffType<GlyphChill>()));
				if (!Main.dedServ)
					CombatText.NewText(target.Hitbox, new Color(130, 228, 255),
						Terraria.Localization.Language.GetTextValue("Mods.ArcaneResonance.Vigil.BreakIce"));
			}
			if (c.Has(GlyphId.Shatter) && !target.boss && target.HasBuff(BuffID.Poisoned))
				target.AddBuff(ModContent.BuffType<GlyphReactionCorrode>(), SpellBalance.CorrodeShatterTicks);

			int wet = target.FindBuffIndex(BuffID.Wet);
			WetCombo combo = Wet(wet >= 0, c);
			if (combo != WetCombo.None)
				target.DelBuff(wet);
			if (combo == WetCombo.Freeze) {
				if (target.boss)
					target.AddBuff(ModContent.BuffType<GlyphReactionSlow>(), SpellBalance.ReactionSlowTicks);
				else
					target.AddBuff(BuffID.Frozen, SpellBalance.ReactionFreezeTicks);
			}
			return combo == WetCombo.Splash;
		}

		internal static void Apply(NPC target, SpellChain c, int s)
		{
			if (c.Has(GlyphId.Ignite))
				target.AddBuff(BuffID.OnFire, SpellBalance.IgniteTicks(s));
			if (c.Has(GlyphId.Freeze)) {
				target.AddBuff(ModContent.BuffType<GlyphChill>(), SpellBalance.ChillTicks(s));
				target.AddBuff(BuffID.Frostburn, 60 * s);
			}
			if (c.Has(GlyphId.Soak)) {
				target.AddBuff(BuffID.Wet, SpellBalance.WetTicks(s));
				target.AddBuff(ModContent.BuffType<GlyphChill>(), SpellBalance.SoakChillTicks(s));
			}
			if (c.Has(GlyphId.Corrode)) {
				target.AddBuff(BuffID.Poisoned, SpellBalance.PoisonTicks(s));
				target.AddBuff(ModContent.BuffType<GlyphShattered>(), SpellBalance.ShatterTicks(1));
			}
			if (c.Has(GlyphId.Shatter))
				target.AddBuff(ModContent.BuffType<GlyphShattered>(), SpellBalance.ShatterTicks(s));
		}
	}
}
