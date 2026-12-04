using System;
using System.Collections.Generic;
using System.IO;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Common.Save;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.ObjectData;

namespace ArcaneResonance.Content.Mana
{
	/// <summary>
	/// 魔力池 state (chosen-design 3.2 "产能花与魔力池"; plan.md 4.2 B2). Server / single player owns it; clients get it through
	/// TileEntitySharing (stored mana and bloom count, about once a second while it changes).
	///   fill      every 2 s: each mature <see cref="ManaBloomTile"/> within <see cref="BloomRange"/> tiles adds
	///             <see cref="ManaPerBloom"/> x aura factor (cell aura / 400, 0.25-2) x (1 + ley line strength); at most <see cref="MaxBlooms"/> count.
	///   draw      crucibles, crystal racks and rites take mana through <see cref="ManaNetwork.Draw"/> (this is an <see cref="IManaSource"/>).
	///   regen     a player within <see cref="RegenRange"/> tiles who is short of mana gets <see cref="RegenPerSecond"/> mana per second
	///             (clamped by <see cref="ArcaneLimits.ClampManaRegen"/>), paid from the pool. The client adds the mana (it owns it);
	///             the server takes the same amount from the pool.
	/// shortcut: a bloom near two pools feeds both; give each bloom one pool only if players farm it.
	/// </summary>
	public sealed class ManaPoolTE : ModTileEntity, IManaSource
	{
		public const int SaveVersion = 1;
		public const int Capacity = 1000;
		public const int BloomRange = 10;
		public const int MaxBlooms = 12;
		public const float ManaPerBloom = 1f;
		public const int RegenRange = 6;
		/// <summary>By stage since M3 T0 (P0-P2 2, H1 4, H3 6); the pool pays and the player gets the same value (both read this).</summary>
		public static float RegenPerSecond => ArcaneLimits.MaxManaRegen;

		/// <summary>R1 (M3 S2, design 2.4/2.4.1): the first this many mature blooms per aura cell never drain it.</summary>
		public const int FreeBloomsPerCell = 6;
		/// <summary>R1: each bloom past the free count asks to drain this much aura per fill cycle (2 s), accumulated to a whole point.</summary>
		public const float ExtraDrainPerCycle = 0.5f;

		public int Stored;
		public byte Blooms;
		/// <summary>Mana points gained in the most recent fill cycle (R1 visibility, design 2.4.2). Not saved.</summary>
		public byte LastGain;
		private float fraction;
		private int tick;
		private bool dirty;

		/// <summary>R1: per aura-cell index, this pool's own running drain commitment for its "extra" blooms. Not saved (2 s of progress at most is lost on reload).</summary>
		private readonly Dictionary<int, float> cellDrainFraction = new();

		/// <summary>Mature bloom tiles in range (server: last fill; client: rescanned by the effects).</summary>
		internal readonly List<Point16> BloomSpots = new();

		public float Fill => Stored / (float)Capacity;

		public Vector2 Center => new(Position.X * 16 + 24, Position.Y * 16 + 16);

		/// <summary>Water line of the basin, where the circle and streams meet.</summary>
		public Vector2 Surface => new(Position.X * 16 + 24, Position.Y * 16 + 10);

		public int Available => Stored;

		public bool TryDraw(int amount)
		{
			if (amount <= 0)
				return true;
			if (Main.netMode == NetmodeID.MultiplayerClient || Stored < amount)
				return false;
			Stored -= amount;
			dirty = true;
			return true;
		}

		public override bool IsTileValidForEntity(int x, int y)
		{
			Tile t = Main.tile[x, y];
			return t.HasTile && t.TileType == ModContent.TileType<ManaPoolTile>() && t.TileFrameX % 54 == 0 && t.TileFrameY == 0;
		}

		/// <summary>True when p stands close enough to drink from this pool and the pool has mana.</summary>
		public bool Serves(Player p) =>
			Stored > 0 && p.active && !p.dead && p.statMana < p.statManaMax2 && p.DistanceSQ(Center) < RegenRange * 16f * RegenRange * 16f;

