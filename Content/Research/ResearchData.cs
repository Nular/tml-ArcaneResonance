using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Research;
using Terraria;
using Terraria.ID;

namespace ArcaneResonance.Content.Research
{
	/// <summary>
	/// One fixed research note (chosen-design 3.1: M1 uses fixed notes).
	/// <see cref="Cost"/> is the base cost paid on completion; each placed hex adds 1 point of its aspect.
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
			System.Array.TrueForAll(Requires, ap.IsUnlocked) && (WorldGate == null || WorldGate());

		/// <summary>What is still missing, for "needs first: ..." lines.</summary>
		public string MissingText(Common.Players.ArcanePlayer ap)
		{
			var parts = new List<string>();
			foreach (string r in Requires)
				if (!ap.IsUnlocked(r))
					parts.Add(ResearchData.Notes[ResearchData.NoteIndex(r)].Name);
			if (WorldGate != null && !WorldGate() && WorldGateKey != null)
				parts.Add(ResearchText.Get(WorldGateKey).Value);
			return string.Join(", ", parts);
		}

		public string Name => ResearchText.Get($"Notes.{TextKey}.Name").Value;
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

		/// <summary>Index = network id of the note (byte). Append only; never reorder a shipped note.</summary>
		public static readonly ResearchNote[] Notes = {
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
				new[] { ResearchIds.GlyphBolt, ResearchIds.GlyphIgnite, ResearchIds.GlyphPush },
				new string[0],
				new[] { (C(-2, -1), Air), (C(2, 1), Fire), (C(0, -3), Order) },
				new[] { C(0, 0) }),
			new(ResearchIds.NoteGlyphsForms, "GlyphsForms",
				new[] { (Order, 3), (Life, 2) },
				new[] { ResearchIds.GlyphTouch, ResearchIds.GlyphSelf, ResearchIds.GlyphStrike, ResearchIds.ToolGlyphBook },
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
		};

		/// <summary>Kept for the slice code that referred to the single note.</summary>
		public static ResearchNote MirrorNote => Notes[0];

		/// <summary>Load-time check of the note table: anchors and blocked cells on the board, known requirements,
		/// and every anchor reachable from the first through open cells. Throws so a bad table fails at mod load.</summary>
		public static void Validate()
		{
			foreach (ResearchNote n in Notes) {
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
			[TileID.BloomingHerbs] = new[] { (Life, 2), (Water, 1) },
			[TileID.MatureHerbs] = new[] { (Life, 2), (Water, 1) },
			[TileID.Glass] = new[] { (Fire, 1), (Order, 2) },
			[TileID.Sandstone] = new[] { (Earth, 2), (Air, 1) },
			[TileID.LivingWood] = new[] { (Life, 3) },
			[TileID.BlueDungeonBrick] = new[] { (Order, 3), (Void, 1) },
			[TileID.GreenDungeonBrick] = new[] { (Order, 3), (Void, 1) },
			[TileID.PinkDungeonBrick] = new[] { (Order, 3), (Void, 1) },
			[TileID.LihzahrdBrick] = new[] { (Order, 3), (Earth, 2) },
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
