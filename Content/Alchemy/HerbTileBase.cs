using System.Collections.Generic;
using System.IO;
using ArcaneResonance.Common;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.ObjectData;

namespace ArcaneResonance.Content.Alchemy
{
	/// <summary>
	/// Shared herb plant (chosen-design 3.2, 8.3): three stages in frameX (0 / 18 / 36), grown by RandomUpdate on the server.
	/// Growth per random update = (0.5 + cell aura / 800) x the herb's liking (its trait: night, depth, rain, moon phase)
	/// x the inherited traits of the seed it grew from (HerbTraits, M2 B1).
	/// A rate above 1 can skip a stage. Cell aura below <see cref="DrainedAura"/> (灵枯) stops growth.
	/// Mature plants drop 1-2 herbs and 1-2 seeds (seeds keep the plant's traits); younger ones drop one seed.
	/// Hybridising (M2 B1): a mature plant next to another mature herb (2 tiles sideways, 1 up or down) is pollinated on a random
	/// update with chance 1/<see cref="PollinateChance"/>; when picked it also drops one cross seed (HerbTraits.Cross).
	/// </summary>
	public abstract class HerbTileBase : ModTile
	{
		public const int StageWidth = 18;
		public const int MatureStage = 2;
		public const int DrainedAura = 50;
		public const int PollinateChance = 3;

		protected abstract Color MapColor { get; }
		protected abstract int SeedType { get; }
		protected abstract int HerbType { get; }
		protected abstract int[] Soil { get; }

		/// <summary>Hybridising species id (HerbSpecies); 0 = does not cross (lingering plants).</summary>
		public virtual byte Species => HerbSpecies.None;

		/// <summary>Seed item type, for the species table.</summary>
		public int Seed => SeedType;

		/// <summary>Growth multiplier from this species' liking at (i, j); 1 = neutral.</summary>
		public abstract float Liking(int i, int j);

		/// <summary>Light of a mature plant; zero for lit (non-glowing) herbs.</summary>
		protected virtual Vector3 MatureLight => Vector3.Zero;

		protected virtual int Dust => DustID.Grass;

		public override void SetStaticDefaults()
		{
			Main.tileFrameImportant[Type] = true;
			Main.tileNoFail[Type] = true;
			Main.tileObsidianKill[Type] = true;
			TileID.Sets.SwaysInWindBasic[Type] = true;
			TileObjectData.newTile.CopyFrom(TileObjectData.StyleAlch);
			// M3 T3 (T2-B): the grove's grass and leaf block take every herb too.
			TileObjectData.newTile.AnchorValidTiles = new List<int>(Soil) { ModContent.TileType<World.Grove.GroveGrassTile>(), ModContent.TileType<World.Grove.GroveLeafTile>() }.ToArray();
			TileObjectData.newTile.AnchorAlternateTiles = new int[] { TileID.ClayPot, TileID.PlanterBox };
			TileObjectData.newTile.CoordinateHeights = new[] { 16 }; // placeholder sheet is 16 px frames, not vanilla's 20
			TileObjectData.newTile.DrawYOffset = 2;
			TileObjectData.addTile(Type);
			AddMapEntry(MapColor, CreateMapEntryName());
			HitSound = SoundID.Grass;
			DustType = Dust;
		}

		public static int Stage(Tile t) => t.TileFrameX / StageWidth;

		/// <summary>Growth rate per random update at (i, j), before the random roll. 0 when drained.</summary>
		public float GrowthRate(int i, int j)
		{
			Point cell = AuraGrid.CellOfTile(i, j);
			int aura = AuraSystem.GetAura(cell.X, cell.Y);
			if (aura < DrainedAura)
				return 0f;
			float traits = Species == HerbSpecies.None ? 1f : HerbTraits.Growth(HerbGardenSystem.SeedAt(i, j, Species), j);
			return (0.5f + aura / 800f) * Liking(i, j) * traits;
		}

		public override bool CanPlace(int i, int j) => true;

		public override void PlaceInWorld(int i, int j, Item item)
		{
			// Runs where the seed was used (the placing client, or single player).
			if (Species != HerbSpecies.None && item?.ModItem is HerbSeedBase s && HerbTraits.Special(s.Data))
				HerbGardenSystem.RequestPlant(i, j, new SeedData(Species, s.Data.TraitMask, s.Data.Generation));
		}

