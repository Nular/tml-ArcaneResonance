using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Research;
using Terraria;
using Terraria.ID;

namespace ArcaneResonance.Content.Research
{
	/// <summary>
	/// One fixed research note (chosen-design 3.1: M1 uses fixed notes).
	/// <see cref="Cost"/> is the base cost of a solved note. Placed hexes are reusable.
	/// <see cref="Anchors"/> are (cell index, aspect) fixed on the board; <see cref="Blocked"/> cells cannot be used.
	/// </summary>
	public sealed record ResearchNote(
		string Id,
		string TextKey,
		(int aspect, int amount)[] Cost,
		string[] Unlocks,
		string[] Requires,
		(int cell, int aspect)[] Anchors,
		int[] Blocked,
		System.Func<bool> WorldGate = null,
		string WorldGateKey = null)
	{
		/// <summary>
		/// Notes required first (by id) and, when set, a world condition (M2-4: "锚" needs the Eye or an evil boss down).
		/// Checked by the table UI, the server and the codex.
		/// </summary>
		public bool RequirementsMet(Common.Players.ArcanePlayer ap) =>
			System.Array.TrueForAll(Requires, ap.IsUnlocked) && (WorldGate == null || WorldGate()) && IsDiscovered(ap);

		/// <summary>What is still missing, for "needs first: ..." lines.</summary>
		public string MissingText(Common.Players.ArcanePlayer ap)
		{
			var parts = new List<string>();
			foreach (string r in Requires)
				if (!ap.IsUnlocked(r))
					parts.Add(ResearchData.Notes[ResearchData.NoteIndex(r)].Name);
			if (WorldGate != null && !WorldGate() && WorldGateKey != null)
				parts.Add(ResearchText.Get(WorldGateKey).Value);
			if (!IsDiscovered(ap))
				parts.Add(ResearchText.Get("Notes.NeedFragment").Value);
			return string.Join(", ", parts);
		}

		// ---- M2 (A1) ----

		/// <summary>Table level needed (1 = research table, 2 = research desk). Tier 2 also needs aura at the table (<see cref="ResearchData.Tier2Aura"/>).</summary>
		public int Tier { get; init; } = 1;

		/// <summary>M2 notes: anchors and blocked cells are rolled per world (<see cref="RandomNotes"/>); the arrays above are the fallback board.</summary>
		public bool RandomBoard { get; init; }

		/// <summary>Aspects every roll keeps as anchors (the note's theme); the rest are drawn from the base aspects.</summary>
		public int[] Theme { get; init; }

		/// <summary>Research id set by reading a note fragment; null = always visible.</summary>
		public string Fragment { get; init; }

		public bool IsDiscovered(Common.Players.ArcanePlayer ap) => Fragment == null || ap.IsUnlocked(Fragment);

		public string Name => ResearchText.Get($"Notes.{TextKey}.Name").Value;

		/// <summary>The name, or "???" while the note is still hidden behind its fragment.</summary>
		public string ShownName(Common.Players.ArcanePlayer ap) => IsDiscovered(ap) ? Name : ResearchText.Get("Notes.Hidden").Value;
		public string Body => ResearchText.Get($"Notes.{TextKey}.Body").Value;
	}

	/// <summary>
	/// Data tables of the research line: the M1 notes (unlock table of chosen-design 11.1) and the scan tables.
	/// Scan points are per first scan; later scans of the same pool give 50%, 25%, then nothing (<see cref="ScanGain"/>).
	/// </summary>
	public static class ResearchData
	{
		private static int C(int q, int r) => HexBoard.Index(q, r);

		private const int Fire = AspectRegistry.Fire, Water = AspectRegistry.Water, Earth = AspectRegistry.Earth, Air = AspectRegistry.Air,
			Life = AspectRegistry.Life, Void = AspectRegistry.Void, Order = AspectRegistry.Order, Chaos = AspectRegistry.Chaos;

		// ---------- notes ----------

