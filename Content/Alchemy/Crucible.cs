using System;
using System.IO;
using System.Linq;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Common.Net;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Common.Save;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.ObjectData;

namespace ArcaneResonance.Content.Alchemy
{
	/// <summary>
	/// One crucible brew: two aspects with the amounts it needs, and the item it makes.
	/// The clay pot holds two aspects at most, so every M1 brew is a pair (chosen-design 3.2).
	/// </summary>
	public readonly record struct CrucibleRecipe(int AspectA, int NeedA, int AspectB, int NeedB, Func<int> Result)
	{
		public bool Matches(AspectList contents) => contents[AspectA] >= NeedA && contents[AspectB] >= NeedB;
	}

	/// <summary>All clay-pot brews. Index is sent over the network, so append only.</summary>
	public static class CrucibleRecipes
	{
		public static readonly CrucibleRecipe[] All = {
			new(AspectRegistry.Fire, 6, AspectRegistry.Order, 4, () => ModContent.ItemType<FireOrderDraught>()),
			new(AspectRegistry.Earth, 4, AspectRegistry.Life, 4, () => ModContent.ItemType<MossTonic>()),
			new(AspectRegistry.Water, 4, AspectRegistry.Life, 4, () => ModContent.ItemType<RainDraught>()),
		};

		/// <summary>First recipe the contents can make, or -1.</summary>
		public static int Find(AspectList contents)
		{
			for (int i = 0; i < All.Length; i++)
				if (All[i].Matches(contents))
					return i;
			return -1;
		}

		/// <summary>"火 6 + 律 4, ..." for the "no recipe" hint.</summary>
		public static string Describe() => string.Join(", ", All.Select(r =>
			$"{AspectRegistry.Get(r.AspectA).DisplayName.Value} {r.NeedA} + {AspectRegistry.Get(r.AspectB).DisplayName.Value} {r.NeedB}"));
	}

	/// <summary>
	/// 陶锅 state. Server / single player owns it; clients get it through TileEntitySharing.
	///   Water      filled by a water bucket; Shift + right-click pours everything out.
	///   Contents   aspects drawn out of the ingredients thrown in, at most <see cref="MaxAspects"/> kinds and
	///              <see cref="Capacity"/> points. A third kind spoils the pot (contents and water lost).
	/// shortcut: no heat source and no transmutation (3 in 1 out) yet; add them with the brass crucible (M2).
	/// </summary>
	public sealed class ClayCrucibleTE : ModTileEntity
	{
		public const int SaveVersion = 1;
		public const int MaxAspects = 2;
		public const int Capacity = 20;

		public bool Water;
		public AspectList Contents { get; private set; } = new();

		public int Total => Contents.Entries.Sum(e => e.Value);

		public Vector2 Center => new(Position.X * 16 + 16, Position.Y * 16 + 16);

		public override bool IsTileValidForEntity(int x, int y)
		{
			Tile t = Main.tile[x, y];
			return t.HasTile && t.TileType == ModContent.TileType<ClayCrucibleTile>() && t.TileFrameX % 36 == 0 && t.TileFrameY == 0;
		}

		/// <summary>Main colour of the brew (mean of the aspect colours by amount), for effects and tint.</summary>
		public Color BrewColor
		{
			get {
				if (Contents.Count == 0)
					return new Color(80, 140, 230);
				Vector3 sum = Vector3.Zero;
				int n = 0;
				foreach (var e in Contents.Entries) {
					sum += AspectRegistry.Get(e.Key).Color.ToVector3() * e.Value;
					n += e.Value;
				}
				return new Color(sum / Math.Max(1, n));
			}
		}

		public string ContentsText()
		{
			if (!Water)
				return AlchemyText.Get("Crucible.Empty").Value;
			if (Contents.Count == 0)
				return AlchemyText.Get("Crucible.WaterOnly").Value;
			string list = string.Join(" ", Contents.Entries.OrderBy(e => e.Key).Select(e => $"{AspectRegistry.Get(e.Key).DisplayName.Value} {e.Value}"));
			return AlchemyText.Get("Crucible.Contents").Format(list);
		}

