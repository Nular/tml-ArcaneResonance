using System.Collections.Generic;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Glyphs;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		/// <summary>
		/// M4 group B, glyphs (M4 plan 2.2 0-12, 2.4 T2-B). Text in Localization/*_Mods.ArcaneResonance.Codex.M4B.hjson (TextPrefix "M4B").
		/// Four pages and the page whose <c>See</c> leads to each (plan 4.2, three-state codex):
		///   glyph.forbidden    the six forbidden glyphs and insight's price;                 led by glyph.effects3 (here) and research.forbidden (T2-A, to integrate);
		///   glyph.ultimate     the four ultimates, their cooldown and the one-per-book rule;  led by glyph.seal (here) and arcana.pillar (T1, to integrate);
		///   glyph.poolswallow  the pool swallow seal and the 35% cap;                         led by glyph.seal (here) and alchemy.mana_pool (here);
		///   glyph.seal2        the second seal slot (binding tier 7, gold);                   led by glyph.seal (here).
		/// The leads on older pages are added here with <see cref="CodexEntry.See"/> (this runs after Craft() in Register); the integrator may move them.
		/// </summary>
		private static void M4B()
		{
			E("glyph.forbidden", "glyph").TextPrefix("M4B")
				.Locked(Any(R(M4Ids.NoteVeil), R(M4Ids.GlyphRewind), R(M4Ids.GlyphVoidStep), R(M4Ids.GlyphBlindcrowd), R(M4Ids.GlyphSoulEat), R(M4Ids.GlyphEclipse), R(M4Ids.GlyphNameSeal)))
				.See("glyph.seal", "glyph.effects3", "glyph.forms3", "glyph.limits");

			E("glyph.ultimate", "glyph").TextPrefix("M4B")
				.Locked(Any(Owned<Ritual.Arcana.SkySeal.SkySealSigil>(), CodexCond.World(() => NPC.downedTowerSolar || NPC.downedTowerVortex || NPC.downedTowerNebula || NPC.downedTowerStardust),
					R(M4Ids.GlyphSunfall), R(M4Ids.GlyphStarshatter), R(M4Ids.GlyphNebulaFall), R(M4Ids.GlyphStarfall)))
				.Item<SunfallGlyphItem>().Item<StarshatterGlyphItem>().Item<NebulaFallGlyphItem>().Item<StarfallGlyphItem>()
				.See("glyph.seal", "glyph.limits", "glyph.assembly", "arcana.skyseal")
				.Live(p => UltimateLines(p));

			E("glyph.poolswallow", "glyph").TextPrefix("M4B")
				.Locked(Any(R(M4BIds.NoteSwallow), R(M4Ids.GlyphPoolSwallow), CodexCond.World(() => NPC.downedAncientCultist)))
				.See("glyph.seal", "alchemy.mana_pool", "glyph.limits");

			E("glyph.seal2", "glyph").TextPrefix("M4B")
				.Locked(p => HasGoldBook(p))
				.See("glyph.seal", "glyph.binding");

			// Names the text may use as links: the page opens from a click on these words.
			CodexIndex.RegisterAlias("glyph.forbidden", "禁忌字形", "禁忌", "逆时", "虚步", "群盲", "噬灵", "星蚀", "名之缄");
			CodexIndex.RegisterAlias("glyph.ultimate", "终极字形", "终极", "焚日", "碎星", "星云坠", "星陨");
			CodexIndex.RegisterAlias("glyph.poolswallow", "吞池");
			CodexIndex.RegisterAlias("glyph.seal2", "第二印位", "第二个印位");

			// Leads in from the older pages.
			CodexRegistry.Get("glyph.seal")?.See("glyph.ultimate", "glyph.poolswallow", "glyph.seal2");
			CodexRegistry.Get("glyph.effects3")?.See("glyph.forbidden");
			CodexRegistry.Get("alchemy.mana_pool")?.See("glyph.poolswallow");
		}

		/// <summary>Binding tier 7 (gold) or more on a book the player holds: opens the second seal slot (<see cref="SpellBalance.SealSlots"/>).</summary>
		private static bool HasGoldBook(Player p)
		{
			foreach (Item i in p.inventory) {
				if (i != null && !i.IsAir && i.ModItem is GlyphBook b && SpellBalance.SealSlotsFor(b.Tier) >= 2)
					return true;
			}
			return false;
		}

		/// <summary>The cooldown line of the ultimate page, from the player's own data.</summary>
		private static IEnumerable<(string, Color)> UltimateLines(Player p)
		{
			UltimatePlayer up = p.GetModPlayer<UltimatePlayer>();
			yield return up.Ready
				? (M4BText.Get("Codex.UltimateReady", "Cooldown: ready. The next release held to a full charge lets it go.").Value, new Color(150, 230, 150))
				: (M4BText.Get("Codex.UltimateWait", "Cooldown: {0} s left.").Format((up.Cooldown + 59) / 60), new Color(230, 190, 120));
		}
	}
}
