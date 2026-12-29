using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Alchemy.Fragments;
using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Visitors.Curator;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Utilities;

internal static class CuratorRegression
{
	internal static void Run(Action<string, bool> check)
	{
		var old = (Main.player, Main.npc, Main.projectile, Main.item, Main.myPlayer, Main.dedServ, Main.netMode, Main.rand);
		var restore = new Dictionary<PropertyInfo, object>();
		void Bind(object mod)
		{
			var slot = typeof(ModContent).Assembly.GetType("Terraria.ModLoader.ContentInstance`1")
				.MakeGenericType(mod.GetType()).GetProperty("Instance", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
			restore.Add(slot, slot.GetValue(null));
			slot.SetValue(null, mod);
		}
		void Register<T>(ModType<T> mod, T entity) where T : class
		{
			Bind(mod);
			typeof(ModType<T>).GetProperty("Entity").SetValue(mod, entity);
		}
		try {
			Main.myPlayer = 0;
			Main.dedServ = true;
			Main.netMode = NetmodeID.SinglePlayer;
			Main.rand = new UnifiedRandom(21);
			Main.player = Enumerable.Repeat(new Player(), Main.maxPlayers + 1).ToArray();
			Main.item = Enumerable.Range(0, Main.maxItems + 1).Select(i => new Item { whoAmI = i }).ToArray();
			Main.projectile = Enumerable.Range(0, Main.maxProjectiles + 1).Select(i => new Projectile { whoAmI = i }).ToArray();
			Main.npc = Enumerable.Range(0, Main.maxNPCs + 1).Select(i => new NPC { whoAmI = i }).ToArray();
			Player p = Main.player[0] = new Player { active = true, whoAmI = 0, Center = new Vector2(1584f, 960f) };
			var actor = new MisboundCurator();
			NPC body = Main.npc[5];
			body.whoAmI = 5;
			body.type = NPCID.SkeletronPrime;
			body.netID = body.type;
			typeof(NPC).GetProperty("ModNPC").SetValue(body, actor);
			Register(actor, body);
			actor.SetDefaults();
			body.active = true;
			body.life = body.lifeMax;
			body.Center = p.Center - Vector2.UnitY * 224f;
			body.target = p.whoAmI;
			Register(new CarbonLeaf(), new Item(ItemID.Book));
			Register(new QueenSlimeShard(), new Item(ItemID.Gel));
			Register(new NoteFragment(), new Item(ItemID.PaperAirplaneA));
			Register(new BackleafBookmark(), new Item(ItemID.BookofSkulls));
			var desk = new ResearchDeskTile();
			typeof(ModBlockType).GetProperty("Type").SetValue(desk, (ushort)TileID.Bookcases);
			Bind(desk);
			Bind(new global::ArcaneResonance.ArcaneResonance());
			Register(new RevisionMark(), new Projectile { type = ProjectileID.MagicMissile });
			Register(new InkQuill(), new Projectile { type = ProjectileID.WoodenArrowHostile });
			Register(new CarbonImprint(), new Projectile { type = ProjectileID.WaterBolt });

			Loot(body, actor, check);
			Combat(p, body, actor, check);
			Bookmark(p, check);
		}
		finally {
			new TrueNameNet().OnWorldUnload();
			foreach (var pair in restore)
				pair.Key.SetValue(null, pair.Value);
			(Main.player, Main.npc, Main.projectile, Main.item, Main.myPlayer, Main.dedServ, Main.netMode, Main.rand) = old;
		}
	}

	private static void Loot(NPC body, MisboundCurator actor, Action<string, bool> check)
	{
		var loot = new NPCLoot(body.type, new ItemDropDatabase());
		actor.ModifyNPCLoot(loot);
		var rule = (DropPerPlayerOnThePlayer)loot.Get(false).Single();
		var info = new DropAttemptInfo { npc = body, player = Main.LocalPlayer, rng = Main.rand };
		body.playerInteraction[0] = true;
		rule.TryDroppingItem(info);
		check("馆长单人掉落保留原本的 5 金币", body.value == Item.buyPrice(gold: 5));
		check("馆长掉落规则为参战者各得一张复写纸，单人真实落物一张", rule.itemId == ItemID.Book &&
			rule.chanceDenominator == 1 && rule.amountDroppedMinimum == 1 && rule.amountDroppedMaximum == 1 &&
			Main.item.Count(i => i.active && i.type == ItemID.Book && i.stack == 1) == 1);

		// Exercise the rule attached to a vanilla boss as well as a bag that has already consumed its coins.
		var queen = new NPC { active = true, type = NPCID.QueenSlimeBoss, value = 123456f, Center = body.Center };
		queen.playerInteraction[0] = true;
		var vanilla = new NPCLoot(queen.type, new ItemDropDatabase());
		new BossShardLoot().ModifyNPCLoot(queen, vanilla);
		var shard = vanilla.Get(false).Single();
		var attempt = new DropAttemptInfo { npc = queen, player = Main.LocalPlayer, rng = Main.rand };
		shard.TryDroppingItem(attempt);
		check("原版首领出残片仍掉原本的钱币", queen.value == 123456f && Main.item.Any(i => i.active && i.type == ItemID.Gel));
		queen.value = 0f;
		shard.TryDroppingItem(attempt);
		check("宝袋已收走钱币时，残片不会再给一份钱", queen.value == 0f);

		var clients = (RemoteClient[])Netplay.Clients.Clone();
		var buffers = (MessageBuffer[])NetMessage.buffer.Clone();
		var old = (Main.netMode, Main.player[1], Main.player[2]);
		try {
			Main.netMode = NetmodeID.Server;
			Array.Fill(Netplay.Clients, new RemoteClient());
			Array.Fill(NetMessage.buffer, new MessageBuffer());
			Main.player[1] = new Player { active = true, whoAmI = 1, Center = Main.player[0].Center + Vector2.UnitX * 240f };
			Main.player[2] = new Player { active = true, whoAmI = 2, Center = Main.player[0].Center - Vector2.UnitX * 240f };
			body.playerInteraction[1] = true;
			foreach (var item in Main.item)
				item.active = false;
			body.value = 12345;
			rule.TryDroppingItem(info);
			check("专服掉复写纸不吞原有的钱币", body.value == 12345);
			var drops = Main.item.Where(i => i.active && i.type == ItemID.Book && i.stack == 1).ToArray();
			check("专服两名参战者各自脚下实掉一张复写纸，旁观者没有", drops.Length == 2 &&
				drops.Any(i => i.WithinRange(Main.player[0].Center, 45f)) && drops.Any(i => i.WithinRange(Main.player[1].Center, 45f)));
		}
		finally {
			clients.CopyTo(Netplay.Clients, 0);
			buffers.CopyTo(NetMessage.buffer, 0);
			(Main.netMode, Main.player[1], Main.player[2]) = old;
		}

		var recipes = FirstStepsRegression.CuratorRecipes();
		var book = recipes.Single(r => r.createItem.type == ItemID.BookofSkulls);
		check("一次胜利的复写纸搭配三份丝绸和一根锁链，在工作台制成书签", book.requiredTile.Single() == TileID.WorkBenches &&
			book.requiredItem.Select(i => (i.type, i.stack)).ToHashSet().SetEquals(new (int, int)[] { (ItemID.Book, 1), (ItemID.Silk, 3), (ItemID.Chain, 1) }));
		var copies = recipes.Single(r => r.createItem.type == ItemID.PaperAirplaneA);
		check("研究书斋一张复写纸抄出三张残页，商店残页无法经微光逆向分解出复写纸", copies.requiredTile.Single() == TileID.Bookcases &&
			copies.requiredItem.Single() is { type: ItemID.Book, stack: 1 } && copies.createItem.stack == 3 && copies.DecraftDisabled);
	}

	private static void Attach(ModProjectile mod, Projectile shot)
	{
		typeof(ModType<Projectile>).GetProperty("Entity").SetValue(mod, shot);
		typeof(Projectile).GetProperty("ModProjectile").SetValue(shot, mod);
	}

	private static void Combat(Player p, NPC npc, MisboundCurator boss, Action<string, bool> check)
	{
		Vector2 start = p.Center;
		void Tick()
		{
			boss.AI();
			npc.position += npc.velocity;
			boss.FindFrame(184);
		}
		int cooldown = 0;
		check("错页馆长入场时无碰撞伤害", npc.boss && npc.lifeMax == 24000 && npc.defense == 24 && !boss.CanHitPlayer(p, ref cooldown));
		for (int i = 0; i < MisboundCurator.Intro; i++) Tick();
		check("入场完成开始抄录，翻页动画进入第一组", boss.Action == MisboundCurator.Act.Write && !boss.Torn && npc.frame.Y < 8 * 184);
		foreach (bool torn in new[] { false, true }) {
			string phase = torn ? "（后半）" : "（前半）";
			var points = new[] { start, start + new Vector2(176f, -128f), start + new Vector2(610f, -80f) };
			var shots = new List<(int tick, Projectile shot)>();
			int end = MisboundCurator.Stamp(0, torn) + 7;
			for (int tick = 0; tick < end; tick++) {
				for (int page = 0; page < 3; page++)
					if (tick == MisboundCurator.Sample(page, torn))
						p.Center = points[page];
				if (tick == 56 && !torn)
					npc.life = npc.lifeMax / 2;
				Tick();
				foreach (Projectile shot in Main.projectile.Where(q => q.active && q.type == ProjectileID.MagicMissile && shots.All(v => v.shot != q)))
					shots.Add((tick, shot));
			}
			check("三次实装落点与玩家走位一致，半血切换不会重排本轮" + phase, shots.Count == 3 &&
				shots.Select((entry, i) => entry.shot.Center == points[i] && entry.shot.ai[1] == i + 1 && entry.shot.ai[2] == npc.whoAmI).All(ok => ok));
			check("第三处先落，最短预警超过 0.8 秒" + phase, shots.Count == 3 &&
				shots.Select((e, i) => e.tick + e.shot.ai[0] == MisboundCurator.Stamp(i, torn) && e.shot.ai[0] >= 48).All(ok => ok)
				&& shots[0].tick + shots[0].shot.ai[0] > shots[1].tick + shots[1].shot.ai[0]
				&& shots[1].tick + shots[1].shot.ai[0] > shots[2].tick + shots[2].shot.ai[0]);
			var mark = new RevisionMark();
			var last = shots.Last().shot;
			Vector2 here = last.Center;
			Attach(mark, last);
			mark.SetDefaults();
			last.friendly = false; // The surrogate missile is friendly by default.
			last.Center = here;
			var inLink = Utils.CenteredRectangle(here + (points[1] - here).SafeNormalize(Vector2.Zero) * 142f, new Vector2(4,4));
			check("墨印不移动，二阶段只沿来路划出 16 格墨线" + phase,
				!mark.ShouldUpdatePosition() && mark.CanDamage() == false && mark.Colliding(default, inLink) == torn &&
				mark.Colliding(default, Utils.CenteredRectangle(points[1], new Vector2(10,10))) == false &&
				Math.Abs(last.velocity.Length() - (torn ? RevisionMark.LineLimit : 0)) < 0.1f);
			last.ai[0] = 1;
			mark.AI();
			bool damaging = mark.CanDamage() == null;
			bool mirrorCaughtMark = MirrorInterception.IsShot(last);
			for (int i = 0; i < PageMark.StrikeTicks; i++) mark.AI();
			check("落印时才判伤，余辉不伤人" + phase, damaging && mark.CanDamage() == false);
			var hit = new NPC.HitModifiers();
			boss.ModifyIncomingHit(ref hit);
			check("书脊打开可以贴身攻击，伤害提高三成" + phase, boss.Action == MisboundCurator.Act.Open && !boss.CanHitPlayer(p, ref cooldown) &&
				hit.ToHitInfo(100, false, 0).Damage == 130 && npc.frame.Y >= 12*184);
			foreach (var q in Main.projectile) q.active = false;
			for (int i = 0; i < MisboundCurator.Reading; i++) Tick();
			for (int i = 0; i < MisboundCurator.Volley * (torn ? 3 : 2); i++) Tick();
			check("两阶段各有两轮五枚或三轮七枚笔尖，随后重新抄录" + phase,
				Main.projectile.Count(q => q.active && q.type == ProjectileID.WoodenArrowHostile) == (torn ? 21 : 10) &&
				boss.Action == MisboundCurator.Act.Write && boss.Torn);
			var tip = Main.projectile.First(q => q.active && q.type == ProjectileID.WoodenArrowHostile);
			var quill = new InkQuill();
			Attach(quill, tip);
			quill.SetDefaults();
			Vector2 direction = tip.velocity.SafeNormalize(Vector2.Zero);
			Vector2 owner = tip.Center + direction * 80f;
			check("笔尖飞过正面镜幕可以拦截，背对笔尖或脚下墨印需要另想办法" + phase,
				MirrorInterception.IsShot(tip) && MirrorInterception.Crosses(tip, owner, (-direction).ToRotation(), out _) &&
				!MirrorInterception.Crosses(tip, owner, direction.ToRotation(), out _) && !mirrorCaughtMark);
			foreach (var q in Main.projectile) q.active = false;
		}

		Main.netMode = NetmodeID.MultiplayerClient;
		for (int k = 0; k < 360; k++) Tick();
		check("远端客户端不重复产出笔尖和墨印", Main.projectile.All(q => !q.active));
		Main.netMode = NetmodeID.SinglePlayer;
		p.dead = true;
		Tick();
		check("无人存活时停笔，已发出的墨印不再有伤害", boss.Action == MisboundCurator.Act.Leave && !InkQuill.HasWriter(npc.whoAmI));
		for (int k = 0; k < 70; k++) Tick();
		check("馆长退场完成", !npc.active);
		p.dead = false;
	}

	private static void Bookmark(Player p, Action<string, bool> check)
	{
		var marks = new BackleafPlayer();
		typeof(ModType<Player>).GetProperty("Entity").SetValue(marks, p);
		marks.Equipped = true;
		var enemy = new NPC { active = true, lifeMax = 5000, type = NPCID.WyvernHead };
		void Wait(int n)
		{
			for (int i = 0; i < n; i++) marks.PostUpdateEquips();
		}
		Vector2 seed = new(768f, 1200f);
		enemy.Center = seed;
		marks.OnHitNPCWithItem(new Item(), enemy, default, 200);
		marks.OnHitNPCWithItem(new Item(), enemy, default, 300);
		Wait(14);
		marks.OnHitNPCWithItem(new Item(), enemy, default, 400);
		check("一组齐射和 0.25 秒内的密集连击只记一处", marks.Count == 1 && marks.Positions[0].Damage == 90);
		Wait(1);
		enemy.Center = seed + Vector2.UnitX * 100f;
		marks.OnHitNPCWithProj(new Projectile { owner = p.whoAmI }, enemy, default, 10);
		check("弹幕与武器共用记录，低伤害也有落印收益", marks.Count == 2 && marks.Positions[1].Damage == 24);
		Wait(15);
		enemy.Center = seed + Vector2.UnitY * -200f;
		marks.OnHitNPCWithItem(new Item(), enemy, default, 100);
		var echoes = Main.projectile.Where(q => q.active && q.type == ProjectileID.WaterBolt).OrderBy(q => q.ai[0]).ToArray();
		check("同一目标连打三次，复写三处原位置，按 3、2、1 各算自己的威力", marks.Count == 0 &&
			echoes.Length == 3 && echoes[0].Center == enemy.Center && echoes[1].Center == seed + Vector2.UnitX * 100f && echoes[2].Center == seed &&
			echoes.Select(q => q.damage).SequenceEqual(new[] { 45, 24, 90 }) &&
			echoes.Select(q => q.ai[0]).SequenceEqual(new[] { 8f, 16f, 24f }));
		Wait(15);
		var echo = new CarbonImprint();
		Attach(echo, echoes[0]);
		echo.SetDefaults();
		echoes[0].Center = enemy.Center;
		marks.OnHitNPCWithProj(echoes[0], enemy, default, 98);
		marks.OnHitNPCWithProj(new Projectile { owner = 1 }, enemy, default, 150);
		check("复写印和别人的投射不再写入记录", marks.Count == 0);
		check("复写印打得到半空目标，范围 4 格，每枚只打一次", echo.Colliding(default, enemy.Hitbox) == true &&
			echo.Colliding(default, Utils.CenteredRectangle(enemy.Center + Vector2.UnitX * 70f, new Vector2(2))) == false &&
			echoes[0].usesLocalNPCImmunity && echoes[0].localNPCHitCooldown == -1);
		marks.OnHitNPCWithItem(new Item(), enemy, default, 40);
		marks.ResetEffects();
		marks.PostUpdateEquips();
		check("卸下书签时清空未落下的位置", marks.Count == 0);
	}
}

internal static partial class FirstStepsRegression
{
	internal static Recipe[] CuratorRecipes() =>
		StarterRecipes(ModContent.GetInstance<CarbonLeaf>(), ModContent.GetInstance<BackleafBookmark>());
}
