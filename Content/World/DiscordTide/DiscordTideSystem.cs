using System;
using System.IO;
using ArcaneResonance.Common;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Configs;
using ArcaneResonance.Common.Net;
using ArcaneResonance.Common.Save;
using ArcaneResonance.Common.World;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Chat;
using Terraria.DataStructures;
using Terraria.GameContent.Events;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Content.World.DiscordTide
{
	/// <summary>T2-C messages (round3-plan 0-7: 202-205; 204-205 stay free).</summary>
	public enum TideMsg : byte
	{
		/// <summary>Server -> all clients: phase, progress, rift counts and tower location (<see cref="DiscordTideSystem"/>).</summary>
		State = 202,

		/// <summary>Server -> nearby clients: a rift opened or closed here (burst FX).</summary>
		RiftFx = 203,
	}

	public enum TidePhase : byte
	{
		Idle,

		/// <summary>Rifts are open and spawn tide monsters; kills and closed rifts fill the bar.</summary>
		Rifts,

		/// <summary>The bar is full: the rifts closed and the Off-Key One (走调者) is out.</summary>
		Boss,
	}

	/// <summary>
	/// 不谐潮 (discord tide), the M3 event (chosen-design 8.1, round3-plan 2.4 T2-C). The state machine and everything the world sees of it.
	///   trigger   server / single player, every 10 s while idle: DiscordTide setting on, after the Wall of Flesh, at least <see cref="CooldownTicks"/> (5 game days)
	///             since the last start, no other boss or vanilla invasion, and at least <see cref="HotRatio"/> of the cells any player has ever been near
	///             ("explored", <see cref="MarkSeen"/>) at <see cref="HotDissonance"/> dissonance or more (with a floor of <see cref="MinSeen"/> / <see cref="MinHot"/> cells,
	///             so a world with ten visited cells cannot trigger on one). The debugger starts it at once (<see cref="TryStart"/> with force).
	///   challenge spending a Soul of Night at a linked tuning tower skips the census and cooldown. Only nearby players count toward the wave.
	///   rifts     3 to 5 (<see cref="DiscordRift"/>), near the tower for a challenge or near the players for a natural tide (DiscordTideSystem.Rifts.cs).
	///   progress  monsters give 3 to 6 points. The planned rifts divide the full bar among themselves so destroying them all always calls the boss.
	///   boss      at <see cref="Goal"/> the rifts close and the Off-Key One appears; killing it ends the tide as won (reward: <see cref="OffKeyShard"/> from its loot,
	///             every cell at <see cref="HotDissonance"/> or more loses <see cref="VictoryCalm"/>).
	///   end       lost after <see cref="TimeoutTicks"/> (20 min), or when no player has been alive for 10 s, or when the boss is gone for 5 s without dying.
	///             A lost tide only closes the rifts and removes its monsters.
	/// Who counts: the server / single player alone (kills, points, spawns, timers, trigger). Who syncs: <see cref="TideMsg.State"/> to every client on each change and on
	/// join (NetSend / NetReceive); the NPCs themselves are vanilla-synced. <see cref="DiscordTideState"/> is kept the same on every side for T5-b.
	/// Saved (c.tide v1): ticks since the last start, the explored cells, whether a tide ever ran. A tide running at save time is not saved: the NPCs are gone on
	/// load, so the world loads idle.
	/// shortcut: "explored" is cells within 2 cells of a player at some time (a 160-tile square), not the player's map: the server has no map. Upgrade to the
	/// map only if hand tests show the ratio is far off.
	/// </summary>
	public sealed partial class DiscordTideSystem : ModSystem
	{
		public const int Goal = 100;
		internal const int ArenaTiles = 120;
		public const int CooldownTicks = 5 * 86400;
		public const int TimeoutTicks = 20 * 3600;
		public const float HotRatio = 0.08f;
		public const int HotDissonance = 300;
		public const int MinSeen = 40;
		public const int MinHot = 6;
		public const int VictoryCalm = 150;
		public const int SaveVersion = 1;
		private const int CheckTicks = 600, SeenTicks = 120, EmptyEndTicks = 600, BossGoneTicks = 300;
		private const float FxRange = 3000f;

		public static TidePhase Phase { get; private set; }

		/// <summary>0..100 on every side (the points on the server; the percent a client was told).</summary>
		public static int Points { get; private set; }
		internal static int RiftsClosed { get; private set; }
		internal static int RiftsWanted { get; private set; }
		internal static Point? Tower { get; private set; }

		/// <summary>True once a tide has ever started in this world (the codex page reads it). Synced.</summary>
		public static bool EverStarted { get; private set; }

		public static bool Active => Phase != TidePhase.Idle;

		private static int sinceStart = CooldownTicks;
		private static bool[] seen = Array.Empty<bool>();
		private static int checkTimer, seenTimer, phaseTicks, emptyTicks, riftsOpened, bossGone;
		private static Vector2 lastHit;
		private static LocalizedText start, challenge, boss, victory, defeat;

		public override void OnModLoad()
		{
			ArcaneNet.Register(TideMsg.State, NetReceiver.Client, HandleState);
			ArcaneNet.Register(TideMsg.RiftFx, NetReceiver.Client, HandleRiftFx);
			start = Text("Tide.Start", "A low, sour note rises from the ground. The discord tide is coming in!");
			challenge = Text("Tide.Challenge", "Rifts are opening around the Tuning Tower! Close them or fight off the tide.");
			boss = Text("Tide.Boss", "The rifts snap shut. The Off-Key One has stepped out of the noise.");
			victory = Text("Tide.Victory", "The Off-Key One falls silent. The tide ebbs, and the land is a little quieter.");
			defeat = Text("Tide.Defeat", "The discord tide draws back, unfinished.");
			Text("Tide.BarTitle", "Discord Tide");
			Text("Tide.BarBoss", "The Off-Key One");
		}

		private LocalizedText Text(string key, string fallback) => Mod.GetLocalization("M3C." + key, () => fallback);

		public override void Unload() => start = challenge = boss = victory = defeat = null;

		public override void ClearWorld()
		{
			Phase = TidePhase.Idle;
			Points = 0;
			EverStarted = false;
			sinceStart = CooldownTicks;
			seen = Array.Empty<bool>();
			checkTimer = seenTimer = phaseTicks = emptyTicks = riftsOpened = RiftsWanted = RiftsClosed = bossGone = 0;
			Tower = null;
			DiscordTideState.Reset();
		}

		/// <summary>Ticks left before the next tide may start; 0 when ready. Debugger status.</summary>
		public static int CooldownLeft => Math.Max(0, CooldownTicks - sinceStart);

		// ---------- trigger ----------

		/// <summary>Cells at <see cref="HotDissonance"/> or more among the explored ones, and the explored cell count.</summary>
		public static (int hot, int seenCells) Census()
		{
			AuraGrid g = AuraSystem.Grid;
			int hot = 0, n = 0;
			if (g == null)
				return (0, 0);
			for (int i = 0; i < seen.Length && i < g.Dissonance.Length; i++) {
				if (!seen[i])
					continue;
				n++;
				if (g.Dissonance[i] >= HotDissonance)
					hot++;
			}
			return (hot, n);
		}

		// The same reason is shown at the tower before paying and checked again on the server.
		internal static string BlockReason()
		{
			if (!ArcaneServerConfig.Instance.DiscordTide || !AuraSystem.DissonanceEnabled)
				return "Disabled";
			if (!Main.hardMode)
				return "Hardmode";
			if (Active)
				return "Running";
			if (Main.netMode != NetmodeID.MultiplayerClient && (!AuraSystem.IsReady || CountPlayers() == 0))
				return "NotReady";
			if (Main.invasionType != 0 || Main.eclipse || Main.pumpkinMoon || Main.snowMoon || DD2Event.Ongoing
				|| NPC.LunarApocalypseIsUp || NPC.MoonLordCountdown > 0 || BossAlive())
				return "Busy";
			return null;
		}

		internal const string TidePrefix = "Mods.ArcaneResonance.M3C.Tide.";

		/// <summary>Server / single player. Starts the tide when the conditions hold (or at once with <paramref name="force"/>, the debugger). Returns false and says why.</summary>
		public static bool TryStart(bool force, out string why)
		{
			why = "客户端不能开始不谐潮";
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return false;
			if (force) {
				why = null;
				if (Phase != TidePhase.Idle) {
					why = "不谐潮已经在进行";
					return false;
				}
			}
			else {
				if (BlockReason() is string block) {
					why = Language.GetTextValue(TidePrefix + block);
					return false;
				}
				if (sinceStart < CooldownTicks) {
					why = "距上一次不到 5 个游戏日";
					return false;
				}
				(int hot, int n) = Census();
				if (n < MinSeen || hot < MinHot || hot < n * HotRatio) {
					why = $"不谐 ≥ {HotDissonance} 的格 {hot} / 已探索 {n}，不到 {HotRatio:P0}";
					return false;
				}
			}
			why = null;
			return Begin(null);
		}

		/// <summary>Server / single player. TuningNet checks the live tower and payment before calling.</summary>
		internal static string CallAtTower(Point tower)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return "NotReady";
			return BlockReason() ?? (Begin(tower) ? null : "NoRoom");
		}

		private static bool Begin(Point? tower)
		{
			Tower = tower;
			RiftsWanted = Math.Clamp(2 + CountPlayers(), 3, 5);
			phaseTicks = emptyTicks = riftsOpened = RiftsClosed = bossGone = 0;
			// A tower challenge must have a playable opening. No space means no cost or cooldown.
			if (tower.HasValue && !OpenRift()) {
				Tower = null;
				RiftsWanted = 0;
				return false;
			}
			sinceStart = 0;
			EverStarted = true;
			Phase = TidePhase.Rifts;
			Points = 0;
			Announce(tower.HasValue ? challenge : start, new Color(190, 120, 255));
			Push();
			if (!tower.HasValue)
				OpenRift();
			return true;
		}

		private static bool InBattle(Player player) => !player.dead &&
			(Tower is not Point tower || player.WithinRange(tower.ToWorldCoordinates(), ArenaTiles * 16f));

		internal static Player NearestFighter(Vector2 where)
		{
			Player nearest = null;
			float best = float.MaxValue;
			foreach (Player p in Main.ActivePlayers)
				if (InBattle(p) && p.DistanceSQ(where) < best) {
					best = p.DistanceSQ(where);
					nearest = p;
				}
			return nearest;
		}

		internal static Player TargetFor(NPC npc)
		{
			if (Tower.HasValue) {
				Player fighter = NearestFighter(npc.Center);
				if (fighter != null)
					npc.target = fighter.whoAmI;
				return fighter;
			}
			npc.TargetClosest(true);
			Player player = Main.player[npc.target];
			return player.active && !player.dead ? player : null;
		}

		private static int CountPlayers()
		{
			int n = 0;
			foreach (Player p in Main.ActivePlayers)
				if (InBattle(p))
					n++;
			return n;
		}

		private static bool BossAlive()
		{
			foreach (NPC n in Main.ActiveNPCs)
				if (BossFight.Counts(n))
					return true;
			return false;
		}

		// ---------- tick ----------

		public override void PostUpdateWorld()
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			sinceStart = (int)Math.Min((long)sinceStart + Math.Max(1, Main.dayRate), CooldownTicks * 2L);
			if (++seenTimer >= SeenTicks) {
				seenTimer = 0;
				MarkSeen();
			}
			if (Phase == TidePhase.Idle) {
				if (++checkTimer >= CheckTicks) {
					checkTimer = 0;
					TryStart(false, out _);
				}
				return;
			}
			// Spawn after the last kill has finished. The dead rift's NPC slot can now be safely reused.
			if (Phase == TidePhase.Rifts && Points >= Goal && NearestFighter(lastHit) is Player target)
				StartBoss(target);
			phaseTicks++;
			if (phaseTicks % 60 != 0)
				return;
			emptyTicks = CountPlayers() > 0 ? 0 : emptyTicks + 60;
			if (emptyTicks >= EmptyEndTicks) {
				End(false);
				return;
			}
			if (Phase == TidePhase.Rifts) {
				if (Points < Goal && phaseTicks % 120 == 60 && riftsOpened < RiftsWanted)
					OpenRift();
				if (phaseTicks >= TimeoutTicks)
					End(false);
			}
			else if (Phase == TidePhase.Boss) {
				bossGone = FindBoss() == null ? bossGone + 60 : 0;
				if (bossGone >= BossGoneTicks)
					End(false);
			}
		}

		private static void MarkSeen()
		{
			AuraGrid g = AuraSystem.Grid;
			if (g == null)
				return;
			if (seen.Length != g.Width * g.Height)
				seen = new bool[g.Width * g.Height];
			foreach (Player p in Main.ActivePlayers) {
				Point c = AuraGrid.CellOfWorld(p.Center);
				for (int dx = -2; dx <= 2; dx++)
					for (int dy = -2; dy <= 2; dy++)
						if (g.InBounds(c.X + dx, c.Y + dy))
							seen[g.Index(c.X + dx, c.Y + dy)] = true;
			}
		}

		// ---------- points and phases ----------

		public static void OnMonsterKilled(int points, Vector2 where) => AddPoints(points, where);

		public static void OnRiftClosed(Vector2 where)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient || Phase != TidePhase.Rifts)
				return;
			SendRiftFx(where, closing: true);
			int before = Goal * RiftsClosed / RiftsWanted;
			RiftsClosed++;
			AddPoints(Goal * RiftsClosed / RiftsWanted - before, where);
		}

		private static void AddPoints(int n, Vector2 where)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient || Phase != TidePhase.Rifts)
				return;
			lastHit = where;
			Points = Math.Min(Goal, Points + n);
			Push();
		}

		private static void StartBoss(Player target)
		{
			Vector2 at = target.Center + new Vector2(Main.rand.NextBool() ? 360f : -360f, -240f);
			int slot = NPC.NewNPC(new EntitySource_Misc("ArcaneResonance:DiscordTide"), (int)at.X, (int)at.Y + 40, ModContent.NPCType<OffKeyOne>(), Target: target.whoAmI);
			if ((uint)slot >= Main.maxNPCs)
				return;
			Phase = TidePhase.Boss;
			Points = Goal;
			phaseTicks = bossGone = emptyTicks = 0;
			RemoveAll(rifts: true, monsters: false, boss: false, fx: true);
			Announce(boss, new Color(210, 255, 90));
			Push();
		}

		/// <summary>Server / single player: the Off-Key One died (<see cref="OffKeyOne.OnKill"/>). Only counts while the tide is in its boss phase.</summary>
		public static void OnBossKilled()
		{
			if (Main.netMode == NetmodeID.MultiplayerClient || Phase != TidePhase.Boss)
				return;
			End(true);
		}

		/// <summary>Server / single player. Ends the tide: closes rifts, removes monsters; a win also calms every hot cell.</summary>
		public static void End(bool won)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient || Phase == TidePhase.Idle)
				return;
			Phase = TidePhase.Idle;
			Tower = null;
			Points = RiftsClosed = RiftsWanted = 0;
			RemoveAll(rifts: true, monsters: true, boss: !won, fx: true);
			if (won) {
				AuraGrid g = AuraSystem.Grid;
				if (g != null)
					for (int i = 0; i < g.Dissonance.Length; i++)
						if (g.Dissonance[i] >= HotDissonance)
							AuraSystem.AddDissonance(i % g.Width, i / g.Width, -VictoryCalm);
			}
			Announce(won ? victory : defeat, won ? new Color(150, 255, 190) : new Color(190, 150, 230));
			Push();
		}

		/// <summary>Debugger: jump the bar to full (the boss comes at once).</summary>
		public static void SkipToBoss()
		{
			if (Main.netMode != NetmodeID.MultiplayerClient && Phase == TidePhase.Rifts)
				AddPoints(Goal, Tower?.ToWorldCoordinates() ?? new Point(Main.spawnTileX, Main.spawnTileY).ToWorldCoordinates());
		}

		// ---------- sync ----------

		/// <summary>Applies the state on this side and, on the server, tells every client.</summary>
		private static void Push()
		{
			Apply(Phase, Points, EverStarted);
			if (Main.netMode != NetmodeID.Server)
				return;
			ModPacket p = ArcaneNet.Start(TideMsg.State);
			WriteState(p);
			p.Send();
		}

		private static void Apply(TidePhase phase, int points, bool ever)
		{
			Phase = phase;
			Points = Math.Clamp(points, 0, Goal);
			EverStarted = ever;
			if (phase == TidePhase.Idle) {
				if (DiscordTideState.Active)
					DiscordTideState.End();
				return;
			}
			if (!DiscordTideState.Active)
				DiscordTideState.Start();
			DiscordTideState.SetProgress(phase == TidePhase.Boss ? 1f : Points / (float)Goal);
		}

		private static void ReadState(BinaryReader r)
		{
			byte ph = r.ReadByte();
			int pts = r.ReadByte();
			bool ever = r.ReadBoolean();
			RiftsClosed = r.ReadByte();
			RiftsWanted = r.ReadByte();
			int x = r.ReadInt16(), y = r.ReadInt16();
			Tower = x < 0 ? null : new Point(x, y);
			Apply(ph <= (byte)TidePhase.Boss ? (TidePhase)ph : TidePhase.Idle, pts, ever);
		}

		private static void HandleState(BinaryReader r, int from) => ReadState(r);

		private static void WriteState(BinaryWriter writer)
		{
			writer.Write((byte)Phase);
			writer.Write((byte)Points);
			writer.Write(EverStarted);
			writer.Write((byte)RiftsClosed);
			writer.Write((byte)RiftsWanted);
			writer.Write((short)(Tower?.X ?? -1));
			writer.Write((short)(Tower?.Y ?? -1));
		}

		public override void NetSend(BinaryWriter writer) => WriteState(writer);

		public override void NetReceive(BinaryReader reader) => ReadState(reader);

		private static void SendRiftFx(Vector2 where, bool closing)
		{
			if (Main.netMode == NetmodeID.Server) {
				foreach (Player p in Main.ActivePlayers) {
					if (p.Distance(where) > FxRange)
						continue;
					ModPacket pk = ArcaneNet.Start(TideMsg.RiftFx);
					pk.Write((short)(where.X / 16f));
					pk.Write((short)(where.Y / 16f));
					pk.Write(closing);
					pk.Send(toClient: p.whoAmI);
				}
			}
			else
				DiscordTideFx.RiftBurst(where, closing);
		}

		private static void HandleRiftFx(BinaryReader r, int from)
		{
			var where = new Vector2(r.ReadInt16() * 16f + 8f, r.ReadInt16() * 16f + 8f);
			DiscordTideFx.RiftBurst(where, r.ReadBoolean());
		}

		private static void Announce(LocalizedText text, Color color)
		{
			if (text == null)
				return;
			if (Main.netMode == NetmodeID.Server)
				ChatHelper.BroadcastChatMessage(NetworkText.FromKey(text.Key), color);
			else
				Main.NewText(text.Value, color);
		}

		// ---------- save ----------

		public override void SaveWorldData(TagCompound tag) =>
			ArcaneSave.Write(tag, "c.tide", SaveVersion, t => {
				t["since"] = sinceStart;
				t["ever"] = EverStarted;
				var bytes = new byte[(seen.Length + 7) / 8];
				for (int i = 0; i < seen.Length; i++)
					if (seen[i])
						bytes[i / 8] |= (byte)(1 << (i % 8));
				t["seen"] = bytes;
				t["n"] = seen.Length;
			});

		public override void LoadWorldData(TagCompound tag) =>
			ArcaneSave.Read(tag, "c.tide", SaveVersion, t => {
				sinceStart = Math.Clamp(t.GetInt("since"), 0, CooldownTicks * 2);
				EverStarted = t.GetBool("ever");
				int n = Math.Clamp(t.GetInt("n"), 0, 1 << 20);
				byte[] bytes = t.GetByteArray("seen") ?? Array.Empty<byte>();
				seen = new bool[n];
				for (int i = 0; i < n && i / 8 < bytes.Length; i++)
					seen[i] = (bytes[i / 8] & (1 << (i % 8))) != 0;
			});
	}
}
