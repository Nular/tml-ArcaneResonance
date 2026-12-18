using System.Collections.Generic;
using System.Linq;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Content.Ritual;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Content.Research
{
	/// <summary>Empty scope holds fixed knowledge and unassigned legacy records. Only verified fixed
	/// aspects may be read from it. Character data can load before the world's signature roll arrives.</summary>
	internal sealed class ClueJournal
	{
		private readonly Dictionary<(string world, string boss, string aspect), byte> sources = new();
		private const byte Unknown = byte.MaxValue;

		internal void Clear() => sources.Clear();

		private static bool Fixed(Signature sig, int aspect) =>
			sig?.RandomPool is not { Length: > 0 } || sig.Aspects[0] == aspect;

		internal bool Add(string world, string boss, Signature sig, int aspect, byte source)
		{
			if (sig != null && !sig.Aspects.Contains(aspect))
				return false;
			bool shared = Fixed(sig, aspect);
			if (!shared && string.IsNullOrEmpty(world))
				return false;
			return sources.TryAdd((shared ? "" : world, boss, AspectRegistry.Get(aspect).Name), source);
		}

		internal List<int> Known(string world, string boss, Signature sig)
		{
			var known = new List<int>();
			if (sig == null) {
				foreach (var key in sources.Keys)
					if (key.boss == boss && key.world.Length == 0 && AspectRegistry.TryGet(key.aspect, out var a))
						known.Add(a.Id);
				return known;
			}
			foreach (int aspect in sig.Aspects) {
				bool shared = Fixed(sig, aspect);
				if ((shared || !string.IsNullOrEmpty(world)) &&
					sources.ContainsKey((shared ? "" : world, boss, AspectRegistry.Get(aspect).Name)))
					known.Add(aspect);
			}
			return known;
		}

		internal IEnumerable<(string boss, List<int> aspects, Signature sig)> Current()
		{
			string world = TrueNamePlayer.WorldKey;
			foreach (string boss in sources.Keys.Where(k => k.world.Length == 0 || k.world == world).Select(k => k.boss).Distinct()) {
				int type = ScanTargets.NpcType(boss);
				if (type <= 0)
					continue;
				Signature sig = Signatures.Get(type);
				var aspects = Known(world, boss, sig);
				if (aspects.Count > 0)
					yield return (boss, aspects, sig);
			}
		}

		internal IEnumerable<(string boss, string aspect)> Legacy()
		{
			foreach (var key in sources.Keys) {
				if (key.world.Length != 0)
					continue;
				int type = ScanTargets.NpcType(key.boss);
				Signature sig = type > 0 ? Signatures.Get(type) : null;
				if (type <= 0 || !AspectRegistry.TryGet(key.aspect, out var a) ||
					(sig != null && (!Fixed(sig, a.Id) || !sig.Aspects.Contains(a.Id))))
					yield return (key.boss, key.aspect);
			}
		}

		internal void Save(TagCompound t)
		{
			t["journal"] = sources.Select(k => new TagCompound {
				["world"] = k.Key.world, ["boss"] = k.Key.boss, ["a"] = k.Key.aspect, ["s"] = k.Value
			}).ToList();
		}

		internal void Load(TagCompound t)
		{
			Clear();
			foreach (TagCompound entry in t.GetList<TagCompound>("journal"))
				sources[(entry.GetString("world"), entry.GetString("boss"), entry.GetString("a"))] = entry.GetByte("s");
			// v1-v2 had no world id. Never assume the first world visited after migration owns the clue.
			foreach (TagCompound entry in t.GetList<TagCompound>("clues"))
				foreach (string a in entry.GetList<string>("aspects"))
					sources.TryAdd(("", entry.GetString("boss"), a), Unknown);
			foreach (TagCompound entry in t.GetList<TagCompound>("cluesrc")) {
				var key = ("", entry.GetString("boss"), entry.GetString("a"));
				if (sources.ContainsKey(key))
					sources[key] = entry.GetByte("s");
			}
		}
	}
}
