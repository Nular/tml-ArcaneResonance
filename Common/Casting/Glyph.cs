using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Research;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Common.Casting
{
	/// <summary>
	/// Glyph ids (chosen-design 9, 11.1). M1 had 0-7; M2-A2 adds 8-24 (25 glyphs in all) and reserves 25 for A3's circle form.
	/// Values are packed into projectile ai (6 bits each since M3-g1, m3-glyph-combo 7.2: ids 28-52 are reserved for the
	/// combination system's new forms, effects and control glyphs, none of them added yet) and saved in books as packed
	/// chains: never renumber.
	/// </summary>
	public enum GlyphId : byte
	{
		// Forms (M1)
		Bolt = 0,
		Touch = 1,
		Self = 2,
		Strike = 3,
		// Effects (M1)
		Ignite = 4,
		Freeze = 5,
		Dig = 6,
		Push = 7,
		// Form (M2)
		Foot = 8,
		// Effects (M2)
		Heal = 9,
		Disrupt = 10,
		Soak = 11,
		Drain = 12,
		Pull = 13,
		Light = 14,
		Corrode = 15,
		Root = 16,
		Gust = 17,
		Shatter = 18,
		Purify = 19,
		// Enhancements (M2)
		Area = 20,
		Split = 21,
		Seek = 22,
		Delay = 23,
		Chain = 24,
		// Forms "阵" (plan.md 4.2 A3). Data lives here; casting goes through <see cref="SpellCasterHooks.CastCircle"/>, set by A3.
		/// <summary>陷阱阵: ground circle, bursts once when an enemy steps in.</summary>
		CircleTrap = 25,
		/// <summary>增幅环: upright ring, buffs magic projectiles flying through.</summary>
		CircleAmp = 26,
		/// <summary>增益区: ground zone, buffs allies and pulses the chain's effects on enemies.</summary>
		CircleZone = 27,
		// 28-52 reserved for m3-glyph-combo's new forms/effects (M3-systems 5.2) and control glyphs (double/triple cast,
		// pause, trigger, timer): not implemented yet (M3-g1 is step 1, "读序与存档", and adds no glyph).
		None = 63,
	}

	public enum GlyphKind : byte
	{
		Form,
		Effect,
		/// <summary>增强: changes how the form and effects behave (range, split, homing, delay, chain).</summary>
		Enhance,
	}

	/// <summary>Static data of one glyph.</summary>
	public sealed class GlyphDef
	{
		public GlyphId Id { get; }
		public GlyphKind Kind { get; }
		public string ResearchId { get; }
		/// <summary>Aspect of the glyph: decides the colour without a book core, and the core match (-10% mana, body-zone bonus).</summary>
		public int Aspect { get; }
		/// <summary>Mana at stage 1. Forms carry the base cost, effects and enhancements add to it.</summary>
		public int Mana { get; }

		private readonly string english;

		/// <summary>Rune frame: 0-7 in <see cref="Fx.FxTextures.Runes"/>, 8 and up in the glyph rune sheet (see Content/Glyphs/GlyphRunes).</summary>
		public int Rune => (int)Id;

		/// <summary>Shared with the research condition text: Research.Names.A_Glyph_Bolt, Research.Names.A_M2g_Foot etc.</summary>
		public LocalizedText DisplayName =>
			ModContent.GetInstance<ArcaneResonance>().GetLocalization($"Research.Names.{ResearchId.Replace('.', '_')}", () => english);

		internal GlyphDef(GlyphId id, GlyphKind kind, string research, int aspect, int mana, string englishName = null)
		{
			Id = id;
			Kind = kind;
			ResearchId = research;
			Aspect = aspect;
			Mana = mana;
			english = englishName ?? id.ToString();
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
			// ---- M2-A2 ----
			new(GlyphId.Foot, GlyphKind.Form, GlyphResearchIds.Foot, AspectRegistry.Earth, 7, "Underfoot"),
			new(GlyphId.Heal, GlyphKind.Effect, GlyphResearchIds.Heal, AspectRegistry.Life, 3, "Mend"),
			new(GlyphId.Disrupt, GlyphKind.Effect, GlyphResearchIds.Disrupt, AspectRegistry.Chaos, 2, "Disrupt"),
			new(GlyphId.Soak, GlyphKind.Effect, GlyphResearchIds.Soak, AspectRegistry.Water, 1, "Soak"),
			new(GlyphId.Drain, GlyphKind.Effect, GlyphResearchIds.Drain, AspectRegistry.Void, 2, "Drain"),
			new(GlyphId.Pull, GlyphKind.Effect, GlyphResearchIds.Pull, AspectRegistry.Earth, 2, "Pull"),
			new(GlyphId.Light, GlyphKind.Effect, GlyphResearchIds.Light, AspectRegistry.Fire, 2, "Radiance"),
			new(GlyphId.Corrode, GlyphKind.Effect, GlyphResearchIds.Corrode, AspectRegistry.Chaos, 2, "Corrode"),
			new(GlyphId.Root, GlyphKind.Effect, GlyphResearchIds.Root, AspectRegistry.Life, 2, "Root"),
			new(GlyphId.Gust, GlyphKind.Effect, GlyphResearchIds.Gust, AspectRegistry.Air, 1, "Updraft"),
			new(GlyphId.Shatter, GlyphKind.Effect, GlyphResearchIds.Shatter, AspectRegistry.Earth, 2, "Shatter"),
			new(GlyphId.Purify, GlyphKind.Effect, GlyphResearchIds.Purify, AspectRegistry.Order, 2, "Purify"),
			new(GlyphId.Area, GlyphKind.Enhance, GlyphResearchIds.Area, AspectRegistry.Order, 3, "Widen"),
			new(GlyphId.Split, GlyphKind.Enhance, GlyphResearchIds.Split, AspectRegistry.Chaos, 5, "Split"),
			new(GlyphId.Seek, GlyphKind.Enhance, GlyphResearchIds.Seek, AspectRegistry.Air, 3, "Seek"),
			new(GlyphId.Delay, GlyphKind.Enhance, GlyphResearchIds.Delay, AspectRegistry.Void, 2, "Delay"),
			new(GlyphId.Chain, GlyphKind.Enhance, GlyphResearchIds.Chain, AspectRegistry.Air, 5, "Chain"),
			// ---- M2-A3 circles (behaviour in Content/Glyphs/Circle*) ----
			new(GlyphId.CircleTrap, GlyphKind.Form, GlyphResearchIds.CircleTrap, AspectRegistry.Chaos, 8, "Trap Circle"),
			new(GlyphId.CircleAmp, GlyphKind.Form, GlyphResearchIds.CircleAmp, AspectRegistry.Order, 10, "Amplifying Ring"),
			new(GlyphId.CircleZone, GlyphKind.Form, GlyphResearchIds.CircleZone, AspectRegistry.Life, 10, "Blessing Zone"),
		};

		/// <summary>Glyphs implemented by A1/A2: ids 0..24 (25 glyphs, counted by the body zone). The circles 25-27 come after.</summary>
		public const int Count = 25;

		/// <summary>Every defined glyph, circles included, in id order.</summary>
		public static IReadOnlyList<GlyphDef> All => defs;

		/// <summary>Null for <see cref="GlyphId.None"/> or an unknown value.</summary>
		public static GlyphDef Get(GlyphId id) => (int)id < defs.Length ? defs[(int)id] : null;

		public static bool IsKind(GlyphId id, GlyphKind kind) => Get(id)?.Kind == kind;

		/// <summary>Granted the first time a player holds a glyph book (design A.3: start with Bolt, Ignite, Push).</summary>
		public static readonly GlyphId[] Starter = { GlyphId.Bolt, GlyphId.Ignite, GlyphId.Push };
	}
}
