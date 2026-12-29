using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Glyphs;
using ArcaneResonance.Content.Mana;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Visitors;
using ArcaneResonance.Content.Visitors.Ray;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.Utilities;

internal static class StarwellRegression
{
	private const BindingFlags Static = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
	private const int Drop = ProjectileID.WoodenArrowFriendly, Needle = ProjectileID.WoodenArrowHostile, Pulse = ProjectileID.Bullet;
	private const int RaySlot = 14;

	internal static void Run(Action<string, bool> check)
	{
		var old = (Main.player, Main.npc, Main.projectile, Main.item, Main.dust, Main.rand, Main.myPlayer, Main.dedServ, Main.netMode, Main.gameMenu);
		var previous = new Dictionary<PropertyInfo, object>();
		void Register(object mod)
		{
			var slot = typeof(ModContent).Assembly.GetType("Terraria.ModLoader.ContentInstance`1")
				.MakeGenericType(mod.GetType()).GetProperty("Instance", Static);
			previous[slot] = slot.GetValue(null);
			slot.SetValue(null, mod);
		}
		void Shot(ModProjectile mod, int id)
		{
			typeof(ModType<Projectile>).GetProperty("Entity").SetValue(mod, new Projectile { type = id });
			Register(mod);
		}
		try {
			Main.myPlayer = 0;
			Main.dedServ = true;
			Main.gameMenu = false;
			Main.netMode = NetmodeID.SinglePlayer;
			Main.rand = new UnifiedRandom(230);
			Main.player = Enumerable.Repeat(new Player(), Main.maxPlayers + 1).ToArray();
			Main.npc = Enumerable.Range(0, Main.maxNPCs + 1).Select(i => new NPC { whoAmI = i }).ToArray();
			Main.projectile = Enumerable.Range(0, Main.maxProjectiles + 1).Select(i => new Projectile { whoAmI = i }).ToArray();
			Main.item = Enumerable.Range(0, Main.maxItems + 1).Select(i => new Item { whoAmI = i }).ToArray();
			Main.dust = Enumerable.Range(0, Main.maxDust + 1).Select(_ => new Dust()).ToArray();
			Shot(new StarwellDew(), Drop);
			Shot(new StarwellNeedle(), Needle);
			Shot(new TidePulse(), Pulse);
			Player me = Main.player[0] = new Player { whoAmI = 0, active = true, Center = new Vector2(1024, 1024), statManaMax2 = 120, statMana = 100 };
			var keeper = new TideKeeper();
			ModPlayer[] players = { keeper, new GlyphPlayer() };
			for (ushort i = 0; i < players.Length; i++) {
				typeof(ModType<Player>).GetProperty("Entity").SetValue(players[i], me);
				typeof(ModPlayer).GetProperty("Index").SetValue(players[i], i);
				Register(players[i]);
			}
			typeof(Player).GetField("modPlayers", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).SetValue(me, players);

			var ray = CreateRay();
			var bladder = new TideBladder();
			typeof(ModType<Item>).GetProperty("Entity").SetValue(bladder, new Item(ItemID.SharkFin));
			Register(bladder);
			Reward(ray, bladder, check);
			Encounter(ray, check);
			Bottle(keeper, check);
			Leave(ray, check);
		}
		finally {
			new TrueNameNet().OnWorldUnload();
			foreach (var pair in previous)
				pair.Key.SetValue(null, pair.Value);
			(Main.player, Main.npc, Main.projectile, Main.item, Main.dust, Main.rand, Main.myPlayer, Main.dedServ, Main.netMode, Main.gameMenu) = old;
		}
	}

	private static StarwellRay CreateRay()
	{
		var ray = new StarwellRay();
		var npc = Main.npc[RaySlot];
		npc.active = true;
		npc.type = NPCID.Harpy;
		npc.target = Main.myPlayer;
		typeof(ModType<NPC>).GetProperty("Entity").SetValue(ray, npc);
		typeof(NPC).GetProperty("ModNPC").SetValue(npc, ray);
		ray.SetDefaults();
		npc.life = npc.lifeMax;
		npc.Center = Main.LocalPlayer.Center - Vector2.UnitY * 218f;
		return ray;
	}

