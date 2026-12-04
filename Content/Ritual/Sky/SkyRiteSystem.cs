using System;
using System.IO;
using ArcaneResonance.Common.Save;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Chat;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Content.Ritual.Sky
{
	/// <summary>
	/// World side of the three sky rites (天穹仪式, m4-systems 8.2): what each does to the sky, the cooldown of each (3 game days for the meteor, 1 for the others, each
	/// rite its own, counted in game time like the weather rites), and the 60 seconds of the star shower.
	/// Who counts, who syncs: the server (or single player) runs the rites and counts the cooldowns and the shower; the cooldowns ride on the world data (NetSend) so a
	/// client can say "try again in N minutes"; meteorite tiles reach clients through WorldGen.meteor's own tile square, the falling stars through the projectile sync.
	/// Basis (decompiled tML 1.4.4.9 Terraria.WorldGen and Terraria.Main, docs/dev/m4/t2-d.md section 1):
	///   meteor    WorldGen.dropMeteor() gives up silently when the world already holds more than 400 * (width / 4200) meteorite tiles above the surface line, and when no
	///             player is active; it picks a spot away from the spawn, and WorldGen.meteor then writes the tiles, broadcasts the vanilla chat line and sends a tile square (40);
	///   stars     there is no Main.starfallBoost; the field is Star.starfallBoost and is one factor for the whole night. Vanilla spawns a falling star as projectile 720 (a spawner) at the
	///             top of the world, aimed with ai[1] = a player's index (WorldGen.UpdateWorld, the "FallingStar" source); the rite does the same per player, at most 10 each in 60 s;
	///   moons     Main.stopMoonEvent() ends the Pumpkin Moon and the Frost Moon and clears the wave counters on the server.
	/// </summary>
	public sealed class SkyRiteSystem : ModSystem
	{
		public const int SaveVersion = 1;
		public const int DayTicks = 86400;

		/// <summary>The three rites with a cooldown here, and its length in ticks of game time.</summary>
		public static readonly RiteKind[] Kinds = { RiteKind.CallMeteor, RiteKind.StarShower, RiteKind.FinalMoon };
		private static readonly int[] lengths = { 3 * DayTicks, DayTicks, DayTicks };
		private static readonly int[] cooldowns = new int[3];

		/// <summary>Star shower: 60 seconds, at most 10 stars per player (m4-systems 8.2).</summary>
		public const int ShowerTicks = 60 * 60;
		public const int ShowerMaxPerPlayer = 10;

		/// <summary>The projectile vanilla's falling star spawner uses (WorldGen.UpdateWorld spawns type 720 with ai[1] = the player it aims at).</summary>
		public const int StarSpawnerProjectile = 720;

		private static int showerLeft;
		private static readonly int[] showerCount = new int[Main.maxPlayers];
		private static readonly int[] showerNext = new int[Main.maxPlayers];

		public static bool ShowerActive => showerLeft > 0;

		private static int IndexOf(RiteKind kind) => Array.IndexOf(Kinds, kind);

		public static bool IsSky(RiteKind kind) => IndexOf(kind) >= 0;

		/// <summary>Ticks until this rite may run again (0 = ready).</summary>
		public static int CooldownOf(RiteKind kind) => IndexOf(kind) is int i && i >= 0 ? cooldowns[i] : 0;

		public static void StartCooldown(RiteKind kind)
		{
			int i = IndexOf(kind);
			if (i >= 0)
				cooldowns[i] = lengths[i];
		}

		/// <summary>Debugger: makes every sky rite ready again.</summary>
		public static void ClearCooldowns() => Array.Clear(cooldowns);

		public static void Sync()
		{
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);
		}

		public override void SetStaticDefaults()
		{
			// Registered here so NetworkText.FromKey finds them (the hjson of this group holds the translations).
			SkyText.Get("ShowerStart", "Stars loosen overhead and begin to fall.");
			SkyText.Get("ShowerEnd", "The last star has fallen.");
			SkyText.Get("MoonEnded", "The moon is let go. The night is only a night again.");
			SkyText.Get("MeteorEnough", "The sky already holds enough stone. The rite finds nothing to call.");
		}

		public override void ClearWorld()
		{
			Array.Clear(cooldowns);
			Array.Clear(showerCount);
			Array.Clear(showerNext);
			showerLeft = 0;
		}

		// ---------- the rites (server / single player) ----------

		/// <summary>Meteorite tiles above the surface line (what dropMeteor counts against its cap).</summary>
		public static int CountMeteorite(int stopAbove = int.MaxValue)
		{
			int count = 0;
			for (int x = 5; x < Main.maxTilesX - 5; x++) {
				for (int y = 5; y < Main.worldSurface; y++) {
					Tile t = Main.tile[x, y];
					if (t.HasTile && t.TileType == TileID.Meteorite && ++count > stopAbove)
						return count; // M5 E: same early exit as vanilla dropMeteor's own count
				}
			}
			return count;
		}

		// M5 E (t2-d shortcut): dropMeteor does not return success, and counting the whole map again afterwards costs about 9 million tile reads.
		// The vanilla WorldGen.meteor call that places the stone returns true when it lands, so the hook notes that instead of a second count.
		private static bool meteorLanded;

		public override void Load() => On_WorldGen.meteor += NoteMeteor;

		public override void Unload() => On_WorldGen.meteor -= NoteMeteor;

		private static bool NoteMeteor(On_WorldGen.orig_meteor orig, int i, int j, bool ignorePlayers)
		{
			bool landed = orig(i, j, ignorePlayers);
			meteorLanded |= landed;
			return landed;
		}

		/// <summary>Vanilla's own limit for dropMeteor: more meteorite than this above the surface and it does nothing.</summary>
		public static int MeteoriteCap => (int)(400.0 * (Main.maxTilesX / 4200.0));

		/// <summary>Runs dropMeteor and says whether a meteor landed (the meteorite count went up). The caller starts the cooldown on success.</summary>
		public static bool CallMeteor(out bool capReached)
		{
			capReached = CountMeteorite(MeteoriteCap) > MeteoriteCap;
			if (capReached)
				return false;
			meteorLanded = false;
			WorldGen.dropMeteor(); // writes the tiles, broadcasts the vanilla line, sends the tile square
			return meteorLanded;
		}

		/// <summary>Starts the 60 seconds of falling stars.</summary>
		public static void StartShower()
		{
			showerLeft = ShowerTicks;
			Array.Clear(showerCount);
			for (int i = 0; i < showerNext.Length; i++)
				showerNext[i] = 60 + Main.rand.Next(120);
			Say("ShowerStart", new Color(190, 210, 255));
		}

		/// <summary>Ends the Pumpkin Moon and the Frost Moon, whichever runs.</summary>
		public static void EndMoons()
		{
			Main.stopMoonEvent();
			Say("MoonEnded", new Color(210, 200, 255));
		}

		private static void Say(string key, Color color)
		{
			NetworkText text = NetworkText.FromKey("Mods.ArcaneResonance.M4D.Sky." + key);
			if (Main.netMode == NetmodeID.Server)
				ChatHelper.BroadcastChatMessage(text, color);
			else
				Main.NewText(text.ToString(), color);
		}

		public override void PostUpdateWorld()
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			int step = (int)Math.Ceiling(Main.dayRate); // follows game time (0 while time is frozen)
			for (int i = 0; i < cooldowns.Length; i++)
				cooldowns[i] = Math.Max(0, cooldowns[i] - step);
			if (showerLeft > 0)
				UpdateShower();
		}

		private static void UpdateShower()
		{
			showerLeft--;
			if (showerLeft <= 0 || Main.dayTime) {
				showerLeft = 0;
				Say("ShowerEnd", new Color(190, 210, 255));
				return;
			}
			for (int i = 0; i < Main.maxPlayers; i++) {
				Player p = Main.player[i];
				if (!p.active || p.dead || showerCount[i] >= ShowerMaxPerPlayer || p.position.Y >= Main.worldSurface * 16.0)
					continue; // stars fall on players on or above the surface, like vanilla's aimed stars
				if (--showerNext[i] > 0)
					continue;
				showerNext[i] = ShowerTicks / ShowerMaxPerPlayer - 30 + Main.rand.Next(60);
				if (SpawnStar(p))
					showerCount[i]++;
			}
		}

		/// <summary>One falling star over a player, the way WorldGen.UpdateWorld spawns its aimed ones (top of the world, within 40 tiles sideways, aimed at the player).</summary>
		private static bool SpawnStar(Player p)
		{
			int range = Main.rand.Next(1, 640);
			var at = new Vector2(p.position.X + Main.rand.Next(-range, range + 1), Main.rand.Next((int)(Main.maxTilesY * 0.05)) * 16f);
			if (Collision.SolidCollision(at, 16, 16))
				return false;
			float vx = Main.rand.Next(-100, 101), vy = Main.rand.Next(200) + 100;
			float k = 12f / (float)Math.Sqrt(vx * vx + vy * vy);
			Projectile.NewProjectile(new EntitySource_Misc("FallingStar"), at.X, at.Y, vx * k, vy * k, StarSpawnerProjectile, 0, 0f, Main.myPlayer, 0f, p.whoAmI);
			return true;
		}

		// ---------- save and sync ----------

		public override void SaveWorldData(TagCompound tag) =>
			ArcaneSave.Write(tag, "c.skyrites", SaveVersion, t => {
				t["names"] = new System.Collections.Generic.List<string>(Array.ConvertAll(Kinds, k => k.ToString())); // by name, like the weather cooldowns
				t["values"] = new System.Collections.Generic.List<int>(cooldowns);
			});

		public override void LoadWorldData(TagCompound tag) =>
			ArcaneSave.Read(tag, "c.skyrites", SaveVersion, t => {
				var names = t.GetList<string>("names");
				var values = t.GetList<int>("values");
				for (int n = 0; n < names.Count && n < values.Count; n++)
					if (Enum.TryParse(names[n], out RiteKind kind) && IndexOf(kind) is int i && i >= 0)
						cooldowns[i] = Math.Clamp(values[n], 0, lengths[i]);
			});

		public override void NetSend(BinaryWriter writer)
		{
			foreach (int c in cooldowns)
				writer.Write(c);
		}

		public override void NetReceive(BinaryReader reader)
		{
			for (int i = 0; i < cooldowns.Length; i++)
				cooldowns[i] = Math.Clamp(reader.ReadInt32(), 0, lengths[i]);
		}
	}
}
