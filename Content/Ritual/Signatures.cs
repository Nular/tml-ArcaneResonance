using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Configs;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Save;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.Utilities;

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
		/// <summary>M3 S3 (design 5.7.3): 七曜阵, the craft rites' shared form (重装订, later the opening rites). Never carried by a sigil/ward.</summary>
		Qiyao,
	}

	/// <summary>What a sigil carries: the rite core's aspects, the diagram form, and whether it is a residual sigil (残印).</summary>
	public readonly struct SigilData
	{
		public readonly CrystalData Core;
		public readonly RiteForm Form;
		/// <summary>Built without the right time, site or core: base effect only, never a counter.</summary>
		public readonly bool Residual;

		public SigilData(CrystalData core, RiteForm form, bool residual)
		{
			Core = core;
			Form = form;
			Residual = residual;
		}

		public const int SaveVersion = 1;

		public TagCompound Save() => new() { ["ver"] = SaveVersion, ["core"] = Core.Save(), ["form"] = (byte)Form, ["residual"] = Residual };

		/// <summary>
		/// Reads any saved version (M1 review 4.4). ver 1 is the only one so far; a save without "ver" is read as 1.
		/// When the layout changes: bump <see cref="SaveVersion"/> and add a case to <see cref="Migrate"/>.
		/// </summary>
		public static SigilData Load(TagCompound t)
		{
			if (t == null)
				return default;
			t = Migrate(t, t.ContainsKey("ver") ? t.GetInt("ver") : 1);
			return new SigilData(CrystalData.Load(t.GetCompound("core")), (RiteForm)Math.Min(t.GetByte("form"), (byte)RiteForm.Summon), t.GetBool("residual"));
		}

		/// <summary>Rewrites an older layout into the current one. Nothing to do while SaveVersion is 1.</summary>
		private static TagCompound Migrate(TagCompound t, int fromVersion)
		{
			switch (fromVersion) {
				// case 1: (when SaveVersion becomes 2) fill the v2 fields from the v1 ones here, then fall through.
				default:
					return t;
			}
		}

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

	/// <summary>
	/// A boss's hidden aspect signature and the form that counters it (chosen-design 4.5 / 5.1).
	/// Aspects are base aspects; Aspects[0] is the fixed one (4.6).
	/// </summary>
	/// <param name="Line">The boss's line shown above its head when the counter lands (chosen-design 4.5).</param>
	/// <param name="RandomPool">
	/// Base aspects the per-world random part is drawn from (4.6). Null = the signature never changes (M1 tutorial bosses).
	/// </param>
	public sealed record Signature(int[] Aspects, RiteForm Form, int CounterBuff, int BaseTicks, LocalizedText Line, int[] RandomPool = null);

	/// <summary>
	/// Boss signatures, registered by each line from its ModSystem.OnModLoad (plan.md 2.2 #11):
	///   Signatures.Register(NPCID.WallofFlesh, new Signature(new[] { Fire, Earth, Order }, RiteForm.Anchor, buff, 25 * 60, line, pool));
	/// OnModLoad runs before any NPC is set up, so GlobalNPC.AppliesToEntity may call <see cref="Has"/>.
	/// Per-world random part (config RandomSignatures): <see cref="SignatureWorld"/>, saved as c.signatures v1.
	/// </summary>
	public static class Signatures
	{
		internal const int CounterMinimum = 2;

		private static readonly Dictionary<int, Signature> table = new();
		private static readonly Dictionary<int, Signature> rolledCache = new();

		public static void Register(int npcType, Signature sig)
		{
			if (sig == null || sig.Aspects == null || sig.Aspects.Length == 0)
				throw new ArgumentException($"Signature for NPC {npcType} has no aspects.");
			if (table.ContainsKey(npcType)) {
				if (!stubs.Remove(npcType)) // a stub (RegisterStub) is replaced by the real one, whichever registers first
					throw new InvalidOperationException($"Signature for NPC {npcType} registered twice.");
			}
			table[npcType] = sig;
		}

		private static readonly HashSet<int> stubs = new();

		/// <summary>
		/// M4 T0: a placeholder signature, so a mechanism that needs one (the pillar counter, <see cref="SigilSystem.TryApplyPillar"/>) can be tested before its
		/// group has written the real one. Does nothing when the NPC already has a signature; a later <see cref="Register"/> for the same NPC replaces it
		/// instead of throwing. The group that owns the NPC just calls Register as usual.
		/// </summary>
		public static void RegisterStub(int npcType, Signature sig)
		{
			if (table.ContainsKey(npcType))
				return;
			Register(npcType, sig);
			stubs.Add(npcType);
		}

		/// <summary>M1 bosses. Fixed signatures (no random pool): their notes and the M1 hand tests name the aspects.</summary>
		internal static void RegisterM1(Mod mod)
		{
			Register(NPCID.EyeofCthulhu, new Signature(new[] { AspectRegistry.Order, AspectRegistry.Fire }, RiteForm.Mirror,
				ModContent.BuffType<MirrorGlareDebuff>(), 15 * 60, mod.GetLocalization("Ritual.MirrorVeil.CounterLine")));
			Register(NPCID.KingSlime, new Signature(new[] { AspectRegistry.Earth, AspectRegistry.Water }, RiteForm.Domain,
				ModContent.BuffType<MountainPressDebuff>(), 20 * 60, mod.GetLocalization("Ritual.MountainSeal.CounterLine")));
		}

		internal static void Unload()
		{
			table.Clear();
			stubs.Clear();
			rolledCache.Clear();
		}

		public static bool Has(int npcType) => table.ContainsKey(npcType);

		internal static IEnumerable<KeyValuePair<int, Signature>> Registered => table;

		/// <summary>The signature as it is in this world (random part applied when the config is on), or null.</summary>
		public static Signature Get(int npcType)
		{
			if (!table.TryGetValue(npcType, out Signature sig))
				return null;
			if (!ArcaneServerConfig.Instance.RandomSignatures || !SignatureWorld.Rolled.TryGetValue(npcType, out int[] rolled))
				return sig;
			if (!rolledCache.TryGetValue(npcType, out Signature cached) || !cached.Aspects.SequenceEqual(rolled)) {
				cached = sig with { Aspects = rolled };
				rolledCache[npcType] = cached;
			}
			return cached;
		}

		internal static void ClearRolledCache() => rolledCache.Clear();

		/// <summary>
		/// Aspects in common, or 0 when the form differs or the sigil is residual (chosen-design 4.5: needs 2+ and the form).
		/// The crystal's composites are split into their base aspects first (熔 = 火 + 土), so a Magma·Order core matches
		/// all three of 火·土·律 (plan.md 3.2). CrystalData.Has / CountMatches stay as they are (book core rules use them).
		/// M3 S4 (design 3.3 "签名匹配"): a crystal counts at most 3 base aspects (parent A's expansion first, then
		/// parent B's), so a 3-layer composite such as 灵 (腐+雾 -> 生·虚·水·风) cannot become a universal core. M2 crystals
		/// never reached 4 bases this way (design 3.6), so this cap changes nothing for them.
		/// </summary>
		public static int Match(Signature sig, SigilData sigil)
		{
			if (sig == null || sigil.Residual || sigil.Form != sig.Form || sigil.Core.IsEmpty)
				return 0;
			var bases = new List<int>(3);
			if (sigil.Core.IsStarCore) {
				// M4 T0 0-4: a star core carries three base aspects already, nothing to expand (m4-systems 4.2).
				bases.Add(sigil.Core.AspectA);
				bases.Add(sigil.Core.AspectB);
				bases.Add(sigil.Core.AspectC);
			}
			else {
				AddBase(sigil.Core.AspectA, bases);
				AddBase(sigil.Core.AspectB, bases);
			}
			int n = 0;
			foreach (int a in sig.Aspects)
				if (a >= 0 && a < AspectRegistry.BaseCount && bases.Contains(a))
					n++;
			return n;
		}

		private static void AddBase(int aspect, List<int> bases)
		{
			if (bases.Count >= 3 || aspect == AspectRegistry.None || aspect < 0 || aspect >= AspectRegistry.Count)
				return;
			AspectDef def = AspectRegistry.Get(aspect);
			if (def.IsComposite) {
				AddBase(def.ParentA, bases);
				if (bases.Count < 3)
					AddBase(def.ParentB, bases);
			}
			else if (aspect < AspectRegistry.BaseCount && !bases.Contains(aspect))
				bases.Add(aspect);
		}
	}

	/// <summary>
	/// Per-world random part of the signatures (chosen-design 4.6): Aspects[0] stays, the rest are drawn from the
	/// signature's RandomPool with the world seed. Server rolls on the first world tick for every registered signature
	/// that has a pool and no saved roll yet; the result is saved (c.signatures v1, by NPC name) and sent with WorldData.
	/// </summary>
	public sealed class SignatureWorld : ModSystem
	{
		public const int SaveVersion = 1;

		internal static readonly Dictionary<int, int[]> Rolled = new();
		private static bool checkedThisWorld;

		public override void ClearWorld()
		{
			Rolled.Clear();
			checkedThisWorld = false;
			Signatures.ClearRolledCache();
		}

		private static string NpcKey(int type) => type < NPCID.Count ? NPCID.Search.GetName(type) : NPCLoader.GetNPC(type)?.FullName ?? type.ToString();

		public override void SaveWorldData(TagCompound tag)
		{
			if (Rolled.Count == 0)
				return;
			ArcaneSave.Write(tag, "c.signatures", SaveVersion, t => {
				t["list"] = Rolled.Select(kv => new TagCompound {
					["npc"] = NpcKey(kv.Key),
					["aspects"] = kv.Value.Select(a => AspectRegistry.Get(a).Name).ToList(),
				}).ToList();
			});
		}

		public override void LoadWorldData(TagCompound tag)
		{
			ArcaneSave.Read(tag, "c.signatures", SaveVersion, t => {
				var byKey = Signatures.Registered.ToDictionary(kv => NpcKey(kv.Key), kv => kv.Key);
				foreach (TagCompound e in t.GetList<TagCompound>("list")) {
					if (!byKey.TryGetValue(e.GetString("npc"), out int type))
						continue; // boss of a mod that is no longer loaded
					var aspects = new List<int>();
					foreach (string name in e.GetList<string>("aspects"))
						if (AspectRegistry.TryGet(name, out AspectDef def) && !def.IsComposite)
							aspects.Add(def.Id);
					if (aspects.Count > 0)
						Rolled[type] = aspects.ToArray();
				}
			});
		}

		public override void PreUpdateWorld()
		{
			// Server / single player, once per world load.
			if (checkedThisWorld)
				return;
			checkedThisWorld = true;
			bool changed = false;
			int seed = Main.ActiveWorldFileData?.Seed ?? 0;
			foreach (var kv in Signatures.Registered) {
				Signature sig = kv.Value;
				if (sig.RandomPool == null || sig.RandomPool.Length == 0 || Rolled.ContainsKey(kv.Key))
					continue;
				var rand = new UnifiedRandom(seed ^ StableHash(NpcKey(kv.Key)));
				var pool = sig.RandomPool.Where(a => a != sig.Aspects[0]).Distinct().ToList();
				var result = new List<int> { sig.Aspects[0] };
				for (int i = 1; i < sig.Aspects.Length && pool.Count > 0; i++) {
					int pick = rand.Next(pool.Count);
					result.Add(pool[pick]);
					pool.RemoveAt(pick);
				}
				Rolled[kv.Key] = result.ToArray();
				changed = true;
			}
			if (changed) {
				Signatures.ClearRolledCache();
				if (Main.netMode == NetmodeID.Server)
					NetMessage.SendData(MessageID.WorldData);
			}
		}

		/// <summary>FNV-1a; string.GetHashCode is randomised per process, this is the same on every run.</summary>
		private static int StableHash(string s)
		{
			uint h = 2166136261;
			foreach (char c in s)
				h = (h ^ c) * 16777619;
			return (int)h;
		}

		public override void NetSend(BinaryWriter writer)
		{
			writer.Write((byte)Math.Min(Rolled.Count, 255));
			int n = 0;
			foreach (var kv in Rolled) {
				if (n++ >= 255)
					break;
				writer.Write(kv.Key);
				writer.Write((byte)kv.Value.Length);
				foreach (int a in kv.Value)
					writer.Write((byte)a);
			}
		}

		public override void NetReceive(BinaryReader reader)
		{
			Rolled.Clear();
			int count = reader.ReadByte();
			for (int i = 0; i < count; i++) {
				int type = reader.ReadInt32();
				int len = Math.Min((int)reader.ReadByte(), 3);
				var aspects = new int[len];
				for (int k = 0; k < len; k++)
					aspects[k] = Math.Min((int)reader.ReadByte(), AspectRegistry.BaseCount - 1);
				if (len > 0)
					Rolled[type] = aspects;
			}
			Signatures.ClearRolledCache();
		}
	}
}