	private static void Reward(StarwellRay ray, TideBladder bladder, Action<string, bool> check)
	{
		var loot = new NPCLoot(ray.NPC.type, new ItemDropDatabase());
		ray.ModifyNPCLoot(loot);
		var rule = (DropPerPlayerOnThePlayer)loot.Get(false).Single();
		rule.TryDroppingItem(new DropAttemptInfo { npc = ray.NPC, player = Main.LocalPlayer, rng = Main.rand });
		check("汲星鳐的额外材料不吞掉金币", ray.NPC.value == Item.buyPrice(gold: 3));
		check("汲星鳐每位参战者稳定掉落一个潮囊，实际结算有一件", rule is {
			itemId: ItemID.SharkFin, chanceDenominator: 1, amountDroppedMinimum: 1, amountDroppedMaximum: 1, condition: null } &&
			Main.item.Count(i => i.active && i.type == bladder.Type && i.stack == 1) == 1);

		var table = (Dictionary<int, AspectList>)typeof(AspectSystem).GetField("itemAspects", Static).GetValue(null);
		var before = AspectSystem.GetItemAspects(bladder.Type);
		try {
			bladder.SetStaticDefaults();
			var pot = new MithrilCrucibleTE();
			pot.TryFill();
			pot.AddIngredient(AspectSystem.GetItemAspects(bladder.Type));
			check("多余潮囊在秘银坩埚一件就能融出雾", pot.FindFusable()?.recipe.Product == "Mist" && pot.Total == 4);
		}
		finally {
			if (before == null)
				table.Remove(bladder.Type);
			else
				table[bladder.Type] = before;
		}
	}

	private static Projectile[] Shots(int type) => Main.projectile.Where(p => p.active && p.type == type).ToArray();

	private static void Attach(ModProjectile mod, Projectile shot)
	{
		Vector2 at = shot.Center;
		typeof(ModType<Projectile>).GetProperty("Entity").SetValue(mod, shot);
		typeof(Projectile).GetProperty("ModProjectile").SetValue(shot, mod);
		mod.SetDefaults();
		shot.Center = at;
	}

	private static void Advance(StarwellRay ray, int ticks)
	{
		for (int i = 0; i < ticks; i++) {
			ray.AI();
			ray.NPC.position += ray.NPC.velocity;
			foreach (Projectile drop in Shots(Drop)) {
				if (drop.ModProjectile == null)
					Attach(new StarwellDew(), drop);
				drop.ModProjectile.AI();
			}
		}
	}

