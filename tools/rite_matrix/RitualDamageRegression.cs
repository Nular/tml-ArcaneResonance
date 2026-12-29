using System;
using ArcaneResonance.Content.Ritual.Arcana;
using ArcaneResonance.Content.Ritual.Arcana.Burst;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

internal static class RitualDamageRegression
{
	internal static void Run(Action<string, bool> check)
	{
		var saved = (Main.npc, Main.dedServ, Main.netMode);
		try {
			Main.dedServ = true;
			Main.netMode = NetmodeID.SinglePlayer;
			Main.npc = new NPC[Main.maxNPCs + 1];
			var boss = Main.npc[1] = new NPC {
				active = true, boss = true, whoAmI = 1, realLife = -1, type = NPCID.EyeofCthulhu, lifeMax = 50000, life = 50000
			};

			var burst = new BurstProj();
			typeof(ModType<Projectile>).GetProperty("Entity").SetValue(burst, new Projectile());
			burst.SetDefaults();

			NPC.HitInfo Hit(int damage)
			{
				var modifiers = new NPC.HitModifiers();
				burst.ModifyHitNPC(boss, ref modifiers);
				return modifiers.ToHitInfo(damage, false, 0);
			}

			NPC.HitInfo hit = Hit(9000);
			check("秘印爆发伤害跟随威力，单次可超过首领最大生命的 6%", hit.Damage == 9000 && Hit(18000).Damage == 18000);
			burst.OnHitNPC(boss, hit, hit.Damage);
			check("爆发打出高伤后，后续波次仍按原本的局部免疫间隔命中",
				burst.Projectile.usesLocalNPCImmunity && burst.Projectile.localNPCHitCooldown == BurstProj.WaveGap - 2
				&& burst.CanHitNPC(boss) == null && Hit(9000).Damage == 9000);

			ArcanaHit.Strike(boss, 9000, 1, DamageClass.Magic);
			bool fullFirstHit = boss.life == 41000;
			ArcanaHit.Strike(boss, 9000, 1, DamageClass.Magic);
			check("手动秘印按每次打击的威力扣血，同一次施法的后续打击继续生效", fullFirstHit && boss.life == 32000);

			boss.dontTakeDamage = true;
			ArcanaHit.Strike(boss, 9000, 1, DamageClass.Magic);
			boss.dontTakeDamage = false;
			boss.immortal = true;
			ArcanaHit.Strike(boss, 9000, 1, DamageClass.Magic);
			check("手动秘印尊重原版无敌与不受伤状态", boss.life == 32000);
		}
		finally {
			(Main.npc, Main.dedServ, Main.netMode) = saved;
		}
	}
}
