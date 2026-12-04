using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Research;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.World.NodeMove
{
	/// <summary>Texts of this group: Mods.ArcaneResonance.M4D.* from Localization/*_Mods.ArcaneResonance.M4D.hjson (F1Text style: the English default is the fallback).</summary>
	public static class NodeText
	{
		public static LocalizedText Get(string key, string fallback) =>
			ModContent.GetInstance<ArcaneResonance>().GetLocalization("M4D." + key, () => fallback);

		private static uint lastWarn;

		/// <summary>A red chat line for a refused use. An item's CanUseItem runs again every frame while the button is held, so the same line is shown at most once per 1.5 seconds of game time.</summary>
		public static void Warn(string text)
		{
			if (lastWarn != 0 && Main.GameUpdateCount - lastWarn < 90)
				return;
			lastWarn = Main.GameUpdateCount;
			Main.NewText(text, Color.IndianRed);
		}
	}

	/// <summary>
	/// Research ids of the node line (prefix C.M4n., M4 T0 0-13), registered by <see cref="NodeResearch"/>:
	///   NoteTransplant  opens the ley pliers (recipe) and the transplant itself; appears once the Lunatic Cultist is down (stage H4);
	///   NoteCreate      opens the node-raising rite; appears once the Moon Lord is down (stage H5), needs the transplant note first.
	/// </summary>
	public static class NodeIds
	{
		public const string NoteTransplant = "C.M4n.Note.Transplant";
		public const string NoteCreate = "C.M4n.Note.Create";
		public const string LeyPliers = "C.M4n.LeyPliers";
		public const string RiteCreate = "C.M4n.RiteCreate";

		public static readonly string[] All = { NoteTransplant, NoteCreate, LeyPliers, RiteCreate };
	}

	/// <summary>Why a node may not be taken or put down. Sent as one byte (the notice message), so append only.</summary>
	public enum NodeRefusal : byte
	{
		Ok,
		Disabled,
		NoPliers,
		NotResearched,
		NoNode,
		TooFar,
		Underworld,
		DailyLimit,
		TokenGone,
		OutOfWorld,
		NotOpenAir,
		TooClose,
		TownHouse,
		/// <summary>M4 review S2: the orb belongs to the player who took the node; appended last, the byte goes over the wire.</summary>
		NotYours,
	}

	/// <summary>The placement rules of a transplanted node, shared by the client (preview and early refusal) and the server (the real check).</summary>
	public static class NodeRules
	{
		/// <summary>Tiles from the ground click to a node's own aura: nodes stay this far apart (same as the boss-death node, <see cref="AuraNodeSystem.BossNodeSpacing"/>).</summary>
		public const int Spacing = AuraNodeSystem.BossNodeSpacing;

		/// <summary>A node may not be put within this many tiles (each way) of the house of a town NPC [estimate: m4-systems 7.1 says 25].</summary>
		public const int TownRange = 25;

		/// <summary>Tiles the player may be away from the node when the pliers finish (the client asks at 4, the server allows a few more for lag).</summary>
		public const int PickupReach = 4, PickupReachServer = 8;

		/// <summary>Tiles the player may be away from the target tile of a put-down (the server allows a few more for lag).</summary>
		public const int PlaceReach = 14, PlaceReachServer = 20;

		/// <summary>The strength a transplant never takes a node below (30% of 250, the strength a boss node starts with) [estimate]; a node already weaker keeps its strength.</summary>
		public const int StrengthFloor = 75;

		/// <summary>Strength after one transplant: -10%, but not under <see cref="StrengthFloor"/>, and never more than it had.</summary>
		public static short StrengthAfterMove(int strength) => (short)System.Math.Min(strength, System.Math.Max(StrengthFloor, (int)(strength * 0.9f)));

		/// <summary>Null-safe node lookup by exact tile.</summary>
		public static bool TryFind(int x, int y, out AuraNode node)
		{
			foreach (AuraNode n in AuraNodeSystem.Nodes) {
				if (n.X == x && n.Y == y) {
					node = n;
					return true;
				}
			}
			node = default;
			return false;
		}

		/// <summary>Why this tile is no place for a node, or <see cref="NodeRefusal.Ok"/>. Reads tiles, the node list and the town NPCs (all of which every side has).</summary>
		public static NodeRefusal PlacementProblem(int x, int y)
		{
			if (!WorldGen.InWorld(x, y, 10))
				return NodeRefusal.OutOfWorld;
			if (AuraNodeSystem.InUnderworld(y))
				return NodeRefusal.Underworld;
			if (!AuraNodeSystem.IsOpenAir(x, y))
				return NodeRefusal.NotOpenAir;
			if (!AuraNodeSystem.IsFree(x, y, Spacing))
				return NodeRefusal.TooClose;
			foreach (NPC n in Main.ActiveNPCs) {
				if (n.townNPC && !n.homeless && System.Math.Abs(n.homeTileX - x) <= TownRange && System.Math.Abs(n.homeTileY - y) <= TownRange)
					return NodeRefusal.TownHouse;
			}
			return NodeRefusal.Ok;
		}

		/// <summary>The colour of a node's aspect.</summary>
		public static Microsoft.Xna.Framework.Color ColorOf(int aspect) =>
			AspectRegistry.Get(aspect < AspectRegistry.Count ? aspect : AspectRegistry.Earth).Color;

		public static bool Researched(Player player, string id) => player.Arcane().IsUnlocked(id);
	}
}
