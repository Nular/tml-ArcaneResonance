using System;
using System.IO;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Configs;
using ArcaneResonance.Common.Net;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.World.NodeMove
{
	/// <summary>
	/// Messages of the node transplant, in the T0 range 220-222 (<see cref="ArcaneNet.NodeMoveFirst"/>):
	///   220 Request  client -> server: sub u8 (0 take a node: x i16, y i16; 1 put an orb down: token i32, x i16, y i16);
	///   221 Notice   server -> client: sub u8, reason u8, x i16, y i16, aspect u8, token i32 (the answer and the effects, see the Notice* constants);
	///   222          kept free (the sky rites need no message of their own: the rite result and the world data already reach every client).
	/// </summary>
	public enum NodeMoveMsg : byte
	{
		Request = 220,
		Notice = 221,
	}

	/// <summary>
	/// The server side of the transplant and the client side of its answers. Who counts, who syncs: the server (or single player) checks every request
	/// (sender near, held pliers, research, daily count, token in the table, placement rules), changes the node list and the token table, and tells the
	/// clients; a client only sends "I finished the pliers on this node" or "I put this orb here" and shows the answer. Every field of a request is untrusted.
	/// </summary>
	public sealed class NodeNet : ModSystem
	{
		public const byte RequestTake = 0, RequestPlace = 1;
		public const byte NoticeRefused = 0, NoticePicked = 1, NoticePlaced = 2, NoticeRestored = 3, NoticeCreated = 4;

		public override void OnModLoad()
		{
			ArcaneNet.Register(NodeMoveMsg.Request, NetReceiver.Server, (r, from) => OnRequest(r, from));
			ArcaneNet.Register(NodeMoveMsg.Notice, NetReceiver.Client, (r, _) => ClientNotice(r.ReadByte(), (NodeRefusal)r.ReadByte(), r.ReadInt16(), r.ReadInt16(), r.ReadByte(), r.ReadInt32()));
		}

		// ---------- client: requests ----------

		/// <summary>Client: the pliers finished on the node at this tile.</summary>
		public static void SendTake(int x, int y)
		{
			if (Main.netMode == NetmodeID.SinglePlayer) {
				ServerTake(Main.myPlayer, x, y);
				return;
			}
			ModPacket p = ArcaneNet.Start(NodeMoveMsg.Request);
			p.Write(RequestTake);
			p.Write((short)x);
			p.Write((short)y);
			p.Send();
		}

		/// <summary>Client: put the orb with this token down on this tile.</summary>
		public static void SendPlace(int token, int x, int y)
		{
			if (Main.netMode == NetmodeID.SinglePlayer) {
				ServerPlace(Main.myPlayer, token, x, y);
				return;
			}
			ModPacket p = ArcaneNet.Start(NodeMoveMsg.Request);
			p.Write(RequestPlace);
			p.Write(token);
			p.Write((short)x);
			p.Write((short)y);
			p.Send();
		}

		// ---------- server ----------

		private static void OnRequest(BinaryReader r, int from)
		{
			byte sub = r.ReadByte();
			if (sub == RequestTake)
				ServerTake(from, r.ReadInt16(), r.ReadInt16());
			else if (sub == RequestPlace)
				ServerPlace(from, r.ReadInt32(), r.ReadInt16(), r.ReadInt16());
		}

		private static bool Refuse(int to, NodeRefusal why, int token = 0)
		{
			Notify(to, NoticeRefused, why, 0, 0, 0, token);
			return false;
		}

		/// <summary>Server / single player: takes the node at (x, y) out of the world and hands the sender an orb.</summary>
		public static bool ServerTake(int from, int x, int y)
		{
			if (from < 0 || from >= Main.maxPlayers || !Main.player[from].active || Main.player[from].dead)
				return false;
			Player player = Main.player[from];
			var cfg = ArcaneServerConfig.Instance;
			if (!cfg.AllowWorldChanges)
				return Refuse(from, NodeRefusal.Disabled);
			if (player.HeldItem.type != ModContent.ItemType<LeyPliersItem>())
				return Refuse(from, NodeRefusal.NoPliers);
			if (!NodeRules.Researched(player, NodeIds.NoteTransplant) || !NodeRules.Researched(player, NodeIds.LeyPliers))
				return Refuse(from, NodeRefusal.NotResearched);
			if (!NodeRules.TryFind(x, y, out AuraNode node))
				return Refuse(from, NodeRefusal.NoNode);
			if (Vector2.Distance(player.Center, node.World) > NodeRules.PickupReachServer * 16f)
				return Refuse(from, NodeRefusal.TooFar);
			if (AuraNodeSystem.InUnderworld(node.Y))
				return Refuse(from, NodeRefusal.Underworld); // the underworld keeps its nodes (m4-systems 7.1, AuraNodeSystem.MinUnderworldNodes)
			if (!NodeTokenSystem.CanMoveToday)
				return Refuse(from, NodeRefusal.DailyLimit);
			if (!AuraNodeSystem.RemoveNode(x, y, out AuraNode taken))
				return Refuse(from, NodeRefusal.NoNode);
			NodeToken token = NodeTokenSystem.Issue(taken, NodeRules.StrengthAfterMove(taken.Strength), player.name);

			var item = new Item(ModContent.ItemType<NodeOrbItem>());
			((NodeOrbItem)item.ModItem).SetData(token.Id, token.Aspect, token.NewStrength, token.X, token.Y);
			player.QuickSpawnItem(player.GetSource_Misc("ArcaneNodeMove"), item);
			Notify(-1, NoticePicked, NodeRefusal.Ok, taken.X, taken.Y, taken.Aspect, token.Id);
			return true;
		}

		/// <summary>Server / single player: puts the node of a waiting token down at (x, y).</summary>
		public static bool ServerPlace(int from, int tokenId, int x, int y)
		{
			if (from < 0 || from >= Main.maxPlayers || !Main.player[from].active || Main.player[from].dead)
				return false;
			Player player = Main.player[from];
			if (!ArcaneServerConfig.Instance.AllowWorldChanges)
				return Refuse(from, NodeRefusal.Disabled, tokenId);
			if (!NodeTokenSystem.Has(tokenId))
				return Refuse(from, NodeRefusal.TokenGone, tokenId); // the node is back where it stood: "灵脉已归位"
			// M4 review S2: only the player who took the node may put it down (the orb's token also rides along in its item sync, so a number seen by someone else is not enough).
			// A different player gets the same answer as a spent token and the token stays in the table.
			NodeToken waiting = NodeTokenSystem.Find(tokenId);
			if (waiting != null && waiting.Owner.Length > 0 && waiting.Owner != player.name)
				return Refuse(from, NodeRefusal.NotYours, tokenId);
			if (Vector2.Distance(player.Center, new Vector2(x * 16 + 8, y * 16 + 8)) > NodeRules.PlaceReachServer * 16f)
				return Refuse(from, NodeRefusal.TooFar, tokenId);
			NodeRefusal problem = NodeRules.PlacementProblem(x, y);
			if (problem != NodeRefusal.Ok)
				return Refuse(from, problem, tokenId);
			if (!NodeTokenSystem.TryTake(tokenId, out NodeToken token))
				return Refuse(from, NodeRefusal.TokenGone, tokenId);
			// The token's slot was reserved, so the cap cannot refuse; spacing was checked above, so it is 0 here.
			if (!AuraNodeSystem.AddNode(x, y, token.Aspect, token.NewStrength, 0)) {
				AuraNodeSystem.RestoreNode(new AuraNode { X = token.X, Y = token.Y, Aspect = token.Aspect, Strength = token.Strength });
				Notify(-1, NoticeRestored, NodeRefusal.Ok, token.X, token.Y, token.Aspect, token.Id);
				return Refuse(from, NodeRefusal.TokenGone, tokenId);
			}
			Notify(-1, NoticePlaced, NodeRefusal.Ok, x, y, token.Aspect, token.Id);
			return true;
		}

		/// <summary>Server: tells one client (to >= 0) or all of them (-1); in single player it runs the client part at once.</summary>
		public static void Notify(int to, byte sub, NodeRefusal reason, int x, int y, byte aspect, int token)
		{
			if (Main.netMode == NetmodeID.SinglePlayer) {
				ClientNotice(sub, reason, (short)x, (short)y, aspect, token);
				return;
			}
			if (Main.netMode != NetmodeID.Server)
				return;
			ModPacket p = ArcaneNet.Start(NodeMoveMsg.Notice);
			p.Write(sub);
			p.Write((byte)reason);
			p.Write((short)x);
			p.Write((short)y);
			p.Write(aspect);
			p.Write(token);
			p.Send(to);
		}

		// ---------- client: answers ----------

		private static void ClientNotice(byte sub, NodeRefusal reason, short x, short y, byte aspect, int token)
		{
			if (Main.dedServ)
				return;
			var at = new Vector2(x * 16 + 8, y * 16 + 8);
			Color color = NodeRules.ColorOf(aspect);
			switch (sub) {
				case NoticeRefused:
					Main.NewText(NodeText.Get("Refusal." + reason, reason.ToString()).Value, Color.IndianRed);
					if (reason == NodeRefusal.TokenGone)
						NodeOrbItem.MarkSpent(token); // the old orb is only glass now
					break;
				case NoticePicked:
					NodeFx.Taken(at, color);
					if (Main.LocalPlayer.Distance(at) < 40 * 16f)
						Main.NewText(NodeText.Get("Notice.Picked", "The node folds into an orb. Put it down within 30 minutes or it flies home.").Value, color);
					break;
				case NoticePlaced:
					NodeFx.Placed(at, color);
					NodeOrbItem.Consume(token);
					if (Main.LocalPlayer.Distance(at) < 60 * 16f)
						Main.NewText(NodeText.Get("Notice.Placed", "The node takes root. The ley lines shift to meet it.").Value, color);
					break;
				case NoticeRestored:
					NodeFx.Placed(at, color);
					if (Main.LocalPlayer.Distance(at) < 60 * 16f)
						Main.NewText(NodeText.Get("Notice.Restored", "An orb ran out of time. Its node flew home.").Value, color);
					break;
				case NoticeCreated:
					NodeFx.Placed(at, color);
					break;
			}
		}
	}
}
