using System;
using System.IO;
using System.Linq;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Codex;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

internal static partial class FirstStepsRegression
{
	private static void DeskSite(Action<string, bool> check)
	{
		int size = AuraGrid.CellSize;
		var c = ResearchTableEntity.AuraCell(size - 1, size - 1);
		check("书斋跨灵气边界时取顶行中间格", c == new Point(1, 0)
			&& ResearchTableEntity.AuraCell(size - 2, size) == new Point(0, 1));
		check("书斋选址与二级笔记同在 400 达标", ResearchTableEntity.AuraShortage(399) == 1
			&& ResearchTableEntity.AuraShortage(400) == 0 && ResearchTableEntity.AuraShortage(600) == 0);

		var previous = AuraSystem.Grid;
		int mode = Main.netMode;
		var system = new AuraSystem();
		try {
			Main.netMode = NetmodeID.MultiplayerClient;
			system.ClearWorld();
			using var data = new MemoryStream();
			using var w = new BinaryWriter(data);
			using var r = new BinaryReader(data);
			w.Write((ushort)2);
			w.Write((ushort)1);
			w.Write((short)1);
			w.Write((short)0);
			w.Write((byte)1);
			w.Write((byte)1);
			new AuraGrid(1, 1).WriteCell(w, 0);
			data.Position = 0;
			system.NetReceive(r);
			check("联机选址等区域同步，不能把空网格当成零灵气", !AuraSystem.HasReading(c));
			AuraSystem.HandleRegionSync(r, 0);
			check("已同步的零值和区域外未知值分开", AuraSystem.HasReading(c)
				&& AuraSystem.GetAura(c.X, c.Y) == 0 && !AuraSystem.HasReading(Point.Zero));
			system.ClearWorld();
			data.Position = 0;
			system.NetReceive(r);
			check("同尺寸换世界也重新等区域同步", !AuraSystem.HasReading(c));
		}
		finally {
			system.ClearWorld();
			typeof(AuraSystem).GetProperty("Grid").SetValue(null, previous);
			Main.netMode = mode;
		}
	}

	private static void AfterBoss(Player p, Action<string, bool> check)
	{
		var ap = p.Arcane();
		var cp = p.GetModPlayer<CodexPlayer>();
		var previous = (NPC.downedSlimeKing, NPC.downedBoss1, NPC.downedBoss2, NPC.downedBoss3, Main.hardMode);
		bool PointsTo(string page)
		{
			cp.Refresh();
			return CodexNext.Find(p, out _, out var step) && step.Target(p) == page && cp.IsOpen(page);
		}
		bool Done(string step) => CodexRegistry.Get("guide.route_research").Steps.Single(s => s.Id == step).Done(p);
		void Start()
		{
			ap.Initialize();
			cp.Initialize();
			p.Research().Initialize();
			cp.LastPage = "guide.home";
			NPC.downedSlimeKing = NPC.downedBoss1 = NPC.downedBoss2 = NPC.downedBoss3 = Main.hardMode = false;
			for (int i = 0; i < 12; i++)
				p.inventory[i] = new Item();
			p.inventory[0] = new Item(ModContent.ItemType<ObservationPrism>());
			RecordScans(p, ScanTargets.TileKey(TileID.Torches), ResearchData.Tiles[TileID.Torches], 2);
			cp.RecordTableUse(1);
			ap.Unlock(ResearchIds.NoteHerbs);
		}

		try {
			Start();
			p.inventory[1] = new Item(ModContent.ItemType<MossTonic>());
			check("首杀前拿苔铃滋补剂能读山", PointsTo("research.n_mountain"));
			NPC.downedSlimeKing = true;
			check("史莱姆王后仍能接山", PointsTo("research.n_mountain"));
			NPC.downedSlimeKing = false;
			NPC.downedBoss1 = true;
			check("眼球后保留手中药剂的用途", PointsTo("research.n_mountain"));
			cp.LastPage = "guide.route_research";
			check("主动查研究先去已开放的书斋笔记", PointsTo("research.n_desk"));
			cp.LastPage = "guide.home";
			p.inventory[1] = new Item();
			check("药剂用完后不再抢推荐", PointsTo("research.n_desk"));
			ap.Unlock(A1ResearchIds.NoteDesk);
			check("读完书斋笔记再去物品页", PointsTo("research.desk"));
			p.inventory[1] = new Item(ModContent.ItemType<ResearchDeskItem>());
			p.inventory[2] = new Item(ModContent.ItemType<NoteFragment>());
			check("残页到手未读时仍提示读残页", PointsTo("research.fragment") && !Done("s8"));
			ap.Unlock(A1ResearchIds.FragGlyphsDeep);
			check("读过残页接到刚揭开的二级笔记", PointsTo("research.n_deep") && Done("s8"));
			ap.Unlock(A1ResearchIds.FragBrewing);
			check("先连读两张残页就接到第二张炼成，不退回字形深层", PointsTo("research.n_brewing"));

			Start();
			NPC.downedBoss2 = true;
			check("邪恶首领先倒也先查笔记", PointsTo("research.n_desk"));
			p.inventory[1] = new Item(ModContent.ItemType<FireOrderDraught>());
			check("火律药剂接镜", PointsTo("research.n_mirror"));
			ap.Unlock(ResearchIds.NoteMirror);
			foreach (string id in ResearchData.Notes[ResearchData.NoteIndex(ResearchIds.NoteMirror)].Unlocks)
				ap.Unlock(id);
			check("镜已学会就直接查镜光帷幕", PointsTo("arcana.eye"));
			p.inventory[1] = new Item(ModContent.ItemType<MossTonic>());
			check("已学镜但手里有苔铃滋补剂，仍能查山", PointsTo("research.n_mountain"));
			p.inventory[1] = new Item(ModContent.ItemType<MirrorVeilSigil>());
			check("拿着首印可以查亲手克制", PointsTo("arcana.eye") && Next(p, "guide.route_rite", "s5"));
			p.inventory[1] = new Item();
			check("秘印用完回到书斋", PointsTo("research.n_desk"));

			Start();
			NPC.downedBoss1 = true;
			cp.RecordTableUse(2);
			check("借过书斋仍需自己学习笔记", PointsTo("research.n_desk") && !Done("s7"));
			ap.Unlock(A1ResearchIds.NoteDesk);
			cp.RecordTableUse(1);
			var tag = new TagCompound();
			cp.SaveData(tag);
			cp.Initialize();
			cp.LoadData(tag);
			check("借用书斋记录随角色保存，回普通桌不清除", cp.UsedDesk && cp.UsedTable && Done("s7") && PointsTo("research.fragment"));
			ap.Unlock(A1ResearchIds.FragLey);
			check("只揭开地脉的角色查地脉", PointsTo("research.n_ley"));

			Start();
			NPC.downedBoss3 = true;
			check("跳过眼球和邪恶首领，指向可读的解锁说明", PointsTo("research.notes"));
			Main.hardMode = true;
			ap.Unlock(A1ResearchIds.NoteDesk);
			ap.Unlock(A1ResearchIds.NoteBrewing);
			cp.Refresh();
			check("老角色带二级笔记换世界，不补做书斋和残页", Done("s6") && Done("s7") && Done("s8") && Done("s9"));
		}
		finally {
			(NPC.downedSlimeKing, NPC.downedBoss1, NPC.downedBoss2, NPC.downedBoss3, Main.hardMode) = previous;
		}
	}
}
