using System;
using System.IO;
using System.Linq;
using ArcaneResonance.Common;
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
	/// One crucible brew: two or three aspects with the amounts it needs, and the item it makes.
	/// The clay pot holds two aspects at most, so only the brass crucible (M2 B1) can match a three-aspect brew.
	/// </summary>
	public readonly record struct CrucibleRecipe(int AspectA, int NeedA, int AspectB, int NeedB, Func<int> Result, int AspectC = -1, int NeedC = 0)
	{
		public bool Matches(AspectList contents) =>
			contents[AspectA] >= NeedA && contents[AspectB] >= NeedB && (AspectC < 0 || contents[AspectC] >= NeedC);

		public int Kinds => AspectC < 0 ? 2 : 3;

		public string Describe()
		{
			if (NeedB <= 0) // a brew of one aspect only (enchanted mercury: mist 3)
				return $"{AspectRegistry.Get(AspectA).DisplayName.Value} {NeedA}";
			string s = $"{AspectRegistry.Get(AspectA).DisplayName.Value} {NeedA} + {AspectRegistry.Get(AspectB).DisplayName.Value} {NeedB}";
			return AspectC < 0 ? s : s + $" + {AspectRegistry.Get(AspectC).DisplayName.Value} {NeedC}";
		}
	}

	/// <summary>All crucible brews. Index is sent over the network, so append only.</summary>
	public static class CrucibleRecipes
	{
		public static readonly CrucibleRecipe[] All = {
			new(AspectRegistry.Fire, 6, AspectRegistry.Order, 4, () => ModContent.ItemType<FireOrderDraught>()),
			new(AspectRegistry.Earth, 4, AspectRegistry.Life, 4, () => ModContent.ItemType<MossTonic>()),
			new(AspectRegistry.Water, 4, AspectRegistry.Life, 4, () => ModContent.ItemType<RainDraught>()),
			// M2 B1 (plan.md 4.3): 血水 also in the clay pot; 热汤药剂 needs three aspects, so brass only.
			new(AspectRegistry.Life, 3, AspectRegistry.Chaos, 3, () => ModContent.ItemType<BloodWater>()),
			new(AspectRegistry.Fire, 4, AspectRegistry.Water, 4, () => ModContent.ItemType<HeartyBroth>(), AspectRegistry.Life, 4),
			// M3 T3 (T2-E): the design's recipe of the enchanted mercury, mist x3 in the mithril crucible (NeedB 0: no second aspect). Append only.
			EnchantedMercury.Brew,
		};

		/// <summary>
		/// First recipe the contents can make in a pot that holds maxKinds aspects, or -1. Three-aspect brews are tried first,
		/// so a brass pot with 火 水 生 makes 热汤药剂 rather than the 水 生 brew hidden inside it.
		/// </summary>
		public static int Find(AspectList contents, int maxKinds = 2)
		{
			for (int kinds = maxKinds; kinds >= 2; kinds--)
				for (int i = 0; i < All.Length; i++)
					if (All[i].Kinds == kinds && All[i].Matches(contents))
						return i;
			return -1;
		}

		/// <summary>"火 6 + 律 4, ..." for the "no recipe" hint.</summary>
		public static string Describe(int maxKinds = 2) => string.Join(", ", All.Where(r => r.Kinds <= maxKinds).Select(r => r.Describe()));
	}

	/// <summary>
	/// Crucible state shared by the clay pot (M1) and the brass crucible (M2 B1). Server / single player owns it;
	/// clients get it through TileEntitySharing.
	///   Water      filled by a water bucket; Shift + right-click pours everything out.
	///   Contents   aspects drawn out of the ingredients thrown in, at most <see cref="MaxAspects"/> kinds and
	///              <see cref="Capacity"/> points. One kind more spoils the pot (contents and water lost).
	/// </summary>
	public abstract class CrucibleTE : ModTileEntity
	{
		public const int SaveVersion = 1;

		public abstract int MaxAspects { get; }
		public abstract int Capacity { get; }
		protected abstract int TileType { get; }

		/// <summary>True for the brass crucible: mana per brew, transmutation, dissonance (plan.md 4.2 B1).</summary>
		public virtual bool Brass => false;

		public bool Water;
		public AspectList Contents { get; private set; } = new();

		public int Total => Contents.Entries.Sum(e => e.Value);

		public Vector2 Center => new(Position.X * 16 + 16, Position.Y * 16 + 16);

		public override bool IsTileValidForEntity(int x, int y)
		{
			Tile t = Main.tile[x, y];
			return t.HasTile && t.TileType == TileType && t.TileFrameX % 36 == 0 && t.TileFrameY == 0;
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

		/// <summary>
		/// F1: the hover text of the pot (it used to be a chat line too). Line 1: the water and the aspects in it. Line 2: what a bottle
		/// would make right now (and the brass mana). Line 3 (brass): transmutation is possible. The recipe list is the codex's job.
		/// </summary>
		public string ContentsText()
		{
			if (!Water)
				return AlchemyText.Get("Crucible.Empty").Value;
			if (Contents.Count == 0)
				return AlchemyText.Get("Crucible.WaterOnly").Value;
			string list = string.Join(" ", Contents.Entries.OrderBy(e => e.Key).Select(e => $"{AspectRegistry.Get(e.Key).DisplayName.Value} {e.Value}"));
			string text = AlchemyText.Get("Crucible.Contents").Format(list);
			int recipe = CrucibleRecipes.Find(Contents, MaxAspects);
			if (recipe >= 0) {
				string made = Lang.GetItemNameValue(CrucibleRecipes.All[recipe].Result());
				text += "\n" + (Brass ? F1Text.Get("Crucible.CanBrewBrass", "Bottle makes: {0} ({1} mana)").Format(made, CrucibleNet.BrassMana)
					: F1Text.Get("Crucible.CanBrew", "Bottle makes: {0}").Format(made));
			}
			if (Brass && Contents[AspectRegistry.Order] >= CrucibleNet.TransmuteOrder)
				text += "\n" + F1Text.Get("Crucible.CanTransmute", "Hold {0} ores or bars to transmute").Format(CrucibleNet.TransmuteCount);
			return text;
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

	/// <summary>陶锅: two aspects, 20 points. shortcut: no heat source; the brass crucible adds mana and transmutation.</summary>
	public sealed class ClayCrucibleTE : CrucibleTE
	{
		public override int MaxAspects => 2;
		public override int Capacity => 20;
		protected override int TileType => ModContent.TileType<ClayCrucibleTile>();
	}

	/// <summary>
	/// A 2x2 crucible tile. Right-click with: a water bucket = fill; a bottle = brew; any item with aspects = throw one in;
	/// (brass only) 3 of a transmutable ore or bar while the pot holds 律 = transmute; anything else = show the contents.
	/// Shift + right-click = pour out.
	/// </summary>
	public abstract class CrucibleTileBase : ModTile
	{
		protected abstract CrucibleTE Entity { get; }
		protected abstract int ItemType { get; }
		protected abstract Color MapColor { get; }

		public override void SetStaticDefaults()
		{
			Main.tileFrameImportant[Type] = true;
			Main.tileNoAttach[Type] = true;
			Main.tileLavaDeath[Type] = false;
			TileObjectData.newTile.CopyFrom(TileObjectData.Style2x2);
			TileObjectData.newTile.Origin = new Point16(0, 1);
			TileObjectData.newTile.CoordinateHeights = new[] { 16, 16 };
			TileObjectData.newTile.HookPostPlaceMyPlayer = Entity.Generic_HookPostPlaceMyPlayer;
			TileObjectData.addTile(Type);
			AddMapEntry(MapColor, CreateMapEntryName());
		}

		public static CrucibleTE Find(int i, int j)
		{
			Point16 tl = TileObjectData.TopLeft(i, j);
			return TileEntity.ByPosition.TryGetValue(tl, out TileEntity te) ? te as CrucibleTE : null;
		}

		public override void KillMultiTile(int i, int j, int frameX, int frameY) => Entity.Kill(i, j);

		public override bool RightClick(int i, int j)
		{
			CrucibleTE te = Find(i, j);
			if (te != null)
				CrucibleNet.ClientInteract(te, Main.LocalPlayer);
			return true;
		}

		/// <summary>
		/// F6 (review F5 must-fix 2): with an item on the cursor vanilla throws it on the ground before the tile's RightClick
		/// runs (Player.dropItemCheck, uses last tick's noThrow). MouseOver only runs when smart interact picks this very tile,
		/// MouseOverFar runs every tick with the mouse tile, so the guard sits in both.
		/// </summary>
		public override void MouseOverFar(int i, int j)
		{
			if (!Main.mouseItem.IsAir)
				Main.LocalPlayer.noThrow = 2;
		}

		public override void MouseOver(int i, int j)
		{
			Player player = Main.LocalPlayer;
			if (!Main.mouseItem.IsAir)
				player.noThrow = 2;
			player.cursorItemIconEnabled = true;
			player.cursorItemIconID = ItemType;
			HoverLine.Remember();
			CrucibleTE te = Find(i, j);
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
			CrucibleTE te = Find(i, j);
			if (te == null || !te.Water)
				return;
			bool glows = te.Contents.Entries.Any(e => e.Value > 0 && AspectRegistry.Get(e.Key).Glows);
			FxParticles.Burst(new Vector2(i * 16 + 16, j * 16 + 4), te.Brass ? 3 : 2, 0.6f, te.BrewColor, 0.5f, 30, glows);
		}
	}

	/// <summary>陶锅 (2x2).</summary>
	public sealed class ClayCrucibleTile : CrucibleTileBase
	{
		protected override CrucibleTE Entity => ModContent.GetInstance<ClayCrucibleTE>();
		protected override int ItemType => ModContent.ItemType<ClayCrucibleItem>();
		protected override Color MapColor => new(170, 100, 70);

		public override void SetStaticDefaults()
		{
			base.SetStaticDefaults();
			DustType = DustID.Clay;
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
}
