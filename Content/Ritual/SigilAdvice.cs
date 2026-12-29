using System.Collections.Generic;
using System.Linq;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Research;
using Terraria;

namespace ArcaneResonance.Content.Ritual
{
	/// <summary>Optional discoveries use a player's actual clues, never a recipe's intended opponent.</summary>
	internal static class SigilAdvice
	{
		// A two-aspect match is enough even on a three-aspect signature. Test only the clues
		// actually learned here, or a recommendation could give away the world's remaining roll.
		internal static Signature Revealed(Signature sig, IReadOnlyCollection<int> clues)
		{
			if (sig == null || clues.Count < Signatures.CounterMinimum)
				return null;
			return sig with { Aspects = sig.Aspects.Intersect(clues).ToArray() };
		}

		internal static Item FindMatch(Player player, Signature revealed)
		{
			if (revealed == null)
				return null;
			Item crystal = null;
			for (int i = 0; i < Main.InventorySlotsTotal; i++) {
				var item = player.inventory[i];
				if (item.IsAir)
					continue;
				if (item.ModItem is SigilItemBase { CanResonate: true } seal && Signatures.Match(revealed, seal.Data) >= Signatures.CounterMinimum)
					return item;
				if (crystal == null && item.ModItem is ArcaneCrystal c &&
					Signatures.Match(revealed, new SigilData(c.Data, revealed.Form, false)) >= Signatures.CounterMinimum)
					crystal = item;
			}
			return crystal;
		}

		internal static string BagHint(Player player, Signature sig, IReadOnlyCollection<int> clues)
		{
			Item item = FindMatch(player, Revealed(sig, clues));
			return item?.ModItem switch {
				SigilItemBase seal => RitualNet.Text("Rite.BagSigil").Format(item.Name, seal.Data.Core.AspectText),
				ArcaneCrystal c => RitualNet.Text("Rite.BagCrystal").Format(c.Data.AspectText, RitualNet.Text("Rite.Forms." + sig.Form).Value),
				_ => null
			};
		}

		internal static IEnumerable<string> OtherTargets(Player player, SigilItemBase seal)
		{
			if (!seal.CanResonate || seal.Data.Residual || seal.Data.Core.IsEmpty)
				yield break;
			foreach (var (boss, clues, sig) in player.Research().Clues.Current()) {
				if (sig?.Form != seal.Data.Form || Signatures.Match(Revealed(sig, clues), seal.Data) < Signatures.CounterMinimum)
					continue;
				int type = ScanTargets.NpcType(boss);
				yield return Lang.GetNPCNameValue(type);
			}
		}
	}
}