	private static void Encounter(StarwellRay ray, Action<string, bool> check)
	{
		Player me = Main.LocalPlayer;
		Vector2 start = me.Center;
		var npc = ray.NPC;
		check("汲星鳐有 5600 生命，受普通攻击", npc.boss && npc.lifeMax == 5600 && !npc.dontTakeDamage);
		Advance(ray, 66);
		check("起手洒出 6 枚可以接的青露", ray.State == StarwellRay.Move.Spill && Shots(Drop).Length == 6 &&
			Shots(Drop).All(p => !p.hostile && !p.friendly && p.damage == 0));
		Advance(ray, 69);
		var drops = Shots(Drop);
		var pick = drops[0];
		Vector2 point = pick.Center;
		check("外抛后停留，沿同一弧线倒流", point == new Vector2(pick.ai[1], pick.ai[2]) &&
			Vector2.Distance(StarwellDew.Flight(ray.Mouth, point, 40), StarwellDew.Flight(ray.Mouth, point, StarwellRay.DrinkAt - 40)) < 0.01f);
		Main.player[1] = new Player { whoAmI = 1, active = true, Center = point + new Vector2(7, 0) };
		me.Center = point;
		check("两人同时碰到同一枚露珠时只选离珠心近的人", StarwellDew.Collector(point) == me);
		Main.player[1].active = false;
		Main.netMode = NetmodeID.MultiplayerClient;
		pick.ModProjectile.AI();
		check("客户端不能抢先判定露珠归属", pick.active && me.statMana == 100 && Shots(Pulse).Length == 0);
		Main.netMode = NetmodeID.SinglePlayer;
		Advance(ray, 1);
		check("截获恢复 8 点魔力并回击，普通装备也算参战", me.statMana == 108 && npc.playerInteraction[0] &&
			!pick.active && Shots(Pulse) is [{ damage: StarwellRay.CounterPower, owner: 0 }] && Shots(Pulse)[0].ai[0] == RaySlot);
		var bolt = Shots(Pulse).Single();
		Attach(new TidePulse(), bolt);
		bolt.ModProjectile.AI();
		check("返射弹追向本体，不会被路上另一只怪物截走", Vector2.Dot(bolt.velocity, npc.Center - bolt.Center) > 0 &&
			bolt.ModProjectile is IVisitorEcho && bolt.ModProjectile.CanHitNPC(Main.npc[1]) == false);
		me.Center = start;
		Advance(ray, StarwellRay.DrinkAt + 5 - ray.Age);
		check("剩下 5 枚被吸回，扇形弹幕从 3 道变成 8 道", ray.Swallowed == 5 && ray.State == StarwellRay.Move.Aim && ray.FanCount == 8);
		var predicted = Enumerable.Range(0, ray.FanCount).Select(ray.FanDirection).ToArray();
		var mirror = new StarwellRay();
		var peer = new NPC { Center = npc.Center };
		typeof(ModType<NPC>).GetProperty("Entity").SetValue(mirror, peer);
		npc.ai.CopyTo(peer.ai, 0);
		using var stream = new MemoryStream();
		ray.SendExtraAI(new BinaryWriter(stream));
		stream.Position = 0;
		mirror.ReceiveExtraAI(new BinaryReader(stream));
		check("后来加入的队友也能看到同一组预警方向", predicted.SequenceEqual(Enumerable.Range(0, mirror.FanCount).Select(mirror.FanDirection)));
		me.Center += Vector2.UnitX * 100;
		Advance(ray, StarwellRay.WarnTicks - 1);
		check("预警期间没有判伤，移动也不会改变瞄准", Shots(Needle).Length == 0 && predicted.SequenceEqual(Enumerable.Range(0, ray.FanCount).Select(ray.FanDirection)));
		Advance(ray, 1);
		check("42 刻后按预告方向发射，弹道不是临时追踪", Shots(Needle).Length == predicted.Length &&
			Shots(Needle).All(p => predicted.Any(d => Vector2.Distance(d * 7f, p.velocity) < 0.01f)));
		Advance(ray, 52 + StarwellRay.WarnTicks);
		check("一次俯冲后压低停留，给近战追击窗口", ray.State == StarwellRay.Move.Dive && npc.velocity.Length() > 15f);
		Advance(ray, 39 + 98);
		check("压低到玩家上方 5 格左右", ray.State == StarwellRay.Move.Rest && Math.Abs(npc.Center.Y - me.Center.Y + 78) < 3f);
		npc.life = npc.lifeMax / 2;
		Advance(ray, 2 + 66);
		check("半血后下一次洒出 8 滴", ray.Deep && Shots(Drop).Length == 8);
		Advance(ray, 71);
		foreach (var p in Shots(Drop)) {
			me.Center = p.Center;
			p.ModProjectile.AI();
		}
		me.Center = start;
		Advance(ray, StarwellRay.DrinkAt + 5 - ray.Age);
		check("接完只剩 3 道，魔力封顶也能发出反击", me.statMana == 120 && ray.FanCount == 3 && Shots(Pulse).Length == 9);
		Advance(ray, StarwellRay.WarnTicks + 52 + 30 + 33 + 52 + 30);
		check("二阶段第二次俯冲前也有独立预警", ray.State == StarwellRay.Move.Dive && npc.velocity.Length() > 18f);
	}

