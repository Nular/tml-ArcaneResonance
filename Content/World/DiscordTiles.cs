using System;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.World
{
	/// <summary>
	/// 不谐地 (discord land) blocks, chosen-design 8.2 / plan.md 4.2 C1. Each one belongs to exactly one natural vanilla block
	/// (<see cref="Original"/>), so purification swaps it straight back and nothing extra is saved (plan-fixes 5.1).
	/// Mining one drops the original block. Lit body (darkens like stone), plus thin glowing veins from the _Glow sheet.
	/// shortcut: discord sand does not fall (no falling-block projectile); add one with the M3 spread work if hand tests ask.
	/// </summary>
	public abstract class DiscordTileBase : ModTile
	{
		public static readonly Color VeinColor = new(190, 90, 255);

		/// <summary>The vanilla tile this block replaces and turns back into.</summary>
		public abstract int Original { get; }

		/// <summary>The item mining drops (the original block's item).</summary>
		protected abstract int OriginalItem { get; }

		protected abstract Color MapColor { get; }

		private Asset<Texture2D> glow;

		public override void SetStaticDefaults()
		{
			Main.tileSolid[Type] = true;
			Main.tileBlockLight[Type] = true;
			Main.tileMergeDirt[Type] = Original != TileID.Dirt;
			Main.tileMerge[Type][Original] = true;
			Main.tileMerge[Original][Type] = true;
			Main.tileLighted[Type] = true;
			RegisterItemDrop(OriginalItem);
			AddMapEntry(MapColor, CreateMapEntryName());
			DustType = DustID.Shadowflame;
			if (!Main.dedServ)
				glow = ModContent.Request<Texture2D>(Texture + "_Glow");
		}

		public override void NumDust(int i, int j, bool fail, ref int num) => num = fail ? 1 : 3;

		public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
		{
			// A faint purple breath: enough to see a discord patch in a dark cave, far below a torch.
			r = 0.10f;
			g = 0.03f;
			b = 0.16f;
		}

		public override void PostDraw(int i, int j, SpriteBatch spriteBatch)
		{
			if (glow == null || !glow.IsLoaded)
				return;
			Tile t = Main.tile[i, j];
			// Veins pulse slowly; the phase runs along the block so a patch "breathes" in waves. Capped well under FxSafety.MaxGlow.
			float pulse = 0.25f + 0.2f * MathF.Sin(Main.GlobalTimeWrappedHourly * 2f + (i + j) * 0.35f);
			Vector2 zero = Main.drawToScreen ? Vector2.Zero : new Vector2(Main.offScreenRange);
			Vector2 pos = new Vector2(i * 16 - (int)Main.screenPosition.X, j * 16 - (int)Main.screenPosition.Y) + zero;
			spriteBatch.Draw(glow.Value, pos, new Rectangle(t.TileFrameX, t.TileFrameY, 16, 16), FxColor.Glow(VeinColor, pulse));
		}
	}

	/// <summary>不谐石 ↔ stone.</summary>
	public sealed class DiscordStoneTile : DiscordTileBase
	{
		public override int Original => TileID.Stone;
		protected override int OriginalItem => ItemID.StoneBlock;
		protected override Color MapColor => new(96, 74, 116);

		public override void SetStaticDefaults()
		{
			base.SetStaticDefaults();
			HitSound = SoundID.Tink;
		}
	}

	/// <summary>不谐土 ↔ dirt.</summary>
	public sealed class DiscordDirtTile : DiscordTileBase
	{
		public override int Original => TileID.Dirt;
		protected override int OriginalItem => ItemID.DirtBlock;
		protected override Color MapColor => new(100, 66, 92);
	}

	/// <summary>不谐沙 ↔ sand.</summary>
	public sealed class DiscordSandTile : DiscordTileBase
	{
		public override int Original => TileID.Sand;
		protected override int OriginalItem => ItemID.SandBlock;
		protected override Color MapColor => new(160, 128, 160);
	}

	/// <summary>不谐雪 ↔ snow.</summary>
	public sealed class DiscordSnowTile : DiscordTileBase
	{
		public override int Original => TileID.SnowBlock;
		protected override int OriginalItem => ItemID.SnowBlock;
		protected override Color MapColor => new(190, 170, 220);
	}
}
