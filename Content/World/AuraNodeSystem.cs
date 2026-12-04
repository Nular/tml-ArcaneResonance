using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Configs;
using ArcaneResonance.Common.Save;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Chat;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.Utilities;

namespace ArcaneResonance.Content.World
{
	/// <summary>
	/// 节点 (chosen-design 3.3 / 8.1; the ley lines between them are built by LeyNetwork from this list). Server authoritative world data.
	///   generation: on the first world tick after the aura grid is ready, 30 / 45 / 60 nodes for small / medium / large worlds,
	///               in open air between the upper surface and the underworld, at least 90 tiles apart (seeded by the world seed);
	///               plus at least 2 in the underworld layer (M2-4, the 镇渊钉 gate), also added to older worlds once;
	///               old worlds get them too when BackfillOldWorlds is on;
	///   boss death: a new node where a boss dies (max 120 per world, none within 60 tiles of another);
	///   effect:     Base aura +Strength in its cell and +Strength/2 in the 8 cells around (so drains there heal to a higher level),
	///               and the cell's tendency becomes the node's aspect.
	/// The node list rides on vanilla WorldData (a few hundred bytes), so every client can draw them.
	/// </summary>
	public sealed class AuraNodeSystem : ModSystem
	{
		public const int SaveVersion = 1;
		public const int MaxNodes = 120;
		public const int MinSpacing = 90;
		public const int BossNodeSpacing = 60;

		/// <summary>The node list (lives in Common.Aura.AuraNodes so every line can read it).</summary>
		public static List<AuraNode> Nodes => AuraNodes.Nodes;

		private static bool loaded;
		private static bool underworldChecked;

		/// <summary>
		/// Bumped on every side whenever the node list changes (load, generation, sync, new node).
		/// LeyNetwork rebuilds the ley lines when it sees a new value.
		/// </summary>
		public static int Version { get; private set; }

		private static void Changed() => Version++;

		/// <summary>Underworld nodes every world keeps (M2-4: the 镇渊钉 gate grows its Magma·Order crystal next to one).</summary>
		public const int MinUnderworldNodes = 2;

		/// <summary>
		/// Old worlds (nodes saved before M2-4) and worlds where the normal pass found no room: add the missing underworld
		/// nodes once per load. M1 generation stops at maxTilesY - 220, above the underworld (maxTilesY - 200).
		/// </summary>
		private void EnsureUnderworldOnce()
		{
			if (underworldChecked)
				return;
			underworldChecked = true;
			if (!ArcaneServerConfig.Instance.BackfillOldWorlds)
				return;
			int before = Nodes.Count;
			GenerateUnderworld();
			for (int i = before; i < Nodes.Count; i++)
				Apply(Nodes[i]);
			if (Nodes.Count > before) {
				Changed();
				Mod.Logger.Info($"Underworld aura nodes added: {Nodes.Count - before}.");
				if (Main.netMode == NetmodeID.Server)
					NetMessage.SendData(MessageID.WorldData);
			}
		}

		private static int UnderworldTop => Main.maxTilesY - 200;

		/// <summary>Adds nodes in open air in the underworld layer until there are <see cref="MinUnderworldNodes"/> (seeded by the world seed).</summary>
		private static void GenerateUnderworld()
		{
			int have = 0;
			foreach (AuraNode n in Nodes)
				if (n.Y >= UnderworldTop)
					have++;
			var rand = new UnifiedRandom((Main.ActiveWorldFileData?.Seed ?? 0) ^ 0x4E11);
			int yMin = UnderworldTop + 10, yMax = Main.maxTilesY - 40;
			// Spread them: the first in the left half, the second in the right half, and so on.
			for (int tries = 0; tries < 8000 && have < MinUnderworldNodes && Nodes.Count < MaxNodes; tries++) {
				bool left = have % 2 == 0;
				int x = left ? rand.Next(120, Main.maxTilesX / 2) : rand.Next(Main.maxTilesX / 2, Main.maxTilesX - 120);
				int y = rand.Next(yMin, yMax);
				if (!OpenAir(x, y) || TooClose(x, y, MinSpacing))
					continue;
				Nodes.Add(new AuraNode { X = (short)x, Y = (short)y, Aspect = (byte)AspectRegistry.Fire, Strength = (short)rand.Next(200, 301) });
				have++;
			}
		}

		public override void OnModLoad() => AuraSystem.Seeded += ReapplyAll;

		// Registers the English default of the chat line (the integration adds both languages to the hjson).
		public override void PostSetupContent() =>
			Mod.GetLocalization("Ritual.Node.BossNode", () => "Where the boss fell, the aura gathers into a new node.");

		public override void Unload() => Nodes.Clear();

		public override void ClearWorld()
		{
			Nodes.Clear();
			Changed();
			loaded = false;
			underworldChecked = false;
		}

