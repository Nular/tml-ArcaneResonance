using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Save;
using ArcaneResonance.Content.Hammers;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using static ArcaneResonance.Common.Casting.GlyphId;

internal static partial class FirstStepsRegression
{
	private static void VigilForms(Player player, VigilHammer hammer, Action<string, bool> check)
	{
		var starter = Carving.Starter;
		var oldTag = new TagCompound();
		ArcaneSave.Write(oldTag, "data", 1, t => {
			t["marks"] = new byte[] { (byte)Freeze, 203, (byte)Heavy };
			t["tier"] = (byte)6;
			t["rev"] = 28;
			t["serial"] = 927L;
		});
		var old = new VigilHammer();
		old.LoadData(oldTag);
		check("三格旧锤迁移后没有凭空多出投射，未知字、阶数和序号保留",
			old.Marks == new Carving(Freeze, (GlyphId)203, Heavy) && old.Serial == 927L && old.Revision == 28 && old.Tier == 6);
		var build = new Carving(Freeze, Ignite, Heavy, Touch, Bolt, Area, Seek);
		var reversed = build.Swap();
		check("对调两面同时移动形态、强化和效果，握柄不动", reversed == new Carving(Ignite, Freeze, Heavy, Bolt, Touch, Seek, Area)
			&& reversed.Swap() == build);
		check("刻字页三个分组可触达全部七格", new[] { 0, 1, 2 }.SelectMany(side => Enumerable.Range(0, 3)
			.Select(part => VigilUI.Slot(side, part))).Distinct().Order().SequenceEqual(Enumerable.Range(0, Carving.Slots)));
		old.Marks = build;
		var tag = new TagCompound();
		old.SaveData(tag);
		var copy = new VigilHammer();
		copy.LoadData(tag);
		using var data = new MemoryStream();
		copy.NetSend(new BinaryWriter(data));
		data.Position = 0;
		var peer = new VigilHammer();
		peer.NetReceive(new BinaryReader(data));
		check("新锤存读和联机收发七格无损，恰好读完数据", build == copy.Marks && build == peer.Marks
			&& data.Position == data.Length && peer.Revision == old.Revision && peer.Serial == old.Serial);
		var edit = starter with { FrontForm = Bolt };
		check("三阶即能投锤，二阶不能提前装，也不能凭空获得追踪", VigilRules.CanWrite(starter, edit, 3, player)
			&& !VigilRules.CanWrite(starter, edit, 2, player) && !VigilRules.CanWrite(edit, edit with { FrontMod = Seek }, 8, player));
		check("借来的未学强化不生效但不影响投锤，仍可改另一面",
			VigilRules.Read(build, 4, 6, player) == Bolt && VigilRules.Read(build, 6, 6, player) == None
			&& VigilRules.CanWrite(build, build with { Front = Push }, 6, player));
		check("五阶飞锤缺触发和落雷时，提示两项来源", VigilUI.Lesson(player, Trigger) == VigilHammer.Text("LearnTrigger"));
		foreach (var id in new[] { Trigger, Touch, Foot, Area, Delay, Split, Seek, Orbit, Corrode })
			player.Arcane().Unlock(GlyphTable.Get(id).ResearchId);
		var triggered = edit with { FrontMod = Trigger };
		check("从馆长学会触发后，五阶飞锤只提示缺少落雷", !VigilRules.CanWrite(edit, triggered, 5, player) &&
			VigilUI.Lesson(player, Trigger) == VigilHammer.Text("LearnStrike"));
		player.Arcane().Unlock(GlyphTable.Get(Strike).ResearchId);
		check("投射触发落雷五阶开放，不能给环绕装分裂或给落雷装追踪",
			VigilRules.CanWrite(edit, triggered, 5, player) && !VigilRules.CanWrite(edit, triggered, 4, player)
			&& !VigilRules.CanWrite(starter, new(Ignite, Push, None, Orbit, None, Split), 8, player)
			&& !VigilRules.CanWrite(starter, new(Ignite, Push, None, Strike, None, Seek), 8, player));
		check("同一个触碰字，握柄和锤面分开解锁", VigilRules.Fits(Touch, 2, 2) && !VigilRules.Fits(Touch, 3, 3)
			&& VigilRules.Fits(Touch, 4, 4) && !VigilRules.Fits(Orbit, 4, 6) && VigilRules.Fits(Orbit, 4, 7));
		check("七种示例都能刻进战锤", new[] {
			new Carving(None, None, Heavy, Touch, None, Area),
			new Carving(Ignite, None, None, Bolt, None, Seek),
			new Carving(Freeze, None, None, Bolt, None, Split),
			new Carving(None, None, Heavy, Strike, None, Area),
			new Carving(Ignite, None, None, Foot, None, Delay),
			new Carving(Corrode, None, None, Orbit), triggered
		}.All(c => VigilRules.CanWrite(starter, c, 8, player)));

		var state = player.GetModPlayer<VigilPlayer>();
		var initial = (hammer.Marks, hammer.Tier, player.team);
		player.team = 0;
		void Clear()
		{
			Main.npc = Enumerable.Repeat(new NPC { active = false }, Main.maxNPCs + 1).ToArray();
			state.OnEnterWorld();
		}
		NPC Enemy(int index, int x, int y, int root = -1)
		{
			var n = Main.npc[index] = new NPC { active = true, whoAmI = index, realLife = root, type = NPCID.Zombie,
				lifeMax = 600, life = 600, width = 16, height = 22, chaseable = true };
			n.Center = player.MountedCenter + new Vector2(x, y);
			return n;
		}
		bool recalled = false;
		var frames = new List<int>();
		var damage = new List<float>();
		var actualDamage = new List<int>();
		float lowestHead = 0;
		VigilSwing NewSwing(VigilMotion motion)
		{
			var swing = new VigilSwing();
			var proj = new Projectile { owner = player.whoAmI, active = true };
			typeof(ModType<Projectile>).GetProperty("Entity").SetValue(swing, proj);
			swing.SetDefaults();
			proj.ai[1] = motion.Slam ? -motion.Duration : motion.Duration;
			proj.ai[2] = 1;
			return swing;
		}
		List<int> Fire(byte tier, GlyphId form, GlyphId mod = None, bool slam = false, int x = 600, int y = 0, int baseDamage = 10, int hold = 0,
			float speed = 1f)
		{
			hammer.Tier = tier;
			hammer.Marks = slam ? new(None, None, None, None, form, None, mod) : new(None, None, None, form, None, mod);
			var motion = new VigilMotion(slam, VigilRules.Duration(slam, None, speed));
			VigilSwing swing = NewSwing(motion);
			Projectile proj = swing.Projectile;
			Main.mouseX = (int)player.MountedCenter.X + x;
			Main.mouseY = (int)player.MountedCenter.Y + y;
			recalled = false;
			frames.Clear();
			damage.Clear();
			actualDamage.Clear();
			lowestHead = 0;
			List<int> hits = new();
			for (int tick = 0; tick < 125 + hold; tick++) {
				player.controlUseTile = tick < hold;
				if (tick >= motion.Duration - 1 + Math.Max(0, hold - motion.AimLockTick) && swing.Art?.Active != true)
					break;
				foreach (NPC enemy in Main.ActiveNPCs)
					enemy.position += enemy.velocity;
				swing.AI();
				if (slam && tick >= motion.Start && tick < motion.Duration - 1)
					lowestHead = Math.Max(lowestHead, proj.Center.Y);
				recalled |= swing.Art?.Returning == true;
				if (swing.CanDamage() != true)
					continue;
				foreach (NPC n in Main.ActiveNPCs)
					if (swing.CanHitNPC(n) != false) {
						var modifiers = new NPC.HitModifiers();
						swing.ModifyHitNPC(n, ref modifiers);
						damage.Add(modifiers.SourceDamage.ApplyTo(100));
						NPC.HitInfo hit = modifiers.ToHitInfo(baseDamage, false, 0);
						actualDamage.Add(hit.Damage);
						frames.Add(tick);
						hits.Add(n.whoAmI);
						swing.OnHitNPC(n, hit, hit.Damage);
					}
			}
			player.controlUseTile = false;
			player.itemAnimation = player.itemTime = 0;
			return hits;
		}

		void CheckFastSync()
		{
			Clear();
			hammer.Tier = 5;
			hammer.Marks = new(None, None, None, Strike);
			Enemy(1, 500, -120).type = NPCID.TargetDummy;
			var motion = new VigilMotion(false, VigilMotion.MinDuration);
			var previous = (Main.netMode, Main.myPlayer, Main.mouseX, Main.mouseY);
			try {
				Main.netMode = NetmodeID.SinglePlayer;
				Main.myPlayer = player.whoAmI;
				Main.mouseX = (int)player.MountedCenter.X + 500;
				Main.mouseY = (int)player.MountedCenter.Y - 120;
				VigilSwing owner = NewSwing(motion);
				owner.OnSpawn(null);
				using var stream = new MemoryStream();
				owner.SendExtraAI(new BinaryWriter(stream));
				int firstArtOwner = -1;
				for (int tick = 0; tick <= motion.End; tick++) {
					owner.AI();
					if (owner.Art?.Active == true)
						firstArtOwner = tick;
				}

				(int start, int hit) ReceiveAndPlay(int netMode)
				{
					Main.netMode = netMode;
					Main.myPlayer = Main.maxPlayers;
					Main.mouseX = Main.mouseY = 0;
					state.Recovery = 0;
					VigilSwing peer = NewSwing(motion);
					peer.Projectile.ai[0] = owner.Projectile.ai[0];
					peer.Projectile.ai[2] = owner.Projectile.ai[2];
					stream.Position = 0;
					peer.ReceiveExtraAI(new BinaryReader(stream));
					int start = -1;
					for (int tick = 0; tick < 30; tick++) {
						peer.AI();
						if (start < 0 && peer.Art?.Active == true)
							start = tick;
						if (peer.CanHitNPC(Main.npc[1]) != false)
							return (start, tick);
					}
					return (start, -1);
				}

				var authority = ReceiveAndPlay(NetmodeID.Server);
				var observer = ReceiveAndPlay(NetmodeID.MultiplayerClient);
				check("最快横挥的初始网络快照同步周期和准星，服务器与旁观者在同刻落雷",
					firstArtOwner == motion.End && authority == (motion.End, motion.End + 9) && observer == authority);
			}
			finally {
				(Main.netMode, Main.myPlayer, Main.mouseX, Main.mouseY) = previous;
				state.Recovery = 0;
			}
		}

		try {
			Clear();
			Enemy(1, 60, 0);
			Fire(6, None);
			Fire(6, None);
			Fire(6, None);
			check("三层余音配满蓄力，松手后打出重击并延长护佑",
				state.Stacks == 3 && Fire(6, None, slam: true, hold: 75).Count == 1
				&& frames[0] >= 75 && damage[0] > 300 && state.Stacks == 0 && state.Guard == 255);
			Clear();
			Enemy(1, 448, -108);
			check("初锤够不到的飞敌，三阶正面飞锤能命中一次并回收、积攒余音",
				Fire(1, None, x: 448, y: -108).Count == 0 && Fire(3, Bolt, x: 448, y: -108).SequenceEqual(new[] { 1 })
				&& recalled && state.Echo == VigilRules.EchoTicks);
			check("背面远投能独立护佑", Fire(3, Bolt, slam: true, x: 448, y: -108).Count == 1 && state.Guard == 180 && state.Echo == 0);
			Clear();
			Enemy(1, 760, 0);
			check("飞锤射程随升阶增长，月后能打到 47 格外", Fire(3, Bolt).Count == 0 && Fire(8, Bolt).Contains(1));
			Clear();
			Enemy(1, 302, -103);
			check("偏离准星的飞敌需要追踪才能命中", Fire(3, Bolt).Count == 0 && Fire(3, Bolt, Seek).SequenceEqual(new[] { 1 }));
			Clear();
			Enemy(1, 50, -10);
			Enemy(2, 390, -100);
			check("飞锤完整命中锤头打过的近敌一次，再去追远处的敌人", Fire(3, Bolt, Seek).SequenceEqual(new[] { 1, 1, 2 })
				&& MathF.Abs(damage[1] - 88) < 0.1f && MathF.Abs(damage[2] - 88) < 0.1f);
			Clear();
			var flying = Enemy(1, 360, -10);
			flying.velocity = new Vector2(1, -5);
			check("追踪飞锤拦住斜向移动的飞敌，回响跟上位移", Fire(6, Bolt, Seek).SequenceEqual(new[] { 1, 1 })
				&& frames[1] - frames[0] == 10 && flying.Center.Y < player.Center.Y - 180);
			Clear();
			Enemy(1, 172, 0);
			Enemy(2, 264, 0);
			Enemy(3, 255, -72);
			Enemy(4, 268, 0, 1);
			var shards = Fire(3, Bolt, Split);
			check("分裂能命中后排和斜上方，首目标和同体分节不重复吃伤", shards.Count == 3 && shards.Contains(2)
				&& shards.Contains(3) && !shards.Contains(4) && shards.Distinct().Count() == shards.Count);
			Clear();
			Enemy(1, 240, 0);
			check("投射触发落雷只追加一次，六阶后不会再叠一次回响", Fire(5, Bolt, Trigger).Count == 2
				&& Fire(6, Bolt, Trigger).Count == 2 && frames[1] - frames[0] == 10);
			check("六阶远投回响重击原目标，五阶普通飞锤只打一次", Fire(5, Bolt).Count == 1 && Fire(6, Bolt).Count == 2);
			Fire(6, Bolt, Trigger);
			float ranged = damage.Sum();
			Clear();
			Enemy(1, 47, 0);
			check("贴身投射仍打出完整飞锤和一次落雷，锤头一击高于远投加落雷",
				Fire(6, Bolt, Trigger).SequenceEqual(new[] { 1, 1, 1 }) && damage[0] > ranged && ranged > 117
				&& MathF.Abs(damage[1] - 78) < 0.1f && MathF.Abs(damage[2] - 40) < 0.1f && frames[2] - frames[1] == 10);
			Clear();
			Enemy(1, 47, 0);
			Enemy(2, 390, 0);
			var piercing = Fire(6, Bolt, Trigger);
			check("飞锤在近敌身上触发后继续贯穿，远敌仍能中锤且不会再触发",
				piercing.Count == 4 && piercing.Count(hit => hit == 1) == 3 && piercing.Count(hit => hit == 2) == 1);
			Clear();
			Enemy(1, 47, 0);
			check("原挥法享受贴身加成", Fire(6, None).Count == 1 && damage[0] == 125);
			check("蓄力砸出脚下锤印，贴身的敌人先吃锤头再吃法阵", Fire(6, Foot, slam: true, x: 47, y: 20, hold: 75).SequenceEqual(new[] { 1, 1 })
				&& frames[1] > frames[0] && MathF.Abs(damage[1] / damage[0] - 0.86f / 1.25f) < 0.01f
				&& Fire(3, Foot, Delay, slam: true, x: 47, y: 20).Count == 2);
			Main.npc[1].life = Main.npc[1].lifeMax = 2000;
			check("首领先承受完整锤头，再承受完整锤印，两段都可超过 10% 生命",
				Fire(6, Foot, slam: true, x: 47, y: 20, baseDamage: 1000).Count == 2 && actualDamage.All(value => value > 200));
			Clear();
			NPC boss = Enemy(1, 240, 0);
			boss.life = boss.lifeMax = 2000;
			check("首领飞锤、回响、触发落雷各按完整倍率结算",
				Fire(6, Bolt, baseDamage: 1000).Count == 2 && actualDamage.SequenceEqual(new[] { 880, 240 })
				&& Fire(6, Bolt, Trigger, baseDamage: 1000).Count == 2 && actualDamage.SequenceEqual(new[] { 780, 400 }));
			Clear();
			Enemy(1, 135, -8);
			check("触碰巨锤扩大实际伤害范围", Fire(4, None).Count == 0 && Fire(4, Touch, Area).Count == 1);
			Clear();
			Enemy(1, 500, -120);
			Enemy(2, 588, -120);
			check("落雷锁定准星而非只读方向，范围强化覆盖边缘目标",
				Fire(5, Strike, x: 200, y: -48).Count == 0 && Fire(5, Strike, x: 500, y: -120).Count == 1
				&& Fire(5, Strike, Area, true, 500, -120).Count == 2);
			check("最快横挥仍能把落雷准确瞄到远处的准星", Fire(5, Strike, x: 500, y: -120, speed: 6f).SequenceEqual(new[] { 1 }));
			Clear();
			Enemy(1, 47, 0);
			check("最快一锤保留近战接触、飞锤贯穿与一次落雷",
				Fire(6, Bolt, Trigger, speed: 6f).SequenceEqual(new[] { 1, 1, 1 }) && frames[0] >= 3 && frames[2] - frames[1] == 10);
			Clear();
			Enemy(1, 47, 0);
			Fire(6, None, speed: 6f);
			check("最快一次重砸仍可蓄满再命中并释放余音",
				Fire(6, None, slam: true, hold: 55, speed: 6f).SequenceEqual(new[] { 1 })
				&& frames[0] >= 55 && state.Stacks == 0 && state.Guard == 225);
			CheckFastSync();
			Clear();
			Enemy(1, -90, 0);
			check("环绕小锤能守身后，整圈只打同一只敌人一次", Fire(7, Orbit).SequenceEqual(new[] { 1 }));
			Clear();
			for (int i = 1; i <= 12; i++)
				Enemy(i, -78, 0);
			var orbit = Fire(7, Orbit);
			check("环绕扫过整群敌人，每只只受一次伤害", orbit.Count == 12 && orbit.Distinct().Count() == 12);
			for (int col = 126; col < 147; col++) {
				Tile t = Main.tile[col, 76];
				t.HasTile = true;
				t.TileType = TileID.Stone;
			}
			Clear();
			NPC slime = Enemy(1, 64, 12);
			slime.type = NPCID.BlueSlime;
			slime.width = 30;
			slime.height = 18;
			slime.chaseable = false;
			Main.tile[124, 76].ClearEverything();
			Main.tile[125, 76].ClearEverything();
			for (int col = 124; col <= 125; col++) {
				Tile step = Main.tile[col, 77];
				step.HasTile = true;
				step.TileType = TileID.Stone;
			}
			slime.Center = player.MountedCenter + new Vector2(71, 28);
			check("下一级台阶的矮史莱姆，瞄准它时轻重击都能打中", Fire(1, None, x: 71, y: 28).Contains(1)
				&& Fire(1, None, slam: true, x: 71, y: 28).Contains(1));
			for (int col = 124; col <= 125; col++) {
				Main.tile[col, 77].ClearEverything();
				Tile step = Main.tile[col, 76];
				step.HasTile = true;
				step.TileType = TileID.Stone;
			}
			Clear();
			Enemy(1, 181, 0);
			check("击败首领后重砸地面发出震荡波", Fire(1, None, slam: true, x: 0, y: 80).Count == 0
				&& Fire(2, None, slam: true, x: 0, y: 80).SequenceEqual(new[] { 1 }));
			check("砸地回弹后锤头不再落进地板", lowestHead <= 76 * 16 - VigilMotion.GroundEdge);
			check("准星点到地砖内部，锤印仍落在砖面", Fire(3, Foot, x: 180, y: 32).Count == 1);
			check("脚下延时锤印在收招后仍会爆炸", Fire(3, Foot, Delay, x: 180).Count == 1 && frames[0] == 46);
			Clear();
			for (int i = 1; i <= 14; i++)
				Enemy(i, 26 + 24 * i, 0);
			Tile stair = Main.tile[129, 75];
			stair.HasTile = true;
			stair.TileType = TileID.Stone;
			Main.tile[134, 76].ClearEverything();
			check("震波穿过前排、台阶和一格缺口仍打到第十四只怪", Fire(2, None, slam: true, x: 0, y: 90).Contains(14));
			stair.ClearEverything();
			Tile gap = Main.tile[134, 76];
			gap.HasTile = true;
			gap.TileType = TileID.Stone;
			Clear();
			Enemy(1, 181, 0);
			check("脚下瞄在地面深处或空中仍会落印", Fire(3, Foot, x: 181, y: 200).Contains(1)
				&& Fire(3, Foot, x: 181, y: -340).Contains(1));
			for (int row = 65; row <= 75; row++) {
				Tile t = Main.tile[128, row];
				t.HasTile = true;
				t.TileType = TileID.Stone;
			}
			check("墙挡飞锤、追踪、落雷和地面波", Fire(3, Bolt).Count == 0 && Fire(4, Bolt, Seek).Count == 0
				&& Fire(5, Strike, x: 181).Count == 0 && Fire(2, None, slam: true, x: 0, y: 80).Count == 0);
			for (int row = 65; row <= 75; row++)
				Main.tile[128, row].ClearEverything();
			Clear();
			hammer.Tier = 8;
			state.Strike(hammer, false, None, 1, player.Center, false);
			state.Strike(hammer, true, None, 1, player.Center, false);
			Enemy(1, 320, -90);
			check("月后敲响圣钟，后续普通挥锤能远距离共鸣", state.Field == 180 && Fire(8, None).Count == 1);
			Clear();
			state.Strike(hammer, false, None, 1, player.Center, false);
			state.Strike(hammer, true, None, 1, player.Center, false);
			Enemy(1, 170, 0);
			check("领域与飞锤同刻撞上同一目标，先算飞锤、再共鸣和回响", Fire(8, Bolt).Count == 3
				&& frames[1] - frames[0] == 1 && damage[0] > 80 && damage[1] < 30 && state.Echo == VigilRules.EchoTicks);
			for (int i = 0; i < 180; i++) state.PostUpdate();
			check("领域结束后普通近战不会隔空命中", state.Field == 0 && Fire(8, None).Count == 0);
		}
		finally {
			(hammer.Marks, hammer.Tier, player.team) = initial;
			for (int col = 126; col < 147; col++)
				Main.tile[col, 76].ClearEverything();
			for (int row = 65; row <= 75; row++)
				Main.tile[128, row].ClearEverything();
			Clear();
		}
	}
}
