using System;
using System.Collections.Generic;
using System.Linq;
using ArcaneResonance.Common;
using Terraria;
using Terraria.ID;
using Terraria.Localization;

namespace ArcaneResonance.Content.Codex
{
	/// <summary>How a keyword is coloured and marked in the page text.</summary>
	public enum CodexKeyKind { Page, Item, Aspect }

	/// <summary>A keyword found in a paragraph: character range and the page it opens.</summary>
	public readonly record struct CodexHit(int Start, int Length, string EntryId);

	/// <summary>
	/// M3-UI: the keyword index of the manual. It is built at run time from the entry titles (Entries.{id}.Title) plus the
	/// alias table below, so the copy team can retitle pages without touching this. A word links to its page only when the
	/// player has that page open (a locked page is never revealed by a highlight).
	/// </summary>
	public static class CodexIndex
	{
		/// <summary>Shortest keyword. One-character words (火, 水...) would light up half the text.</summary>
		public const int MinLength = 2;

		/// <summary>The text blocks of a page that carry keywords (and that search reads on open pages).</summary>
		public static readonly string[] TextKeys = { "Lore", "What", "How", "Obtain" };

		/// <summary>
		/// Extra words per page id (Chinese). Titles are used as they are, except titles with a colon, a dot or brackets,
		/// which cannot appear in a sentence; those pages get their short names here. Ids that do not exist are skipped.
		/// shortcut: English has no alias table, only the titles, add one when the English copy needs it.
		/// </summary>
		private static readonly Dictionary<string, string[]> AliasesZh = new() {
			["guide.prism"] = new[] { "棱镜" },
			["aspects.points"] = new[] { "魔素点", "扫描" },
			["aspects.ring"] = new[] { "连线" },
			["aspects.zones"] = new[] { "乘区", "伤害乘区" },
			["research.desk"] = new[] { "书斋" },
			["arcana.destroyer"] = new[] { "毁灭者", "锈蚀雨" }, // T4-a
			["arcana.prime"] = new[] { "机械骷髅王", "齿轮卡锁" },
			["arcana.twins"] = new[] { "双子魔眼", "激光眼", "魔焰眼", "双镜棱光" }, // T5-a
			["arcana.eclipse"] = new[] { "日食", "蛾魔", "伪日轮" },
			["arcana.pirate"] = new[] { "海雾帷", "飞翔荷兰人", "海盗入侵" }, // T5-b
			["arcana.oldones"] = new[] { "守晶叠阵", "旧日军团", "埃特尼亚水晶" },
			["arcana.tide"] = new[] { "调律长鸣", "走调碎片" },
			["herbs.light"] = new[] { "圣辉兰" }, // T2-D: the title has "与", so not a keyword itself
			["research.n_lightlaw"] = new[] { "光之律" },
			["research.n_shadowdecay"] = new[] { "影之腐" },
			["alchemy.elixir"] = new[] { "秘药" },
			["research.n_grove"] = new[] { "林地之种" }, // T2-B: the title has a colon, so it cannot be a keyword itself
			["research.fragment"] = new[] { "残页" },
			["research.truename"] = new[] { "真名" },
			["research.signature"] = new[] { "签名", "线索" },
			["glyph.assembly"] = new[] { "拼装" },
			["glyph.limits"] = new[] { "弹幕" },
			["glyph.chant"] = new[] { "双诵", "三诵" },
			["glyph.trigger"] = new[] { "子句" },
			["glyph.binding"] = new[] { "装订" },
			["glyph.reactions"] = new[] { "配伍" },
			["alchemy.crystal"] = new[] { "晶体", "晶种" },
			["alchemy.crucible"] = new[] { "粘土坩埚" },
			["alchemy.recipes"] = new[] { "配方" },
			["alchemy.transmute"] = new[] { "嬗变" },
			["alchemy.potions"] = new[] { "药剂" },
			["alchemy.soul_jar"] = new[] { "空魂瓶", "魂印" },
			["herbs.basics"] = new[] { "草药" },
			["rite.overview"] = new[] { "仪式" },
			["rite.candle"] = new[] { "烛台" },
			["rite.diagram"] = new[] { "法阵" },
			["rite.instability"] = new[] { "失衡" },
			["rite.weather_wind"] = new[] { "天象仪式" },
			["rite.rebind"] = new[] { "重装订", "七曜台" },
			["rite.open"] = new[] { "开孔", "十二门" },
			["arcana.overview"] = new[] { "秘印", "秘仪", "克制" },
			["arcana.signature"] = new[] { "阵核" },
			["arcana.slime"] = new[] { "重山印", "史莱姆王" },
			["arcana.eye"] = new[] { "镜光帷幕", "克苏鲁之眼" },
			["arcana.eow"] = new[] { "脉锁链", "世界吞噬怪" },
			["arcana.brain"] = new[] { "真视之眼", "克苏鲁之脑" },
			["arcana.bee"] = new[] { "安眠香云", "蜂王" },
			["arcana.skeletron"] = new[] { "安魂钟", "骷髅王" },
			["arcana.deerclops"] = new[] { "炉心篝火", "鹿角怪" },
			["arcana.wall"] = new[] { "镇渊钉", "血肉之墙" }, // the vanilla name; the pages used to write 血肉墙 (T7)
			["arcana.bloodmoon"] = new[] { "朱月潮汐", "血月" },
			["arcana.goblin"] = new[] { "断途石圈", "哥布林军队" },
			["arcana.burst"] = new[] { "通用爆发" },
			["world.rod"] = new[] { "占卜叉", "灵视护符" },
		};