		public override void RandomUpdate(int i, int j)
		{
			// Runs on the server / single player only.
			Tile t = Main.tile[i, j];
			int stage = Stage(t);
			if (stage >= MatureStage) {
				TryPollinate(i, j);
				return;
			}
			float rate = GrowthRate(i, j);
			int steps = (int)rate + (Main.rand.NextFloat() < rate - (int)rate ? 1 : 0);
			if (steps <= 0)
				return;
			t.TileFrameX = (short)(System.Math.Min(MatureStage, stage + steps) * StageWidth);
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendTileSquare(-1, i, j, 1);
		}

		/// <summary>Server: a flowering plant next to another flowering herb may be pollinated by it.</summary>
		private void TryPollinate(int i, int j)
		{
			if (Species == HerbSpecies.None || !Main.rand.NextBool(PollinateChance))
				return;
			if (HerbGardenSystem.TryGet(i, j, out PlantData mine) && mine.Pollinated)
				return;
			SeedData self = HerbGardenSystem.SeedAt(i, j, Species);
			for (int dy = -1; dy <= 1; dy++) {
				for (int dx = -2; dx <= 2; dx++) {
					int x = i + dx, y = j + dy;
					if ((dx == 0 && dy == 0) || !WorldGen.InWorld(x, y, 1))
						continue;
					Tile o = Main.tile[x, y];
					if (!o.HasTile || TileLoader.GetTile(o.TileType) is not HerbTileBase other || other.Species == HerbSpecies.None || Stage(o) < MatureStage)
						continue;
					SeedData child = HerbTraits.Cross(self, HerbGardenSystem.SeedAt(x, y, other.Species));
					HerbGardenSystem.Set(i, j, new PlantData(self, child));
					if (Main.netMode != NetmodeID.Server)
						PollenFx(i, j); // shortcut: single player only; multiplayer clients see the hover line instead
					return;
				}
			}
		}

		/// <summary>Single player: a few drifting motes so a newly pollinated plant can be noticed.</summary>
		private static void PollenFx(int i, int j) =>
			FxParticles.Burst(new Vector2(i * 16 + 8, j * 16), 6, 0.8f, new Color(255, 240, 160), 0.35f, 50, glow: true);

		public override IEnumerable<Item> GetItemDrops(int i, int j)
		{
			bool mature = Stage(Main.tile[i, j]) >= MatureStage;
			PlantData data = default;
			bool special = Species != HerbSpecies.None && HerbGardenSystem.TryGet(i, j, out data);
			if (special && Main.netMode != NetmodeID.MultiplayerClient) {
				// Seeds with data are spawned by hand so their ModItem data is set before the item is synced.
				if (HerbTraits.Special(data.Seed))
					SpawnSeed(i, j, SeedType, mature ? Main.rand.Next(1, 3) : 1, data.Seed);
				if (mature && data.Pollinated && HerbSpecies.SeedType(data.Pollen.Species) is int cross && cross > 0)
					SpawnSeed(i, j, cross, 1, data.Pollen);
				HerbGardenSystem.Remove(i, j);
			}
			bool plainSeeds = !special || !HerbTraits.Special(data.Seed);
			if (mature) {
				int herbs = Main.rand.Next(1, 3) + (special && data.Seed.HasTrait(HerbTraits.Bountiful) ? 1 : 0);
				yield return new Item(HerbType, herbs);
				if (plainSeeds)
					yield return new Item(SeedType, Main.rand.Next(1, 3));
			}
			else if (plainSeeds)
				yield return new Item(SeedType);
		}

		private static void SpawnSeed(int i, int j, int type, int stack, SeedData data)
		{
			int idx = Item.NewItem(new EntitySource_TileBreak(i, j), i * 16, j * 16, 16, 16, type, stack, noBroadcast: true);
			if (idx < 0 || idx >= Main.maxItems)
				return;
			if (Main.item[idx].ModItem is HerbSeedBase s)
				s.Data = data;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.SyncItem, -1, -1, null, idx, 1f);
		}

		public override void SetSpriteEffects(int i, int j, ref Microsoft.Xna.Framework.Graphics.SpriteEffects effects)
		{
			if (i % 2 == 1)
				effects = Microsoft.Xna.Framework.Graphics.SpriteEffects.FlipHorizontally;
		}

		public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
		{
			Vector3 c = MatureLight;
			if (c != Vector3.Zero && Stage(Main.tile[i, j]) >= MatureStage) {
				r = c.X;
				g = c.Y;
				b = c.Z;
			}
		}

		// F1: both hooks show the same line. Vanilla calls MouseOverFar for the tile under the cursor every tick and MouseOver on top of it
		// when the player is in reach, so a herb that only answered MouseOver lost its text whenever the player stepped across the reach edge.
		public override void MouseOver(int i, int j) => ShowHover(i, j);

