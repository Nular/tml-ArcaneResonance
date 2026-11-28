using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual
{
	/// <summary>Why a rite cannot start. Values are sent over the network; append only.</summary>
	public enum RiteBlock : byte
	{
		None,
		NotResearched,
		NoCore,
		NeedPedestals,
		BossNearby,
		Running,
		NoOfferings,
		Invalid,
	}

	/// <summary>Result of checking a rite core against its diagram and conditions.</summary>
	public struct RiteCheck
	{
		public RiteBlock Block;
		public int LeftPedestals, RightPedestals;
		/// <summary>Pedestals without a mirror partner (chosen-design 4.3: +1 instability each).</summary>
		public int Instability;
		/// <summary>Night (天时) and surface (地利) for 镜光帷幕; when false the rite still runs but makes a residual sigil.</summary>
		public bool TimeOk, SiteOk;
		public List<Point> Pedestals;

		public bool Residual => !TimeOk || !SiteOk;
	}

	/// <summary>
	/// The one rite of the slice, 镜光帷幕 (chosen-design 5.3), and the shared checks.
	/// Diagram (mirror form): the 2x2 rite core is the axis; mirror pedestals stand within 12 tiles left and right,
	/// with their tops within 3 rows of the core's top; at least 2 on each side. A pedestal at column L-d mirrors one at L+1+d
	/// on the same row (L = core's left column).
	/// Offerings: shortcut, simplified from the design (glass x20, gems x3, a Fire·Order potion) to
	/// glass x20 and Emberbloom x3, because the crucible is not in the slice.
	/// Time: night. Site: above the surface line. Duration 30 s.
	/// </summary>
	public static class RiteDiagram
	{
		public const int SearchHalfWidth = 12;
		public const int SearchRows = 3;
		public const int MinPerSide = 2;
		public const int DurationTicks = 30 * 60;
		public const int BossRange = 50 * 16;
		public const int StayRange = 30 * 16;

		public static (int type, int stack)[] Offerings => new[] {
			(ItemID.Glass, 20),
			(ModContent.ItemType<EmberbloomHerb>(), 3),
		};

		/// <summary>Checks everything except the offerings (the server cannot see inventories).</summary>
		public static RiteCheck Evaluate(RiteCoreTE te, Player starter)
		{
			var check = new RiteCheck { Pedestals = new List<Point>() };
			if (te == null) {
				check.Block = RiteBlock.Invalid;
				return check;
			}
			int left = te.Position.X, top = te.Position.Y;
			ScanPedestals(left, top, check.Pedestals);

			var set = new HashSet<Point>(check.Pedestals);
			foreach (Point p in check.Pedestals) {
				if (p.X <= left)
					check.LeftPedestals++;
				else
					check.RightPedestals++;
				if (!set.Contains(new Point(2 * left + 1 - p.X, p.Y)))
					check.Instability++;
			}

			Vector2 center = te.Center;
			check.TimeOk = !Main.dayTime;
			check.SiteOk = top < Main.worldSurface;

			ArcanePlayer ap = starter.Arcane();
			if (te.Running)
				check.Block = RiteBlock.Running;
			else if (!ap.IsUnlocked(ResearchIds.DiagramMirror) || !ap.IsUnlocked(ResearchIds.ArcanumMirrorVeil))
				check.Block = RiteBlock.NotResearched;
			else if (te.Core.IsEmpty)
				check.Block = RiteBlock.NoCore;
			else if (check.LeftPedestals < MinPerSide || check.RightPedestals < MinPerSide)
				check.Block = RiteBlock.NeedPedestals;
			else if (BossOrEventNear(center))
				check.Block = RiteBlock.BossNearby;
			return check;
		}

		public static void ScanPedestals(int left, int top, List<Point> into)
		{
			int pedestal = ModContent.TileType<MirrorPedestalTile>();
			for (int x = left - SearchHalfWidth; x <= left + 1 + SearchHalfWidth; x++) {
				for (int y = top - SearchRows; y <= top + SearchRows; y++) {
					if (!WorldGen.InWorld(x, y))
						continue;
					Tile t = Main.tile[x, y];
					if (t.HasTile && t.TileType == pedestal && t.TileFrameY == 0)
						into.Add(new Point(x, y));
				}
			}
		}

		public static bool BossOrEventNear(Vector2 center)
		{
			if (Main.invasionType > 0)
				return true;
			foreach (NPC n in Main.ActiveNPCs)
				if (n.boss && n.Distance(center) < BossRange)
					return true;
			return false;
		}

		public static bool HasOfferings(Player p)
		{
			foreach ((int type, int stack) in Offerings)
				if (p.CountItem(type, stack) < stack)
					return false;
			return true;
		}

		public static void ConsumeOfferings(Player p)
		{
			foreach ((int type, int stack) in Offerings)
				for (int n = 0; n < stack; n++)
					p.ConsumeItem(type);
		}

		/// <summary>Server / single player: gives offerings back. fraction 1 = all, 0.5 = half (rounded down).</summary>
		public static void Refund(Player p, float fraction)
		{
			foreach ((int type, int stack) in Offerings) {
				int n = (int)(stack * fraction);
				if (n > 0)
					p.QuickSpawnItem(p.GetSource_Misc("ArcaneRiteRefund"), type, n);
			}
		}

		/// <summary>Server / single player: gives a crystal back to a player.</summary>
		public static void GiveCrystal(Player p, CrystalData data)
		{
			if (data.IsEmpty)
				return;
			var item = new Item(ModContent.ItemType<ArcaneCrystal>());
			((ArcaneCrystal)item.ModItem).SetData(data);
			p.QuickSpawnItem(p.GetSource_Misc("ArcaneRiteCore"), item);
		}
	}
}
