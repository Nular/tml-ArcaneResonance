using System;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace ArcaneResonance.Content.Ritual.Anchor
{
	/// <summary>镇渊铁桩: the 1x3 pedestal of anchor-form rites (镇渊钉). Flashes red and is steadied like the M1 pedestals.</summary>
	public sealed class AnchorPileTile : PedestalTileBase
	{
		protected override Color MapColor => new(120, 70, 60);

		protected override int ItemType => ModContent.ItemType<AnchorPileItem>();

		public override void SetStaticDefaults()
		{
			// Not base: the base is a 1x2 pedestal.
			Main.tileFrameImportant[Type] = true;
			Main.tileNoAttach[Type] = true;
			Main.tileLavaDeath[Type] = false; // it stands in the underworld
			TileObjectData.newTile.CopyFrom(TileObjectData.Style1xX);
			TileObjectData.newTile.Height = 3;
			TileObjectData.newTile.CoordinateHeights = new[] { 16, 16, 16 };
			TileObjectData.newTile.LavaDeath = false;
			TileObjectData.addTile(Type);
			AddMapEntry(MapColor, CreateMapEntryName());
			DustType = DustID.Iron;
		}
	}

	public sealed class AnchorPileItem : ModItem
	{
		public override void SetDefaults()
		{
			Item.DefaultToPlaceableTile(ModContent.TileType<AnchorPileTile>());
			Item.width = 16;
			Item.height = 48;
			Item.maxStack = Item.CommonMaxStack;
			Item.value = Item.sellPrice(silver: 20);
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ItemID.HellstoneBar, 2)
				.AddIngredient(ItemID.IronBar, 5)
				.AddTile(TileID.Anvils)
				.AddCondition(ResearchConditions.Unlocked(ResearchIds.DiagramAnchor))
				.Register();
		}
	}

	/// <summary>
	/// 镇渊钉 (chosen-design 5.3, Wall of Flesh; plan.md 3 steps 3-5). Everything registers here (plan.md 2.1):
	///   diagram part  镇渊铁桩 as <see cref="RitePartKind.AnchorPile"/>, at least 1 per side, 4 chalk marks;
	///   core          must contain 熔 (Magma); any other core only makes a residual (残印) ward, so the M1 Fire·Order crystal
	///                 cannot open the gate;
	///   offerings     hellstone bar x10, bone x30, Fire-Order Draught x1
	///                 (shortcut: the design's "亡灵类魂印" does not exist yet; R4 swaps the draught for B1's undead soul seal);
	///   time / site   full moon at night / underworld; 45 s build;
	///   output        a ward (镇印): the abyss band, 150 tiles left and right of the core (<see cref="AbyssBand"/>);
	///   signature     Wall of Flesh: Fire·Earth·Order, anchor form, 25 s (fixed, no random pool: it is the gate and the hand test
	///                 names it). A Magma·Order core matches all three, so the counter lasts x1.3.
	/// </summary>
	public sealed class AbyssNailRite : ModSystem
	{
		public const int BandHalfWidth = 150;
		public const int BandHalfHeight = 25;
		public const int EffectTicks = 25 * 60;
		public const int CounterTicks = 25 * 60;

		public static int MagmaId => AspectRegistry.TryGet("Magma", out AspectDef def) ? def.Id : AspectRegistry.None;

		public static bool InUnderworld(int tileY) => tileY >= Main.maxTilesY - 200;

		public override void OnModLoad()
		{
			RiteParts.RegisterPart(ModContent.TileType<AnchorPileTile>, RitePartKind.AnchorPile, topRowOnly: true);
			RiteRecipes.Register(new RiteRecipe {
				Kind = RiteKind.AbyssNail,
				Key = "AbyssNail",
				Research = new[] { ResearchIds.DiagramAnchor, ResearchIds.ArcanumAbyssNail },
				Form = RiteForm.Anchor,
				PedestalTile = ModContent.TileType<AnchorPileTile>,
				Part = RitePartKind.AnchorPile,
				PedestalItem = ModContent.ItemType<AnchorPileItem>,
				MinPerSide = 1,
				MinChalk = 4,
				NeedsCore = true,
				CoreOk = core => core.Has(MagmaId),
				ResidualAllowed = true,
				Output = RiteOutput.Ward,
				Offerings = () => new (int, int)[] { (ItemID.HellstoneBar, 10), (ItemID.Bone, 30), (ModContent.ItemType<FireOrderDraught>(), 1) },
				Time = () => !Main.dayTime && Main.moonPhase == 0,
				Site = te => InUnderworld(te.Position.Y),
				DurationTicks = 45 * 60,
				Aspect = AspectRegistry.Order,
				Complete = Complete,
			});
			Signatures.Register(NPCID.WallofFlesh, new Signature(
				new[] { AspectRegistry.Fire, AspectRegistry.Earth, AspectRegistry.Order }, RiteForm.Anchor,
				ModContent.BuffType<AbyssNailDebuff>(), CounterTicks,
				Mod.GetLocalization("Ritual.AbyssNail.CounterLine", () => "Nailed to the abyss - your rage stops growing!")));
			WardSystem.RegisterKind(RiteKind.AbyssNail, OnTrigger, triggers: Triggers);
			Mod.GetLocalization("Ritual.Recipes.AbyssNail.Name", () => "Abyss Nail");
			Mod.GetLocalization("Ritual.Recipes.AbyssNail.Success", () => "The nail is driven. The abyss band waits for the wall.");
			Mod.GetLocalization("Ritual.AbyssNail.Triggered", () => "The abyss band locks!");
		}

		/// <summary>Server / single player: the rite finished. The core crystal goes into the ward.</summary>
		private static void Complete(RiteCoreTE te, Player starter, bool residual)
		{
			var ward = new WardData {
				Kind = RiteKind.AbyssNail,
				Core = new Point(te.Position.X, te.Position.Y),
				Band = new Rectangle(te.Position.X - BandHalfWidth, te.Position.Y - BandHalfHeight, BandHalfWidth * 2 + 2, BandHalfHeight * 2),
				CoreCrystal = te.Core,
				Form = RiteForm.Anchor,
				Residual = residual,
				EffectTicks = EffectTicks,
				Owner = starter?.whoAmI ?? -1,
			};
			if (WardSystem.Add(ward))
				te.Core = default;
			else
				WardSystem.Refuse(starter, RiteKind.AbyssNail);
		}

		/// <summary>Any boss whose centre enters the band; the Wall's eyes do not count (the mouth carries the signature).</summary>
		private static bool Triggers(WardData ward, NPC npc) =>
			npc.boss && npc.type != NPCID.WallofFleshEye && ward.BandWorld.Contains(npc.Center.ToPoint());

		private static void OnTrigger(WardData ward, NPC boss)
		{
			SigilSystem.TryApplyCounter(boss, ward.AsSigil, ward.Owner, CounterSource.Ward);
			var text = NetworkText.FromKey("Mods.ArcaneResonance.Ritual.AbyssNail.Triggered");
			if (Main.netMode == NetmodeID.Server)
				Terraria.Chat.ChatHelper.BroadcastChatMessage(text, new Color(255, 150, 90));
			else
				Main.NewText(text.ToString(), new Color(255, 150, 90));
		}
	}
}
