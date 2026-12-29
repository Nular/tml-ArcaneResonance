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
	/// ModPacket dispatch. Every packet starts with one id byte. Each module owns an id range and its own
	/// byte enum, and registers its handlers from its own ModSystem.OnModLoad (plan-review 1.4), so no
	/// shared table is edited:
	///   0-31 core (<see cref="ArcaneMessageType"/>), 32-79 A research, 80-127 B alchemy, 128-191 C ritual,
	///   192-213 M3 round 3 (see the constants below), 214-254 M4 / M5.
	/// Server rule (chosen-design 10.2): a server handler treats every field as untrusted, clamps it,
	/// and checks that <c>from</c> may do the action; the server then applies and broadcasts the result.
	/// </summary>
	public static class ArcaneNet
	{
		/// <param name="reader">Positioned after the id byte.</param>
		/// <param name="from">Sender's whoAmI on the server; 256 (the server) on a client.</param>
		public delegate void Handler(BinaryReader reader, int from);

		public const byte CoreFirst = 0, CoreLast = 31;
		public const byte ResearchFirst = 32, ResearchLast = 79;
		public const byte AlchemyFirst = 80, AlchemyLast = 127;
		public const byte RitualFirst = 128, RitualLast = 191;

		// M2 group ranges inside the line ranges (plan.md 2.4). M1 values below each group's first id stay as they are.
		public const byte A1First = 40, A1Last = 55, A2First = 56, A2Last = 67, A3First = 68, A3Last = 79;
		public const byte B1First = 86, B1Last = 105, B2First = 106, B2Last = 127;
		public const byte C1First = 137, C1Last = 160, C2First = 161, C2Last = 180, ArcanaFirst = 181, ArcanaLast = 191;

		// M3 round 3 number plan (round3-plan 0-7), reserved once in T0. A group registers inside its own range from OnModLoad.
		/// <summary>Tool kit K1-K4. Unused so far: K1 and K3 send nothing, K2 rides on SigilCast, K4 on SigilCounter (kept free for later kit messages).</summary>
		public const byte KitFirst = 192, KitLast = 195;
		/// <summary>T2-A tuning towers, mana pool tuning.</summary>
		public const byte TuningFirst = 196, TuningLast = 199;
		/// <summary>T2-B arcane grove.</summary>
		public const byte GroveFirst = 200, GroveLast = 201;
		/// <summary>T2-C discord spread and tide.</summary>
		public const byte TideFirst = 202, TideLast = 205;
		/// <summary>T2-E crafting rites and crystal traits.</summary>
		public const byte CraftFirst = 206, CraftLast = 207;
		/// <summary>T2-F inlay effects and rune shards.</summary>
		public const byte InlayFxFirst = 208, InlayFxLast = 209;
		/// <summary>T2-G seal slot and new glyphs.</summary>
		public const byte GlyphExFirst = 210, GlyphExLast = 211;
		/// <summary>Every M3 arcanum shares these two ids (<see cref="Content.Ritual.ArcanaMsg"/>): byte 1 is the RiteKind, byte 2 the arcanum's own subtype.</summary>
		public const byte ArcanaEventId = 212, ArcanaRequestId = 213;
		/// <summary>M4 / M5 (13 more arcana ride on the two arcanum messages, ultimate glyphs, the sky rite).</summary>
		public const byte LaterFirst = 214, LaterLast = 254;

		// M4 number plan (M4 plan 2.2 0-3), reserved once in T0. The 13 M4 arcana add no ids: they use ArcanaEventId / ArcanaRequestId
		// (212-213) with their own subtype byte. A group registers inside its own range from OnModLoad.
		/// <summary>T2-A insight and forbidden glyph costs.</summary>
		public const byte InsightFirst = 214, InsightLast = 215;
		/// <summary>T2-B ultimate glyphs and the pool swallow payment (PoolPay; not "PoolDraw", that is a crystal trait name).</summary>
		public const byte UltimateFirst = 216, UltimateLast = 217;
		/// <summary>T2-C philosopher's cauldron (transmutation request / confirm).</summary>
		public const byte CauldronFirst = 218, CauldronLast = 219;
		/// <summary>T2-D node transplant (220), node creation rite (221), sky rites (222).</summary>
		public const byte NodeMoveFirst = 220, NodeMoveLast = 222;
		/// <summary>T2-E accessories (reserved, may stay unused).</summary>
		public const byte AccessoryFirst = 223, AccessoryLast = 223;
		/// <summary>T2-F star core and forge-ultimate rites.</summary>
		public const byte StarForgeFirst = 224, StarForgeLast = 224;
		/// <summary>Vigil hammer.</summary>
		public const byte VigilFirst = 225, VigilLast = 229;
		/// <summary>Transfer mana between a pool and a visitor's flask.</summary>
		public const byte TideFlaskFirst = 230, TideFlaskLast = 231;

		private static readonly Handler[] handlers = new Handler[256];
		private static readonly NetReceiver[] receivers = new NetReceiver[256];
		private static readonly string[] names = new string[256];

		/// <summary>Registers a handler for a message id. Any byte-backed enum works: Register(RitualMsg.Start, ...).</summary>
		public static void Register<T>(T id, NetReceiver receiver, Handler handler) where T : struct, Enum
		{
			byte b = Convert.ToByte(id);
			if (b == byte.MaxValue)
				throw new ArgumentException("Message id 255 is reserved.");
			if (handlers[b] != null)
				throw new InvalidOperationException($"Message id {b} ({id}) already registered as {names[b]}.");
			handlers[b] = handler ?? throw new ArgumentNullException(nameof(handler));
			receivers[b] = receiver;
			names[b] = $"{typeof(T).Name}.{id}";
		}

		/// <summary>New packet with the id byte already written. Write the payload, then Send().</summary>
		public static ModPacket Start<T>(T id) where T : struct, Enum
		{
			ModPacket p = ModContent.GetInstance<ArcaneResonance>().GetPacket();
			p.Write(Convert.ToByte(id));
			return p;
		}

		/// <summary>True in single player and on the server: the side that owns world state.</summary>
		public static bool IsAuthority => Main.netMode != NetmodeID.MultiplayerClient;

		internal static void Handle(BinaryReader reader, int from)
		{
			byte type = reader.ReadByte();
			Handler handler = handlers[type];
			var log = ModContent.GetInstance<ArcaneResonance>().Logger;
			if (handler == null) {
				log.Warn($"Unknown message id {type} from {from}, ignored.");
				return;
			}
			NetReceiver side = Main.netMode == NetmodeID.Server ? NetReceiver.Server : NetReceiver.Client;
			if ((receivers[type] & side) == 0) {
				log.Warn($"Message {names[type]} not allowed on {side} (from {from}), ignored.");
				return;
			}
			try {
				handler(reader, from);
			}
			catch (EndOfStreamException) {
				log.Warn($"Message {names[type]} from {from} was too short, ignored.");
			}
		}

		internal static void Unload()
		{
			Array.Clear(handlers);
			Array.Clear(receivers);
			Array.Clear(names);
		}
	}
}
