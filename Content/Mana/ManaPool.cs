using System;
using System.Collections.Generic;
using System.IO;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Net;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Common.Save;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.World.Tuning;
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
		public const int SaveVersion = 3; // v3 stores prepaid bloom half-points
		/// <summary>Capacity of a pool (level 0). A deep pool (level 1, M3 T2-A) holds <see cref="DeepCapacity"/>; read <see cref="Capacity"/> of the entity.</summary>
		public const int BaseCapacity = 1000;
		public const int DeepCapacity = 3000;
		/// <summary>R7: a crystal needs at least this tier to tune a pool.</summary>
		public const int MinTuneTier = 2;
		public const int BloomRange = 10;
		public const int MaxBlooms = 12;
		public const float ManaPerBloom = 1f;
		public const int RegenRange = 6;
		/// <summary>By stage since M3 T0 (P0-P2 2, H1 4, H3 6); the pool pays and the player gets the same value (both read this).</summary>
		public static float RegenPerSecond => ArcaneLimits.MaxManaRegen;

		/// <summary>R1 (M3 S2, design 2.4/2.4.1): the first this many mature blooms per aura cell never drain it.</summary>
		public const int FreeBloomsPerCell = 6;
		/// <summary>Each bloom beyond the free count costs one half-point per cycle.</summary>
		public const int ExtraDrainHalves = 1;

		/// <summary>0 = pool, 1 = deep pool (M3 T2-A, design 5.5; saved in v2).</summary>
		public byte Level;
		/// <summary>R7: the tuning slots, 1 in a pool and 2 in a deep pool; see <see cref="Slots"/>. Saved in v2.</summary>
		public readonly CrystalData[] Tune = new CrystalData[2];
		public int Stored;
		public byte Blooms;
		/// <summary>Mana points gained in the most recent fill cycle (R1 visibility, design 2.4.2). Not saved.</summary>
		public byte LastGain;
		private float fraction;
		private int tick;
		private bool dirty;

		/// <summary>Cells with a prepaid half-point, persisted with this pool.</summary>
		private readonly HashSet<int> cellCredit = new();

		/// <summary>Mature bloom tiles in range (server: last fill; client: rescanned by the effects).</summary>
		internal readonly List<Point16> BloomSpots = new();

		public int Capacity => Level >= 1 ? DeepCapacity : BaseCapacity;

		public int Slots => Level >= 1 ? 2 : 1;

		public int FilledSlots
		{
			get {
				int n = 0;
				for (int i = 0; i < Slots; i++)
					if (!Tune[i].IsEmpty)
						n++;
				return n;
			}
		}

		public float Fill => Stored / (float)Capacity;

		/// <summary>R7: puts a crystal in the first free slot. False when every slot is taken or the crystal is too low.</summary>
		public bool TrySetTune(CrystalData data)
		{
			if (data.IsEmpty || data.Tier < MinTuneTier)
				return false;
			for (int i = 0; i < Slots; i++) {
				if (Tune[i].IsEmpty) {
					Tune[i] = data;
					return true;
				}
			}
			return false;
		}

		/// <summary>R7: takes the last filled slot out.</summary>
		public bool TakeLastTune(out CrystalData data)
		{
			for (int i = Slots - 1; i >= 0; i--) {
				if (!Tune[i].IsEmpty) {
					data = Tune[i];
					Tune[i] = default;
					return true;
				}
			}
			data = default;
			return false;
		}

		/// <summary>Server / single player: the pool becomes a deep pool in place (same tile frame, the deep tile type). Keeps the stored mana and the slot crystal.</summary>
		public void Upgrade()
		{
			if (Level >= 1)
				return;
			Level = 1;
			int deep = ModContent.TileType<DeepPoolTile>();
			for (int i = 0; i < 3; i++)
				for (int j = 0; j < 2; j++)
					Main.tile[Position.X + i, Position.Y + j].TileType = (ushort)deep;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendTileSquare(-1, Position.X + 1, Position.Y + 1, 5);
			Sync();
		}

		/// <summary>Server: sends the entity to the clients now (the usual path is the once-a-second flush of <see cref="dirty"/>).</summary>
		public void Sync()
		{
			dirty = false;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.TileEntitySharing, -1, -1, null, ID, Position.X, Position.Y);
		}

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
			return t.HasTile && (t.TileType == ModContent.TileType<ManaPoolTile>() || t.TileType == ModContent.TileType<DeepPoolTile>()) && t.TileFrameX % 54 == 0 && t.TileFrameY == 0;
		}

		/// <summary>True when p stands close enough to drink from this pool and the pool has mana.</summary>
		public bool Serves(Player p) =>
			p.statMana < p.statManaMax2 && InRange(p.Center) && p.active && !p.dead;

		internal bool InRange(Vector2 center) =>
			Stored > 0 && Vector2.DistanceSquared(center, Center) < RegenRange * 16f * RegenRange * 16f;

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

			// Each pool gets six free blooms per cell. Only the current cycle's extras need payment.
			byCell.Clear();
			foreach (Point16 s in BloomSpots) {
				Point cell = AuraGrid.CellOfTile(s.X, s.Y);
				(byCell.TryGetValue(cell, out List<Point16> list) ? list : byCell[cell] = new()).Add(s);
			}
			bool drainOn = AuraSystem.DrainEnabled;
			float tuneYield = ManaPoolTuning.YieldOf(this); // R8: x1.2 while a slot crystal matches the tendency of the cell
			foreach ((Point cell, List<Point16> spots) in byCell) {
				bool extraPaid = !drainOn || TryPayBlooms(cell, spots.Count);
				float aura = Math.Clamp(AuraSystem.GetAura(cell.X, cell.Y) / 400f, 0.25f, 2f);
				for (int i = 0; i < spots.Count; i++) {
					if (i >= FreeBloomsPerCell && !extraPaid)
						continue; // this extra bloom was not drained this cycle, so it does not produce mana either
					Point16 s = spots[i];
					fraction += ManaPerBloom * aura * (1f + LeyLines.StrengthAt(new Point(s.X, s.Y))) * tuneYield;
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

		internal bool TryPayBlooms(Point cell, int count)
		{
			if (count <= FreeBloomsPerCell)
				return true;
			var grid = AuraSystem.Grid;
			return grid != null && grid.InBounds(cell.X, cell.Y) &&
				AuraSystem.TryDrainHalfPoints(grid.Index(cell.X, cell.Y), (count - FreeBloomsPerCell) * ExtraDrainHalves, cellCredit);
		}

		internal void ReturnMana(int amount)
		{
			Stored = Math.Min(Capacity, Stored + amount);
			dirty = true;
		}

		public override void SaveData(TagCompound tag) =>
			ArcaneSave.Write(tag, "data", SaveVersion, t => {
				t["stored"] = Stored;
				if (cellCredit.Count > 0)
					t["cellCredit"] = new List<int>(cellCredit);
				// v2 (M3 T2-A): the level and the tuning slots. Empty slots are not written.
				t["level"] = (int)Level;
				for (int i = 0; i < Tune.Length; i++)
					if (!Tune[i].IsEmpty)
						t["tune" + i] = Tune[i].Save();
			});

		/// <summary>v1 saves only hold "stored": they read as level 0 with empty slots.</summary>
		public override void LoadData(TagCompound tag) =>
			ArcaneSave.Read(tag, "data", SaveVersion, t => {
				Level = (byte)Math.Clamp(t.GetInt("level"), 0, 1);
				for (int i = 0; i < Tune.Length; i++)
					Tune[i] = t.ContainsKey("tune" + i) ? CrystalData.Load(t.GetCompound("tune" + i)) : default;
				Stored = Math.Clamp(t.GetInt("stored"), 0, Capacity);
				cellCredit.Clear();
				cellCredit.UnionWith(t.GetList<int>("cellCredit"));
			}, migrate: (t, from) => from >= 1);

		public override void NetSend(BinaryWriter writer)
		{
			writer.Write((ushort)Stored);
			writer.Write(Blooms);
			writer.Write(LastGain);
			writer.Write(Level);
			Tune[0].Write(writer);
			Tune[1].Write(writer);
		}

		public override void NetReceive(BinaryReader reader)
		{
			int stored = reader.ReadUInt16();
			Blooms = (byte)Math.Min((int)reader.ReadByte(), MaxBlooms);
			LastGain = reader.ReadByte();
			Level = (byte)Math.Min((int)reader.ReadByte(), 1);
			Tune[0] = CrystalData.Read(reader);
			Tune[1] = CrystalData.Read(reader);
			Stored = Math.Clamp(stored, 0, Capacity);
		}
	}

	/// <summary>魔力池 (3x2). Mouse over shows the mana; it needs no right-click.</summary>
	public abstract class PoolTileBase : ModTile
	{
		/// <summary>The colour on the map.</summary>
		protected virtual Color MapColor => new(90, 130, 220);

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
			AddMapEntry(MapColor, CreateMapEntryName());
			DustType = DustID.Stone;
		}

		public static ManaPoolTE Find(int i, int j)
		{
			Point16 tl = TileObjectData.TopLeft(i, j);
			return TileEntity.ByPosition.TryGetValue(tl, out TileEntity te) ? te as ManaPoolTE : null;
		}

		public override void KillMultiTile(int i, int j, int frameX, int frameY)
		{
			ManaPoolTE te = Find(i, j);
			// M3 T2-A: the tuning crystals go back into the world; only the side that owns the world spawns items.
			if (te != null && Main.netMode != NetmodeID.MultiplayerClient) {
				for (int s = 0; s < te.Tune.Length; s++)
					if (!te.Tune[s].IsEmpty)
						Item.NewItem(new EntitySource_TileBreak(i, j), new Rectangle(i * 16, j * 16, 48, 32), ArcaneCrystal.Make(te.Tune[s]));
			}
			ModContent.GetInstance<ManaPoolTE>().Kill(i, j);
		}

		public override bool RightClick(int i, int j)
		{
			ManaPoolTE te = Find(i, j);
			return te != null && TuningNet.ClientPoolInteract(te, Main.LocalPlayer);
		}

		public override void MouseOver(int i, int j)
		{
			Player player = Main.LocalPlayer;
			player.cursorItemIconEnabled = true;
			player.cursorItemIconID = ModContent.ItemType<ManaPoolItem>();
			Common.HoverLine.Remember();
			ManaPoolTE te = Find(i, j);
			if (te != null)
				player.cursorItemIconText = B2Text.Get("Mana.PoolLine").Format(te.Stored, te.Capacity, te.Blooms, te.LastGain) + ManaPoolTuning.HoverLines(te);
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

	/// <summary>魔力池 (3x2). Right-click with a crystal tunes it (R7); with the deep pool ring it becomes a deep pool.</summary>
	public sealed class ManaPoolTile : PoolTileBase
	{
	}

	/// <summary>深池 (3x2, M3 T2-A, design 5.5): what a mana pool becomes with the upgrade ring (capacity 3000, two tuning slots). Drops the pool and the ring when mined.</summary>
	public sealed class DeepPoolTile : PoolTileBase
	{
		protected override Color MapColor => new(110, 100, 230);

		public override IEnumerable<Item> GetItemDrops(int i, int j)
		{
			yield return new Item(ModContent.ItemType<ManaPoolItem>());
			yield return new Item(ModContent.ItemType<DeepPoolUpgrade>());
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

		public override void OnModLoad()
		{
			ManaNetwork.RegisterFinder(FindPool);
			ArcaneNet.Register(ArcaneMessageType.PoolRegenRequest, NetReceiver.Server, (r, from) => {
				if (from >= 0 && from < Main.maxPlayers)
					Main.player[from].GetModPlayer<ManaPoolPlayer>().Request(r.ReadByte());
			});
			ArcaneNet.Register(ArcaneMessageType.PoolRegenGrant, NetReceiver.Client, (r, _) =>
				Main.LocalPlayer.GetModPlayer<ManaPoolPlayer>().Receive(r.ReadByte(), r.ReadByte()));
			ArcaneNet.Register(ArcaneMessageType.PoolRegenReturn, NetReceiver.Server, (r, from) => {
				if (from >= 0 && from < Main.maxPlayers)
					Main.player[from].GetModPlayer<ManaPoolPlayer>().ReturnUnused(r.ReadByte(), r.ReadByte());
			});
		}

		public override void OnWorldLoad()
		{
			pools.Clear();
			timer = 0;
		}

		public override void OnWorldUnload()
		{
			pools.Clear();
			ManaPoolTuning.Forget();
		}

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

		/// <summary>The closest live pool. Clients can receive a replacement TE before the next cache refresh.</summary>
		public static ManaPoolTE Serving(Player p) =>
			p.active && !p.dead && p.statMana < p.statManaMax2 ? Closest(p.Center) : null;

		internal static ManaPoolTE Closest(Vector2 center)
		{
			ManaPoolTE best = null;
			float bestD = float.MaxValue;
			foreach (ManaPoolTE cached in pools) {
				if (!TileEntity.ByID.TryGetValue(cached.ID, out TileEntity live) || live is not ManaPoolTE pool || !pool.InRange(center))
					continue;
				float d = Vector2.DistanceSquared(center, pool.Center);
				if (d < bestD || (d == bestD && pool.ID < best.ID)) {
					bestD = d;
					best = pool;
				}
			}
			return best;
		}
	}

	/// <summary>One transfer per player per second. Only the owning client knows the current mana deficit.</summary>
	public sealed class ManaPoolPlayer : ModPlayer
	{
		private int ticks;
		private uint? lastPeriod;
		private ManaPoolTE source;
		private byte grantId;
		private int granted;

		public override void OnEnterWorld()
		{
			ticks = granted = 0;
			lastPeriod = null;
			source = null;
		}

		public override void PostUpdate()
		{
			if (Player.whoAmI != Main.myPlayer)
				return;
			ManaPoolTuning.RefreshLocal(Player);
			if (++ticks < 60)
				return;
			ticks = 0;
			if (ManaPoolSystem.Serving(Player) == null)
				return;
			int missing = Player.statManaMax2 - Player.statMana;
			if (Main.netMode == NetmodeID.SinglePlayer)
				Request(missing);
			else {
				ModPacket p = ArcaneNet.Start(ArcaneMessageType.PoolRegenRequest);
				p.Write((byte)Math.Min(missing, byte.MaxValue));
				p.Send();
			}
		}

		internal int Draw(Vector2 center, int missing, int rate, uint now)
		{
			uint period = now / 60;
			if (missing <= 0 || lastPeriod == period)
				return 0;
			var pool = ManaPoolSystem.Closest(center);
			if (pool == null)
				return 0;
			int amount = Math.Min(pool.Stored, Math.Min(missing, rate));
			if (amount <= 0 || !pool.TryDraw(amount))
				return 0;
			lastPeriod = period;
			source = pool;
			granted = amount;
			grantId++;
			return amount;
		}

		internal void Request(int missing)
		{
			if (!Player.active || Player.dead)
				return;
			int amount = Draw(Player.Center, missing, (int)ArcaneLimits.ClampManaRegen(ManaPoolTE.RegenPerSecond), Main.GameUpdateCount);
			if (amount == 0)
				return;
			if (Main.netMode == NetmodeID.SinglePlayer) {
				Receive(grantId, amount);
				return;
			}
			ModPacket p = ArcaneNet.Start(ArcaneMessageType.PoolRegenGrant);
			p.Write(grantId);
			p.Write((byte)amount);
			p.Send(Player.whoAmI);
		}

		internal void Receive(byte id, int amount)
		{
			int used = Player.active && !Player.dead ? Math.Clamp(Player.statManaMax2 - Player.statMana, 0, amount) : 0;
			Player.statMana += used;
			if (used == amount)
				return;
			if (Main.netMode == NetmodeID.SinglePlayer) {
				ReturnUnused(id, amount - used);
				return;
			}
			ModPacket p = ArcaneNet.Start(ArcaneMessageType.PoolRegenReturn);
			p.Write(id);
			p.Write((byte)(amount - used));
			p.Send();
		}

		internal void ReturnUnused(byte id, int amount)
		{
			if (id != grantId || amount <= 0 || amount > granted || source == null)
				return;
			if (TileEntity.ByID.TryGetValue(source.ID, out TileEntity live) && live == source)
				source.ReturnMana(amount);
			source = null;
			granted = 0;
		}
	}
}