		/// <summary>
		/// Index = network id of the note (byte, 255 = none). Append only; never reorder a shipped note.
		/// Not readonly since M3 T0: <see cref="RegisterNote"/> appends (the array is replaced, so read it through this field each time).
		/// </summary>
		public static ResearchNote[] Notes = {
			new(ResearchIds.NoteMirror, "Mirror",
				new[] { (Fire, 3), (Order, 3) },
				// The Mirror Veil offering is a Fire-Order Draught, so this note also opens the clay crucible (M1-B report 3.3).
				new[] { ResearchIds.HerbEmberbloom, ResearchIds.CrystalSeed, ResearchIds.CrucibleClay, ResearchIds.DiagramMirror, ResearchIds.ArcanumMirrorVeil },
				new string[0],
				new[] { (C(-3, 1), Fire), (C(3, -2), Order), (C(0, -3), Void) },
				new[] { C(0, 0), C(1, 0), C(-1, 1) }),
			new(ResearchIds.NoteMountain, "Mountain",
				new[] { (Earth, 3), (Water, 3) },
				new[] { ResearchIds.ArcanumMountainSeal, ResearchIds.DiagramDomain },
				new string[0],
				new[] { (C(-3, 0), Earth), (C(3, 0), Water), (C(0, 3), Air) },
				new[] { C(0, -1), C(0, 0), C(0, 1) }),
			new(ResearchIds.NoteGlyphsFirst, "GlyphsFirst",
				new[] { (Air, 2), (Fire, 2) },
				new[] { ResearchIds.GlyphBolt, ResearchIds.GlyphIgnite, ResearchIds.GlyphPush, ResearchIds.GlyphTouch },
				new string[0],
				new[] { (C(-2, -1), Air), (C(2, 1), Fire), (C(0, -3), Order) },
				new[] { C(0, 0) }),
			new(ResearchIds.NoteGlyphsForms, "GlyphsForms",
				new[] { (Order, 3), (Life, 2) },
				new[] { ResearchIds.GlyphSelf, ResearchIds.GlyphStrike, ResearchIds.ToolGlyphBook },
				new[] { ResearchIds.NoteGlyphsFirst },
				new[] { (C(-3, 3), Life), (C(3, -3), Order), (C(0, -3), Chaos) },
				new[] { C(0, 0), C(-1, 1), C(1, -1) }),
			new(ResearchIds.NoteGlyphsWorld, "GlyphsWorld",
				new[] { (Water, 2), (Earth, 3) },
				new[] { ResearchIds.GlyphFreeze, ResearchIds.GlyphDig },
				new[] { ResearchIds.NoteGlyphsFirst },
				new[] { (C(-3, 0), Water), (C(3, -3), Earth), (C(1, 2), Void) },
				new[] { C(1, -1), C(0, 0) }),
			new(ResearchIds.NoteHerbs, "Herbs",
				new[] { (Life, 3), (Water, 2) },
				new[] { ResearchIds.HerbMossbell, ResearchIds.HerbRainlily, ResearchIds.CrucibleClay },
				new string[0],
				new[] { (C(-3, 1), Life), (C(0, -3), Water), (C(3, 0), Fire) },
				new[] { C(0, 0), C(1, 0) }),
			new(ResearchIds.NoteCrystals, "Crystals",
				new[] { (Earth, 2), (Order, 2) },
				new[] { ResearchIds.CrystalSeed, ResearchIds.CrystalBookCore },
				new string[0],
				new[] { (C(-3, 0), Earth), (C(3, 0), Order), (C(0, 3), Fire) },
				new[] { C(0, -1), C(0, 0) }),
			new(ResearchIds.NoteRain, "Rain",
				new[] { (Water, 2), (Air, 2) },
				new[] { ResearchIds.RiteRain, ResearchIds.ToolChalk },
				new string[0],
				new[] { (C(-3, 3), Water), (C(3, -3), Air), (C(0, -3), Order) },
				new[] { C(-1, 1), C(0, 0), C(1, -1) }),
			// M2 gate (plan.md 3 step 1): 锚 opens the anchor diagram, the abyss piles and 镇渊钉.
			// Needs the Eye of Cthulhu or the Eater of Worlds / Brain of Cthulhu down (downedBoss1 / downedBoss2).
			new(ResearchIds.NoteAnchor, "Anchor",
				new[] { (Fire, 4), (Earth, 4), (Order, 4) },
				new[] { ResearchIds.DiagramAnchor, ResearchIds.ArcanumAbyssNail },
				new string[0],
				new[] { (C(-3, 0), Fire), (C(3, 0), Order), (C(0, 3), Earth) },
				new[] { C(0, 0), C(1, -1), C(-1, 1) },
				() => NPC.downedBoss1 || NPC.downedBoss2,
				"Notes.Anchor.Gate"),

			// ---- M2 A1: random boards (seed = world + note id, plan.md 6.2 #3). Append only. ----
			new(A1ResearchIds.NoteTrueName, "TrueName",
				new[] { (Order, 3), (Void, 3) },
				new[] { A1ResearchIds.TrueNameBook },
				new string[0],
				new[] { (C(-3, 0), Order), (C(3, 0), Void), (C(0, 3), Air) },
				new[] { C(0, 0), C(1, 0) },
				() => NPC.downedSlimeKing || NPC.downedBoss1,
				"Notes.TrueName.Gate") { RandomBoard = true, Theme = new[] { Order, Void } },
			new(A1ResearchIds.NoteDesk, "Desk",
				new[] { (Order, 4), (Earth, 3), (Life, 2) },
				new[] { A1ResearchIds.Desk },
				new string[0],
				new[] { (C(-3, 1), Order), (C(3, -2), Earth), (C(0, -3), Water) },
				new[] { C(0, 0), C(-1, 1) },
				() => NPC.downedBoss1 || NPC.downedBoss2,
				"Notes.Anchor.Gate") { RandomBoard = true, Theme = new[] { Order, Earth } },
			Tier2(A1ResearchIds.NoteGlyphsDeep, "GlyphsDeep", A1ResearchIds.FragGlyphsDeep, Air, Chaos),
			Tier2(A1ResearchIds.NoteBrewing, "Brewing", A1ResearchIds.FragBrewing, Water, Fire),
			Tier2(A1ResearchIds.NoteCircles, "Circles", A1ResearchIds.FragCircles, Order, Earth),
			Tier2(A1ResearchIds.NotePurity, "Purity", A1ResearchIds.FragPurity, Life, Order),
			Tier2(A1ResearchIds.NoteLey, "Ley", A1ResearchIds.FragLey, Earth, Void),

			// ---- M3 S4: opens the research table's "合成" page for layer 1 of the aspect tree (design 3.2, 3.3). ----
			// Same board shape as NoteHerbs (reuses its validated anchors/blocked cells); only the anchor aspects differ.
			new(S4ResearchIds.NoteAspectSynthesis, "AspectSynthesis",
				new[] { (Fire, 3), (Water, 2), (Earth, 2) },
				new string[0],
				new string[0],
				new[] { (C(-3, 1), Fire), (C(0, -3), Water), (C(3, 0), Earth) },
				new[] { C(0, 0), C(1, 0) }),

			// ---- M3 R3 (design 5.7.4, m3-review.md 建议 #7): a real note per rebinding tier 2-6 (7/8 are M4).
			// Same corner-anchor shape as NoteCrystals, so the reachability math is already proven; only the 3
			// anchor aspects differ per tier, picked as the tier's star aspect (design 5.7.2) plus two aspects
			// one tree-edge away from it (design 3.3's "一个是另一个的直接父母"), so every pair links directly
			// and the puzzle does not get harder than the M1/M2 notes it is modelled on. WorldGate repeats the
			// exact stage test RebindRite / RebindRiteTiers already use, so the note surfaces no earlier or later
			// than the rite itself unlocks (see M3cResearchIds.cs for why the rite does not read this note yet). ----
			new(M3cResearchIds.NoteRebindTin, "RebindTin",
				new[] { (Order, 3) },
				new string[0],
				new string[0],
				new[] { (C(-3, 0), Fire), (C(3, 0), Order), (C(0, 3), Air) },
				new[] { C(0, -1), C(0, 0) },
				Common.Casting.BindingStage.Gate[0],
				"Notes.RebindTin.Gate"),
			new(M3cResearchIds.NoteRebindIron, "RebindIron",
				new[] { (Fire, 3), (Chaos, 2) },
				new string[0],
				new string[0],
				new[] { (C(-3, 0), Fire), (C(3, 0), Order), (C(0, 3), Chaos) },
				new[] { C(0, -1), C(0, 0) },
				() => NPC.downedBoss3,
				"Notes.RebindIron.Gate"),
			new(M3cResearchIds.NoteRebindCopper, "RebindCopper",
				new[] { (Life, 3), (Water, 2) },
				new string[0],
				new string[0],
				new[] { (C(-3, 0), Earth), (C(3, 0), Life), (C(0, 3), Water) },
				new[] { C(0, -1), C(0, 0) },
				() => Main.hardMode,
				"Notes.RebindCopper.Gate"),
			new(M3cResearchIds.NoteRebindMercury, "RebindMercury",
				new[] { (Air, 3), (Void, 2) },
				new string[0],
				new string[0],
				new[] { (C(-3, 0), Air), (C(3, 0), Order), (C(0, 3), Void) },
				new[] { C(0, -1), C(0, 0) },
				() => NPC.downedMechBoss1 && NPC.downedMechBoss2 && NPC.downedMechBoss3,
				"Notes.RebindMercury.Gate"),
			new(M3cResearchIds.NoteRebindSilver, "RebindSilver",
				new[] { (Water, 3), (Life, 2) },
				new string[0],
				new string[0],
				new[] { (C(-3, 0), Water), (C(3, 0), Life), (C(0, 3), Chaos) },
				new[] { C(0, -1), C(0, 0) },
				() => NPC.downedPlantBoss,
				"Notes.RebindSilver.Gate"),
		};