		public override void SaveWorldData(TagCompound tag)
		{
			if (!loaded)
				return;
			ArcaneSave.Write(tag, "c.nodes", SaveVersion, t => {
				t["nodes"] = Nodes.Select(NodeToTag).ToList();
			});
		}

		public override void LoadWorldData(TagCompound tag)
		{
			ArcaneSave.Read(tag, "c.nodes", SaveVersion, t => {
				foreach (TagCompound n in t.GetList<TagCompound>("nodes"))
					Nodes.Add(NodeFromTag(n));
				loaded = true;
				Changed();
			});
		}

		/// <summary>M3 T2-A (round3-plan S15): one node as saved. A node may carry a composite aspect; the aspect NAME is written, so a changed id order does not matter.</summary>
		internal static TagCompound NodeToTag(AuraNode n) => new() {
			["x"] = n.X,
			["y"] = n.Y,
			["aspect"] = AspectRegistry.Get(n.Aspect < AspectRegistry.Count ? n.Aspect : AspectRegistry.Earth).Name,
			["strength"] = n.Strength,
		};

		/// <summary>Reads what <see cref="NodeToTag"/> wrote (and the M1/M2 saves, which only ever hold base names). An unknown name reads as earth.</summary>
		internal static AuraNode NodeFromTag(TagCompound n)
		{
			byte aspect = AspectRegistry.TryGet(n.GetString("aspect"), out AspectDef def) ? (byte)def.Id : (byte)AspectRegistry.Earth;
			return new AuraNode { X = n.GetShort("x"), Y = n.GetShort("y"), Aspect = aspect, Strength = (short)Math.Clamp((int)n.GetShort("strength"), 0, 500) };
		}

		/// <summary>
		/// Debugger self-check: writes every node the way <see cref="SaveWorldData"/> does, reads it back the way <see cref="LoadWorldData"/> does
		/// and compares. Returns the number of nodes that came back different (0 = the save keeps composite aspects).
		/// </summary>
		public static int RoundTripMismatches(out int composite)
		{
			composite = 0;
			int bad = 0;
			foreach (AuraNode n in Nodes) {
				if (n.Aspect >= AspectRegistry.BaseCount && n.Aspect < AspectRegistry.Count)
					composite++;
				AuraNode back = NodeFromTag(NodeToTag(n));
				if (back.X != n.X || back.Y != n.Y || back.Aspect != n.Aspect || back.Strength != n.Strength)
					bad++;
			}
			return bad;
		}

		public override void PreUpdateWorld()
		{
			// Server / single player. Wait for the aura grid (it seeds on the first tick too).
			if (!AuraSystem.IsReady)
				return;
			if (loaded) {
				EnsureUnderworldOnce();
				return;
			}
			loaded = true;
			if (!ArcaneServerConfig.Instance.BackfillOldWorlds)
				return;
			Generate();
			GenerateUnderworld();
			underworldChecked = true;
			foreach (AuraNode n in Nodes)
				Apply(n);
			Changed();
			Mod.Logger.Info($"Aura nodes generated: {Nodes.Count}.");
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);
		}

		/// <summary>The grid was rebuilt from tiles (size change, corrupt save): put the node bonus back.</summary>
		private static void ReapplyAll()
		{
			foreach (AuraNode n in Nodes)
				Apply(n);
		}

		private static void Generate()
		{
			int want = Main.maxTilesX > 6000 ? 60 : Main.maxTilesX > 5000 ? 45 : 30;
			var rand = new UnifiedRandom((Main.ActiveWorldFileData?.Seed ?? 0) ^ 0x4E0DE);
			int yMin = Math.Max(60, (int)(Main.worldSurface * 0.35)), yMax = Main.maxTilesY - 220;
			for (int tries = 0; tries < 6000 && Nodes.Count < want; tries++) {
				int x = rand.Next(80, Main.maxTilesX - 80);
				int y = rand.Next(yMin, yMax);
				if (!OpenAir(x, y) || TooClose(x, y, MinSpacing))
					continue;
				Point cell = AuraGrid.CellOfTile(x, y);
				byte tendency = AuraSystem.GetTendency(cell.X, cell.Y);
				byte aspect = tendency < AspectRegistry.Count ? tendency : (byte)rand.Next(AspectRegistry.BaseCount); // a composite tendency is kept (T2-A, S15)
				Nodes.Add(new AuraNode { X = (short)x, Y = (short)y, Aspect = aspect, Strength = (short)rand.Next(150, 301) });
			}
		}

		private static bool OpenAir(int x, int y)
		{
			for (int i = x - 1; i <= x + 1; i++)
				for (int j = y - 1; j <= y + 1; j++)
					if (!WorldGen.InWorld(i, j) || Main.tile[i, j].HasTile && Main.tileSolid[Main.tile[i, j].TileType] || Main.tile[i, j].LiquidAmount > 0)
						return false;
			return true;
		}

