using System;
using System.Collections.Generic;
using System.Linq;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Debug;
using ArcaneResonance.Content.Mana;
using ArcaneResonance.Content.Npcs;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Anchor;
using ArcaneResonance.Content.Ritual.Arcana.Burst;
using ArcaneResonance.Content.Ritual.Arcana.BrokenPath;
using ArcaneResonance.Content.Ritual.Arcana.CrimsonTide;
using ArcaneResonance.Content.Ritual.Arcana.Hearth;
using ArcaneResonance.Content.Ritual.Arcana.Requiem;
using ArcaneResonance.Content.Ritual.Arcana.SleepCloud;
using ArcaneResonance.Content.Ritual.Arcana.TrueSight;
using ArcaneResonance.Content.Ritual.Arcana.VeinChain;
using ArcaneResonance.Content.Ritual.Purify;
using ArcaneResonance.Content.Ritual.Weather;
using ArcaneResonance.Content.World;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		/// <summary>The rite chapters open once the player has a diagram, the rain rite or chalk.</summary>
		private static readonly Func<Player, bool> RiteOpen = Any(
			Any(RiteCoreItem.ResearchOptions.Select(R).ToArray()), Owned<ChalkItem>(), Owned<RiteCoreItem>());

		private static void Rites()
		{
			E("rite.overview", "rite").Locked(RiteOpen).IconItem(ModContent.ItemType<RiteCoreItem>)
				.See("rite.chalk", "rite.core", "rite.pedestal", "rite.diagram", "rite.flow", "arcana.overview");
			E("rite.chalk", "rite").Locked(RiteOpen).Item<ChalkItem>().Tile<ChalkTile>().See("rite.diagram", "aspects.aura");
			E("rite.core", "rite").Locked(RiteOpen).Item<RiteCoreItem>().Tile<RiteCoreTile>().See("rite.rain", "rite.diagram", "alchemy.crystal_use", "arcana.signature");
			// Specific recipe before the pedestal catalogue so the hover key leads straight to its layout.
			E("rite.rain", "rite").Locked(R(ResearchIds.RiteRain)).Item<RainBasinItem>().Tile<RainBasinTile>()
				.Diagram(RiteKind.Rain).See("rite.core", "rite.chalk", "rite.pedestal", "research.n_rain", "research.n_herbs", "herbs.rainlily", "research.n_mountain", "rite.weather_wind");
			E("rite.pedestal", "rite").Locked(RiteOpen)
				.Item<MirrorPedestalItem>().Item<StonePedestalItem>().Item<RainBasinItem>().Item<ChainStakeItem>().Item<BrokenPathStoneItem>()
				.Item<BurstPedestalItem>().Item<AnchorPileItem>().Item<PurifyPedestalItem>().Item<WindPedestalItem>().Item<DuskPedestalItem>()
				.Tile<MirrorPedestalTile>().Tile<StonePedestalTile>().Tile<RainBasinTile>().Tile<ChainStakeTile>().Tile<BrokenPathStoneTile>()
				.Tile<BurstPedestalTile>().Tile<AnchorPileTile>().Tile<PurifyPedestalTile>().Tile<WindPedestalTile>().Tile<DuskPedestalTile>()
				.See("rite.diagram", "rite.candle", "arcana.overview");
			E("rite.candle", "rite").Locked(RiteOpen).Item<RiteCandleItem>().Tile<RiteCandleTile>().See("rite.diagram", "rite.instability");
			E("rite.diagram", "rite").Locked(RiteOpen).See("rite.pedestal", "rite.candle", "rite.flow", "rite.instability");
			E("rite.flow", "rite").Locked(RiteOpen).See("rite.diagram", "rite.instability", "arcana.slime", "arcana.eye", "arcana.signature");
			E("rite.instability", "rite").Locked(RiteOpen).See("rite.candle", "rite.flow", "world.dissonance");
			E("rite.weather_wind", "rite").Locked(R(LeyResearchIds.Wind)).Item<WindPedestalItem>().Tile<WindPedestalTile>()
				.See("rite.weather_time", "rite.rain", "research.n_ley");
			E("rite.weather_time", "rite").Locked(R(LeyResearchIds.Twilight)).Item<DuskPedestalItem>().Tile<DuskPedestalTile>()
				.See("rite.moonlock", "arcana.bloodmoon", "rite.weather_wind");
			E("rite.moonlock", "rite").Locked(R(LeyResearchIds.MoonLock)).See("rite.weather_time", "arcana.eow");
			E("rite.purify", "rite").Locked(R(PurifyResearchIds.RitePurify)).Item<PurifyPedestalItem>().Tile<PurifyPedestalTile>()
				.See("world.discord_land", "world.dissonance", "research.n_purity");
			// M3 S3b/S3c (design 5.6, 5.7): 重装订, the craft rite for all 7 built tiers (锡-金). Shortcut: shown once
			// the stage gate (King Slime) is met, same as the rite's own requirement; a proper research-note reveal
			// is left to when the hex board settles. Tiers 3-7's own requirements reveal one at a time through
			// .Live (design 5.7.4 step 2: "门槛达成出提示->阵型页点亮"), read live so they need no extra unlock id.
			E("rite.rebind", "rite").Locked(CodexCond.World(() => NPC.downedSlimeKing)).Item<QiyaoAltarItem>().Tile<QiyaoAltarTile>()
				.See("rite.core", "rite.diagram", "glyph.binding", "rite.open")
				.Live(RebindDiscovery);
			// M3 S5 (design 4.7): 开孔·壹/贰/叁, the other craft rites on the shared 七曜台. Shown once Inlay is researched.
			E("rite.open", "rite").Locked(R(B2ResearchIds.Inlay)).Item<QiyaoAltarItem>().Tile<QiyaoAltarTile>()
				.See("rite.core", "rite.diagram", "alchemy.inlay", "rite.rebind");
		}

		/// <summary>
		/// M3 S3c (design 5.7.4 步骤 2): one line per tier 3-7, revealed once that tier's stage gate is met.
		/// M3 R3: <c>note</c> is the M3cResearchIds note the rite itself now also requires (RebindRiteTiers.cs's
		/// <see cref="RiteRecipe.Research"/>); 7 (金阶) has its note since M4 T2-F. Reaching the stage without having
		/// researched the note yet shows a line pointing at the note instead of the full recipe (design 5.7.4
		/// step 2: "研究桌笔记池里出现该档的研究笔记"). The line of tier 8 is added by M4F() (its texts are in the M4F group file).
		/// </summary>
		// Text lives under UI.RebindTier.* (Locked / NeedNote / Recipe, Offer{tier} / Site{tier}).
		private static readonly (int tier, string aspectName, string note)[] RebindTierInfo = {
			(3, "Magma", M3cResearchIds.NoteRebindIron),
			(4, "Growth", M3cResearchIds.NoteRebindCopper),
			(5, "Mist", M3cResearchIds.NoteRebindMercury),
			(6, "Frost", M3cResearchIds.NoteRebindSilver),
			(7, "Light", M3cResearchIds.NoteRebindGold),
		};

		private static IEnumerable<(string, Color)> RebindDiscovery(Player player)
		{
			foreach ((int tier, string aspectName, string note) in RebindTierInfo) {
				string name = Content.Glyphs.GlyphText.TierNames[tier - 1].Value;
				if (!BindingStage.NextOpen(tier - 1)) {
					yield return (CodexText.Format("UI.RebindTier.Locked", name), new Color(140, 120, 100));
				}
				else if (note != null && !R(note)(player)) {
					yield return (CodexText.Format("UI.RebindTier.NeedNote", name), new Color(180, 170, 140));
				}
				else {
					string aspect = AspectRegistry.TryGet(aspectName, out AspectDef def) ? def.DisplayName.Value : aspectName;
					yield return (CodexText.Format("UI.RebindTier.Recipe", name, aspect,
						CodexText.Get($"UI.RebindTier.Offer{tier}"), CodexText.Get($"UI.RebindTier.Site{tier}")), new Color(222, 208, 164));
				}
			}
		}

		private static readonly Func<Player, bool> ArcanumOpen = Any(R(ResearchIds.ArcanumMirrorVeil), R(ResearchIds.ArcanumMountainSeal),
			Owned<MirrorVeilSigil>(), Owned<MountainSealSigil>());

		private static void Arcana()
		{
			E("arcana.overview", "arcana").Locked(ArcanumOpen).IconItem(ModContent.ItemType<MirrorVeilSigil>).See("arcana.signature", "rite.flow", "guide.route_arcana", "records.arcana");
			E("arcana.signature", "arcana").Locked(ArcanumOpen).See("research.signature", "rite.core", "alchemy.crystal_aspects");
			E("arcana.ward", "arcana").Locked(Any(R(ResearchIds.ArcanumAbyssNail), R(CrimsonTideRite.ArcanumId), R(BrokenPathRite.ArcanumId)))
				.Item<AnchorPileItem>().See("arcana.wall", "arcana.bloodmoon", "arcana.goblin");

			// ---- one page per boss or event ----
			E("arcana.slime", "arcana").Locked(Any(R(ResearchIds.ArcanumMountainSeal), Owned<MountainSealSigil>())).Item<MountainSealSigil>().Npc(NPCID.KingSlime)
				.Diagram(RiteKind.MountainSeal).See("research.n_mountain", "arcana.signature", "alchemy.crystal_aspects", "alchemy.recipes", "rite.rain", "rite.flow");
			E("arcana.eye", "arcana").Locked(Any(R(ResearchIds.ArcanumMirrorVeil), Owned<MirrorVeilSigil>())).Item<MirrorVeilSigil>().Npc(NPCID.EyeofCthulhu)
				.Diagram(RiteKind.MirrorVeil).See("research.n_mirror", "arcana.signature", "alchemy.crystal_aspects", "alchemy.recipes", "rite.flow");
			E("arcana.eow", "arcana").Locked(R(R4aResearchIds.ArcanumVeinChain)).Item<VeinChainSigil>().Npc(NPCID.EaterofWorldsHead).Npc(NPCID.EaterofWorldsBody).Npc(NPCID.EaterofWorldsTail)
				.See("research.n_ley", "alchemy.soul_jar", "arcana.signature");
			E("arcana.brain", "arcana").Locked(R(TrueSightRite.ArcanumId)).Item<TrueSightSigil>().Npc(NPCID.BrainofCthulhu)
				.See("research.n_truename", "alchemy.potions", "arcana.signature");
			E("arcana.bee", "arcana").Locked(R(SleepCloudRite.ArcanumId)).Item<SleepCloudSigil>().Npc(NPCID.QueenBee)
				.See("research.n_purity", "herbs.biome", "arcana.signature");
			E("arcana.skeletron", "arcana").Locked(R(R4aResearchIds.ArcanumRequiem)).Item<RequiemSigil>().Npc(NPCID.SkeletronHead).Npc(NPCID.SkeletronHand)
				.See("research.n_purity", "rite.candle", "arcana.signature");
			E("arcana.deerclops", "arcana").Locked(R(HearthResearchIds.ArcanumHearth)).Item<HearthSigil>().Npc(NPCID.Deerclops)
				.See("research.n_brewing", "alchemy.brass", "arcana.signature");
			E("arcana.wall", "arcana").Locked(R(ResearchIds.ArcanumAbyssNail)).Item<AnchorPileItem>().Npc(NPCID.WallofFlesh)
				.See("research.n_anchor", "arcana.ward", "world.node");
			E("arcana.bloodmoon", "arcana").Locked(R(CrimsonTideRite.ArcanumId)).Npc(NPCID.BloodZombie)
				.See("arcana.ward", "alchemy.soul_jar", "rite.weather_time");
			E("arcana.goblin", "arcana").Locked(R(BrokenPathRite.ArcanumId)).Item<BrokenPathStoneItem>().Npc(NPCID.GoblinSorcerer)
				.See("arcana.ward", "alchemy.potions", "research.n_circles");
			E("arcana.burst", "arcana").Locked(R(BurstResearchIds.ArcanumBurst)).Item<BurstSigil>().Item<BurstPedestalItem>()
				.See("research.n_circles", "arcana.overview");
		}
	}
}
