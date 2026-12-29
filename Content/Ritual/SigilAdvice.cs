using System.Collections.Generic;
using System.Linq;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Research;
using Terraria;
using Terraria.ID;

namespace ArcaneResonance.Content.Ritual
{
	/// <summary>Only these two notes publish a fixed boss signature. Never probe a hidden roll for hints.</summary>
	internal readonly record struct SigilAdvice(RiteKind Kind, int Boss, Signature Signature)
	{
		internal static SigilAdvice? For(RiteKind kind)
		{
			int npc = kind switch {
				RiteKind.MirrorVeil => NPCID.EyeofCthulhu,
				RiteKind.MountainSeal => NPCID.KingSlime,
				_ => 0
			};
			if (npc == 0 || Signatures.Get(npc) is not { RandomPool: null } sig)
				return null;
			return new SigilAdvice(kind, npc, sig);
		}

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
				if (item.ModItem is SigilItemBase seal && Signatures.Match(revealed, seal.Data) >= Signatures.CounterMinimum)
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
			if (seal.Data.Residual || seal.Data.Core.IsEmpty)
				yield break;
			foreach (var (boss, clues, sig) in player.Research().Clues.Current()) {
				if (sig?.Form != seal.Data.Form || Signatures.Match(Revealed(sig, clues), seal.Data) < Signatures.CounterMinimum)
					continue;
				int type = ScanTargets.NpcType(boss);
				if (type == NPCID.KingSlime && seal is MountainSealSigil || type == NPCID.EyeofCthulhu && seal is MirrorVeilSigil)
					continue; // Already covered by the item's own timing advice.
				yield return Lang.GetNPCNameValue(type);
			}
		}

		internal string BossName => Lang.GetNPCNameValue(Boss);
		internal string Required => string.Join("·", Signature.Aspects.Select(id => AspectRegistry.Get(id).DisplayName.Value));

		internal bool Fits(SigilData data) => Signatures.Match(Signature, data) >= Signatures.CounterMinimum;

		internal bool Fits(CrystalData core) => Fits(new SigilData(core, RiteRecipes.Get(Kind).Form, false));

		// A spare crystal in a chest or one already inserted in the circle is not in the player's bag.
		internal CrystalData InBag(Player player)
		{
			for (int i = 0; i < Main.InventorySlotsTotal; i++) {
				Item item = player.inventory[i];
				if (!item.IsAir && item.ModItem is ArcaneCrystal crystal && Fits(crystal.Data))
					return crystal.Data;
			}
			return default;
		}

		internal string Window => RitualNet.Text(Kind == RiteKind.MirrorVeil ? "Rite.MirrorWindow" : "Rite.MountainWindow").Value;

		// A full sigil with the wrong aspects still has its own spell and may work on other bosses.
		internal (string Text, bool Matched) Quote(CrystalData core, bool residual)
		{
			if (residual) {
				string warning = RitualNet.Text("Rite.SigilResidual").Format(Window);
				return (Fits(core) ? warning : warning + " " + Unmatched, false);
			}
			return Fits(core) ? (RitualNet.Text("Rite.SigilMatch").Format(BossName), true)
				: (RitualNet.Text("Rite.SigilMismatch").Format(BossName, Required), false);
		}

		private string Unmatched => RitualNet.Text("Rite.SigilUnmatched").Format(BossName, Required);

		internal (string Text, bool Matched) UseHint(SigilData data)
		{
			if (data.Residual || data.Core.IsEmpty)
				return default;
			if (!Fits(data))
				return (Unmatched, false);
			return (RitualNet.Text(Kind == RiteKind.MirrorVeil ? "Rite.UseMirror" : "Rite.UseMountain")
				.Format(BossName, (int)(SigilSystem.CounterRange / 16)), true);
		}
	}
}
