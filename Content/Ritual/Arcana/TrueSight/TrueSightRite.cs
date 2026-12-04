using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Potions2;
using ArcaneResonance.Content.Ritual.Counters;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.TrueSight
{
	/// <summary>
	/// 真视之眼 (chosen-design 5.3, Brain of Cthulhu; plan.md 5, R5). Everything registers here (plan.md 2.1):
	///   diagram part  M1 mirror pedestals (<see cref="RitePartKind.MirrorPedestal"/>, read only), 2 per side, 4 chalk: mirror form;
	///   core          must hold Void (the signature's fixed aspect, split from composites); otherwise only a 残印.
	///                 This also tells it apart from 镜光帷幕, which uses the same pedestals (see report: PickRecipe ties);
	///   offerings     vertebra x10, crimtane ore x15, B2 Bright-Eye Draught x1, deathweed x3
	///                 (shortcut: the design's 猩红亲本 is not in B1's herb table yet; deathweed stands in until a crimson row exists);
	///   time / site   any night / crimson ground (200+ crimson tiles near the core); 40 s build;
	///   output        <see cref="TrueSightSigil"/>;
	///   signature     Brain of Cthulhu: Void (fixed) + Chaos by default, random part from Chaos / Air / Water (chosen-design 4.6);
	///                 mirror form; 20 s.
	///   counter       CounterKit.Reveal (gold outline on the real brain, players immune to Confused) plus the phantoms drawn
	///                 half see-through (<see cref="BrainPhantomGlobalNPC"/>, a draw change only this boss needs).
	/// </summary>
	public sealed class TrueSightRite : ModSystem
	{
		public const string ArcanumId = "C.M2r.TrueSight";
		public const int CounterTicks = 20 * 60;
		public const int BuildTicks = 40 * 60;
		public const int CrimsonTilesNeeded = 200;

		public override void OnModLoad()
		{
			ResearchIds.RegisterM2(ArcanumId);
			RiteRecipes.Register(new RiteRecipe {
				Kind = RiteKind.TrueSight,
				Key = "TrueSight",
				Research = new[] { ResearchIds.DiagramMirror, ArcanumId },
				Form = RiteForm.Mirror,
				PedestalTile = ModContent.TileType<MirrorPedestalTile>,
				Part = RitePartKind.MirrorPedestal,
				PedestalItem = ModContent.ItemType<MirrorPedestalItem>,
				MinPerSide = 2,
				MinChalk = 4,
				NeedsCore = true,
				CoreOk = core => HasBase(core, AspectRegistry.Void),
				ResidualAllowed = true,
				Output = RiteOutput.Sigil,
				Offerings = () => new (int, int)[] {
					(ItemID.Vertebrae, 10), (ItemID.CrimtaneOre, 15), (ModContent.ItemType<BrightEyeDraught>(), 1), (ItemID.Deathweed, 3),
				},
				Time = () => !Main.dayTime,
				Site = te => CountTiles(te.Position.X, te.Position.Y, IsCrimsonTile) >= CrimsonTilesNeeded,
				DurationTicks = BuildTicks,
				Aspect = AspectRegistry.Void,
				Complete = Complete,
			});

			int buff = ModContent.BuffType<TrueSightDebuff>();
			Signatures.Register(NPCID.BrainofCthulhu, new Signature(
				new[] { AspectRegistry.Void, AspectRegistry.Chaos }, RiteForm.Mirror, buff, CounterTicks,
				Mod.GetLocalization("Ritual.TrueSight.CounterLine", () => "True sight - your phantoms fade!"),
				new[] { AspectRegistry.Chaos, AspectRegistry.Air, AspectRegistry.Water }));
			// Executed by CounterKit (integrator, main): gold outline on the real brain, Confused immunity for players.
			CounterKit.Reveal(NPCID.BrainofCthulhu, buff, BuffID.Confused);

			Mod.GetLocalization("Ritual.Recipes.TrueSight.Name", () => "True Sight Eye");
			Mod.GetLocalization("Ritual.Recipes.TrueSight.Success", () => "The rite is complete. A True Sight Eye sigil appears.");
			Mod.GetLocalization("Research.Names." + ArcanumId.Replace('.', '_'), () => "Arcanum: True Sight Eye");
		}

		/// <summary>Server / single player: the rite finished; the core crystal goes into the sigil.</summary>
		private static void Complete(RiteCoreTE te, Player starter, bool residual)
		{
			if (starter != null && starter.active) {
				var item = new Item(ModContent.ItemType<TrueSightSigil>());
				((TrueSightSigil)item.ModItem).SetData(new SigilData(te.Core, RiteForm.Mirror, residual));
				starter.QuickSpawnItem(starter.GetSource_Misc("ArcaneRite"), item);
				te.Core = default;
			}
		}

		/// <summary>True when the crystal holds the base aspect, directly or inside a composite (熔 = 火 + 土).</summary>
		public static bool HasBase(CrystalData core, int baseAspect) =>
			!core.IsEmpty && (AspectHas(core.AspectA, baseAspect) || AspectHas(core.AspectB, baseAspect) || AspectHas(core.AspectC, baseAspect));

		private static bool AspectHas(int aspect, int baseAspect)
		{
			if (aspect == AspectRegistry.None || aspect < 0 || aspect >= AspectRegistry.Count)
				return false;
			if (aspect == baseAspect)
				return true;
			AspectDef def = AspectRegistry.Get(aspect);
			return def.IsComposite && (AspectHas(def.ParentA, baseAspect) || AspectHas(def.ParentB, baseAspect));
		}

		private static bool IsCrimsonTile(int type) =>
			type == TileID.Crimstone || type == TileID.CrimsonGrass || type == TileID.Crimsand || type == TileID.CrimsonHardenedSand
			|| type == TileID.CrimsonSandstone || type == TileID.FleshIce || type == TileID.CrimsonJungleGrass || type == TileID.FleshBlock;

		/// <summary>Tiles of a kind in a 81x61 box around the core (about one screen). Only runs on rite checks, not per tick.</summary>
		internal static int CountTiles(int x0, int y0, System.Func<int, bool> match)
		{
			int n = 0;
			for (int x = x0 - 40; x <= x0 + 41; x++)
				for (int y = y0 - 30; y <= y0 + 30; y++) {
					if (!WorldGen.InWorld(x, y))
						continue;
					Tile t = Main.tile[x, y];
					if (t.HasTile && match(t.TileType))
						n++;
				}
			return n;
		}
	}
}
