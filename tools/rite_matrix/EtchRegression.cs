using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ArcaneResonance.Common;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Content.Glyphs;
using ArcaneResonance.Content.Hammers;
using ArcaneResonance.Content.Research;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using static ArcaneResonance.Common.Casting.GlyphId;

internal static partial class FirstStepsRegression
{
	private static void Etching(Player player, Action<string, bool> check)
	{
		var old = (Main.npc, Main.dedServ, Main.netMode);
		var ap = player.Arcane();
		// Refreshing a status runs the loader's global hooks, empty in this standalone world.
		var hooks = typeof(BuffLoader).GetFields(BindingFlags.NonPublic | BindingFlags.Static)
			.Where(f => f.Name.StartsWith("Hook") && f.FieldType.IsArray && f.GetValue(null) == null).ToArray();
		try {
			foreach (FieldInfo f in hooks)
				f.SetValue(null, Array.CreateInstance(f.FieldType.GetElementType(), 0));
			Main.dedServ = true;
			Main.netMode = NetmodeID.SinglePlayer;
			Main.npc = Enumerable.Repeat(new NPC { active = false }, Main.maxNPCs + 1).ToArray();
			EtchSystem.Clear();
			NPC Enemy(int index, float x, int life = 100000, int root = -1)
			{
				var n = Main.npc[index] = new NPC { active = true, whoAmI = index, realLife = root, type = NPCID.Zombie,
					lifeMax = life, life = life, width = 16, height = 22, chaseable = true, defense = 30 };
				n.Center = player.MountedCenter + new Vector2(x, 0);
				return n;
			}

			// ---- defense: the runaway stacking that let a short sword hit for five digits ----
			NPC target = Enemy(1, 40);
			ModBuff[] cuts = { ModContent.GetInstance<GlyphShattered>(), ModContent.GetInstance<GlyphReactionCorrode>() };
			foreach (ModBuff cut in cuts)
				target.AddBuff(cut.Type, 600, true);
			for (int tick = 0; tick < 600; tick++)
				for (int i = 0; i < cuts.Length; i++) {
					int slot = i;
					cuts[i].Update(target, ref slot);
				}
			check("碎甲和溃甲挂 10 秒，敌人自身防御一点没少", target.defense == 30);
			var hexes = new GlyphHexNPC();
			var hit = new NPC.HitModifiers();
			hexes.ModifyIncomingHit(target, ref hit);
			bool plain = hit.Defense.Flat == -12;
			var ichor = new NPC.HitModifiers();
			ichor.Defense.Flat -= 15;
			hexes.ModifyIncomingHit(target, ref ichor);
			ArmorBreak.Cut(ref ichor, 15);
			var betsy = new NPC.HitModifiers();
			betsy.Defense.Flat -= 40;
			hexes.ModifyIncomingHit(target, ref betsy);
			check("减防按次结算，与灵液、锈蚀叠满也只有 20，原版更强的诅咒不受影响",
				plain && ichor.Defense.Flat == -20 && betsy.Defense.Flat == -40);
			check("腐朽从 2 点慢慢涨到 10 点封顶", GlyphDecayed.Loss(0) == 2 && GlyphDecayed.Loss(45) == 3 && GlyphDecayed.Loss(99999) == 10);
			for (int i = 0; i < target.buffTime.Length; i++)
				target.buffTime[i] = target.buffType[i] = 0;

			// ---- rules ----
			var stack = new SpellChain(Bolt, Ignite, Etch);
			check("铭痕要有带音的效果才存伤害，同句带引爆就只引爆", EtchRules.Stores(stack)
				&& !EtchRules.Stores(new(Bolt, Etch)) && !EtchRules.Stores(new(Bolt, Heal, Etch)) && !EtchRules.Stores(new(Bolt, Ignite, Etch, Detonate)));
			check("新字形能进句子，预设和存档编码无损", stack.IsValid && new SpellChain(Strike, Detonate, Push).IsValid
				&& SpellChain.FromPacked(stack.Packed).Equals(stack) && SpellCode.Unpack(new SpellCode(stack, 3, 0, true).PackChain(), 0).Chain.Equals(stack));
			check("战锤每个带命中效果的锤面都有自己的音", VigilRules.Faces.Where(f => f != None).All(f => EtchRules.Of(f) != EtchTone.None));
			check("每种双音和弦、三音、四音都有名字", Enumerable.Range(1, 15).Select(i => (EtchTone)i)
				.All(t => EtchRules.ChordKey(t) is null == EtchRules.Voices(t) < 2));

			// ---- stacking and burning ----
			void Wait(int ticks)
			{
				for (int i = 0; i < ticks; i++)
					EtchSystem.Step();
			}
			EtchSystem.Add(target, 120, EtchTone.Flame, DamageClass.Melee);
			EtchSystem.Add(target, 120, EtchTone.Flame, DamageClass.Melee);
			bool once = EtchSystem.On(target).Layers == 1 && EtchSystem.On(target).Stored == 240;
			EtchSystem.Add(target, 120, EtchTone.Frost, DamageClass.Melee);
			check("同一种音连打只加伤害不加层，换一种音立刻多一层", once && EtchSystem.On(target).Layers == 2);
			int life = target.life;
			Wait(EtchRules.BurnTicks * EtchRules.BurnSteps);
			check("没人引爆，360 点痕在 8 秒内烧完，不赚不亏", Math.Abs(life - target.life - 360) <= 6 && EtchSystem.On(target) == null);
			for (int i = 0; i < 40; i++) {
				EtchSystem.Add(target, 1, EtchTone.Flame, DamageClass.Melee);
				Wait(EtchRules.LayerTicks);
			}
			check("连续叠加封顶 10 层", EtchSystem.On(target).Layers == EtchRules.MaxLayers);
			Main.npc[1] = Enemy(1, 40);
			check("敌人消失后槽位给了新敌人，旧痕不会跟过去", EtchSystem.On(Main.npc[1]) == null);

			// ---- bursting ----
			int Burst(NPC n, EtchTone voice, float charge = 1) =>
				EtchSystem.Detonate(n, voice, charge, DamageClass.Melee, player.whoAmI);
			EtchSystem.Clear();
			target = Main.npc[1];
			EtchSystem.Add(target, 1000, EtchTone.Flame, DamageClass.Melee);
			life = target.life;
			int single = Burst(target, EtchTone.Flame);
			check("引爆一次拿走全部痕，再打没有第二次", single == 1020 && life - target.life == 1020 && Burst(target, EtchTone.Flame) == 0);
			EtchSystem.Add(target, 1000, EtchTone.Flame, DamageClass.Melee);
			int chord = Burst(target, EtchTone.Storm, charge: EtchRules.Charge(3));
			check("引爆的字形带来另一种音，凑成和弦，蓄力再加成", Math.Abs(chord - 1000 * 1.02f * 1.1f * 1.36f) <= 1);
			EtchSystem.Clear();
			for (int i = 2; i <= 13; i++)
				Enemy(i, 40 + i * 2);
			EtchSystem.Add(target, 1000, EtchTone.Flame, DamageClass.Melee);
			Burst(target, EtchTone.None);
			int[] hurt = Main.npc.Skip(2).Take(12).Select(n => n.lifeMax - n.life).ToArray();
			check("炎的余波烧到最近 8 个敌人，各受一半", hurt.Count(h => h == 510) == 8 && hurt.Count(h => h == 0) == 4);
			for (int i = 1; i <= 13; i++) {
				Enemy(i, 40 + i * 2);
				EtchSystem.Add(Main.npc[i], 1000, EtchTone.Flame, DamageClass.Melee);
			}
			Wait(1);
			EtchSystem.Clear();
			for (int i = 1; i <= 13; i++)
				EtchSystem.Add(Main.npc[i], 1000, EtchTone.Flame, DamageClass.Melee);
			for (int i = 1; i <= 13; i++)
				Burst(Main.npc[i], EtchTone.None);
			check("十三只敌人同时引爆，每只最多再吃一次余波", Enumerable.Range(1, 13).All(i => Main.npc[i].lifeMax - Main.npc[i].life <= 1020 + 510));

			EtchSystem.Clear();
			for (int i = 1; i <= 13; i++)
				Enemy(i, 40 + i * 2);
			float pool = 13 * 1000;
			for (int i = 1; i <= 13; i++)
				EtchSystem.Add(Main.npc[i], 1000, EtchTone.Blight, DamageClass.Melee);
			for (int round = 0; round < 6; round++) {
				for (int i = 1; i <= 13; i++)
					Burst(Main.npc[i], EtchTone.None);
				float now = Enumerable.Range(1, 13).Sum(i => EtchSystem.On(Main.npc[i])?.Stored ?? 0);
				if (now >= pool) {
					pool = -1;
					break;
				}
				pool = now;
			}
			check("蚀的传染一轮比一轮少，怪群里滚不成雪球", pool is >= 0 and < 1500);

			EtchSystem.Clear();
			NPC dying = Enemy(1, 40, 500), near = Enemy(2, 60);
			for (int i = 3; i <= 13; i++)
				Main.npc[i] = new NPC { active = false };
			EtchSystem.Add(dying, 400, EtchTone.Storm, DamageClass.Melee);
			dying.life = 0;
			dying.active = false;
			Burst(dying, EtchTone.None);
			check("引爆的一击先打死了目标，余波照样扩散", near.life < near.lifeMax);

			EtchSystem.Clear();
			NPC head = Enemy(1, 40), tail = Enemy(2, 80, root: 1);
			EtchSystem.Add(tail, 300, EtchTone.Flame, DamageClass.Melee);
			EtchSystem.Add(head, 300, EtchTone.Flame, DamageClass.Melee);
			check("多节敌人全身共用一份痕，打哪一节都能引爆", EtchSystem.On(head) == EtchSystem.On(tail)
				&& Burst(tail, EtchTone.None) == 612 && EtchSystem.On(head) == null);

			// ---- hammer wiring ----
			HammerMarks(player, Enemy, check);

			// ---- research ----
			var legacy = new TagCompound();
			var known = ap.Research();
			ap.Initialize();
			ap.Unlock(A1ResearchIds.NoteGlyphsDeep);
			ap.SaveData(legacy);
			ap.Initialize();
			ap.LoadData(legacy);
			check("学过字形深层的老角色读档补上铭痕和引爆", ap.IsUnlocked(GlyphResearchIds.Etch) && ap.IsUnlocked(GlyphResearchIds.Detonate));
			ap.Initialize();
			ap.LoadData(new TagCompound());
			check("没学过字形深层的角色不会提前拿到", !ap.IsUnlocked(GlyphResearchIds.Etch));
			foreach (string id in known)
				ap.Unlock(id);
		}
		finally {
			foreach (FieldInfo f in hooks)
				f.SetValue(null, null);
			EtchSystem.Clear();
			(Main.npc, Main.dedServ, Main.netMode) = old;
		}
	}

