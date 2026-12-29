using System;
using System.Linq;
using System.Reflection;
using ArcaneResonance.Content.Ritual.Arcana.DomainBasic;
using ArcaneResonance.Content.Ritual.Arcana.GenericArcana;
using ArcaneResonance.Content.Visitors.Moth;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Utilities;
using Act = ArcaneResonance.Content.Visitors.Moth.TwinbloomMoth.Move;

internal static partial class TwinbloomRegression
{
	// Exercise the actual cast, projectile damage and flower deaths. Hold the player still and
	// invulnerable so a dive cannot end the run or move the next set of flowers out of range.
	private static void Gardens(Player player, Action<string, bool> check)
	{
		var sigil = new DomainSigil();
		typeof(ModType<Item>).GetProperty("Entity").SetValue(sigil, new Item(ItemID.Book));
		sigil.SetDefaults();
		var cast = typeof(DomainSigil).GetMethod("SpawnBase", BindingFlags.NonPublic | BindingFlags.Instance);
		int type = sigil.Item.shoot;
		var old = (player.Center, Main.rand, Main.SceneMetrics, Main.BestiaryTracker, Main.ItemDropSolver,
			immunity: Projectile.perIDStaticNPCImmunity[type]);
		var credits = ContentSamples.NpcBestiaryCreditIdsByNpcNetIds;
		bool hadCredit = credits.TryGetValue(0, out var savedCredit);
		try {
			Main.SceneMetrics = new();
			Main.BestiaryTracker = new();
			Main.ItemDropSolver = new(new ItemDropDatabase());
			credits[0] = "GardenBud";
			Replay(spread: false);
			Replay(spread: true);
		}
		finally {
			if (hadCredit) credits[0] = savedCredit;
			else credits.Remove(0);
			(player.Center, Main.rand, Main.SceneMetrics, Main.BestiaryTracker, Main.ItemDropSolver,
				Projectile.perIDStaticNPCImmunity[type]) = old;
		}

		void Replay(bool spread)
		{
			Main.rand = new UnifiedRandom(7206);
			Main.npc = Enumerable.Range(0, Main.maxNPCs + 1).Select(i => new NPC { whoAmI = i }).ToArray();
			Main.projectile = Enumerable.Range(0, Main.maxProjectiles + 1).Select(i => new Projectile { whoAmI = i }).ToArray();
			var next = Projectile.perIDStaticNPCImmunity[type] = new uint[Main.maxNPCs];
			NPC boss = Main.npc[0];
			var moth = new TwinbloomMoth();
			Attach(boss, moth);
			moth.SetDefaults();
			boss.life = boss.lifeMax;
			boss.active = true;
			boss.Center = player.Center - Vector2.UnitY * 224;
			int hits = 0, openings = 0, dives = 0, waves = 0, beds = 0;
			bool wounded = false, firstWindow = false;
			int lifetime = DomainFieldProj.Duration * (spread ? 1 : GenericRite.BatchSize);
			for (int tick = 0; tick < lifetime && boss.life > boss.lifeMax / 2; tick++) {
				// GameUpdateCount is frozen outside the game. Count down tML's actual immunity entries.
				for (int i = 0; i < next.Length; i++)
					if (next[i] > Main.GameUpdateCount) next[i]--;
				moth.AI();
				if (moth.Blooming && moth.Age == 0) waves++;
				if (moth.State == Act.Dive && moth.Age == 0) dives++;
				boss.position += boss.velocity;
				foreach (NPC n in Main.ActiveNPCs) {
					if (n.ModNPC != null) continue;
					Vector2 site = n.Bottom;
					Attach(n, new FlowerPod());
					n.ModNPC.SetDefaults();
					n.Bottom = site;
					n.netID = 0; // No vanilla slime banner for a flower.
					n.life = n.lifeMax;
					n.buffImmune[BuffID.Slow] = true; // Stationary. No BuffLoader in this harness.
				}
				foreach (NPC n in Main.ActiveNPCs)
					if (n != boss) n.ModNPC.AI();

				int index = tick / sigil.Item.useTime;
				if (tick % sigil.Item.useTime == 0 && index < GenericRite.BatchSize) {
					if (spread) player.Center += Vector2.UnitX * 32 * index;
					var source = player.GetSource_ItemUse_WithPotentialAmmo(sigil.Item, 0);
					cast.Invoke(sigil, new object[] { player, source, type, sigil.Item.damage, 0f });
					player.Center = old.Center;
				}
				foreach (Projectile p in Main.ActiveProjectiles) {
					if (p.type != type) continue;
					if (p.ModProjectile == null) {
						beds++;
						Vector2 site = p.Center;
						Attach(p, new DomainFieldProj());
						p.ModProjectile.SetDefaults();
						p.Center = site;
						p.maxPenetrate = p.penetrate;
						p.arrow = false;
						p.CritChance = 4;
					}
					int hp = boss.life;
					bool flowering = moth.Blooming;
					p.ModProjectile.AI();
					p.Damage();
					if (hp > boss.life) hits++;
					if (moth.State == Act.Open && flowering) openings++;
					if (--p.timeLeft == 0) p.active = false;
				}
				if (tick == TwinbloomMoth.Opening)
					wounded = Main.npc.Any(n => n.active && n.ModNPC is FlowerPod && n.life < n.lifeMax);
				if (tick == DomainFieldProj.Duration - 1)
					firstWindow = beds == (spread ? 4 : 1) && hits == 8 && wounded && dives >= 2 && boss.life > 2000;
			}
			check((spread ? "错开两格可铺四片苔庭" : "原地连用四印只留一片苔庭") + "，前 20 秒刺伤八次，花苞留给玩家补刀", firstWindow);
			if (!spread)
				check($"一批苔庭原地守满 80 秒，灯蛾还剩 {boss.life} 血，露囊 {openings}/{waves} 轮，俯冲 {dives} 次",
					hits == 32 && boss.life > boss.lifeMax / 2 && dives > openings && !Main.projectile.Any(p => p.active && p.type == type));
		}
	}
}
