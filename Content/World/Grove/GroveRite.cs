using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Configs;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Purify;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.World.Grove
{
	/// <summary>
	/// Research ids of the grove (prefix C.M3g., reserved in T0). Never rename a shipped id (saves keep them).
	/// The note "林地之种" needs the purity note first (its rite shares the purification pedestal) and hardmode (Wall of Flesh down).
	/// </summary>
	public sealed class GroveResearch : ModSystem
	{
		public const string NoteGrove = "C.M3g.Note.Grove";
		public const string RiteGrove = "C.M3g.RiteGrove";

		public static readonly string[] All = { NoteGrove, RiteGrove };

		private static int C(int q, int r) => HexBoard.Index(q, r);

		public override void OnModLoad()
		{
			ResearchIds.RegisterM2(All);
			// Board: life (-3,1), water (0,-3), earth (3,0), cells (0,0) and (1,0) blocked. Water and earth are the parents of life, so a chain
			// of life hexes joins all three: (-2,0), (-1,-1), (0,-2) reach the water anchor, then (1,-2), (2,-2), (2,-1), (2,0) reach the earth
			// anchor (checked by hand against HexBoard.Related / AspectTree; ResearchData.Validate also proves the anchors are not cut off).
			ResearchData.RegisterNote(new ResearchNote(
				NoteGrove, "Grove",
				new[] { (AspectRegistry.Life, 4), (AspectRegistry.Earth, 3), (AspectRegistry.Water, 3) },
				new string[0],
				new[] { A1ResearchIds.NotePurity },
				new[] { (C(-3, 1), AspectRegistry.Life), (C(0, -3), AspectRegistry.Water), (C(3, 0), AspectRegistry.Earth) },
				new[] { C(0, 0), C(1, 0) },
				() => Main.hardMode,
				"Notes.Grove.Gate") { Tier = 2 });
			ResearchData.RegisterUnlock(NoteGrove, RiteGrove);
		}

		public override void SetStaticDefaults()
		{
			// ResearchText reads Research.{key}; registering the key first fixes the English default (the Chinese text is the integrator's, see the report).
			Mod.GetLocalization("Research.Notes.Grove.Name", () => "The Grove Seed");
			Mod.GetLocalization("Research.Notes.Grove.Body", () => "Ground that is asked to stay green will stay green. Set life between water and earth, and give it a place to stand.");
			Mod.GetLocalization("Research.Notes.Grove.Gate", () => "defeat the Wall of Flesh");
			Mod.GetLocalization("Research.Names." + NoteGrove.Replace('.', '_'), () => "Note: The Grove Seed");
			Mod.GetLocalization("Research.Names." + RiteGrove.Replace('.', '_'), () => "Rite: Arcane Grove");
		}
	}

	/// <summary>
	/// 林地 small rite (RiteKind.GroveAltar = 96, round3-plan 2.4 T2-B). Registered here, no central table edited:
	///   diagram       the purification pedestal (<see cref="RitePartKind.PurifyCore"/>: RitePartKind has no grove value and RiteDiagram.cs is the
	///                 integrator's), at least 1 per side, 4 chalk marks; the core must hold life (any tier), and it is used up;
	///   offerings     acorn x10, grass seeds x10, daybloom x3, fallen star x5 (the star is the mana of the rite);
	///   time / site   any (a small rite: a wrong condition blocks the start instead of making a residual);
	///   settings      AllowWorldChanges off blocks it, HostOnlyRituals applies (a biome change);
	///   result        a 林地祭坛 item for the starter (dropped at the core when the starter left). The grove grows where the player puts it.
	/// Picking: the purification rite shares the pedestal, so <see cref="RiteDiagram.PickRecipe"/> tells them apart by the offerings the starter
	/// carries first, then by the core (this one needs life, purification needs none). Carrying both sets with an empty core slot picks whichever
	/// registered first (documented in the report).
	/// Multiplayer: the rite core runs on the server like every rite; the altar item is created there and the world change happens when the altar
	/// is placed (<see cref="GroveAltarTE"/>).
	/// </summary>
	public sealed class GroveRite : ModSystem
	{
		public override void OnModLoad()
		{
			RiteRecipes.Register(new RiteRecipe {
				Kind = RiteKind.GroveAltar,
				Key = "Grove",
				Research = new[] { GroveResearch.RiteGrove },
				Form = RiteForm.Domain,
				PedestalTile = ModContent.TileType<PurifyPedestalTile>,
				Part = RitePartKind.PurifyCore,
				PedestalItem = ModContent.ItemType<PurifyPedestalItem>,
				MinPerSide = 1,
				MinChalk = 4,
				NeedsCore = true,
				CoreOk = core => core.Has(AspectRegistry.Life),
				ResidualAllowed = false,
				Output = RiteOutput.Effect,
				Offerings = () => new (int, int)[] { (ItemID.Acorn, 10), (ItemID.GrassSeeds, 10), (ItemID.Daybloom, 3), (ItemID.FallenStar, 5) },
				Time = () => true,
				Site = te => true,
				DurationTicks = 30 * 60,
				Aspect = AspectRegistry.Life,
				ExtraBlock = starter => {
					var cfg = ArcaneServerConfig.Instance;
					if (!cfg.AllowWorldChanges)
						return RiteBlock.Disabled;
					if (cfg.HostOnlyRituals && Main.netMode == NetmodeID.Server && !NetMessage.DoesPlayerSlotCountAsAHost(starter))
						return RiteBlock.HostOnly;
					return RiteBlock.None;
				},
				Complete = Complete,
			});
			Mod.GetLocalization("Ritual.Recipes.Grove.Name", () => "Arcane Grove");
			Mod.GetLocalization("Ritual.Recipes.Grove.Success", () => "The rite is complete. A small altar, green at the edges, rests in your hands.");
		}

		/// <summary>Server / single player. The core crystal is used up (it becomes the altar's seed).</summary>
		private static void Complete(RiteCoreTE te, Player starter, bool residual)
		{
			int altar = ModContent.ItemType<GroveAltarItem>();
			if (starter != null && starter.active)
				starter.QuickSpawnItem(starter.GetSource_Misc("ArcaneRite"), altar);
			else
				Item.NewItem(new EntitySource_TileEntity(te), te.Center, altar);
			te.Core = default;
		}
	}
}
