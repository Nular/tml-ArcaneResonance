using System;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Ritual.Counters;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.SleepCloud
{
	/// <summary>
	/// 安眠香云 (chosen-design 5.3, Queen Bee; plan.md 5, R5). Everything registers here (plan.md 2.1):
	///   diagram part  M1 stone pedestals (<see cref="RitePartKind.StonePedestal"/>, read only), 2 per side, 6 chalk: domain form;
	///   core          must hold Life (the signature's fixed aspect, split from composites); otherwise only a 残印.
	///                 This also tells it apart from 重山印 and the other domain rites on the same pedestals;
	///   offerings     jungle spores x10, hive x20, bottled honey x3, B1 Smokedew x2
	///                 (shortcut: the design's 蜂蜡 drops from the Queen Bee itself, so hive blocks and honey stand in);
	///   time / site   day / jungle ground (200+ jungle tiles near the core); 40 s build;
	///   output        <see cref="SleepCloudSigil"/>;
	///   signature     Queen Bee: Life (fixed) + Air by default, random part from Air / Earth / Water (chosen-design 4.6);
	///                 domain form; 20 s.
	///   counter       CounterKit.SummonBlock: bees and small bees she spawns are dropped 60% of the time;
	///                 <see cref="QueenBeeWindup"/> holds each actual dash for 0.3 s before the queen moves.
	/// </summary>
	public sealed class SleepCloudRite : ModSystem
	{
		public const string ArcanumId = "C.M2r.SleepCloud";
		public const int CounterTicks = 20 * 60;
		public const int BuildTicks = 40 * 60;
		public const int JungleTilesNeeded = 200;
		public const float SummonDrop = 0.6f;
		public const int DashWindupTicks = 18; // +0.3 s

		public override void OnModLoad()
		{
			ResearchIds.RegisterM2(ArcanumId);
			RiteRecipes.Register(new RiteRecipe {
				Kind = RiteKind.SleepCloud,
				Key = "SleepCloud",
				Research = new[] { ResearchIds.DiagramDomain, ArcanumId },
				Form = RiteForm.Domain,
				PedestalTile = ModContent.TileType<StonePedestalTile>,
				Part = RitePartKind.StonePedestal,
				PedestalItem = ModContent.ItemType<StonePedestalItem>,
				MinPerSide = 2,
				MinChalk = 6,
				NeedsCore = true,
				CoreOk = core => HasBase(core, AspectRegistry.Life),
				ResidualAllowed = true,
				Output = RiteOutput.Sigil,
				Offerings = () => new (int, int)[] {
					(ItemID.JungleSpores, 10), (ItemID.Hive, 20), (ItemID.BottledHoney, 3), (SmokedewType, 2),
				},
				Time = () => Main.dayTime,
				Site = te => CountTiles(te.Position.X, te.Position.Y, IsJungleTile) >= JungleTilesNeeded,
				DurationTicks = BuildTicks,
				Aspect = AspectRegistry.Life,
				Complete = Complete,
			});

			int buff = ModContent.BuffType<SleepCloudDebuff>();
			Signatures.Register(NPCID.QueenBee, new Signature(
				new[] { AspectRegistry.Life, AspectRegistry.Air }, RiteForm.Domain, buff, CounterTicks,
				Mod.GetLocalization("Ritual.SleepCloud.CounterLine", () => "Sleep smoke - the hive grows quiet!"),
				new[] { AspectRegistry.Air, AspectRegistry.Earth, AspectRegistry.Water }));
			// CounterKit blocks summons. QueenBeeWindup observes and delays the actual dash.
			CounterKit.SummonBlock(NPCID.QueenBee, buff, NPCID.Bee, SummonDrop);
			CounterKit.SummonBlock(NPCID.QueenBee, buff, NPCID.BeeSmall, SummonDrop);

			Mod.GetLocalization("Ritual.Recipes.SleepCloud.Name", () => "Slumber Cloud");
			Mod.GetLocalization("Ritual.Recipes.SleepCloud.Success", () => "The rite is complete. A Slumber Cloud sigil appears.");
			Mod.GetLocalization("Research.Names." + ArcanumId.Replace('.', '_'), () => "Arcanum: Slumber Cloud");
		}

		/// <summary>Smokedew (B1 bred herb); 0 only if B1's table changes.</summary>
		private static int SmokedewType => BiomeHerbs.Get("Smokedew")?.Herb?.Type ?? ItemID.Daybloom;

		/// <summary>Server / single player: the rite finished; the core crystal goes into the sigil.</summary>
		private static void Complete(RiteCoreTE te, Player starter, bool residual)
		{
			if (starter != null && starter.active) {
				var item = new Item(ModContent.ItemType<SleepCloudSigil>());
				((SleepCloudSigil)item.ModItem).SetData(new SigilData(te.Core, RiteForm.Domain, residual));
				starter.QuickSpawnItem(starter.GetSource_Misc("ArcaneRite"), item);
				te.Core = default;
			}
		}

		/// <summary>True when the crystal holds the base aspect, directly or inside a composite (生 is in 育 = 生 + 水).</summary>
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

		private static bool IsJungleTile(int type) =>
			type == TileID.JungleGrass || type == TileID.Mud || type == TileID.Hive || type == TileID.JungleVines || type == TileID.JunglePlants;

		/// <summary>Tiles of a kind in a 81x61 box around the core (about one screen). Only runs on rite checks, not per tick.</summary>
		private static int CountTiles(int x0, int y0, Func<int, bool> match)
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
