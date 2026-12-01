using System;
using System.Collections.Generic;
using System.IO;
using ArcaneResonance.Common.Save;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Content.Ritual
{
	/// <summary>
	/// World side of every weather rite (天象, chosen-design 8.1; M1 祈雨 plus the C2 set): what each rite does to the
	/// sky, and the once-per-game-day cooldown of each rite (each rite has its own).
	/// Server authoritative; cooldowns and the moon lock ride on vanilla WorldData so clients can show them before asking.
	/// Every change undoes itself: rain and wind return to the vanilla timers, time keeps running, the lock ends after
	/// at most <see cref="MaxMoonLockDays"/> days.
	/// </summary>
	public sealed class RainRiteSystem : ModSystem
	{
		/// <summary>2: per-rite cooldowns and the moon lock (C2). v1 had only "rainCooldown".</summary>
		public const int SaveVersion = 2;

		/// <summary>One full game day (54000 day + 32400 night ticks).</summary>
		public const int CooldownTicks = 86400;

		/// <summary>Rain length: 6 to 9 in-game hours.</summary>
		private const int MinRainTicks = 6 * 3600, MaxRainTicks = 9 * 3600;

		/// <summary>Called / calmed wind holds for 4 in-game hours before vanilla wind drifts again.</summary>
		public const int WindHoldTicks = 4 * 3600;

		/// <summary>|windSpeedTarget| of a called wind (vanilla's strongest rolls reach 0.85).</summary>
		public const float CalledWind = 0.8f;

		/// <summary>Wind at or above this counts as "windy" (the wind pedestal then calms it).</summary>
		public const float WindyAt = 0.4f;

		public const int MaxMoonLockDays = 3;

		/// <summary>The C2 rites that keep a cooldown here (M1 rain keeps <see cref="Cooldown"/>).</summary>
		public static readonly RiteKind[] Kinds = {
			RiteKind.StopRain, RiteKind.CallWind, RiteKind.CalmWind, RiteKind.Dawn, RiteKind.Dusk, RiteKind.EndBloodMoon, RiteKind.LockMoon,
		};

		private static int rainCooldown;
		private static readonly int[] cooldowns = new int[Kinds.Length];

		/// <summary>Moon lock: the phase held, and how many more day starts reset it.</summary>
		public static int LockedPhase { get; private set; }
		public static int LockDaysLeft { get; private set; }
		private static bool wasDay = true;

		// Which cooldown the shared "try again in N min" line shows (RitualNet reads Cooldown). Set by CooldownOf and only
		// trusted during the same tick. shortcut: RitualNet should read CooldownOf(recipe kind) instead; listed under 需集成.
		private static int focusIndex = -1;
		private static uint focusTick;

		/// <summary>
		/// M1 rain cooldown. Within the tick a C2 rite asked <see cref="CooldownOf"/>, this returns that rite's cooldown,
		/// so the block message shows the right minutes.
		/// </summary>
		public static int Cooldown => focusIndex >= 0 && focusTick == Main.GameUpdateCount ? cooldowns[focusIndex] : rainCooldown;

		private static int IndexOf(RiteKind kind) => Array.IndexOf(Kinds, kind);

		/// <summary>Ticks until this rite may run again (0 = ready).</summary>
		public static int CooldownOf(RiteKind kind)
		{
			if (kind == RiteKind.Rain)
				return rainCooldown;
			int i = IndexOf(kind);
			if (i < 0)
				return 0;
			focusIndex = i;
			focusTick = Main.GameUpdateCount;
			return cooldowns[i];
		}

		private static void StartCooldown(RiteKind kind)
		{
			int i = IndexOf(kind);
			if (i >= 0)
				cooldowns[i] = CooldownTicks;
		}

		public override void ClearWorld()
		{
			rainCooldown = 0;
			Array.Clear(cooldowns);
			LockedPhase = 0;
			LockDaysLeft = 0;
			wasDay = true;
			focusIndex = -1;
		}

		private static void Sync()
		{
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);
		}

		// ---------- the rites (server / single player) ----------

		public static void CallRain()
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			Main.StartRain();
			Main.rainTime = Main.rand.Next(MinRainTicks, MaxRainTicks);
			Main.SyncRain();
			rainCooldown = CooldownTicks;
			Sync();
		}

		/// <summary>Runs one C2 weather rite and starts its cooldown. dir = the starter's facing (for the called wind).</summary>
		public static void Perform(RiteKind kind, int dir)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			switch (kind) {
				case RiteKind.StopRain:
					Main.StopRain();
					Main.SyncRain();
					break;
				case RiteKind.CallWind:
					// Vanilla re-rolls windSpeedTarget when windCounter runs out, and only by up to +-0.1 unless
					// extremeWindCounter also runs out (Main.UpdateWindyDayState, tML 1.4.4.9). Hold both.
					Main.windSpeedTarget = (dir < 0 ? -1f : 1f) * CalledWind;
					Main.windCounter = WindHoldTicks;
					Main.extremeWindCounter = Math.Max(Main.extremeWindCounter, 10);
					break;
				case RiteKind.CalmWind:
					Main.windSpeedTarget = 0f;
					Main.windCounter = WindHoldTicks;
					Main.extremeWindCounter = Math.Max(Main.extremeWindCounter, 10);
					break;
				case RiteKind.Dawn:
					Main.fastForwardTimeToDawn = true; // same flag as the Enchanted Sundial
					break;
				case RiteKind.Dusk:
					Main.fastForwardTimeToDusk = true; // same flag as the Enchanted Moondial
					break;
				case RiteKind.EndBloodMoon:
					Main.bloodMoon = false; // the night goes on, the blood moon stops spawning its monsters
					break;
				case RiteKind.LockMoon:
					LockedPhase = Main.moonPhase;
					LockDaysLeft = MaxMoonLockDays;
					break;
				default:
					return;
			}
			StartCooldown(kind);
			Sync();
		}

		public override void PostUpdateWorld()
		{
			// Server / single player. Clients keep the last WorldData values; they are only used for friendlier messages.
			int step = (int)Math.Ceiling(Main.dayRate); // follows game time (0 while time is frozen)
			rainCooldown = Math.Max(0, rainCooldown - step);
			for (int i = 0; i < cooldowns.Length; i++)
				cooldowns[i] = Math.Max(0, cooldowns[i] - step);

			// Moon lock: vanilla moves moonPhase on at every day start (Main.UpdateTime_StartDay); put it back.
			if (Main.dayTime && !wasDay && LockDaysLeft > 0) {
				Main.moonPhase = LockedPhase;
				LockDaysLeft--;
				Sync();
			}
			wasDay = Main.dayTime;
		}

		public override void SaveWorldData(TagCompound tag) =>
			ArcaneSave.Write(tag, "c.weather", SaveVersion, t => {
				t["rainCooldown"] = rainCooldown;
				var names = new List<string>();
				var values = new List<int>();
				for (int i = 0; i < Kinds.Length; i++) {
					if (cooldowns[i] <= 0)
						continue;
					names.Add(Kinds[i].ToString()); // by name: enum values are stable, names are easier to read
					values.Add(cooldowns[i]);
				}
				t["cdNames"] = names;
				t["cdValues"] = values;
				t["moonPhase"] = LockedPhase;
				t["moonDays"] = LockDaysLeft;
			});

		public override void LoadWorldData(TagCompound tag) =>
			ArcaneSave.Read(tag, "c.weather", SaveVersion, t => {
				rainCooldown = Math.Clamp(t.GetInt("rainCooldown"), 0, CooldownTicks);
				IList<string> names = t.GetList<string>("cdNames");
				IList<int> values = t.GetList<int>("cdValues");
				for (int n = 0; n < names.Count && n < values.Count; n++) {
					if (Enum.TryParse(names[n], out RiteKind kind) && IndexOf(kind) is int i && i >= 0)
						cooldowns[i] = Math.Clamp(values[n], 0, CooldownTicks);
				}
				LockedPhase = Math.Clamp(t.GetInt("moonPhase"), 0, 7);
				LockDaysLeft = Math.Clamp(t.GetInt("moonDays"), 0, MaxMoonLockDays);
			}, migrate: (t, from) => from >= 1); // v1: only rainCooldown; the missing keys read as 0

		public override void NetSend(BinaryWriter writer)
		{
			writer.Write(rainCooldown);
			foreach (int c in cooldowns)
				writer.Write(c);
			writer.Write((byte)LockedPhase);
			writer.Write((byte)LockDaysLeft);
		}

		public override void NetReceive(BinaryReader reader)
		{
			rainCooldown = Math.Clamp(reader.ReadInt32(), 0, CooldownTicks);
			for (int i = 0; i < cooldowns.Length; i++)
				cooldowns[i] = Math.Clamp(reader.ReadInt32(), 0, CooldownTicks);
			LockedPhase = Math.Clamp((int)reader.ReadByte(), 0, 7);
			LockDaysLeft = Math.Clamp((int)reader.ReadByte(), 0, MaxMoonLockDays);
		}
	}
}
