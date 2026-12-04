using System;
using System.IO;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Configs;
using ArcaneResonance.Common.Net;
using ArcaneResonance.Common.Save;
using ArcaneResonance.Common.World;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Chat;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Content.World.DiscordTide
{
	/// <summary>T2-C messages (round3-plan 0-7: 202-205; 204-205 stay free).</summary>
	public enum TideMsg : byte
	{
		/// <summary>Server -> all clients: phase, progress, whether a tide ever ran (<see cref="DiscordTideSystem"/>).</summary>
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
	///   rifts     3 to 5 (<see cref="DiscordRift"/>), on discord ground near the players where there is any, else on any ground near them (DiscordTideSystem.Rifts.cs).
	///             Each spawns tide monsters while a player is within 120 tiles, capped by <see cref="MonsterCap"/>. They are NPCs and can be hit: closing one is worth <see cref="RiftPoints"/>.
	///   progress  points out of <see cref="Goal"/> (= percent): a tide monster 3 to 6 points, a rift 10 (<see cref="OnMonsterKilled"/>, <see cref="OnRiftClosed"/>).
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
		public const int RiftPoints = 10;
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

		/// <summary>True once a tide has ever started in this world (the codex page reads it). Synced.</summary>
		public static bool EverStarted { get; private set; }

		public static bool Active => Phase != TidePhase.Idle;

		private static int sinceStart = CooldownTicks;
		private static bool[] seen = Array.Empty<bool>();
		private static int checkTimer, seenTimer, phaseTicks, emptyTicks, riftsOpened, riftsWanted, bossGone;
		private static LocalizedText start, boss, victory, defeat;

		public override void OnModLoad()
		{
			ArcaneNet.Register(TideMsg.State, NetReceiver.Client, HandleState);
			ArcaneNet.Register(TideMsg.RiftFx, NetReceiver.Client, HandleRiftFx);
			start = Text("Tide.Start", "A low, sour note rises from the ground. The discord tide is coming in!");
			boss = Text("Tide.Boss", "The rifts snap shut. The Off-Key One has stepped out of the noise.");
			victory = Text("Tide.Victory", "The Off-Key One falls silent. The tide ebbs, and the land is a little quieter.");
			defeat = Text("Tide.Defeat", "The discord tide draws back, unfinished.");
			Text("Tide.BarTitle", "Discord Tide");
			Text("Tide.BarBoss", "The Off-Key One");
		}

		private LocalizedText Text(string key, string fallback) => Mod.GetLocalization("M3C." + key, () => fallback);

		public override void Unload() => start = boss = victory = defeat = null;

		public override void ClearWorld()
		{
			Phase = TidePhase.Idle;
			Points = 0;
			EverStarted = false;
			sinceStart = CooldownTicks;
			seen = Array.Empty<bool>();
			checkTimer = seenTimer = phaseTicks = emptyTicks = riftsOpened = riftsWanted = bossGone = 0;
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

		private static bool Ready(out string why)
		{
			why = null;
			if (!ArcaneServerConfig.Instance.DiscordTide)
				why = "设置“不谐潮”是关的";
			else if (!Main.hardMode)
				why = "还没打肉山";
			else if (Phase != TidePhase.Idle)
				why = "不谐潮已经在进行";
			else if (AuraSystem.Grid == null || !AuraSystem.IsReady || !AuraSystem.DissonanceEnabled)
				why = "灵气格还没准备好或不谐层关着";
			else if (!AnyPlayerAlive())
				why = "没有活着的玩家";
			else if (Main.invasionType != 0 || Main.eclipse || BossAlive())
				why = "别的入侵或 Boss 正在进行";
			return why == null;
		}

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
				if (!Ready(out why))
					return false;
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
			sinceStart = 0;
			EverStarted = true;
			Phase = TidePhase.Rifts;
			Points = 0;
			phaseTicks = emptyTicks = riftsOpened = bossGone = 0;
			riftsWanted = Math.Clamp(2 + Math.Max(1, CountPlayers()), 3, 5);
			Announce(start, new Color(190, 120, 255));
			Push();
			OpenRift();
			return true;
		}

		private static bool AnyPlayerAlive()
		{
			foreach (Player p in Main.ActivePlayers)
				if (!p.dead)
					return true;
			return false;
		}

		private static int CountPlayers()
		{
			int n = 0;
			foreach (Player p in Main.ActivePlayers)
				if (!p.dead)
					n++;
			return n;
		}

		private static bool BossAlive()
		{
			foreach (NPC n in Main.ActiveNPCs)
				if (n.boss)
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
			phaseTicks++;
			if (phaseTicks % 60 != 0)
				return;
			emptyTicks = AnyPlayerAlive() ? 0 : emptyTicks + 60;
			if (emptyTicks >= EmptyEndTicks) {
				End(false);
				return;
			}
			if (Phase == TidePhase.Rifts) {
				if (phaseTicks % 120 == 60 && riftsOpened < riftsWanted)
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

		public static void OnMonsterKilled(int points) => AddPoints(points);

		public static void OnRiftClosed(Vector2 where)
		{
			SendRiftFx(where, closing: true);
			AddPoints(RiftPoints);
		}

		private static void AddPoints(int n)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient || Phase != TidePhase.Rifts)
				return;
			Points = Math.Min(Goal, Points + n);
			if (Points >= Goal)
				StartBoss();
			else
				Push();
		}

		private static void StartBoss()
		{
			Phase = TidePhase.Boss;
			Points = Goal;
			phaseTicks = bossGone = 0;
			RemoveAll(rifts: true, monsters: false, boss: false, fx: true);
			Player target = null;
			int seenAlive = 0;
			foreach (Player p in Main.ActivePlayers) {
				if (p.dead)
					continue;
				if (Main.rand.Next(++seenAlive) == 0)
					target = p;
			}
			if (target != null) {
				Vector2 at = target.Center + new Vector2(Main.rand.NextBool() ? 360f : -360f, -240f);
				NPC.NewNPC(new EntitySource_Misc("ArcaneResonance:DiscordTide"), (int)at.X, (int)at.Y + 40, ModContent.NPCType<OffKeyOne>());
			}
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
				AddPoints(Goal);
		}

		// ---------- sync ----------

		/// <summary>Applies the state on this side and, on the server, tells every client.</summary>
		private static void Push()
		{
			Apply(Phase, Points, EverStarted);
			if (Main.netMode != NetmodeID.Server)
				return;
			ModPacket p = ArcaneNet.Start(TideMsg.State);
			p.Write((byte)Phase);
			p.Write((byte)Points);
			p.Write(EverStarted);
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
			Apply(ph <= (byte)TidePhase.Boss ? (TidePhase)ph : TidePhase.Idle, pts, ever);
		}

		private static void HandleState(BinaryReader r, int from) => ReadState(r);

		public override void NetSend(BinaryWriter writer)
		{
			writer.Write((byte)Phase);
			writer.Write((byte)Points);
			writer.Write(EverStarted);
		}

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
