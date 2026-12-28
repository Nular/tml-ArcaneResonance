using System.Collections.Generic;
using System.IO;
using ArcaneResonance.Common.Net;
using ArcaneResonance.Content.Glyphs.UI;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Content.Hammers
{
	internal enum VigilMsg : byte { State = ArcaneNet.VigilFirst, Bell, Request, Receipt, Discard }

	public sealed class VigilNet : ModSystem
	{
		internal readonly record struct Edit(byte Slot, long Serial, int Revision, byte Tier, Carving Marks);
		private static Edit? pending;
		internal static bool Busy => pending.HasValue;

		public override void OnModLoad()
		{
			ArcaneNet.Register(VigilMsg.State, NetReceiver.Client, VigilPlayer.Read);
			ArcaneNet.Register(VigilMsg.Bell, NetReceiver.Client, (r, _) => VigilFx.Bell(r.ReadVector2(), r.ReadByte(), r.ReadInt16(), r.ReadByte()));
			ArcaneNet.Register(VigilMsg.Request, NetReceiver.Server, Request);
			ArcaneNet.Register(VigilMsg.Receipt, NetReceiver.Client, Receipt);
			ArcaneNet.Register(VigilMsg.Discard, NetReceiver.Server, (_, from) => {
				if ((uint)from < Main.maxPlayers && Main.player[from].active)
					Main.player[from].GetModPlayer<VigilPlayer>().ClearEcho();
			});
		}

		public override void OnWorldUnload() => pending = null;

		internal static void DiscardEcho(Player p)
		{
			p.GetModPlayer<VigilPlayer>().ClearEcho();
			if (Main.netMode == NetmodeID.MultiplayerClient)
				ArcaneNet.Start(VigilMsg.Discard).Send();
		}

		internal static void Bell(Vector2 point, int owner, int range, int charge)
		{
			if (Main.netMode == NetmodeID.SinglePlayer) {
				VigilFx.Bell(point, owner, range, charge);
				return;
			}
			var packet = ArcaneNet.Start(VigilMsg.Bell);
			packet.WriteVector2(point);
			packet.Write((byte)owner);
			packet.Write((short)range);
			packet.Write((byte)charge);
			packet.Send();
		}

		internal static void Submit(VigilHammer hammer, Carving marks, byte tier)
		{
			Player p = Main.LocalPlayer;
			if (Busy || p.HeldItem.ModItem != hammer)
				return;
			Edit edit = new((byte)p.selectedItem, hammer.Serial, hammer.Revision, tier, marks);
			if (Main.netMode == NetmodeID.SinglePlayer) {
				bool ok = Apply(p, edit, new());
				VigilUI.Result(ok);
				return;
			}
			pending = edit;
			var packet = ArcaneNet.Start(VigilMsg.Request);
			packet.Write(edit.Slot);
			packet.Write(edit.Serial);
			packet.Write(edit.Revision);
			packet.Write(edit.Tier);
			VigilHammer.Write(packet, edit.Marks);
			packet.Send();
		}

		internal static bool Valid(VigilHammer h, Edit e, Player p, bool anvil) =>
			h.Serial == e.Serial && h.Revision == e.Revision && (e.Tier == h.Tier
				? e.Marks != h.Marks && VigilRules.CanWrite(h.Marks, e.Marks, h.Tier, p)
				: anvil && e.Tier > h.Tier && e.Tier <= VigilRules.OpenTier() && h.Marks == e.Marks);

		// A request can change the glyphs OR buy a tier. Never charge for a stale or partially valid edit.
		internal static bool Apply(Player p, Edit e, List<int> changed)
		{
			if (!p.active || p.dead || e.Slot >= 50 || e.Slot != p.selectedItem || p.itemAnimation > 0 ||
				p.HeldItem.ModItem is not VigilHammer h || GlyphAssemblySystem.Danger(p) ||
				!VigilUI.NearStation(p, out bool anvil) || !Valid(h, e, p, anvil))
				return false;
			if (e.Tier != h.Tier && !VigilRules.Pay(p.inventory, h.Tier, e.Tier, VigilRules.OpenTier(), changed))
				return false;
			h.Marks = e.Marks;
			h.Tier = e.Tier;
			h.Revision++;
			p.GetModPlayer<VigilPlayer>().ClearEcho();
			return true;
		}

		private static void Request(BinaryReader reader, int from)
		{
			if ((uint)from >= Main.maxPlayers)
				return;
			Player p = Main.player[from];
			Edit e = new(reader.ReadByte(), reader.ReadInt64(), reader.ReadInt32(), reader.ReadByte(), VigilHammer.ReadMarks(reader));
			var changed = new List<int>();
			bool ok = Apply(p, e, changed);
			var reply = ArcaneNet.Start(VigilMsg.Receipt);
			reply.Write(e.Serial);
			reply.Write(e.Revision);
			reply.Write(ok);
			if (ok) {
				changed.Add(e.Slot);
				foreach (int slot in changed)
					NetMessage.SendData(MessageID.SyncEquipment, -1, from, null, from, slot);
			}
			reply.Send(from);
		}

		// SyncEquipment deliberately excludes the local inventory owner. Mirror the approved operation
		// once against current stacks, so a pickup between request and receipt cannot be overwritten.
		internal static bool Mirror(Player p, Edit e)
		{
			if (e.Slot >= 50 || p.inventory[e.Slot].ModItem is not VigilHammer h
				|| h.Serial != e.Serial || h.Revision != e.Revision)
				return false;
			if (h.Tier != e.Tier && !VigilRules.Pay(p.inventory, h.Tier, e.Tier, e.Tier, new()))
				return false;
			h.Tier = e.Tier;
			h.Marks = e.Marks;
			h.Revision++;
			return true;
		}

		private static void Receipt(BinaryReader reader, int from)
		{
			long serial = reader.ReadInt64();
			int revision = reader.ReadInt32();
			if (pending is not Edit e || e.Serial != serial || e.Revision != revision)
				return;
			pending = null;
			if (!reader.ReadBoolean()) {
				VigilUI.Result(false);
				return;
			}
			Player p = Main.LocalPlayer;
			if (!Mirror(p, e)) {
				// The hammer or ingredients moved. Restore the owner's unchanged inventory on the server.
				for (int i = 0; i < 50; i++)
					NetMessage.SendData(MessageID.SyncEquipment, -1, -1, null, p.whoAmI, i);
				VigilUI.Result(false);
				return;
			}
			VigilUI.Result(true);
		}
	}
}
