using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria.ModLoader;

namespace ArcaneResonance.Common.Aspects
{
	/// <summary>
	/// The aspect table. The 8 base aspects (candidates.md section 1) are fixed constants.
	/// Composites are registered by name from any ModSystem.OnModLoad and are frozen in PostSetupContent.
	/// </summary>
	public static class AspectRegistry
	{
		// Base aspects: 火 水 土 风 生 虚 律 混. Their ids never change.
		public const int Fire = 0;
		public const int Water = 1;
		public const int Earth = 2;
		public const int Air = 3;
		public const int Life = 4;
		public const int Void = 5;
		public const int Order = 6;
		public const int Chaos = 7;
		public const int BaseCount = 8;

		/// <summary>Value used for "no aspect" in byte-sized storage such as the aura tendency layer.</summary>
		public const byte None = byte.MaxValue;

		private static readonly List<AspectDef> all = new();
		private static readonly Dictionary<string, AspectDef> byName = new(StringComparer.Ordinal);
		private static readonly Dictionary<(int, int), AspectDef> byParents = new();
		private static bool frozen;

		public static int Count
		{
			get { EnsureBase(); return all.Count; }
		}

		public static IReadOnlyList<AspectDef> All
		{
			get { EnsureBase(); return all; }
		}

		public static AspectDef Get(int id)
		{
			EnsureBase();
			return all[id];
		}

		public static bool TryGet(string name, out AspectDef def)
		{
			EnsureBase();
			return byName.TryGetValue(name, out def);
		}

		/// <summary>The composite made of a and b (order does not matter), or null.</summary>
		public static AspectDef Combine(int a, int b)
		{
			EnsureBase();
			return byParents.TryGetValue(Key(a, b), out AspectDef def) ? def : null;
		}

		/// <summary>
		/// Registers a composite of two existing aspects. Call from ModSystem.OnModLoad.
		/// Returns the existing entry when the same name is registered again with the same parents.
		/// </summary>
		public static AspectDef RegisterComposite(string name, int parentA, int parentB, Color color, bool glows)
		{
			EnsureBase();
			if (frozen)
				throw new InvalidOperationException($"Aspect '{name}' registered after PostSetupContent.");
			if (parentA == parentB || parentA < 0 || parentB < 0 || parentA >= all.Count || parentB >= all.Count)
				throw new ArgumentException($"Aspect '{name}': bad parents {parentA}, {parentB}.");
			if (byName.TryGetValue(name, out AspectDef existing)) {
				if (Key(existing.ParentA, existing.ParentB) == Key(parentA, parentB))
					return existing;
				throw new ArgumentException($"Aspect name '{name}' already used.");
			}
			if (byParents.ContainsKey(Key(parentA, parentB)))
				throw new ArgumentException($"Aspect '{name}': parents already form '{byParents[Key(parentA, parentB)].Name}'.");

			var def = new AspectDef(name, color, glows, parentA, parentB);
			Add(def);
			byParents[Key(parentA, parentB)] = def;
			return def;
		}

		/// <summary>Adds the 8 base aspects and the built-in composites on first use, whatever the load order.</summary>
		private static void EnsureBase()
		{
			if (all.Count > 0)
				return;

			// Glows follows chosen-design 6.3: fire / arcane / light glow, earth / water / plant / wind are lit.
			Add(new AspectDef("Fire", new Color(255, 128, 48), glows: true));
			Add(new AspectDef("Water", new Color(64, 150, 255), glows: false));
			Add(new AspectDef("Earth", new Color(170, 120, 70), glows: false));
			Add(new AspectDef("Air", new Color(170, 235, 210), glows: false));
			Add(new AspectDef("Life", new Color(110, 220, 90), glows: false));
			Add(new AspectDef("Void", new Color(150, 90, 255), glows: true));
			Add(new AspectDef("Order", new Color(255, 214, 120), glows: true));
			Add(new AspectDef("Chaos", new Color(255, 70, 170), glows: true));

			// Built-in composites from the glossary: 火+土=熔, 生+水=育.
			RegisterComposite("Magma", Fire, Earth, new Color(255, 96, 40), glows: true);
			RegisterComposite("Growth", Life, Water, new Color(90, 210, 170), glows: false);

			// M3 S4 (design 3.2.1): layer 1 composite not already covered above, then layer 2, then layer 3.
			// Ids 10-16, registered in this order so every parent exists before its child (Spirit needs Decay+Mist; Frost needs Crystalline+Water).
			RegisterComposite("Mist", Water, Air, new Color(200, 220, 230), glows: false);
			RegisterComposite("Crystalline", Earth, Order, new Color(210, 235, 235), glows: true);
			RegisterComposite("Decay", Life, Void, new Color(130, 110, 140), glows: false);
			RegisterComposite("Storm", Air, Chaos, new Color(120, 140, 190), glows: true);
			RegisterComposite("Light", Fire, Order, new Color(255, 230, 150), glows: true);
			RegisterComposite("Spirit", byName["Decay"].Id, byName["Mist"].Id, new Color(190, 170, 220), glows: true);
			RegisterComposite("Frost", byName["Crystalline"].Id, Water, new Color(190, 220, 235), glows: false);

			// M4 T0 0-5 (m4-systems 5.1): layer 4, id 17 (= the 18th frame of Aspects.png). Light + Spirit; AspectTree.IsLayerOpen(4) opens it after the Moon Lord.
			// Any signature that uses it expands it like the others: AddBase takes the first 3 bases (Fire, Order, Life).
			RegisterComposite("Aether", byName["Light"].Id, byName["Spirit"].Id, new Color(236, 238, 255), glows: true);
		}

		private static void Add(AspectDef def)
		{
			def.Id = all.Count;
			def.DisplayName = ModContent.GetInstance<ArcaneResonance>().GetLocalization($"Aspects.{def.Name}.DisplayName", () => def.Name);
			all.Add(def);
			byName[def.Name] = def;
		}

		private static (int, int) Key(int a, int b) => a < b ? (a, b) : (b, a);

		internal static void Freeze()
		{
			EnsureBase();
			frozen = true;
		}

		internal static void Unload()
		{
			all.Clear();
			byName.Clear();
			byParents.Clear();
			frozen = false;
		}
	}
}
