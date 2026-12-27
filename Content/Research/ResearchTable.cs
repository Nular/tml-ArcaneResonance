using System;
using System.Collections.Generic;
using System.IO;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Common.Net;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Save;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.ObjectData;

namespace ArcaneResonance.Content.Research
{
	/// <summary>研究桌 (3x2). Right-click asks the server for the table lock, then opens the hex board.</summary>
	public sealed class ResearchTableTile : ModTile
	{
		public override void SetStaticDefaults()
		{
			Main.tileFrameImportant[Type] = true;
			Main.tileNoAttach[Type] = true;
			Main.tileTable[Type] = true;
			Main.tileLavaDeath[Type] = true;
			TileID.Sets.HasOutlines[Type] = false;
			TileObjectData.newTile.CopyFrom(TileObjectData.Style3x2);
			TileObjectData.newTile.CoordinateHeights = new[] { 16, 16 };
			TileObjectData.newTile.HookPostPlaceMyPlayer = ModContent.GetInstance<ResearchTableEntity>().Generic_HookPostPlaceMyPlayer;
			TileObjectData.addTile(Type);
			AddMapEntry(new Color(140, 95, 55), CreateMapEntryName());
			DustType = DustID.WoodFurniture;
		}

		public override void KillMultiTile(int i, int j, int frameX, int frameY) =>
			ModContent.GetInstance<ResearchTableEntity>().Kill(i, j);

		public override bool RightClick(int i, int j)
		{
			ResearchUISystem.RequestOpen(TileObjectData.TopLeft(i, j));
			return true;
		}

		public override void MouseOver(int i, int j)
		{
			Player player = Main.LocalPlayer;
			player.noThrow = 2;
			player.cursorItemIconEnabled = true;
			player.cursorItemIconID = ModContent.ItemType<ResearchTableItem>();
			Common.HoverLine.Remember();
		}
	}

	public sealed class ResearchTableItem : ModItem
	{
		public override void SetDefaults()
		{
			Item.DefaultToPlaceableTile(ModContent.TileType<ResearchTableTile>());
			Item.width = 32;
			Item.height = 24;
			Item.value = Item.sellPrice(silver: 30);
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddRecipeGroup(RecipeGroupID.Wood, 15)
				.AddIngredient(ItemID.Torch, 3)
				.AddTile(TileID.WorkBenches)
				.Register();
		}
	}

	/// <summary>
	/// The table's board, server authoritative (chosen-design 10.1): which note is on it, the placed hexes, and the lock.
	/// One player at a time; the lock is freed when they close the panel, walk away (12 tiles), die, leave, or do
	/// nothing for 60 s. The board is saved with the world; the lock is not.
	/// Aspect points are personal and client side, so the server checks the board and the lock, and the client
	/// pays the cost when the server says the note is complete.
	/// </summary>
	public sealed class ResearchTableEntity : ModTileEntity
	{
		public const int SaveVersion = 1;
		public const int IdleUnlockTicks = 60 * 60;
		public const float LockRange = 12 * 16f;

		public int LockedBy = -1;
		public int Note = -1;
		public byte[] Board = HexBoard.NewBoard();
		private int idle;

		public Vector2 Center => new(Position.X * 16 + 24, Position.Y * 16 + 16);

		public ResearchNote CurrentNote => Note >= 0 && Note < ResearchData.Notes.Length ? ResearchData.Notes[Note] : null;

		public override bool IsTileValidForEntity(int x, int y)
		{
			Tile t = Main.tile[x, y];
			return t.HasTile && (t.TileType == ModContent.TileType<ResearchTableTile>() || t.TileType == ModContent.TileType<ResearchDeskTile>())
				&& t.TileFrameX % 54 == 0 && t.TileFrameY == 0;
		}

		/// <summary>Table level (M2 A1): 1 = research table, 2 = research desk. Read from the tile, so nothing new is saved.</summary>
		public int Tier => WorldGen.InWorld(Position.X, Position.Y) && Main.tile[Position.X, Position.Y].TileType == ModContent.TileType<ResearchDeskTile>() ? 2 : 1;