		/// <summary>Fills <see cref="BloomSpots"/> with mature blooms in range (441 tile reads).</summary>
		internal void ScanBlooms()
		{
			BloomSpots.Clear();
			int bloom = ModContent.TileType<ManaBloomTile>();
			int cx = Position.X + 1, cy = Position.Y + 1;
			for (int x = cx - BloomRange; x <= cx + BloomRange; x++) {
				for (int y = cy - BloomRange; y <= cy + BloomRange; y++) {
					if (!WorldGen.InWorld(x, y))
						continue;
					Tile t = Main.tile[x, y];
					if (t.HasTile && t.TileType == bloom && ManaBloomTile.Mature(t)) {
						BloomSpots.Add(new Point16(x, y));
						if (BloomSpots.Count >= MaxBlooms)
							return;
					}
				}
			}
		}

		public override void Update()
		{
			// TileEntity.Update runs on the server / single player only.
			tick++;
			if (tick % 120 == 0)
				FillFromBlooms();
			if (tick % 60 == 0) {
				PayRegen();
				if (dirty) {
					dirty = false;
					if (Main.netMode == NetmodeID.Server)
						NetMessage.SendData(MessageID.TileEntitySharing, -1, -1, null, ID, Position.X, Position.Y);
				}
			}
		}

		/// <summary>This pool's blooms, grouped by their own aura cell (R1 counts per cell, not per pool, design 2.4).</summary>
		private readonly Dictionary<Point, List<Point16>> byCell = new();

		private void FillFromBlooms()
		{
			ScanBlooms();
			if (Blooms != BloomSpots.Count) {
				Blooms = (byte)BloomSpots.Count;
				dirty = true;
			}
			if (Stored >= Capacity) {
				if (LastGain != 0) {
					LastGain = 0;
					dirty = true;
				}
				return;
			}

			// R1 (M3 S2, design 2.4/2.4.1): group this pool's own blooms by aura cell. The first FreeBloomsPerCell in a
			// cell are always free; the rest ask to drain ExtraDrainPerCycle aura each, accumulated to a whole point and
			// only taken while the result would stay >= AuraSystem.DrainedBelow (AuraSystem.AddAura does that check).
			// A cell's "extra" blooms produce mana only on a cycle where the drain actually lands.
			byCell.Clear();
			foreach (Point16 s in BloomSpots) {
				Point cell = AuraGrid.CellOfTile(s.X, s.Y);
				(byCell.TryGetValue(cell, out List<Point16> list) ? list : byCell[cell] = new()).Add(s);
			}
			bool drainOn = AuraSystem.DrainEnabled;
			foreach ((Point cell, List<Point16> spots) in byCell) {
				int extra = Math.Max(0, spots.Count - FreeBloomsPerCell);
				bool extraPaid = extra == 0 || !drainOn; // nothing to gate, or R1 off (M2 behaviour: always paid)
				if (extra > 0 && drainOn)
					extraPaid = TryDrainCell(cell, extra);
				float aura = Math.Clamp(AuraSystem.GetAura(cell.X, cell.Y) / 400f, 0.25f, 2f);
				for (int i = 0; i < spots.Count; i++) {
					if (i >= FreeBloomsPerCell && !extraPaid)
						continue; // this extra bloom was not drained this cycle, so it does not produce mana either
					Point16 s = spots[i];
					fraction += ManaPerBloom * aura * (1f + LeyLines.StrengthAt(new Point(s.X, s.Y)));
				}
			}

			int add = (int)fraction;
			byte gain = (byte)Math.Clamp(add, 0, 255);
			if (gain != LastGain) {
				LastGain = gain;
				dirty = true;
			}
			if (add <= 0)
				return;
			fraction -= add;
			Stored = Math.Min(Capacity, Stored + add);
			dirty = true;
		}

