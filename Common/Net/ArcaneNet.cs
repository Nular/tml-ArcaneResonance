using System;
using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Common.Net
{
	/// <summary>Who may receive (and so handle) a message.</summary>
	[Flags]
	public enum NetReceiver : byte
	{
		Server = 1,
		Client = 2,
		Both = Server | Client,
	}

	/// <summary>
	/// ModPacket dispatch. Every packet starts with one <see cref="ArcaneMessageType"/> byte.
	/// Handlers are registered once, in <see cref="MessageTable.RegisterAll"/>.
	/// Server rule (chosen-design 10.2): a server handler treats every field as untrusted, clamps it,
	/// and checks that <c>from</c> may do the action; the server then applies and broadcasts the result.
	/// </summary>
	public static class ArcaneNet
	{
		/// <param name="reader">Positioned after the type byte.</param>
		/// <param name="from">Sender's whoAmI on the server; 256 (the server) on a client.</param>
		public delegate void Handler(BinaryReader reader, int from);

		private static readonly Handler[] handlers = new Handler[256];
		private static readonly NetReceiver[] receivers = new NetReceiver[256];

		public static void Register(ArcaneMessageType type, NetReceiver receiver, Handler handler)
		{
			if (handlers[(byte)type] != null)
				throw new InvalidOperationException($"Message {type} registered twice.");
			handlers[(byte)type] = handler ?? throw new ArgumentNullException(nameof(handler));
			receivers[(byte)type] = receiver;
		}

		/// <summary>New packet with the type byte already written. Write the payload, then Send().</summary>
		public static ModPacket Start(ArcaneMessageType type)
		{
			ModPacket p = ModContent.GetInstance<ArcaneResonance>().GetPacket();
			p.Write((byte)type);
			return p;
		}

		internal static void Handle(BinaryReader reader, int from)
		{
			byte type = reader.ReadByte();
			Handler handler = handlers[type];
			var log = ModContent.GetInstance<ArcaneResonance>().Logger;
			if (handler == null) {
				log.Warn($"Unknown message type {type} from {from}, ignored.");
				return;
			}
			NetReceiver side = Main.netMode == NetmodeID.Server ? NetReceiver.Server : NetReceiver.Client;
			if ((receivers[type] & side) == 0) {
				log.Warn($"Message {(ArcaneMessageType)type} not allowed on {side} (from {from}), ignored.");
				return;
			}
			try {
				handler(reader, from);
			}
			catch (EndOfStreamException) {
				log.Warn($"Message {(ArcaneMessageType)type} from {from} was too short, ignored.");
			}
		}

		internal static void Unload()
		{
			Array.Clear(handlers);
			Array.Clear(receivers);
		}
	}
}
