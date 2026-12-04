using System;
using System.Linq;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Content.Research;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Codex
{
	/// <summary>
	/// The entry table. One partial file per group of categories (CodexData.Guide.cs ...): each has a method that calls
	/// <see cref="CodexRegistry.Add"/> for its pages. Text is in the Codex hjson files, not here.
	/// Entry text keys: Entries.{id}.Title / Lore / What / How / Obtain / Hint (locked pages) / Step.{stepId} (route pages).
	/// </summary>
	public static partial class CodexData
	{
		/// <summary>Display order of the tree. Names: Categories.{id}.Name in the hjson.</summary>
		private static readonly string[] CategoryOrder = {
			"guide", "aspects", "research", "glyph", "alchemy", "herbs", "rite", "arcana", "world", "npc", "settings", "records",
		};

		public static void Register()
		{
			foreach (string cat in CategoryOrder)
				CodexRegistry.AddCategory(cat);

			Guide();
			Aspects();
			ResearchPages();
			Glyphs();
			Alchemy();
			Herbs();
			Rites();
			Arcana();
			World();
			Npcs();
			Settings();
			Records();

			// M3 round 3 (round3-plan 0-10): one file per group so groups never share a file. Each group fills its own method;
			// a page that reads its own hjson calls .TextPrefix("M3X") (see CodexEntry).
			M3A();
			M3B();
			M3C();
			M3D();
			M3E();
			M3F();
			M3G();
			M3ArcanaWithering();
			M3ArcanaRustRain();
			M3ArcanaGearLock();
			M3ArcanaCrystalFork();
			M3ArcanaDomainBasic();
			M3ArcanaTwinPrism();
			M3ArcanaFalseSun();
			M3ArcanaSeaVeil();
			M3ArcanaCrystalGuard();
			M3ArcanaTuneToll();

			// M4 (plan 2.2 0-12): one file per group and per arcanum, all empty in T0, so groups never share a file.
			M4A();
			M4B();
			M4C();
			M4D();
			M4E();
			M4F();
			M4ArcanaSkySeal();
			M4ArcanaPillarResonance();
			M4ArcanaGolem();
			M4ArcanaDuke();
			M4ArcanaEmpress();
			M4ArcanaCultist();
			M4ArcanaPumpkin();
			M4ArcanaFrost();
			M4ArcanaMartian();
			M4ArcanaBasicBind();
			M4ArcanaBasicMirror();
			M4ArcanaBasicAnchor();
			M4ArcanaBasicSummon();

			// M4 T3: lead-ins from the first wave's pages to the other groups' pages (a locked page shows only when an open page mentions it; t2-a/b/c "需集成").
			CodexRegistry.Get("arcana.skyseal")?.See("potions.celestial");
			CodexRegistry.Get("research.whisper")?.See("alchemy.clarity");
			CodexRegistry.Get("research.forbidden")?.See("glyph.forbidden");
			CodexRegistry.Get("arcana.pillar")?.See("glyph.ultimate");

			M5B(); // M5 B: lead-ins to the pages nobody led to
		}

		// ---- short helpers used by the data files ----

		private static CodexEntry E(string id, string category) => CodexRegistry.Add(id, category);

		/// <summary>A research id is done.</summary>
		private static Func<Player, bool> R(string id) => CodexCond.Researched(id);

		private static Func<Player, bool> Any(params Func<Player, bool>[] c) => CodexCond.Any(c);

		private static Func<Player, bool> All(params Func<Player, bool>[] c) => CodexCond.All(c);

		private static Func<Player, bool> Owned<T>() where T : ModItem => CodexCond.Owned<T>();

		private static Func<Player, bool> Owned(int vanillaItem) => CodexCond.Owned(vanillaItem);

		/// <summary>Any research note finished.</summary>
		private static readonly Func<Player, bool> AnyNote = p => ResearchData.Notes.Any(n => p.Arcane().IsUnlocked(n.Id));

		/// <summary>A boss signature clue was read, by any source.</summary>
		private static readonly Func<Player, bool> AnyClue = p => p.Research().Clues.Count > 0;

		/// <summary>A counter was seen working on this NPC type (the codex records it by itself).</summary>
		private static Func<Player, bool> CounterOn(int npcType) =>
			p => p.Research().Counters.Keys.Any(k => k.boss == ScanTargets.NpcKey(npcType));

		private static readonly Func<Player, bool> AnyCounter = p => p.Research().Counters.Count > 0 || p.Research().Attempts.Count > 0;

		/// <summary>Before the Eye / evil boss fight gate of the "Anchor" and "Study" notes.</summary>
		private static readonly Func<bool> EyeOrEvilDown = () => NPC.downedBoss1 || NPC.downedBoss2;

		private static Func<int> ItemNamed(string name) => () => ModContent.TryFind("ArcaneResonance/" + name, out ModItem m) ? m.Type : -1;

		private static Func<int> TileNamed(string name) => () => ModContent.TryFind("ArcaneResonance/" + name, out ModTile m) ? m.Type : -1;
	}
}