		/// <summary>Accumulates this cell's extra-bloom drain commitment and takes it when it reaches a whole point; see FillFromBlooms.</summary>
		private bool TryDrainCell(Point cell, int extraCount)
		{
			if (AuraSystem.Grid == null || !AuraSystem.Grid.InBounds(cell.X, cell.Y))
				return false;
			int idx = AuraSystem.Grid.Index(cell.X, cell.Y);
			cellDrainFraction.TryGetValue(idx, out float frac);
			frac += extraCount * ExtraDrainPerCycle;
			int whole = (int)frac;
			if (whole <= 0) {
				cellDrainFraction[idx] = frac;
				return false;
			}
			int before = AuraSystem.GetAura(cell.X, cell.Y);
			if (before - whole < AuraSystem.DrainedBelow) {
				cellDrainFraction[idx] = frac; // refused; keep the commitment for next cycle
				return false;
			}
			AuraSystem.AddAura(cell.X, cell.Y, -whole);
			cellDrainFraction[idx] = frac - whole;
			return true;
		}

		private void PayRegen()
		{
			int cost = (int)MathF.Ceiling(ArcaneLimits.ClampManaRegen(RegenPerSecond));
			foreach (Player p in Main.ActivePlayers) {
				if (!Serves(p))
					continue;
				Stored = Math.Max(0, Stored - cost);
				dirty = true;
			}
		}

		public override void SaveData(TagCompound tag) =>
			ArcaneSave.Write(tag, "data", SaveVersion, t => t["stored"] = Stored);

		public override void LoadData(TagCompound tag) =>
			ArcaneSave.Read(tag, "data", SaveVersion, t => Stored = Math.Clamp(t.GetInt("stored"), 0, Capacity));

		public override void NetSend(BinaryWriter writer)
		{
			writer.Write((ushort)Stored);
			writer.Write(Blooms);
			writer.Write(LastGain);
		}

		public override void NetReceive(BinaryReader reader)
		{
			Stored = Math.Clamp((int)reader.ReadUInt16(), 0, Capacity);
			Blooms = (byte)Math.Min((int)reader.ReadByte(), MaxBlooms);
			LastGain = reader.ReadByte();
		}
	}

	/// <summary>魔力池 (3x2). Mouse over shows the mana; it needs no right-click.</summary>
	public sealed class ManaPoolTile : ModTile
	{
		public override void SetStaticDefaults()
		{
			Main.tileFrameImportant[Type] = true;
			Main.tileNoAttach[Type] = true;
			Main.tileLighted[Type] = true;
			Main.tileLavaDeath[Type] = false;
			TileObjectData.newTile.CopyFrom(TileObjectData.Style3x2);
			TileObjectData.newTile.Origin = new Point16(1, 1);
			TileObjectData.newTile.CoordinateHeights = new[] { 16, 16 };
			TileObjectData.newTile.LavaDeath = false;
			TileObjectData.newTile.HookPostPlaceMyPlayer = ModContent.GetInstance<ManaPoolTE>().Generic_HookPostPlaceMyPlayer;
			TileObjectData.addTile(Type);
			AddMapEntry(new Color(90, 130, 220), CreateMapEntryName());
			DustType = DustID.Stone;
		}

		public static ManaPoolTE Find(int i, int j)
		{
			Point16 tl = TileObjectData.TopLeft(i, j);
			return TileEntity.ByPosition.TryGetValue(tl, out TileEntity te) ? te as ManaPoolTE : null;
		}

		public override void KillMultiTile(int i, int j, int frameX, int frameY) => ModContent.GetInstance<ManaPoolTE>().Kill(i, j);

		public override void MouseOver(int i, int j)
		{
			Player player = Main.LocalPlayer;
			player.cursorItemIconEnabled = true;
			player.cursorItemIconID = ModContent.ItemType<ManaPoolItem>();
			Common.HoverLine.Remember();
			ManaPoolTE te = Find(i, j);
			if (te != null)
				player.cursorItemIconText = B2Text.Get("Mana.PoolLine").Format(te.Stored, ManaPoolTE.Capacity, te.Blooms, te.LastGain);
		}