		/// <summary>Aura of the table's cell a tier 2 note needs (chosen-design 8.3 "高阶笔记要灵气 ≥ 某值"). Default aura is 200.</summary>
		public const int Tier2Aura = 400;

		/// <summary>Branch layer 2 note: desk, aura, fragment; 4 anchors (2 theme + 2 rolled); unlocks come from the owning groups (R3).</summary>
		private static ResearchNote Tier2(string id, string key, string fragment, int a, int b) =>
			new(id, key,
				new[] { (a, 5), (b, 5), (Order, 2) },
				new string[0],
				new[] { A1ResearchIds.NoteDesk },
				new[] { (C(-3, 0), a), (C(3, 0), b), (C(0, 3), Life), (C(0, -3), Fire) },
				new[] { C(0, 0), C(1, -1), C(-1, 1) }) { Tier = 2, RandomBoard = true, Theme = new[] { a, b }, Fragment = fragment };

		/// <summary>
		/// R3 / other groups: adds unlock ids to a note (for example the tier 2 branch notes). Call from OnModLoad or later,
		/// before the world loads. Throws on an unknown note.
		/// </summary>
		public static void AddUnlocks(string noteId, params string[] ids)
		{
			int i = NoteIndex(noteId);
			if (i < 0)
				throw new System.ArgumentException($"Unknown research note {noteId}.");
			var list = new List<string>(Notes[i].Unlocks);
			foreach (string id in ids)
				if (!list.Contains(id))
					list.Add(id);
			Notes[i] = Notes[i] with { Unlocks = list.ToArray() };
			RandomNotes.Invalidate();
		}

