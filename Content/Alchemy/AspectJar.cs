using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ArcaneResonance.Common;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Net;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Common.Save;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.ObjectData;

namespace ArcaneResonance.Content.Alchemy
{
	/// <summary>One colour per vessel. Carry the contents with the furniture when moving a workshop.</summary>
	internal readonly record struct JarFill(int Aspect, int Amount)
	{
		internal const int Capacity = 100;
		internal int Room(int aspect) => Amount == 0 || aspect == Aspect ? Capacity - Amount : 0;
		internal Color Ink => Amount == 0 ? new Color(161, 197, 200) : AspectRegistry.Get(Aspect).Color;
		internal string Label => Amount == 0 ? StillText.Get("EmptyJar") :
			$"{AspectRegistry.Get(Aspect).DisplayName.Value}  {Amount}/{Capacity}";

		internal void Save(TagCompound tag)
		{
			if (Amount == 0) return;
			// A mod can register more aspects next time. Save the stable name.
			tag["contents"] = new TagCompound {
				["aspect"] = AspectRegistry.Get(Aspect).Name,
				["amount"] = Amount,
			};
		}

		internal static JarFill Load(TagCompound tag)
		{
			if (!tag.ContainsKey("contents")) return default;
			var data = tag.GetCompound("contents");
			return AspectRegistry.TryGet(data.GetString("aspect"), out var a)
				? Of(a.Id, data.GetInt("amount")) : default;
		}

		private static JarFill Of(int id, int n) => (uint)id < AspectRegistry.Count && n > 0 && n <= Capacity ? new(id, n) : default;
		internal void Write(BinaryWriter writer)
		{
			writer.Write((byte)Aspect);
			writer.Write((byte)Amount);
		}
		internal static JarFill Read(BinaryReader reader) => Of(reader.ReadByte(), reader.ReadByte());
	}

	public sealed class AspectJarTE : ModTileEntity
	{
		internal const int Range = 12;
		internal JarFill Fill;
		internal Vector2 Center => Position.ToWorldCoordinates(16, 16);

		public override bool IsTileValidForEntity(int x, int y)
		{
			Tile t = Main.tile[x, y];
			return t.HasTile && t.TileType == ModContent.TileType<AspectJarTile>() && t.TileFrameX == 0 && t.TileFrameY == 0;
		}

		internal static AspectJarTE At(Point16 at) => TileEntity.ByPosition.TryGetValue(at, out TileEntity te) ? te as AspectJarTE : null;
		internal static bool Linked(Vector2 a, Vector2 b) => Vector2.DistanceSquared(a, b) <= Range * Range * 256f;

		// Looking up live entities also sees a jar placed or replaced since the last network update.
		internal static List<AspectJarTE> Nearby(CrucibleTE pot) => TileEntity.ByID.Values.OfType<AspectJarTE>()
			.Where(j => Linked(pot.Center, j.Center))
			.OrderBy(j => Vector2.DistanceSquared(pot.Center, j.Center)).ThenBy(j => j.ID).ToList();

		internal void Sync()
		{
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.TileEntitySharing, -1, -1, null, ID, Position.X, Position.Y);
		}

		public override void SaveData(TagCompound tag) => Fill.Save(tag);
		public override void LoadData(TagCompound tag) => Fill = JarFill.Load(tag);
		public override void NetSend(BinaryWriter writer) => Fill.Write(writer);
		public override void NetReceive(BinaryReader reader) => Fill = JarFill.Read(reader);

