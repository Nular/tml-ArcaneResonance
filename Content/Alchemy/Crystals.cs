using System;
using System.Collections.Generic;
using System.IO;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Common.Save;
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
	/// A growing crystal (1x1 tile + tile entity). Growth runs on the server / single player only.
	/// Rules (slice, chosen-design 3.2 simplified):
	///   speed     progress += cell aura / 10 per second; 6000 per tier, tiers 1 -> 3 (aura 600: about 100 s per tier).
	///             cell aura below 50 (灵枯) stops growth.
	///   aspect A  (M3 order, see ReadMainAspect) a tuning tower or aura node within 4 tiles; else lava within 4 tiles = Fire, water = Water,
	///             honey = Life; else the cell's tendency; else the block below; else Earth. Before it, the special ground rules:
	///             熔晶, 霜晶, 生·虚晶 (jungle ground and a corrupt / crimson block near), 乱·虚晶 (a discord-land block below).
	///   aspect B  Order when the cell aura is 400 or more ("dense aura settles into order");
	///             otherwise the aspect of the block below (<see cref="SoilAspect"/>) when it differs from A.
	///   quality   mean cell aura over the tier-ups / 10.
	/// Aspects are re-read at every tier-up, so the last tier decides. The three M1 crystals:
	///   Fire·Order  next to lava, aura >= 400              (镜光帷幕 rite core)
	///   Water·Earth next to water, on stone or dirt, aura < 400 (重山印 rite core)
	///   Fire·Earth  next to lava, on stone, aura < 400
	///   Magma·Order underworld, on hellstone or ash, a node within 8 tiles, aura >= 600 (镇渊钉 rite core, M2-4)
	/// Any other mix also grows; those three are the ones rites and notes ask for.
	/// </summary>
	public sealed class CrystalTE : ModTileEntity
	{
		public const int SaveVersion = 1;
		public const int ProgressPerTier = 6000;
		public const int OrderAura = 400;
		public const int DrainedAura = 50;

		public int Tier = 1;
		public int Progress;
		public int AuraSum, AuraSamples;
		public CrystalData Data;
		private int tick;

		public override bool IsTileValidForEntity(int x, int y)
		{
			Tile t = Main.tile[x, y];
			return t.HasTile && t.TileType == ModContent.TileType<CrystalClusterTile>();
		}

		public override void Update()
		{
			// TileEntity.Update only runs on the server / single player.
			if (++tick < 60 || Tier >= CrystalData.MaxGrowTier)
				return;
			tick = 0;
			Point cell = AuraGrid.CellOfTile(Position.X, Position.Y);
			int aura = AuraSystem.GetAura(cell.X, cell.Y);
			if (aura < DrainedAura)
				return;
			Progress += aura / 10;
			if (Progress < ProgressPerTier)
				return;

			Progress = 0;
			Tier++;
			AuraSum += aura;
			AuraSamples++;
			int main, second;
			if (TryMagma(aura, out int magma, out int magmaSecond)) {
				main = magma;
				second = magmaSecond;
			}
			else if (TryFrost(out int frost)) {
				main = frost;
				second = AspectRegistry.None;
			}
			else if (TryWithering(out int lifeMain, out int lifeSecond)) {
				main = lifeMain;
				second = lifeSecond;
			}
			else if (TryDiscord(out int discordMain, out int discordSecond)) {
				main = discordMain;
				second = discordSecond;
			}
			else {
				main = ReadMainAspect(cell);
				second = ReadSecondAspect(main, aura);
			}
			Data = new CrystalData(main, second, AuraSum / AuraSamples / 10, Tier);

			Tile t = Main.tile[Position.X, Position.Y];
			t.TileFrameX = (short)((Tier - 1) * 18);
			if (Main.netMode == NetmodeID.Server) {
				NetMessage.SendTileSquare(-1, Position.X, Position.Y, 1);
				NetMessage.SendData(MessageID.TileEntitySharing, -1, -1, null, ID, Position.X, Position.Y);
			}
		}

		/// <summary>
		/// Main aspect, M3 round 3 order (R6, "倾向优先", review M8). The rules before this call are TryMagma, TryFrost and TryWithering
		/// (熔晶 → 霜晶 → 生·虚晶, each with ground of its own) and TryDiscord (乱·虚晶); then, here:
		///   ③ an aura node or a tuning tower within <see cref="NearRange"/> tiles: its aspect (a tower first, it is the player's choice);
		///   ④ liquid within 4 tiles (lava = fire, honey = life, else water);
		///   ⑤ the cell's tendency (<see cref="TuningTowers.EffectiveTendency"/>: a tower's overlay, else the grid's);
		///   ⑥ the soil under the seed, else earth.
		/// Before M3 the liquid came first, so a pond next to a node made a water crystal whatever the node said.
		/// </summary>
		private int ReadMainAspect(Point cell)
		{
			Point tile = new(Position.X, Position.Y);
			if (TuningTowers.TryNearest(tile, NearRange, out TowerInfo tower) && tower.Aspect != AspectRegistry.None)
				return tower.Aspect;
			if (AuraNodes.TryNearest(new Vector2(Position.X * 16 + 8, Position.Y * 16 + 8), NearRange * 16, out AuraNode node) && node.Aspect != AspectRegistry.None)
				return node.Aspect;
			for (int x = Position.X - 4; x <= Position.X + 4; x++) {
				for (int y = Position.Y - 4; y <= Position.Y + 4; y++) {
					if (!WorldGen.InWorld(x, y))
						continue;
					Tile t = Main.tile[x, y];
					if (t.LiquidAmount == 0)
						continue;
					return t.LiquidType switch {
						LiquidID.Lava => AspectRegistry.Fire,
						LiquidID.Honey => AspectRegistry.Life,
						_ => AspectRegistry.Water,
					};
				}
			}
			int tendency = TuningTowers.EffectiveTendency(cell);
			if (tendency != AspectRegistry.None)
				return tendency;
			int soil = SoilAspect(Position.X, Position.Y + 1);
			return soil != AspectRegistry.None ? soil : AspectRegistry.Earth;
		}

		/// <summary>Range in tiles of rule ③ (a node or a tuning tower beside the seed).</summary>
		public const int NearRange = 4;

		/// <summary>
		/// 乱·虚晶 (M3 T2-E, round3-plan 2.4): the seed stands on a block of the discord land (<see cref="Dissonance.IsDiscordTile"/>):
		/// main aspect 乱 (Chaos), second aspect 虚 (Void), the core of the 调律长鸣 rite. Read after the 生·虚 rule (its ground is
		/// jungle grass and mud, never a discord block) and before the node / liquid / tendency rules, so the land decides.
		/// </summary>
		private bool TryDiscord(out int main, out int second)
		{
			main = second = AspectRegistry.None;
			if (!WorldGen.InWorld(Position.X, Position.Y + 1))
				return false;
			Tile below = Main.tile[Position.X, Position.Y + 1];
			if (!below.HasTile || !Dissonance.IsDiscordTile(below.TileType))
				return false;
			main = AspectRegistry.Chaos;
			second = AspectRegistry.Void;
			return true;
		}

		/// <summary>
		/// 熔律晶 (M2-4, plan.md 3 step 2b), checked before the lava rule (lava would make it Fire):
		/// in the underworld layer on hellstone or ash, the main aspect is 熔 (Magma); the second is Order only with an aura node
		/// within <see cref="MagmaNodeRange"/> tiles and cell aura of at least <see cref="MagmaOrderAura"/> (600, not the surface 400).
		/// Otherwise the second aspect stays empty (the soil's Fire is already part of Magma).
		/// </summary>
		private bool TryMagma(int aura, out int main, out int second)
		{
			main = second = AspectRegistry.None;
			if (Position.Y < Main.maxTilesY - 200 || !WorldGen.InWorld(Position.X, Position.Y + 1))
				return false;
			Tile below = Main.tile[Position.X, Position.Y + 1];
			if (!below.HasTile || below.TileType != TileID.Hellstone && below.TileType != TileID.Ash)
				return false;
			if (!AspectRegistry.TryGet("Magma", out AspectDef magma))
				return false;
			main = magma.Id;
			bool nearNode = AuraNodes.TryNearest(new Vector2(Position.X * 16 + 8, Position.Y * 16 + 8), MagmaNodeRange * 16, out _);
			if (nearNode && aura >= MagmaOrderAura)
				second = AspectRegistry.Order;
			return true;
		}

		public const int MagmaOrderAura = 600;
		public const int MagmaNodeRange = 8;

		/// <summary>
		/// 霜晶 (M3 S3c, design 5.7.2 银阶阵核; design 3.3 "非合成来源"): on snow or ice, once layer 3 is open
		/// (<see cref="AspectTree.IsLayerOpen"/> = <see cref="Main.hardMode"/>, which 银阶's own stage gate, Plantera,
		/// already implies). Before that it falls back to the plain growth rule (soil 水 on snow/ice, design's
		/// "回落成它的第一个父母" - 霜's own first parent 晶构 has no raw-aspect form, so this falls back one step
		/// further to 晶构's own first parent, 土, read through the ordinary soil/aura path instead).
		/// </summary>
		private bool TryFrost(out int main)
		{
			main = AspectRegistry.None;
			if (!AspectTree.IsLayerOpen(3) || !WorldGen.InWorld(Position.X, Position.Y + 1))
				return false;
			Tile below = Main.tile[Position.X, Position.Y + 1];
			if (!below.HasTile || (below.TileType != TileID.SnowBlock && below.TileType != TileID.IceBlock))
				return false;
			if (!AspectRegistry.TryGet("Frost", out AspectDef frost))
				return false;
			main = frost.Id;
			return true;
		}

		/// <summary>
		/// 生·虚晶 (M3 T1, round3-plan 2.3 step 3, the core of the 枯荣轮转 rite). Underground (below the surface layer), the seed on jungle grass or mud,
		/// a corrupt or crimson block within <see cref="WitherRange"/> tiles: main aspect 生 (Life), second aspect 虚 (Void). Where the world's
		/// Plantera signature rolled another second aspect (config RandomSignatures), the second follows the signature, so the core
		/// the rite asks for can always be grown here.
		/// Place in the chain: after the magma and frost rules (their ground is hellstone and snow, never jungle), before
		/// <see cref="ReadMainAspect"/> (liquid, then the cell's tendency, then the soil), so a pond beside the seed does not make it a water crystal [评审 M8].
		/// T2-E: keep this call where it is when ReadMainAspect is reordered; the tendency / tuning tower rules go after it.
		/// </summary>
		private bool TryWithering(out int main, out int second)
		{
			main = second = AspectRegistry.None;
			if (Position.Y <= Main.worldSurface || !WorldGen.InWorld(Position.X, Position.Y + 1, WitherRange + 1))
				return false;
			Tile below = Main.tile[Position.X, Position.Y + 1];
			if (!below.HasTile || below.TileType != TileID.JungleGrass && below.TileType != TileID.Mud)
				return false;
			bool dark = false;
			for (int x = Position.X - WitherRange; x <= Position.X + WitherRange && !dark; x++) {
				for (int y = Position.Y - WitherRange; y <= Position.Y + WitherRange; y++) {
					Tile t = Main.tile[x, y];
					if (t.HasTile && (TileID.Sets.Corrupt[t.TileType] || TileID.Sets.Crimson[t.TileType])) {
						dark = true;
						break;
					}
				}
			}
			if (!dark)
				return false;
			main = AspectRegistry.Life;
			second = AspectRegistry.Void;
			if (global::ArcaneResonance.Content.Ritual.Signatures.Get(NPCID.Plantera) is { Aspects.Length: > 1 } sig && sig.Aspects[1] != main)
				second = sig.Aspects[1];
			return true;
		}

		public const int WitherRange = 6;
		/// <summary>Order in dense aura; otherwise the block under the seed, when it differs from the main aspect.</summary>
		private int ReadSecondAspect(int main, int aura)
		{
			if (aura >= OrderAura)
				return AspectRegistry.Order;
			int soil = SoilAspect(Position.X, Position.Y + 1);
			return soil == main ? AspectRegistry.None : soil;
		}

		/// <summary>Aspect of the block a seed sits on ("培养基"), or None.</summary>
		public static int SoilAspect(int x, int y)
		{
			if (!WorldGen.InWorld(x, y))
				return AspectRegistry.None;
			Tile t = Main.tile[x, y];
			if (!t.HasTile)
				return AspectRegistry.None;
			int type = t.TileType;
			switch (type) {
				case TileID.Mud:
				case TileID.JungleGrass:
				case TileID.MushroomGrass:
				case TileID.LivingWood:
					return AspectRegistry.Life;
				case TileID.Sand:
				case TileID.Sandstone:
				case TileID.HardenedSand:
				case TileID.Cloud:
					return AspectRegistry.Air;
				case TileID.SnowBlock:
				case TileID.IceBlock:
					return AspectRegistry.Water;
				case TileID.Ash:
				case TileID.Hellstone:
				case TileID.Obsidian:
				case TileID.Meteorite:
					return AspectRegistry.Fire;
				case TileID.Marble:
				case TileID.Glass:
					return AspectRegistry.Order;
				case TileID.Ebonstone:
				case TileID.Crimstone:
				case TileID.Ebonsand:
				case TileID.Crimsand:
					return AspectRegistry.Void;
				case TileID.Pearlstone:
				case TileID.Pearlsand:
					return AspectRegistry.Chaos;
				case TileID.Stone:
				case TileID.Granite:
				case TileID.Dirt:
				case TileID.Grass:
				case TileID.ClayBlock:
				case TileID.Silt:
					return AspectRegistry.Earth;
				default:
					return TileID.Sets.Conversion.Stone[type] ? AspectRegistry.Earth : AspectRegistry.None;
			}
		}

		/// <summary>The item this crystal drops now, or null when it is still a seedling (tier 1).</summary>
		public Item MakeDrop()
		{
			if (Tier < 2 || Data.IsEmpty)
				return null;
			var item = new Item(ModContent.ItemType<ArcaneCrystal>());
			((ArcaneCrystal)item.ModItem).SetData(Data);
			return item;
		}

		public override void SaveData(TagCompound tag)
		{
			ArcaneSave.Write(tag, "data", SaveVersion, t => {
				t["tier"] = Tier;
				t["progress"] = Progress;
				t["auraSum"] = AuraSum;
				t["auraN"] = AuraSamples;
				t["crystal"] = Data.Save();
			});
		}

		public override void LoadData(TagCompound tag)
		{
			ArcaneSave.Read(tag, "data", SaveVersion, t => {
				Tier = Math.Clamp(t.GetInt("tier"), 1, CrystalData.MaxGrowTier);
				Progress = t.GetInt("progress");
				AuraSum = t.GetInt("auraSum");
				AuraSamples = t.GetInt("auraN");
				Data = CrystalData.Load(t.GetCompound("crystal"));
			});
		}

		public override void NetSend(BinaryWriter writer)
		{
			writer.Write((byte)Tier);
			writer.Write((ushort)Math.Clamp(Progress, 0, ushort.MaxValue));
			Data.Write(writer);
		}

		public override void NetReceive(BinaryReader reader)
		{
			Tier = Math.Clamp((int)reader.ReadByte(), 1, CrystalData.MaxGrowTier);
			Progress = reader.ReadUInt16();
			Data = CrystalData.Read(reader);
		}
	}

	public sealed class CrystalClusterTile : ModTile
	{
		public override void SetStaticDefaults()
		{
			Main.tileFrameImportant[Type] = true;
			Main.tileNoAttach[Type] = true;
			Main.tileLighted[Type] = true;
			TileObjectData.newTile.CopyFrom(TileObjectData.Style1x1);
			TileObjectData.newTile.CoordinateHeights = new[] { 16 };
			TileObjectData.newTile.DrawYOffset = 2;
			TileObjectData.newTile.AnchorBottom = new AnchorData(Terraria.Enums.AnchorType.SolidTile, 1, 0);
			TileObjectData.newTile.LavaDeath = false;
			TileObjectData.newTile.HookPostPlaceMyPlayer = ModContent.GetInstance<CrystalTE>().Generic_HookPostPlaceMyPlayer;
			TileObjectData.addTile(Type);
			AddMapEntry(new Color(200, 200, 230), CreateMapEntryName());
			HitSound = SoundID.Shatter;
			DustType = DustID.Glass;
		}

		private static CrystalTE TE(int i, int j) =>
			TileEntity.ByPosition.TryGetValue(new Point16(i, j), out TileEntity te) ? te as CrystalTE : null;

		public override IEnumerable<Item> GetItemDrops(int i, int j)
		{
			// The crystal itself is dropped in KillTile, where the tile entity is still readable.
			yield break;
		}

		public override void KillTile(int i, int j, ref bool fail, ref bool effectOnly, ref bool noItem)
		{
			if (fail || effectOnly)
				return;
			CrystalTE te = TE(i, j);
			if (Main.netMode != NetmodeID.MultiplayerClient && !noItem) {
				Item drop = te?.MakeDrop() ?? new Item(ModContent.ItemType<CrystalSeed>());
				Item.NewItem(new EntitySource_TileBreak(i, j), new Rectangle(i * 16, j * 16, 16, 16), drop);
			}
			ModContent.GetInstance<CrystalTE>().Kill(i, j);
		}

		public override void MouseOver(int i, int j)
		{
			Player player = Main.LocalPlayer;
			CrystalTE te = TE(i, j);
			player.cursorItemIconEnabled = true;
			player.cursorItemIconID = ModContent.ItemType<CrystalSeed>();
			Common.HoverLine.Remember();
			if (te == null)
				return;
			string aspects = te.Data.IsEmpty ? "?" : te.Data.AspectText;
			player.cursorItemIconText = te.Tier >= CrystalData.MaxGrowTier
				? $"{aspects} T{te.Tier} Q{te.Data.Quality}"
				: $"{aspects} T{te.Tier} {te.Progress * 100 / CrystalTE.ProgressPerTier}%";
		}

		public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
		{
			CrystalTE te = TE(i, j);
			if (te == null || te.Data.IsEmpty)
				return;
			Vector3 c = te.Data.Color.ToVector3() * 0.15f * te.Tier;
			r = c.X;
			g = c.Y;
			b = c.Z;
		}

		public override bool PreDraw(int i, int j, Microsoft.Xna.Framework.Graphics.SpriteBatch spriteBatch)
		{
			// Tint the white placeholder sheet with the crystal's colour.
			CrystalTE te = TE(i, j);
			Tile t = Main.tile[i, j];
			Color light = Lighting.GetColor(i, j);
			Vector2 zero = Main.drawToScreen ? Vector2.Zero : new Vector2(Main.offScreenRange);
			Vector2 pos = new Vector2(i * 16, j * 16 + 2) - Main.screenPosition + zero;
			// 光晶 and 灵晶 (a tower can set 光 or 灵 as the main aspect) have a coloured frame of their own: not tinted again (art manifest, T2-E).
			if (te != null && CrystalArt.TryColoredFrame(te.Data, out int coloredFrame)) {
				spriteBatch.Draw(CrystalArt.LightSpiritSheet, pos, new Rectangle(coloredFrame * CrystalArt.FrameStride, 0, 16, 16), light);
				return false;
			}
			Color tint = te == null || te.Data.IsEmpty ? light : light.MultiplyRGB(te.Data.Color);
			spriteBatch.Draw(Terraria.GameContent.TextureAssets.Tile[Type].Value, pos, new Rectangle(t.TileFrameX, t.TileFrameY, 16, 16), tint);
			return false;
		}
	}

	/// <summary>晶种: places a crystal cluster on a solid block.</summary>
	public sealed class CrystalSeed : ModItem
	{
		public override void SetDefaults()
		{
			Item.DefaultToPlaceableTile(ModContent.TileType<CrystalClusterTile>());
			Item.width = 20;
			Item.height = 20;
			Item.maxStack = Item.CommonMaxStack;
			Item.value = Item.sellPrice(silver: 1);
		}

		public override void AddRecipes()
		{
			CreateRecipe(3)
				.AddIngredient(ItemID.Glass, 5)
				.AddRecipeGroup(RecipeGroupID.IronBar)
				.AddTile(TileID.Furnaces)
				.AddCondition(ResearchConditions.Unlocked(ResearchIds.CrystalSeed))
				.Register();
		}
	}
}
