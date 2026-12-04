using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.World.Grove
{
	/// <summary>
	/// 林地 blocks (M3 round 3 T2-B, round3-plan 2.4). Each one belongs to exactly one natural vanilla block (<see cref="Original"/>), like the
	/// discord blocks: the altar converts the vanilla block into it, mining it drops the original block, and a purification circle swaps it
	/// straight back, so nothing extra has to be saved per tile (see <see cref="GroveWorld"/>).
	///   林地草  &lt;- grass (and corruption / crimson grass; hallowed grass only when the server turns PurifyHallow on)
	///   林地石  &lt;- stone (and ebonstone / crimstone; pearlstone like hallowed grass)
	///   林地叶块 &lt;- dirt
	/// The sheets are the standard 1.4 terrain layout (16x15 frames, 16 px + 2 px gap). Grass and stone have a dirt body, so they merge with dirt;
	/// the leaf block is all green and stands alone.
	/// Interaction: none (plain solid blocks), so there is no hover line to remember; the altar is the interactive part.
	/// </summary>
	public abstract class GroveTileBase : ModTile
	{
		public override string LocalizationCategory => "M3B.Tiles";

		/// <summary>The vanilla block this one replaces and turns back into.</summary>
		public abstract int Original { get; }

		/// <summary>The item mining drops (the original block's item).</summary>
		protected abstract int OriginalItem { get; }

		protected abstract Color MapColor { get; }

		protected virtual int DustKind => DustID.Grass;

		/// <summary>True for the sheets drawn with a dirt body (grass, stone): they blend into dirt.</summary>
		protected virtual bool MergesDirt => true;

		public override void SetStaticDefaults()
		{
			Main.tileSolid[Type] = true;
			Main.tileBlockLight[Type] = true;
			Main.tileMergeDirt[Type] = MergesDirt;
			TileID.Sets.CanBeDugByShovel[Type] = Original != TileID.Stone;
			RegisterItemDrop(OriginalItem);
			AddMapEntry(MapColor, CreateMapEntryName());
			DustType = DustKind;
		}

		public override void NumDust(int i, int j, bool fail, ref int num) => num = fail ? 1 : 3;
	}

	/// <summary>林地草 &lt;-&gt; grass.</summary>
	public sealed class GroveGrassTile : GroveTileBase
	{
		public override int Original => TileID.Grass;
		protected override int OriginalItem => ItemID.DirtBlock;
		protected override Color MapColor => new(84, 176, 118);
	}

	/// <summary>林地石 &lt;-&gt; stone.</summary>
	public sealed class GroveStoneTile : GroveTileBase
	{
		public override int Original => TileID.Stone;
		protected override int OriginalItem => ItemID.StoneBlock;
		protected override Color MapColor => new(124, 122, 150);
		protected override int DustKind => DustID.Stone;

		public override void SetStaticDefaults()
		{
			base.SetStaticDefaults();
			HitSound = SoundID.Tink;
		}
	}

	/// <summary>林地叶块 &lt;-&gt; dirt.</summary>
	public sealed class GroveLeafTile : GroveTileBase
	{
		public override int Original => TileID.Dirt;
		protected override int OriginalItem => ItemID.DirtBlock;
		protected override Color MapColor => new(56, 146, 92);
		protected override bool MergesDirt => false;
	}

	/// <summary>
	/// 林地墙: a natural wall (not a house wall), standard 13x5 wall sheet. It replaces the natural dirt, cave and grass walls;
	/// it has no item, like the natural walls it replaces.
	/// </summary>
	public sealed class GroveWall : ModWall
	{
		public override string LocalizationCategory => "M3B.Walls";

		public override void SetStaticDefaults()
		{
			Main.wallHouse[Type] = false;
			DustType = DustID.Grass;
			AddMapEntry(new Color(34, 96, 66), CreateMapEntryName());
		}
	}
}
