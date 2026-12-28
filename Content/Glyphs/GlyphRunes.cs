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
	/// GlyphRunes.png, 16x16 per frame in one row (frame = id - 8; 20 frames: 17 A2 glyphs and A3's three circles), white strokes.
	/// </summary>
	public sealed class GlyphRunes : ModSystem
	{
		/// <summary>M3-g3: 20 original frames (ids 8-27) + 4 blank reserved (ids 28-31, not implemented) + 7 new control/trigger glyphs (ids 32-38) = 31. Frame = id - <see cref="FxTextures.RuneCount"/>, no gap tolerance, so the reserved ids must be real blank frames.</summary>
		public const int SheetFrames = 54; // ids 60-61 appended as frames 52-53 (tools/art/etch_runes.py). M4 T2-B: ids 49-59 appended as frames 41-51 (tools/art/m4b_runes.py). Before: 41. M3-g5 / T2-G: ids 28-31 now real frames (ray, orbit, summon, phase), ids 39-48 appended (6 effects, 4 seals); built by tools/art/m3g_merge_runes.py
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
			// A glyph past the sheet (a new id before its art) falls back to the last frame instead of wrapping.
			int at = Math.Min(r - FxTextures.RuneCount, SheetFrames - 1);
			var frame = new Rectangle(at * FxTextures.RuneSize, 0, FxTextures.RuneSize, FxTextures.RuneSize);
			sb.Draw(sheet.Value, screenPos, frame, color, rotation, origin, scale, SpriteEffects.None, 0f);
		}
	}
}
