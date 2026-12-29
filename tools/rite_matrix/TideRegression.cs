using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Configs;
using ArcaneResonance.Common.World;
using ArcaneResonance.Content.Codex;
using ArcaneResonance.Content.Glyphs;
using ArcaneResonance.Content.World.DiscordTide;
using ArcaneResonance.Content.World.Tuning;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Utilities;
using Wave = ArcaneResonance.Content.World.DiscordTide.DiscordTideSystem;

internal static partial class FirstStepsRegression
{
	private static void Tide(Player p, Action<string, bool> check)
	{
		// Give NPC.NewNPC vanilla type slots in the standalone world and drive the mod's actual death callbacks.
		const int riftType = NPCID.BlueSlime, bossType = NPCID.DemonEye;
		const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
		var oldNpcTypes = new Dictionary<PropertyInfo, object>();
		void Register(ModNPC npc, int type)
		{
			var instance = typeof(ModContent).Assembly.GetType("Terraria.ModLoader.ContentInstance`1")
				.MakeGenericType(npc.GetType()).GetProperty("Instance", flags);
			typeof(ModType<NPC>).GetProperty("Entity").SetValue(npc, new NPC { type = type });
			oldNpcTypes.Add(instance, instance.GetValue(null));
			instance.SetValue(null, npc);
		}
		var cfg = ArcaneServerConfig.Instance;
		var old = (Main.player, Main.npc, Main.rand, Main.netMode, Main.dedServ, Main.gameMenu, Main.hardMode, Main.invasionType,
			p.Center, p.dead, p.selectedItem, p.inventory[0], Main.mouseItem, cfg.DiscordTide, cfg.Dissonance, AuraSystem.Grid);
		var wave = new Wave();
		var home = new Point(126, 112);
		var nodes = AuraNodes.Nodes.ToArray();
		var tower = new TuningTowerTE { Position = new Point16(home.X - 1, home.Y - 2), ID = 711 };
		var other = new TuningTowerTE { Position = new Point16(home.X + 7, home.Y - 2), ID = 712 };
		void Add(TuningTowerTE t)
		{
			TileEntity.ByPosition[t.Position] = TileEntity.ByID[t.ID] = t;
			TuningNetwork.Rebuild();
		}
		void Remove(TuningTowerTE t)
		{
			TileEntity.ByPosition.Remove(t.Position);
			TileEntity.ByID.Remove(t.ID);
		}
		void Advance(int ticks)
		{
			for (int k = 0; k < ticks; k++)
				wave.PostUpdateWorld();
		}
		bool Call() => TuningNet.ClientTowerInteract(tower, p);
		Player Friend(int slot, int distance)
		{
			int id = (p.whoAmI + slot) % Main.maxPlayers;
			return Main.player[id] = new Player { active = true, whoAmI = id, Center = home.ToWorldCoordinates() + Vector2.UnitY * (distance * 16f) };
		}
		NPC[] Alive(int type) => Main.npc.Where(n => n.active && n.type == type).ToArray();
		void Kill(NPC n)
		{
			n.ModNPC.OnKill();
			n.active = false;
		}
		void Attach(NPC npc, ModNPC behavior)
		{
			typeof(ModType<NPC>).GetProperty("Entity").SetValue(behavior, npc);
			typeof(NPC).GetProperty("ModNPC").SetValue(npc, behavior);
		}
		int PurifyDamage(ModNPC behavior)
		{
			var npc = new NPC { active = true };
			if (behavior != null)
				Attach(npc, behavior);
			var shot = new GlyphBoltProj();
			var projectile = new Projectile { owner = p.whoAmI };
			typeof(ModType<Projectile>).GetProperty("Entity").SetValue(shot, projectile);
			projectile.ai[0] = new SpellChain(GlyphId.Bolt, GlyphId.Purify).Packed;
			var hit = new NPC.HitModifiers();
			shot.ModifyHitNPC(npc, ref hit);
			return hit.ToHitInfo(100, false, 0).Damage;
		}
		try {
			Register(new DiscordRift(), riftType);
			Register(new OffKeyOne(), bossType);
			Main.netMode = NetmodeID.SinglePlayer;
			Main.dedServ = true;
			Main.gameMenu = false;
			Main.hardMode = cfg.DiscordTide = cfg.Dissonance = true;
			Main.invasionType = 0;
			Main.rand = new UnifiedRandom(903);
			Main.player = Enumerable.Repeat(new Player(), Main.maxPlayers + 1).ToArray();
			Main.player[p.whoAmI] = p;
			Main.npc = Enumerable.Range(0, Main.maxNPCs + 1).Select(i => new NPC { whoAmI = i }).ToArray();
			typeof(AuraSystem).GetProperty("Grid").SetValue(null, AuraGrid.ForWorldSize(Main.maxTilesX, Main.maxTilesY));
			AuraNodes.Nodes.Clear();
			AuraNodes.Nodes.Add(new AuraNode { X = (short)(home.X + 4), Y = (short)home.Y });
			wave.ClearWorld();
			p.Center = home.ToWorldCoordinates();
			p.selectedItem = 0;
			p.inventory[0] = new Item(ItemID.SoulofNight, 10);
			Add(tower);
			check("孤塔引不来不谐潮，手里的暗影之魂不动", Call() && TuningNet.TideBlock(tower) == "NeedBeam" && p.HeldItem.stack == 10 && !Wave.Active);
			Add(other);
			check("同一节点旁的两座调律塔确实连起来了", TuningNetwork.BeamCountOf(tower) == 1 && TuningNet.TideBlock(tower) == null);
			var page = CodexRegistry.ForItem(ItemID.SoulofNight);
			check("首次引潮前就能从暗影之魂查到调律塔、晶种和书芯", page?.Id == "world.discord_tide" && page.Unlock(p)
				&& new[] { "world.tuning_tower", "alchemy.crystal", "glyph.core", "arcana.pillar", "alchemy.starcore" }.All(page.Related.Contains)
				&& CodexRegistry.Get("world.tuning_tower").Unlock(p));
			Main.hardMode = false;
			bool held = Call() && TuningNet.TideBlock(tower) == "Hardmode";
			Main.hardMode = true;
			cfg.DiscordTide = false;
			held &= Call() && TuningNet.TideBlock(tower) == "Disabled";
			cfg.DiscordTide = true;
			cfg.Dissonance = false;
			held &= Call() && TuningNet.TideBlock(tower) == "Disabled";
			cfg.Dissonance = true;
			Main.invasionType = InvasionID.GoblinArmy;
			held &= Call() && TuningNet.TideBlock(tower) == "Busy";
			Main.invasionType = 0;
			Main.npc[0].active = true;
			Main.npc[0].type = NPCID.EaterofWorldsHead;
			held &= Call() && TuningNet.TideBlock(tower) == "Busy";
			Main.npc[0].active = false;
			check("肉前、服务器关不谐或不谐潮、入侵和分节首领战都不消耗暗影之魂", held && p.HeldItem.stack == 10 && !Wave.Active);
			// A stale client can click just as the far tower comes down. Only the original ticket can pay back.
			WithDrops(() => {
				Remove(other);
				Call();
				check("光线刚断，服务器复查退回一份暗影之魂，不启动冷却", p.HeldItem.stack == 9 && Drops(ItemID.SoulofNight) == 1
					&& Wave.CooldownLeft == 0 && !Wave.EverStarted);
				Add(other);
			});
			// A flooded cavern shouldn't charge a soul, mark the event seen or keep a stale arena.
			var water = new Dictionary<Point, byte>();
			try {
				for (int x = home.X - 49; x <= home.X + 49; x++)
					for (int y = home.Y - 22; y <= home.Y + 18; y++) {
						Tile tile = Main.tile[x, y];
						water[new Point(x, y)] = tile.LiquidAmount;
						tile.LiquidAmount = 255;
					}
				WithDrops(() => check("塔边没有开口时退还暗影之魂，不记为见过不谐潮", Call() && !Wave.Active && !Wave.EverStarted &&
					Wave.Tower == null && Wave.CooldownLeft == 0 && Drops(ItemID.SoulofNight) == 1));
			}
			finally {
				foreach (var pair in water)
					Main.tile[pair.Key.X, pair.Key.Y].LiquidAmount = pair.Value;
			}
			check("净化对裂隙、四种潮怪和走调者都多打四分之一，普通目标照旧", PurifyDamage(null) == 100 &&
				new ModNPC[] { new DiscordRift(), new DiscordBat(), new DiscordGhost(), new DiscordGolem(), new DiscordShard(), new OffKeyOne() }
				.All(n => PurifyDamage(n) == 125));

			Player miner = Friend(1, Wave.ArenaTiles + 30);
			for (int count = 3; count <= 5; count++) {
				if (count > 3)
					Friend(count - 2, count * 2);
				int before = p.HeldItem.stack;
				bool natural = Wave.TryStart(false, out _);
				bool challenge = Call();
				check($"计划 {count} 道裂隙，矿工不算参战，主动开战跳过污染和冷却，连点只扣一颗", !natural && challenge &&
					Wave.Tower == home && Wave.RiftsWanted == count && Wave.RiftsAlive() == 1 && Wave.Active && DiscordTideState.Active &&
					Call() && p.HeldItem.stack == before - 1);
				bool fills = true;
				for (int closed = 1; closed <= count; closed++) {
					if (closed > 1)
						Advance(closed == 2 ? 60 : 120);
					NPC rift = Alive(riftType).Single();
					Attach(rift, new DiscordRift());
					fills &= rift.Distance(p.Center) < 60 * 16 && DiscordTideBar.ClosestObjective(p.Center, false) == rift;
					Kill(rift);
					fills &= Wave.RiftsAlive() == 0 && Wave.RiftsClosed == closed && Wave.Points == closed * Wave.Goal / count;
				}
				check($"速拆 {count} 道裂隙，一只怪也不杀，进度恰好到顶", fills && DiscordTideState.Progress == 1f);
				Advance(2);
				var boss = Alive(bossType).Single();
				Attach(boss, new OffKeyOne());
				check($"第 {count} 道之后只来一个走调者，箭头改指首领，也不会追到矿工身上", Wave.Phase == TidePhase.Boss
					&& DiscordTideBar.ClosestObjective(p.Center, true) == boss && Wave.NearestFighter(miner.Center) != miner
					&& Wave.TargetFor(boss) != miner && boss.Distance(p.Center) < 60 * 16);
				AuraSystem.Grid.Dissonance[0] = 300;
				AuraSystem.Grid.Dissonance[1] = 299;
				Kill(boss);
				check($"关闭 {count} 道后打败走调者，灵气格按门槛净化，清空战场", !Wave.Active && !DiscordTideState.Active && Wave.Tower == null &&
					AuraSystem.Grid.Dissonance[0] == 150 && AuraSystem.Grid.Dissonance[1] == 299 && Wave.CooldownLeft > 0);
			}

			p.selectedItem = 58;
			Main.mouseItem = new Item(ItemID.SoulofNight, 2);
			int beforeHover = p.noThrow;
			p.noThrow = 0;
			new TuningTowerTile().MouseOverFar(home.X, home.Y);
			check("鼠标捏住暗影之魂指向塔，右键交互前原版不会把整叠扔掉", p.noThrow == 2 && Main.mouseItem.stack == 2);
			p.noThrow = beforeHover;
			Call();
			Advance(600);
			var rifts = Alive(riftType);
			foreach (NPC rift in rifts)
				Attach(rift, new DiscordRift());
			int nearest = DiscordTideBar.ClosestObjective(p.Center, false).whoAmI;
			check("光标扣一颗，塔旁五道裂隙分开，箭头指最近一道", Main.mouseItem.stack == 1
				&& rifts.Length == 5 && nearest == rifts.MinBy(r => r.DistanceSQ(p.Center)).whoAmI &&
				rifts.All(r => rifts.All(t => r == t || t.Distance(r.Center) >= 10 * 16)));
			using var packet = new MemoryStream();
			wave.NetSend(new BinaryWriter(packet));
			wave.ClearWorld();
			packet.Position = 0;
			wave.NetReceive(new BinaryReader(packet));
			check("中途加入的客户端也知道引潮塔和要关几道裂隙", Wave.Active && DiscordTideState.Active && Wave.Tower == home
				&& Wave.RiftsWanted == 5 && Wave.RiftsClosed == 0 && packet.Position == packet.Length);
			Main.netMode = NetmodeID.MultiplayerClient;
			Wave.OnRiftClosed(p.Center);
			Wave.OnMonsterKilled(99, p.Center);
			Advance(60);
			check("客户端收到击杀不能本地推进事件", Wave.RiftsClosed == 0 && Wave.Points == 0);
			Main.netMode = NetmodeID.SinglePlayer;
			var shard = new NPC { Center = p.Center };
			Attach(shard, new DiscordShard());
			for (int i = 0; i < 20; i++)
				shard.ModNPC.OnKill();
			Advance(1);
			check("只杀潮怪也能召来走调者，未打的裂隙一起消失", Wave.Phase == TidePhase.Boss && Wave.RiftsClosed == 0 && Wave.RiftsAlive() == 0);
			p.Center = miner.Center;
			foreach (var player in Main.ActivePlayers)
				player.Center = miner.Center;
			Advance(600);
			check("塔边连续十秒无人参战就退潮，远方玩家不会拖住战斗", !Wave.Active && Alive(bossType).Length == 0 && Wave.Tower == null);

			foreach (var player in Main.ActivePlayers)
				if (player != p)
					player.active = false;
			p.Center = home.ToWorldCoordinates();
			p.selectedItem = 0;
			Call();
			p.dead = true;
			Advance(600);
			bool lost = !Wave.Active && Wave.RiftsAlive() == 0;
			p.dead = false;
			int left = p.HeldItem.stack;
			check("单人战死清场，复活后能用一颗暗影之魂马上再战", lost && Call() && Wave.Active && Wave.RiftsAlive() == 1
				&& Wave.RiftsClosed == 0 && Wave.Points == 0 && p.HeldItem.stack == left - 1);
			Wave.End(false);
			wave.ClearWorld();
			Remove(tower);
			Remove(other);
			TuningNetwork.Rebuild();
			Array.Fill(AuraSystem.Grid.Dissonance, (ushort)Wave.HotDissonance);
			p.Center = new Point(50, 180).ToWorldCoordinates();
			Advance(120);
			bool early = Wave.TryStart(false, out _);
			p.Center = new Point(200, 320).ToWorldCoordinates();
			Advance(120);
			check("自然不谐潮仍需探索和热点，不依赖玩家建塔", !early && Wave.TryStart(false, out string why) && why == null &&
				Wave.Tower == null && Wave.RiftsWanted == 3);
			Advance(720);
			check("空中战场也找得到第一道裂隙", Wave.RiftsAlive() > 0);
			Wave.End(false);
			check("自然不谐潮的五天冷却仍生效", !Wave.TryStart(false, out _) && Wave.CooldownLeft > 0);
		}
		finally {
			wave.ClearWorld();
			Remove(tower);
			Remove(other);
			AuraNodes.Nodes.Clear();
			AuraNodes.Nodes.AddRange(nodes);
			foreach (var pair in oldNpcTypes)
				pair.Key.SetValue(null, pair.Value);
			typeof(AuraSystem).GetProperty("Grid").SetValue(null, old.Grid);
			(Main.player, Main.npc, Main.rand, Main.netMode, Main.dedServ, Main.gameMenu, Main.hardMode, Main.invasionType,
				p.Center, p.dead, p.selectedItem, p.inventory[0], Main.mouseItem, cfg.DiscordTide, cfg.Dissonance, _) = old;
			TuningNetwork.Rebuild();
		}
	}
}
