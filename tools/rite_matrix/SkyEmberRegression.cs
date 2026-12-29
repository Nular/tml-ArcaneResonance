using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Configs;
using ArcaneResonance.Content.Glyphs;
using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Arcana.SkySeal;
using ArcaneResonance.Content.Visitors.Ray;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Utilities;

internal static class SkyEmberRegression
{
	internal static void Run(Action<string, bool> check)
	{
		var config = ArcaneServerConfig.Instance;
		var old = (Main.player, Main.myPlayer, Main.dedServ, Main.gameMenu, Main.netMode, Main.rand, Main.projectile, config.MaxProjectilesPerPlayer);
		const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
		var restore = new Dictionary<PropertyInfo, object>();
		void Register(ModProjectile mod, int type)
		{
			var slot = typeof(ModContent).Assembly.GetType("Terraria.ModLoader.ContentInstance`1")
				.MakeGenericType(mod.GetType()).GetProperty("Instance", flags);
			restore.Add(slot, slot.GetValue(null));
			typeof(ModType<Projectile>).GetProperty("Entity").SetValue(mod, new Projectile { type = type });
			slot.SetValue(null, mod);
		}
		try {
			Main.myPlayer = 0;
			Main.dedServ = true;
			Main.gameMenu = false;
			Main.netMode = NetmodeID.SinglePlayer;
			Main.rand = new UnifiedRandom(2132);
			Main.player = Enumerable.Repeat(new Player(), Main.maxPlayers + 1).ToArray();
			Main.projectile = Enumerable.Range(0, Main.maxProjectiles + 1).Select(i => new Projectile { whoAmI = i }).ToArray();
			var p = Main.player[0] = new Player { active = true, whoAmI = 0, Center = new Vector2(1024, 1024), statMana = 3 };
			config.MaxProjectilesPerPlayer = 0;
			Register(new UltimateSunfallProj(), ProjectileID.MagicMissile);
			Register(new UltimateShardProj(), ProjectileID.Bullet);
			Register(new UltimateNebulaProj(), ProjectileID.WaterBolt);
			Register(new UltimateStarProj(), ProjectileID.WoodenArrowFriendly);
			var stars = new SkyEmbers();
			typeof(ModType<Player>).GetProperty("Entity").SetValue(stars, p);
			var target = new NPC { active = true, type = NPCID.Zombie, life = 110, lifeMax = 110, Center = p.Center + new Vector2(128, 0) };
			var weapon = new Item(ItemID.WoodenSword);
			void Hit() => stars.OnHitNPCWithItem(weapon, target, default, 21);
			void Advance(int time)
			{
				for (int i = 0; i < time; i++)
					stars.PostUpdate();
			}
			void ProjectileHit(ModProjectile effect, int owner)
			{
				var shot = new Projectile { owner = owner };
				typeof(Projectile).GetProperty("ModProjectile").SetValue(shot, effect);
				stars.OnHitNPCWithProj(shot, target, default, 12);
			}
			Projectile[] Shots(int type) => Main.projectile.Where(z => z.active && z.type == type).ToArray();
			stars.Kindle(90);
			ProjectileHit(new SkySealProj(), 0);
			ProjectileHit(new SigilWave(), 0);
			ProjectileHit(new UltimateStarProj(), 0);
			ProjectileHit(new TidePulse(), 0);
			ProjectileHit(null, 1);
			stars.OnHitNPCWithItem(weapon, target, default, 0);
			check("天穹的光柱、印波、终极、来客追加攻击和别人的投射不抢余烬", stars.Remaining == 4 && !Main.projectile.Any(z => z.active));
			Hit();
			Advance(89);
			Hit();
			var sun = Shots(ProjectileID.MagicMissile).Single();
			check("普通武器打中一只普通怪就会引来焚日，连击保留下一枚", stars.Remaining == 3 &&
				sun.damage * SpellBalance.SunfallHits == 720 && sun.Center.X == target.Center.X);
			Advance(1);
			target.Center += Vector2.UnitX * 50;
			ProjectileHit(null, 0);
			var shards = Shots(ProjectileID.Bullet);
			check("1.5 秒后新落点引来真实十六枚碎星", stars.Remaining == 2 && shards.Length == 16 &&
				shards.All(z => z.Center == target.Center && z.damage == 45 && z.owner == 0));
			Advance(SkyEmbers.Interval);
			target.Center += Vector2.UnitY * 160;
			Hit();
			var nebula = Shots(ProjectileID.WaterBolt).Single();
			check("第三击的星云坠落在这一击的位置", stars.Remaining == 1 && nebula.Center == target.Center && nebula.damage == 720);
			Advance(SkyEmbers.Interval);
			// A sky target is not the ground under it. A shelf 12 tiles lower is well within
			// the normal book's snap range but far outside the 4-tile blast radius.
			Point center = target.Center.ToTileCoordinates();
			bool solid = Main.tileSolidTop[TileID.Platforms];
			int floor = center.Y + 12;
			Main.tileSolidTop[TileID.Platforms] = true;
			for (int x = center.X - 14; x <= center.X + 14; x++)
				Main.tile[x, floor].ResetToType(TileID.Platforms);
			try {
				ProjectileHit(new GlyphBoltProj(), 0);
				var aim = Shots(ProjectileID.WoodenArrowFriendly);
				check("余烬星陨仍在空中目标处炸开，下方平台只吸附手动施法的落点",
					SpellCaster.Ground(target.Center).Y == floor * 16 - 2 && aim.Length == 5 &&
					aim.All(z => Math.Abs(z.ai[1] - target.Center.Y) <= 24) &&
					aim.Any(z => z.ai[0] == target.Center.X && z.ai[1] == target.Center.Y));
			}
			finally {
				Main.tileSolidTop[TileID.Platforms] = solid;
				for (int x = center.X - 14; x <= center.X + 14; x++)
					Main.tile[x, floor].ClearEverything();
			}
			Advance(SkyEmbers.Interval);
			Hit();
			var shower = Shots(ProjectileID.WoodenArrowFriendly);
			check("字形书同样能接上，星陨五颗，每种一次，无额外耗魔", stars.Remaining == 0 && shower.Length == 5 &&
				shower.All(z => z.damage == 144) && Main.projectile.Count(z => z.active) == 23 && p.statMana == 3);
			stars.Kindle(90);
			Advance(SkyEmbers.Life);
			Hit();
			check("十秒后未用余烬熄灭", stars.Remaining == 0 && Shots(ProjectileID.MagicMissile).Length == 1);
			stars.Kindle(90);
			stars.UpdateDead();
			bool reset = stars.Remaining == 0;
			stars.Kindle(90);
			stars.OnEnterWorld();
			check("死亡和重进不会把余烬带到下一场", reset && stars.Remaining == 0);
			target.Center = new Vector2(p.Center.X, Main.topWorld + 25 * 16);
			stars.Kindle(90);
			Hit();
			var high = Shots(ProjectileID.MagicMissile).Single(s => s != sun);
			check("在世界顶端下 25 格追击时，焚日光柱顶端仍在世界内并覆盖目标",
				high.Center.Y - SpellBalance.SunfallHeight / 2f > Main.topWorld &&
				Math.Abs(high.Center.Y - target.Center.Y) < SpellBalance.SunfallHeight / 2f);
		}
		finally {
			foreach (var pair in restore)
				pair.Key.SetValue(null, pair.Value);
			(Main.player, Main.myPlayer, Main.dedServ, Main.gameMenu, Main.netMode, Main.rand, Main.projectile, config.MaxProjectilesPerPlayer) = old;
		}
	}
}
