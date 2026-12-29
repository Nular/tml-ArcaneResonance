using System;
using System.IO;
using System.Linq;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Content.Codex;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Arcana.Burst;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using static ArcaneResonance.Common.Casting.GlyphId;

internal static partial class FirstStepsRegression
{
	// Offline item ids are vanilla stand-ins. Attach an actual sigil, just as the loader does.
	private static Item TestSigil<T>() where T : SigilItemBase, new()
	{
		var item = new Item(ModContent.ItemType<T>());
		var seal = new T();
		typeof(ModType<Item>).GetProperty("Entity").SetValue(seal, item);
		typeof(Item).GetProperty("ModItem").SetValue(item, seal);
		return item;
	}

	private static void Purpose(Player p, Action<string, bool> check)
	{
		var state = (p.inventory, Main.dedServ, Main.netMode, Main.projectile, NPC.downedAncientCultist, p.selectedItem, Main.npc);
		var cp = p.GetModPlayer<CodexPlayer>();
		var ap = p.Arcane();
		var rp = p.Research();
		CodexStep Step(string id) => CodexRegistry.Get("guide.route_rite").Steps.Single(s => s.Id == id);
		var page = CodexRegistry.Get("guide.route_arcana");
		try {
			p.inventory = Enumerable.Range(0, p.inventory.Length).Select(i => new Item()).ToArray();
			p.selectedItem = 0;
			ap.Initialize();
			rp.Initialize();
			cp.Initialize();
			Main.dedServ = false;
			Main.netMode = NetmodeID.SinglePlayer;
			Main.projectile = Enumerable.Range(0, Main.maxProjectiles + 1).Select(i => new Projectile { whoAmI = i }).ToArray();
			Main.npc = Enumerable.Repeat(new NPC(), Main.maxNPCs + 1).ToArray();
			NPC.downedAncientCultist = false;
			var burst = p.inventory[1] = TestSigil<BurstSigil>();
			cp.Refresh();
			check("同伴给的日常秘印也算第一枚，未施放不算使用", Step("s4").Done(p) && !Step("s5").Done(p)
				&& cp.IsOpen(page.Id) && Step("s5").Target(p) == "arcana.burst" && ap.Unlocked.Count == 0);
			var guide = CodexPanel.BuildBlocks(page, p, cp);
			check("可直接点选背包里的日常秘印，尚未显示的天穹和四柱不占位置", guide.First(b => b.Link != null).Link == "arcana.burst"
				&& guide.All(b => b.Kind != CodexPanel.Kind.Step && b.Link is not ("arcana.skyseal" or "arcana.pillar"))
				&& guide.Where(b => b.Link != null).All(b => cp.IsVisible(b.Link)));

			// A single-use seal can disappear between two inventory scans.
			cp.Initialize();
			var use = new EntitySource_ItemUse_WithAmmo(p, burst, 0);
			burst.ModItem.Shoot(p, use, p.Center, Vector2.UnitX, ProjectileID.Bullet, 60, 7f);
			burst.TurnToAir();
			cp.Refresh();
			check("空地上射出三鸣焰法术也记入图录，不必先见过首领", Main.projectile.Any(q => q.active && q.damage == 60)
				&& Step("s4").Done(p) && Step("s5").Done(p) && cp.IsOpen("arcana.burst")
				&& cp.CastSigils.Count == 1 && rp.Attempts.Count == 0 && rp.OwnCounters.Count == 0);

			var residual = p.inventory[4] = TestSigil<MirrorVeilSigil>();
			((MirrorVeilSigil)residual.ModItem).SetData(new SigilData(MirrorVeilSigil.Perfect.Core, RiteForm.Mirror, true));
			var source = new EntitySource_ItemUse_WithAmmo(p, residual, 0);
			residual.ModItem.Shoot(p, source, p.Center, Vector2.UnitX, ProjectileID.Bullet, 30, 0f);
			cp.RecordSigil(residual);
			check("借来的残印照样记用过，同种再放不会刷记录", cp.CastSigils.Count == 2 && rp.Attempts.Count == 0);
			var save = new TagCompound();
			cp.SaveData(save);
			cp.Initialize();
			cp.LoadData(save);
			check("保存重进后仍按施放顺序列出两种秘印", cp.HasSigil && cp.UsedSigil && cp.CastSigils.SequenceEqual(
				new[] { CodexPlayer.ItemKey(ModContent.ItemType<BurstSigil>()), CodexPlayer.ItemKey(residual.type) }));
			save.GetCompound(CodexPlayer.SaveKey).Remove("casts");
			cp.Initialize();
			cp.LoadData(save);
			check("旧档保留收集记录，不把持有过的印记成用过", cp.HasOwned(residual.type) && !cp.UsedSigil);
			check("治疗和浮空同发能完成试射，插入增强后仍算", CodexPlayer.ObserveBolt(BoltTrial.None, new(Bolt, Heal, Gust), 1) == BoltTrial.Combined
				&& CodexPlayer.ObserveBolt(BoltTrial.None, new(Bolt, Heal, Seek, Gust), 1) == BoltTrial.Combined);
			check("只有一种效果、两种增强或重复字形都不能算两种效果",
				new[] { new SpellChain(Bolt, Seek, Split), new SpellChain(Bolt, Heal, Heal), new SpellChain(Bolt, Light, Area) }
				.All(c => CodexPlayer.ObserveBolt(BoltTrial.None, c, 0) == BoltTrial.Fired));
			foreach (string lang in new[] { "zh-Hans", "en-US" }) {
				string path = Path.Combine(AppContext.BaseDirectory, "../../../../../Localization", lang + "_Mods.ArcaneResonance.Codex.hjson");
				var file = Hjson.HjsonValue.Load(path);
				var layout = file["UI"]["ByUse"];
				var groups = (Hjson.JsonObject)layout["arcana"];
				check(lang + " 用途页没有逐个首领奖励清单，法术链接均有去处", page.Steps.Count == 0
					&& groups.All(kv => CodexRegistry.Get("arcana." + kv.Key) != null)
					&& string.Format((string)file["UI"]["FirstSigil"], "AAA").Contains("AAA")
					&& !((string)file["UI"]["BoltCombined"]).Contains(lang == "zh-Hans" ? "点燃" : "Ignite"));
			}
		}
		finally {
			(p.inventory, Main.dedServ, Main.netMode, Main.projectile, NPC.downedAncientCultist, p.selectedItem, Main.npc) = state;
			cp.Initialize();
			ap.Initialize();
			rp.Initialize();
		}
	}
}
