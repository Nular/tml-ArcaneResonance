using System.Collections.Generic;
using System.IO;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Common.Aspects
{
	/// <summary>
	/// Aspect amounts, e.g. an item's aspects or a player's aspect points (魔素点).
	/// Saved by aspect name; sent over the network by id (ids match on every machine running the same mod build).
	/// </summary>
	public sealed class AspectList
	{
		private readonly Dictionary<int, int> amounts = new();

		public int this[int id] => amounts.TryGetValue(id, out int n) ? n : 0;

		public int Count => amounts.Count;

		public IEnumerable<KeyValuePair<int, int>> Entries => amounts;

		public AspectList Add(int id, int amount)
		{
			int n = this[id] + amount;
			if (n <= 0)
				amounts.Remove(id);
			else
				amounts[id] = n;
			return this;
		}

		public void Set(int id, int amount)
		{
			if (amount <= 0)
				amounts.Remove(id);
			else
				amounts[id] = amount;
		}

		/// <summary>Removes the amount only when there is enough; returns false and changes nothing otherwise.</summary>
		public bool TrySpend(int id, int amount)
		{
			if (amount < 0 || this[id] < amount)
				return false;
			Add(id, -amount);
			return true;
		}

		public void Clear() => amounts.Clear();

		public List<TagCompound> Save()
		{
			var list = new List<TagCompound>(amounts.Count);
			foreach ((int id, int n) in amounts)
				list.Add(new TagCompound { ["a"] = AspectRegistry.Get(id).Name, ["n"] = n });
			return list;
		}

		/// <summary>Unknown aspect names (removed content) are skipped and logged, not thrown.</summary>
		public void Load(IList<TagCompound> list)
		{
			amounts.Clear();
			if (list == null)
				return;
			foreach (TagCompound t in list) {
				string name = t.GetString("a");
				if (AspectRegistry.TryGet(name, out AspectDef def))
					Set(def.Id, this[def.Id] + t.GetInt("n"));
				else
					ModContent.GetInstance<ArcaneResonance>().Logger.Warn($"Unknown aspect '{name}' in save data, dropped.");
			}
		}

		public void Write(BinaryWriter w)
		{
			w.Write((byte)amounts.Count);
			foreach ((int id, int n) in amounts) {
				w.Write((byte)id);
				w.Write(n);
			}
		}

		public void Read(BinaryReader r)
		{
			amounts.Clear();
			int count = r.ReadByte();
			for (int i = 0; i < count; i++) {
				int id = r.ReadByte();
				int n = r.ReadInt32();
				if (id < AspectRegistry.Count)
					Set(id, n);
			}
		}
	}
}
