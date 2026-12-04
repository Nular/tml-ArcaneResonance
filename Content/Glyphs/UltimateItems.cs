using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Players;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>
	/// The ultimate glyph as an item (M4 T2-B). The forging rite of T2-F (铸终, C8) makes one of these; right-clicking it in the inventory teaches the glyph
	/// (the glyph's research id, <see cref="GlyphDef.ResearchId"/>) and uses the item up, after which the glyph can be dragged into a seal slot like any
	/// researched seal. No note is needed: the gate is the rite, whose own gate is "that pillar has fallen" (m4-systems 3.2).
	/// The art is the glyph's own rune frame drawn over a glow (plan 4.1: "终极字形物品就是符文帧"), so the item has no texture of its own.
	/// </summary>
	public abstract class UltimateGlyphItem : ModItem
	{
		public abstract GlyphId Glyph { get; }

		/// <summary>Any existing 16-pixel texture: the real drawing is the rune, done in PreDraw.</summary>
		public override string Texture => "ArcaneResonance/Content/Glyphs/GlyphOrbitRune";

		public override LocalizedText DisplayName => M4BText.Get("Items." + Name + ".DisplayName", GlyphTable.Get(Glyph).DisplayName.Value);

		public override LocalizedText Tooltip => M4BText.Get("Items." + Name + ".Tooltip", "Right-click to learn this ultimate glyph. It goes into a seal slot; one ultimate per book.");

		public override void SetDefaults()
		{
			Item.width = 32;
			Item.height = 32;
			Item.maxStack = 1;
			Item.rare = ItemRarityID.Red;
			Item.value = Item.sellPrice(gold: 5);
		}

		public override bool CanRightClick() => true;

		public override void RightClick(Player player)
		{
			if (player.whoAmI != Main.myPlayer)
				return;
			GlyphDef def = GlyphTable.Get(Glyph);
			if (player.Arcane().Unlock(def.ResearchId))
				Main.NewText(M4BText.Get("Items.Learned", "You learn the ultimate glyph: {0}").Format(def.DisplayName.Value), new Color(255, 214, 120));
			else
				Main.NewText(M4BText.Get("Items.Known", "You already know {0}. The glyph dissolves into dust.").Format(def.DisplayName.Value), Color.LightGray);
		}

		public override bool PreDrawInInventory(SpriteBatch spriteBatch, Vector2 position, Rectangle frame, Color drawColor, Color itemColor, Vector2 origin, float scale) =>
			DrawRune(spriteBatch, position, 1.8f * scale);

		public override bool PreDrawInWorld(SpriteBatch spriteBatch, Color lightColor, Color alphaColor, ref float rotation, ref float scale, int whoAmI) =>
			DrawRune(spriteBatch, Item.Center - Main.screenPosition, 1.8f * scale);

		private bool DrawRune(SpriteBatch sb, Vector2 at, float scale)
		{
			Color tint = Common.Aspects.AspectRegistry.Get(GlyphTable.Get(Glyph).Aspect).Color;
			float pulse = 0.85f + 0.15f * (float)System.Math.Sin(Main.timeForVisualEffects / 20.0);
			sb.Draw(Common.Fx.FxTextures.Glow, at, null, Common.Fx.FxColor.Glow(tint, 0.55f * pulse), 0f, Common.Fx.FxTextures.Glow.Size() / 2f, scale * 0.6f, SpriteEffects.None, 0f);
			GlyphRunes.Draw(sb, Glyph, at, Color.White * pulse, 0f, scale);
			return false;
		}
	}

	public sealed class SunfallGlyphItem : UltimateGlyphItem { public override GlyphId Glyph => GlyphId.Sunfall; }

	public sealed class StarshatterGlyphItem : UltimateGlyphItem { public override GlyphId Glyph => GlyphId.Starshatter; }

	public sealed class NebulaFallGlyphItem : UltimateGlyphItem { public override GlyphId Glyph => GlyphId.NebulaFall; }

	public sealed class StarfallGlyphItem : UltimateGlyphItem { public override GlyphId Glyph => GlyphId.Starfall; }

	/// <summary>Finds the item of an ultimate glyph, for the forging rite (T2-F, by the T0 <see cref="GlyphId"/> table). -1 for a glyph that is not an ultimate.</summary>
	public static class UltimateItems
	{
		public static int ItemTypeOf(GlyphId glyph) => glyph switch {
			GlyphId.Sunfall => ModContent.ItemType<SunfallGlyphItem>(),
			GlyphId.Starshatter => ModContent.ItemType<StarshatterGlyphItem>(),
			GlyphId.NebulaFall => ModContent.ItemType<NebulaFallGlyphItem>(),
			GlyphId.Starfall => ModContent.ItemType<StarfallGlyphItem>(),
			_ => -1,
		};
	}
}
