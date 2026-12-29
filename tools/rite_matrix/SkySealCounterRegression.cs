using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Arcana.SkySeal;
using ArcaneResonance.Content.Ritual.Counters;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using A = ArcaneResonance.Common.Aspects.AspectRegistry;

internal static class SkySealCounterRegression
{
	private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
	private const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
	private const float Turn = MathHelper.TwoPi / 540f;

	internal static void Run(Action<string, bool> check)
	{
		var old = (Main.player, Main.npc, Main.netMode, Main.dedServ, Main.myPlayer);
		var originals = new Dictionary<PropertyInfo, object>();
		var hooks = new List<(FieldInfo field, object hook, object value)>();
		var links = CounterLinks.All.ToArray();
		var signatures = (Dictionary<int, Signature>)typeof(Signatures).GetField("table", Static).GetValue(null);
		signatures.TryGetValue(NPCID.MoonLordCore, out var saved);
		void Register(object content)
		{
			var slot = typeof(ModContent).Assembly.GetType("Terraria.ModLoader.ContentInstance`1")
				.MakeGenericType(content.GetType()).GetProperty("Instance", Static);
			originals[slot] = slot.GetValue(null);
			slot.SetValue(null, content);
		}

		try {
			Main.netMode = NetmodeID.SinglePlayer;
			Main.dedServ = true;
			Main.myPlayer = 0;
			Main.player = Enumerable.Repeat(new Player(), Main.maxPlayers + 1).ToArray();
			Main.player[0] = new Player { active = true, whoAmI = 0 };
			Main.player[254] = new Player { active = true, whoAmI = 254 };
			var buff = new SkySealDebuff();
			typeof(ModBuff).GetProperty("Type").SetValue(buff, BuffID.Count - 1);
			Register(buff);
			GlobalNPC[] globals = { new CounterGlobalNPC(), new SkySealCharge(), new CounterLinkOrigin() };
			for (short i = 0; i < globals.Length; i++) {
				typeof(GlobalType<GlobalNPC>).GetProperty("PerEntityIndex").SetValue(globals[i], i);
				Register(globals[i]);
			}
			signatures[NPCID.MoonLordCore] = new Signature(SkySealRite.SignatureAspects, RiteForm.Seal, buff.Type, SkySealRite.CounterTicks, null);
			CounterLinks.Register(NPCID.MoonLordCore, SkySealRite.Parts, SkySealRite.OwnedByCore);

			// Give the offline loader just this global. Exercise the real SyncProjectile extra-AI codec,
			// especially its behavior when the server's OnSpawn has already made the ray inactive.
			GlobalProjectile[] ray = { new SkySealRay() };
			var byType = new GlobalProjectile[ProjectileID.Count][];
			byType[SkySealRite.DeathRay] = ray;
			foreach (string name in new[] { "HookSendExtraAI", "HookReceiveExtraAI" }) {
				object hook = typeof(ProjectileLoader).GetField(name, Static).GetValue(null);
				void Install(string fieldName, object value)
				{
					FieldInfo field = hook.GetType().GetField(fieldName, Instance);
					hooks.Add((field, hook, field.GetValue(hook)));
					field.SetValue(hook, value);
				}
				Install("hookGlobals", ray);
				Install("hookGlobalsByType", byType);
			}
			Battle(check);
		}
		finally {
			foreach (var pair in originals)
				pair.Key.SetValue(null, pair.Value);
			foreach (var (field, hook, value) in hooks)
				field.SetValue(hook, value);
			if (saved == null)
				signatures.Remove(NPCID.MoonLordCore);
			else
				signatures[NPCID.MoonLordCore] = saved;
			CounterLinks.Unload();
			foreach (var link in links)
				CounterLinks.Register(link.BossType, link.PartTypes, link.IsPart, link.SinglePart);
			new CounterLinkSync().ClearWorld();
			new SigilSystem().ClearWorld();
			new SkySealFracture().OnWorldUnload();
			FxParticles.Clear();
			(Main.player, Main.npc, Main.netMode, Main.dedServ, Main.myPlayer) = old;
		}
	}

	private static NPC Part(int who, int type, int parent = -1)
	{
		var npc = Main.npc[who] = new NPC { whoAmI = who, type = type, boss = type == NPCID.MoonLordCore, active = true,
			life = 30000, lifeMax = 30000, Center = new Vector2(1024, 1024) };
		npc.ai[3] = parent;
		typeof(NPC).GetField("_globals", Instance).SetValue(npc, new GlobalNPC[] { new CounterGlobalNPC(), new SkySealCharge(), new CounterLinkOrigin() });
		return npc;
	}

	private static Projectile Ray(NPC shooter, float turn = Turn, int damage = 75)
	{
		var p = new Projectile { active = true, hostile = true, owner = Main.maxPlayers, type = SkySealRite.DeathRay,
			damage = damage, originalDamage = damage, velocity = Vector2.UnitX, Center = shooter.Center };
		p.ai[0] = turn;
		p.ai[1] = shooter.whoAmI;
		var handler = new SkySealRay();
		typeof(Projectile).GetField("_globals", Instance).SetValue(p, new GlobalProjectile[] { handler });
		if (handler.AppliesToEntity(p, true))
			handler.OnSpawn(p, shooter.GetSource_FromAI());
		return p;
	}

