using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Content.Hammers;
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
			if (target.HasBuff<GlyphCharged>()) {
				GlyphImpact.Spend(target, ModContent.BuffType<GlyphCharged>());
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

		/// <summary>蒸腾 splashes nearby enemies once per shared-life body.</summary>
		private static void Splash(GlyphSpellProj source, NPC origin, int baseDamage, float share, float radius)
		{
			if (source.Projectile.owner != Main.myPlayer)
				return;
			int dmg = Math.Max(1, (int)(baseDamage * share));
			var bodies = new HashSet<int> { VigilRules.Body(origin) };
			foreach (NPC n in Main.ActiveNPCs) {
				if (!n.CanBeChasedBy(source.Projectile))
					continue;
				if (Vector2.DistanceSquared(n.Center, origin.Center) > radius * radius || !bodies.Add(VigilRules.Body(n)))
					continue;
				int hitDirection = n.Center.X >= origin.Center.X ? 1 : -1;
				n.SimpleStrikeNPC(dmg, hitDirection, false, 0f, DamageClass.Magic);
			}
		}

		/// <summary>
		/// 雷殛 (M3-g5 / T2-G): the <see cref="SpellBalance.ThunderTargets"/> nearest other enemies within <see cref="SpellBalance.ThunderRadius"/>
		/// of the charged enemy take <see cref="SpellBalance.ThunderShare"/> of this hit. A shared-life body counts as one enemy.
		/// </summary>
		private static void Conduct(GlyphSpellProj source, NPC origin, int baseDamage)
		{
			if (source.Projectile.owner != Main.myPlayer)
				return;
			int dmg = Math.Max(1, (int)(baseDamage * SpellBalance.ThunderShare));
			int root = VigilRules.Body(origin);
			var near = new List<(float d, NPC n, int body)>();
			foreach (NPC n in Main.ActiveNPCs) {
				if (!n.CanBeChasedBy(source.Projectile))
					continue;
				float d = Vector2.DistanceSquared(n.Center, origin.Center);
				if (d > SpellBalance.ThunderRadius * SpellBalance.ThunderRadius)
					continue;
				int body = VigilRules.Body(n);
				if (body != root)
					near.Add((d, n, body));
			}
			near.Sort((a, b) => a.d.CompareTo(b.d));
			var bodies = new HashSet<int>();
			foreach (var (_, n, body) in near) {
				if (!bodies.Add(body))
					continue;
				n.SimpleStrikeNPC(dmg, n.Center.X >= origin.Center.X ? 1 : -1, false, 0f, DamageClass.Magic);
				if (!Main.dedServ)
					Terraria.Dust.QuickDustLine(origin.Center, n.Center, 6f, AspectRegistry.Get(M3GIds.AspectStorm).Color);
				if (bodies.Count >= SpellBalance.ThunderTargets)
					break;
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

	/// <summary>溃甲反应: the extra -4 defense on top of Shatter's own -8 (8 -&gt; 12 total), normal enemies only. Read by <see cref="GlyphHexNPC"/>.</summary>
	public sealed class GlyphReactionCorrode : GlyphHexBuff { }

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
