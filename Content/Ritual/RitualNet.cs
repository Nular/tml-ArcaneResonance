using System.IO;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Net;
using ArcaneResonance.Content.Alchemy;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual
{
	/// <summary>
	/// Rite core interaction. The client handles its own inventory (vanilla style) and sends a request;
	/// the server re-checks everything, applies it, and refunds what it rejects. Single player calls the
	/// server functions directly, so both paths run the same code.
	/// </summary>
	public sealed class RitualNet : ModSystem
	{
		public override void OnModLoad()
		{
			ArcaneNet.Register(RitualMsg.InsertCore, NetReceiver.Server, (r, from) => {
				int x = r.ReadInt16(), y = r.ReadInt16();
				ServerInsert(from, x, y, CrystalData.Read(r));
			});
			ArcaneNet.Register(RitualMsg.TakeCore, NetReceiver.Server, (r, from) => ServerTake(from, r.ReadInt16(), r.ReadInt16()));
			ArcaneNet.Register(RitualMsg.StartRequest, NetReceiver.Server, (r, from) => ServerStart(from, r.ReadInt16(), r.ReadInt16()));
			ArcaneNet.Register(RitualMsg.StartRejected, NetReceiver.Client, (r, from) => ShowBlock((RiteBlock)r.ReadByte()));
			ArcaneNet.Register(RitualMsg.RiteResult, NetReceiver.Client, (r, from) => {
				int x = r.ReadInt16(), y = r.ReadInt16();
				ShowResult(new Vector2(x * 16 + 16, y * 16 + 16), (RiteResult)r.ReadByte());
			});
		}

		private static Mod ModRef => ModContent.GetInstance<ArcaneResonance>();

		private static LocalizedText Text(string key) => ModRef.GetLocalization($"Ritual.Rite.{key}");

		// ---------- client ----------

		public static void ClientInteract(RiteCoreTE te, Player player)
		{
			int x = te.Position.X, y = te.Position.Y;
			Item held = player.HeldItem;

			if (Main.keyState.PressingShift()) {
				if (te.Running || te.Core.IsEmpty)
					return;
				Send(RitualMsg.TakeCore, x, y, null);
				return;
			}

			if (!te.Running && te.Core.IsEmpty && held.ModItem is ArcaneCrystal crystal && !crystal.Data.IsEmpty) {
				CrystalData data = crystal.Data;
				held.stack--;
				if (held.stack <= 0)
					held.TurnToAir();
				Send(RitualMsg.InsertCore, x, y, w => data.Write(w), () => ServerInsert(player.whoAmI, x, y, data));
				return;
			}

			RiteCheck check = RiteDiagram.Evaluate(te, player);
			if (check.Block != RiteBlock.None) {
				ShowBlock(check.Block, check);
				return;
			}
			if (!RiteDiagram.HasOfferings(player)) {
				ShowBlock(RiteBlock.NoOfferings);
				return;
			}
			RiteDiagram.ConsumeOfferings(player);
			if (check.Residual)
				Main.NewText(Text("ResidualWarning").Value, Color.Gray);
			if (check.Instability > 0)
				Main.NewText(Text("Unstable").Format(check.Instability), Color.Orange);
			Send(RitualMsg.StartRequest, x, y, null, () => ServerStart(player.whoAmI, x, y));
		}

		/// <summary>Sends a request in multiplayer, or runs <paramref name="local"/> in single player.</summary>
		private static void Send(RitualMsg msg, int x, int y, System.Action<BinaryWriter> payload, System.Action local = null)
		{
			if (Main.netMode == NetmodeID.SinglePlayer) {
				if (local != null)
					local();
				else if (msg == RitualMsg.TakeCore)
					ServerTake(Main.myPlayer, x, y);
				return;
			}
			ModPacket p = ArcaneNet.Start(msg);
			p.Write((short)x);
			p.Write((short)y);
			payload?.Invoke(p);
			p.Send();
		}

		private static void ShowBlock(RiteBlock block) => ShowBlock(block, default);

		private static void ShowBlock(RiteBlock block, RiteCheck check)
		{
			if (Main.dedServ)
				return;
			string text = block == RiteBlock.NeedPedestals
				? Text("NeedPedestals").Format(check.LeftPedestals, check.RightPedestals, RiteDiagram.MinPerSide)
				: Text("Block." + block).Value;
			Main.NewText(text, Color.IndianRed);
		}

		private static void ShowResult(Vector2 center, RiteResult result)
		{
			if (Main.dedServ)
				return;
			RiteFx.OnResult(center, result);
			if (result != RiteResult.Imbalance && Main.LocalPlayer.Distance(center) < 100 * 16)
				Main.NewText(Text("Result." + result).Value, result is RiteResult.Success ? Color.Gold : Color.Orange);
		}

		// ---------- server / single player ----------

		private static RiteCoreTE TEAt(int x, int y) =>
			WorldGen.InWorld(x, y) && TileEntity.ByPosition.TryGetValue(new Point16(x, y), out TileEntity te) ? te as RiteCoreTE : null;

		private static bool InReach(Player p, RiteCoreTE te) => p.active && !p.dead && p.Distance(te.Center) < 20 * 16;

		private static void ServerInsert(int from, int x, int y, CrystalData data)
		{
			if (from < 0 || from >= Main.maxPlayers)
				return;
			Player p = Main.player[from];
			RiteCoreTE te = TEAt(x, y);
			if (data.IsEmpty)
				return;
			if (te == null || te.Running || !te.Core.IsEmpty || !InReach(p, te)) {
				RiteDiagram.GiveCrystal(p, data); // rejected: give the crystal back
				return;
			}
			te.Core = data;
			te.Sync();
		}

		private static void ServerTake(int from, int x, int y)
		{
			if (from < 0 || from >= Main.maxPlayers)
				return;
			Player p = Main.player[from];
			RiteCoreTE te = TEAt(x, y);
			if (te == null || te.Running || te.Core.IsEmpty || !InReach(p, te))
				return;
			RiteDiagram.GiveCrystal(p, te.Core);
			te.Core = default;
			te.Sync();
		}

		private static void ServerStart(int from, int x, int y)
		{
			if (from < 0 || from >= Main.maxPlayers)
				return;
			Player p = Main.player[from];
			RiteCoreTE te = TEAt(x, y);
			RiteCheck check = RiteDiagram.Evaluate(te, p);
			if (check.Block == RiteBlock.None && !InReach(p, te))
				check.Block = RiteBlock.Invalid;
			if (check.Block != RiteBlock.None) {
				RiteDiagram.Refund(p, 1f); // the client already paid
				if (Main.netMode == NetmodeID.Server) {
					ModPacket pk = ArcaneNet.Start(RitualMsg.StartRejected);
					pk.Write((byte)check.Block);
					pk.Send(toClient: from);
				}
				else
					ShowBlock(check.Block, check);
				return;
			}
			te.Begin(from, check);
		}

		/// <summary>Server / single player: tells clients near and far how a rite ended (or that it wobbled).</summary>
		public static void BroadcastResult(RiteCoreTE te, RiteResult result)
		{
			if (Main.netMode == NetmodeID.Server) {
				ModPacket p = ArcaneNet.Start(RitualMsg.RiteResult);
				p.Write((short)te.Position.X);
				p.Write((short)te.Position.Y);
				p.Write((byte)result);
				p.Send();
			}
			else
				ShowResult(te.Center, result);
		}
	}
}
