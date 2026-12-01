using System;
using System.Collections.Generic;
using System.IO;
using ArcaneResonance.Common.Save;
using ArcaneResonance.Content.World;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Content.Ritual.Purify
{
	/// <summary>
	/// Purification circles left by finished 净化 rites (chosen-design 8.2: no discord land within 25 tiles of one).
	/// A circle is the rite core's top-left tile; it stays while that core stands and goes when the core is mined.
	/// Server authoritative, saved as world key c.purify v1, sent with vanilla WorldData so every client can draw it.
	/// </summary>
	public sealed class PurifyWorld : ModSystem
	{
		public const int SaveVersion = 1;
		public const int MaxPoints = 32;
		private const int CheckTicks = 600;

		private static readonly List<Point> points = new();
		private static int checkTimer;

		public static IReadOnlyList<Point> Points => points;

		public override void ClearWorld()
		{
			points.Clear();
			checkTimer = 0;
		}

		/// <summary>Server / single player. A second rite on the same core does not add a second circle.</summary>
		public static void AddPoint(Point core)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient || points.Contains(core))
				return;
			if (points.Count >= MaxPoints)
				points.RemoveAt(0);
			points.Add(core);
			Changed();
		}

		private static void Changed()
		{
			DiscordProtection.Invalidate();
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);
		}

		private static bool CoreStands(Point p) =>
			WorldGen.InWorld(p.X, p.Y) && Main.tile[p.X, p.Y].HasTile && Main.tile[p.X, p.Y].TileType == ModContent.TileType<RiteCoreTile>();

		public override void PostUpdateWorld()
		{
			if (Main.netMode == NetmodeID.MultiplayerClient || ++checkTimer < CheckTicks)
				return;
			checkTimer = 0;
			if (points.RemoveAll(p => !CoreStands(p)) > 0)
				Changed();
		}

		public override void SaveWorldData(TagCompound tag)
		{
			if (points.Count == 0)
				return;
			ArcaneSave.Write(tag, "c.purify", SaveVersion, t => {
				var xs = new List<int>();
				var ys = new List<int>();
				foreach (Point p in points) {
					xs.Add(p.X);
					ys.Add(p.Y);
				}
				t["x"] = xs;
				t["y"] = ys;
			});
		}

		public override void LoadWorldData(TagCompound tag) =>
			ArcaneSave.Read(tag, "c.purify", SaveVersion, t => {
				points.Clear();
				IList<int> xs = t.GetList<int>("x"), ys = t.GetList<int>("y");
				for (int i = 0; i < Math.Min(xs.Count, ys.Count) && points.Count < MaxPoints; i++)
					points.Add(new Point(Math.Clamp(xs[i], 0, Main.maxTilesX - 1), Math.Clamp(ys[i], 0, Main.maxTilesY - 1)));
			});

		public override void NetSend(BinaryWriter writer)
		{
			writer.Write((byte)points.Count);
			foreach (Point p in points) {
				writer.Write((short)p.X);
				writer.Write((short)p.Y);
			}
		}

		public override void NetReceive(BinaryReader reader)
		{
			points.Clear();
			int n = reader.ReadByte();
			for (int i = 0; i < n; i++) {
				var p = new Point(reader.ReadInt16(), reader.ReadInt16());
				if (points.Count < MaxPoints)
					points.Add(p);
			}
			DiscordProtection.Invalidate();
		}
	}
}
