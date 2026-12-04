using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Research;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>
	/// T2-B's research gates (M4 plan 2.4, m4-systems 1.6; registered through the T0 ports, in the style of <see cref="M3GResearch"/>):
	///   Veil     禁·一「破幕」 (A.M4i.Note.Veil,    the Lunatic Cultist is down)                       opens 逆时, 虚步 (and, from T2-C, the clarity potion; T2-A reads the note for insight);
	///   Blind    禁·二「群盲」 (A.M4i.Note.Blind,   Veil done and a celestial pillar scanned)          opens 群盲;
	///   SoulEat  禁·三「噬灵」 (A.M4i.Note.SoulEat, the Moon Lord is down)                             opens 噬灵;
	///   Eclipse  禁·四「星蚀」 (A.M4i.Note.Eclipse, SoulEat done)                                      opens 星蚀;
	///   NameSeal 禁·五「以命代魔」 (A.M4i.Note.NameSeal, Eclipse done)                                 opens 名之缄;
	///   Swallow  「第二座池」 (A.M4u.Note.Swallow,  the Lunatic Cultist is down)                       opens 吞池.
	/// The ultimates have no note: the forging rite (T2-F) hands out an item that teaches the glyph (<see cref="UltimateGlyphItem"/>).
	/// Board shape follows the other notes (anchor trio at the same three cells; anchors must be base aspects, so a composite named in m4-systems 1.6 is
	/// represented by its parents: 暴 by 风 and 乱, 灵 by 生, 虚 and 风, 以太 by 律, 火 and 虚). Each forbidden note needs the one before it.
	/// </summary>
	public sealed class M4BResearch : ModSystem
	{
		private static int C(int q, int r) => HexBoard.Index(q, r);

		/// <summary>
		/// "Any celestial pillar scanned". The scan record is local to the player and the server never sees it (research ids are the only thing mirrored), so on
		/// the dedicated server the gate lets the note through and the table's own UI on the player's client is what asks; same trust as every research unlock.
		/// shortcut: a gate that reads the local player; upgrade to a per-player gate if the server must refuse it.
		/// </summary>
		private static bool PillarScanned()
		{
			if (Main.dedServ)
				return true;
			var scanned = Main.LocalPlayer.Arcane().Scanned;
			return scanned.Contains(ScanTargets.NpcKey(NPCID.LunarTowerSolar)) || scanned.Contains(ScanTargets.NpcKey(NPCID.LunarTowerVortex))
				|| scanned.Contains(ScanTargets.NpcKey(NPCID.LunarTowerNebula)) || scanned.Contains(ScanTargets.NpcKey(NPCID.LunarTowerStardust));
		}

		public override void OnModLoad()
		{
			ResearchIds.RegisterM2(M4BIds.Glyphs);
			ResearchIds.RegisterM2(M4BIds.Notes);

			Note(M4Ids.NoteVeil, "Veil", new[] { (AspectRegistry.Void, 4), (AspectRegistry.Chaos, 3), (AspectRegistry.Order, 3) }, new string[0],
				new[] { (C(-3, 0), AspectRegistry.Void), (C(3, 0), AspectRegistry.Chaos), (C(0, 3), AspectRegistry.Order) },
				() => NPC.downedAncientCultist, "Notes.Veil.Gate");
			ResearchData.RegisterUnlock(M4Ids.NoteVeil, M4Ids.GlyphRewind, M4Ids.GlyphVoidStep);

			Note(M4Ids.NoteBlind, "Blind", new[] { (AspectRegistry.Chaos, 4), (AspectRegistry.Air, 3) }, new[] { M4Ids.NoteVeil },
				new[] { (C(-3, 0), AspectRegistry.Air), (C(3, 0), AspectRegistry.Chaos), (C(0, 3), AspectRegistry.Void) },
				PillarScanned, "Notes.Blind.Gate");
			ResearchData.RegisterUnlock(M4Ids.NoteBlind, M4Ids.GlyphBlindcrowd);

			Note(M4Ids.NoteSoulEat, "SoulEat", new[] { (AspectRegistry.Life, 5), (AspectRegistry.Void, 4), (AspectRegistry.Air, 3) }, new[] { M4Ids.NoteBlind },
				new[] { (C(-3, 0), AspectRegistry.Life), (C(3, 0), AspectRegistry.Void), (C(0, 3), AspectRegistry.Air) },
				() => NPC.downedMoonlord, "Notes.SoulEat.Gate");
			ResearchData.RegisterUnlock(M4Ids.NoteSoulEat, M4Ids.GlyphSoulEat);

			Note(M4Ids.NoteEclipse, "Eclipse", new[] { (AspectRegistry.Order, 5), (AspectRegistry.Void, 5), (AspectRegistry.Fire, 4) }, new[] { M4Ids.NoteSoulEat },
				new[] { (C(-3, 0), AspectRegistry.Fire), (C(3, 0), AspectRegistry.Order), (C(0, 3), AspectRegistry.Void) },
				() => NPC.downedMoonlord, "Notes.Eclipse.Gate");
			ResearchData.RegisterUnlock(M4Ids.NoteEclipse, M4Ids.GlyphEclipse);

			Note(M4Ids.NoteNameSeal, "NameSeal", new[] { (AspectRegistry.Life, 5), (AspectRegistry.Void, 5), (AspectRegistry.Order, 4) }, new[] { M4Ids.NoteEclipse },
				new[] { (C(-3, 0), AspectRegistry.Life), (C(3, 0), AspectRegistry.Void), (C(0, 3), AspectRegistry.Order) },
				() => NPC.downedMoonlord, "Notes.NameSeal.Gate");
			ResearchData.RegisterUnlock(M4Ids.NoteNameSeal, M4Ids.GlyphNameSeal);

			Note(M4BIds.NoteSwallow, "Swallow", new[] { (AspectRegistry.Water, 4), (AspectRegistry.Void, 3) }, new string[0],
				new[] { (C(-3, 0), AspectRegistry.Water), (C(3, 0), AspectRegistry.Void), (C(0, 3), AspectRegistry.Life) },
				() => NPC.downedAncientCultist, "Notes.Swallow.Gate");
			ResearchData.RegisterUnlock(M4BIds.NoteSwallow, M4Ids.GlyphPoolSwallow);
		}

		private static void Note(string id, string key, (int aspect, int amount)[] cost, string[] requires, (int cell, int aspect)[] anchors, System.Func<bool> gate, string gateKey)
		{
			ResearchData.RegisterNote(new ResearchNote(id, key, cost, new string[0], requires, anchors, new[] { C(0, -1), C(0, 0) }, gate, gateKey));
		}

		/// <summary>
		/// The research table reads Research.Notes.{key}.* and Research.Names.{id} from the main file's key space, which this group may not edit. So the text lives in
		/// T2-B's own hjson (Mods.ArcaneResonance.M4B.Research.*), and these main keys take their default from it at load (as T2-G did); the integrator may move it.
		/// </summary>
		public override void SetStaticDefaults()
		{
			Text("Veil", "Forbidden I: Lifting the Veil", "Past the Lunatic Cultist, a few lines of the old books read differently: they were never about writing. They name two glyphs that cost more than mana.", "defeat the Lunatic Cultist", M4Ids.NoteVeil);
			Text("Blind", "Forbidden II: The Blinded Crowd", "Scan a celestial pillar and look at the shield on it. Whoever made it knew how to leave a crowd without a direction.", "finish Forbidden I and scan a celestial pillar", M4Ids.NoteBlind);
			Text("SoulEat", "Forbidden III: The Soul Eater", "With the Moon Lord down, the spirit left in what you kill can be collected. It tastes of the thing it was.", "defeat the Moon Lord", M4Ids.NoteSoulEat);
			Text("Eclipse", "Forbidden IV: The Eclipse", "Aether and void in one column. For three seconds it stands where the moon would have, and nothing near it recovers.", "finish Forbidden III", M4Ids.NoteEclipse);
			Text("NameSeal", "Forbidden V: Life for Mana", "A name, signed away. Every point of mana the page costs is paid as half a point of life.", "finish Forbidden IV", M4Ids.NoteNameSeal);
			Text("Swallow", "The Second Pool", "A page can lean on a pool beside you. The pool pays a fifth of every cast, and the mana you save is the pool's.", "defeat the Lunatic Cultist", M4BIds.NoteSwallow);
			// The unlock lists show Research.Names.{id}: for the glyphs take the name from the group's own M4B.Glyph.* text.
			foreach (GlyphDef def in GlyphTable.All) {
				if (M4BText.IsOwnGlyph(def.ResearchId)) {
					GlyphDef d = def;
					Mod.GetLocalization("Research.Names." + d.ResearchId.Replace('.', '_'), () => d.DisplayName.Value);
				}
			}
		}

		private void Text(string key, string name, string body, string gate, string id)
		{
			Mod.GetLocalization($"Research.Notes.{key}.Name", () => M4BText.Get($"Research.Notes.{key}.Name", name).Value);
			Mod.GetLocalization($"Research.Notes.{key}.Body", () => M4BText.Get($"Research.Notes.{key}.Body", body).Value);
			Mod.GetLocalization($"Research.Notes.{key}.Gate", () => M4BText.Get($"Research.Notes.{key}.Gate", gate).Value);
			Mod.GetLocalization("Research.Names." + id.Replace('.', '_'), () => M4BText.Get($"Research.Notes.{key}.Name", name).Value);
		}
	}
}