		/// <summary>
		/// M3 round 3 (0-6): the registration entry for a group's research note, from OnModLoad. Appends at the end, so the
		/// network id (index) is the registration order; client and server run the same mod code, so it is the same on both.
		/// Checks the note like <see cref="Validate"/> does (known requirements, anchors on the board). Throws on a repeated id.
		/// Tier 2 notes and the random boards (RandomBoard) work as for M2: the per-world roll covers every note in the array.
		/// </summary>
		public static void RegisterNote(ResearchNote note)
		{
			if (note == null)
				throw new System.ArgumentNullException(nameof(note));
			if (NoteIndex(note.Id) >= 0)
				throw new System.InvalidOperationException($"Research note {note.Id} registered twice.");
			if (Notes.Length >= 254)
				throw new System.InvalidOperationException("Too many research notes: the table sends the note as a byte (255 = none).");
			ValidateNote(note);
			System.Array.Resize(ref Notes, Notes.Length + 1);
			Notes[^1] = note;
			RandomNotes.Invalidate();
		}

		// ---------- M4 T0 0-16: callbacks (the owning group subscribes from OnModLoad; both run on the local player's own client) ----------

		private static readonly List<System.Action<Player, int, bool>> firstScanHooks = new();
		private static readonly List<System.Action<Player, string>> noteCompleteHooks = new();

