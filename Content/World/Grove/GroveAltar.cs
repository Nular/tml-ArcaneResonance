using System;
using System.Collections.Generic;
using System.IO;
using ArcaneResonance.Common;
using ArcaneResonance.Common.Configs;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Common.Save;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.ObjectData;

namespace ArcaneResonance.Content.World.Grove
{
	/// <summary>
	/// 林地祭坛 tile entity: one standing altar grows one grove (round3-plan 2.4 T2-B).
	/// Authority: server / single player. <see cref="Update"/> only runs there (vanilla does not tick tile entities on clients); it asks
	/// <see cref="GroveWorld.Step"/> for one conversion batch every few ticks and raises <see cref="Radius"/> when the disk is full.
	/// Clients get <see cref="Radius"/> through the vanilla TileEntitySharing message (<see cref="NetSend"/>), for the hover line and the
	/// "is this tile in a grove" question (<see cref="Covers"/>); they never change tiles.
	/// Mining the altar kills the entity: expansion stops, converted blocks stay (the grove is reversible only by a purification circle).
	/// </summary>
	public sealed class GroveAltarTE : ModTileEntity
	{
		public const int SaveVersion = 1;

		/// <summary>The disk the altar starts with, in tiles.</summary>
		public const int BaseRadius = 6;

		/// <summary>
		/// At most this many altars grow at once in one world (the lowest entity ids); the rest wait until one is mined.
		/// shortcut: a fixed world cap instead of a per-player one; raise it if hand tests ask for more.
		/// </summary>
		public const int MaxAltars = 8;

		/// <summary>Reached radius, tiles. Server writes it, clients read it.</summary>
		public int Radius;

		/// <summary>Server only: ticks since the last batch, and consecutive batches that found nothing to convert.</summary>
		internal int Timer, Miss;

		public Point Middle => new(Position.X + 1, Position.Y + 1);

		public Vector2 Center => new(Position.X * 16 + 16, Position.Y * 16 + 16);

		/// <summary>The largest radius this world allows (server setting ArcaneGroveRadius, 20~80).</summary>
		public static int MaxRadius => Math.Clamp(ArcaneServerConfig.Instance.ArcaneGroveRadius, 20, 80);

		public override bool IsTileValidForEntity(int x, int y)
		{
			Tile t = Main.tile[x, y];
			return t.HasTile && t.TileType == ModContent.TileType<GroveAltarTile>() && t.TileFrameX == 0 && t.TileFrameY == 0;
		}

		public override void Update()
		{
			if (Main.netMode != NetmodeID.MultiplayerClient)
				GroveWorld.Step(this);
		}

		/// <summary>Server / single player: tells clients the radius changed.</summary>
		internal void Sync()
		{
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.TileEntitySharing, -1, -1, null, ID, Position.X, Position.Y);
		}

		public override void OnKill() => ForgetAll();

		public override void SaveData(TagCompound tag) =>
			ArcaneSave.Write(tag, "data", SaveVersion, t => t["r"] = Radius);

		public override void LoadData(TagCompound tag) =>
			ArcaneSave.Read(tag, "data", SaveVersion, t => Radius = Math.Clamp(t.GetInt("r"), 0, 80));

		public override void NetSend(BinaryWriter writer) => writer.Write((byte)Math.Clamp(Radius, 0, 255));

		public override void NetReceive(BinaryReader reader) => Radius = reader.ReadByte();

		// ---------- the list of altars ----------

		private static readonly List<GroveAltarTE> all = new();
		private static int cachedCount = -1;
		private static uint cachedTick;
		private const int RescanTicks = 60;

		/// <summary>
		/// Every grove altar in the world, lowest id first, so per-tick code does not walk all of TileEntity.ByID. Rebuilt when the number of
		/// tile entities changes and at least once a second (same scheme as RiteCoreTE.All, which also works on clients).
		/// </summary>
		public static List<GroveAltarTE> All
		{
			get {
				if (TileEntity.ByID.Count != cachedCount || Main.GameUpdateCount - cachedTick >= RescanTicks) {
					all.Clear();
					foreach (TileEntity te in TileEntity.ByID.Values)
						if (te is GroveAltarTE a)
							all.Add(a);
					all.Sort((a, b) => a.ID.CompareTo(b.ID));
					cachedCount = TileEntity.ByID.Count;
					cachedTick = Main.GameUpdateCount;
				}
				else
					all.RemoveAll(IsGone);
				return all;
			}
		}

		private static readonly Predicate<GroveAltarTE> IsGone = a => !TileEntity.ByID.TryGetValue(a.ID, out TileEntity live) || live != a;

		/// <summary>Drops the cache (world unload, an altar mined).</summary>
		internal static void ForgetAll()
		{
			all.Clear();
			cachedCount = -1;
		}

