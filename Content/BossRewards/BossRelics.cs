using System;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent.Drawing;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace ArcaneResonance.Content.BossRewards
{
	public abstract class BossRelic : ModItem
	{
		protected abstract int Style { get; }
		public override string LocalizationCategory => "BossRewards.Items";
		public override void SetStaticDefaults() => Item.ResearchUnlockCount = 1;

		public override void SetDefaults()
		{
			Item.DefaultToPlaceableTile(ModContent.TileType<BossRelicTile>(), Style);
			Item.width = 32;
			Item.height = 40;
			Item.master = true;
			Item.rare = ItemRarityID.Master;
			Item.value = Item.sellPrice(gold: 5);
		}
	}

	public sealed class TwinbloomRelic : BossRelic { protected override int Style => 0; }
	public sealed class StarwellRelic : BossRelic { protected override int Style => 1; }
	public sealed class CuratorRelic : BossRelic { protected override int Style => 2; }
	public sealed class OffKeyRelic : BossRelic { protected override int Style => 3; }

	/// <summary>Four horizontal styles. The item style also selects the drop when mined.</summary>
	public sealed class BossRelicTile : ModTile
	{
		private Asset<Texture2D> crowns;

		public override string LocalizationCategory => "BossRewards.Tiles";

		public override void Load()
		{
			if (!Main.dedServ)
				crowns = ModContent.Request<Texture2D>(Texture + "_Crowns");
		}

		public override void SetStaticDefaults()
		{
			Main.tileFrameImportant[Type] = true;
			TileID.Sets.DisableSmartCursor[Type] = true;
			TileObjectData.newTile.CopyFrom(TileObjectData.Style3x4);
			TileObjectData.newTile.LavaDeath = false;
			TileObjectData.newTile.DrawYOffset = 2;
			TileObjectData.addTile(Type);
			DustType = DustID.GoldCoin;

			Color gold = new(238, 186, 72);
			AddMapEntry(gold, ModContent.GetInstance<TwinbloomRelic>().DisplayName);
			AddMapEntry(gold, ModContent.GetInstance<StarwellRelic>().DisplayName);
			AddMapEntry(gold, ModContent.GetInstance<CuratorRelic>().DisplayName);
			AddMapEntry(gold, ModContent.GetInstance<OffKeyRelic>().DisplayName);
		}

		public override ushort GetMapOption(int i, int j) => (ushort)TileObjectData.GetTileStyle(Main.tile[i, j]);

		public override void DrawEffects(int i, int j, SpriteBatch spriteBatch, ref TileDrawInfo drawData)
		{
			if (TileObjectData.IsTopLeft(i, j) && TileDrawing.IsVisible(Main.tile[i, j]))
				Main.instance.TilesRenderer.AddSpecialPoint(i, j, TileDrawing.TileCounterType.CustomNonSolid);
		}

		public override void SpecialDraw(int i, int j, SpriteBatch spriteBatch)
		{
			int style = GetMapOption(i, j);
			Rectangle frame = crowns.Value.Frame(4, 1, style);
			float bob = MathF.Sin(Main.GlobalTimeWrappedHourly * 2.4f + i);
			Vector2 pos = new Vector2(i * 16 + 24, j * 16 + 24 + MathF.Round(2 * bob)) - Main.screenPosition;
			Color light = Color.Lerp(Lighting.GetColor(i + 1, j + 1), Color.White, 0.26f);
			if (FxTextures.Glow != null)
				spriteBatch.Draw(FxTextures.Glow, pos, null, FxColor.Glow(Color.Goldenrod, 0.20f + 0.06f * bob),
					0f, FxTextures.Glow.Size() * 0.5f, 1.15f, SpriteEffects.None, 0f);
			spriteBatch.Draw(crowns.Value, pos, frame, light, 0f, frame.Size() * 0.5f, 1f, SpriteEffects.None, 0f);
		}
	}
}