		/// <summary>
		/// Called on the scanning player's client the first time that player scans a thing (this pool's count was 0): (player, NPC or item type, true for an NPC).
		/// Tiles, liquids and the sky have no type and do not call it. M4 T2-A adds insight for the moon-event things.
		/// </summary>
		public static void OnFirstScan(System.Action<Player, int, bool> handler) => firstScanHooks.Add(handler ?? throw new System.ArgumentNullException(nameof(handler)));

		/// <summary>Called on the local player's client when a research note is completed at a table: (player, note id).</summary>
		public static void OnNoteComplete(System.Action<Player, string> handler) => noteCompleteHooks.Add(handler ?? throw new System.ArgumentNullException(nameof(handler)));

		internal static void RaiseFirstScan(Player player, int type, bool isNpc)
		{
			foreach (System.Action<Player, int, bool> h in firstScanHooks)
				h(player, type, isNpc);
		}

		internal static void RaiseNoteComplete(Player player, string noteId)
		{
			foreach (System.Action<Player, string> h in noteCompleteHooks)
				h(player, noteId);
		}

		internal static void ClearHooks()
		{
			firstScanHooks.Clear();
			noteCompleteHooks.Clear();
		}

		/// <summary>M3 round 3 (0-6): the registration entry for unlock ids of a note (replaces editing M2Unlocks.cs). Same as <see cref="AddUnlocks"/>.</summary>
		public static void RegisterUnlock(string noteId, params string[] ids) => AddUnlocks(noteId, ids);

		/// <summary>M3 round 3 (0-6): scan points of an NPC (per first scan, see <see cref="ScanGain"/>). Throws when the NPC already has an entry.</summary>
		public static void AddNpcPoints(int npcType, params (int aspect, int amount)[] points)
		{
			if (!Npcs.TryAdd(npcType, points))
				throw new System.InvalidOperationException($"Scan points for NPC {npcType} registered twice.");
		}

		/// <summary>M3 round 3 (0-6): scanning this boss reveals this aspect of its signature (-1 = the signature's fixed aspect, see ScanTargets.ClueAspect).</summary>
		public static void AddBossClue(int bossType, int aspect)
		{
			if (!BossClues.TryAdd(bossType, aspect))
				throw new System.InvalidOperationException($"Boss clue for NPC {bossType} registered twice.");
		}

		/// <summary>M3 round 3 (0-6): scanning this summon item reveals one aspect of the boss's signature (aspect -1 = the signature's fixed aspect).</summary>
		public static void AddItemClue(int itemType, int bossType, int aspect)
		{
			if (!ItemClues.TryAdd(itemType, (bossType, aspect)))
				throw new System.InvalidOperationException($"Item clue for item {itemType} registered twice.");
		}

		/// <summary>Kept for the slice code that referred to the single note.</summary>
		public static ResearchNote MirrorNote => Notes[0];

		/// <summary>Load-time check of the note table: anchors and blocked cells on the board, known requirements,
		/// and every anchor reachable from the first through open cells. Throws so a bad table fails at mod load.</summary>
		public static void Validate()
		{
			foreach (ResearchNote n in Notes)
				ValidateNote(n);
		}

		private static void ValidateNote(ResearchNote n)
		{
			foreach ((int cell, int aspect) in n.Anchors)
				if (cell < 0 || aspect < 0 || aspect >= AspectRegistry.BaseCount || System.Array.IndexOf(n.Blocked, cell) >= 0)
					throw new System.InvalidOperationException($"Research note {n.Id}: bad anchor {cell}/{aspect}.");
			foreach (int b in n.Blocked)
				if (b < 0)
					throw new System.InvalidOperationException($"Research note {n.Id}: bad blocked cell.");
			foreach (string r in n.Requires)
				if (NoteIndex(r) < 0)
					throw new System.InvalidOperationException($"Research note {n.Id}: unknown requirement {r}.");
			var seen = new bool[HexBoard.Count];
			var stack = new Stack<int>();
			stack.Push(n.Anchors[0].cell);
			seen[n.Anchors[0].cell] = true;
			while (stack.Count > 0)
				foreach (int k in HexBoard.Neighbours(stack.Pop()))
					if (!seen[k] && System.Array.IndexOf(n.Blocked, k) < 0) {
						seen[k] = true;
						stack.Push(k);
					}
			foreach ((int cell, _) in n.Anchors)
				if (!seen[cell])
					throw new System.InvalidOperationException($"Research note {n.Id}: anchor {cell} cut off.");
		}

