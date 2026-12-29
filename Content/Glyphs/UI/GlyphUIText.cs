using System;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Content.Research;
using Terraria.Localization;

namespace ArcaneResonance.Content.Glyphs.UI
{
	/// <summary>Both languages live in Glyphs.Assembly. Read the live locale when a card is opened.</summary>
	public static class GlyphUIText
	{
		public static LocalizedText Get(string key) => Language.GetText("Mods.ArcaneResonance.Glyphs.Assembly." + key);

		public static string Format(string key, params object[] args) => Get(key).Format(args);

		internal static string ClosedPage(int slot)
		{
			int tier = GlyphLayout.UnlockTier(slot);
			return tier == 2 ? Format("SlotLocked", slot + 1) : Format("SlotBinding", slot + 1, tier);
		}

		internal static string PlacementKey(GlyphDef glyph, int heads, int seals) => glyph.Kind switch {
			GlyphKind.Form => "PlaceForm",
			GlyphKind.Seal => seals == 0 ? "NeedSealSlot" : "PlaceSeal",
			GlyphKind.Control => glyph.Id == GlyphId.Pause ? "PlacePause" : "PlaceControl",
			GlyphKind.Trigger => glyph.Id == GlyphId.Timer ? "PlaceTimer" : "PlaceTrigger",
			_ => heads > 0 && GlyphPage.IsHeadEligible(glyph.Id) ? "PlaceModifier" : "PlaceModifierBody",
		};

		internal static ResearchNote UnlockNote(GlyphDef glyph) =>
			Array.Find(ResearchData.Notes, n => Array.IndexOf(n.Unlocks, glyph.ResearchId) >= 0);

		internal static string Learn(GlyphDef glyph, ArcanePlayer player)
		{
			if (glyph.Ultimate)
				return Get("LearnUltimate").Value;
			ResearchNote note = UnlockNote(glyph);
			if (note == null)
				return Format("HoverLocked", glyph.DisplayName.Value);
			bool visible = note.IsDiscovered(player);
			if (FieldStudy.Source(glyph.Id, visible ? note.Name : null) is string source)
				return source;
			if (!visible)
				return ResearchText.Get("Notes.NeedFragment").Value;
			return Format(note.Tier > 1 ? "LearnDesk" : "LearnTable", note.Name);
		}

		internal static string Effect(GlyphId id) => id switch {
			GlyphId.Etch => Format("Effect.Etch", EtchRules.BurnTicks * EtchRules.BurnSteps / 60f, 100f * (1f - EtchRules.DirectShare)),
			GlyphId.Chain => Format("Effect.Chain", SpellBalance.ChainRange / 16f),
			_ => Get("Effect." + id).Value,
		};

		internal static string Cost(GlyphDef glyph)
		{
			string cost = glyph.Mana > 0 ? Format("Mana", glyph.Mana) : "";
			if (glyph.Delay != 0)
				cost += "  " + Format("Delay", glyph.Delay / 60f);
			if (glyph.Forbidden)
				cost += "  " + Format("Insight", SpellBalance.ForbiddenInsight(glyph.Id));
			if (glyph.Ultimate)
				cost = Format("Ultimate", SpellBalance.UltimateMinStage, SpellBalance.UltimateCooldownTicks / 60);
			return cost.Trim();
		}

		// This is advice for an otherwise legal page. Never prevent saving a work in progress.
		internal static string EtchWarning(SpellChain spell) =>
			!spell.Has(GlyphId.Etch) || EtchRules.Stores(spell) ? null :
			spell.Has(GlyphId.Detonate) ? "EtchSpent" : "EtchNeedsEffect";

		internal static string EtchWarning(in GlyphPage.Release release)
		{
			for (int i = 0; i < release.Sentences.Length; i++) {
				if (EtchWarning(release.Sentences[i]) is string warning)
					return warning;
				for (SubClause sub = release.Subs[i]; sub != null; sub = sub.Sub)
					if (EtchWarning(sub.Chain) is string subWarning)
						return subWarning;
			}
			return null;
		}
	}
}