		public override void MouseOverFar(int i, int j) => ShowHover(i, j);

		/// <summary>Extra hover line under the stage line (lingering plants add their area count); null for none.</summary>
		protected virtual string HoverExtra(int i, int j) => null;

		private void ShowHover(int i, int j)
		{
			// Shows the stage and how much this spot suits the herb, so the player can see the trait at work.
			Player player = Main.LocalPlayer;
			player.cursorItemIconEnabled = true;
			player.cursorItemIconID = SeedType;
			int stage = Stage(Main.tile[i, j]);
			if (stage >= MatureStage)
				player.cursorItemIconText = AlchemyText.Get("Herb.Mature").Value;
			else {
				float rate = GrowthRate(i, j);
				player.cursorItemIconText = rate == 0f
					? AlchemyText.Get("Herb.Drained").Format(stage + 1, MatureStage + 1, DrainedAura)
					: AlchemyText.Get("Herb.Growing").Format(stage + 1, MatureStage + 1, rate.ToString("0.00"));
			}
			if (Species != HerbSpecies.None && HerbGardenSystem.TryGet(i, j, out PlantData data)) {
				if (HerbTraits.Special(data.Seed))
					player.cursorItemIconText += "\n" + AlchemyText.Get("Herb.Traits").Format(HerbTraits.Describe(data.Seed.TraitMask))
						+ "  " + AlchemyText.Get("Herb.Generation").Format(data.Seed.Generation);
				if (data.Pollinated)
					player.cursorItemIconText += "\n" + AlchemyText.Get("Herb.Pollinated").Value;
			}
			if (HoverExtra(i, j) is string extra)
				player.cursorItemIconText += "\n" + extra;
			HoverLine.Remember();
		}
	}

	/// <summary>
	/// Seeds of a herb: places its plant tile. Carries <see cref="SeedData"/> (traits, generation; M2 B1); seeds stack only
	/// when the data is equal. Wild and crafted seeds have default data and stack with each other as before.
	/// </summary>
	public abstract class HerbSeedBase : ModItem
	{
		protected abstract int PlantTile { get; }

		public SeedData Data;

		public override void SetDefaults()
		{
			Item.DefaultToPlaceableTile(PlantTile);
			Item.width = 20;
			Item.height = 20;
			Item.maxStack = Item.CommonMaxStack;
			Item.value = Item.sellPrice(copper: 50);
		}

		public override ModItem Clone(Item newEntity)
		{
			var c = (HerbSeedBase)base.Clone(newEntity);
			c.Data = Data;
			return c;
		}

		public override bool CanStack(Item source) => source.ModItem is HerbSeedBase o && SeedData.CanStack(Data, o.Data);

		public override bool CanStackInWorld(Item source) => CanStack(source);

		public override void ModifyTooltips(List<TooltipLine> tooltips)
		{
			if (!HerbTraits.Special(Data))
				return;
			tooltips.Add(new TooltipLine(Mod, "Traits", AlchemyText.Get("Herb.Traits").Format(HerbTraits.Describe(Data.TraitMask))) { OverrideColor = new Color(170, 230, 140) });
			tooltips.Add(new TooltipLine(Mod, "Generation", AlchemyText.Get("Herb.Generation").Format(Data.Generation)));
			tooltips.Add(new TooltipLine(Mod, "TraitHelp", AlchemyText.Get("Herb.TraitHelp").Value) { OverrideColor = Color.Gray });
		}

		public override void SaveData(TagCompound tag)
		{
			if (HerbTraits.Special(Data))
				tag["data"] = Data.Save();
		}

		public override void LoadData(TagCompound tag) =>
			Data = tag.ContainsKey("data") ? SeedData.Load(tag.GetCompound("data")) : default;

		public override void NetSend(BinaryWriter writer) => Data.Write(writer);

		public override void NetReceive(BinaryReader reader) => Data = SeedData.Read(reader);
	}

	/// <summary>A picked herb: a crucible ingredient (its aspects are set in <see cref="AlchemySystem"/>).</summary>
	public abstract class HerbItemBase : ModItem
	{
		public override void SetStaticDefaults() => Item.ResearchUnlockCount = 25;

		public override void SetDefaults()
		{
			Item.width = 24;
			Item.height = 26;
			Item.maxStack = Item.CommonMaxStack;
			Item.value = Item.sellPrice(silver: 2);
			Item.rare = ItemRarityID.Blue;
		}
	}
}