		public static int NoteIndex(string id)
		{
			for (int i = 0; i < Notes.Length; i++)
				if (Notes[i].Id == id)
					return i;
			return -1;
		}

		// ---------- scanning ----------

		/// <summary>Share of the full points for the n-th scan (0-based) of one pool: 100%, 50%, 25%, then 0.</summary>
		public const int MaxScansPerPool = 3;

		public static int ScanGain(int full, int timesBefore)
		{
			if (full <= 0 || timesBefore >= MaxScansPerPool)
				return 0;
			int n = full >> timesBefore;
			return n < 1 ? 1 : n;
		}

		/// <summary>Vanilla tiles. Torches keep the slice value (fire 4, order 4).</summary>
		public static readonly Dictionary<int, (int aspect, int amount)[]> Tiles = new() {
			[TileID.Torches] = new[] { (Fire, 4), (Order, 4) },
			[TileID.Dirt] = new[] { (Earth, 2) },
			[TileID.Stone] = new[] { (Earth, 3) },
			[TileID.Grass] = new[] { (Life, 2), (Earth, 1) },
			[TileID.Sand] = new[] { (Earth, 1), (Air, 1) },
			[TileID.Mud] = new[] { (Earth, 2), (Water, 1) },
			[TileID.JungleGrass] = new[] { (Life, 3), (Water, 1) },
			[TileID.MushroomGrass] = new[] { (Life, 2), (Void, 1) },
			[TileID.ClayBlock] = new[] { (Earth, 2), (Fire, 1) },
			[TileID.Copper] = new[] { (Earth, 2), (Order, 1) },
			[TileID.Tin] = new[] { (Earth, 2), (Order, 1) },
			[TileID.Iron] = new[] { (Earth, 2), (Order, 2) },
			[TileID.Lead] = new[] { (Earth, 2), (Order, 2) },
			[TileID.Silver] = new[] { (Order, 2), (Earth, 2) },
			[TileID.Tungsten] = new[] { (Order, 2), (Earth, 2) },
			[TileID.Gold] = new[] { (Order, 3), (Earth, 1) },
			[TileID.Platinum] = new[] { (Order, 3), (Earth, 1) },
			[TileID.Demonite] = new[] { (Void, 2), (Chaos, 2) },
			[TileID.Crimtane] = new[] { (Chaos, 2), (Life, 2) },
			[TileID.Meteorite] = new[] { (Fire, 3), (Void, 2) },
			[TileID.Hellstone] = new[] { (Fire, 4), (Earth, 1) },
			[TileID.Ash] = new[] { (Fire, 2), (Earth, 1) },
			[TileID.Obsidian] = new[] { (Fire, 1), (Water, 1), (Earth, 2) },
			[TileID.SnowBlock] = new[] { (Water, 2), (Air, 1) },
			[TileID.IceBlock] = new[] { (Water, 2), (Order, 1) },
			[TileID.Cloud] = new[] { (Air, 3) },
			[TileID.RainCloud] = new[] { (Air, 2), (Water, 2) },
			[TileID.Marble] = new[] { (Order, 3), (Earth, 1) },
			[TileID.Granite] = new[] { (Earth, 3), (Void, 1) },
			[TileID.Ebonstone] = new[] { (Chaos, 2), (Earth, 1) },
			[TileID.Crimstone] = new[] { (Chaos, 2), (Earth, 1) },
			[TileID.CorruptGrass] = new[] { (Chaos, 2), (Life, 1) },
			[TileID.CrimsonGrass] = new[] { (Chaos, 2), (Life, 1) },
			[TileID.Hive] = new[] { (Life, 2), (Order, 1) },
			[TileID.Cobweb] = new[] { (Chaos, 1), (Life, 1) },
			[TileID.Trees] = new[] { (Life, 3), (Earth, 1) },
			[TileID.Cactus] = new[] { (Life, 2), (Earth, 1) },
			[TileID.Sunflower] = new[] { (Fire, 2), (Life, 2) },
			[TileID.Pots] = new[] { (Earth, 1), (Chaos, 1) },
			[TileID.Heart] = new[] { (Life, 4) },
			[TileID.ShadowOrbs] = new[] { (Void, 3), (Chaos, 3) },
			[TileID.DemonAltar] = new[] { (Void, 3), (Chaos, 2) },
			[TileID.ImmatureHerbs] = new[] { (Life, 2), (Water, 1) },
			[TileID.BloomingHerbs] = new[] { (Life, 2), (Water, 1) },
			[TileID.MatureHerbs] = new[] { (Life, 2), (Water, 1) },
			[TileID.Glass] = new[] { (Fire, 1), (Order, 2) },
			[TileID.Sandstone] = new[] { (Earth, 2), (Air, 1) },
			[TileID.LivingWood] = new[] { (Life, 3) },
			[TileID.BlueDungeonBrick] = new[] { (Order, 3), (Void, 1) },
			[TileID.GreenDungeonBrick] = new[] { (Order, 3), (Void, 1) },
			[TileID.PinkDungeonBrick] = new[] { (Order, 3), (Void, 1) },
			[TileID.LihzahrdBrick] = new[] { (Order, 3), (Earth, 2) },
			[TileID.Pumpkins] = new[] { (Life, 2), (Water, 1) },
			[TileID.Campfire] = new[] { (Fire, 3), (Life, 1) },
			[TileID.Furnaces] = new[] { (Fire, 3), (Earth, 1) },
			[TileID.Anvils] = new[] { (Order, 2), (Earth, 2) },
			[TileID.Bottles] = new[] { (Water, 2), (Order, 1) },
		};

