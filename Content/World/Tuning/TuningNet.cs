using System;
using System.IO;
using ArcaneResonance.Common;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Net;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Mana;
using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.World.DiscordTide;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Chat;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.World.Tuning
{
	/// <summary>
	/// Messages of the tuning towers and the tuned pool, in the T0 range 196-199 (<see cref="ArcaneNet.TuningFirst"/>).
	/// Every request is "pay first, refund on refusal" (<see cref="ClientRefunds"/>): the client takes the crystal or the upgrade item from its own
	/// hand, sends the ticket, and the server answers a refusal with a refund. The server never creates the paid item on request.
	/// </summary>
	public enum TuningMsg : byte
	{
		/// <summary>Client -> server: kind u8 (0 pool, 1 tower), tile x i16, tile y i16 (of the entity), crystal (5 bytes), ticket u8. Puts a crystal in a free slot.</summary>
		SlotSet = 196,
		/// <summary>Client -> server: kind u8, x i16, y i16. Takes the last filled slot back (the server hands the crystal to the sender).</summary>
		SlotTake = 197,
		/// <summary>Client -> server: x i16, y i16 (of a mana pool), ticket u8. Upgrades the pool to a deep pool with the item the client paid.</summary>
		DeepUpgrade = 198,
		/// <summary>Client -> server: x i16, y i16 of the tower, ticket u8 for one Soul of Night.</summary>
		CallTide = 199,
	}

	/// <summary>
	/// Right-click flows and the server's checks for tower and pool crystals and the deep pool upgrade (M3 T2-A).
	/// Who counts, who syncs: the server (or single player) validates, changes the tile entity and sends it with TileEntitySharing; a client only
	/// shows what it was sent. Every field of a request is untrusted: the entity must exist at that position, the sender must be near it, the crystal bytes are validated by
	/// <see cref="CrystalData.Read"/>, and the stage gate is checked again here.
	/// </summary>
	public sealed class TuningNet : ModSystem
	{
		public const byte KindPool = 0, KindTower = 1;
		/// <summary>Arcane stage H3 (after Plantera): a tower may hold a crystal.</summary>
		public const int CrystalStage = 5;
		/// <summary>Arcane stage H2 (all three mechanical bosses): a pool may be deepened.</summary>
		public const int DeepStage = 4;
		/// <summary>Tiles the sender may stand away from the entity.</summary>
		public const int Reach = 14;

		public override void OnModLoad()
		{
			ArcaneNet.Register(TuningMsg.SlotSet, NetReceiver.Server, (r, from) => ServerSet(from, r.ReadByte(), r.ReadInt16(), r.ReadInt16(), CrystalData.Read(r), r.ReadByte()));
			ArcaneNet.Register(TuningMsg.SlotTake, NetReceiver.Server, (r, from) => ServerTake(from, r.ReadByte(), r.ReadInt16(), r.ReadInt16()));
			ArcaneNet.Register(TuningMsg.DeepUpgrade, NetReceiver.Server, (r, from) => ServerUpgrade(from, r.ReadInt16(), r.ReadInt16(), r.ReadByte()));
			ArcaneNet.Register(TuningMsg.CallTide, NetReceiver.Server, (r, from) => ServerTide(from, r.ReadInt16(), r.ReadInt16(), r.ReadByte()));
		}

		// ---------- client ----------

		private static void Say(string key, string english, params object[] args) =>
			Main.NewText(TuningText.Get(key, english).Format(args), new Color(255, 200, 150));

		/// <summary>Sends in multiplayer, runs <paramref name="local"/> in single player (where this client is the server).</summary>
		private static void Send(TuningMsg msg, Action<BinaryWriter> payload, Action local)
		{
			if (Main.netMode == NetmodeID.SinglePlayer) {
				local();
				return;
			}
			ModPacket p = ArcaneNet.Start(msg);
			payload(p);
			p.Send();
		}

		/// <summary>Takes one item of the held stack, remembers it for a refund, and returns the ticket.</summary>
		private static byte Pay(Item held)
		{
			Item paid = held.Clone();
			paid.stack = 1;
			held.stack--;
			if (held.stack <= 0)
				held.TurnToAir();
			return ClientRefunds.Record(paid);
		}

		/// <summary>Client: right-click on a tower. Returns true when something was done (so vanilla does not go on).</summary>
		public static bool ClientTowerInteract(TuningTowerTE te, Player player)
		{
			short x = te.Position.X, y = te.Position.Y;
			if (Main.keyState.PressingShift()) {
				if (te.Crystal.IsEmpty)
					return false;
				Send(TuningMsg.SlotTake, w => { w.Write(KindTower); w.Write(x); w.Write(y); }, () => ServerTake(player.whoAmI, KindTower, x, y));
				return true;
			}
			Item held = HeldItems.Real(player);
			if (held.type == ItemID.SoulofNight && !held.IsAir) {
				if (TideBlock(te) is string reason) {
					ExplainTide(player.whoAmI, reason);
					return true;
				}
				byte soul = Pay(held);
				Send(TuningMsg.CallTide, w => { w.Write(x); w.Write(y); w.Write(soul); }, () => ServerTide(player.whoAmI, x, y, soul));
				return true;
			}
			if (held.IsAir || held.ModItem is not ArcaneCrystal crystal || crystal.Data.IsEmpty || crystal.Data.IsStarCore) // M4: a star core only goes in a rite core
				return false;
			if (ArcaneZones.Stage() < CrystalStage) {
				Say("Tower.NeedPlantera", "The tower does not answer a crystal yet. Something in the jungle has to fall first.");
				return true;
			}
			if (!te.Crystal.IsEmpty) {
				Say("Tower.Full", "The tower already holds a crystal. Shift + right-click takes it out.");
				return true;
			}
			CrystalData data = crystal.Data;
			byte ticket = Pay(held);
			Send(TuningMsg.SlotSet, w => { w.Write(KindTower); w.Write(x); w.Write(y); data.Write(w); w.Write(ticket); },
				() => ServerSet(player.whoAmI, KindTower, x, y, data, ticket));
			return true;
		}

		/// <summary>Client: right-click on a mana pool (tune slot, deep pool upgrade).</summary>
		public static bool ClientPoolInteract(ManaPoolTE te, Player player)
		{
			short x = te.Position.X, y = te.Position.Y;
			if (Main.keyState.PressingShift()) {
				if (te.FilledSlots == 0)
					return false;
				Send(TuningMsg.SlotTake, w => { w.Write(KindPool); w.Write(x); w.Write(y); }, () => ServerTake(player.whoAmI, KindPool, x, y));
				return true;
			}
			Item held = HeldItems.Real(player);
			if (held.IsAir)
				return false;
			if (held.ModItem is DeepPoolUpgrade) {
				if (te.Level >= 1) {
					Say("Pool.AlreadyDeep", "This pool is already deep.");
					return true;
				}
				if (ArcaneZones.Stage() < DeepStage) {
					Say("Pool.NeedMech", "The basin will not take the ring yet. Wait until the three iron guardians of the sky are down.");
					return true;
				}
				byte ticket = Pay(held);
				Send(TuningMsg.DeepUpgrade, w => { w.Write(x); w.Write(y); w.Write(ticket); }, () => ServerUpgrade(player.whoAmI, x, y, ticket));
				return true;
			}
			if (held.ModItem is ArcaneCrystal crystal && !crystal.Data.IsEmpty && !crystal.Data.IsStarCore) {
				CrystalData data = crystal.Data;
				if (data.Tier < ManaPoolTE.MinTuneTier) {
					Say("Pool.TierLow", "The pool only tunes to a crystal of tier {0} or more.", ManaPoolTE.MinTuneTier);
					return true;
				}
				if (te.FilledSlots >= te.Slots) {
					Say("Pool.SlotsFull", "Every tuning slot is taken. Shift + right-click takes the last crystal out.");
					return true;
				}
				byte ticket = Pay(held);
				Send(TuningMsg.SlotSet, w => { w.Write(KindPool); w.Write(x); w.Write(y); data.Write(w); w.Write(ticket); },
					() => ServerSet(player.whoAmI, KindPool, x, y, data, ticket));
				return true;
			}
			return false;
		}

		// ---------- server (and single player) ----------

		private static Player SenderOrNull(int from) => from >= 0 && from < Main.maxPlayers && Main.player[from].active && !Main.player[from].dead ? Main.player[from] : null;

		private static bool InReach(Player p, int x, int y) => p.Center.Distance(new Vector2(x * 16 + 16, y * 16 + 16)) <= Reach * 16f;

		private static T EntityAt<T>(int x, int y) where T : TileEntity => TileEntity.ByPosition.TryGetValue(new Point16(x, y), out TileEntity te) ? te as T : null;

		internal static string TideBlock(TuningTowerTE te) =>
			DiscordTideSystem.BlockReason() ?? (TuningNetwork.BeamCountOf(te) == 0 ? "NeedBeam" : null);

		private static void ExplainTide(int player, string reason)
		{
			string key = DiscordTideSystem.TidePrefix + reason;
			if (Main.netMode == NetmodeID.Server)
				ChatHelper.SendChatMessageToClient(NetworkText.FromKey(key), Color.LightSalmon, player);
			else if (!Main.dedServ)
				Main.NewText(Language.GetTextValue(key), Color.LightSalmon);
		}

		internal static void ServerTide(int from, int x, int y, byte ticket)
		{
			Player p = SenderOrNull(from);
			var tower = p != null && InReach(p, x, y) ? EntityAt<TuningTowerTE>(x, y) : null;
			string issue = "TooFar";
			if (tower != null) {
				// A teammate might have removed the far end of this beam since the last network update.
				TuningNetwork.Rebuild();
				issue = TuningNetwork.BeamCountOf(tower) == 0 ? "NeedBeam" :
					DiscordTideSystem.CallAtTower(tower.CenterTile.ToPoint());
			}
			if (issue == null)
				return;
			ClientRefunds.SendRefund(from, ticket);
			if (p != null)
				ExplainTide(from, issue);
		}

		private static void ServerSet(int from, byte kind, int x, int y, CrystalData data, byte ticket)
		{
			Player p = SenderOrNull(from);
			bool ok = false;
			if (p != null && !data.IsEmpty && !data.IsStarCore && InReach(p, x, y)) { // untrusted: a star core is refused on the server too
				if (kind == KindPool) {
					ManaPoolTE pool = EntityAt<ManaPoolTE>(x, y);
					if (pool != null && data.Tier >= ManaPoolTE.MinTuneTier && pool.TrySetTune(data)) {
						pool.Sync();
						ok = true;
					}
				}
				else if (kind == KindTower) {
					TuningTowerTE tower = EntityAt<TuningTowerTE>(x, y);
					if (tower != null && tower.Crystal.IsEmpty && ArcaneZones.Stage() >= CrystalStage) {
						tower.Crystal = data;
						tower.Sync();
						ok = true;
					}
				}
			}
			if (!ok)
				ClientRefunds.SendRefund(from, ticket);
		}

		private static void ServerTake(int from, byte kind, int x, int y)
		{
			Player p = SenderOrNull(from);
			if (p == null || !InReach(p, x, y))
				return;
			CrystalData back = default;
			if (kind == KindPool) {
				ManaPoolTE pool = EntityAt<ManaPoolTE>(x, y);
				if (pool != null && pool.TakeLastTune(out back))
					pool.Sync();
			}
			else if (kind == KindTower) {
				TuningTowerTE tower = EntityAt<TuningTowerTE>(x, y);
				if (tower != null && !tower.Crystal.IsEmpty) {
					back = tower.Crystal;
					tower.Crystal = default;
					tower.Sync();
				}
			}
			RiteDiagram.GiveCrystal(p, back); // does nothing for an empty crystal
		}

		private static void ServerUpgrade(int from, int x, int y, byte ticket)
		{
			Player p = SenderOrNull(from);
			ManaPoolTE pool = p != null && InReach(p, x, y) ? EntityAt<ManaPoolTE>(x, y) : null;
			if (pool == null || pool.Level >= 1 || ArcaneZones.Stage() < DeepStage) {
				ClientRefunds.SendRefund(from, ticket);
				return;
			}
			pool.Upgrade();
		}
	}
}