		public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
		{
			// Mana glows (chosen-design 6.3): brighter the fuller the pool.
			ManaPoolTE te = Find(i, j);
			float k = 0.1f + 0.35f * (te?.Fill ?? 0f);
			r = 0.35f * k;
			g = 0.55f * k;
			b = 1f * k;
		}
	}

	public sealed class ManaPoolItem : ModItem
	{
		public override LocalizedText DisplayName => this.GetLocalization(nameof(DisplayName), () => "Mana Pool");

		public override LocalizedText Tooltip => this.GetLocalization(nameof(Tooltip), () =>
			"Mana blooms within 10 tiles fill it\nStand within 6 tiles to regain up to 2 mana per second\nCrucibles, crystal racks and rites nearby draw from it");

		public override void SetDefaults()
		{
			Item.DefaultToPlaceableTile(ModContent.TileType<ManaPoolTile>());
			Item.width = 32;
			Item.height = 22;
			Item.rare = ItemRarityID.Green;
			Item.value = Item.sellPrice(silver: 40);
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ItemID.StoneBlock, 30)
				.AddIngredient(ItemID.Glass, 10)
				.AddIngredient(ItemID.Sapphire, 2)
				.AddIngredient(ItemID.FallenStar, 3)
				.AddTile(TileID.Anvils)
				.AddCondition(ResearchConditions.Unlocked(B2ResearchIds.ManaPool))
				.Register();
		}
	}

	/// <summary>
	/// The pools of the loaded world, on server and clients, and the <see cref="ManaNetwork"/> finder.
	/// shortcut: the list is rebuilt from TileEntity.ByID once a second (one pass over all tile entities, not per frame);
	/// switch to place / kill hooks if worlds with thousands of tile entities show it in a profile.
	/// </summary>
	public sealed class ManaPoolSystem : ModSystem
	{
		private static readonly List<ManaPoolTE> pools = new();
		private static int timer;

		public static IReadOnlyList<ManaPoolTE> Pools => pools;

		public override void OnModLoad() => ManaNetwork.RegisterFinder(FindPool);

		public override void OnWorldLoad()
		{
			pools.Clear();
			timer = 0;
		}

		public override void OnWorldUnload() => pools.Clear();

		public override void PostUpdateEverything()
		{
			if (--timer > 0)
				return;
			timer = 60;
			pools.Clear();
			foreach (TileEntity te in TileEntity.ByID.Values)
				if (te is ManaPoolTE p)
					pools.Add(p);
		}

		/// <summary>The fullest pool whose centre tile is within range (tiles, square) of tile, or null.</summary>
		private static IManaSource FindPool(Point tile, int range)
		{
			ManaPoolTE best = null;
			foreach (ManaPoolTE p in pools) {
				if (Math.Abs(p.Position.X + 1 - tile.X) > range || Math.Abs(p.Position.Y + 1 - tile.Y) > range)
					continue;
				if (best == null || p.Stored > best.Stored)
					best = p;
			}
			return best;
		}

		/// <summary>The pool that serves this player now (closest with mana), or null.</summary>
		public static ManaPoolTE Serving(Player p)
		{
			ManaPoolTE best = null;
			float bestD = float.MaxValue;
			foreach (ManaPoolTE pool in pools) {
				if (!pool.Serves(p))
					continue;
				float d = p.DistanceSQ(pool.Center);
				if (d < bestD) {
					bestD = d;
					best = pool;
				}
			}
			return best;
		}
	}

	/// <summary>Client side of the pool's regen: the local player owns their mana, so the client adds it.</summary>
	public sealed class ManaPoolPlayer : ModPlayer
	{
		private float pending;

		public override void PostUpdate()
		{
			if (Player.whoAmI != Main.myPlayer || ManaPoolSystem.Serving(Player) == null) {
				pending = 0f;
				return;
			}
			pending += ArcaneLimits.ClampManaRegen(ManaPoolTE.RegenPerSecond) / 60f;
			while (pending >= 1f && Player.statMana < Player.statManaMax2) {
				Player.statMana++;
				pending -= 1f;
			}
		}
	}
}