		/// <summary>Liquids by LiquidID (water 0, lava 1, honey 2, shimmer 3). Lava shows the composite rule: fire + earth.</summary>
		public static readonly (int aspect, int amount)[][] Liquids = {
			new[] { (Water, 3) },
			new[] { (Fire, 3), (Earth, 2) },
			new[] { (Life, 2), (Water, 1) },
			new[] { (Order, 2), (Chaos, 2) },
		};

		public static readonly string[] LiquidNames = { "Water", "Lava", "Honey", "Shimmer" };

		/// <summary>Vanilla NPCs. Others fall back to <see cref="ScanTargets"/>' guess. Rare night targets give more.</summary>
		public static readonly Dictionary<int, (int aspect, int amount)[]> Npcs = new() {
			[NPCID.Bunny] = new[] { (Life, 2) },
			[NPCID.Bird] = new[] { (Air, 2) },
			[NPCID.Firefly] = new[] { (Fire, 2), (Order, 2), (Air, 1) },
			[NPCID.DemonEye] = new[] { (Order, 1), (Void, 1) },
			[NPCID.Zombie] = new[] { (Void, 1), (Life, 1) },
			[NPCID.CaveBat] = new[] { (Void, 1), (Air, 1) },
			[NPCID.Skeleton] = new[] { (Void, 2), (Earth, 1) },
			[NPCID.Harpy] = new[] { (Air, 3) },
			[NPCID.Antlion] = new[] { (Earth, 2), (Air, 1) },
			[NPCID.Hornet] = new[] { (Life, 2), (Chaos, 1) },
			[NPCID.ManEater] = new[] { (Life, 3) },
			[NPCID.EaterofSouls] = new[] { (Void, 2), (Chaos, 1) },
			[NPCID.Crimera] = new[] { (Chaos, 2), (Life, 1) },
			[NPCID.GoblinSorcerer] = new[] { (Chaos, 3) },
			[NPCID.GoblinPeon] = new[] { (Chaos, 1), (Earth, 1) },
			[NPCID.Guide] = new[] { (Order, 2), (Life, 1) },
			[NPCID.KingSlime] = new[] { (Earth, 2), (Water, 3) },
			[NPCID.EyeofCthulhu] = new[] { (Order, 3), (Fire, 2), (Void, 1) },
			[NPCID.ServantofCthulhu] = new[] { (Order, 1), (Void, 1) },
		};