		// M4 T0 0-16 (plan-review M9): the groups add their own words from OnModLoad (in their CodexData.M4x.cs), so nobody edits the table above.
		private static readonly Dictionary<string, List<string>> registeredAliasesZh = new();

		/// <summary>
		/// Extra Chinese words that link to a page (a new aspect, an item, an arcanum name), added by the group that owns the page. Same rules as the table above:
		/// words under 2 characters or with a colon, a dot or brackets are skipped, a word already taken by another page is skipped. Call before the first page is drawn
		/// (OnModLoad or the group's CodexData method); the index is built once the entry list is complete. An id that is not a page is skipped.
		/// </summary>
		public static void RegisterAlias(string entryId, params string[] zh)
		{
			if (!registeredAliasesZh.TryGetValue(entryId, out List<string> list))
				registeredAliasesZh[entryId] = list = new List<string>();
			list.AddRange(zh);
		}

		private static Dictionary<char, List<(string word, string id)>> byFirst;
		private static string builtFor;

		private static string Key => Language.ActiveCulture.Name + ":" + CodexRegistry.Entries.Count;

		private static bool IsChinese => Language.ActiveCulture.LegacyId == (int)GameCulture.CultureName.Chinese;

		private static bool PlainWord(string w) => w.Length >= MinLength && w.IndexOfAny(new[] { ':', '：', '·', '（', '）', '(', ')', ' ' }) < 0;

		private static void Build()
		{
			var map = new Dictionary<char, List<(string, string)>>();
			var seen = new HashSet<string>();
			void Add(string word, string id)
			{
				if (!PlainWord(word) || !seen.Add(word))
					return;
				if (!map.TryGetValue(word[0], out List<(string, string)> list))
					map[word[0]] = list = new List<(string, string)>();
				list.Add((word, id));
			}
			foreach (CodexEntry e in CodexRegistry.Entries) {
				Add(CodexText.Title(e.Id), e.Id);
				if (IsChinese && AliasesZh.TryGetValue(e.Id, out string[] extra))
					foreach (string a in extra)
						Add(a, e.Id);
				if (IsChinese && registeredAliasesZh.TryGetValue(e.Id, out List<string> more))
					foreach (string a in more)
						Add(a, e.Id);
			}
			foreach (List<(string word, string id)> list in map.Values)
				list.Sort((a, b) => b.word.Length.CompareTo(a.word.Length));
			byFirst = map.ToDictionary(kv => kv.Key, kv => kv.Value);
			builtFor = Key;
		}

		private static void Ensure()
		{
			if (byFirst == null || builtFor != Key)
				Build();
		}

		internal static void Clear()
		{
			byFirst = null;
			builtFor = null;
		}

		/// <summary>
		/// Keywords of <paramref name="text"/>: longest word first, never inside another hit, never the page itself, only pages the
		/// player has open, and each page once per paragraph (the first mention).
		/// </summary>
		public static List<CodexHit> Find(string text, string currentId, Func<string, bool> isOpen)
		{
			var hits = new List<CodexHit>();
			if (string.IsNullOrEmpty(text))
				return hits;
			Ensure();
			var used = new HashSet<string>();
			int i = 0;
			while (i < text.Length) {
				bool found = false;
				if (byFirst.TryGetValue(text[i], out List<(string word, string id)> list)) {
					foreach ((string word, string id) in list) {
						if (id == currentId || used.Contains(id) || !isOpen(id))
							continue;
						if (string.CompareOrdinal(text, i, word, 0, word.Length) != 0)
							continue;
						if (UiDraw.IsWordChar(word[0]) && i > 0 && UiDraw.IsWordChar(text[i - 1]))
							continue;
						int end = i + word.Length;
						if (UiDraw.IsWordChar(word[^1]) && end < text.Length && UiDraw.IsWordChar(text[end]))
							continue;
						hits.Add(new CodexHit(i, word.Length, id));
						used.Add(id);
						i = end;
						found = true;
						break;
					}
				}
				if (!found)
					i++;
			}
			return hits;
		}

		public static CodexKeyKind KindOf(CodexEntry e)
		{
			if (e.Category == "aspects")
				return CodexKeyKind.Aspect;
			return e.ItemTypes.Count > 0 ? CodexKeyKind.Item : CodexKeyKind.Page;
		}

		/// <summary>The one-line card text: Entries.{id}.Brief, or the first sentence of the opening text when the copy has none.</summary>
		public static string Brief(string id)
		{
			string brief = CodexText.Opt($"Entries.{id}.Brief");
			if (!string.IsNullOrWhiteSpace(brief))
				return brief.Trim();
			foreach (string key in new[] { "Lore", "What", "How" }) {
				string s = CodexText.Opt($"Entries.{id}.{key}");
				if (string.IsNullOrWhiteSpace(s))
					continue;
				string first = s.Split('\n').FirstOrDefault(l => l.Trim().Length > 0)?.Trim() ?? "";
				int cut = first.IndexOfAny(new[] { '。', '！', '？', '.', '!', '?' });
				if (cut > 0)
					first = first[..(cut + 1)];
				return first.Length > 60 ? first[..60] + "…" : first;
			}
			return CodexText.Title(id);
		}

		/// <summary>The item picture for a page (first linked item), or -1.</summary>
		public static int IconItem(CodexEntry e)
		{
			if (e.Icon != null) {
				int t = e.Icon();
				if (t > 0)
					return t;
			}
			foreach (Func<int> f in e.ItemTypes) {
				int t = f();
				if (t > 0)
					return t;
			}
			return -1;
		}
	}
}
