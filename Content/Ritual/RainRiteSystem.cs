using System;
using System.IO;
using ArcaneResonance.Common.Save;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Content.Ritual
{
	/// <summary>
	/// 绁堥洦 (rain-calling) world side: starts the rain and keeps the once-per-game-day cooldown (chosen-design 8.1).
	/// Server authoritative; the cooldown rides on vanilla WorldData so clients can show it before asking.
	/// Rain stops naturally (vanilla rain timer), so the change undoes itself.
	/// </summary>
	public sealed class RainRiteSystem : ModSystem
	{
		public const int SaveVersion = 1;

		/// <summary>One full game day (54000 day + 32400 night ticks).</summary>
		public const int CooldownTicks = 86400;

		/// <summary>Rain length: 6 to 9 in-game hours.</summary>
		private const int MinRainTicks = 6 * 3600, MaxRainTicks = 9 * 3600;

		public static int Cooldown { get; private set; }

		public override void ClearWorld() => Cooldown = 0;

		/// <summary>Server / single player.</summary>
		public static void CallRain()
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			Main.StartRain();
			Main.rainTime = Main.rand.Next(MinRainTicks, MaxRainTicks);
			Main.SyncRain();
			Cooldown = CooldownTicks;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);
		}

		public override void PostUpdateWorld()
		{
			// Server / single player. Clients keep the last WorldData value; it is only used for a friendlier message.
			if (Cooldown > 0)
				Cooldown -= (int)Math.Ceiling(Main.dayRate); // follows game time (0 while time is frozen)
			if (Cooldown < 0)
				Cooldown = 0;
		}

		public override void SaveWorldData(TagCompound tag) =>
			ArcaneSave.Write(tag, "c.weather", SaveVersion, t => t["rainCooldown"] = Cooldown);

		public override void LoadWorldData(TagCompound tag) =>
			ArcaneSave.Read(tag, "c.weather", SaveVersion, t => Cooldown = System.Math.Clamp(t.GetInt("rainCooldown"), 0, CooldownTicks));

		public override void NetSend(BinaryWriter writer) => writer.Write(Cooldown);

		public override void NetReceive(BinaryReader reader) => Cooldown = System.Math.Clamp(reader.ReadInt32(), 0, CooldownTicks);
	}
}