		/// <summary>True when this altar is one of the first <see cref="MaxAltars"/> in the world.</summary>
		public static bool IsActive(GroveAltarTE te) => All.IndexOf(te) is >= 0 and < MaxAltars;

		/// <summary>True when the tile lies inside the reached radius of a growing altar. Any side.</summary>
		public static bool Covers(int x, int y)
		{
			List<GroveAltarTE> list = All;
			int n = Math.Min(list.Count, MaxAltars);
			for (int i = 0; i < n; i++) {
				GroveAltarTE a = list[i];
				int dx = x - a.Middle.X, dy = y - a.Middle.Y;
				if (dx * dx + dy * dy <= a.Radius * a.Radius)
					return true;
			}
			return false;
		}
	}

	/// <summary>
	/// 林地祭坛 (2x2). Placed where the grove should grow; the 林地 rite (<see cref="GroveRite"/>) is what makes the item.
	/// Hover shows the reached radius. Light and the leaf glow are drawn here; the falling leaves come from <see cref="GroveFx"/> (tick based).
	/// </summary>
	public sealed class GroveAltarTile : ModTile
	{
		public override string LocalizationCategory => "M3B.Tiles";

		public static readonly Color LeafGreen = new(120, 235, 160);

		public override void SetStaticDefaults()
		{
			Main.tileFrameImportant[Type] = true;
			Main.tileNoAttach[Type] = true;
			Main.tileLavaDeath[Type] = false;
			Main.tileLighted[Type] = true;
			TileObjectData.newTile.CopyFrom(TileObjectData.Style2x2);
			TileObjectData.newTile.Origin = new Point16(0, 1);
			TileObjectData.newTile.CoordinateHeights = new[] { 16, 16 };
			TileObjectData.newTile.HookPostPlaceMyPlayer = ModContent.GetInstance<GroveAltarTE>().Generic_HookPostPlaceMyPlayer;
			TileObjectData.addTile(Type);
			AddMapEntry(new Color(110, 200, 140), CreateMapEntryName());
			DustType = DustID.Grass;
		}

		public static GroveAltarTE Find(int i, int j)
		{
			Point16 tl = TileObjectData.TopLeft(i, j);
			return TileEntity.ByPosition.TryGetValue(tl, out TileEntity te) ? te as GroveAltarTE : null;
		}

		public override void KillMultiTile(int i, int j, int frameX, int frameY) =>
			ModContent.GetInstance<GroveAltarTE>().Kill(i, j);

		public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
		{
			r = 0.10f;
			g = 0.32f;
			b = 0.18f;
		}

		/// <summary>The leaf glow of the altar: drawn once, from the top-left tile, additive, and slow (real time, draw-only motion).</summary>
		public override void PostDraw(int i, int j, SpriteBatch spriteBatch)
		{
			Tile t = Main.tile[i, j];
			if (t.TileFrameX != 0 || t.TileFrameY != 0 || FxTextures.Glow == null)
				return;
			float pulse = 0.5f + 0.5f * MathF.Sin(Main.GlobalTimeWrappedHourly * 1.6f);
			Vector2 zero = Main.drawToScreen ? Vector2.Zero : new Vector2(Main.offScreenRange);
			Vector2 centre = new Vector2(i * 16 + 16, j * 16 + 16) - Main.screenPosition + zero;
			Texture2D glow = FxTextures.Glow;
			spriteBatch.Draw(glow, centre, null, FxColor.Glow(LeafGreen, 0.22f + 0.12f * pulse), 0f, glow.Size() / 2f, 0.9f + 0.1f * pulse, SpriteEffects.None, 0f);
		}

		/// <summary>The cursor shows the altar item and "reached / largest radius"; the line is remembered so it does not flicker at 240 Hz.</summary>
		public override void MouseOver(int i, int j)
		{
			Player player = Main.LocalPlayer;
			player.cursorItemIconEnabled = true;
			player.cursorItemIconID = ModContent.ItemType<GroveAltarItem>();
			HoverLine.Remember();
			GroveAltarTE te = Find(i, j);
			player.cursorItemIconText = te == null ? "" : GroveText.Hover.Format(te.Radius, GroveAltarTE.MaxRadius);
		}
	}

	public sealed class GroveAltarItem : ModItem
	{
		public override string LocalizationCategory => "M3B.Items";

		public override void SetDefaults()
		{
			Item.DefaultToPlaceableTile(ModContent.TileType<GroveAltarTile>());
			Item.width = 28;
			Item.height = 30;
			Item.maxStack = 9;
			Item.rare = ItemRarityID.Pink;
			Item.value = Item.sellPrice(gold: 2);
		}
	}
}
