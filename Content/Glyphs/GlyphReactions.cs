using System;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Casting;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Glyphs
{
	// Spell-only follow-ups run on the projectile owner. Shared statuses live in GlyphImpact.
	public static class GlyphReactions
	{
		public static void Apply(GlyphSpellProj source, NPC target, SpellCode code, int damageDone)
		{
			SpellChain c = code.Chain;

			// 雷殛: an enemy charged by an earlier 雷殛 hit passes this hit's strike on to others (the charge is spent).
			int charged = target.FindBuffIndex(ModContent.BuffType<GlyphCharged>());
			if (charged >= 0) {
				target.DelBuff(charged);
				Conduct(source, target, damageDone);
			}

			if (GlyphImpact.React(target, c))
				Splash(source, target, damageDone, SpellBalance.VaporShare, SpellBalance.VaporRadius);

			// 点燃 + 疾风 = 燎原: the target is already on fire; ignite the closest other enemies around it too.
			if (c.Has(GlyphId.Gust) && target.HasBuff(BuffID.OnFire))
				IgniteNearby(target, SpellBalance.WildfireRadius, SpellBalance.WildfireMaxTargets, SpellBalance.WildfireTicks);

			// 辉光标记 + 连锁 = 引雷: handled where the chain picks its next target (GlyphArcProj.Jump), not here —
			// that is the one reaction that changes a *choice* (which NPC gets jumped to) rather than adding an effect.
		}

		/// <summary>蒸腾's splash: <see cref="NPC.SimpleStrikeNPC"/> syncs each hit like any other strike; the Boss 10% ledger (m3-glyph-combo 6.1) is charged the same way a trigger's sub-clause is, through the source projectile's own release tag.</summary>
		private static void Splash(GlyphSpellProj source, NPC origin, int baseDamage, float share, float radius)
		{
			if (source.Projectile.owner != Main.myPlayer)
				return;
			int dmg = Math.Max(1, (int)(baseDamage * share));
			bool hasTag = GlyphPayloads.TryGetReleaseTag(source.Projectile.whoAmI, out uint tag);
			foreach (NPC n in Main.ActiveNPCs) {
				if (n.whoAmI == origin.whoAmI || !n.CanBeChasedBy(source.Projectile))
					continue;
				if (Vector2.DistanceSquared(n.Center, origin.Center) > radius * radius)
					continue;
				int allowed = dmg;
				if (hasTag) {
					float allowance = GlyphPayloads.BossAllowance(tag, n);
					if (allowance < float.MaxValue)
						allowed = Math.Min(allowed, (int)allowance);
				}
				if (allowed <= 0)
					continue;
				int hitDirection = n.Center.X >= origin.Center.X ? 1 : -1;
				int dealt = n.SimpleStrikeNPC(allowed, hitDirection, false, 0f, DamageClass.Magic);
				if (hasTag && dealt > 0)
					GlyphPayloads.AddBossDamage(tag, n, dealt);
			}
		}

		/// <summary>
		/// 雷殛 (M3-g5 / T2-G): the <see cref="SpellBalance.ThunderTargets"/> nearest other enemies within <see cref="SpellBalance.ThunderRadius"/>
		/// of the charged enemy take <see cref="SpellBalance.ThunderShare"/> of this hit. Never the charged enemy itself, so it adds
		/// reach, not single-target damage; goes through the source's release tag, so the Boss 10% ledger sees it like a splash.
		/// </summary>
		private static void Conduct(GlyphSpellProj source, NPC origin, int baseDamage)
		{
			if (source.Projectile.owner != Main.myPlayer)
				return;
			int dmg = Math.Max(1, (int)(baseDamage * SpellBalance.ThunderShare));
			bool hasTag = GlyphPayloads.TryGetReleaseTag(source.Projectile.whoAmI, out uint tag);
			var near = new System.Collections.Generic.List<(float d, NPC n)>();
			foreach (NPC n in Main.ActiveNPCs) {
				if (n.whoAmI == origin.whoAmI || !n.CanBeChasedBy(source.Projectile))
					continue;
				float d = Vector2.DistanceSquared(n.Center, origin.Center);
				if (d <= SpellBalance.ThunderRadius * SpellBalance.ThunderRadius)
					near.Add((d, n));
			}
			near.Sort((a, b) => a.d.CompareTo(b.d));
			for (int i = 0; i < near.Count && i < SpellBalance.ThunderTargets; i++) {
				NPC n = near[i].n;
				int allowed = dmg;
				if (hasTag) {
					float allowance = GlyphPayloads.BossAllowance(tag, n);
					if (allowance < float.MaxValue)
						allowed = Math.Min(allowed, (int)allowance);
				}
				if (allowed <= 0)
					continue;
				int dealt = n.SimpleStrikeNPC(allowed, n.Center.X >= origin.Center.X ? 1 : -1, false, 0f, DamageClass.Magic);
				if (hasTag && dealt > 0)
					GlyphPayloads.AddBossDamage(tag, n, dealt);
				if (!Main.dedServ)
					Terraria.Dust.QuickDustLine(origin.Center, n.Center, 6f, AspectRegistry.Get(M3GIds.AspectStorm).Color);
			}
		}

		/// <summary>燎原: ignites the <paramref name="maxTargets"/> closest other enemies within <paramref name="radius"/> of <paramref name="origin"/>.</summary>
		private static void IgniteNearby(NPC origin, float radius, int maxTargets, int ticks)
		{
			Span<float> bestDist = stackalloc float[maxTargets];
			Span<int> bestNpc = stackalloc int[maxTargets];
			int found = 0;
			float r2 = radius * radius;
			foreach (NPC n in Main.ActiveNPCs) {
				if (n.whoAmI == origin.whoAmI || !n.CanBeChasedBy())
					continue;
				float d = Vector2.DistanceSquared(n.Center, origin.Center);
				if (d > r2)
					continue;
				if (found < maxTargets) {
					bestDist[found] = d;
					bestNpc[found] = n.whoAmI;
					found++;
				}
				else {
					int worst = 0;
					for (int i = 1; i < maxTargets; i++) {
						if (bestDist[i] > bestDist[worst])
							worst = i;
					}
					if (d < bestDist[worst]) {
						bestDist[worst] = d;
						bestNpc[worst] = n.whoAmI;
					}
				}
			}
			for (int i = 0; i < found; i++)
				Main.npc[bestNpc[i]].AddBuff(BuffID.OnFire, ticks);
		}
	}

	/// <summary>冻结反应 (Boss): a deeper, reaction-only slow — shares the hex buffs' no-save placeholder icon convention.</summary>
	public sealed class GlyphReactionSlow : GlyphHexBuff { }

	/// <summary>溃甲反应: the extra -4 defense on top of Shatter's own -8 (8 -&gt; 12 total), normal enemies only.</summary>
	public sealed class GlyphReactionCorrode : GlyphHexBuff
	{
		public override void Update(NPC npc, ref int buffIndex) => npc.defense -= SpellBalance.CorrodeShatterExtraDefense;
	}

	public sealed class GlyphReactionNPC : GlobalNPC
	{
		public override void PostAI(NPC npc)
		{
			if (npc.HasBuff<GlyphReactionSlow>())
				npc.position -= npc.velocity * SpellBalance.ReactionBossSlow;
		}

		public override void DrawEffects(NPC npc, ref Color drawColor)
		{
			if (npc.HasBuff<GlyphReactionSlow>() || npc.HasBuff<GlyphReactionCorrode>())
				drawColor = Color.Lerp(drawColor, AspectRegistry.Get(AspectRegistry.Chaos).Color, 0.2f);
		}
	}
}
