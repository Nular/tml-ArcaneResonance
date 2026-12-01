using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Research;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Research
{
	/// <summary>
	/// M2-2: the signature clue store over M1's <see cref="ResearchPlayer.Clues"/> (strings in the save, ints in the API).
	/// shortcut: the source is not recorded yet; A1 may extend this in R2.
	/// </summary>
	public sealed class SignatureClueStore : ModSystem, ISignatureClueStore
	{
		public override void OnModLoad() => SignatureClues.SetStore(this);

		public bool Reveal(Player player, int npcType, int aspect, ClueSource src) => player.Research().AddClue(npcType, aspect);

		public IReadOnlyCollection<int> Known(Player player, int npcType)
		{
			var result = new List<int>();
			if (!player.Research().Clues.TryGetValue(ScanTargets.NpcKey(npcType), out HashSet<string> set))
				return result;
			foreach (string name in set)
				if (AspectRegistry.TryGet(name, out AspectDef def))
					result.Add(def.Id);
			return result;
		}
	}
}
