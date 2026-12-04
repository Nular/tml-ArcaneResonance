using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Configs;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.World;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Purify
{
	/// <summary>C1 research ids (prefix C.M2a., plan.md 2.3).</summary>
	public static class PurifyResearchIds
	{
		/// <summary>The purification rite and its pedestal.</summary>
		public const string RitePurify = "C.M2a.RitePurify";
	}

	/// <summary>净化基座: the 1x2 pedestal of the purification rite (<see cref="RitePartKind.PurifyCore"/>).</summary>
	public sealed class PurifyPedestalTile : PedestalTileBase
	{
		protected override Color MapColor => new(235, 225, 170);

		protected override int ItemType => ModContent.ItemType<PurifyPedestalItem>();

		public override void SetStaticDefaults()
		{
			base.SetStaticDefaults();
			DustType = DustID.GoldFlame;
		}
	}

	public sealed class PurifyPedestalItem : ModItem
	{
		public override void SetDefaults()
		{
			Item.DefaultToPlaceableTile(ModContent.TileType<PurifyPedestalTile>());
			Item.width = 16;
			Item.height = 30;
			Item.maxStack = Item.CommonMaxStack;
			Item.value = Item.sellPrice(silver: 5);
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ItemID.StoneBlock, 5)
				.AddIngredient(ItemID.Glass, 5)
				.AddIngredient(ItemID.PurificationPowder, 5)
				.AddTile(TileID.WorkBenches)
				.AddCondition(ResearchConditions.Unlocked(PurifyResearchIds.RitePurify))
				.Register();
		}
	}

	/// <summary>
	/// 净化 small rite (chosen-design 3.3 / 8.1, plan.md 4.2 C1). Registered here (plan.md 2.1), no central table edited:
	///   diagram       净化基座 as <see cref="RitePartKind.PurifyCore"/>, at least 1 per side, 4 chalk marks; no core crystal;
	///   offerings     purification powder x20, daybloom x3, bottled water x3;
	///   time / site   any (a small rite: it blocks instead of making a residual when something is wrong);
	///   settings      HostOnlyRituals applies (a biome change); it still runs with AllowWorldChanges off, because it only undoes;
	///   result        within <see cref="Radius"/> tiles: discord blocks turn back (a few rows per tick, <see cref="DiscordLand"/>),
	///                 every aura cell touching the circle loses <see cref="Calm"/> dissonance, and the core becomes a
	///                 purification circle (<see cref="PurifyWorld"/>): no discord land within 25 tiles while it stands.
	/// </summary>
	public sealed class PurifyRite : ModSystem
	{
		public const int Radius = 40;
		public const int Calm = 500;

		public override void OnModLoad()
		{
			ResearchIds.RegisterM2(PurifyResearchIds.RitePurify);
			RiteParts.RegisterPart(ModContent.TileType<PurifyPedestalTile>, RitePartKind.PurifyCore, topRowOnly: true);
			RiteRecipes.Register(new RiteRecipe {
				Kind = RiteKind.Purify,
				Key = "Purify",
				Research = new[] { PurifyResearchIds.RitePurify },
				Form = RiteForm.Domain,
				PedestalTile = ModContent.TileType<PurifyPedestalTile>,
				Part = RitePartKind.PurifyCore,
				PedestalItem = ModContent.ItemType<PurifyPedestalItem>,
				MinPerSide = 1,
				MinChalk = 4,
				NeedsCore = false,
				ResidualAllowed = false,
				Output = RiteOutput.Effect,
				Offerings = () => new (int, int)[] { (ItemID.PurificationPowder, 20), (ItemID.Daybloom, 3), (ItemID.BottledWater, 3) },
				Time = () => true,
				Site = te => true,
				DurationTicks = 20 * 60,
				Aspect = AspectRegistry.Order,
				ExtraBlock = starter => {
					if (ArcaneServerConfig.Instance.HostOnlyRituals && Main.netMode == NetmodeID.Server && !NetMessage.DoesPlayerSlotCountAsAHost(starter))
						return RiteBlock.HostOnly;
					return RiteBlock.None;
				},
				Complete = Complete,
			});
			Mod.GetLocalization("Ritual.Recipes.Purify.Name", () => "Purification");
			Mod.GetLocalization("Ritual.Recipes.Purify.Success", () => "The rite is complete. Discord drains out of the land around the circle.");
		}

		/// <summary>Server / single player.</summary>
		private static void Complete(RiteCoreTE te, Player starter, bool residual)
		{
			Point core = new(te.Position.X, te.Position.Y);
			Point mid = new(core.X + 1, core.Y + 1);
			int reach = DiscordLand.PurifyRadius(Radius); // M3 T3 (T2-C): 40 tiles, 80 after Plantera
			Point c0 = AuraGrid.CellOfTile(mid.X - reach, mid.Y - reach), c1 = AuraGrid.CellOfTile(mid.X + reach, mid.Y + reach);
			for (int cx = c0.X; cx <= c1.X; cx++)
				for (int cy = c0.Y; cy <= c1.Y; cy++)
					AuraSystem.AddDissonance(cx, cy, -Calm);
			DiscordLand.QueueRestore(mid, Radius);
			PurifyWorld.AddPoint(core);
			PurifyFx.SendWave(te.Center, reach * 16f);
		}
	}
}
