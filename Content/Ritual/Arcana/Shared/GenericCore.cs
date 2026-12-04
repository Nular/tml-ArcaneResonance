using System.Collections.Generic;
using ArcaneResonance.Common.Data;

namespace ArcaneResonance.Content.Ritual.Arcana.Shared
{
	/// <summary>
	/// The core rule every generic arcanum shares (M4 T0 0-17, plan-review M5): a generic arcanum (通用领域 / 封锁 / 镜像 / 锚定 / 唤引) has no signature and is the
	/// catch-all of its pedestal, so its core must be one that no signature rite on that pedestal wants. It was written inline in DomainRite.CoreOk (M3 T4-b);
	/// it lives here now so each generic arcanum calls it and none has to wait for another to be merged.
	///   core is not empty and tier 2 or more;
	///   no registered signature of this form is matched by the core in 2 or more aspects (the way the sigil is matched, <see cref="Signatures.Match"/>);
	///   no other recipe on the same pedestal part accepts the core with its own CoreOk. Fallback recipes (the generic ones) are skipped, so they do not refuse each other.
	/// It runs at rite checks and in the selection, after every recipe is registered, on the server and on clients.
	/// A generic arcanum registers with <see cref="RiteRecipe.Fallback"/> = true, so it only wins when nothing else is left.
	/// </summary>
	public static class GenericCore
	{
		/// <summary>The core passes for the generic arcanum of <paramref name="form"/> that stands on <paramref name="part"/>.</summary>
		public static bool GenericCoreOk(CrystalData core, RiteForm form, RitePartKind part)
		{
			if (core.IsEmpty || core.Tier < 2)
				return false;
			var asForm = new SigilData(core, form, false);
			foreach (KeyValuePair<int, Signature> kv in Signatures.Registered)
				if (kv.Value.Form == form && Signatures.Match(Signatures.Get(kv.Key), asForm) >= 2)
					return false;
			foreach (RiteRecipe r in RiteRecipes.All)
				if (!r.Fallback && r.Part == part && r.CoreOk != null && r.CoreOk(core))
					return false;
			return true;
		}

		/// <summary>The same, for the core placed in a rite core.</summary>
		public static bool GenericCoreOk(RiteCoreTE te, RiteForm form, RitePartKind part) => te != null && GenericCoreOk(te.Core, form, part);
	}
}
