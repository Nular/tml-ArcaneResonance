using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Save;
using ArcaneResonance.Content.Codex;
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
	private static void Vigil(Player p, Action<string, bool> check)
	{
		var h = ModContent.GetInstance<VigilHammer>();
		p.Arcane().Initialize();
		check("战锤配方对新角色开放，物品直达图录", CodexRegistry.ForItem(ItemID.PaladinsHammer)?.Id == "glyph.hammer"
			&& p.GetModPlayer<CodexPlayer>().IsOpen("glyph.hammer"));
		check("新锤初始刻字可用，不能偷用未学的字", h.Read(0, p) == Ignite && h.Read(1, p) == Push
			&& h.Read(2, p) == None && !VigilRules.CanWrite(h.Marks, h.Marks.Replace(1, Freeze), 1, p));
		var codex = p.GetModPlayer<CodexPlayer>();
		codex.Refresh();
		bool secret = !codex.IsOpen("glyph.vigil");
		p.Arcane().Scanned.Add(ScanTargets.NpcKey(NPCID.Paladin));
		codex.Refresh();
		check("照过圣骑士才读到守门人的手记，不影响战锤的获得", secret && codex.IsOpen("glyph.vigil"));
		var borrowed = new Carving(Freeze, (GlyphId)213, Heavy);
		check("借锤未学字逐格停用，可保留未知值并修改其他格", VigilRules.Read(borrowed, 0, 8, p) == None
			&& VigilRules.Read(borrowed, 1, 8, p) == None && VigilRules.Read(borrowed, 2, 8, p) == None
			&& VigilRules.CanWrite(borrowed, borrowed.Replace(0, Push), 1, p)
			&& !VigilRules.CanWrite(Carving.Starter, borrowed, 8, p));
		p.Arcane().Unlock(GlyphTable.Get(Freeze).ResearchId);
		p.Arcane().Unlock(GlyphTable.Get(Heavy).ResearchId);
		check("学会后原字生效，握柄同时要求武器阶数", VigilRules.Read(borrowed, 0, 1, p) == Freeze
			&& VigilRules.Read(borrowed, 2, 1, p) == None && VigilRules.Read(borrowed, 2, 2, p) == Heavy);
		check("重只能放握柄，效果只能刻在锤面，范围和顿按阶开放", !VigilRules.Fits(Heavy, 1, 8)
			&& !VigilRules.Fits(Soak, 2, 8) && !VigilRules.Fits(Area, 2, 3) && VigilRules.Fits(Area, 2, 4)
			&& !VigilRules.Fits(Pause, 2, 5) && VigilRules.Fits(Pause, 2, 6));
		var edit = new VigilNet.Edit(0, h.Serial, h.Revision, 1, h.Marks.Replace(1, Freeze));
		check("刻字请求核对实例和版本，不能顺便升阶", VigilNet.Valid(h, edit, p, false)
			&& !VigilNet.Valid(h, edit with { Serial = 42 + h.Serial }, p, false)
			&& !VigilNet.Valid(h, edit with { Revision = 1 }, p, false)
			&& !VigilNet.Valid(h, edit with { Tier = 2 }, p, true));
		var saved = new VigilHammer { Tier = 7, Revision = 17, Marks = borrowed };
		bool Same(VigilHammer copy) => copy.Tier == 7 && copy.Revision == 17 && copy.Serial == saved.Serial && copy.Marks == borrowed;
		var tag = new TagCompound();
		saved.SaveData(tag);
		var loaded = new VigilHammer();
		loaded.LoadData(tag);
		check("保存和读档完整保留三格原始值、版本与锻造阶数", Same(loaded));
		using var wire = new MemoryStream();
		saved.NetSend(new BinaryWriter(wire));
		wire.Position = 0;
		var synced = new VigilHammer();
		synced.NetReceive(new BinaryReader(wire));
		check("网络收发逐格一致，未知字不会挤掉相邻刻字", Same(synced) && wire.Position == wire.Length);
		tag.GetCompound("data")["tier"] = (byte)254;
		loaded.LoadData(tag);
		check("越界档位夹到合法范围，保留刻字", loaded.Tier == 8 && loaded.Marks == borrowed);

		static Item Stack(int type, int count) => new Item { type = type, stack = count };
		Item[] bag = { Stack(ItemID.GoldBar, 3), Stack(ItemID.PlatinumBar, 1), Stack(ItemID.FallenStar, 1) };
		var changed = new List<int>();
		check("旧世界或回退升阶不扣材料", !VigilRules.Pay(bag, 1, 2, 1, changed) && !VigilRules.Pay(bag, 2, 2, 2, changed)
			&& !VigilRules.Pay(bag, 3, 1, 3, changed) && changed.Count == 0 && bag[0].stack == 3);
		check("金铂混付一次，重复确认不再扣", VigilRules.Pay(bag, 1, 2, 2, changed)
			&& bag.All(i => i.IsAir) && changed.SequenceEqual(new[] { 0, 1, 2 }) && !VigilRules.Pay(bag, 2, 2, 2, changed));
		bag = new[] { Stack(ItemID.Bone, 13), Stack(ItemID.HallowedBar, 3) };
		check("缺第二种材料不会先吞骨头", !VigilRules.Pay(bag, 1, 6, 6, new()) && bag[0].stack == 13);
		bag[1].stack = 4;
		check("跨五阶只付第六阶价格", VigilRules.Pay(bag, 1, 6, 6, new()) && bag[0].stack == 1 && bag[1].IsAir);

		bool correct = true;
		foreach (int damage in VigilRules.Damage)
			foreach (var (grip, weight) in new[] { (None, 100), (Heavy, 125), (Haste, 90) })
				foreach (int speed in new[] { 75, 100, 115, 125, 150, 200, 300, 600 })
					foreach (bool slam in new[] { false, true }) {
						int ticks = Math.Max(VigilMotion.MinDuration, ((slam ? 54 : 36) * weight * 2 + speed) / (2 * speed));
						int power = (damage * weight * (slam ? 140 : 100) + 5000) / 10000;
						correct &= VigilRules.Duration(slam, grip, speed / 100f) == ticks && VigilRules.Power(damage, slam, grip) == power;
					}
		check("八阶三种握柄八档攻速双动作，与整数试算逐项一致", correct);
		check("素柄 200% 攻速横挥 18 刻、重砸 27 刻，继续提速仍有收益",
			VigilRules.Duration(false, None, 2f) == 18 && VigilRules.Duration(true, None, 2f) == 27
			&& VigilRules.Duration(false, None, 2.5f) == 14 && VigilRules.Duration(true, None, 2.5f) == 22);
		check("最短周期仍含瞄准、接触和顿击后收招", new[] { false, true }.All(slam => {
			var fastest = new VigilMotion(slam, VigilRules.Duration(slam, None, 6f));
			return fastest.Duration == VigilMotion.MinDuration && fastest.AimLockTick >= 0 && fastest.AimLockTick < fastest.Start
				&& fastest.End - fastest.Start >= 2 && fastest.End + 2 < fastest.Duration;
		}));
		var sweep = new VigilMotion(false, 36);
		var slamMotion = new VigilMotion(true, 54);
		check("挥锤仅在接触段判伤", sweep.Start == 9 && sweep.End == 16 && slamMotion.Start == 21 && slamMotion.End == 27
			&& !sweep.Active(8) && sweep.Active(9) && sweep.Active(15) && !sweep.Active(16));
		bool Hits(VigilMotion m, Rectangle box, float aim, int facing, float g) =>
			Enumerable.Range(0, 101).Any(i => VigilMotion.DistanceSquared(m.Offset(m.Start + i / 100f * (m.End - m.Start),
				aim, facing, g, VigilRules.Reach(1, None)), box) <= VigilMotion.Radius * VigilMotion.Radius);
		check("横挥覆盖贴身与锤尖，不误伤身后或远敌", Hits(sweep, new(10, -30, 18, 40), 0, 1, 1)
			&& Hits(sweep, new(82, -8, 4, 16), 0, 1, 1) && !Hits(sweep, new(-64, -20, 16, 40), 0, 1, 1)
			&& !Hits(sweep, new(91, -12, 40, 24), 0, 1, 1));
		check("重砸能打飞敌，左向和倒重力仍指向准星", Hits(slamMotion, new(-9, -53, 18, 13), -MathHelper.PiOver2, 1, 1)
			&& Hits(slamMotion, new(-54, -6, 14, 12), MathHelper.Pi, -1, 1)
			&& Hits(slamMotion, new(-9, 40, 18, 13), MathHelper.PiOver2, 1, -1));
		VigilMotion.Contact Surface(float y1, float y2, bool half = false, bool platform = false, bool drop = false, float g = 1,
			SlopeType slope = SlopeType.Solid) => VigilMotion.Surface(y1, y2, 32, 5, slope, half, platform, drop, g);
		check("墙、地、半砖、斜面与倒重力", Surface(35, 35) == VigilMotion.Contact.Wall && Surface(31, 33) == VigilMotion.Contact.Floor
			&& Surface(36, 38, true) == VigilMotion.Contact.Air && Surface(39, 41, true) == VigilMotion.Contact.Floor
			&& Surface(36, 38, slope: SlopeType.SlopeDownRight) == VigilMotion.Contact.Floor
			&& Surface(49, 47, g: -1) == VigilMotion.Contact.Floor);
		check("平台上方能叩地，从下穿过或按下不会敲钟", Surface(31, 33, platform: true) == VigilMotion.Contact.Floor
			&& Surface(34, 33, platform: true) == VigilMotion.Contact.Air && Surface(31, 33, platform: true, drop: true) == VigilMotion.Contact.Air);
		check("背后十格含边界，前方和过远目标排除", VigilRules.Behind(Vector2.Zero, 1, new(-160, 0), VigilRules.GuardRange(None, 0, 1))
			&& !VigilRules.Behind(Vector2.Zero, 1, new(-160, 1), 160) && !VigilRules.Behind(Vector2.Zero, -1, new(-1, 0), 160));
		var ward = p.GetModPlayer<VigilPlayer>();
		p.hostile = false;
		p.active = true;
		p.dead = false;
		ward.Protect();
		p.Limits().ResetEffects();
		p.noKnockback = false;
		ward.PostUpdateEquips();
		check("护佑给免击退和减伤，并锁住受护者", p.noKnockback && Math.Abs(p.Limits().DamageReductionNow - 0.08f) < 0.0001f
			&& !VigilPlayer.Eligible(p));
		for (int i = 0; i < 179; i++) ward.PostUpdate();
		check("基础护佑最后一刻仍保留金盾", ward.Guard == 1 && ward.Braced);
		ward.PostUpdate();
		check("护佑结束仍有冷却", ward.Guard == 0 && !ward.Braced && ward.Cooldown == 120 && !VigilPlayer.Eligible(p));
		for (int i = 0; i < 120; i++) ward.PostUpdate();
		check("受护者五秒后可再受护", VigilPlayer.Eligible(p));
		p.hostile = true;
		check("PvP 不参与护佑", !VigilPlayer.Eligible(p));
		p.hostile = false;
		var fire = new SpellChain(Touch, Ignite);
		check("先有潮湿再点燃才溅射，冰冻优先且只消耗一次", GlyphImpact.Wet(false, fire) == GlyphImpact.WetCombo.None
			&& GlyphImpact.Wet(true, fire) == GlyphImpact.WetCombo.Splash
			&& GlyphImpact.Wet(true, new(Bolt, Ignite, Freeze)) == GlyphImpact.WetCombo.Freeze
			&& GlyphImpact.Wet(true, new(Bolt, Frost)) == GlyphImpact.WetCombo.Freeze);
		check("书锤共用碎冰，不能从本击凭空获得加伤", GlyphImpact.BreakIce(true, new(Touch, Push))
			&& GlyphImpact.BreakIce(true, new(Bolt, Push)) && !GlyphImpact.BreakIce(false, new(Bolt, Freeze, Push))
			&& !GlyphImpact.BreakIce(true, new(Bolt, Pull)));
		VigilField(p, h, check);
		foreach (string lang in new[] { "zh-Hans", "en-US" }) {
			string root = Path.Combine(AppContext.BaseDirectory, "../../../../../Localization", lang);
			var texts = Hjson.HjsonValue.Load(Path.Combine(root, "Mods.ArcaneResonance.Vigil.hjson"));
			var mod = Hjson.HjsonValue.Load(Path.Combine(root, "Mods.ArcaneResonance.hjson"));
			check(lang + " 战锤等级、形态、强化说明齐全，提示可分行显示左右键",
				Enumerable.Range(2, 7).All(i => !string.IsNullOrWhiteSpace((string)texts["Tier" + i]))
				&& VigilRules.Forms.Where(id => id != None).All(id => !string.IsNullOrWhiteSpace((string)texts["Form" + id]))
				&& VigilRules.Mods.Where(id => id != None).All(id => !string.IsNullOrWhiteSpace((string)texts["Mod" + id]))
				&& string.Format((string)texts["Loadout"], 7, "Bolt", "Touch", "Heavy").Split('\n') is [_, var left, var right]
				&& left.Contains("Bolt") && right.Contains("Touch"));
			check(lang + " 刻字页有说明、物品留短引语、武器名与弹幕同名",
				VigilRules.Grips.Concat(VigilRules.Faces).All(id => !string.IsNullOrEmpty((string)texts["Effect" + id]))
				&& new[] { "History", "HistoryIron", "HistoryGold" }.All(key => !string.IsNullOrWhiteSpace((string)texts[key]))
				&& (string)mod["Items"]["VigilHammer"]["DisplayName"] == (string)mod["Projectiles"]["VigilSwing.DisplayName"]);
		}
	}

	private static void VigilField(Player p, VigilHammer hammer, Action<string, bool> check)
	{
		// Exercise the real per-tick projectile on the matrix's tile grid. The loader normally supplies
		// the item's ModItem link and calls OnHitNPC on each accepted hit. No graphics device is needed.
		var old = (Main.npc, Main.dedServ, Main.mouseX, Main.mouseY, Main.screenPosition, Main.hardMode,
			Main.bloodMoon, Main.eclipse, Main.pumpkinMoon, Main.snowMoon, Main.invasionType);
		var before = p.inventory;
		var players = Main.player;
		var input = (Main.playerInventory, Main.mouseRightRelease);
		Tile floor = Main.tile[120, 76], bench = Main.tile[123, 73];
		bool solid = Main.tileSolid[TileID.Stone];
		try {
			Main.dedServ = true;
			Main.bloodMoon = Main.eclipse = Main.pumpkinMoon = Main.snowMoon = false;
			Main.invasionType = 0;
			Main.screenPosition = Vector2.Zero;
			p.Center = new Vector2(120 * 16 + 8, 76 * 16 - 21);
			p.gravDir = 1;
			p.team = 0;
			p.itemAnimation = p.selectedItem = 0;
			p.inventory = Enumerable.Range(0, 59).Select(_ => new Item()).ToArray();
			p.inventory[0] = hammer.Item;
			typeof(Item).GetProperty("ModItem").SetValue(hammer.Item, hammer);
			hammer.Marks = new(None, None, None);
			hammer.Item.prefix = 25;
			var state = p.GetModPlayer<VigilPlayer>();
			state.OnEnterWorld();

			void Clear() => Main.npc = Enumerable.Repeat(new NPC { active = false }, Main.maxNPCs + 1).ToArray();
			NPC Enemy(int index, float x, float y, int root = -1)
			{
				var n = Main.npc[index] = new NPC { active = true, whoAmI = index, realLife = root, type = NPCID.Zombie,
					lifeMax = 600, life = 600, width = 14, height = 20, chaseable = true };
				n.Center = p.MountedCenter + new Vector2(x, y);
				return n;
			}
			List<int> Strike(bool heavy, int x, int y)
			{
				var swing = new VigilSwing();
				var proj = new Projectile { owner = p.whoAmI, active = true };
				typeof(ModType<Projectile>).GetProperty("Entity").SetValue(swing, proj);
				swing.SetDefaults();
				proj.ai[1] = heavy ? -54 : 36;
				proj.ai[2] = 1;
				Main.mouseX = (int)p.MountedCenter.X + x;
				Main.mouseY = (int)p.MountedCenter.Y + y;
				List<int> hits = new();
				for (int tick = 0; tick < (heavy ? 53 : 35); tick++) {
					swing.AI();
					if (swing.CanDamage() != true)
						continue;
					foreach (NPC n in Main.ActiveNPCs)
						if (swing.CanHitNPC(n) != false) {
							hits.Add(n.whoAmI);
							swing.OnHitNPC(n, default, 10);
						}
				}
				return hits;
			}

			Clear();
			Enemy(7, 18, -16);
			Enemy(4, 26, -17, 7);
			Enemy(3, 39, -8);
			Enemy(2, 42, 8);
			Enemy(1, 38, 21);
			var sweep = Strike(false, 60, 0);
			check("横挥扫遍四只敌人，同体不同节只算一个，每挥只攒一层余音",
				sweep.Count == 4 && sweep.Contains(7) != sweep.Contains(4) && sweep.Contains(1) && state.Stacks == 1);
			Clear();
			check("实际重砸挥空仍保留余音", Strike(true, 0, -60).Count == 0 && state.Echo == 180);
			Enemy(8, 0, -49);
			Enemy(2, 0, -57);
			check("重砸穿过两只飞敌并立即护住本人", Strike(true, 0, -60).Order().SequenceEqual(new[] { 2, 8 })
				&& state.Guard == 180 && state.Echo == 0);
			Clear();
			state.Strike(hammer, false, None, 1, p.Center, false);
			Enemy(3, 43, 0);
			check("护佑冷却时仍能消耗余音打出重击", Strike(true, 60, 0).Count == 1 && state.Echo == 0);
			state.Strike(hammer, false, None, 1, p.Center, false);
			state.Guard = state.Cooldown = 0;
			Clear();
			floor.HasTile = true;
			floor.TileType = TileID.Stone;
			Main.tileSolid[TileID.Stone] = true;
			check("站在单格边缘，锤头挥进坑里不能敲钟", Strike(true, 0, 60).Count == 0 && state.Guard == 0 && state.Echo == 180);
			for (int col = 121; col <= 125; col++) {
				Tile tile = Main.tile[col, 76];
				tile.HasTile = true;
				tile.TileType = TileID.Stone;
			}
			check("实际叩地护人，无目标也不破坏方块", Strike(true, 0, 60).Count == 0 && state.Guard == 180
				&& state.Echo == 0 && floor.HasTile && floor.TileType == TileID.Stone);
			state.Guard = state.Cooldown = 0;
			state.Strike(hammer, false, None, 1, p.Center, false);
			state.Strike(hammer, true, Pause, 1, p.Center, true);
			for (int i = 0; i < 29; i++) state.PostUpdate();
			check("顿握柄先消耗余音，前 29 刻不提前保护", state.Echo == 0 && state.Delay == 1 && state.Guard == 0);
			state.PostUpdate();
			check("顿握柄半秒后按落点发放一次护佑", state.Delay == 0 && state.Guard == 180);

			// Place two teammates in the ward and a third ahead of the hammer.
			Main.player = Enumerable.Repeat(new Player { active = false }, Main.maxPlayers + 1).ToArray();
			Main.player[p.whoAmI] = p;
			VigilPlayer Mate(int id, int x)
			{
				var q = Main.player[id] = new Player { active = true, whoAmI = id, team = 1, Center = p.Center + new Vector2(x, 0) };
				var other = new VigilPlayer();
				var parts = new ModPlayer[state.Index + 1];
				parts[state.Index] = other;
				typeof(Player).GetField("modPlayers", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic |
					System.Reflection.BindingFlags.Public).SetValue(q, parts);
				typeof(ModType<Player>).GetProperty("Entity").SetValue(other, q);
				return other;
			}
			p.team = 1;
			var close = Mate(11, -48);
			var far = Mate(12, -160);
			var front = Mate(13, 218);
			var beyond = Mate(14, 226);
			var stranger = Mate(15, -45);
			stranger.Player.team = 2;
			var hostile = Mate(16, -50);
			hostile.Player.hostile = true;
			state.Strike(hammer, false, None, 1, p.Center, false);
			state.Strike(hammer, true, None, 1, p.Center, false);
			check("本人冷却中，仍能护住身后范围内的队友", close.Guard == 180 && far.Guard == 180 && front.Guard == 0 && state.Echo == 0);
			state.Strike(hammer, false, None, 1, p.Center, false);
			state.Strike(hammer, true, None, 1, p.Center, false, 2);
			check("蓄力敲钟覆盖前方队友，已有护佑不重复刷新", far.Guard == 180 && front.Guard == 210 && state.Echo == 0);
			check("14 格蓄力范围外、不同队和 PvP 玩家不受护", beyond.Guard == 0 && stranger.Guard == 0 && hostile.Guard == 0);
			VigilBlock(far, front, check);
			state.Strike(hammer, false, None, 1, p.Center, false);
			p.selectedItem = 1;
			state.PostUpdate();
			p.selectedItem = 0;
			check("切出手持战锤清余音，护佑冷却保持", state.Echo == 0 && state.Cooldown > 0);
			typeof(ModType).GetProperty("Mod").SetValue(hammer, ModContent.GetInstance<global::ArcaneResonance.ArcaneResonance>());
			var tips = new List<TooltipLine>();
			hammer.ModifyTooltips(tips);
			check("动态锤面说明只保留刻字和守门人短引语", tips.Select(t => t.Name).SequenceEqual(new[] { "Carving", "History" }));
			VigilInputs(p, hammer, check);
			VigilForms(p, hammer, check);
			Clear();
			Main.hardMode = true;
			bench.HasTile = true;
			bench.TileType = TileID.Anvils;
			var v1 = new TagCompound();
			ArcaneSave.Write(v1, "data", 1, t => {
				t["marks"] = new byte[] { (byte)Freeze, (byte)Push, (byte)Heavy };
				t["tier"] = (byte)3;
				t["rev"] = 3;
				t["serial"] = 117L;
			});
			hammer.LoadData(v1);
			Carving pattern = new(Freeze, Push, Heavy, Bolt, Foot, Seek, Delay);
			var carve = new VigilNet.Edit(0, hammer.Serial, hammer.Revision, 3, pattern);
			check("旧锤读档后补刻两面，服务器拒绝不兼容的强化，允许保留原有效果与握柄",
				!VigilNet.Apply(p, carve with { Marks = pattern with { BackMod = Split } }, new())
				&& hammer.Marks == new Carving(Freeze, Push, Heavy) && hammer.Revision == 3
				&& VigilNet.Apply(p, carve, new()) && hammer.Marks == pattern && hammer.Revision == 4);
			p.inventory[1] = new Item { type = ItemID.CobaltBar, stack = 6 };
			p.inventory[2] = new Item { type = ItemID.PalladiumBar, stack = 4 };
			var buy = new VigilNet.Edit(0, hammer.Serial, hammer.Revision, 4, hammer.Marks);
			var changed = new List<int>();
			Main.bloodMoon = true;
			check("血月期间也能在铁砧前原位升阶", VigilNet.Apply(p, buy, changed) && hammer.Tier == 4);
			Main.bloodMoon = false;
			check("升阶保留词缀和刻字，重发不重复扣料",
				!VigilNet.Apply(p, buy, changed) && p.inventory[1].IsAir && p.inventory[2].stack == 2
				&& hammer.Tier == 4 && hammer.Item.prefix == 25 && hammer.Marks == buy.Marks && hammer.Revision == buy.Revision + 1);
			hammer.Tier = 3;
			hammer.Revision = buy.Revision;
			p.inventory[1] = new Item { type = ItemID.CobaltBar, stack = 12 };
			check("客户端回执保留等候时捡到的材料，迟到的重复包不再扣", VigilNet.Mirror(p, buy)
				&& !VigilNet.Mirror(p, buy) && p.inventory[1].stack == 4 && p.inventory[2].stack == 2 && hammer.Tier == 4
				&& hammer.Marks == pattern && hammer.Serial == 117L);
		}
		finally {
			p.inventory = before;
			Main.player = players;
			(Main.playerInventory, Main.mouseRightRelease) = input;
			for (int col = 120; col <= 125; col++)
				Main.tile[col, 76].ClearEverything();
			Main.tileSolid[TileID.Stone] = solid;
			bench.ClearEverything();
			(Main.npc, Main.dedServ, Main.mouseX, Main.mouseY, Main.screenPosition, Main.hardMode,
				Main.bloodMoon, Main.eclipse, Main.pumpkinMoon, Main.snowMoon, Main.invasionType) = old;
		}
	}
}
