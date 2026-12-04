using System;
using System.Collections.Generic;
using System.IO;
using ArcaneResonance.Common.Net;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual
{
	/// <summary>
	/// The two network messages every M3 arcanum shares (round3-plan 0-7): ids 212 and 213 (<see cref="ArcaneNet.ArcanaEventId"/>).
	/// Packet = [id][RiteKind u8][subtype u8][payload]. An arcanum registers its own subtypes from OnModLoad with
	/// <see cref="ArcanaNet.RegisterEvent"/> / <see cref="ArcanaNet.RegisterRequest"/> and builds packets with
	/// <see cref="ArcanaNet.StartEvent"/> / <see cref="ArcanaNet.StartRequest"/>. Server rule (chosen-design 10.2): a request handler
	/// treats every field as untrusted and checks that the sender may do it.
	/// </summary>
	public enum ArcanaMsg : byte
	{
		/// <summary>Server -> clients: kind u8, subtype u8, payload.</summary>
		Event = ArcaneNet.ArcanaEventId,
		/// <summary>Client -> server: kind u8, subtype u8, payload.</summary>
		Request = ArcaneNet.ArcanaRequestId,
	}

	public static class ArcanaNet
	{
		private static readonly Dictionary<(byte kind, byte sub), ArcaneNet.Handler> events = new();
		private static readonly Dictionary<(byte kind, byte sub), ArcaneNet.Handler> requests = new();

		/// <summary>Client side handler of a server -> client subtype.</summary>
		public static void RegisterEvent(RiteKind kind, byte subtype, ArcaneNet.Handler handler) => Add(events, kind, subtype, handler, "event");

		/// <summary>Server side handler of a client -> server subtype.</summary>
		public static void RegisterRequest(RiteKind kind, byte subtype, ArcaneNet.Handler handler) => Add(requests, kind, subtype, handler, "request");

		private static void Add(Dictionary<(byte, byte), ArcaneNet.Handler> table, RiteKind kind, byte subtype, ArcaneNet.Handler handler, string what)
		{
			if (handler == null)
				throw new ArgumentNullException(nameof(handler));
			if (!table.TryAdd(((byte)kind, subtype), handler))
				throw new InvalidOperationException($"Arcanum {what} {kind}/{subtype} registered twice.");
		}

		/// <summary>New server -> client packet with the id, kind and subtype already written.</summary>
		public static ModPacket StartEvent(RiteKind kind, byte subtype) => Start(ArcanaMsg.Event, kind, subtype);

		/// <summary>New client -> server packet with the id, kind and subtype already written.</summary>
		public static ModPacket StartRequest(RiteKind kind, byte subtype) => Start(ArcanaMsg.Request, kind, subtype);

		private static ModPacket Start(ArcanaMsg id, RiteKind kind, byte subtype)
		{
			ModPacket p = ArcaneNet.Start(id);
			p.Write((byte)kind);
			p.Write(subtype);
			return p;
		}

		internal static void Dispatch(Dictionary<(byte, byte), ArcaneNet.Handler> table, BinaryReader r, int from)
		{
			byte kind = r.ReadByte(), sub = r.ReadByte();
			if (table.TryGetValue((kind, sub), out ArcaneNet.Handler handler))
				handler(r, from);
			else
				ModContent.GetInstance<ArcaneResonance>().Logger.Warn($"Arcanum message {kind}/{sub} from {from} has no handler, ignored.");
		}

		internal static Dictionary<(byte, byte), ArcaneNet.Handler> Events => events;
		internal static Dictionary<(byte, byte), ArcaneNet.Handler> Requests => requests;
	}

	/// <summary>Registers the two shared arcanum messages.</summary>
	public sealed class ArcanaNetSystem : ModSystem
	{
		public override void OnModLoad()
		{
			ArcaneNet.Register(ArcanaMsg.Event, NetReceiver.Client, (r, from) => ArcanaNet.Dispatch(ArcanaNet.Events, r, from));
			ArcaneNet.Register(ArcanaMsg.Request, NetReceiver.Server, (r, from) => ArcanaNet.Dispatch(ArcanaNet.Requests, r, from));
		}

		public override void Unload()
		{
			ArcanaNet.Events.Clear();
			ArcanaNet.Requests.Clear();
		}
	}
}
