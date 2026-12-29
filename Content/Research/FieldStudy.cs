using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Mana;
using ArcaneResonance.Content.Ritual.Arcana.SleepCloud;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Research
{
	// A sprout and the flower it grows into have the same scan key. Read the actual
	// target at completion, independently of the remaining points in its scan pool.
	internal readonly record struct FieldStudy(GlyphDef Glyph, bool Slumber = false)
	{
		private const string Prefix = "Mods.ArcaneResonance.FieldStudy.";
		internal bool Any => Glyph != null || Slumber;
		internal Color Color => AspectRegistry.Get(Glyph?.Aspect ?? (Slumber ? AspectRegistry.Life : AspectRegistry.Order)).Color;
		internal string Name => Slumber ? ResearchText.IdName(SleepCloudRite.ArcanumId) : Glyph?.DisplayName.Value;
		internal string Hint => Language.GetTextValue(Prefix + (Slumber ? "HoverRite" : "HoverGlyph"));
		internal static string Learned(string id) => Language.GetTextValue(Prefix + "Learned." + id);

		internal static string Source(GlyphId id, string note)
		{
			string key = Prefix + "Source." + id;
			if (!Language.Exists(key))
				return null;
			string where = Language.GetTextValue(key);
			return note == null ? Language.GetTextValue(Prefix + "Study", where) : Language.GetTextValue(Prefix + "Desk", where, note);
		}

		private static FieldStudy From(GlyphId id) => new(GlyphTable.Get(id));

		internal static FieldStudy Sky(string sky) => sky switch {
			"Day" => From(GlyphId.Gust),
			"Rain" => From(GlyphId.Soak),
			_ => default,
		};

		internal static FieldStudy Creature(int type, int banner) => type switch {
			NPCID.Firefly => From(GlyphId.Light),
			NPCID.DemonEye or NPCID.CaveBat => From(GlyphId.Seek),
			// Different-looking demon eyes (including the Halloween variants) use the same banner.
			_ when banner == Item.NPCtoBanner(NPCID.DemonEye) => From(GlyphId.Seek),
			_ => default,
		};

		internal static FieldStudy PlantOrBlock(Tile tile, ModTile mod) => tile.TileType switch {
			TileID.Sunflower or TileID.BloomingHerbs => From(GlyphId.Heal),
			TileID.Cloud or TileID.RainCloud => From(GlyphId.Gust),
			TileID.MushroomGrass => From(GlyphId.Light),
			_ when mod is HerbTileBase herb && HerbTileBase.Stage(tile) >= HerbTileBase.MatureStage =>
				new(GlyphTable.Get(GlyphId.Heal), herb.Species == HerbSpecies.Smokedew),
			_ when mod is ManaBloomTile && ManaBloomTile.Mature(tile) => From(GlyphId.Heal),
			_ => default,
		};

		internal FieldStudy NewTo(ArcanePlayer player) => new(
			Glyph != null && !player.IsUnlocked(Glyph.ResearchId) ? Glyph : null,
			Slumber && !player.IsUnlocked(SleepCloudRite.ArcanumId));

		internal FieldStudy Learn(ArcanePlayer player)
		{
			FieldStudy fresh = NewTo(player);
			if (fresh.Glyph != null)
				player.Unlock(fresh.Glyph.ResearchId);
			if (fresh.Slumber)
				player.Unlock(SleepCloudRite.ArcanumId);
			return fresh;
		}
	}
}
