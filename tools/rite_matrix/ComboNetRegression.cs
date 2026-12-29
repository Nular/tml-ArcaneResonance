using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Content.Glyphs;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Net;
using Terraria.Net.Sockets;
using static ArcaneResonance.Common.Casting.GlyphId;

internal static partial class FirstStepsRegression
{
	// Capture what the engine really sends from the attacking client.
	private sealed class Wire : ISocket
	{
		internal readonly List<byte[]> Sent = new();
		public void AsyncSend(byte[] data, int offset, int size, SocketSendCallback callback, object state = null) =>
			Sent.Add(data.AsSpan(offset, size).ToArray());
		public bool IsConnected() => true;
		public void Close() { }
		public void Connect(RemoteAddress address) { }
		public void AsyncReceive(byte[] data, int offset, int size, SocketReceiveCallback callback, object state = null) { }
		public bool IsDataAvailable() => false;
		public void SendQueuedPackets() { }
		public bool StartListening(SocketConnectionAccepted callback) => false;
		public void StopListening() { }
		public RemoteAddress GetRemoteAddress() => null;
	}

	// Read the first NPCBuffs packet exactly as another player would. The counter must be in it
	// already, even if nobody else hits the boss or applies a second status.
	private static void CounterPacket(Action<string, bool> check)
	{
		var state = (Main.netMode, Main.dedServ, Main.npc);
		var clients = (RemoteClient[])Netplay.Clients.Clone();
		var buffers = (MessageBuffer[])NetMessage.buffer.Clone();
		var wire = new Wire();
		try {
			Main.netMode = NetmodeID.Server;
			Main.dedServ = true;
			Array.Fill(NetMessage.buffer, new MessageBuffer());
			Array.Fill(Netplay.Clients, new RemoteClient());
			NetMessage.buffer[0] = new MessageBuffer { broadcast = true };
			Netplay.Clients[0] = new RemoteClient { Socket = wire, State = 10 };
			Main.npc = new NPC[Main.maxNPCs + 1];
			var npc = Main.npc[3] = new NPC { whoAmI = 3, active = true };
			npc.SetDefaults(NPCID.QueenBee);
			int buff = BuffID.Count - 1;
			bool applied = ArcaneResonance.Content.Ritual.SigilSystem.MarkCounter(npc, buff, 1200);
			var updates = wire.Sent.Where(bytes => bytes[2] == MessageID.NPCBuffs).ToArray();
			var packet = updates.FirstOrDefault();
			check("专服第一次克制发出的唯一状态包已包含新减益和完整时长", applied && updates.Length == 1
				&& BitConverter.ToInt16(packet, 3) == 3 && BitConverter.ToUInt16(packet, 5) == buff && BitConverter.ToInt16(packet, 7) == 1200);
		}
		finally {
			(Main.netMode, Main.dedServ, Main.npc) = state;
			clients.CopyTo(Netplay.Clients, 0);
			buffers.CopyTo(NetMessage.buffer, 0);
		}
	}

