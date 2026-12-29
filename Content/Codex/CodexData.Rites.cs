using System;
using System.Collections.Generic;
using System.Linq;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Content.Glyphs;
using ArcaneResonance.Content.Glyphs.UI;
using ArcaneResonance.Content.Mana;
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
			E("rite.rebind", "rite").Locked(CodexCond.World(BindingStage.Gate[0])).Item<QiyaoAltarItem>().Tile<QiyaoAltarTile>()
				.See("rite.core", "rite.diagram", "glyph.binding", "herbs.hybrid", "rite.open", "alchemy.mithril")
				.Live(RebindDiscovery);
			// M3 S5 (design 4.7): 开孔·壹/贰/叁, the other craft rites on the shared 七曜台. Shown once Inlay is researched.
			E("rite.open", "rite").Locked(R(B2ResearchIds.Inlay)).Item<QiyaoAltarItem>().Tile<QiyaoAltarTile>()
				.See("rite.core", "rite.diagram", "alchemy.inlay", "rite.rebind");
		}

		// Use the same book as Assembly. Put its next tier first and count actual offerings,
		// including the native bars of the world the player is in right now.
		private static IEnumerable<(string, Color)> RebindDiscovery(Player player)
		{
			int slot = GlyphAssemblySystem.FindBook(player);
			int next = slot >= 0 && player.inventory[slot].ModItem is GlyphBook book ? book.Tier + 1 : 0;
			var tiers = RiteRecipes.All.Where(r => r.RebindTier > 0).OrderBy(r => r.RebindTier == next ? 0 : r.RebindTier);
			foreach (var recipe in tiers) {
				int tier = recipe.RebindTier;
				bool focus = tier == next;
				bool available = BindingStage.NextOpen(tier - 1);
				if (!focus && !available)
					continue;
				string name = GlyphText.TierNames[tier - 1].Value;
				if (focus)
					name = CodexText.Format("UI.RebindTier.Next", name);
				var note = ResearchData.Notes[ResearchData.NoteIndex(recipe.Research[0])];
				if (!available) {
					yield return (CodexText.Format("UI.RebindTier.Locked", name, note.MissingText(player.Arcane())), Color.LightGray);
					continue;
				}
				if (!recipe.KnownBy(player.Arcane().IsUnlocked)) {
					yield return (CodexText.Format("UI.RebindTier.NeedNote", name, note.Name), Color.LightGray);
					if (tier > 2)
						continue;
				}
				string costs = string.Join(" · ", recipe.Offerings().Select(o => focus
					? $"{Lang.GetItemNameValue(o.type)} {player.CountItem(o.type, int.MaxValue)}/{o.stack}"
					: $"{Lang.GetItemNameValue(o.type)} ×{o.stack}"));
				yield return (CodexText.Format("UI.RebindTier.Recipe", name, AspectRegistry.Get(recipe.Aspect).DisplayName.Value,
					costs, CodexText.Get($"UI.RebindTier.Site{tier}"), recipe.MinPerSide, recipe.MinChalk, recipe.DurationTicks / 60),
					focus ? new Color(120, 230, 160) : new Color(222, 208, 164));
			}
		}

		private static readonly Func<Player, bool> ArcanumOpen = Any(p => p.GetModPlayer<CodexPlayer>().HasSigil,
			R(ResearchIds.ArcanumMirrorVeil), R(ResearchIds.ArcanumMountainSeal), R(ResearchIds.DiagramAnchor),
			R(Ritual.Arcana.GenericArcana.BasicsNote.NoteId), R(SleepCloudRite.ArcanumId), Owned<SleepCloudSigil>(), Owned<MirrorVeilSigil>(), Owned<MountainSealSigil>());

		private static void Arcana()
		{
			E("arcana.overview", "arcana").Locked(ArcanumOpen).IconItem(ModContent.ItemType<MirrorVeilSigil>).See("arcana.signature", "rite.flow", "guide.route_arcana", "records.arcana");
			E("arcana.signature", "arcana").Locked(ArcanumOpen).See("research.signature", "rite.core", "alchemy.crystal_aspects");
			E("arcana.ward", "arcana").Locked(Any(R(ResearchIds.ArcanumAbyssNail), R(CrimsonTideRite.ArcanumId), R(BrokenPathRite.ArcanumId)))
				.Item<AnchorPileItem>().See("arcana.wall", "arcana.bloodmoon", "arcana.goblin");

			// Keep the old page ids and NPC search links. Learning the spell or holding it opens its use and recipe.
			E("arcana.slime", "arcana").Locked(Any(R(ResearchIds.ArcanumMountainSeal), Owned<MountainSealSigil>())).Item<MountainSealSigil>().Npc(NPCID.KingSlime)
				.Diagram(RiteKind.MountainSeal).See("research.n_mountain", "arcana.signature", "alchemy.crystal_aspects", "alchemy.recipes", "rite.rain", "rite.flow");
			E("arcana.eye", "arcana").Locked(Any(R(ResearchIds.ArcanumMirrorVeil), Owned<MirrorVeilSigil>())).Item<MirrorVeilSigil>().Npc(NPCID.EyeofCthulhu)
				.Diagram(RiteKind.MirrorVeil).See("research.n_mirror", "arcana.signature", "alchemy.crystal_aspects", "alchemy.recipes", "rite.flow");
			E("arcana.eow", "arcana").Locked(Any(R(R4aResearchIds.ArcanumVeinChain), Owned<VeinChainSigil>())).Diagram(RiteKind.VeinChain).Item<VeinChainSigil>().Npc(NPCID.EaterofWorldsHead).Npc(NPCID.EaterofWorldsBody).Npc(NPCID.EaterofWorldsTail)
				.See("research.n_ley", "alchemy.soul_jar", "arcana.signature");
			E("arcana.brain", "arcana").Locked(Any(R(TrueSightRite.ArcanumId), Owned<TrueSightSigil>())).Diagram(RiteKind.TrueSight).Item<TrueSightSigil>().Npc(NPCID.BrainofCthulhu)
				.See("research.n_truename", "alchemy.potions", "arcana.signature");
			E("arcana.bee", "arcana").Locked(Any(R(SleepCloudRite.ArcanumId), Owned<SleepCloudSigil>())).Item<SleepCloudSigil>().Npc(NPCID.QueenBee)
				.Diagram(RiteKind.SleepCloud).See("research.n_mountain", "herbs.hybrid", "herbs.biome", "records.arcana", "research.n_truename", "arcana.signature", "research.n_purity");
			E("arcana.skeletron", "arcana").Locked(Any(R(R4aResearchIds.ArcanumRequiem), Owned<RequiemSigil>())).Diagram(RiteKind.Requiem).Item<RequiemSigil>().Npc(NPCID.SkeletronHead).Npc(NPCID.SkeletronHand)
				.See("research.n_purity", "rite.candle", "arcana.signature");
			E("arcana.deerclops", "arcana").Locked(Any(R(HearthResearchIds.ArcanumHearth), Owned<HearthSigil>())).Diagram(RiteKind.Hearth).Item<HearthSigil>().Npc(NPCID.Deerclops)
				.See("research.n_brewing", "alchemy.brass", "arcana.signature");
			E("arcana.wall", "arcana").Locked(R(ResearchIds.ArcanumAbyssNail)).Item<AnchorPileItem>().Npc(NPCID.WallofFlesh)
				.Diagram(RiteKind.AbyssNail).See("research.n_anchor", "arcana.ward", "world.node");
			E("arcana.bloodmoon", "arcana").Locked(R(CrimsonTideRite.ArcanumId)).Npc(NPCID.BloodZombie)
				.Diagram(RiteKind.CrimsonTide).See("arcana.ward", "alchemy.soul_jar", "rite.weather_time");
			E("arcana.goblin", "arcana").Locked(R(BrokenPathRite.ArcanumId)).Item<BrokenPathStoneItem>().Npc(NPCID.GoblinSorcerer)
				.Diagram(RiteKind.BrokenPath).See("arcana.ward", "alchemy.potions", "research.n_circles");
			E("arcana.burst", "arcana").Locked(Any(R(BurstResearchIds.ArcanumBurst), Owned<BurstSigil>())).Diagram(RiteKind.BurstBasic).Item<BurstSigil>().Item<BurstPedestalItem>()
				.See("research.n_circles", "arcana.overview");
		}
	}
}