		/// <summary>Slimes share one pool (brainstorm 02 1.1: "10 kinds of slime share one diminishing pool").</summary>
		public static readonly (int aspect, int amount)[] Slime = { (Water, 2), (Life, 1) };

		/// <summary>The sky by state, checked in this order (surface only).</summary>
		public static readonly (string name, (int aspect, int amount)[] points)[] Sky = {
			("BloodMoon", new[] { (Chaos, 3), (Life, 1) }),
			("Eclipse", new[] { (Void, 3), (Chaos, 1) }),
			("Rain", new[] { (Water, 2), (Air, 2) }),
			("Night", new[] { (Void, 2), (Order, 1) }),
			("Day", new[] { (Fire, 2), (Air, 1) }),
		};

		/// <summary>Summon items and boss bodies reveal one aspect of the boss signature (chosen-design 4.6).</summary>
		public static readonly Dictionary<int, (int boss, int aspect)> ItemClues = new() {
			[ItemID.SuspiciousLookingEye] = (NPCID.EyeofCthulhu, Order),
			[ItemID.SlimeCrown] = (NPCID.KingSlime, Earth),
			// M2 A1: aspect -1 = "the signature's fixed aspect" (ScanTargets.ClueAspect); nothing until the boss has a signature.
			[ItemID.WormFood] = (NPCID.EaterofWorldsHead, -1),
			[ItemID.BloodySpine] = (NPCID.BrainofCthulhu, -1),
			[ItemID.Abeemination] = (NPCID.QueenBee, -1),
			[ItemID.ClothierVoodooDoll] = (NPCID.SkeletronHead, -1),
			[ItemID.DeerThing] = (NPCID.Deerclops, -1),
			[ItemID.GuideVoodooDoll] = (NPCID.WallofFlesh, -1),
		};

		public static readonly Dictionary<int, int> BossClues = new() {
			[NPCID.EyeofCthulhu] = Order,
			[NPCID.KingSlime] = Earth,
		};

		/// <summary>Items not in AspectSystem's table and not listed here get a guess from their stats.</summary>
		public static readonly Dictionary<int, (int aspect, int amount)[]> Items = new() {
			[ItemID.SuspiciousLookingEye] = new[] { (Order, 2), (Void, 1) },
			[ItemID.SlimeCrown] = new[] { (Earth, 2), (Water, 1) },
			[ItemID.Lens] = new[] { (Order, 2) },
			[ItemID.Daybloom] = new[] { (Fire, 1), (Life, 2) },
			[ItemID.Moonglow] = new[] { (Void, 1), (Life, 2) },
			[ItemID.Blinkroot] = new[] { (Earth, 1), (Life, 2) },
			[ItemID.Waterleaf] = new[] { (Water, 2), (Life, 1) },
			[ItemID.Deathweed] = new[] { (Void, 2), (Life, 1) },
			[ItemID.Fireblossom] = new[] { (Fire, 2), (Life, 1) },
			[ItemID.Shiverthorn] = new[] { (Water, 1), (Air, 1), (Life, 1) },
			[ItemID.Mushroom] = new[] { (Life, 1), (Earth, 1) },
			[ItemID.GlowingMushroom] = new[] { (Life, 1), (Void, 1) },
			[ItemID.Amethyst] = new[] { (Void, 2), (Order, 1) },
			[ItemID.Topaz] = new[] { (Fire, 1), (Order, 2) },
			[ItemID.Sapphire] = new[] { (Water, 2), (Order, 1) },
			[ItemID.Emerald] = new[] { (Life, 2), (Order, 1) },
			[ItemID.Ruby] = new[] { (Fire, 2), (Order, 1) },
			[ItemID.Diamond] = new[] { (Order, 3) },
			[ItemID.Amber] = new[] { (Life, 1), (Earth, 1), (Order, 1) },
			[ItemID.Feather] = new[] { (Air, 2) },
			[ItemID.Bone] = new[] { (Void, 1), (Earth, 1) },
			[ItemID.ManaCrystal] = new[] { (Order, 2), (Void, 2) },
			[ItemID.LifeCrystal] = new[] { (Life, 4) },
		};
	}
}
