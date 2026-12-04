using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Research;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.World.NodeMove
{
	/// <summary>
	/// The research of the node line (M4 T2-D; prefix C.M4n., registered through the T0 ports):
	///   「移脉」 (C.M4n.Note.Transplant)  gate: the Lunatic Cultist is down (stage H4); opens the ley pliers recipe;
	///   「立枢」 (C.M4n.Note.Create)      gate: the Moon Lord is down (stage H5), needs 「移脉」 first; opens the node-raising rite.
	/// The board shape is the one of the rebinding notes (anchors at the three corners, two blocked cells), so every anchor pair is already proven to link.
	/// The table reads Research.Notes.{key}.* and Research.Names.{id} from the main file's key space, which this group may not edit: the text lives in
	/// this group's own M4D hjson (Research.Notes.*) and the main keys take it as their default at load (see t2-d.md, 需集成).
	/// </summary>
	public sealed class NodeResearch : ModSystem
	{
		private static int C(int q, int r) => HexBoard.Index(q, r);

		public override void OnModLoad()
		{
			ResearchIds.RegisterM2(NodeIds.All);

			ResearchData.RegisterNote(new ResearchNote(
				NodeIds.NoteTransplant, "M4Transplant",
				new[] { (AspectRegistry.Earth, 3), (AspectRegistry.Order, 3) },
				new string[0],
				new string[0],
				new[] { (C(-3, 0), AspectRegistry.Earth), (C(3, 0), AspectRegistry.Order), (C(0, 3), AspectRegistry.Air) },
				new[] { C(0, -1), C(0, 0) },
				() => NPC.downedAncientCultist,
				"Notes.M4Transplant.Gate"));
			ResearchData.RegisterUnlock(NodeIds.NoteTransplant, NodeIds.LeyPliers);

			ResearchData.RegisterNote(new ResearchNote(
				NodeIds.NoteCreate, "M4Create",
				new[] { (AspectRegistry.Fire, 3), (AspectRegistry.Order, 3), (AspectRegistry.Life, 2) },
				new string[0],
				new[] { NodeIds.NoteTransplant },
				new[] { (C(-3, 0), AspectRegistry.Fire), (C(3, 0), AspectRegistry.Order), (C(0, 3), AspectRegistry.Life) },
				new[] { C(0, -1), C(0, 0) },
				() => NPC.downedMoonlord,
				"Notes.M4Create.Gate"));
			ResearchData.RegisterUnlock(NodeIds.NoteCreate, NodeIds.RiteCreate);
		}

		public override void SetStaticDefaults()
		{
			Note("M4Transplant", "Moving the Vein", "The ley does not belong to its stone. A node can be lifted out, carried a short way, and set down where the vein is wanted.", "defeat the Lunatic Cultist", NodeIds.NoteTransplant);
			Note("M4Create", "Raising a Hub", "A tier 3 crystal given up in the right place wakes a node of its own, weaker than the old ones.", "defeat the Moon Lord", NodeIds.NoteCreate);
			Label(NodeIds.LeyPliers, "Ley Pliers");
			Label(NodeIds.RiteCreate, "Rite: Raise a Node");
		}

		private void Note(string key, string name, string body, string gate, string id)
		{
			Mod.GetLocalization($"Research.Notes.{key}.Name", () => NodeText.Get($"Research.Notes.{key}.Name", name).Value);
			Mod.GetLocalization($"Research.Notes.{key}.Body", () => NodeText.Get($"Research.Notes.{key}.Body", body).Value);
			Mod.GetLocalization($"Research.Notes.{key}.Gate", () => NodeText.Get($"Research.Notes.{key}.Gate", gate).Value);
			Mod.GetLocalization("Research.Names." + id.Replace('.', '_'), () => NodeText.Get($"Research.Notes.{key}.Name", name).Value);
		}

		private void Label(string id, string english) =>
			Mod.GetLocalization("Research.Names." + id.Replace('.', '_'), () => NodeText.Get("Research.Names." + id.Replace('.', '_'), english).Value);
	}
}
