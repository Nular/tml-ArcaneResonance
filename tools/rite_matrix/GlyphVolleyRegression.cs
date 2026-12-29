using System;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Content.Glyphs;
using Terraria;
using Terraria.ModLoader;
using static ArcaneResonance.Common.Casting.GlyphId;

internal static class GlyphVolleyRegression
{
	internal static void Run(Action<string, bool> check)
	{
		Volley(check);
		Nested(check);
		BossHits(check);
	}

	private static GlyphPage.Release Read(GlyphId[] page) =>
		GlyphPage.PlanRelease(GlyphPage.Parse(page, SpellBalance.PageHeadSlotsFor(8)), 8, 0);

	private static void Volley(Action<string, bool> check)
	{
		GlyphId[] page = { TripleCast, Strike, Trigger, Bolt, Strike, Trigger, Bolt, Strike, Trigger, Bolt };
		var release = Read(page);
		check("三诵能编排三句带触发的落雷，满蓄时一发有 15 枚主弹",
			GlyphPage.Check(page, null, 8, out _) == PageProblem.None
			&& release.Sentences.Length == 3 && Array.TrueForAll(release.Sentences, c => c.Form == Strike)
			&& SpellBalance.ProjectileCount(Strike, 3) * release.Sentences.Length == 15);

		int slot = 100;
		int fired = 0;
		bool once = true;
		int[] boltDamage = { 27 };
		try {
			// Both releases' delayed hits resolve together. Resolve the real payloads without creating Terrarian projectiles.
			for (int cast = 1; cast <= 2; cast++) {
				uint tag = (uint)(60 * cast);
				int before = fired;
				for (int i = 0; i < release.Sentences.Length; i++) {
					int primaries = SpellBalance.ProjectileCount(release.Sentences[i].Form, 3);
					for (int j = 0; j < primaries; j++) {
						int who = slot++;
						GlyphPayloads.Register(who, tag, release.Subs[i], boltDamage, 0, 0f, null);
						var payload = GlyphPayloads.TakeTrigger(who);
						if (payload?.ProjectileDamage == 27)
							fired++;
						once &= GlyphPayloads.TakeTrigger(who) == null;
					}
				}
				check($"第 {cast} 发满蓄落雷的 15 枚主弹都可触发", fired - before == 15);
			}
			check("两发的 30 枚主弹同刻命中时，每枚子句仍各触发一次", fired == 30 && once);
		}
		finally {
			for (int i = 100; i < slot; i++)
				GlyphPayloads.Forget(i);
		}
	}

	private static void Nested(Action<string, bool> check)
	{
		GlyphId[] page = { Bolt, Timer, Strike, Trigger, Split, Chain, Touch };
		var release = Read(page);
		check("定时投射可接带分裂与连锁的触发落雷，再接触碰", GlyphPage.Check(page, null, 8, out _) == PageProblem.None
			&& release.Subs.Length == 1 && release.Subs[0]?.Sub?.Chain.Form == Touch);
		if (release.Subs.Length != 1 || release.Subs[0]?.Sub == null)
			return;

		const int primary = 150, child = 151, grandchild = 152;
		const uint tag = 240;
		try {
			GlyphPayloads.Register(primary, tag, release.Subs[0], new[] { 37, 83 }, 0, 0f, null);
			var first = GlyphPayloads.TakeTrigger(primary);
			var code = first?.Code ?? default;
			var packed = SpellCode.Unpack(code.PackChain(), code.PackMeta());
			check("触发落雷保留分裂与连锁的三个分支，弹幕编码后两种字形都在",
				packed.Chain.Form == Strike && packed.Chain.Has(Split) && packed.Chain.Has(Chain) && packed.Children == 3);
			first?.RegisterChild(child);
			var second = GlyphPayloads.TakeTrigger(child);
			check("定时落雷和下一层触碰分别使用各自的 37 与 83 点伤害",
				first?.ProjectileDamage == 37 && second != null && second.Code.Chain.Form == Touch && second.ProjectileDamage == 83);
			second?.RegisterChild(grandchild);
			check("最深子句保留原发的世界效果标记，命中时不再触发",
				GlyphPayloads.TryGetReleaseTag(grandchild, out uint childTag) && childTag == tag
				&& GlyphPayloads.TakeTrigger(grandchild) == null);
		}
		finally {
			GlyphPayloads.Forget(primary);
			GlyphPayloads.Forget(child);
			GlyphPayloads.Forget(grandchild);
		}
	}

	private static void BossHits(Action<string, bool> check)
	{
		const int slot = 160;
		int owner = Main.myPlayer;
		Player original = Main.player[owner];
		try {
			Main.player[owner] = new Player { whoAmI = owner };
			GlyphPayloads.RegisterReleaseTag(slot, 300);
			var boss = new NPC { active = true, boss = true, realLife = -1, life = 50000, lifeMax = 50000 };
			var projectile = new Projectile { whoAmI = slot, owner = owner, damage = 9000 };
			var code = new SpellCode(new SpellChain(Bolt), 3, 0, false);
			projectile.ai[0] = code.PackChain();
			projectile.ai[2] = code.PackMeta();

			int DamageOf(ModProjectile spell, bool crit)
			{
				typeof(ModType<Projectile>).GetProperty("Entity").SetValue(spell, projectile);
				var hit = new NPC.HitModifiers();
				spell.ModifyHitNPC(boss, ref hit);
				return hit.ToHitInfo(projectile.damage, crit, 0f).Damage;
			}

			check("普通字形对首领的一击能超过最大生命的 10%", DamageOf(new GlyphBoltProj(), false) == 9000);
			check("终极字形对首领的一击能超过最大生命的 6%，并正常暴击",
				DamageOf(new UltimateSunfallProj(), false) == 9000 && DamageOf(new UltimateSunfallProj(), true) == 18000);
		}
		finally {
			GlyphPayloads.Forget(slot);
			Main.player[owner] = original;
		}
	}
}