	private static void Bottle(TideKeeper keeper, Action<string, bool> check)
	{
		var pools = (List<ManaPoolTE>)ManaPoolSystem.Pools;
		var saved = pools.ToList();
		var p = Main.LocalPlayer;
		var pool = new ManaPoolTE { ID = 99021, Position = new Point16(75, 58), Stored = 27 };
		try {
			TileEntity.ByID.Add(pool.ID, pool);
			pools.Clear();
			pools.Add(pool);
			p.Center = pool.Center;
			var flask = new TideFlask();
			flask.UpdateAccessory(p, false);
			void Tick(int count) { for (int i = 0; i < count; i++) keeper.PostUpdate(); }
			p.controlDown = false;
			Tick(90);
			check("仅仅路过不动池中魔力", keeper.Drops == 0 && pool.Available == 27);
			p.controlDown = true;
			Tick(29);
			check("按住下未满半秒不结算", keeper.Drops == 0 && pool.Available == 27);
			Tick(1);
			check("按住下半秒恰好扣 4 点，瓶中增加 4 滴", keeper.Drops == 4 && pool.Available == 23);
			Tick(7 * 30);
			check("满 24 滴后停止扣池，换世界保存数量", keeper.Drops == 24 && pool.Available == 3);
			var tag = new TagCompound();
			keeper.SaveData(tag);
			var restored = new TideKeeper();
			restored.LoadData(tag);
			restored.OnEnterWorld();
			check("重进保留露珠，旧角色默认为空瓶", restored.Drops == 24 && !restored.Worn && new TideKeeper().Drops == 0);
			p.controlDown = false;
			var foe = Main.npc[RaySlot];
			int before = Shots(Pulse).Length;
			keeper.OnHitNPCWithItem(new Item(), foe, default, 10);
			keeper.OnHitNPCWithItem(new Item(), foe, default, 10);
			check("近战同刻连中只耗 1 滴", Shots(Pulse).Length == before + 1 && keeper.Drops == 23);
			Tick(45);
			var shot = Shots(Pulse).Last();
			Attach(new TidePulse(), shot);
			keeper.OnHitNPCWithProj(shot, foe, default, 30);
			check("追踪水弹和截获反击都不再触发饰品", keeper.Drops == 23);
			keeper.OnHitNPCWithProj(new Projectile(), foe, default, 40);
			check("任意职业的普通弹幕也能触发水弹", Shots(Pulse).Length == before + 2 && keeper.Drops == 22);
			Tick(45);
			p.controlDown = true;
			keeper.ResetEffects();
			keeper.OnHitNPCWithItem(new Item(), foe, default, 32);
			check("摘下瓶不会继续扣露珠或池水", keeper.Drops == 22 && keeper.Draw(4, 60) == 0 && pool.Available == 3);
			flask.UpdateAccessory(p, false);
			p.Center += new Vector2(100, 0);
			check("离开 6 格范围，服务器不从池里抽取", keeper.Draw(4, 60) == 0 && pool.Available == 3);
			p.Center = pool.Center;
			pool.Stored = 1;
			p.controlDown = true;
			Tick(30);
			check("池子最后 1 点也能装下，不会透支", keeper.Drops == 23 && pool.Available == 0);
			Main.netMode = NetmodeID.Server;
			pool.Stored = 10;
			p.controlDown = false;
			check("松开后迟到的请求不扣池水", keeper.Draw(4, 119) == 0 && pool.Available == 10);
			p.controlDown = true;
			check("服务器单次至多取 4 点，同半秒重发不重复扣池水", keeper.Draw(255, 120) == 4 &&
				keeper.Draw(4, 121) == 0 && pool.Available == 6);
			check("只缺 1 滴就只取 1 点", keeper.Draw(1, 150) == 1 && pool.Available == 5);
		}
		finally {
			Main.netMode = NetmodeID.SinglePlayer;
			TileEntity.ByID.Remove(pool.ID);
			pools.Clear();
			pools.AddRange(saved);
		}
	}

	private static void Leave(StarwellRay ray, Action<string, bool> check)
	{
		foreach (var p in Shots(Needle))
			Attach(new StarwellNeedle(), p);
		int slot = 1;
		foreach (var p in Main.projectile.Where(p => !p.active).Take(1)) {
			p.active = true;
			p.ai[0] = slot;
			Attach(new StarwellNeedle(), p);
		}
		Main.LocalPlayer.dead = true;
		Advance(ray, 1);
		check("撤退清理本场飞刺，保留别的首领射出的飞刺", ray.State == StarwellRay.Move.Leave &&
			Main.projectile.Count(p => p.active && p.ModProjectile is StarwellNeedle) == 1);
		Advance(ray, 60);
		check("全员战死 1 秒后退场，不追远处的路人", !ray.NPC.active);
	}
}
