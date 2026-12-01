using System;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>
	/// Draws the rune of any glyph. M1 glyphs (0-7) use the generated <see cref="FxTextures.Runes"/>; glyphs 8 and up use
	/// GlyphRunes.png, 16x16 per frame in one row (frame = id - 8; 18 frames: 17 A2 glyphs and A3's circle), white strokes.
	/// </summary>
	public sealed class GlyphRunes : ModSystem
	{
		public const int SheetFrames = 18;
		private static Asset<Texture2D> sheet;

		public override void Unload() => sheet = null;

		public static void Draw(SpriteBatch sb, GlyphId id, Vector2 screenPos, Color color, float rotation, float scale)
		{
			int r = (int)id;
			var origin = new Vector2(FxTextures.RuneSize / 2f);
			if (r < FxTextures.RuneCount) {
				sb.Draw(FxTextures.Runes, screenPos, FxTextures.RuneFrame(r), color, rotation, origin, scale, SpriteEffects.None, 0f);
				return;
			}
			sheet ??= ModContent.Request<Texture2D>("ArcaneResonance/Content/Glyphs/GlyphRunes");
			if (!sheet.IsLoaded)
				return;
			// shortcut: the sheet has 18 frames, so the three circles (25-27) all use the last one (A2's reserved circle rune);
			// widen it to 20 frames (320x16) when the art comes and raise SheetFrames.
			int at = Math.Min(r - FxTextures.RuneCount, SheetFrames - 1);
			var frame = new Rectangle(at * FxTextures.RuneSize, 0, FxTextures.RuneSize, FxTextures.RuneSize);
			sb.Draw(sheet.Value, screenPos, frame, color, rotation, origin, scale, SpriteEffects.None, 0f);
		}
	}
}
