using System.Linq;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Configs;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Potions2;
using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Anchor;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.World.NodeMove
{
	/// <summary>
	/// 立枢 (M4 T2-D, m4-systems 7.2, RiteKind 90): raises a new node at the core. Registered here:
	///   diagram part  镇渊铁桩 (the anchor form's pedestal, read only; registered by the abyss nail), 2 per side, 4 chalk marks;
	///   core          a crystal of tier 3 or more, any aspects, that does not hold 熔 (the 熔 crystal belongs to the abyss nail, the matrix stub of T0 says the same);
	///                 it is used up, and the node takes the crystal's first aspect;
	///   offerings     5 lunar bars, 2 ley stakes, 1 order draught (shortcut: the design says "the draught of that aspect", but a recipe's offerings cannot
	///                 depend on the core, and no draught exists for every aspect; one fixed draught stands in until RiteRecipe.Offerings can read the core);
	///   time / site   any time / no other node within 60 tiles of the core; 90 s; a wrong site blocks the start (no residue);
	///   gate          the Moon Lord is down, research note 「立枢」 (C.M4n.Note.Create); server config AllowWorldChanges;
	///   output        a node of 60% (rounded down) of the average strength of all nodes; at most 12 per world, at most 120 nodes in all.
	/// Who counts, who syncs: the server (or single player) runs the rite, adds the node (AuraNodeSystem.AddNode, which syncs the world data), counts it in
	/// <see cref="NodeTokenSystem"/> and tells the clients for the effect. The client-side checks only read the node list.
	/// </summary>
	public sealed class NodeCreateRite : ModSystem
	{
		public const int BuildTicks = 90 * 60;
		public const float StrengthShare = 0.6f;

		public static int MagmaId => AspectRegistry.TryGet("Magma", out AspectDef def) ? def.Id : AspectRegistry.None;

		/// <summary>The core is a tier 3 crystal or better without 熔 (the star core counts: it is a tier 3 crystal and its first slot is an aspect like any other).</summary>
		public static bool CoreOk(CrystalData core) => !core.IsEmpty && core.Tier >= 3 && !core.Has(MagmaId);

		public override void OnModLoad()
		{
			RiteRecipes.Register(new RiteRecipe {
				Kind = RiteKind.NodeCreate,
				Key = "NodeCreate",
				Research = new[] { ResearchIds.DiagramAnchor, NodeIds.RiteCreate },
				Form = RiteForm.Anchor,
				PedestalTile = ModContent.TileType<AnchorPileTile>,
				Part = RitePartKind.AnchorPile,
				PedestalItem = ModContent.ItemType<AnchorPileItem>,
				MinPerSide = 2,
				MinChalk = 4,
				NeedsCore = true,
				CoreOk = CoreOk,
				ResidualAllowed = false,
				Output = RiteOutput.Effect,
				Offerings = () => new (int, int)[] { (ItemID.LunarBar, 5), (ModContent.ItemType<LeyStakeItem>(), 2), (ModContent.ItemType<OrderDraught>(), 1) },
				Time = () => true,
				Site = te => AuraNodeSystem.IsFree(te.Position.X, te.Position.Y, NodeRules.Spacing),
				DurationTicks = BuildTicks,
				Aspect = AspectRegistry.Earth,
				ExtraBlock = Block,
				Refusal = te => CoreOk(te.Core) ? null : NodeText.Get("Refusal.CreateCore",
					"Raising a node takes a crystal of tier 3 or more that holds no Magma. What lies in the core now: {0}.").Format(te.Core.AspectText),
				Complete = Complete,
			});
		}

		public override void SetStaticDefaults()
		{
			Mod.GetLocalization("Ritual.Recipes.NodeCreate.Name", () => NodeText.Get("Recipes.NodeCreate.Name", "Raise a Node").Value);
			Mod.GetLocalization("Ritual.Recipes.NodeCreate.Success", () => NodeText.Get("Recipes.NodeCreate.Success", "The crystal gives way. A new node opens above the core.").Value);
		}

		private static RiteBlock Block(int starter)
		{
			var cfg = ArcaneServerConfig.Instance;
			if (!cfg.AllowWorldChanges)
				return RiteBlock.Disabled;
			if (!NPC.downedMoonlord)
				return RiteBlock.StageLocked;
			// Only the server (or single player) counts the nodes made; a client always sees 0 here and the server answers for it.
			if (NodeTokenSystem.Created >= NodeTokenSystem.MaxCreated || AuraNodeSystem.Nodes.Count + NodeTokenSystem.PendingCount >= AuraNodeSystem.MaxNodes)
				return RiteBlock.WrongConditions;
			return RiteBlock.None;
		}

		/// <summary>60% of the average strength of every node, rounded down (a world without nodes gives the generation's lowest value, 150).</summary>
		public static short NewStrength()
		{
			int count = AuraNodeSystem.Nodes.Count;
			if (count == 0)
				return (short)(150 * StrengthShare);
			return (short)(int)(AuraNodeSystem.Nodes.Sum(n => (int)n.Strength) / (float)count * StrengthShare);
		}

		private static void Complete(RiteCoreTE te, Player starter, bool residual)
		{
			byte aspect = te.Core.AspectA;
			short strength = NewStrength();
			// M5 T6 (t5a S4): Block only runs when the rite starts; two cores started together at 11 made nodes could both finish, so check the world's limit again here.
			bool full = NodeTokenSystem.Created >= NodeTokenSystem.MaxCreated;
			if (full || !AuraNodeSystem.AddNode(te.Position.X, te.Position.Y, aspect, strength, NodeRules.Spacing)) {
				// Something raised a node here, or the cap filled, while the rite ran: give the offerings back and keep the crystal in the core.
				if (starter != null && starter.active)
					RiteDiagram.Refund(starter, RiteRecipes.Get(RiteKind.NodeCreate), 1f);
				return;
			}
			NodeTokenSystem.NoteCreated();
			te.Core = default; // the crystal is used up
			NodeNet.Notify(-1, NodeNet.NoticeCreated, NodeRefusal.Ok, te.Position.X, te.Position.Y, aspect, 0);
		}
	}
}
