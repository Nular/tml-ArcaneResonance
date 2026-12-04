using System;
using System.Collections.Generic;
using System.Linq;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Save;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Content.World.NodeMove
{
	/// <summary>One taken node waiting to be put down (m4-systems 7.1, review M7): where it stood and what it was, and how long the orb stays good.</summary>
	public sealed class NodeToken
	{
		public int Id;
		public short X, Y;
		public byte Aspect;
		/// <summary>Strength the node had where it stood (what a restore puts back).</summary>
		public short Strength;
		/// <summary>Strength after the transplant cost (what a put-down creates).</summary>
		public short NewStrength;
		public int TicksLeft;
		/// <summary>
		/// M4 review S2: the name of the player who took the node; only that player may put it down (<see cref="NodeNet.ServerPlace"/>). A player name, not a slot number,
		/// because the slot changes when someone reconnects while the orb is still in their bag. Empty (a token from an older save) = anyone.
		/// </summary>
		public string Owner = "";
	}

	/// <summary>
	/// The server's table of taken nodes ("待放回表", m4-systems 7.1, review M7), the daily transplant count and the number of nodes the raising rite made.
	/// Why tokens: the server cannot tell whether the orb is still in some bag, chest or offline save, so the orb carries only a token id. The
	/// token lives here: a put-down must name a token that is still in the table (and is then removed), and when the time runs out the server
	/// removes the token and puts the node back where it stood, so an old orb can no longer be placed ("灵脉已归位").
	/// Who counts, who syncs: only the server (or single player) holds and changes this table; clients never see it (the orb only shows its own fields).
	/// The node list that changes with it rides on the world data as before (AuraNodeSystem).
	/// Saved in the world as c.nodetokens v1. The time runs in ticks while the world runs, and the wall-clock time between a save and the next load
	/// is taken off as well (a world that is closed for 30 minutes brings the node back on load), see <see cref="LoadWorldData"/>.
	/// shortcut: the wall-clock part trusts the computer's clock (a changed clock only changes when an orb expires).
	/// </summary>
	public sealed class NodeTokenSystem : ModSystem
	{
		public const int SaveVersion = 1;

		/// <summary>An orb stays good for 30 minutes of play [estimate: m4-systems writes "30 游戏分钟", one game minute is one second at the normal pace, too short to carry a node, so this is 30 real minutes].</summary>
		public const int TokenTicks = 30 * 60 * 60;

		/// <summary>Transplants per world and game day (every player together).</summary>
		public const int MovesPerDay = 2;

		/// <summary>Nodes the raising rite may make per world.</summary>
		public const int MaxCreated = 12;

		private static readonly List<NodeToken> pending = new();
		private static int movesToday;
		private static int created;
		private static bool wasDay = true;

		public static int PendingCount => pending.Count;

		public static int MovesToday => movesToday;

		public static int Created => created;

		public static bool CanMoveToday => movesToday < MovesPerDay;

		public static IReadOnlyList<NodeToken> Pending => pending;

		public static bool Has(int id) => pending.Any(t => t.Id == id);

		/// <summary>The waiting token with this id, or null.</summary>
		public static NodeToken Find(int id) => pending.Find(t => t.Id == id);

		/// <summary>Server / single player: writes a token for a node that was just taken out of the world and counts the transplant.</summary>
		public static NodeToken Issue(AuraNode node, short newStrength, string owner)
		{
			int id;
			do
				id = Main.rand.Next(1, int.MaxValue);
			while (Has(id));
			var token = new NodeToken { Id = id, X = node.X, Y = node.Y, Aspect = node.Aspect, Strength = node.Strength, NewStrength = newStrength, TicksLeft = TokenTicks, Owner = owner ?? "" };
			pending.Add(token);
			movesToday++;
			return token;
		}

		/// <summary>Server / single player: removes the token (a put-down used it). False when it is not in the table (spent, expired or never issued).</summary>
		public static bool TryTake(int id, out NodeToken token)
		{
			token = pending.Find(t => t.Id == id);
			return token != null && pending.Remove(token);
		}

		/// <summary>Server / single player: counts a node made by the raising rite.</summary>
		public static void NoteCreated() => created++;

		/// <summary>Debugger: makes every waiting token run out on the next tick (the nodes go back).</summary>
		public static void ExpireAll()
		{
			foreach (NodeToken t in pending)
				t.TicksLeft = 1;
		}

		/// <summary>Debugger: gives the day's transplants back.</summary>
		public static void ResetDay() => movesToday = 0;

		public override void ClearWorld()
		{
			pending.Clear();
			movesToday = 0;
			created = 0;
			wasDay = true;
		}

		public override void PostUpdateWorld()
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			if (Main.dayTime && !wasDay)
				movesToday = 0;
			wasDay = Main.dayTime;
			if (pending.Count == 0 || !AuraSystem.IsReady)
				return;
			for (int i = pending.Count - 1; i >= 0; i--) {
				NodeToken t = pending[i];
				if (--t.TicksLeft > 0)
					continue;
				pending.RemoveAt(i);
				AuraNodeSystem.RestoreNode(new AuraNode { X = t.X, Y = t.Y, Aspect = t.Aspect, Strength = t.Strength });
				NodeNet.Notify(-1, NodeNet.NoticeRestored, NodeRefusal.Ok, t.X, t.Y, t.Aspect, t.Id);
				Mod.Logger.Info($"Node token {t.Id} ran out: the node is back at {t.X},{t.Y}.");
			}
		}

		public override void SaveWorldData(TagCompound tag) =>
			ArcaneSave.Write(tag, "c.nodetokens", SaveVersion, t => {
				t["created"] = created;
				t["movesToday"] = movesToday;
				t["savedAt"] = DateTime.UtcNow.Ticks;
				t["tokens"] = pending.Select(p => new TagCompound {
					["id"] = p.Id,
					["x"] = p.X,
					["y"] = p.Y,
					["aspect"] = AspectRegistry.Get(p.Aspect < AspectRegistry.Count ? p.Aspect : AspectRegistry.Earth).Name,
					["strength"] = p.Strength,
					["newStrength"] = p.NewStrength,
					["left"] = p.TicksLeft,
					["owner"] = p.Owner,
				}).ToList();
			});

		public override void LoadWorldData(TagCompound tag) =>
			ArcaneSave.Read(tag, "c.nodetokens", SaveVersion, t => {
				created = Math.Clamp(t.GetInt("created"), 0, 1000);
				movesToday = Math.Clamp(t.GetInt("movesToday"), 0, MovesPerDay);
				// Wall-clock time spent closed counts too (a clock set back adds nothing: the gap is clamped at 0).
				long gapTicks = 0;
				if (t.ContainsKey("savedAt"))
					gapTicks = (long)Math.Clamp((DateTime.UtcNow - new DateTime(t.GetLong("savedAt"), DateTimeKind.Utc)).TotalSeconds * 60.0, 0.0, TokenTicks);
				foreach (TagCompound n in t.GetList<TagCompound>("tokens")) {
					byte aspect = AspectRegistry.TryGet(n.GetString("aspect"), out AspectDef def) ? (byte)def.Id : (byte)AspectRegistry.Earth;
					pending.Add(new NodeToken {
						Id = n.GetInt("id"),
						X = n.GetShort("x"),
						Y = n.GetShort("y"),
						Aspect = aspect,
						Strength = n.GetShort("strength"),
						NewStrength = n.GetShort("newStrength"),
						TicksLeft = (int)Math.Max(1, n.GetInt("left") - gapTicks),
						Owner = n.GetString("owner") ?? "",
					});
				}
			});
	}
}
