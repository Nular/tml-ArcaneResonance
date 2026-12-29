using System;
using System.Linq;
using System.Reflection;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Configs;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Codex;
using ArcaneResonance.Content.Mana;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Visitors;
using ArcaneResonance.Content.Visitors.Curator;
using ArcaneResonance.Content.Visitors.Moth;
using ArcaneResonance.Content.Visitors.Ray;
using ArcaneResonance.Content.World.DiscordTide;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.Utilities;

internal static partial class FirstStepsRegression
{
	private static void Calling(Player p, Action<string, bool> check)
	{
		var smoke = BiomeHerbs.Get("Smokedew");
		var chat = Main.chatMonitor;
		var cfg = ArcaneServerConfig.Instance;
		var env = (AuraSystem.Grid, cfg.Dissonance, cfg.AuraDrain);
		var cell = AuraGrid.CellOfTile(Left, Top);
		bool GardenQuiet() => AuraSystem.GetAura(cell.X, cell.Y) == 400 && AuraSystem.GetDissonance(cell.X, cell.Y) == 0;
		var old = (Main.npc, Main.rand, Main.netMode, Main.dedServ, Main.gameMenu, Main.invasionType, smoke.Herb,
			p.inventory, p.Center, p.dead, NPC.downedMechBoss1, NPC.downedMechBoss2, NPC.downedMechBoss3);
		var ap = p.Arcane();
		var save = new TagCompound();
		ap.SaveData(save);
		var pool = new ManaPoolTE { Position = new Point16(Left + 11, Top), ID = 711 };
		var cases = new (string page, RiteKind kind, int offering, int guest, VisitorMaterial drop, GlyphId glyph)[] {
			("rite.moth", RiteKind.CallMoth, ItemID.Blinkroot, NPCID.BlueSlime, new TwinBud(), GlyphId.Chain),
			("rite.ray", RiteKind.CallRay, ModContent.ItemType<ManaBloomSeeds>(), NPCID.DemonEye, new TideBladder(), GlyphId.Drain),
			("rite.curator", RiteKind.CallCurator, ModContent.ItemType<OffKeyShard>(), NPCID.Zombie, new CarbonLeaf(), GlyphId.Trigger),
		};
		try {
			Main.npc = Enumerable.Range(0, Main.maxNPCs + 1).Select(i => new NPC { whoAmI = i }).ToArray();
			Main.rand = new UnifiedRandom(311);
			Main.netMode = NetmodeID.SinglePlayer;
			Main.dedServ = true;
			Main.gameMenu = p.dead = false;
			Main.invasionType = 0;
			cfg.AuraDrain = cfg.Dissonance = true;
			typeof(AuraSystem).GetProperty("Grid").SetValue(null, AuraGrid.ForWorldSize(Main.maxTilesX, Main.maxTilesY));
			AuraSystem.SetAura(cell.X, cell.Y, 400);
			NPC.downedMechBoss1 = NPC.downedMechBoss2 = NPC.downedMechBoss3 = false;
			smoke.Herb = new BiomeHerbItem(smoke);
			typeof(ModType<Item>).GetProperty("Entity").SetValue(smoke.Herb, new Item(ItemID.Blinkroot));
			typeof(Item).GetProperty("ModItem").SetValue(smoke.Herb.Item, smoke.Herb);
			new CallingRites().OnModLoad();
			ap.Initialize();
			var lamp = StarterRecipes(ModContent.GetInstance<CallingLampItem>()).Single();
			bool first = lamp.Conditions.All(c => c.IsMet());
			ap.Unlock(ResearchIds.DiagramMirror);
			check("一份工作台配方做足两盏唤灵灯，与阵心一同开放", !first && lamp.Conditions.All(c => c.IsMet()) &&
				lamp.createItem.stack == 2 && lamp.requiredTile.Contains(TileID.WorkBenches) &&
				lamp.requiredItem.Select(i => (i.type, i.stack)).SequenceEqual(new[] { ((int)ItemID.StoneBlock, 6), (ItemID.Torch, 1), (ItemID.Gel, 1) }));
			check("花、池、碎片都有能走到的入口，灯与图块可查同一页",
				CodexRegistry.ForTile(ModContent.TileType<CallingLampTile>())?.Id == "rite.calling" &&
				CodexRegistry.ForItem(ModContent.ItemType<CallingLampItem>())?.Id == "rite.calling" &&
				new[] { "herbs.hybrid", "alchemy.mana_pool", "world.discord_tide" }
					.Select((id, i) => CodexRegistry.Get(id).Related.Contains(cases[i].page)).All(x => x));
			check("手持祭品时按实物选客人，拿粉笔仍可用背包",
				CallingRites.Offering(smoke.Herb.Item) == RiteKind.CallMoth &&
				CallingRites.Offering(new Item(ItemID.WhiteTorch)) == null);
			foreach (var (page, kind, offering, guest, drop, glyph) in cases) {
				p.inventory = Enumerable.Range(0, 59).Select(_ => new Item()).ToArray();
				p.inventory[1] = new Item(offering, 1);
				var te = LayOut(page, 8, check);
				p.Center = te.Center;
				var r = RiteRecipes.Get(kind);
				var parts = CodexRiteDiagram.Arrange(r);
				check(page + " 灯在最外两格，奖励页从材料和首领两边都能查",
					parts.First().Link == "rite.calling" && parts.Last().Link == "rite.calling" &&
					CodexRegistry.ForNpc(guest)?.Id == page && CodexRegistry.Get(page).ExampleRite == kind);
				if (kind == RiteKind.CallRay) {
					check("携带种子时指明缺池，离阵心过远也不行", Inspect(te, p).Block == RiteBlock.WrongConditions &&
						!CallingRites.AtSite(kind, te));
					TileEntity.ByID[pool.ID] = pool;
					pool.Position = new Point16(Left + 12, Top);
					check("魔力池按中心算距离，超过 12 格就太远", !CallingRites.AtSite(kind, te));
					pool.Position = new Point16(Left + 11, Top);
				}
				if (kind == RiteKind.CallCurator) {
					check("走调碎片不绕过机械首领进度", Inspect(te, p).Block == RiteBlock.StageLocked);
					NPC.downedMechBoss2 = true;
				}
				var ck = Inspect(te, p);
				check(page + " 空阵核、双灯四印，不等时辰，一件祭品收六秒",
					ck.Recipe == r && ck.Block == RiteBlock.None && !ck.Residual && !r.NeedsCore && ck.Unmirrored == 0 &&
					ck.Chalk == 4 && ck.LeftPedestals == 1 && ck.RightPedestals == 1 && r.DurationTicks == 360 &&
					r.Offerings().Single() == (offering, 1));
				var payment = new RiteBill(r.Offerings());
				var plan = new RitePlan(te, ck, payment);
				var confirm = new RiteConfirmation();
				check(page + " 第一次右键只预览，第二次扣一次，扣完仍按原阵结算",
					!confirm.Confirm(plan, 0, false) && payment.CanPay(p) && confirm.Confirm(plan, 90, false) &&
					payment.TryPay(p) && p.inventory[1].IsAir && plan.Matches(new RitePlan(te, Inspect(te, p, kind), payment).Stamp));
				if (kind == RiteKind.CallRay) {
					TileEntity.ByID.Remove(pool.ID);
					te.Begin(p.whoAmI, ck, payment);
					var refund = te.Settle(r, p, RiteResult.Success);
					check("拆池导致的召唤退款不让同地书斋失去 400 灵气门槛", GardenQuiet());
					check("收阵前池被拆掉，种子原数退回，无额外不谐，不能再领一遍", refund is { Result: RiteResult.Refused, Fraction: 1f, Pollution: 0 } &&
						refund.Value.Refund.Items.Single() == (offering, 1) && te.Settle(r, p, RiteResult.Success) == null && !NPC.AnyNPCs(guest));
					TileEntity.ByID[pool.ID] = pool;
				}
				Main.netMode = NetmodeID.MultiplayerClient;
				check(page + " 客户端不会再刷出一只", r.Resolve(te, p, false) == RiteResult.Refused && !NPC.AnyNPCs(guest));
				Main.netMode = NetmodeID.SinglePlayer;
				te.Begin(p.whoAmI, ck, payment);
				bool startQuiet = GardenQuiet();
				var settlement = te.Settle(r, p, RiteResult.Success);
				bool firstCall = settlement?.Result == RiteResult.Success;
				check(page + " 从起阵到收阵不扣灵气、不增加不谐，也不显示日常四枚", startQuiet &&
					GardenQuiet() && settlement is { Pollution: 0 } && !r.Standalone && !r.DisturbsAura);
				bool refused = r.Resolve(te, p, false) == RiteResult.Refused;
				var npc = Main.npc.Single(n => n.active && n.type == guest);
				check(page + " 只来一位，锁定起阵人，保留双灯和魔力", firstCall && refused &&
					npc.target == p.whoAmI && pool.Stored == 0 && RiteDiagram.ScanParts(Left, Top)[RitePartKind.CallingLamp].Count == 2);
				npc.active = false;
				var fresh = drop.Study(ap);
				check(page + " 捡到材料教字形，材料不用消耗，不重复刷提示",
					fresh.Glyph?.Id == glyph && ap.IsUnlocked(GlyphTable.Get(glyph).ResearchId) && !drop.Study(ap).Any);
			}
			var altar = LayOut("rite.moth", 8, check);
			CursorOfferings(altar, p, check);
			for (int i = 0; i < cases.Length; i++)
				p.inventory[i] = new Item(cases[i].offering, 1);
			var tiles = RiteDiagram.ScanParts(Left, Top);
			RiteCheck Choose(RiteKind selected, bool cycle) => RiteDiagram.CheckParts(altar, p, tiles, ap.IsUnlocked, false, null, selected, cycle);
			check("三件都带时选定祭品优先，Ctrl 切换后要重新确认",
				cases.All(c => Choose(c.kind, false).Recipe.Kind == c.kind) &&
				Choose(RiteKind.CallMoth, true).Recipe.Kind == RiteKind.CallRay && Choose(RiteKind.CallRay, true).Recipe.Kind == RiteKind.CallCurator &&
				Choose(RiteKind.CallCurator, true).Recipe.Kind == RiteKind.CallMoth);
			var stored = new TagCompound();
			ap.SaveData(stored);
			ap.Initialize();
			ap.LoadData(stored);
			check("三个首领的字形和其余研究一起保存", cases.All(c => ap.IsUnlocked(GlyphTable.Get(c.glyph).ResearchId)));
			foreach (var c in cases) {
				ap.Initialize();
				c.drop.Study(ap);
				string manual = c.glyph switch {
					GlyphId.Chain => "glyph.enhance",
					GlyphId.Drain => "glyph.effects2",
					_ => "glyph.trigger",
				};
				var entry = CodexRegistry.Get(manual);
				check(c.page + " 单独从战利品学字即可查用法，图录双向连通", entry.Unlock(p) &&
					entry.Related.Contains(c.page) && CodexRegistry.Get(c.page).Related.Contains(manual));
			}
			ap.Initialize();
			p.Research().Initialize();
			p.GetModPlayer<TrueNamePlayer>().Initialize();
			check("新书从空白开始，签名表里的对象未看见前不列出", TrueNamePanel.Pages(p).Count == 0);
			var transcript = new VisitorChat();
			Main.chatMonitor = transcript;
			TrueNames.SetOnHalfLit(TrueNameNet.OnHalfLit);
			Main.dedServ = false;
			foreach (var c in cases) {
				// The first three observations do not require a kill. The fourth teaches the same lesson as the drop.
				for (int i = 0; i < 3; i++)
					TrueNames.Observe(c.guest, 500 + i);
				bool waiting = !ap.IsUnlocked(GlyphTable.Get(c.glyph).ResearchId);
				TrueNames.Observe(c.guest, 502);
				bool three = TrueNames.Lit(p, c.guest) == 3;
				TrueNames.Observe(c.guest, 503);
				check(c.page + " 没打赢也能从真名学会字形，材料不会再教一次", waiting && three &&
					TrueNames.Lit(p, c.guest) == 4 && ap.IsUnlocked(GlyphTable.Get(c.glyph).ResearchId) &&
					!c.drop.Study(ap).Any && TrueNamePanel.Pages(p).Contains(c.guest) &&
					transcript.Last == FieldStudy.Learned(c.glyph.ToString()) && !transcript.Last.StartsWith("Mods."));
			}
			check("每次领悟只提示一次", transcript.Count == 3);
		}
		finally {
			Main.chatMonitor = chat;
			typeof(AuraSystem).GetProperty("Grid").SetValue(null, env.Grid);
			(cfg.Dissonance, cfg.AuraDrain) = (env.Dissonance, env.AuraDrain);
			TrueNames.SetOnHalfLit(null);
			p.GetModPlayer<TrueNamePlayer>().Initialize();
			ClearSite();
			TileEntity.ByID.Remove(pool.ID);
			ap.Initialize();
			ap.LoadData(save);
			(Main.npc, Main.rand, Main.netMode, Main.dedServ, Main.gameMenu, Main.invasionType, smoke.Herb,
				p.inventory, p.Center, p.dead, NPC.downedMechBoss1, NPC.downedMechBoss2, NPC.downedMechBoss3) = old;
		}
	}

	// Capture the real learning notification without requiring a graphics device and chat font.
	private sealed class VisitorChat : Terraria.GameContent.UI.Chat.IChatMonitor
	{
		public string Last;
		public int Count;

		public void NewText(string message, byte r, byte g, byte b)
		{
			Count++;
			Last = message;
		}

		public void NewTextMultiline(string message, bool force, Microsoft.Xna.Framework.Color c, int widthLimit) => Last = message;
		public void DrawChat(bool writing) { }
		public void Clear() => Count = 0;
		public void Update() { }
		public void Offset(int lines) { }
		public void ResetOffset() { }
		public void OnResolutionChange() { }
	}
}
