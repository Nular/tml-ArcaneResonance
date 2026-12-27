using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Configs;
using ArcaneResonance.Common.Net;
using ArcaneResonance.Common.Save;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Chat;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Common.Aura
{
	/// <summary>
	/// World data: the aura grid. Server authoritative (chosen-design 10.2):
	/// only the server (or single player) calls the setters; clients receive regions and deltas.
	/// </summary>
	public sealed class AuraSystem : ModSystem
	{
		/// <summary>
		/// 2: adds the "base" layer (natural aura). Version 1 saves get Base = current aura.
		/// 3 (M3 S2): adds "drainNoticeGiven" (a world saved before S2 gets the one-time chat notice, design 2.4 / section 8).
		/// 4: adds prepaid half-points for dissonance.
		/// </summary>
		public const int SaveVersion = 4;

		/// <summary>Ticks between two <see cref="AuraFlow"/> steps (5 s).</summary>
		public const int FlowInterval = 300;

		/// <summary>Aura of a cell before seeding, and everywhere when backfill is off.</summary>
		public const ushort DefaultAura = 200;

		/// <summary>Largest region one request may ask for, in cells (64*40*5 B = 12.8 KB per packet).</summary>
		public const int MaxRegionW = 64, MaxRegionH = 40;

		private const int DeltaInterval = 90; // ticks between delta broadcasts (1.5 s)
		private const int MaxDeltaPerPacket = 2000;

		public static AuraGrid Grid { get; private set; }

		private static readonly HashSet<int> dirty = new();
		private static int deltaTimer;

		// ---------- public API ----------

		public static ushort GetAura(int cx, int cy) => Grid != null && Grid.InBounds(cx, cy) ? Grid.Aura[Grid.Index(cx, cy)] : (ushort)0;

		public static byte GetTendency(int cx, int cy) => Grid != null && Grid.InBounds(cx, cy) ? Grid.Tendency[Grid.Index(cx, cy)] : AspectRegistry.None;

		/// <summary>
		/// Server / single player only. Sets the cell's aura AND its natural level (Base), so the value stays:
		/// for the debugger and admin tools. Gameplay drains and surges use <see cref="AddAura"/>, which heals back.
		/// </summary>
		public static void SetAura(int cx, int cy, int value)
		{
			if (!CanWrite(cx, cy))
				return;
			int idx = Grid.Index(cx, cy);
			Grid.Aura[idx] = (ushort)Math.Clamp(value, 0, AuraGrid.MaxValue);
			Grid.Base[idx] = Grid.Aura[idx];
			dirty.Add(idx);
		}

		/// <summary>Server / single player only. A temporary drain (negative) or surge; it spreads and heals back to Base (<see cref="AuraFlow"/>).</summary>
		public static void AddAura(int cx, int cy, int delta)
		{
			if (!CanWrite(cx, cy))
				return;
			int idx = Grid.Index(cx, cy);
			Grid.Aura[idx] = (ushort)Math.Clamp(Grid.Aura[idx] + delta, 0, AuraGrid.MaxValue);
			dirty.Add(idx);
		}

		/// <summary>Server / single player only. Raises (or lowers) the natural level and the current aura together, e.g. for a node.</summary>
		public static void AddBase(int cx, int cy, int delta)
		{
			if (!CanWrite(cx, cy))
				return;
			int idx = Grid.Index(cx, cy);
			Grid.Base[idx] = (ushort)Math.Clamp(Grid.Base[idx] + delta, 0, AuraGrid.MaxValue);
			Grid.Aura[idx] = (ushort)Math.Clamp(Grid.Aura[idx] + delta, 0, AuraGrid.MaxValue);
			dirty.Add(idx);
		}

		public static ushort GetDissonance(int cx, int cy) => Grid != null && Grid.InBounds(cx, cy) ? Grid.Dissonance[Grid.Index(cx, cy)] : (ushort)0;

		/// <summary>
		/// Dissonance (不谐) is on unless the server config <see cref="ArcaneServerConfig.Dissonance"/> turns it off.
		/// While off, nothing adds dissonance and what is left fades.
		/// </summary>
		public static bool DissonanceEnabled => ArcaneServerConfig.Instance.Dissonance;

		/// <summary>
		/// M3 S2 (design 2.4 R1/R2): mana blooms past the free 6 per cell and casting/alchemy/rites draw down aura while
		/// this is on. Off (server config AuraDrain) = M2 behaviour, nothing drains.
		/// </summary>
		public static bool DrainEnabled => ArcaneServerConfig.Instance.AuraDrain;

		/// <summary>Cells with half a point already paid towards the next rise in dissonance.</summary>
		private static readonly HashSet<int> dissonanceCredit = new();

		/// <summary>Server / single player only. Positive values are ignored while dissonance is off.</summary>
		public static void AddDissonance(int cx, int cy, int delta)
		{
			if (!CanWrite(cx, cy) || delta > 0 && !DissonanceEnabled)
				return;
			int idx = Grid.Index(cx, cy);
			int before = Grid.Dissonance[idx];
			Grid.Dissonance[idx] = (ushort)Math.Clamp(before + delta, 0, AuraGrid.MaxValue);
			dirty.Add(idx);
			int rise = Grid.Dissonance[idx] - before;
			if (rise > 0 && DrainEnabled)
				TryDrainHalfPoints(idx, rise, dissonanceCredit);
		}

		/// <summary>Charge in half-points. Round up once, then use the paid half on the next request.
		/// A refused cycle changes neither the balance nor the credit.</summary>
		internal static bool TryDrainHalfPoints(int idx, int halves, HashSet<int> credit)
		{
			if (halves <= 0)
				return true;
			if (Grid == null || Main.netMode == NetmodeID.MultiplayerClient || (uint)idx >= Grid.Aura.Length)
				return false;
			int due = halves - (credit.Contains(idx) ? 1 : 0);
			int charge = (due + 1) / 2;
			if (charge > 0) {
				if (Grid.Aura[idx] - charge < DrainedBelow)
					return false;
				Grid.Aura[idx] -= (ushort)charge;
				dirty.Add(idx);
			}
			if ((due & 1) == 1)
				credit.Add(idx);
			else
				credit.Remove(idx);
			return true;
		}

		/// <summary>Aura below this is 灵枯 (drained).</summary>
		public const int DrainedBelow = 100;

		/// <summary>Dissonance at or above this is "high": discord wisps appear, spells weaken.</summary>
		public const int HighDissonance = 300;

		/// <summary>
		/// Spell power multiplier of a cell for this mod's spells (chosen-design 8.3): drained -10%, dense up to +12%,
		/// high dissonance -10%. Scaled by the server config AuraAffectsSpells (Off = 1, Weak = half).
		/// </summary>
		public static float SpellFactor(int cx, int cy)
		{
			AuraSpellMode mode = ArcaneServerConfig.Instance.AuraAffectsSpells;
			if (mode == AuraSpellMode.Off || Grid == null)
				return 1f;
			int aura = GetAura(cx, cy);
			float f = aura < DrainedBelow ? -0.10f : Math.Clamp((aura - 400) / 600f, 0f, 1f) * 0.12f;
			if (GetDissonance(cx, cy) >= HighDissonance)
				f -= 0.10f;
			return 1f + (mode == AuraSpellMode.Weak ? f * 0.5f : f);
		}

		/// <summary>Server / single player: true once the grid is loaded or seeded for this world.</summary>
		public static bool IsReady => Grid != null && !needsSeed;

		/// <summary>Server / single player: raised right after the grid was (re)seeded from tiles; nodes re-apply their bonus here.</summary>
		public static event Action Seeded;

		/// <summary>Server / single player only.</summary>
		public static void SetTendency(int cx, int cy, byte aspect)
		{
			if (!CanWrite(cx, cy))
				return;
			int idx = Grid.Index(cx, cy);
			Grid.Tendency[idx] = aspect < AspectRegistry.Count ? aspect : AspectRegistry.None;
			dirty.Add(idx);
		}

		private static bool CanWrite(int cx, int cy) =>
			Main.netMode != NetmodeID.MultiplayerClient && Grid != null && Grid.InBounds(cx, cy);

		// ---------- lifecycle ----------

		public const string SaveKey = "core.aura";

		/// <summary>True until a saved grid is loaded; the first world tick then seeds the grid from the tiles.</summary>
		private static bool needsSeed;

		/// <summary>
		/// M3 S2 (section 8 "老世界"): true once the one-time R1/R2 drain notice has been given, or for a world that
		/// never needed it (freshly created after S2, so it never had the old no-drain behaviour).
		/// </summary>
		private static bool drainNoticeGiven = true;

		public override void OnModLoad()
		{
			ArcaneNet.Register(ArcaneMessageType.AuraRegionRequest, NetReceiver.Server, HandleRegionRequest);
			ArcaneNet.Register(ArcaneMessageType.AuraRegionSync, NetReceiver.Client, HandleRegionSync);
			ArcaneNet.Register(ArcaneMessageType.AuraCellDelta, NetReceiver.Client, HandleCellDelta);
		}

		public override void Unload() => Seeded = null;

		public override void ClearWorld()
		{
			Grid = null;
			receivedRegion = default;
			dirty.Clear();
			deltaTimer = 0;
			Array.Clear(lastRegionReply);
			flowTimer = 0;
			refreshTimer = 0;
			needsSeed = true;
			lastRequestCell = new Point(-9999, -9999);
			dissonanceCredit.Clear();
			drainNoticeGiven = true; // LoadWorldData flips this to false for a world saved before S2 existed
			AuraFlow.Reset();
		}

		public override void OnWorldLoad() => EnsureGrid();

		private static void EnsureGrid()
		{
			AuraGrid want = AuraGrid.ForWorldSize(Main.maxTilesX, Main.maxTilesY);
			if (Grid != null && Grid.Width == want.Width && Grid.Height == want.Height)
				return;
			Grid = want;
			Grid.Fill(DefaultAura, 0, AspectRegistry.None);
		}

		public override void SaveWorldData(TagCompound tag)
		{
			if (Grid == null)
				return;
			ArcaneSave.Write(tag, SaveKey, SaveVersion, t => {
				t["w"] = Grid.Width;
				t["h"] = Grid.Height;
				t["cells"] = Grid.ToCompressed();
				t["base"] = Grid.BaseToCompressed();
				// Tendency stores runtime ids; the palette maps them back to names if composite ids move.
				t["palette"] = AspectRegistry.All.Select(a => a.Name).ToList();
				t["drainNoticeGiven"] = drainNoticeGiven;
				if (dissonanceCredit.Count > 0)
					t["dissonanceCredit"] = dissonanceCredit.ToList();
			});
		}

		public override void LoadWorldData(TagCompound tag)
		{
			EnsureGrid();
			// legacyRoot: M1-0 wrote the fields straight into the system tag.
			// Version 1 has no "base" layer; ReadGrid then takes Base = current aura.
			ArcaneSave.Read(tag, SaveKey, SaveVersion, ReadGrid, migrate: (t, from) => from >= 1, legacyRoot: true);
		}

		private void ReadGrid(TagCompound t)
		{
			if (t.GetInt("w") != Grid.Width || t.GetInt("h") != Grid.Height) {
				Mod.Logger.Warn("Aura grid size changed; grid rebuilt.");
				return;
			}
			try {
				Grid.FromCompressed(t.GetByteArray("cells"));
			}
			catch (Exception e) when (e is InvalidDataException or EndOfStreamException) {
				Mod.Logger.Warn($"Aura grid data corrupt ({e.Message}); grid rebuilt.");
				Grid.Fill(DefaultAura, 0, AspectRegistry.None);
				return;
			}
			dissonanceCredit.Clear();
			foreach (int idx in t.GetList<int>("dissonanceCredit"))
				if ((uint)idx < Grid.Aura.Length)
					dissonanceCredit.Add(idx);
			RemapTendency(t.GetList<string>("palette"));
			bool baseOk = false;
			if (t.ContainsKey("base")) {
				try {
					Grid.BaseFromCompressed(t.GetByteArray("base"));
					baseOk = true;
				}
				catch (Exception e) when (e is InvalidDataException or EndOfStreamException) {
					Mod.Logger.Warn($"Aura base layer corrupt ({e.Message}); natural level = current aura.");
				}
			}
			if (!baseOk)
				Array.Copy(Grid.Aura, Grid.Base, Grid.Aura.Length);
			needsSeed = false;
			// M3 S2: a save from before this field existed (v1/v2, or a v3 save that somehow lacks it) has not been told yet.
			drainNoticeGiven = t.ContainsKey("drainNoticeGiven") && t.GetBool("drainNoticeGiven");
		}

		public override void PreUpdateWorld()
		{
			// Runs on server / single player only. Tiles are certainly loaded here, unlike in OnWorldLoad.
			if (needsSeed) {
				needsSeed = false;
				EnsureGrid();
				if (ArcaneServerConfig.Instance.BackfillOldWorlds)
					AuraSeeder.Seed(Grid);
				Mod.Logger.Info($"Aura grid {Grid.Width}x{Grid.Height} seeded (backfill {ArcaneServerConfig.Instance.BackfillOldWorlds}).");
				Seeded?.Invoke();
			}
			if (!drainNoticeGiven && Grid != null && HasActivePlayer())
				GiveDrainNotice();
			if (++flowTimer >= FlowInterval && Grid != null) {
				flowTimer = 0;
				using (Fx.PerfProbe.Measure(Fx.PerfId.AuraFlow))
					AuraFlow.Step(Grid, i => dirty.Add(i));
			}
		}

		private static int flowTimer;

		private static bool HasActivePlayer()
		{
			foreach (Player p in Main.player) {
				if (p.active)
					return true;
			}
			return false;
		}

		/// <summary>M3 S2 (section 8 "老世界"): one-time notice that flowers and casting now draw on aura (design 2.4 R1/R2).</summary>
		private static void GiveDrainNotice()
		{
			drainNoticeGiven = true;
			var text = NetworkText.FromKey("Mods.ArcaneResonance.Ritual.Hud.DrainNotice");
			if (Main.netMode == NetmodeID.Server)
				ChatHelper.BroadcastChatMessage(text, new Color(200, 220, 255));
			else
				Main.NewText(text.ToString(), new Color(200, 220, 255));
		}

		private static void RemapTendency(IList<string> palette)
		{
			var map = new byte[256];
			Array.Fill(map, AspectRegistry.None);
			for (int i = 0; i < palette.Count && i < 255; i++)
				map[i] = AspectRegistry.TryGet(palette[i], out AspectDef def) ? (byte)def.Id : AspectRegistry.None;
			byte[] t = Grid.Tendency;
			for (int i = 0; i < t.Length; i++)
				t[i] = t[i] == AspectRegistry.None ? AspectRegistry.None : map[t[i]];
		}

		// ---------- network ----------

		// Sent with vanilla WorldData on join: only the size. Cells come by AuraRegionRequest / AuraRegionSync.
		public override void NetSend(BinaryWriter writer)
		{
			writer.Write((ushort)(Grid?.Width ?? 0));
			writer.Write((ushort)(Grid?.Height ?? 0));
		}

		public override void NetReceive(BinaryReader reader)
		{
			int w = reader.ReadUInt16();
			int h = reader.ReadUInt16();
			if (w > 0 && h > 0 && (Grid == null || Grid.Width != w || Grid.Height != h)) {
				Grid = new AuraGrid(w, h); // zeros until the server sends cells
				receivedRegion = default;
			}
		}

		public override void PostUpdateWorld()
		{
			if (Main.netMode != NetmodeID.Server) {
				dirty.Clear();
				return;
			}
			if (++deltaTimer < DeltaInterval || dirty.Count == 0)
				return;
			deltaTimer = 0;
			BroadcastDelta();
		}

		// A zero in a freshly allocated grid is not a reading. Only trust the last full region on clients.
		private static Rectangle receivedRegion;
		internal static bool HasReading(Point cell) => Grid != null && Grid.InBounds(cell.X, cell.Y)
			&& (Main.netMode != NetmodeID.MultiplayerClient || receivedRegion.Contains(cell));

		private static Point lastRequestCell;
		private static int followTimer;

		private static int refreshTimer;

		public override void PostUpdateEverything()
		{
			// Client: keep the cells around the local player fresh as they travel. Deltas only cover each player's
			// own window, so a full refresh every 10 s also catches cells that changed just outside it.
			if (Main.netMode != NetmodeID.MultiplayerClient || ++followTimer < 120)
				return;
			followTimer = 0;
			Point c = AuraGrid.CellOfWorld(Main.LocalPlayer.Center);
			refreshTimer += 120;
			if (refreshTimer >= 600 || Math.Abs(c.X - lastRequestCell.X) >= MaxRegionW / 4 || Math.Abs(c.Y - lastRequestCell.Y) >= MaxRegionH / 4) {
				refreshTimer = 0;
				RequestRegionAround(Main.LocalPlayer.Center);
			}
		}

		/// <summary>Client: asks for the cells around a world position.</summary>
		public static void RequestRegionAround(Vector2 worldPos)
		{
			Point c = AuraGrid.CellOfWorld(worldPos);
			lastRequestCell = c;
			ModPacket p = ArcaneNet.Start(ArcaneMessageType.AuraRegionRequest);
			p.Write((short)(c.X - MaxRegionW / 2));
			p.Write((short)(c.Y - MaxRegionH / 2));
			p.Write((byte)MaxRegionW);
			p.Write((byte)MaxRegionH);
			p.Send();
		}

		/// <summary>Server handler. Input is clamped, never trusted.</summary>
		/// <summary>Fewest ticks between two region replies to one player (M1 review 1.7: a reply is up to 12.8 KB).</summary>
		public const int RegionRequestCooldown = 30;

		private static readonly uint[] lastRegionReply = new uint[256];

		internal static void HandleRegionRequest(BinaryReader r, int from)
		{
			int x0 = r.ReadInt16(), y0 = r.ReadInt16();
			int w = Math.Min((int)r.ReadByte(), MaxRegionW), h = Math.Min((int)r.ReadByte(), MaxRegionH);
			if (Grid == null || from < 0 || from >= lastRegionReply.Length)
				return;
			// Drop repeats inside the cooldown; the client asks again on its 10 s refresh or when it moves far.
			if (lastRegionReply[from] != 0 && Main.GameUpdateCount - lastRegionReply[from] < RegionRequestCooldown)
				return;
			lastRegionReply[from] = Main.GameUpdateCount;
			x0 = Math.Clamp(x0, 0, Grid.Width - 1);
			y0 = Math.Clamp(y0, 0, Grid.Height - 1);
			w = Math.Min(w, Grid.Width - x0);
			h = Math.Min(h, Grid.Height - y0);
			if (w <= 0 || h <= 0)
				return;

			ModPacket p = ArcaneNet.Start(ArcaneMessageType.AuraRegionSync);
			p.Write((short)x0);
			p.Write((short)y0);
			p.Write((byte)w);
			p.Write((byte)h);
			for (int y = y0; y < y0 + h; y++)
				for (int x = x0; x < x0 + w; x++)
					Grid.WriteCell(p, Grid.Index(x, y));
			p.Send(toClient: from);
		}

		/// <summary>Client handler.</summary>
		internal static void HandleRegionSync(BinaryReader r, int from)
		{
			int x0 = r.ReadInt16(), y0 = r.ReadInt16(), w = r.ReadByte(), h = r.ReadByte();
			for (int y = y0; y < y0 + h; y++) {
				for (int x = x0; x < x0 + w; x++) {
					if (Grid != null && Grid.InBounds(x, y))
						Grid.ReadCell(r, Grid.Index(x, y));
					else
						r.ReadBytes(AuraGrid.BytesPerCell);
				}
			}
			receivedRegion = new Rectangle(x0, y0, w, h);
		}

		private static readonly List<int> sendBuffer = new();

		/// <summary>
		/// Server: each player gets only the changed cells inside the window it would request (MaxRegionW x MaxRegionH
		/// around it), conventions.md 5. Changes elsewhere reach a client by its next region request.
		/// </summary>
		private static void BroadcastDelta()
		{
			int[] cells = dirty.ToArray();
			dirty.Clear();
			for (int who = 0; who < Main.maxPlayers; who++) {
				Player pl = Main.player[who];
				if (!pl.active || Netplay.Clients[who].State < 10)
					continue;
				Point c = AuraGrid.CellOfWorld(pl.Center);
				int x0 = c.X - MaxRegionW / 2, y0 = c.Y - MaxRegionH / 2;
				sendBuffer.Clear();
				foreach (int idx in cells) {
					int x = idx % Grid.Width, y = idx / Grid.Width;
					if (x >= x0 && x < x0 + MaxRegionW && y >= y0 && y < y0 + MaxRegionH)
						sendBuffer.Add(idx);
				}
				for (int start = 0; start < sendBuffer.Count; start += MaxDeltaPerPacket) {
					int n = Math.Min(MaxDeltaPerPacket, sendBuffer.Count - start);
					ModPacket p = ArcaneNet.Start(ArcaneMessageType.AuraCellDelta);
					p.Write((ushort)n);
					for (int i = start; i < start + n; i++) {
						p.Write(sendBuffer[i]);
						Grid.WriteCell(p, sendBuffer[i]);
					}
					p.Send(toClient: who);
				}
			}
		}

		/// <summary>Client handler.</summary>
		internal static void HandleCellDelta(BinaryReader r, int from)
		{
			int n = r.ReadUInt16();
			for (int i = 0; i < n; i++) {
				int idx = r.ReadInt32();
				if (Grid != null && idx >= 0 && idx < Grid.Aura.Length)
					Grid.ReadCell(r, idx);
				else
					r.ReadBytes(AuraGrid.BytesPerCell);
			}
		}
	}
}
