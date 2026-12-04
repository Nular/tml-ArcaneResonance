using System;
using System.Collections.Generic;
using System.Linq;
using ArcaneResonance.Common;
using ArcaneResonance.Common.Net;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Common.Save;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Content.Research.Insight
{
	/// <summary>Message ids of the insight group (<see cref="ArcaneNet.InsightFirst"/>..<see cref="ArcaneNet.InsightLast"/>). 215 is free.</summary>
	public enum InsightMsg : byte
	{
		/// <summary>Server to the owning client: (float amount, byte <see cref="InsightSource"/>). Only the debugger reaches it, the server never rolls insight itself.</summary>
		ServerAdd = ArcaneNet.InsightFirst,
	}

	/// <summary>
	/// Insight of one player (m4-systems 1): a float 0-100 kept on the owning client only (personal progress, like research; never synced, the server does not
	/// judge it). Saved as "a.insight" v1 in tenths. Everything here runs in game ticks (PostUpdate), never in Draw:
	/// decay by the world clock (so sleeping, which speeds the clock up, falls out right), the clarity pause, the per-minute glyph cap, the whisper timer.
	/// </summary>
	public sealed partial class InsightPlayer : ModPlayer
	{
		public const string SaveKey = "a.insight";
		public const int SaveVersion = 1;

		public const float MaxInsight = 100f;
		/// <summary>One game hour in world-clock ticks: 60 real seconds at the normal rate.</summary>
		public const double GameHour = 3600.0;
		/// <summary>Length of one game day in world-clock ticks (54000 day + 32400 night).</summary>
		private const double GameDay = 86400.0;
		/// <summary>After a drop by <see cref="InsightSource.Decay"/> (the clarity potion) insight does not rise for this long: 60 s.</summary>
		public const int ClarityPauseTicks = 60 * 60;
		/// <summary>Forbidden glyph casts add at most this much per real minute (m4-systems 1.2, source 2).</summary>
		public const float GlyphPerMinute = 6f;
		private const int GlyphWindowTicks = 60 * 60;

		private float value;
		private int lastTier;
		private int clarityTicks;
		private uint tickCount;
		private uint glyphWindowStart;
		private float glyphWindowGain;
		private double lastClock = -1.0;
		private readonly HashSet<string> scanCredited = new();
		/// <summary>Moon-event scans seen before the first forbidden note: they count when it is done (insight stays 0 until then, m4-systems 1.6).</summary>
		private int pendingScans;

		/// <summary>Insight 0-100, rounded down.</summary>
		public int Level => (int)value;

		/// <summary>Exact insight, for the HUD's bar-less number and the debugger.</summary>
		public float Exact => value;

		public int Tier => InsightApi.TierOf(Level);

		/// <summary>The player has been at the hearing tier at least once (unlocks the whisper codex page; saved).</summary>
		public bool EverHearing { get; private set; }

		/// <summary>Seconds left of the clarity pause (HUD hover).</summary>
		public int ClaritySecondsLeft => (clarityTicks + 59) / 60;

		private bool Local => Player.whoAmI == Main.myPlayer && Main.netMode != Terraria.ID.NetmodeID.Server;

		public override void Initialize()
		{
			value = 0f;
			lastTier = 0;
			clarityTicks = 0;
			tickCount = 0;
			glyphWindowStart = 0;
			glyphWindowGain = 0f;
			lastClock = -1.0;
			scanCredited.Clear();
			pendingScans = 0;
			EverHearing = false;
			whisperTicks = 0;
			whisperToday = 0;
			riddleDone = false;
		}

		public override void SaveData(TagCompound tag)
		{
			ArcaneSave.Write(tag, SaveKey, SaveVersion, t => {
				t["v"] = (int)MathF.Round(value * 10f);
				t["scans"] = scanCredited.ToList();
				t["ps"] = pendingScans;
				t["ever"] = EverHearing;
				t["wp"] = whisperToday;
				t["rid"] = riddleDone;
			});
		}

		public override void LoadData(TagCompound tag)
		{
			ArcaneSave.Read(tag, SaveKey, SaveVersion, t => {
				value = Math.Clamp(t.GetInt("v") / 10f, 0f, MaxInsight);
				scanCredited.UnionWith(t.GetList<string>("scans"));
				pendingScans = Math.Max(0, t.GetInt("ps"));
				EverHearing = t.GetBool("ever") || Level >= 30;
				whisperToday = Math.Max(0, t.GetInt("wp"));
				riddleDone = t.GetBool("rid");
				lastTier = Tier;
			});
		}

		public override void OnEnterWorld()
		{
			lastTier = Tier;
			lastClock = -1.0;
			whisperTicks = 0;
		}

		// ---------- changes ----------

		/// <summary>Local player only (<see cref="InsightApi.Add"/> checks). Rules by source: see that method.</summary>
		internal void Apply(float amount, InsightSource src)
		{
			if (src == InsightSource.Debug)
				value = Math.Clamp(MathF.Floor(value) + amount, 0f, MaxInsight);
			else if (amount > 0f) {
				// Insight does not exist before the first forbidden note is done (m4-systems 1.6: "之前洞见恒为 0").
				if (clarityTicks > 0 || !Player.Arcane().IsUnlocked(M4Ids.NoteVeil))
					return;
				if (src == InsightSource.Glyph) {
					if (tickCount - glyphWindowStart >= GlyphWindowTicks) {
						glyphWindowStart = tickCount;
						glyphWindowGain = 0f;
					}
					amount = MathF.Min(amount, GlyphPerMinute - glyphWindowGain);
					if (amount <= 0f)
						return;
					glyphWindowGain += amount;
				}
				value = MathF.Min(MaxInsight, value + amount);
			}
			else {
				value = MathF.Max(0f, value + amount);
				if (src == InsightSource.Decay)
					clarityTicks = ClarityPauseTicks;
			}
			Settle(true);
		}

		/// <summary>Credits one of the six moon-event things once (key is saved). +1 insight, so at most +6 in all; held back until the first forbidden note is done.</summary>
		internal void CreditScan(string key)
		{
			if (!scanCredited.Add(key))
				return;
			if (Player.Arcane().IsUnlocked(M4Ids.NoteVeil))
				Apply(1f, InsightSource.Scan);
			else
				pendingScans++;
		}

		/// <summary>The first forbidden note is done: the scans held back count now.</summary>
		internal void ReleasePendingScans()
		{
			int n = pendingScans;
			pendingScans = 0;
			if (n > 0)
				Apply(n, InsightSource.Scan);
		}

		/// <summary>Updates the tier bookkeeping after the value changed; raises <see cref="InsightApi.TierChanged"/> and says a line when the tier rises.</summary>
		private void Settle(bool announce)
		{
			int tier = Tier;
			if (tier >= InsightApi.TierHearing)
				EverHearing = true;
			if (tier == lastTier)
				return;
			bool rose = tier > lastTier;
			lastTier = tier;
			InsightApi.RaiseTierChanged(Player, tier);
			if (announce && rose && Local)
				Main.NewText(InsightText.Get("Tier.Rise.T" + tier, "Insight deepens.").Value, new Color(190, 160, 240));
		}

		internal static void SendToOwner(Player player, float amount, InsightSource src)
		{
			if (!player.active || player.whoAmI < 0 || player.whoAmI >= Main.maxPlayers)
				return;
			ModPacket p = ArcaneNet.Start(InsightMsg.ServerAdd);
			p.Write(amount);
			p.Write((byte)src);
			p.Send(player.whoAmI);
		}

		internal static void HandleServerAdd(System.IO.BinaryReader r, int from)
		{
			float amount = r.ReadSingle();
			byte src = r.ReadByte();
			if (src > (byte)InsightSource.Debug || float.IsNaN(amount) || MathF.Abs(amount) > 200f)
				return;
			InsightApi.Add(Main.LocalPlayer, amount, (InsightSource)src);
		}

		// ---------- the tick ----------

		public override void PostUpdate()
		{
			if (!Local)
				return;
			tickCount++;
			if (clarityTicks > 0)
				clarityTicks--;
			TickClock();
			if (Tier >= InsightApi.TierHearing)
				TickWhisper();
		}

		/// <summary>
		/// Decay by the world clock (m4-systems 1.2): -1 per game hour, -5 per game hour while asleep. The time of day (since dawn) is read once per tick and
		/// its change is what counts, so the faster clock of a night's sleep is paid for as it passes. A step backwards (time set by a tool) or a jump of more
		/// than two game hours (a skip) counts as nothing. A wrap from the end of the night to the dawn starts a new game day (the whisper counters reset).
		/// </summary>
		private void TickClock()
		{
			double clock = Main.dayTime ? Main.time : 54000.0 + Main.time;
			if (lastClock >= 0.0) {
				double d = clock - lastClock;
				if (d < -GameDay / 2.0) {
					d += GameDay;
					NewGameDay();
				}
				if (d > 0.0 && d <= 2.0 * GameHour && value > 0f) {
					float perHour = Player.sleeping.isSleeping ? 5f : 1f;
					// M4 T3 (t2-e 6.1): Stillness Amulet, insight fades twice as fast.
					if (global::ArcaneResonance.Content.Accessories.StillnessAmulet.Worn(Player))
						perHour *= global::ArcaneResonance.Content.Accessories.StillnessAmulet.DecayMult;
					float before = value;
					value = MathF.Max(0f, value - (float)(d / GameHour) * perHour);
					if (Level != (int)before)
						Settle(false);
				}
			}
			lastClock = clock;
		}

		private void NewGameDay()
		{
			whisperToday = 0;
			riddleDone = false;
		}
	}
}
