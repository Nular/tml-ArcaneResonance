namespace ArcaneResonance.Common.Aspects
{
	/// <summary>
	/// The synthesis tree table (design m3-systems.md 3.1-3.2): which two aspects combine into which product, its layer
	/// (1 = early game, 2 = pre-hardmode bosses, 3 = hardmode, 4 = post-Moon Lord, M4) and the opposite pairs (3.2.2).
	/// Ids 4-7 (生虚律乱) stay base aspects (<see cref="AspectDef.IsComposite"/> is false for them, design 3.1 #2): their
	/// recipe here is data for the research "合成" page, the codex tree page and DiscoveredAspects only, and never
	/// changes how <see cref="Signatures"/> or <see cref="Common.Data.CrystalData"/> read them.
	/// Layers 1-3 open by world progress (<see cref="IsLayerOpen"/>, design 3.2); layer 4 (Aether, id 17) opens after the Moon Lord (M4 T0 0-5);
	/// it is made only by fusing Light and Spirit.
	/// </summary>
	public sealed record AspectRecipe(string Product, int ParentA, int ParentB, int Layer);

	public static class AspectTree
	{
		/// <summary>14 recipes (design 3.2.1), in registration order. Layer-1/2 parents are ids (both roots already
		/// exist); layer-3/4 parents are composites that only exist by name at this point, so they are listed in
		/// <see cref="NamedRecipes"/> below and resolved to ids lazily, once every aspect is registered.</summary>
		public static readonly AspectRecipe[] Recipes = {
			// layer 1 (6): every pair of roots that has a recipe.
			new("Life", AspectRegistry.Water, AspectRegistry.Earth, 1),
			new("Void", AspectRegistry.Earth, AspectRegistry.Air, 1),
			new("Order", AspectRegistry.Fire, AspectRegistry.Air, 1),
			new("Chaos", AspectRegistry.Fire, AspectRegistry.Water, 1),
			new("Magma", AspectRegistry.Fire, AspectRegistry.Earth, 1),
			new("Mist", AspectRegistry.Water, AspectRegistry.Air, 1),
			// layer 2 (5)
			new("Growth", AspectRegistry.Life, AspectRegistry.Water, 2),
			new("Crystalline", AspectRegistry.Earth, AspectRegistry.Order, 2),
			new("Decay", AspectRegistry.Life, AspectRegistry.Void, 2),
			new("Storm", AspectRegistry.Air, AspectRegistry.Chaos, 2),
			new("Light", AspectRegistry.Fire, AspectRegistry.Order, 2),
		};

		/// <summary>Layer-3/4 recipes, named because their parents are composites (灵=腐+雾, 霜=晶构+水, 以太=光+灵 in M4).</summary>
		public static readonly (string product, string parentA, string parentB, int layer)[] NamedRecipes = {
			("Spirit", "Decay", "Mist", 3),
			("Frost", "Crystalline", "Water", 3),
			("Aether", "Light", "Spirit", 4), // M4 T0 0-5: registered in AspectRegistry.EnsureBase as id 17.
		};

		/// <summary>Opposite pairs (design 3.2.2): the root diagonal, plus each composite with both parents swapped for their opposite.</summary>
		public static readonly (string a, string b)[] Opposites = {
			("Fire", "Water"),
			("Earth", "Air"),
			("Magma", "Mist"),
			("Life", "Order"),
			("Chaos", "Void"),
		};

		/// <summary>
		/// Per-layer unlock (design 3.2's layer table). Layer 1 is always open (the "初音" note itself gates the
		/// synthesis page, design 7 节 S4). Layer 2 opens at any pre-hardmode boss, layer 3 at hardmode (design 3.2);
		/// M3 S3c opens these two for real once a ritual (design 5.7.2's 铁/铜/汞/银 tiers) needs their crystal to be
		/// farmable in the world (see Content/Alchemy/Crystals.cs). Layer 4 (Aether, id 17) opens after the Moon Lord (M4 T0 0-5);
		/// no world rule grows it, it is made only by fusing Light and Spirit.
		/// </summary>
		public static bool IsLayerOpen(int layer) => layer switch {
			1 => true,
			2 => Terraria.NPC.downedSlimeKing || Terraria.NPC.downedBoss1 || Terraria.NPC.downedBoss2 || Terraria.NPC.downedBoss3,
			3 => Terraria.Main.hardMode,
			4 => Terraria.NPC.downedMoonlord, // M4 T0 0-5: Aether (id 17) opens after the Moon Lord
			_ => false,
		};

		/// <summary>The recipe whose product is this aspect name, or null.</summary>
		public static AspectRecipe RecipeOf(string productName)
		{
			foreach (AspectRecipe r in Recipes)
				if (r.Product == productName)
					return r;
			foreach ((string product, string pa, string pb, int layer) in NamedRecipes)
				if (product == productName && AspectRegistry.TryGet(pa, out AspectDef da) && AspectRegistry.TryGet(pb, out AspectDef db))
					return new AspectRecipe(product, da.Id, db.Id, layer);
			return null;
		}

		/// <summary>The recipe for this unordered pair of aspect ids, or null when there is none (design 3.3 "没有反应").</summary>
		public static AspectRecipe RecipeFor(int a, int b)
		{
			foreach (AspectRecipe r in Recipes)
				if ((r.ParentA == a && r.ParentB == b) || (r.ParentA == b && r.ParentB == a))
					return r;
			foreach ((string product, string pa, string pb, int layer) in NamedRecipes) {
				if (!AspectRegistry.TryGet(pa, out AspectDef da) || !AspectRegistry.TryGet(pb, out AspectDef db))
					continue;
				if ((da.Id == a && db.Id == b) || (da.Id == b && db.Id == a))
					return new AspectRecipe(product, da.Id, db.Id, layer);
			}
			return null;
		}

		/// <summary>Layer of a registered aspect (0 for the 4 roots; -1 when it is not a tree product, e.g. none in M4).</summary>
		public static int LayerOf(int aspectId)
		{
			if (aspectId == AspectRegistry.Fire || aspectId == AspectRegistry.Water || aspectId == AspectRegistry.Earth || aspectId == AspectRegistry.Air)
				return 0;
			if (aspectId < 0 || aspectId >= AspectRegistry.Count)
				return -1;
			AspectRecipe r = RecipeOf(AspectRegistry.Get(aspectId).Name);
			return r?.Layer ?? -1;
		}

		/// <summary>True when a and b are one of the 5 opposite pairs (either order).</summary>
		public static bool AreOpposite(int a, int b)
		{
			if (a < 0 || b < 0 || a >= AspectRegistry.Count || b >= AspectRegistry.Count)
				return false;
			string na = AspectRegistry.Get(a).Name, nb = AspectRegistry.Get(b).Name;
			foreach ((string x, string y) in Opposites)
				if ((x == na && y == nb) || (x == nb && y == na))
					return true;
			return false;
		}
	}
}