	// Hits resolve on the attacker, statuses live on the server. The server answers every buff packet
	// (53 add, 137 remove) with its full list (54), so a status removed only locally comes straight back.
	private static void ComboNet(Player player, Action<string, bool> check)
	{
		var old = (Main.netMode, Main.dedServ, Netplay.Connection.Socket, NetMessage.buffer[256], Main.npc);
		var wire = new Wire();
		int chill = ModContent.BuffType<GlyphChill>(), charged = ModContent.BuffType<GlyphCharged>();
		NPC client = null, server = null;
		// Refreshing a status runs the loader's global hooks, empty in this standalone world.
		var hooks = typeof(BuffLoader).GetFields(BindingFlags.NonPublic | BindingFlags.Static)
			.Where(f => f.Name.StartsWith("Hook") && f.FieldType.IsArray && f.GetValue(null) == null).ToArray();

		void Fresh()
		{
			NPC Body() => new NPC { active = true, whoAmI = 5, type = NPCID.Zombie, lifeMax = 600, life = 600, width = 16, height = 22 };
			client = Body();
			server = Body();
			Main.npc = Enumerable.Repeat(new NPC { active = false }, Main.maxNPCs + 1).ToArray();
			Main.npc[5] = client;
			wire.Sent.Clear();
		}

		void Relay()
		{
			Main.netMode = NetmodeID.SinglePlayer;
			foreach (byte[] packet in wire.Sent) {
				using var r = new BinaryReader(new MemoryStream(packet));
				r.ReadUInt16();
				byte id = r.ReadByte();
				if (id is not (MessageID.AddNPCBuff or MessageID.RequestNPCBuffRemoval) || r.ReadInt16() != 5)
					continue;
				int type = r.ReadUInt16();
				if (id == MessageID.AddNPCBuff)
					server.AddBuff(type, r.ReadInt16(), quiet: true);
				else
					server.RequestBuffRemoval(type);
				server.buffType.CopyTo(client.buffType, 0);
				server.buffTime.CopyTo(client.buffTime, 0);
			}
			wire.Sent.Clear();
		}

		bool Hit(params GlyphId[] glyphs)
		{
			var chain = new SpellChain(Touch, glyphs[^1]);
			Main.netMode = NetmodeID.MultiplayerClient;
			// A heavy strike first carries over the light face, exactly as VigilSwing.OnHitNPC does.
			if (glyphs.Length > 1)
				GlyphImpact.Apply(client, new(Touch, glyphs[0]), 1);
			bool splash = GlyphImpact.React(client, chain);
			GlyphImpact.Apply(client, chain, 1);
			Relay();
			return splash;
		}

		bool Has(int type) => client.HasBuff(type) && server.HasBuff(type);
		bool Gone(int type) => !client.HasBuff(type) && !server.HasBuff(type);

		try {
			foreach (FieldInfo f in hooks)
				f.SetValue(null, Array.CreateInstance(f.FieldType.GetElementType(), 0));
			Main.dedServ = true;
			Netplay.Connection.Socket = wire;
			NetMessage.buffer[256] = new MessageBuffer();
			new GlyphImpactSetup().SetStaticDefaults();

			Fresh();
			Hit(Soak);
			check("联机客户端打湿敌人，服务端收到潮湿", Has(BuffID.Wet) && Has(chill));
			bool first = Hit(Ignite), gone = Gone(BuffID.Wet), second = Hit(Ignite);
			check("联机点燃消耗潮湿，只溅射一次，下一锤要重新铺垫", first && gone && !second && Has(BuffID.OnFire));

			Fresh();
			Hit(Freeze);
			bool chilled = Has(chill);
			Hit(Push);
			check("联机推开打碎受寒，两端都解除，碎冰不能连吃", chilled && Gone(chill) && Has(BuffID.Frostburn));

			Fresh();
			Hit(Soak, Freeze);
			check("联机余音先打湿再冻结，同一锤内的增删按顺序到达", Has(BuffID.Frozen) && Gone(BuffID.Wet) && Has(chill));

			Fresh();
			client.AddBuff(charged, 300, quiet: true);
			server.AddBuff(charged, 300, quiet: true);
			var bolt = new GlyphBoltProj();
			typeof(ModType<Projectile>).GetProperty("Entity").SetValue(bolt, new Projectile { owner = player.whoAmI, active = true });
			Main.netMode = NetmodeID.MultiplayerClient;
			GlyphReactions.Apply(bolt, client, new SpellCode(new(Bolt, Push), 1, 0, false), 20);
			Relay();
			check("联机雷殛传导后电荷耗尽，不会每发都传", Gone(charged));

			Fresh();
			Main.netMode = NetmodeID.SinglePlayer;
			var soak = new SpellChain(Touch, Soak);
			GlyphImpact.Apply(client, soak, 1);
			check("单机连招照常消耗，不发包", GlyphImpact.React(client, new(Touch, Ignite))
				&& !client.HasBuff(BuffID.Wet) && wire.Sent.Count == 0);
		}
		finally {
			foreach (FieldInfo f in hooks)
				f.SetValue(null, null);
			(Main.netMode, Main.dedServ, Netplay.Connection.Socket, NetMessage.buffer[256], Main.npc) = old;
		}
	}
}
