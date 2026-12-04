using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Research;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>
	/// T2-G's research gates (round3-plan 2.4: "研究门槛按阶段", registered through the T0 ports so no shared research file is edited):
	///   NoteSeal  (A.M3s.Note.Seal,  the Wall of Flesh is down)         opens 回响 / 射线 / 环绕 / 雾隐 / 腐朽;
	///   NoteSeal2 (A.M3s.Note.Seal2, all three mechanical bosses down)  opens 超载 / 转魔 / 晶刺 / 雷殛;
	///   NoteSeal3 (A.M3s.Note.Seal3, Plantera is down)                  opens 契约 / 召唤 / 相位 / 霜凝 / 灵缚.
	/// m3-systems 5.2 fixes the seals' and forms' stage (回响 H1; 超载 and 转魔 H2; 契约 H3; 射线 and 环绕 H1; 召唤 and 相位 H3); it only says
	/// "效果 2 个" for H2, so the six effects are spread two per stage (the author's choice). Board shape and anchor aspects follow
	/// the rebinding notes (M3cResearchIds): every anchor trio is a parent / parent / child of the aspect tree, so a row of the child
	/// links them. Each note needs the one before it (the first needs the opening glyph note).
	/// </summary>
	public sealed class M3GResearch : ModSystem
	{
		private static int C(int q, int r) => HexBoard.Index(q, r);

		public override void OnModLoad()
		{
			ResearchIds.RegisterM2(M3GIds.Glyphs);
			ResearchIds.RegisterM2(M3GIds.Notes);

			ResearchData.RegisterNote(new ResearchNote(
				M3GIds.NoteSeal, "Seal",
				new[] { (AspectRegistry.Order, 3), (AspectRegistry.Air, 2) },
				new string[0],
				new[] { ResearchIds.NoteGlyphsFirst },
				new[] { (C(-3, 0), AspectRegistry.Fire), (C(3, 0), AspectRegistry.Order), (C(0, 3), AspectRegistry.Air) },
				new[] { C(0, -1), C(0, 0) },
				() => Main.hardMode,
				"Notes.Seal.Gate"));
			ResearchData.RegisterUnlock(M3GIds.NoteSeal, M3GIds.Echo, M3GIds.Ray, M3GIds.Orbit, M3GIds.Mist, M3GIds.Decay);

			ResearchData.RegisterNote(new ResearchNote(
				M3GIds.NoteSeal2, "Seal2",
				new[] { (AspectRegistry.Chaos, 3), (AspectRegistry.Life, 2) },
				new string[0],
				new[] { M3GIds.NoteSeal },
				new[] { (C(-3, 0), AspectRegistry.Fire), (C(3, 0), AspectRegistry.Chaos), (C(0, 3), AspectRegistry.Water) },
				new[] { C(0, -1), C(0, 0) },
				() => NPC.downedMechBoss1 && NPC.downedMechBoss2 && NPC.downedMechBoss3,
				"Notes.Seal2.Gate"));
			ResearchData.RegisterUnlock(M3GIds.NoteSeal2, M3GIds.Overload, M3GIds.Convert, M3GIds.Thorn, M3GIds.Thunder);

			ResearchData.RegisterNote(new ResearchNote(
				M3GIds.NoteSeal3, "Seal3",
				new[] { (AspectRegistry.Life, 3), (AspectRegistry.Void, 2) },
				new string[0],
				new[] { M3GIds.NoteSeal2 },
				new[] { (C(-3, 0), AspectRegistry.Earth), (C(3, 0), AspectRegistry.Life), (C(0, 3), AspectRegistry.Water) },
				new[] { C(0, -1), C(0, 0) },
				() => NPC.downedPlantBoss,
				"Notes.Seal3.Gate"));
			ResearchData.RegisterUnlock(M3GIds.NoteSeal3, M3GIds.Pact, M3GIds.Summon, M3GIds.Phase, M3GIds.Frost, M3GIds.Bind);
		}

		/// <summary>
		/// The research table reads Research.Notes.{key}.* and Research.Names.{id} from the main file's key space, which this group may not
		/// edit. So the text lives in T2-G's own hjson (Mods.ArcaneResonance.M3G.Research.*), and these main keys take their default from it
		/// at load, which shows the right language without an edit to the main file; the integrator can still move the text there (t2-g.md, "需集成").
		/// </summary>
		public override void SetStaticDefaults()
		{
			Note("Seal", "Seals and the Open Hand", "A page can carry a seal beside its glyphs. The Wall of Flesh taught the first: a page that answers itself. Light, air and order.", "defeat the Wall of Flesh", M3GIds.NoteSeal);
			Note("Seal2", "Seals of Weight", "The mechanical bosses taught two more: a charge held to the fourth breath, and a page that wears the core's own colour.", "defeat all three mechanical bosses", M3GIds.NoteSeal2);
			Note("Seal3", "The Seal of Debt", "Plantera taught the last: a page paid for in blood, and the forms that stand beside the caster.", "defeat Plantera", M3GIds.NoteSeal3);
			// The unlock lists show Research.Names.{id}: for T2-G's glyphs take the name from its own M3G.Glyph.* text.
			foreach (GlyphDef def in GlyphTable.All) {
				if (def.ResearchId.StartsWith(M3GText.GlyphPrefix, System.StringComparison.Ordinal)) {
					GlyphDef d = def;
					Mod.GetLocalization("Research.Names." + d.ResearchId.Replace('.', '_'), () => d.DisplayName.Value);
				}
			}
		}

		private void Note(string key, string name, string body, string gate, string id)
		{
			Mod.GetLocalization($"Research.Notes.{key}.Name", () => M3GText.Get($"Research.Notes.{key}.Name", name).Value);
			Mod.GetLocalization($"Research.Notes.{key}.Body", () => M3GText.Get($"Research.Notes.{key}.Body", body).Value);
			Mod.GetLocalization($"Research.Notes.{key}.Gate", () => M3GText.Get($"Research.Notes.{key}.Gate", gate).Value);
			Mod.GetLocalization("Research.Names." + id.Replace('.', '_'), () => M3GText.Get($"Research.Notes.{key}.Name", name).Value);
		}
	}
}