		// The middle tile in the top row is the sampling point for both the placed desk and its cursor hint.
		internal static Point AuraCell(int left, int top) => Common.Aura.AuraGrid.CellOfTile(left + 1, top);
		internal static int AuraShortage(int aura) => Math.Max(0, ResearchData.Tier2Aura - aura);

		/// <summary>Aura of the table's cell (server: whole grid; client: the synced region around the player).</summary>
		public int Aura
		{
			get {
				var cell = AuraCell(Position.X, Position.Y);
				return Common.Aura.AuraSystem.GetAura(cell.X, cell.Y);
			}
		}

		/// <summary>Why this table cannot take the note (level or aura), or null when it can.</summary>
		public string TierProblem(ResearchNote note)
		{
			if (note.Tier <= 1)
				return null;
			if (Tier < note.Tier)
				return ResearchText.Get("Table.NeedDesk").Value;
			if (!Common.Aura.AuraSystem.HasReading(AuraCell(Position.X, Position.Y)))
				return ResearchText.Get("Table.WaitAura").Value;
			int aura = Aura;
			if (AuraShortage(aura) > 0)
				return ResearchText.Format("Table.NeedAura", ResearchData.Tier2Aura, aura);
			return null;
		}

		public static ResearchTableEntity Find(Point16 topLeft) =>
			TileEntity.ByPosition.TryGetValue(topLeft, out TileEntity te) ? te as ResearchTableEntity : null;

		/// <summary>Server / single player only.</summary>
		public override void Update()
		{
			if (LockedBy < 0)
				return;
			Player p = LockedBy < Main.maxPlayers ? Main.player[LockedBy] : null;
			if (p == null || !p.active || p.dead || p.Distance(Center) > LockRange || ++idle > IdleUnlockTicks) {
				LockedBy = -1;
				idle = 0;
				Sync();
			}
		}

		public void Touch() => idle = 0;

		public void ClearBoard() => Array.Fill(Board, HexBoard.Empty);

		public void Sync()
		{
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.TileEntitySharing, -1, -1, null, ID, Position.X, Position.Y);
		}

		public override void SaveData(TagCompound tag)
		{
			ArcaneSave.Write(tag, "data", SaveVersion, t => {
				ResearchNote note = CurrentNote;
				t["note"] = note?.Id ?? "";
				var cells = new List<TagCompound>();
				for (int i = 0; i < Board.Length; i++)
					if (Board[i] != HexBoard.Empty)
						cells.Add(new TagCompound { ["c"] = (byte)i, ["a"] = AspectRegistry.Get(Board[i]).Name });
				t["cells"] = cells;
			});
		}

		public override void LoadData(TagCompound tag)
		{
			ArcaneSave.Read(tag, "data", SaveVersion, t => {
				Note = ResearchData.NoteIndex(t.GetString("note"));
				ClearBoard();
				foreach (TagCompound c in t.GetList<TagCompound>("cells")) {
					int i = c.GetByte("c");
					if (i < Board.Length && AspectRegistry.TryGet(c.GetString("a"), out AspectDef def))
						Board[i] = (byte)def.Id;
				}
			});
		}

		public override void NetSend(BinaryWriter writer)
		{
			writer.Write((short)LockedBy);
			writer.Write((byte)(Note < 0 ? 255 : Note));
			writer.Write(Board);
		}