	private static List<string> Research(this ArcanePlayer ap)
	{
		var tag = new TagCompound();
		ap.SaveData(tag);
		return tag.GetCompound(ArcanePlayer.SaveKey).GetList<string>("research").ToList();
	}

	// Drives the real hit callbacks with a hand-made contact: the swing geometry has its own regression.
	private static void HammerMarks(Player player, Func<int, float, int, int, NPC> enemy, Action<string, bool> check)
	{
		const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
		var contactType = typeof(VigilSwing).GetNestedType("ContactHit", BindingFlags.NonPublic);
		float direct = 0;
		VigilSwing Swing()
		{
			var swing = new VigilSwing();
			var proj = new Projectile { owner = player.whoAmI, active = true };
			typeof(ModType<Projectile>).GetProperty("Entity").SetValue(swing, proj);
			swing.SetDefaults();
			return swing;
		}
		int Hit(NPC n, GlyphId face, GlyphId grip, bool slam, int charge, int dealt)
		{
			VigilSwing swing = Swing();
			void Set(string name, object value) => typeof(VigilSwing).GetField(name, Any).SetValue(swing, value);
			Set("motion", new VigilMotion(slam, slam ? 54 : 36));
			Set("face", face);
			Set("grip", grip);
			Set("charge", charge);
			Set("struck", true);
			object contacts = typeof(VigilSwing).GetField("contacts", Any).GetValue(swing);
			object contact = Activator.CreateInstance(contactType, VigilRules.Body(n), 1f, false, true, n.Center);
			contacts.GetType().GetMethod("Add").Invoke(contacts, new[] { (object)n.whoAmI, contact });
			var modifiers = new NPC.HitModifiers();
			swing.ModifyHitNPC(n, ref modifiers);
			direct = modifiers.FinalDamage.ApplyTo(100);
			int life = n.life;
			swing.OnHitNPC(n, default, dealt);
			return life - n.life;
		}
		EtchSystem.Clear();
		NPC foe = enemy(1, 40, 100000, -1);
		Main.npc[2] = new NPC { active = false };
		int nothing = Hit(foe, Ignite, Etch, false, 0, 700);
		check("铭痕握柄的轻击直伤打七折，存下完整伤害的一半", nothing == 0 && MathF.Abs(direct - 70) < 0.01f
			&& MathF.Abs(EtchSystem.On(foe).Stored - 500) < 0.1f);
		Hit(foe, None, Etch, false, 0, 700);
		check("正面没有元素时不扣伤害也不叠痕", direct == 100 && MathF.Abs(EtchSystem.On(foe).Stored - 500) < 0.1f);
		int burst = Hit(foe, Push, Etch, true, 2, 900);
		check("右键蓄两环引爆，重击本身不减伤，背面的音加入和弦", direct == 100
			&& Math.Abs(burst - 500 * 1.02f * 1.1f * 1.24f) <= 1 && EtchSystem.On(foe) == null);
		Hit(foe, Ignite, Etch, false, 0, 700);
		check("换成别的握柄，重击不会引爆", Hit(foe, Push, Heavy, true, 2, 900) == 0 && EtchSystem.On(foe) != null);
		EtchSystem.Clear();
		NPC boss = enemy(1, 40, 10000, -1);
		EtchSystem.Add(boss, 5000, EtchTone.Flame, DamageClass.Melee);
		NPC neighbour = enemy(2, 64, 5000, -1);
		int bossBurst = Hit(boss, Push, Etch, true, 3, 600);
		check("战锤重击全额引爆首领铭痕，邻敌也可承受超过 10% 生命的余波",
			Math.Abs(bossBurst - 5000 * 1.02f * 1.1f * 1.36f) <= 1 && EtchSystem.On(boss) == null
			&& neighbour.lifeMax - neighbour.life > neighbour.lifeMax / 10);

		NPC vaporSource = enemy(1, 40, 5000, -1);
		NPC vaporTarget = enemy(2, 64, 5000, -1);
		NPC sourceSegment = enemy(3, 48, 5000, 1);
		NPC targetSegment = enemy(4, 72, 5000, 2);
		vaporTarget.defense = 0;
		VigilSwing vaporSwing = Swing();
		var contacts = (HashSet<int>)typeof(VigilSwing).GetField("bodies", Any).GetValue(vaporSwing);
		contacts.Add(vaporSource.whoAmI);
		contacts.Add(vaporTarget.whoAmI);
		MethodInfo queue = typeof(VigilSwing).GetMethod("QueueSplash", Any);
		queue.Invoke(vaporSwing, new object[] { vaporSource, 2000 });
		queue.Invoke(vaporSwing, new object[] { vaporSource, 2000 });
		vaporSwing.OnKill(0);
		check("蒸发可追加在已被锤头打中的邻敌上，同身体只吃一次余波，触发源整身不吃",
			vaporTarget.lifeMax - vaporTarget.life == 600 && targetSegment.life == targetSegment.lifeMax
			&& vaporSource.life == vaporSource.lifeMax && sourceSegment.life == sourceSegment.lifeMax);
	}
}
