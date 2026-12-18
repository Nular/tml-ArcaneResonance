using System;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Common.Save
{
	/// <summary>
	/// One save layout for every SaveData / SaveWorldData / TE / item (chosen-design 10.3, plan-review 6.3):
	/// each module writes its own sub-tag under a prefixed key, and that sub-tag always holds "ver".
	///
	///   tag["core.aura"] = { ver = 1, ...module fields... }
	///
	/// Key prefixes: "core." (Common), "a." (Research), "b." (Alchemy), "c." (Ritual).
	/// Items and tile entities hold one module, key "data".
	/// </summary>
	public static class ArcaneSave
	{
		public const string VersionKey = "ver";

		/// <summary>Writes a module sub-tag with its version.</summary>
		public static void Write(TagCompound tag, string module, int version, Action<TagCompound> write)
		{
			var sub = new TagCompound { [VersionKey] = version };
			write(sub);
			tag[module] = sub;
		}

		/// <summary>
		/// Reads a module sub-tag. Returns false (and reads nothing) when the module is absent or migration gives up.
		/// migrate(sub, fromVersion) rewrites an older sub-tag in place up to <paramref name="version"/>; return false to drop the data.
		/// A newer version than ours is read as far as possible and logged.
		/// legacyRoot: also accept a pre-module layout where the fields sit directly in tag (M1-0 saves); it is treated as version 1.
		/// </summary>
		public static bool Read(TagCompound tag, string module, int version, Action<TagCompound> read,
			Func<TagCompound, int, bool> migrate = null, bool legacyRoot = false)
		{
			TagCompound sub;
			if (tag.ContainsKey(module))
				sub = tag.GetCompound(module);
			else if (legacyRoot && tag.ContainsKey(VersionKey))
				sub = tag;
			else
				return false;

			int ver = sub.ContainsKey(VersionKey) ? sub.GetInt(VersionKey) : 0;
			if (ver > version)
				ModContent.GetInstance<ArcaneResonance>().Logger.Warn($"Save module '{module}' is version {ver}, newer than {version}; reading what is readable.");
			else if (ver < version) {
				if (migrate == null || !migrate(sub, ver)) {
					ModContent.GetInstance<ArcaneResonance>().Logger.Warn($"Save module '{module}' version {ver} could not be migrated to {version}; dropped.");
					return false;
				}
			}
			read(sub);
			return true;
		}
	}
}
