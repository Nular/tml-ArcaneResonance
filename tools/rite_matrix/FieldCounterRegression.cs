using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Arcana.SleepCloud;
using ArcaneResonance.Content.Ritual.Arcana.TwinPrism;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using A = ArcaneResonance.Common.Aspects.AspectRegistry;

internal static class FieldCounterRegression
{
	// SetDefaults populates buffImmune. A bare new NPC would accept any status, unlike a real tower.
	private static void CounterImmunity(ModBuff status, int[] targets, Action<string, bool> check)
	{
		int id = BuffID.Count - 1;
		var old = (Main.debuff[id], Main.buffNoSave[id], BuffID.Sets.IsATagBuff[id]);
		try {
			typeof(ModBuff).GetProperty("Type").SetValue(status, id);
			BuffID.Sets.IsATagBuff[id] = false;
			status.SetStaticDefaults();
			foreach (int type in targets) {
				var npc = new NPC();
				npc.SetDefaults(type);
				npc.AddBuff(id, 90);
				check($"原版初始化后的 {NPCID.Search.GetName(type)} 能接受 {status.Name}", npc.HasBuff(id));
			}
		}
		finally {
			(Main.debuff[id], Main.buffNoSave[id], BuffID.Sets.IsATagBuff[id]) = old;
		}
	}