		public override void OnKill()
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			Item item = new Item(ModContent.ItemType<AspectJarItem>());
			((AspectJarItem)item.ModItem).Fill = Fill;
			Item.NewItem(new EntitySource_TileBreak(Position.X, Position.Y), Center, item);
		}
	}

	public sealed class AspectJarTile : ModTile
	{
		public override string LocalizationCategory => "Still.Tiles";

		public override void SetStaticDefaults()
		{
			Main.tileFrameImportant[Type] = true;
			Main.tileNoAttach[Type] = true;
			Main.tileLighted[Type] = true;
			Main.tileLavaDeath[Type] = false;
			TileObjectData.newTile.CopyFrom(TileObjectData.Style2x2);
			TileObjectData.newTile.Origin = new Point16(0, 1);
			TileObjectData.newTile.CoordinateHeights = new[] { 16, 16 };
			TileObjectData.newTile.HookPostPlaceMyPlayer = ModContent.GetInstance<AspectJarTE>().Generic_HookPostPlaceMyPlayer;
			TileObjectData.addTile(Type);
			AddMapEntry(new Color(106, 192, 181), CreateMapEntryName());
			DustType = DustID.Glass;
		}

		public override void PlaceInWorld(int i, int j, Item item)
		{
			if (item.ModItem is AspectJarItem { Fill.Amount: > 0 } jar)
				CrucibleNet.PlaceJar(TileObjectData.TopLeft(i, j), jar.Fill);
		}

		// The tile entity supplies the filled item, including when its support is broken.
		public override IEnumerable<Item> GetItemDrops(int i, int j) { yield break; }

		public override void KillMultiTile(int i, int j, int frameX, int frameY) =>
			ModContent.GetInstance<AspectJarTE>().Kill(i, j);

		public override bool RightClick(int i, int j)
		{
			var jar = AspectJarTE.At(TileObjectData.TopLeft(i, j));
			if (jar == null) return true;
			var pot = TileEntity.ByID.Values.OfType<CrucibleTE>().Where(te => AspectJarTE.Linked(jar.Center, te.Center))
				.MinBy(te => Vector2.DistanceSquared(jar.Center, te.Center));
			if (pot != null)
				BrewingUI.Open(pot, jar.ID);
			else
				Main.NewText(StillText.Get("NearPot", AspectJarTE.Range), jar.Fill.Ink);
			return true;
		}

		public override void MouseOver(int i, int j)
		{
			var p = Main.LocalPlayer;
			p.noThrow = 2;
			p.cursorItemIconEnabled = true;
			p.cursorItemIconID = ModContent.ItemType<AspectJarItem>();
			p.cursorItemIconText = AspectJarTE.At(TileObjectData.TopLeft(i, j))?.Fill.Label ?? "";
			HoverLine.Remember();
		}

		public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
		{
			if (Main.tile[i, j].TileFrameX != 0 || Main.tile[i, j].TileFrameY != 0)
				return;
			if (AspectJarTE.At(new Point16(i, j)) is { Fill: { Amount: > 0 } fill }) {
				Vector3 light = fill.Ink.ToVector3() * (0.12f + fill.Amount * 0.002f);
				r = light.X;
				g = light.Y;
				b = light.Z;
			}
		}

		public override void PostDraw(int i, int j, SpriteBatch sb)
		{
			Tile t = Main.tile[i, j];
			if (t.TileFrameX != 18 || t.TileFrameY != 18)
				return;
			if (AspectJarTE.At(new Point16(i - 1, j - 1)) is not { Fill: { Amount: > 0 } fill })
				return;
			Vector2 origin = new Vector2(i * 16, j * 16) - Main.screenPosition;
			if (!Main.drawToScreen)
				origin += new Vector2(Main.offScreenRange);
			AspectJarItem.Liquid(sb, origin, 1f, fill, Lighting.GetColor(i, j));
		}
	}

	public sealed class AspectJarItem : ModItem
	{
		internal JarFill Fill;
		public override string LocalizationCategory => "Still.Items";

		public override void SetDefaults()
		{
			Item.DefaultToPlaceableTile(ModContent.TileType<AspectJarTile>());
			Item.width = Item.height = 32;
			Item.maxStack = Item.CommonMaxStack;
			Item.value = Item.sellPrice(silver: 2);
		}

		public override void AddRecipes() => CreateRecipe(2)
			.AddIngredient(ItemID.Glass, 6).AddIngredient(ItemID.ClayBlock, 4)
			.AddTile(TileID.WorkBenches)
			.AddCondition(ResearchConditions.Unlocked(ResearchIds.CrucibleClay))
			.DisableDecraft()
			.Register();

		public override bool CanStack(Item source) => source.ModItem is AspectJarItem other && Fill == other.Fill;
		public override bool CanStackInWorld(Item source) => CanStack(source);
		public override void SaveData(TagCompound tag) => Fill.Save(tag);
		public override void LoadData(TagCompound tag) => Fill = JarFill.Load(tag);
		public override void NetSend(BinaryWriter writer) => Fill.Write(writer);
		public override void NetReceive(BinaryReader reader) => Fill = JarFill.Read(reader);

		public override void ModifyTooltips(List<TooltipLine> tooltips)
		{
			if (Fill.Amount > 0)
				tooltips.Add(new TooltipLine(Mod, "Liquid", Fill.Label) { OverrideColor = Color.Lerp(Fill.Ink, Color.White, 0.4f) });
		}

		internal static void Liquid(SpriteBatch sb, Vector2 center, float scale, JarFill fill, Color light)
		{
			if (fill.Amount == 0) return;
			var tex = ModContent.Request<Texture2D>("ArcaneResonance/Content/Alchemy/JarLiquid").Value;
			int rows = 2 * (int)Math.Ceiling(8f * fill.Amount / JarFill.Capacity);
			var crop = new Rectangle(0, 26 - rows, 32, rows);
			var color = fill.Ink.MultiplyRGBA(Color.Lerp(light, Color.White, 0.62f));
			sb.Draw(tex, center, crop, color, 0f, new Vector2(16, 16 - crop.Y), scale, SpriteEffects.None, 0f);
			crop.Height = 1;
			sb.Draw(tex, center, crop, Color.Lerp(color, Color.White, 0.57f), 0f, new Vector2(16, 16 - crop.Y), scale, SpriteEffects.None, 0f);
		}

		public override void PostDrawInInventory(SpriteBatch sb, Vector2 position, Rectangle frame, Color drawColor, Color itemColor, Vector2 origin, float scale) =>
			Liquid(sb, position + (frame.Size() * 0.5f - origin) * scale, scale, Fill, drawColor);

		public override void PostDrawInWorld(SpriteBatch sb, Color lightColor, Color alphaColor, float rotation, float scale, int whoAmI) =>
			Liquid(sb, Item.Center - Main.screenPosition, scale, Fill, lightColor);
	}
}
