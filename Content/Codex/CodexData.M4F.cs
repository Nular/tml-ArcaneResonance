using System.Collections.Generic;
using System.Linq;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Glyphs;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Localization;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		/// <summary>
		/// M4 group F, binding, aether crystal and forging (M4 T2-F). Text in Localization/*_Mods.ArcaneResonance.Codex.M4F.hjson (TextPrefix "M4F").
		/// Five pages and the page whose <c>See</c> leads out to each (three-state codex, plan 4.2). The ids differ from the plan's suggestions
		/// (<c>rebind.gold</c> and so on): they follow the categories this codex really has (rite, aspects, alchemy).
		///   rite.rebind_gold     金阶 binding; led by rite.rebind and glyph.binding; open with the gold note or once the Cultist and the Solar Pillar are down;
		///   rite.rebind_quint    精粹阶 binding; led by rite.rebind_gold; open with the quintessence note or once the Moon Lord is down;
		///   aspects.aether       以太; led by aspects.tree; open once layer 4 of the synthesis tree is (the Moon Lord is down);
		///   alchemy.aethercrystal 以太晶; led by alchemy.fuse and aspects.aether; same condition;
		///   alchemy.ultforge     铸终; led by glyph.ultimate, alchemy.fuse and arcana.pillar; open once any pillar has fallen.
		/// The lines of tier 8 of the binding page (rite.rebind) and the See links on the older pages are added here; the integrator may move them.
		/// </summary>
		private static void M4F()
		{
			E("rite.rebind_gold", "rite").TextPrefix("M4F")
				.Locked(Any(R(M3cResearchIds.NoteRebindGold), CodexCond.World(() => NPC.downedAncientCultist && NPC.downedTowerSolar)))
				.Item<QiyaoAltarItem>().Tile<QiyaoAltarTile>()
				.See("rite.rebind", "glyph.binding", "glyph.seal2", "rite.rebind_quint");
			E("rite.rebind_quint", "rite").TextPrefix("M4F")
				.Locked(Any(R(M3cResearchIds.NoteRebindQuint), CodexCond.World(() => NPC.downedMoonlord)))
				.Item<QiyaoAltarItem>().Tile<QiyaoAltarTile>()
				.See("rite.rebind", "rite.rebind_gold", "alchemy.aethercrystal", "aspects.aether");
			E("aspects.aether", "aspects").TextPrefix("M4F")
				.Locked(CodexCond.World(() => AspectTree.IsLayerOpen(4)))
				.See("aspects.tree", "alchemy.aethercrystal", "rite.rebind_quint", "aspects.aspect");
			E("alchemy.aethercrystal", "alchemy").TextPrefix("M4F")
				.Locked(CodexCond.World(() => AspectTree.IsLayerOpen(4)))
				.Item<ArcaneCrystal>()
				.See("alchemy.fuse", "aspects.aether", "rite.rebind_quint", "alchemy.crystal_aspects");
			E("alchemy.ultforge", "alchemy").TextPrefix("M4F")
				.Locked(CodexCond.World(() => NPC.downedTowerSolar || NPC.downedTowerVortex || NPC.downedTowerNebula || NPC.downedTowerStardust))
				.Item<SunfallGlyphItem>().Item<StarshatterGlyphItem>().Item<NebulaFallGlyphItem>().Item<StarfallGlyphItem>()
				.See("glyph.ultimate", "alchemy.fuse", "arcana.pillar", "rite.pedestal");

			CodexIndex.RegisterAlias("rite.rebind_gold", "金阶", "金阶之礼");
			CodexIndex.RegisterAlias("rite.rebind_quint", "精粹阶", "精粹阶之礼", "第五元素");
			CodexIndex.RegisterAlias("aspects.aether", "以太");
			CodexIndex.RegisterAlias("alchemy.aethercrystal", "以太晶");
			CodexIndex.RegisterAlias("alchemy.ultforge", "铸终", "铸终仪式");

			// Leads in from the older pages.
			CodexRegistry.Get("rite.rebind")?.See("rite.rebind_gold", "rite.rebind_quint");
			CodexRegistry.Get("glyph.binding")?.See("rite.rebind_gold");
			CodexRegistry.Get("aspects.tree")?.See("aspects.aether");
			CodexRegistry.Get("alchemy.fuse")?.See("alchemy.aethercrystal", "alchemy.ultforge");
			CodexRegistry.Get("glyph.ultimate")?.See("alchemy.ultforge");
			// M4 T3 (t2-e 6.4): the aether pages lead to the aether inlay page.
			CodexRegistry.Get("aspects.aether")?.See("inlay.aether");
			CodexRegistry.Get("alchemy.aethercrystal")?.See("inlay.aether");

			// Tier 8 line on the binding page (the older lines are RebindDiscovery's, tiers 3-7).
			CodexEntry rebind = CodexRegistry.Get("rite.rebind");
			if (rebind != null) {
				var older = rebind.Dynamic;
				rebind.Live(p => older == null ? Tier8Line(p) : older(p).Concat(Tier8Line(p)));
			}
		}

		private static string M4FUi(string key) => "Mods.ArcaneResonance.Codex.M4F.UI.Rebind8." + key;

		/// <summary>The line of the quintessence tier, shaped like the older ones (RebindDiscovery): locked, needs the note, or the recipe.</summary>
		private static IEnumerable<(string, Color)> Tier8Line(Player player)
		{
			string name = GlyphText.TierNames[7].Value;
			if (!BindingStage.NextOpen(7)) {
				yield return (Language.GetText(M4FUi("Locked")).Format(name), new Color(140, 120, 100));
			}
			else if (!R(M3cResearchIds.NoteRebindQuint)(player)) {
				yield return (Language.GetText(M4FUi("NeedNote")).Format(name), new Color(180, 170, 140));
			}
			else {
				string aspect = AspectRegistry.TryGet("Aether", out AspectDef def) ? def.DisplayName.Value : "Aether";
				yield return (Language.GetText(M4FUi("Recipe")).Format(name, aspect, Language.GetTextValue(M4FUi("Offer")), Language.GetTextValue(M4FUi("Site"))), new Color(222, 208, 164));
			}
		}
	}
}