		/// <summary>True when adding these aspects would bring in a third kind.</summary>
		public bool WouldSpoil(AspectList add)
		{
			int kinds = Contents.Entries.Count(e => e.Value > 0);
			foreach (var e in add.Entries)
				if (e.Value > 0 && Contents[e.Key] <= 0)
					kinds++;
			return kinds > MaxAspects;
		}

		public void Sync()
		{
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.TileEntitySharing, -1, -1, null, ID, Position.X, Position.Y);
		}

		public override void SaveData(TagCompound tag)
		{
			ArcaneSave.Write(tag, "data", SaveVersion, t => {
				t["water"] = Water;
				t["contents"] = Contents.Save();
			});
		}

		public override void LoadData(TagCompound tag)
		{
			ArcaneSave.Read(tag, "data", SaveVersion, t => {
				Water = t.GetBool("water");
				Contents = new AspectList();
				Contents.Load(t.GetList<TagCompound>("contents"));
			});
		}

		public override void NetSend(BinaryWriter writer)
		{
			writer.Write(Water);
			Contents.Write(writer);
		}

		public override void NetReceive(BinaryReader reader)
		{
			Water = reader.ReadBoolean();
			Contents = new AspectList();
			Contents.Read(reader);
		}
	}

	/// <summary>
	/// 陶锅 (2x2). Right-click with: a water bucket = fill; a bottle = brew; any item with aspects = throw one in;
	/// anything else = show the contents. Shift + right-click = pour out.
	/// </summary>
	public sealed class ClayCrucibleTile : ModTile
	{
		public override void SetStaticDefaults()
		{
			Main.tileFrameImportant[Type] = true;
			Main.tileNoAttach[Type] = true;
			Main.tileLavaDeath[Type] = false;
			TileObjectData.newTile.CopyFrom(TileObjectData.Style2x2);
			TileObjectData.newTile.Origin = new Point16(0, 1);
			TileObjectData.newTile.CoordinateHeights = new[] { 16, 16 };
			TileObjectData.newTile.HookPostPlaceMyPlayer = ModContent.GetInstance<ClayCrucibleTE>().Generic_HookPostPlaceMyPlayer;
			TileObjectData.addTile(Type);
			AddMapEntry(new Color(170, 100, 70), CreateMapEntryName());
			DustType = DustID.Clay;
		}

		public static ClayCrucibleTE Find(int i, int j)
		{
			Point16 tl = TileObjectData.TopLeft(i, j);
			return TileEntity.ByPosition.TryGetValue(tl, out TileEntity te) ? te as ClayCrucibleTE : null;
		}

		public override void KillMultiTile(int i, int j, int frameX, int frameY)
		{
			ModContent.GetInstance<ClayCrucibleTE>().Kill(i, j);
		}

		public override bool RightClick(int i, int j)
		{
			ClayCrucibleTE te = Find(i, j);
			if (te != null)
				CrucibleNet.ClientInteract(te, Main.LocalPlayer);
			return true;
		}

		public override void MouseOver(int i, int j)
		{
			Player player = Main.LocalPlayer;
			player.noThrow = 2;
			player.cursorItemIconEnabled = true;
			player.cursorItemIconID = ModContent.ItemType<ClayCrucibleItem>();
			ClayCrucibleTE te = Find(i, j);
			if (te != null)
				player.cursorItemIconText = te.ContentsText();
		}

		public override void NearbyEffects(int i, int j, bool closer)
		{
			// Client only: a slow bubble in the brew's colour. One tile of the 2x2 does it.
			if (Main.dedServ || Main.gamePaused || !closer || !Main.rand.NextBool(30))
				return;
			Tile t = Main.tile[i, j];
			if (t.TileFrameX % 36 != 0 || t.TileFrameY != 0)
				return;
			ClayCrucibleTE te = Find(i, j);
			if (te == null || !te.Water)
				return;
			bool glows = te.Contents.Entries.Any(e => e.Value > 0 && AspectRegistry.Get(e.Key).Glows);
			FxParticles.Burst(new Vector2(i * 16 + 16, j * 16 + 4), 2, 0.6f, te.BrewColor, 0.5f, 30, glows);
		}
	}

	public sealed class ClayCrucibleItem : ModItem
	{
		public override void SetDefaults()
		{
			Item.DefaultToPlaceableTile(ModContent.TileType<ClayCrucibleTile>());
			Item.width = 28;
			Item.height = 24;
			Item.rare = ItemRarityID.Blue;
			Item.value = Item.sellPrice(silver: 20);
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ItemID.ClayBlock, 20)
				.AddIngredient(ItemID.Torch, 2)
				.AddTile(TileID.Furnaces)
				.AddCondition(ResearchConditions.Unlocked(ResearchIds.CrucibleClay))
				.Register();
		}
	}

	/// <summary>
	/// Crucible requests. The client pays from its own inventory (vanilla style) and sends a request; the server
	/// re-checks, applies and broadcasts. On refusal it does not spawn anything: it sends the request's refund ticket back and the
	/// client returns what its own ledger says it paid (Common.Net.ClientRefunds, M1 review 1.5). Single player calls the server functions directly.
	/// </summary>
	public sealed class CrucibleNet : ModSystem
	{
		public const float Reach = 20 * 16;

		private enum FxKind : byte { Splash, Spoil, Brew }

		public override void OnModLoad()
		{
			ArcaneNet.Register(AlchemyMsg.CrucibleFill, NetReceiver.Server, (r, from) => {
				int x = r.ReadInt16(), y = r.ReadInt16();
				ServerFill(from, x, y, r.ReadByte());
			});
			ArcaneNet.Register(AlchemyMsg.CrucibleAdd, NetReceiver.Server, (r, from) => {
				int x = r.ReadInt16(), y = r.ReadInt16();
				int type = r.ReadInt32();
				ServerAdd(from, x, y, type, r.ReadByte());
			});
			ArcaneNet.Register(AlchemyMsg.CrucibleBrew, NetReceiver.Server, (r, from) => {
				int x = r.ReadInt16(), y = r.ReadInt16();
				int recipe = r.ReadByte();
				ServerBrew(from, x, y, recipe, r.ReadByte());
			});
			ArcaneNet.Register(AlchemyMsg.CrucibleEmpty, NetReceiver.Server, (r, from) => ServerEmpty(from, r.ReadInt16(), r.ReadInt16()));
			ArcaneNet.Register(AlchemyMsg.CrucibleFx, NetReceiver.Client, (r, from) => {
				int x = r.ReadInt16(), y = r.ReadInt16();
				var kind = (FxKind)Math.Min(r.ReadByte(), (byte)FxKind.Brew);
				PlayFx(new Vector2(x * 16 + 16, y * 16 + 8), kind, new Color(r.ReadByte(), r.ReadByte(), r.ReadByte()));
			});
			ArcaneNet.Register(AlchemyMsg.CrucibleRefused, NetReceiver.Client, (r, from) => {
				string key = r.ReadString(), arg = r.ReadString();
				ShowTell(key, arg, r.ReadBoolean());
			});
		}

		// ---------- client ----------

		public static void ClientInteract(ClayCrucibleTE te, Player player)
		{
			int x = te.Position.X, y = te.Position.Y;
			Item held = player.HeldItem;

			if (Main.keyState.PressingShift()) {
				if (te.Water)
					Send(AlchemyMsg.CrucibleEmpty, x, y, null, () => ServerEmpty(player.whoAmI, x, y));
				return;
			}

			if (held.type == ItemID.WaterBucket) {
				if (te.Water) {
					Say(AlchemyText.Get("Crucible.HasWater").Value, Color.Gray);
					return;
				}
				Pay(player, held);
				player.QuickSpawnItem(player.GetSource_Misc("ArcaneCrucible"), ItemID.EmptyBucket);
				byte ticket = ClientRefunds.Record(new Item(ItemID.WaterBucket));
				Send(AlchemyMsg.CrucibleFill, x, y, w => w.Write(ticket), () => ServerFill(player.whoAmI, x, y, ticket));
				return;
			}

			if (held.type == ItemID.Bottle) {
				int recipe = CrucibleRecipes.Find(te.Contents);
				if (!te.Water || recipe < 0) {
					Say(AlchemyText.Get("Crucible.NoRecipe").Format(CrucibleRecipes.Describe()), Color.Gray);
					return;
				}
				Pay(player, held);
				byte ticket = ClientRefunds.Record(new Item(ItemID.Bottle));
				Send(AlchemyMsg.CrucibleBrew, x, y, w => { w.Write((byte)recipe); w.Write(ticket); }, () => ServerBrew(player.whoAmI, x, y, recipe, ticket));
				return;
			}

			if (!held.IsAir && AspectSystem.GetItemAspects(held.type) is AspectList aspects && aspects.Count > 0) {
				if (!te.Water) {
					Say(AlchemyText.Get("Crucible.NeedWater").Value, Color.Gray);
					return;
				}
				int type = held.type;
				Item paid = held.Clone();
				paid.stack = 1;
				Pay(player, held);
				byte ticket = ClientRefunds.Record(paid);
				Send(AlchemyMsg.CrucibleAdd, x, y, w => { w.Write(type); w.Write(ticket); }, () => ServerAdd(player.whoAmI, x, y, type, ticket));
				return;
			}

			Say(te.ContentsText(), Color.LightBlue);
		}

		private static void Pay(Player player, Item held)
		{
			held.stack--;
			if (held.stack <= 0)
				held.TurnToAir();
		}

		private static void Send(AlchemyMsg msg, int x, int y, Action<BinaryWriter> payload, Action local)
		{
			if (Main.netMode == NetmodeID.SinglePlayer) {
				local();
				return;
			}
			ModPacket p = ArcaneNet.Start(msg);
			p.Write((short)x);
			p.Write((short)y);
			payload?.Invoke(p);
			p.Send();
		}

		private static void Say(string text, Color color)
		{
			if (!Main.dedServ)
				Main.NewText(text, color);
		}

		private static void PlayFx(Vector2 at, FxKind kind, Color color)
		{
			if (Main.dedServ)
				return;
			switch (kind) {
				case FxKind.Splash:
					FxParticles.Burst(at, 8, 1.5f, color, 0.6f, 25, glow: false);
					SoundEngine.PlaySound(SoundID.Splash, at);
					break;
				case FxKind.Spoil:
					FxParticles.Burst(at, 30, 3f, new Color(90, 90, 90), 0.9f, 45, glow: false);
					SoundEngine.PlaySound(SoundID.Item14 with { Volume = 0.5f }, at);
					break;
				case FxKind.Brew:
					FxParticles.Burst(at, 24, 2.5f, color, 0.8f, 40, glow: true);
					SoundEngine.PlaySound(SoundID.Item3, at);
					break;
			}
		}

		// ---------- server / single player ----------

		private static ClayCrucibleTE TEAt(int x, int y) =>
			WorldGen.InWorld(x, y) && TileEntity.ByPosition.TryGetValue(new Point16(x, y), out TileEntity te) ? te as ClayCrucibleTE : null;

		/// <summary>Checks the sender and the pot; null when the request must be dropped.</summary>
		private static ClayCrucibleTE Check(int from, int x, int y, out Player p)
		{
			p = from >= 0 && from < Main.maxPlayers ? Main.player[from] : null;
			if (p == null || !p.active || p.dead)
				return null;
			ClayCrucibleTE te = TEAt(x, y);
			if (te == null)
				return null;
			if (p.Distance(te.Center) > Reach) {
				Tell(from, "TooFar");
				return null;
			}
			return te;
		}

		private static void Give(Player p, int type)
		{
			if (type > ItemID.None && type < ItemLoader.ItemCount)
				p.QuickSpawnItem(p.GetSource_Misc("ArcaneCrucible"), type);
		}

		private static void ServerFill(int from, int x, int y, byte ticket)
		{
			ClayCrucibleTE te = Check(from, x, y, out _);
			if (te == null || te.Water) {
				ClientRefunds.SendRefund(from, ticket); // the client gives itself the water bucket back from its own ledger
				return;
			}
			te.Water = true;
			te.Sync();
			Fx(te, FxKind.Splash, new Color(80, 140, 230));
		}

		private static void ServerAdd(int from, int x, int y, int type, byte ticket)
		{
			ClayCrucibleTE te = Check(from, x, y, out _);
			bool validType = type > ItemID.None && type < ItemLoader.ItemCount;
			AspectList add = validType ? AspectSystem.GetItemAspects(type) : null;
			if (te == null || add == null || add.Count == 0) {
				ClientRefunds.SendRefund(from, ticket);
				if (te != null && add == null)
					Tell(from, "NoAspects");
				return;
			}
			if (!te.Water) {
				ClientRefunds.SendRefund(from, ticket);
				Tell(from, "NeedWater");
				return;
			}
			int adding = add.Entries.Sum(e => e.Value);
			if (te.Total + adding > ClayCrucibleTE.Capacity) {
				ClientRefunds.SendRefund(from, ticket);
				Tell(from, "Full", ClayCrucibleTE.Capacity.ToString());
				return;
			}
			if (te.WouldSpoil(add)) {
				te.Water = false;
				te.Contents.Clear();
				te.Sync();
				Fx(te, FxKind.Spoil, Color.Gray);
				Tell(from, "Spoiled");
				return;
			}
			foreach (var e in add.Entries)
				te.Contents.Add(e.Key, e.Value);
			te.Sync();
			Fx(te, FxKind.Splash, te.BrewColor);
		}

		private static void ServerBrew(int from, int x, int y, int recipe, byte ticket)
		{
			ClayCrucibleTE te = Check(from, x, y, out Player p);
			if (te == null || recipe < 0 || recipe >= CrucibleRecipes.All.Length || !te.Water || !CrucibleRecipes.All[recipe].Matches(te.Contents)) {
				ClientRefunds.SendRefund(from, ticket);
				return;
			}
			CrucibleRecipe r = CrucibleRecipes.All[recipe];
			Color color = te.BrewColor;
			te.Contents.TrySpend(r.AspectA, r.NeedA);
			te.Contents.TrySpend(r.AspectB, r.NeedB);
			te.Sync();
			int result = r.Result();
			Give(p, result);
			Fx(te, FxKind.Brew, color);
			Tell(from, "Brewed", result.ToString(), good: true);
		}

		private static void ServerEmpty(int from, int x, int y)
		{
			ClayCrucibleTE te = Check(from, x, y, out _);
			if (te == null || !te.Water)
				return;
			te.Water = false;
			te.Contents.Clear();
			te.Sync();
			Fx(te, FxKind.Splash, new Color(80, 140, 230));
		}

		private static void Fx(ClayCrucibleTE te, FxKind kind, Color color)
		{
			if (Main.netMode == NetmodeID.Server) {
				ModPacket p = ArcaneNet.Start(AlchemyMsg.CrucibleFx);
				p.Write((short)te.Position.X);
				p.Write((short)te.Position.Y);
				p.Write((byte)kind);
				p.Write(color.R);
				p.Write(color.G);
				p.Write(color.B);
				p.Send();
			}
			else
				PlayFx(te.Center + new Vector2(0, -8), kind, color);
		}

		/// <summary>Server / single player: a chat line for one player. key is under Alchemy.Crucible; "Brewed" takes an item type.</summary>
		private static void Tell(int from, string key, string arg = "", bool good = false)
		{
			if (Main.netMode == NetmodeID.Server) {
				ModPacket p = ArcaneNet.Start(AlchemyMsg.CrucibleRefused);
				p.Write(key);
				p.Write(arg);
				p.Write(good);
				p.Send(toClient: from);
			}
			else
				ShowTell(key, arg, good);
		}

		private static readonly string[] tellKeys = { "TooFar", "NoAspects", "NeedWater", "Full", "Spoiled", "Brewed" };

		private static void ShowTell(string key, string arg, bool good)
		{
			if (Array.IndexOf(tellKeys, key) < 0)
				return; // untrusted key from the network
			if (key == "Brewed" && int.TryParse(arg, out int type) && type > ItemID.None && type < ItemLoader.ItemCount)
				arg = Lang.GetItemNameValue(type);
			Say(AlchemyText.Get("Crucible." + key).Format(arg), good ? Color.LightGreen : Color.IndianRed);
		}
	}
}