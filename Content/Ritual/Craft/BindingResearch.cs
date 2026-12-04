using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Npcs;
using ArcaneResonance.Content.Research;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Craft
{
	/// <summary>Texts of group F: Mods.ArcaneResonance.M4F.* from Localization/*_Mods.ArcaneResonance.M4F.hjson (F1Text style: the English default is the fallback).</summary>
	public static class M4FText
	{
		public static LocalizedText Get(string key, string fallback) =>
			ModContent.GetInstance<ArcaneResonance>().GetLocalization("M4F." + key, () => fallback);
	}

	/// <summary>
	/// The research, rumors and scan points of the binding line (M4 T2-F, ids prefix A.M4b., T0 0-13; the ids are constants of <see cref="M3cResearchIds"/>):
	///   「金阶之礼」 (NoteRebindGold)   appears once the Lunatic Cultist and the Solar Pillar are down (the same test as <see cref="Common.Casting.BindingStage"/> index 5); the gold rite asks for it;
	///   「精粹阶之礼」 (NoteRebindQuint) appears once the Moon Lord is down, needs the gold note first; the quintessence rite (Rebind8) asks for it.
	/// Both boards have the shape of the other rebinding notes (anchors at three corners, two blocked cells), so every anchor pair is already proven to link.
	/// Also here: three Scholar rumors (gold, quintessence, ultimate glyphs) and the 2 aether points a scan of the Luminite Bar gives (m4-systems 5.2).
	/// The table reads Research.Notes.{key}.* and Research.Names.{id} from the main file's key space, which this group may not edit: the text lives in this
	/// group's own M4F hjson and the main keys take it as their default at load (the way T2-D does it; docs/dev/m4/t2-f.md, 需集成).
	/// </summary>
	public sealed class BindingResearch : ModSystem
	{
		private static int C(int q, int r) => HexBoard.Index(q, r);

		/// <summary>Aether points a scan of one Luminite Bar gives (the first scan; the next ones give 50%, 25%: <see cref="ResearchData.ScanGain"/>).</summary>
		public const int LunarBarAether = 2;

		public override void OnModLoad()
		{
			// Gold: 光 = 火 + 律 (律 = 火 + 风). Anchors fire, order and air.
			ResearchData.RegisterNote(new ResearchNote(
				M3cResearchIds.NoteRebindGold, "M4RebindGold",
				new[] { (AspectRegistry.Fire, 3), (AspectRegistry.Order, 3) },
				new string[0],
				new string[0],
				new[] { (C(-3, 0), AspectRegistry.Fire), (C(3, 0), AspectRegistry.Order), (C(0, 3), AspectRegistry.Air) },
				new[] { C(0, -1), C(0, 0) },
				() => NPC.downedAncientCultist && NPC.downedTowerSolar,
				"Notes.M4RebindGold.Gate"));

			// Quintessence: 以太 = 光 + 灵 (灵 comes from 生·虚 and the mist's water·air). Anchors order, life and void, one of each side of the two parents.
			ResearchData.RegisterNote(new ResearchNote(
				M3cResearchIds.NoteRebindQuint, "M4RebindQuint",
				new[] { (AspectRegistry.Order, 3), (AspectRegistry.Life, 3), (AspectRegistry.Void, 3) },
				new string[0],
				new[] { M3cResearchIds.NoteRebindGold },
				new[] { (C(-3, 0), AspectRegistry.Order), (C(3, 0), AspectRegistry.Life), (C(0, 3), AspectRegistry.Void) },
				new[] { C(0, -1), C(0, 0) },
				() => NPC.downedMoonlord,
				"Notes.M4RebindQuint.Gate"));

			// Rumors (the Scholar speaks them while the condition holds; the three never overlap in a way that matters, the draw is random).
			ScholarRumors.Register("Mods.ArcaneResonance.M4F.Rumor.Gold", () => NPC.downedAncientCultist && !NPC.downedTowerSolar);
			ScholarRumors.Register("Mods.ArcaneResonance.M4F.Rumor.Pillar", () => NPC.downedTowerSolar || NPC.downedTowerVortex || NPC.downedTowerNebula || NPC.downedTowerStardust);
			ScholarRumors.Register("Mods.ArcaneResonance.M4F.Rumor.Quint", () => NPC.downedMoonlord);

			// Scanning a Luminite Bar: 2 aether. The aspect exists from OnModLoad on (RebindRiteTiers reads it there too); a table entry added once.
			int aether = CrystalCraft.IdOf("Aether");
			if (aether != AspectRegistry.None && !ResearchData.Items.ContainsKey(ItemID.LunarBar))
				ResearchData.Items[ItemID.LunarBar] = new[] { (aether, LunarBarAether) };
		}

		public override void SetStaticDefaults()
		{
			Note("M4RebindGold", "Rite of the Gold Tier", "Light is fire that keeps its law. The sun's own pillar fell, and gold remembers the noon.",
				"defeat the Lunatic Cultist and the Solar Pillar", M3cResearchIds.NoteRebindGold);
			Note("M4RebindQuint", "Rite of the Quintessence", "Seven metals in one hand, and above them the fifth thing, which does not rust and does not change. It only forms where the air ends.",
				"defeat the Moon Lord", M3cResearchIds.NoteRebindQuint);

			Recipe("Rebind8", "Rebinding: Quintessence Tier", "The altar holds. The book takes the light of the fifth element: it is bound to the quintessence tier.");
			Recipe("ForgeUltSolar", "Forging the Ultimate: Sunfall", "The solar shards burn down into one glyph. An ultimate glyph lies on the stone.");
			Recipe("ForgeUltVortex", "Forging the Ultimate: Starshatter", "The vortex shards spin into one glyph. An ultimate glyph lies on the stone.");
			Recipe("ForgeUltNebula", "Forging the Ultimate: Nebula Fall", "The nebula shards settle into one glyph. An ultimate glyph lies on the stone.");
			Recipe("ForgeUltStardust", "Forging the Ultimate: Starfall", "The stardust shards fall into one glyph. An ultimate glyph lies on the stone.");
		}

		private void Note(string key, string name, string body, string gate, string id)
		{
			Mod.GetLocalization($"Research.Notes.{key}.Name", () => M4FText.Get($"Research.Notes.{key}.Name", name).Value);
			Mod.GetLocalization($"Research.Notes.{key}.Body", () => M4FText.Get($"Research.Notes.{key}.Body", body).Value);
			Mod.GetLocalization($"Research.Notes.{key}.Gate", () => M4FText.Get($"Research.Notes.{key}.Gate", gate).Value);
			Mod.GetLocalization("Research.Names." + id.Replace('.', '_'), () => M4FText.Get($"Research.Notes.{key}.Name", name).Value);
		}

		private void Recipe(string key, string name, string success)
		{
			Mod.GetLocalization($"Ritual.Recipes.{key}.Name", () => M4FText.Get($"Recipes.{key}.Name", name).Value);
			Mod.GetLocalization($"Ritual.Recipes.{key}.Success", () => M4FText.Get($"Recipes.{key}.Success", success).Value);
		}
	}
}
