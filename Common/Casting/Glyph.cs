using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Research;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Common.Casting
{
	/// <summary>The 8 glyphs of M1 (chosen-design 9, 11.1). Values are stored in books and packed into projectile ai: never renumber.</summary>
	public enum GlyphId : byte
	{
		// Forms
		Bolt = 0,
		Touch = 1,
		Self = 2,
		Strike = 3,
		// Effects
		Ignite = 4,
		Freeze = 5,
		Dig = 6,
		Push = 7,
		None = 15,
	}

	public enum GlyphKind : byte
	{
		Form,
		Effect,
	}

	/// <summary>Static data of one glyph.</summary>
	public sealed class GlyphDef
	{
		public GlyphId Id { get; }
		public GlyphKind Kind { get; }
		public string ResearchId { get; }
		/// <summary>Aspect of the glyph: decides the colour without a book core, and the core match (-10% mana, body-zone bonus).</summary>
		public int Aspect { get; }
		/// <summary>Mana at stage 1. Forms carry the base cost, effects add to it.</summary>
		public int Mana { get; }

		/// <summary>Rune frame in <see cref="Fx.FxTextures.Runes"/>; one rune per glyph.</summary>
		public int Rune => (int)Id;

		/// <summary>Shared with the research condition text: Research.Names.A_Glyph_Bolt etc.</summary>
		public LocalizedText DisplayName =>
			ModContent.GetInstance<ArcaneResonance>().GetLocalization($"Research.Names.{ResearchId.Replace('.', '_')}", () => Id.ToString());

		internal GlyphDef(GlyphId id, GlyphKind kind, string research, int aspect, int mana)
		{
			Id = id;
			Kind = kind;
			ResearchId = research;
			Aspect = aspect;
			Mana = mana;
		}
	}

	public static class GlyphTable
	{
		private static readonly GlyphDef[] defs = {
			new(GlyphId.Bolt, GlyphKind.Form, ResearchIds.GlyphBolt, AspectRegistry.Order, 5),
			new(GlyphId.Touch, GlyphKind.Form, ResearchIds.GlyphTouch, AspectRegistry.Life, 4),
			new(GlyphId.Self, GlyphKind.Form, ResearchIds.GlyphSelf, AspectRegistry.Void, 10),
			new(GlyphId.Strike, GlyphKind.Form, ResearchIds.GlyphStrike, AspectRegistry.Chaos, 8),
			new(GlyphId.Ignite, GlyphKind.Effect, ResearchIds.GlyphIgnite, AspectRegistry.Fire, 1),
			new(GlyphId.Freeze, GlyphKind.Effect, ResearchIds.GlyphFreeze, AspectRegistry.Water, 2),
			new(GlyphId.Dig, GlyphKind.Effect, ResearchIds.GlyphDig, AspectRegistry.Earth, 1),
			new(GlyphId.Push, GlyphKind.Effect, ResearchIds.GlyphPush, AspectRegistry.Air, 1),
		};

		public const int Count = 8;

		/// <summary>Null for <see cref="GlyphId.None"/> or an unknown value.</summary>
		public static GlyphDef Get(GlyphId id) => (int)id < defs.Length ? defs[(int)id] : null;

		/// <summary>Granted the first time a player holds a glyph book (design A.3: start with Bolt, Ignite, Push).</summary>
		public static readonly GlyphId[] Starter = { GlyphId.Bolt, GlyphId.Ignite, GlyphId.Push };
	}
}