		public override void NetReceive(BinaryReader reader)
		{
			LockedBy = reader.ReadInt16();
			byte n = reader.ReadByte();
			Note = n == 255 || n >= ResearchData.Notes.Length ? -1 : n;
			byte[] b = reader.ReadBytes(HexBoard.Count);
			if (b.Length == HexBoard.Count)
				Board = b;
		}
	}

	/// <summary>
	/// Table messages. Client functions send a request; in single player they call the server function directly,
	/// so both paths run the same code. Every server handler clamps its input and checks the lock owner.
	/// </summary>
	public sealed class ResearchTableNet : ModSystem
	{
		public override void OnModLoad()
		{
			ResearchData.Validate();
			ArcaneNet.Register(ResearchMsg.TableOpen, NetReceiver.Server, (r, from) => ServerOpen(from, ReadPos(r)));
			ArcaneNet.Register(ResearchMsg.TableClose, NetReceiver.Server, (r, from) => ServerClose(from, ReadPos(r)));
			ArcaneNet.Register(ResearchMsg.TableSelectNote, NetReceiver.Server, (r, from) => {
				Point16 p = ReadPos(r);
				ServerSelect(from, p, r.ReadByte());
			});
			ArcaneNet.Register(ResearchMsg.TablePlace, NetReceiver.Server, (r, from) => {
				Point16 p = ReadPos(r);
				int cell = r.ReadByte();
				ServerPlace(from, p, cell, r.ReadByte());
			});
			ArcaneNet.Register(ResearchMsg.TableClear, NetReceiver.Server, (r, from) => ServerClear(from, ReadPos(r)));
			ArcaneNet.Register(ResearchMsg.TableComplete, NetReceiver.Server, (r, from) => {
				Point16 p = ReadPos(r);
				ServerComplete(from, p, r.ReadBoolean());
			});
			ArcaneNet.Register(ResearchMsg.TableLockResult, NetReceiver.Client, (r, from) => {
				Point16 p = ReadPos(r);
				bool ok = r.ReadBoolean();
				ResearchUISystem.OnLockResult(p, ok, r.ReadByte());
			});
			ArcaneNet.Register(ResearchMsg.TableCompleted, NetReceiver.Client, (r, from) => {
				Point16 p = ReadPos(r);
				int note = r.ReadByte();
				bool assisted = r.ReadBoolean();
				int tier = r.ReadByte();
				var cost = new AspectList();
				int n = r.ReadByte();
				for (int i = 0; i < n; i++) {
					int a = r.ReadByte();
					int amount = r.ReadUInt16();
					if (a < AspectRegistry.Count)
						cost.Add(a, amount);
				}
				byte[] board = r.ReadBytes(HexBoard.Count);
				ClientCompleted(p, note, assisted, cost, board.Length == HexBoard.Count ? board : null, tier);
			});
		}

		private static Point16 ReadPos(BinaryReader r) => new(r.ReadInt16(), r.ReadInt16());

		private static ModPacket Start(ResearchMsg msg, Point16 p)
		{
			ModPacket packet = ArcaneNet.Start(msg);
			packet.Write(p.X);
			packet.Write(p.Y);
			return packet;
		}

		private static bool Single => Main.netMode == NetmodeID.SinglePlayer;

		// ---------- client side ----------

		public static void SendOpen(Point16 p)
		{
			if (Single)
				ServerOpen(Main.myPlayer, p);
			else
				Start(ResearchMsg.TableOpen, p).Send();
		}

		public static void SendClose(Point16 p)
		{
			if (Single)
				ServerClose(Main.myPlayer, p);
			else
				Start(ResearchMsg.TableClose, p).Send();
		}

		public static void SendSelect(Point16 p, int note)
		{
			if (Single) {
				ServerSelect(Main.myPlayer, p, note);
				return;
			}
			ModPacket packet = Start(ResearchMsg.TableSelectNote, p);
			packet.Write((byte)note);
			packet.Send();
		}

		public static void SendPlace(Point16 p, int cell, int aspect)
		{
			if (Single) {
				ServerPlace(Main.myPlayer, p, cell, aspect);
				return;
			}
			ModPacket packet = Start(ResearchMsg.TablePlace, p);
			packet.Write((byte)cell);
			packet.Write((byte)aspect);
			packet.Send();
		}

		public static void SendClear(Point16 p)
		{
			if (Single)
				ServerClear(Main.myPlayer, p);
			else
				Start(ResearchMsg.TableClear, p).Send();
		}

		public static void SendComplete(Point16 p, bool assisted)
		{
			if (Single) {
				ServerComplete(Main.myPlayer, p, assisted);
				return;
			}
			ModPacket packet = Start(ResearchMsg.TableComplete, p);
			packet.Write(assisted);
			packet.Send();
		}

		/// <summary>Apply a confirmed note once. Check all balances before spending any points.</summary>
		internal static bool TryLearn(ArcanePlayer ap, ResearchNote note, AspectList cost, out AspectList missing, byte[] board = null)
		{
			missing = ResearchAdvice.Missing(cost, ap.AspectPoints, board == null ? null : HexBoard.Pieces(note, board));
			if (ap.IsUnlocked(note.Id) || missing.Count != 0)
				return false;
			foreach ((int a, int n) in cost.Entries)
				ap.AspectPoints.TrySpend(a, n);
			ap.Unlock(note.Id);
			foreach (string id in note.Unlocks)
				ap.Unlock(id);
			return true;
		}

		/// <summary>
		/// The server finished the note: pay the cost and unlock. Local player only.
		/// M1 review 1.10: the server has already cleared the board. When the points ran short in between (spent elsewhere),
		/// the note and the placed hexes are put back through the normal select / place requests, so nothing is lost.
		/// </summary>
		private static void ClientCompleted(Point16 p, int noteIndex, bool assisted, AspectList cost, byte[] board, int tier)
		{
			if (noteIndex >= ResearchData.Notes.Length || board == null)
				return;
			ResearchNote note = ResearchData.Notes[noteIndex];
			Player player = Main.LocalPlayer;
			ArcanePlayer ap = player.Arcane();
			if (!TryLearn(ap, note, cost, out AspectList missing, assisted ? null : board)) {
				if (!ap.IsUnlocked(note.Id)) {
					Main.NewText(ResearchAdvice.Hint(player.Research(), missing), Color.IndianRed);
					RestoreBoard(p, noteIndex, board);
				}
				return;
			}
			ResearchData.RaiseNoteComplete(player, note.Id); // M4 T0 0-16
			Color gold = AspectRegistry.Get(AspectRegistry.Order).Color;
			string learned = ResearchText.Format("Table.Learned", note.Name);
			if (note.Id == Common.Research.ResearchIds.NoteGlyphsFirst)
				learned += " " + ResearchText.Get("Table.AfterFirstGlyphs").Value;
			Main.NewText(learned, gold);
			SoundEngine.PlaySound(SoundID.Item4);
			if (!Main.dedServ) {
				FxParticles.Burst(player.Center, 40, 4f, gold, 0.35f, 30, layer: FxLayer.BehindProjectiles,
					intensity: FxSafety.Intensity(Main.myPlayer, player.Center, 64f));
				ResearchTableFx.Completed(p, tier, note);
			}
		}

		/// <summary>M1 review 1.10: put the note and its hexes back on the table we still hold.</summary>
		private static void RestoreBoard(Point16 p, int noteIndex, byte[] board)
		{
			if (board == null)
				return;
			ResearchTableEntity te = ResearchTableEntity.Find(p);
			if (te == null || te.LockedBy != Main.myPlayer)
				return;
			SendSelect(p, noteIndex);
			ResearchNote note = ResearchData.Notes[noteIndex];
			for (int i = 0; i < board.Length; i++)
				if (board[i] != HexBoard.Empty && HexBoard.IsOpen(note, i))
					SendPlace(p, i, board[i]);
		}

		// ---------- server side (server or single player) ----------

		private static bool ValidPlayer(int from) => from >= 0 && from < Main.maxPlayers && Main.player[from].active;

		/// <summary>The table at p, creating its entity for tables placed before A1 (they had none).</summary>
		private static ResearchTableEntity Table(Point16 p, bool create)
		{
			if (!WorldGen.InWorld(p.X, p.Y, 2))
				return null;
			ResearchTableEntity te = ResearchTableEntity.Find(p);
			if (te != null || !create)
				return te;
			var proto = ModContent.GetInstance<ResearchTableEntity>();
			if (!proto.IsTileValidForEntity(p.X, p.Y))
				return null;
			int id = proto.Place(p.X, p.Y);
			te = TileEntity.ByID.TryGetValue(id, out TileEntity e) ? e as ResearchTableEntity : null;
			te?.Sync();
			return te;
		}

		/// <summary>The table only when <paramref name="from"/> holds its lock.</summary>
		private static ResearchTableEntity Owned(int from, Point16 p)
		{
			if (!ValidPlayer(from))
				return null;
			ResearchTableEntity te = Table(p, create: false);
			if (te == null || te.LockedBy != from)
				return null;
			te.Touch();
			return te;
		}

		private static void ServerOpen(int from, Point16 p)
		{
			if (!ValidPlayer(from))
				return;
			ResearchTableEntity te = Table(p, create: true);
			bool ok = te != null && Main.player[from].Distance(te.Center) <= ResearchTableEntity.LockRange
				&& (te.LockedBy < 0 || te.LockedBy == from);
			if (ok) {
				te.LockedBy = from;
				te.Touch();
				te.Sync();
			}
			int holder = te?.LockedBy ?? -1;
			if (Single) {
				ResearchUISystem.OnLockResult(p, ok, (byte)Math.Max(0, holder));
				return;
			}
			ModPacket packet = Start(ResearchMsg.TableLockResult, p);
			packet.Write(ok);
			packet.Write((byte)Math.Max(0, holder));
			packet.Send(from);
		}

		private static void ServerClose(int from, Point16 p)
		{
			ResearchTableEntity te = Owned(from, p);
			if (te == null)
				return;
			te.LockedBy = -1;
			te.Sync();
		}

		private static void ServerSelect(int from, Point16 p, int note)
		{
			ResearchTableEntity te = Owned(from, p);
			if (te == null || note < 0 || note >= ResearchData.Notes.Length || note == te.Note)
				return;
			ArcanePlayer ap = Main.player[from].Arcane();
			if (!ResearchData.Notes[note].RequirementsMet(ap) || te.TierProblem(ResearchData.Notes[note]) != null)
				return;
			te.Note = note;
			te.ClearBoard();
			te.Sync();
		}

		private static void ServerPlace(int from, Point16 p, int cell, int aspect)
		{
			ResearchTableEntity te = Owned(from, p);
			ResearchNote note = te?.CurrentNote;
			if (note == null || !HexBoard.IsOpen(note, cell))
				return;
			if (aspect != HexBoard.Empty && (aspect < 0 || aspect >= AspectRegistry.Count))
				return;
			if (te.Board[cell] == aspect)
				return;
			te.Board[cell] = (byte)aspect;
			te.Sync();
		}

		private static void ServerClear(int from, Point16 p)
		{
			ResearchTableEntity te = Owned(from, p);
			if (te == null)
				return;
			te.ClearBoard();
			te.Sync();
		}

		private static void ServerComplete(int from, Point16 p, bool assisted)
		{
			ResearchTableEntity te = Owned(from, p);
			ResearchNote note = te?.CurrentNote;
			// A shared board may have changed hands, or the cell may have lost aura since selection.
			if (note == null || !note.RequirementsMet(Main.player[from].Arcane()) || te.TierProblem(note) != null)
				return;
			if (!assisted && !HexBoard.Solved(note, te.Board))
				return;
			AspectList cost = HexBoard.Cost(note, assisted, te.Tier);
			int index = te.Note;
			byte[] board = (byte[])te.Board.Clone();
			te.Note = -1;
			te.ClearBoard();
			te.Sync();
			if (Single) {
				ClientCompleted(p, index, assisted, cost, board, te.Tier);
				return;
			}
			ModPacket packet = Start(ResearchMsg.TableCompleted, p);
			packet.Write((byte)index);
			packet.Write(assisted);
			packet.Write((byte)te.Tier);
			packet.Write((byte)cost.Count);
			foreach ((int a, int n) in cost.Entries) {
				packet.Write((byte)a);
				packet.Write((ushort)Math.Clamp(n, 0, ushort.MaxValue));
			}
			packet.Write(board);
			packet.Send(from);
		}
	}
}
