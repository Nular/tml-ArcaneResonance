using System.Linq;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Content.Alchemy;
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