		private static bool TooClose(int x, int y, int spacing)
		{
			foreach (AuraNode n in Nodes)
				if (Math.Abs(n.X - x) < spacing && Math.Abs(n.Y - y) < spacing)
					return true;
			return false;
		}

		/// <summary>Server / single player: adds the node's bonus to the aura grid.</summary>
		private static void Apply(AuraNode n)
		{
			Point c = AuraGrid.CellOfTile(n.X, n.Y);
			for (int dx = -1; dx <= 1; dx++)
				for (int dy = -1; dy <= 1; dy++)
					AuraSystem.AddBase(c.X + dx, c.Y + dy, dx == 0 && dy == 0 ? n.Strength : n.Strength / 2);
			AuraSystem.SetTendency(c.X, c.Y, n.Aspect);
		}

		/// <summary>Server / single player: a boss died here (chosen-design 3.3 "Boss 死处会长出新节点").</summary>
		internal static void OnBossDeath(NPC npc)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient || !loaded || Nodes.Count >= MaxNodes)
				return;
			int x = (int)(npc.Center.X / 16f), y = (int)(npc.Center.Y / 16f);
			if (!WorldGen.InWorld(x, y, 10) || TooClose(x, y, BossNodeSpacing))
				return;
			Point cell = AuraGrid.CellOfTile(x, y);
			byte tendency = AuraSystem.GetTendency(cell.X, cell.Y);
			var node = new AuraNode {
				X = (short)x,
				Y = (short)y,
				Aspect = tendency < AspectRegistry.Count ? tendency : (byte)AspectRegistry.Order,
				Strength = 250,
			};
			Nodes.Add(node);
			Apply(node);
			Changed();
			var text = NetworkText.FromKey("Mods.ArcaneResonance.Ritual.Node.BossNode");
			if (Main.netMode == NetmodeID.Server) {
				NetMessage.SendData(MessageID.WorldData);
				ChatHelper.BroadcastChatMessage(text, new Color(200, 220, 255));
			}
			else
				Main.NewText(text.ToString(), new Color(200, 220, 255));
		}

		/// <summary>
		/// Server / single player: adds a node now (debugger "place a node", R1 underworld nodes). Applies its aura bonus and syncs.
		/// Returns false when the list is full or another node is closer than <paramref name="spacing"/> tiles.
		/// </summary>
		public static bool AddNode(int x, int y, byte aspect, short strength, int spacing = 8)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient || Nodes.Count >= MaxNodes || !WorldGen.InWorld(x, y, 10) || TooClose(x, y, spacing))
				return false;
			var node = new AuraNode { X = (short)x, Y = (short)y, Aspect = aspect < AspectRegistry.Count ? aspect : (byte)AspectRegistry.Order, Strength = strength };
			Nodes.Add(node);
			loaded = true;
			Apply(node);
			Changed();
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);
			return true;
		}

		/// <summary>The nearest node within range (world pixels), or null.</summary>
		public static AuraNode? Nearest(Vector2 world, float range)
		{
			AuraNode? best = null;
			float bestD = range;
			foreach (AuraNode n in Nodes) {
				float d = Vector2.Distance(n.World, world);
				if (d < bestD) {
					bestD = d;
					best = n;
				}
			}
			return best;
		}

		public override void NetSend(BinaryWriter writer)
		{
			writer.Write((byte)Math.Min(Nodes.Count, MaxNodes));
			for (int i = 0; i < Nodes.Count && i < MaxNodes; i++) {
				writer.Write(Nodes[i].X);
				writer.Write(Nodes[i].Y);
				writer.Write(Nodes[i].Aspect);
				writer.Write(Nodes[i].Strength);
			}
		}

		public override void NetReceive(BinaryReader reader)
		{
			Nodes.Clear();
			int n = reader.ReadByte();
			for (int i = 0; i < n; i++) {
				short x = reader.ReadInt16(), y = reader.ReadInt16();
				byte aspect = reader.ReadByte();
				short strength = reader.ReadInt16();
				Nodes.Add(new AuraNode { X = x, Y = y, Aspect = aspect < AspectRegistry.Count ? aspect : (byte)AspectRegistry.Earth, Strength = strength });
			}
			Changed();
		}
	}

	/// <summary>Hooks boss deaths for <see cref="AuraNodeSystem.OnBossDeath"/>.</summary>
	public sealed class AuraNodeGlobalNPC : GlobalNPC
	{
		public override void OnKill(NPC npc)
		{
			// Multi-part bosses (worms) count once: only the part flagged boss that is the "real" one by vanilla rules.
			if (npc.boss && (npc.realLife < 0 || npc.realLife == npc.whoAmI))
				AuraNodeSystem.OnBossDeath(npc);
		}
	}
}
