using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArcaneResonance.Common.Aura
{
	/// <summary>One aura node (灵气节点): a point in the world that raises the natural aura around it. Moved from Content.World in M2-2; fields and save format unchanged.</summary>
	public struct AuraNode
	{
		public short X, Y;      // tile
		public byte Aspect;     // base aspect id
		public short Strength;  // added to the Base of its cell; half to the 8 cells around

		public Vector2 World => new(X * 16 + 8, Y * 16 + 8);
	}

	public enum NodeLayer : byte
	{
		Surface,
		Underground,
		Underworld,
	}

	/// <summary>
	/// Read-only view of the nodes for every line (plan.md 2.2 #3). The list itself is owned by
	/// Content.World.AuraNodeSystem (generation, save, sync), which writes <see cref="Nodes"/>.
	/// </summary>
	public static class AuraNodes
	{
		/// <summary>Owned by AuraNodeSystem. Other code reads <see cref="All"/>.</summary>
		internal static readonly List<AuraNode> Nodes = new();

		public static IReadOnlyList<AuraNode> All => Nodes;

		/// <summary>The nearest node within range (world pixels).</summary>
		public static bool TryNearest(Vector2 world, float range, out AuraNode node)
		{
			node = default;
			bool found = false;
			float bestD = range * range;
			foreach (AuraNode n in Nodes) {
				float d = Vector2.DistanceSquared(n.World, world);
				if (d < bestD) {
					bestD = d;
					node = n;
					found = true;
				}
			}
			return found;
		}

		/// <summary>Underworld = the vanilla underworld layer (maxTilesY - 200 and below).</summary>
		public static NodeLayer LayerOf(AuraNode n)
		{
			if (n.Y >= Main.maxTilesY - 200)
				return NodeLayer.Underworld;
			return n.Y > Main.worldSurface ? NodeLayer.Underground : NodeLayer.Surface;
		}
	}
}