	private static void Battle(Action<string, bool> check)
	{
		Main.npc = Enumerable.Repeat(new NPC(), Main.maxNPCs + 1).ToArray();
		var system = new SigilSystem();
		system.ClearWorld();
		NPC core = Part(10, NPCID.MoonLordCore);
		NPC head = Part(12, NPCID.MoonLordHead, 10), hand = Part(13, NPCID.MoonLordHand, 10), eye = Part(14, NPCID.MoonLordFreeEye, 10);
		Part(20, NPCID.MoonLordCore);
		NPC other = Part(21, NPCID.MoonLordFreeEye, 20);
		bool Cast(SigilData data) => SigilSystem.TryApplyCounter(head, data, 254, CounterSource.Sigil);
		bool Ready(NPC npc) => npc.HasBuff<SkySealDebuff>();
		bool Normal(Projectile ray) => ray.active && ray.hostile && ray.damage == 75 && ray.ai[0] == Turn;
		bool Gone(Projectile ray) => !ray.active && !ray.hostile && ray.damage == 0 && ray.originalDamage == 0;

		SigilData full = SkySealSigil.Perfect;
		var pair = new SigilData(new CrystalData(A.Void, A.Order, 80, 2), RiteForm.Seal, false);
		check("天穹残印和不对应的阵图不能干涉死亡射线", !Cast(new(full.Core, RiteForm.Seal, true))
			&& !Cast(new(full.Core, RiteForm.Domain, false)) && Normal(Ray(head)));
		check("虚·律旧封锁印落到头上，也能给核心挂上克制", Cast(pair) && Ready(core) && !Ready(eye));
		Projectile slow = Ray(eye, -Turn, 50);
		check("部件还没传播克制，游离眼的第一束仍按原方向七成转速照常造成伤害",
			slow.active && slow.hostile && slow.damage == 50 && Math.Abs(slow.ai[0] + Turn * 0.7f) < 1e-7f);
		check("旧印只减慢一次，在同刻已适应，再射一束恢复正常", !Ready(core) && Normal(Ray(head)) && !Cast(full));

		system.ClearWorld();
		core = Part(10, NPCID.MoonLordCore);
		check("三项全中后不拦其他首领、手或其他招式", Cast(full) && Normal(Ray(other)) && Normal(Ray(hand))
			&& !new SkySealRay().AppliesToEntity(new Projectile { type = ProjectileID.PhantasmalBolt }, true) && Ready(core));
		new CounterLinkSync().PostUpdateNPCs();
		check("第一束前，头、手、游离眼共享同一个封印", Ready(head) && Ready(hand) && Ready(eye) && !Ready(other));
		Main.netMode = NetmodeID.MultiplayerClient;
		check("客户端不自行决定封印，不消耗本地状态", Normal(Ray(head)) && Ready(core));
		Main.netMode = NetmodeID.SinglePlayer;
		Projectile sealedRay = Ray(head);
		check("星核封住头部死亡射线，在首次判伤前清掉本体和伤害", Gone(sealedRay) && !Ready(core) && !Ready(head) && !Ready(hand) && !Ready(eye));
		Projectile next = Ray(eye);
		check("同刻下一只眼的射线保持原速、原伤害", Normal(next));

		Main.netMode = NetmodeID.MultiplayerClient;
		Main.dedServ = false;
		Projectile peer = Ray(head);
		ProjectileLoader.ReceiveExtraAI(peer, ProjectileLoader.WriteExtraAI(sealedRay));
		check("施法者在第 254 号位，另一端仍能从生成包中消掉射线", Gone(peer));
		var fx = new SkySealFracture();
		int before = FxParticles.Count;
		for (int i = 0; i < 10; i++)
			fx.PostUpdateEverything();
		check("封印合拢时接收端能看到碎光", FxParticles.Count > before);
		peer = Ray(eye);
		ProjectileLoader.ReceiveExtraAI(peer, ProjectileLoader.WriteExtraAI(next));
		check("第二束的生成包不继承封印", Normal(peer));

		Main.netMode = NetmodeID.SinglePlayer;
		Main.dedServ = true;
		system.ClearWorld();
		core = Part(10, NPCID.MoonLordCore);
		var twoOfThree = new SigilData(new CrystalData(A.Order, A.Void, 80, 3, CrystalTrait.None, A.Water), RiteForm.Seal, false);
		bool paired = Cast(twoOfThree);
		Projectile slowed = Ray(head);
		check("旧封锁印即使用星核晶，只对上两项也只能减慢射线", paired && slowed.active && slowed.hostile &&
			Math.Abs(slowed.ai[0] - Turn * SkySealRite.RaySlow) < 1e-7f);
		system.ClearWorld();
		core = Part(10, NPCID.MoonLordCore);
		check("刚起封印就由游离眼发射，仍能整束截断且不会连拦两束",
			Cast(full) && Gone(Ray(eye, -Turn, 50)) && Normal(Ray(head)) && !Cast(full));
	}
}
