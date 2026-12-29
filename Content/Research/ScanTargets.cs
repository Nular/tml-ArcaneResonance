using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Mana;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Map;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Research
{
	/// <summary>
	/// What the prism points at. <see cref="Key"/> is the codex entry ("Tile/Stone", "NPC/Zombie", "Item/Lens",
	/// "Liquid/Lava", "Sky/Night"); <see cref="Pool"/> is what the diminishing count is kept on (slimes and
	/// banner variants share one). <see cref="Anchor"/> identifies the exact thing so the 1 s read resets when it changes.
	/// </summary>
	public readonly record struct ScanTarget(string Key, string Pool, (int aspect, int amount)[] Points, Vector2 Where, long Anchor, int ClueBoss, int ClueAspect, int Type = -1)
	{
		internal FieldStudy Study { get; init; }
	}

	/// <summary>Finds scan targets under the mouse and turns keys back into display names. Client only.</summary>
	public static class ScanTargets
	{
		public const float Range = 15 * 16f;

		/// <summary>Order: NPC, dropped item, tile, liquid, sky. Returns false when nothing is readable.</summary>
		public static bool Find(Player player, Vector2 mouse, out ScanTarget target)
		{
			target = default;
			if (Vector2.Distance(player.Center, mouse) > Range)
				return false;

			foreach (NPC npc in Main.ActiveNPCs) {
				Rectangle box = npc.Hitbox;
				box.Inflate(8, 8);
				if (!box.Contains(mouse.ToPoint()))
					continue;
				string key = NpcKey(npc.type);
				string pool = key;
				int banner = Item.NPCtoBanner(npc.BannerID());
				(int, int)[] pts;
				if (npc.aiStyle == NPCAIStyleID.Slime && !npc.boss) {
					pool = "NPC/Pool/Slime";
					pts = ResearchData.Slime;
				}
				else {
					if (!ResearchData.Npcs.TryGetValue(npc.type, out pts))
						pts = GuessNpc(npc);
					if (banner > 0 && !npc.boss)
						pool = "NPC/Banner/" + banner;
				}
				int clue = ClueAspect(npc.type, ResearchData.BossClues.TryGetValue(npc.type, out int ca) ? ca : -1);
				target = new ScanTarget(key, pool, pts, npc.Center, 1L << 40 | (uint)npc.whoAmI, clue >= 0 ? npc.type : -1, clue, npc.type) {
					Study = FieldStudy.Creature(npc.type, banner),
				};
				return true;
			}

			for (int k = 0; k < Main.maxItems; k++) {
				Item item = Main.item[k];
				if (!item.active || item.IsAir)
					continue;
				Rectangle box = item.Hitbox;
				box.Inflate(6, 6);
				if (!box.Contains(mouse.ToPoint()))
					continue;
				string key = ItemKey(item.type);
				bool clue = ResearchData.ItemClues.TryGetValue(item.type, out (int boss, int aspect) c);
				int clueAspect = clue ? ClueAspect(c.boss, c.aspect) : -1;
				target = new ScanTarget(key, key, ItemPoints(item), item.Center, 2L << 40 | (uint)k, clueAspect >= 0 ? c.boss : -1, clueAspect, item.type);
				return true;
			}

			int i = (int)(mouse.X / 16f), j = (int)(mouse.Y / 16f);
			if (!WorldGen.InWorld(i, j, 1))
				return false;
			Tile tile = Main.tile[i, j];
			Vector2 tileCenter = new(i * 16 + 8, j * 16 + 8);
			long anchor = 3L << 40 | (long)i << 20 | (uint)j;
			if (tile.HasTile && !tile.IsActuated) {
				ModTile mod = TileLoader.GetTile(tile.TileType);
				if (!ResearchData.Tiles.TryGetValue(tile.TileType, out (int, int)[] pts))
					pts = mod switch {
						HerbTileBase herb => Ingredients(herb.HarvestType, 1) ?? ResearchData.Tiles[TileID.MatureHerbs],
						ManaBloomTile => ResearchData.Tiles[TileID.MatureHerbs],
						_ => GuessTile(tile.TileType),
					};
				if (pts == null)
					return false;
				string key = TileKey(tile.TileType);
				target = new ScanTarget(key, key, pts, tileCenter, anchor, -1, -1) { Study = FieldStudy.PlantOrBlock(player, tile, mod) };
				return true;
			}
			if (tile.LiquidAmount > 0 && tile.LiquidType < ResearchData.Liquids.Length) {
				string key = "Liquid/" + ResearchData.LiquidNames[tile.LiquidType];
				target = new ScanTarget(key, key, ResearchData.Liquids[tile.LiquidType], tileCenter, anchor, -1, -1);
				return true;
			}
			if (tile.WallType == WallID.None && j < Main.worldSurface) {
				string sky = SkyState();
				for (int s = 0; s < ResearchData.Sky.Length; s++) {
					(string name, (int, int)[] pts) = ResearchData.Sky[s];
					if (name == sky) {
						target = new ScanTarget("Sky/" + name, "Sky/" + name, pts, mouse, 4L << 40 | (uint)s, -1, -1) { Study = FieldStudy.Sky(name) };
						return true;
					}
				}
			}
			return false;
		}

		/// <summary>
		/// The aspect a scan reveals (chosen-design 4.6: one aspect, the rest show ?): the signature's fixed aspect (Aspects[0])
		/// when the boss has a registered signature (M2: R1 / R4 / R5 register theirs), else the M1 table value, else none.
		/// </summary>
		public static int ClueAspect(int bossType, int tableAspect)
		{
			Ritual.Signature sig = bossType > 0 ? Ritual.Signatures.Get(bossType) : null;
			if (sig != null && sig.Aspects.Length > 0)
				return sig.Aspects[0];
			return tableAspect;
		}

		internal static string SkyState()
		{
			if (Main.bloodMoon)
				return "BloodMoon";
			if (Main.eclipse)
				return "Eclipse";
			if (Main.raining)
				return "Rain";
			return Main.dayTime ? "Day" : "Night";
		}

		// ---------- points ----------

		// In the garden the plant reveals its ingredients. A harvested item still gives the usual double yield.
		private static (int, int)[] Ingredients(int type, int scale)
		{
			AspectList aspects = AspectSystem.GetItemAspects(type);
			if (aspects == null || aspects.Count == 0)
				return null;
			var points = new (int, int)[aspects.Count];
			int i = 0;
			foreach (var pair in aspects.Entries)
				points[i++] = (pair.Key, pair.Value * scale);
			return points;
		}

		/// <summary>Points of a dropped item: our table, then AspectSystem's table x2, then the placed tile, then a guess.</summary>
		public static (int aspect, int amount)[] ItemPoints(Item item)
		{
			if (ResearchData.Items.TryGetValue(item.type, out (int, int)[] pts))
				return pts;
			pts = Ingredients(item.type, 2);
			if (pts != null)
				return pts;
			if (item.createTile >= TileID.Dirt && ResearchData.Tiles.TryGetValue(item.createTile, out pts))
				return pts;
			return GuessItem(item);
		}

		/// <summary>
		/// Guess from item stats (chosen-design 10.1: other mods' items by value and type).
		/// shortcut: a coarse category table; tune with real play data in M5.
		/// </summary>
		public static (int aspect, int amount)[] GuessItem(Item item)
		{
			int main, second;
			if (item.pick > 0 || item.axe > 0 || item.hammer > 0)
				(main, second) = (AspectRegistry.Earth, AspectRegistry.Order);
			else if (item.healLife > 0)
				(main, second) = (AspectRegistry.Life, AspectRegistry.Water);
			else if (item.healMana > 0)
				(main, second) = (AspectRegistry.Void, AspectRegistry.Water);
			else if (item.damage > 0 && item.DamageType.CountsAsClass(DamageClass.Magic))
				(main, second) = (AspectRegistry.Order, AspectRegistry.Void);
			else if (item.damage > 0 && item.DamageType.CountsAsClass(DamageClass.Summon))
				(main, second) = (AspectRegistry.Life, AspectRegistry.Chaos);
			else if (item.damage > 0 && item.DamageType.CountsAsClass(DamageClass.Ranged))
				(main, second) = (AspectRegistry.Air, AspectRegistry.Order);
			else if (item.damage > 0)
				(main, second) = (AspectRegistry.Fire, AspectRegistry.Earth);
			else if (item.accessory)
				(main, second) = (AspectRegistry.Order, AspectRegistry.Air);
			else if (item.buffType > 0)
				(main, second) = (AspectRegistry.Water, AspectRegistry.Life);
			else
				(main, second) = (AspectRegistry.Earth, -1);
			int amount = Math.Clamp(1 + Math.Max(0, item.rare) / 2, 1, 5);
			return second < 0 ? new[] { (main, amount) } : new[] { (main, amount), (second, 1) };
		}

		/// <summary>Modded tiles and unlisted vanilla solids get 1 earth; non-solid unlisted tiles give nothing.</summary>
		private static (int aspect, int amount)[] GuessTile(int type) =>
			Main.tileSolid[type] ? new[] { (AspectRegistry.Earth, 1) } : null;

		private static (int aspect, int amount)[] GuessNpc(NPC npc)
		{
			if (npc.townNPC)
				return new[] { (AspectRegistry.Order, 2), (AspectRegistry.Life, 1) };
			if (npc.CountsAsACritter || npc.friendly)
				return new[] { (AspectRegistry.Life, 1), (AspectRegistry.Air, 1) };
			int n = Math.Clamp(1 + npc.damage / 25, 1, npc.boss ? 6 : 4);
			return new[] { (AspectRegistry.Chaos, n), (AspectRegistry.Life, 1) };
		}

		// ---------- keys and names ----------

		public static string TileKey(int type) =>
			type < TileID.Count ? "Tile/" + TileID.Search.GetName(type) : "Tile/" + TileLoader.GetTile(type).FullName;

		public static string ItemKey(int type) =>
			type < ItemID.Count ? "Item/" + ItemID.Search.GetName(type) : "Item/" + ItemLoader.GetItem(type).FullName;

		public static string NpcKey(int type) =>
			type < NPCID.Count ? "NPC/" + NPCID.Search.GetName(type) : "NPC/" + NPCLoader.GetNPC(type).FullName;

		/// <summary>Display name of a codex key; unknown (removed content) shows the raw key.</summary>
		public static string DisplayName(string key)
		{
			int slash = key.IndexOf('/');
			if (slash < 0)
				return key;
			string kind = key[..slash], name = key[(slash + 1)..];
			switch (kind) {
				case "Tile": {
					int type = name.Contains('/') ? (ModContent.TryFind(name, out ModTile mt) ? mt.Type : -1)
						: (TileID.Search.TryGetId(name, out int id) ? id : -1);
					if (type < 0)
						break;
					if (type == TileID.Torches)
						return ResearchText.Get("Scan.PlacedTorch").Value;
					string s = Lang.GetMapObjectName(MapHelper.TileToLookup(type, 0));
					return string.IsNullOrEmpty(s) ? name : s;
				}
				case "Item": {
					int type = name.Contains('/') ? (ModContent.TryFind(name, out ModItem mi) ? mi.Type : -1)
						: (ItemID.Search.TryGetId(name, out int id) ? id : -1);
					if (type > 0)
						return Lang.GetItemNameValue(type);
					break;
				}
				case "NPC": {
					int type = NpcType(key);
					if (type > 0)
						return Lang.GetNPCNameValue(type);
					break;
				}
				case "Liquid" when Array.IndexOf(ResearchData.LiquidNames, name) >= 0:
				case "Sky" when Array.Exists(ResearchData.Sky, s => s.name == name):
					return ResearchText.Get("Scan." + kind + name).Value;
			}
			return name;
		}

		public static int NpcType(string key)
		{
			if (!key.StartsWith("NPC/"))
				return -1;
			string name = key[4..];
			if (name.Contains('/'))
				return ModContent.TryFind(name, out ModNPC mn) ? mn.Type : -1;
			return NPCID.Search.TryGetId(name, out int id) ? id : -1;
		}

		public static string PointsText((int aspect, int amount)[] pts)
		{
			var parts = new List<string>(pts.Length);
			foreach ((int a, int n) in pts)
				if (n > 0)
					parts.Add($"{AspectRegistry.Get(a).DisplayName.Value}+{n}");
			return string.Join(" ", parts);
		}
	}
}