	internal static void Run(Action<string, bool> check)
	{
		CounterImmunity(new ArcaneResonance.Content.Ritual.Arcana.PillarResonance.PillarResonanceDebuff(), SigilSystem.PillarTypes, check);
		CounterImmunity(new ArcaneResonance.Content.Ritual.Arcana.Martian.MagnetDebuff(),
			new int[] { NPCID.MartianOfficer, NPCID.MartianSaucerCore }, check);
		CounterImmunity(new ArcaneResonance.Content.Ritual.Arcana.RustRain.RustRainDebuff(), ArcaneResonance.Content.Ritual.Arcana.RustRain.RustRainRite.Segments, check);
		var old = (Main.player, Main.npc, Main.projectile, Main.netMode, Main.dedServ, Main.gameMenu, Main.myPlayer, PrismLaserGlobal.Turned);
		var originals = new Dictionary<PropertyInfo, object>();
		void Register(object content)
		{
			var slot = typeof(ModContent).Assembly.GetType("Terraria.ModLoader.ContentInstance`1")
				.MakeGenericType(content.GetType()).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			originals[slot] = slot.GetValue(null);
			slot.SetValue(null, content);
		}

		var signatures = (Dictionary<int, Signature>)typeof(Signatures).GetField("table", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
		signatures.TryGetValue(NPCID.Retinazer, out var saved);
		try {
			Main.netMode = NetmodeID.SinglePlayer;
			Main.gameMenu = Main.dedServ = false;
			Main.myPlayer = 0;
			Main.player = Enumerable.Repeat(new Player(), Main.maxPlayers + 1).ToArray();
			Main.npc = Enumerable.Repeat(new NPC(), Main.maxNPCs + 1).ToArray();
			Main.projectile = Enumerable.Repeat(new Projectile(), Main.maxProjectiles + 1).ToArray();
			Main.player[0] = new Player { active = true, whoAmI = 0, Center = new Vector2(1024, 1024) };
			var book = new TrueNameBook();
			typeof(ModType<Item>).GetProperty("Entity").SetValue(book, new Item { type = ItemID.Book });
			Register(book);
			var names = new TrueNamePlayer();
			typeof(ModType<Player>).GetProperty("Entity").SetValue(names, Main.LocalPlayer);
			typeof(Player).GetField("modPlayers", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public)
				.SetValue(Main.LocalPlayer, new ModPlayer[] { names });
			Register(names);
			int id = BuffID.Count;
			foreach (ModBuff buff in new ModBuff[] { new SleepCloudDebuff(), new PrismBeamDebuff() }) {
				typeof(ModBuff).GetProperty("Type").SetValue(buff, --id);
				Register(buff);
			}
			var twin = new TwinPrismProj();
			typeof(ModType<Projectile>).GetProperty("Entity").SetValue(twin, new Projectile { type = ProjectileID.MagicMissile });
			Register(twin);
			GlobalNPC[] globals = { new CounterGlobalNPC(), new RetinazerPrismFx() };
			for (short i = 0; i < globals.Length; i++) {
				typeof(GlobalType<GlobalNPC>).GetProperty("PerEntityIndex").SetValue(globals[i], i);
				Register(globals[i]);
			}
			signatures[NPCID.Retinazer] = new Signature(new[] { A.Fire, A.Order }, RiteForm.Mirror,
				ModContent.BuffType<PrismBeamDebuff>(), TwinPrismRite.CounterTicks, null);
			NPC eye = Main.npc[5] = Boss(NPCID.Retinazer, 5);
			typeof(NPC).GetField("_globals", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(eye, globals);
			ObserveAndDodge(eye, names, check);
			names.Initialize();
			foreach (int type in new[] { NPCID.KingSlime, NPCID.QueenBee }) {
				TrueNamePlayer.AddMove(Main.LocalPlayer, type, 1);
				TrueNamePlayer.AddMove(Main.LocalPlayer, type, 2);
				TrueNamePlayer.AddMove(Main.LocalPlayer, type, 2);
			}
			check("真名点唱跨页累积，重复招式只点亮一次",
				names.LitInWorld(8) == 4 && ArcaneResonance.Content.Ritual.Arcana.Cultist.TrueNameSongRite.LitOf(Main.LocalPlayer) == 4);
			int oldInvasion = Main.invasionType;
			try {
				Main.invasionType = InvasionID.PirateInvasion;
				var ward = new WardData { Core = new Point(50, 50) };
				var gunner = new NPC { active = true, type = NPCID.PirateDeadeye, Center = new Vector2(800, 800) };
				bool Wakes() => ArcaneResonance.Content.Ritual.Arcana.SeaVeil.SeaVeilRite.Triggers(ward, gunner);
				bool firstWave = Wakes();
				gunner.type = NPCID.Zombie;
				check("海雾帷首批海盗就起雾，普通路人不触发", firstWave && !Wakes());
			}
			finally { Main.invasionType = oldInvasion; }
			Main.dedServ = true;
			Mirrors(eye, globals, check);
		}
		finally {
			new TrueNameNet().OnWorldUnload();
			new TrueNameFx().OnWorldUnload();
			new SigilSystem().ClearWorld();
			TrueNames.SetOnHalfLit(null);
			if (saved == null)
				signatures.Remove(NPCID.Retinazer);
			else
				signatures[NPCID.Retinazer] = saved;
			foreach (var pair in originals)
				pair.Key.SetValue(null, pair.Value);
			(Main.player, Main.npc, Main.projectile, Main.netMode, Main.dedServ, Main.gameMenu, Main.myPlayer, PrismLaserGlobal.Turned) = old;
		}
	}

	private static NPC Boss(int type, int slot) => new NPC { active = true, boss = true, whoAmI = slot, type = type,
		realLife = -1, lifeMax = 30000, life = 30000, width = 90, height = 72, Center = Main.LocalPlayer.Center + Vector2.UnitX * 360f };

	private static void Relay(NPC npc, GlobalNPC from, GlobalNPC to)
	{
		using var wire = new MemoryStream();
		from.SendExtraAI(npc, null, new BinaryWriter(wire));
		wire.Position = 0;
		to.ReceiveExtraAI(npc, null, new BinaryReader(wire));
	}

	private static void ObserveAndDodge(NPC eye, TrueNamePlayer names, Action<string, bool> check)
	{
		NPC queen = Main.npc[6] = Boss(NPCID.QueenBee, 6);
		var windup = new QueenBeeWindup();
		Vector2 start = queen.position;
		var dash = new Vector2(-16f, 0.5f);
		void Tick(QueenBeeWindup effect, bool launch = false)
		{
			if (effect.PreAI(queen) && launch) {
				queen.ai[1]++;
				queen.velocity = dash;
			}
			effect.PostAI(queen);
			queen.position += queen.velocity;
		}
		int Lit(NPC npc) => TrueNames.Lit(Main.LocalPlayer, npc.type);
		int revealed = 0;
		TrueNames.SetOnHalfLit((player, type) => { if (type == NPCID.QueenBee) revealed++; });
		TrueNameNet.ReportMove(queen, 900);
		Main.LocalPlayer.inventory[1] = new Item(ItemID.Book);
		Main.LocalPlayer.dead = true;
		TrueNameNet.ReportMove(queen, 901);
		Main.LocalPlayer.dead = false;
		queen.Center = Main.LocalPlayer.Center + Vector2.UnitX * (TrueNameNet.Range + 1);
		TrueNameNet.ReportMove(queen, 902);
		queen.position = start;
		check("没带真名之书、角色死亡和离开 50 格外均不记招式", Lit(queen) == 0);
		Tick(windup);
		check("蜂王横向对准还不算一次冲刺", Lit(queen) == 0);
		queen.AddBuff(ModContent.BuffType<SleepCloudDebuff>(), 900, quiet: true);
		Tick(windup, true);
		bool motionless = queen.position == start;
		for (int i = 1; i < 7; i++) {
			Tick(windup);
			motionless &= queen.position == start;
		}
		var peer = new QueenBeeWindup();
		Relay(queen, windup, peer);
		for (int i = 7; i < SleepCloudRite.DashWindupTicks; i++) {
			Tick(peer);
			motionless &= queen.position == start;
		}
		check("冲刺亮一枚真名，安眠使蜂王原地停足 18 刻，中途同步不重算", Lit(queen) == 1 && motionless);
		Tick(peer);
		check("花粉散开后蜂王沿预告方向全速冲出", queen.velocity == dash && queen.position == start + dash);
		queen.ai[1] = 2f;
		Array.Clear(queen.buffType);
		Tick(peer, true);
		check("安眠结束后再冲刺不再停顿", queen.position == start + 2 * dash);

		var swarm = new TrueNameSummon();
		var shot = new TrueNameShot();
		void Fire(NPC parent, int type) => shot.OnSpawn(new Projectile { type = type }, parent.GetSource_FromAI());
		swarm.OnSpawn(new NPC { type = NPCID.Bee }, queen.GetSource_FromAI());
		swarm.OnSpawn(new NPC { type = NPCID.BeeSmall }, queen.GetSource_FromAI());
		Fire(queen, ProjectileID.QueenBeeStinger);
		check("小蜂和蜜蜂共用一招，蜂刺另记，三招尚未揭开副魔素", Lit(queen) == 3 && revealed == 0);
		Fire(eye, ProjectileID.QueenBeeStinger);
		Fire(queen, ProjectileID.DeathLaser);
		check("其他首领发射同类弹幕不记在这两页", Lit(queen) == 3 && Lit(eye) == 0);
		Fire(eye, ProjectileID.EyeLaser);
		Fire(eye, ProjectileID.DeathLaser);
		check("激光眼两阶段的真实激光各点亮一次", Lit(eye) == 2);
		// In the offline world GameUpdateCount stays on the one-second boundary.
		var watch = new TrueNameNet();
		for (int i = 0; i < TrueNameNet.FallbackSeconds; i++)
			watch.PostUpdateNPCs();
		var saved = new TagCompound();
		names.SaveData(saved);
		names.Initialize();
		names.LoadData(saved);
		TrueNames.Observe(queen.type, ProjectileID.QueenBeeStinger);
		check("三招加持续观察点亮半页，重进后同一招不重复揭开线索", Lit(queen) == 4 && Lit(eye) == 3 && revealed == 1);
	}

	private static void Mirrors(NPC eye, GlobalNPC[] globals, Action<string, bool> check)
	{
		Player caster = Main.player[2] = new Player { active = true, whoAmI = 2, Center = Main.LocalPlayer.Center + Vector2.UnitX * 40f };
		var mirror = MirrorVeilSigil.Perfect;
		bool Cast(SigilData data) => SigilSystem.TryApplyCounter(eye, data, caster.whoAmI, CounterSource.Sigil);
		check("镜光帷幕残印、签名不符的正印都不占克制次数", !Cast(new(mirror.Core, RiteForm.Mirror, true)) &&
			!Cast(new(MountainSealSigil.Perfect.Core, RiteForm.Mirror, false)) && SigilSystem.TeamCountersUsed == 0);
		check("火·律镜光帷幕也能在激光眼前展开反射弧", Cast(mirror) && RetinazerPrismFx.CasterFor(eye) == caster && eye.netUpdate);
		var peer = new RetinazerPrismFx();
		Relay(eye, globals[1], peer);
		globals[1] = peer;
		check("反射弧同步归属给施法者，不跟随观察者", RetinazerPrismFx.CasterFor(eye) == caster);
		bool Reflects(int type, Vector2 offset, Vector2 velocity, NPC source = null)
		{
			var laser = new Projectile { type = type, active = true, hostile = true, owner = Main.maxPlayers,
				damage = 60, Center = caster.Center + offset, velocity = velocity };
			var handler = new PrismLaserGlobal();
			if (!handler.AppliesToEntity(laser, true))
				return false;
			handler.OnSpawn(laser, (source ?? eye).GetSource_FromAI());
			int before = PrismLaserGlobal.Turned;
			handler.PostAI(laser);
			return !laser.active && PrismLaserGlobal.Turned == before + 1;
		}
		var front = Vector2.UnitX * 72;
		var inbound = -Vector2.UnitX * 9;
		check("没有双镜弹幕也能折回激光眼两阶段的激光", Reflects(ProjectileID.EyeLaser, front, inbound) &&
			Reflects(ProjectileID.DeathLaser, front, inbound));
		check("背侧、错过弧面和飞离玩家的激光不会折回", !Reflects(ProjectileID.EyeLaser, -front, -inbound)
			&& !Reflects(ProjectileID.DeathLaser, new Vector2(0, 72), inbound) && !Reflects(ProjectileID.EyeLaser, front, -inbound));
		check("魔焰眼的火和其他怪的死亡激光都不反射", !Reflects(ProjectileID.EyeFire, front, inbound)
			&& !Reflects(ProjectileID.DeathLaser, front, inbound, Boss(NPCID.Spazmatism, 9)));
		eye.Center = caster.Center - Vector2.UnitX * 300;
		check("激光眼绕到背后，反射弧自动转向", Reflects(ProjectileID.DeathLaser, -front, -inbound));
		var twin = Main.projectile[1] = new Projectile { active = true, type = ModContent.ProjectileType<TwinPrismProj>(),
			owner = Main.myPlayer, Center = caster.Center, timeLeft = TwinPrismProj.Duration };
		Vector2 prism = TwinPrismProj.PrismPos(twin, 0) - caster.Center;
		bool other = Reflects(ProjectileID.DeathLaser, prism, inbound);
		twin.owner = caster.whoAmI;
		check("鼠标引导的双镜可在弧外反射，别人的棱镜不会抢走这次克制", !other && Reflects(ProjectileID.DeathLaser, prism, inbound));
		Array.Clear(eye.buffType);
		check("克制结束，反射弧和双镜都不再折回激光", !Reflects(ProjectileID.DeathLaser, -front, -inbound)
			&& !Reflects(ProjectileID.EyeLaser, prism, inbound));
	}
}
