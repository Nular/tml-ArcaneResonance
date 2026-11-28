using System;
using System.Collections.Generic;
using System.IO;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Content.Ritual
{
	/// <summary>The "shape" of a rite diagram and its sigil (chosen-design 4.3).</summary>
	public enum RiteForm : byte
	{
		Burst,
		Domain,
		Seal,
		Mirror,
		Anchor,
		Summon,
	}

	/// <summary>What a sigil carries: the rite core's aspects, the diagram form, and whether it is a residual sigil (残印).</summary>
	public readonly struct SigilData
	{
		public readonly CrystalData Core;
		public readonly RiteForm Form;
		/// <summary>Built without the right time or site: base effect only, never a counter.</summary>
		public readonly bool Residual;

		public SigilData(CrystalData core, RiteForm form, bool residual)
		{
			Core = core;
			Form = form;
			Residual = residual;
		}

		public TagCompound Save() => new() { ["ver"] = 1, ["core"] = Core.Save(), ["form"] = (byte)Form, ["residual"] = Residual };

		public static SigilData Load(TagCompound t) =>
			t == null ? default : new SigilData(CrystalData.Load(t.GetCompound("core")), (RiteForm)Math.Min(t.GetByte("form"), (byte)RiteForm.Summon), t.GetBool("residual"));

		public void Write(BinaryWriter w)
		{
			w.Write((byte)Form);
			Core.Write(w);
			w.Write(Residual);
		}

		public static SigilData Read(BinaryReader r)
		{
			byte form = r.ReadByte();
			CrystalData core = CrystalData.Read(r);
			bool residual = r.ReadBoolean();
			return new SigilData(core, (RiteForm)Math.Min(form, (byte)RiteForm.Summon), residual);
		}
	}

	/// <summary>A boss's hidden aspect signature and the form that counters it (chosen-design 4.5 / 5.1).</summary>
	/// <param name="Line">The boss's line shown above its head when the counter lands (chosen-design 4.5).</param>
	public sealed record Signature(int[] Aspects, RiteForm Form, int CounterBuff, int BaseTicks, LocalizedText Line);

	/// <summary>
	/// Boss signatures (chosen-design 5.1): Eye of Cthulhu (律·火, mirror form, 15 s), King Slime (土·水, domain form, 20 s).
	/// shortcut: fixed default signature; the per-world random part (config RandomSignatures) is not done yet.
	/// </summary>
	public static class Signatures
	{
		private static readonly Dictionary<int, Signature> table = new();

		internal static void Load(Mod mod)
		{
			table[NPCID.EyeofCthulhu] = new Signature(new[] { AspectRegistry.Order, AspectRegistry.Fire }, RiteForm.Mirror,
				ModContent.BuffType<MirrorGlareDebuff>(), 15 * 60, mod.GetLocalization("Ritual.MirrorVeil.CounterLine"));
			table[NPCID.KingSlime] = new Signature(new[] { AspectRegistry.Earth, AspectRegistry.Water }, RiteForm.Domain,
				ModContent.BuffType<MountainPressDebuff>(), 20 * 60, mod.GetLocalization("Ritual.MountainSeal.CounterLine"));
		}

		internal static void Unload() => table.Clear();

		public static Signature Get(int npcType) => table.TryGetValue(npcType, out Signature s) ? s : null;

		/// <summary>Aspects in common, or 0 when the form differs or the sigil is residual (chosen-design 4.5: needs 2+ and the form).</summary>
		public static int Match(Signature sig, SigilData sigil)
		{
			if (sig == null || sigil.Residual || sigil.Form != sig.Form)
				return 0;
			return sigil.Core.CountMatches(sig.Aspects);
		}
	}
}
