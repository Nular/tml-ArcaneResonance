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

		// Mercury needs a crucible capable of fusion, even if a jar already holds Mist.
		internal bool Fits(int maxKinds) => NeedB == 0 ? maxKinds >= 4 : Kinds <= maxKinds;

		// Called after the server has checked this recipe and collected any mana.
		internal void Spend(AspectList contents)
		{
			contents.TrySpend(AspectA, NeedA);
			contents.TrySpend(AspectB, NeedB);
			if (AspectC >= 0)
				contents.TrySpend(AspectC, NeedC);
		}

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
					if (All[i].Kinds == kinds && All[i].Fits(maxKinds) && All[i].Matches(contents))
						return i;
			return -1;
		}

		/// <summary>"火 6 + 律 4, ..." for the "no recipe" hint.</summary>
		public static string Describe(int maxKinds = 2) => string.Join(", ", All.Where(r => r.Fits(maxKinds)).Select(r => r.Describe()));
	}

	internal enum IngredientResult { Added, NoAspects, NeedWater, Full, TooManyKinds }

	/// <summary>
	/// Crucible state shared by the clay pot (M1) and the brass crucible (M2 B1). Server / single player owns it;
	/// clients get it through TileEntitySharing.
	///   Water      a water bucket or bottled water fills the pot. Emptying is confirmed at the bench.
	///   Contents   aspects drawn out of the ingredients thrown in, at most <see cref="MaxAspects"/> kinds and
	///              <see cref="Capacity"/> points. An extra kind stays in the inventory.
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

		public Vector2 Center => new(Position.X * 16 + (this is PhilosopherCauldronTE ? 24 : 16), Position.Y * 16 + 16);
		internal int Tile => TileType;

		internal bool Fuses => this is MithrilCrucibleTE or PhilosopherCauldronTE;

		internal bool CanFuse(int product)
		{
			if (!Water || !Fuses || (uint)product >= AspectRegistry.Count ||
				AspectTree.RecipeOf(AspectRegistry.Get(product).Name) is not { } pair ||
				!AspectTree.IsLayerOpen(pair.Layer))
				return false;
			int a = Contents[pair.ParentA], b = Contents[pair.ParentB];
			if (a < 2 || b < 2) return false;
			return Contents.Count < MaxAspects || Contents[product] > 0 || a == 2 || b == 2;
		}

		public (int a, int b, AspectRecipe recipe)? FindFusable()
		{
			for (int a = 0; a < AspectRegistry.Count; a++) {
				if (Contents[a] < 2) continue;
				for (int b = a + 1; b < AspectRegistry.Count; b++) {
					if (Contents[b] < 2) continue;
					var pair = AspectTree.RecipeFor(a, b);
					if (pair != null && AspectRegistry.TryGet(pair.Product, out var result) && CanFuse(result.Id))
						return (a, b, pair);
				}
			}
			return null;
		}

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

		internal static string Describe(AspectList list) =>
			string.Join(" ", list.Entries.OrderBy(e => e.Key).Select(e => $"{AspectRegistry.Get(e.Key).DisplayName.Value} {e.Value}"));

		public string ContentsText(Player player = null)
		{
			if (!Water)
				return AlchemyText.Get("Crucible.NeedWater").Value;
			if (Contents.Count == 0)
				return AlchemyText.Get("Crucible.WaterOnly").Value;
			string text = AlchemyText.Get("Crucible.Contents").Format(Describe(Contents));
			if (CrucibleNet.ShortcutBottle(this, player) is Formula recipe) {
				string made = recipe.Label(this);
				text += "\n" + (Brass ? F1Text.Get("Crucible.CanBrewBrass", "Bottle makes: {0} ({1} mana)").Format(made, CrucibleNet.BrassMana)
					: F1Text.Get("Crucible.CanBrew", "Bottle makes: {0}").Format(made));
			}
			else if (this is ClayCrucibleTE clay && clay.Shortage() is string hint)
				text += "\n" + hint;
			if (Brass && Contents[AspectRegistry.Order] >= CrucibleNet.TransmuteOrder)
				text += "\n" + F1Text.Get("Crucible.CanTransmute", "Hold {0} ores or bars to transmute").Format(CrucibleNet.TransmuteCount);
			return text;
		}

		internal string IngredientHint(Item held)
		{
			if (!Water || held.IsAir || held.type is ItemID.Bottle or ItemID.WaterBucket ||
				(Brass && held.stack >= CrucibleNet.TransmuteCount && Contents[AspectRegistry.Order] >= CrucibleNet.TransmuteOrder && TransmuteTable.TryGet(held.type, out _)) ||
				(this is PhilosopherCauldronTE && held.stack >= Cauldron.CauldronLadder.In && Cauldron.CauldronLadder.TryNext(held.type, out _)))
				return null;
			AspectList add = AspectSystem.GetItemAspects(held.type);
			return CheckIngredient(add) switch {
				IngredientResult.Added => AlchemyText.Get("Crucible.PerItem").Format(Describe(add)),
				IngredientResult.NoAspects when held.material => AlchemyText.Get("Crucible.NoAspects").Value,
				IngredientResult.Full => AlchemyText.Get("Crucible.Full").Format(Capacity),
				IngredientResult.TooManyKinds => AlchemyText.Get("Crucible.WillSpoil").Format(Describe(add)),
				_ => null
			};
		}

		internal bool TryFill()
		{
			if (Water)
				return false;
			Water = true;
			return true;
		}

		public bool WouldSpoil(AspectList add) =>
			Contents.Count + add.Entries.Count(e => Contents[e.Key] == 0) > MaxAspects;

		// Capacity is checked before spoilage. A full pot returns the item without boiling over.
		internal IngredientResult CheckIngredient(AspectList add)
		{
			if (add == null || add.Count == 0)
				return IngredientResult.NoAspects;
			if (!Water)
				return IngredientResult.NeedWater;
			if (Total + add.Entries.Sum(e => e.Value) > Capacity)
				return IngredientResult.Full;
			return WouldSpoil(add) ? IngredientResult.TooManyKinds : IngredientResult.Added;
		}

		internal IngredientResult AddIngredient(AspectList add)
		{
			IngredientResult result = CheckIngredient(add);
			if (result == IngredientResult.Added) {
				foreach (var e in add.Entries)
					Contents.Add(e.Key, e.Value);
			}
			return result;
		}

		internal int Revision { get; private set; }

		public void Sync()
		{
			Revision++;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.TileEntitySharing, -1, -1, null, ID, Position.X, Position.Y);
		}

		public override void OnKill()
		{
			if (Main.netMode != NetmodeID.MultiplayerClient && Water && Total > 0)
				new StillOrder(StillOp.StashAll).Move(this, AspectJarTE.Nearby(this));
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
			writer.Write(Revision);
			writer.Write(Water);
			Contents.Write(writer);
		}

		public override void NetReceive(BinaryReader reader)
		{
			Revision = reader.ReadInt32();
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

		// Only suggest a recipe when the ingredients identify one. Life alone has several uses.
		internal string Shortage()
		{
			if (!Water || Contents.Count == 0)
				return null;
			CrucibleRecipe? possible = null;
			foreach (var recipe in CrucibleRecipes.All) {
				if (!recipe.Fits(MaxAspects))
					continue;
				int matched = (Contents[recipe.AspectA] > 0 ? 1 : 0) + (recipe.NeedB > 0 && Contents[recipe.AspectB] > 0 ? 1 : 0);
				if (matched != Contents.Count)
					continue;
				if (possible.HasValue)
					return null;
				possible = recipe;
			}
			if (possible is not CrucibleRecipe r)
				return AlchemyText.Get("Crucible.NoMix").Value;
			int a = Math.Max(0, r.NeedA - Contents[r.AspectA]);
			int b = Math.Max(0, r.NeedB - Contents[r.AspectB]);
			if (Total + a + b > Capacity)
				return AlchemyText.Get("Crucible.NoRoom").Value;
			if (a + b == 0)
				return null;
			string missing = Describe(new AspectList().Add(r.AspectA, a).Add(r.AspectB, b));
			return AlchemyText.Get("Crucible.Missing").Format(Lang.GetItemNameValue(r.Result()), missing);
		}


	}

	/// <summary>Right-click opens the shared bench. Shift offers the held item directly.</summary>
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
			if (te == null) return true;
			var player = Main.LocalPlayer;
			if (Main.keyState.PressingShift() && !CrucibleNet.ShortcutItem(player).IsAir)
				CrucibleNet.ClientInteract(te, player);
			else
				BrewingUI.Open(te);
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
			if (te != null) {
				player.cursorItemIconText = te.ContentsText(player);
				if (Main.keyState.PressingShift() && te.IngredientHint(CrucibleNet.ShortcutItem(player)) is string hint)
					player.cursorItemIconText += "\n" + hint;
			}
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
