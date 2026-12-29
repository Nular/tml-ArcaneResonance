using System;
using System.IO;
using ArcaneResonance.Common;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Configs;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.World.DiscordTide;
using ArcaneResonance.Common.Save;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.ObjectData;

namespace ArcaneResonance.Content.World.Tuning
{
	/// <summary>
	/// Strings of the T2-A group: keys under Mods.ArcaneResonance.M3A.* (from Localization/*_Mods.ArcaneResonance.M3A.hjson; tModLoader takes the
	/// prefix from the file name). The English default is used when a key is missing.
	/// </summary>
	public static class TuningText
	{
		public static LocalizedText Get(string key, string english) => ModContent.GetInstance<ArcaneResonance>().GetLocalization("M3A." + key, () => english);

		public static string AspectName(int aspect) => aspect == AspectRegistry.None || aspect >= AspectRegistry.Count
			? Get("Tower.NoAspect", "none").Value
			: AspectRegistry.Get(aspect).DisplayName?.Value ?? AspectRegistry.Get(aspect).Name;
	}

	/// <summary>
	/// 调律塔 state (M3 T2-A). A tile entity on the top-left tile of the 2x4 tower. Server / single player own it; clients get it through
	/// TileEntitySharing (the crystal, sent whenever it changes).
	///   crystal  from stage H3 one crystal can stand on it; its aspect becomes the tendency of the cells around (see <see cref="TuningNetwork"/>);
	///   ore      how many blocks this tower's beams turned into ore today (<see cref="DailyOre"/> a day, counted in ticks of this entity).
	/// </summary>
	public sealed class TuningTowerTE : ModTileEntity
	{
		public const int SaveVersion = 1;
		public const int DailyOre = 20;
		/// <summary>One game day: 15 min of daylight + 9 min of night = 24 min = 86400 ticks.</summary>
		public const int DayTicks = 86400;

		public CrystalData Crystal;
		public int OreUsed;
		private int dayTimer;

		/// <summary>The middle of the tower in tiles.</summary>
		public Vector2 CenterTile => new(Position.X + 1, Position.Y + 2);

		/// <summary>The crystal ball at the top, in world pixels: where the beams start.</summary>
		public Vector2 Orb => new(Position.X * 16 + 16, Position.Y * 16 + 14);

		/// <summary>The aspect the crystal sets on the cells around, or <see cref="AspectRegistry.None"/>.</summary>
		public int Aspect => TuningTowers.MainAspect(Crystal);

		public override bool IsTileValidForEntity(int x, int y)
		{
			Tile t = Main.tile[x, y];
			return t.HasTile && t.TileType == ModContent.TileType<TuningTowerTile>() && t.TileFrameX == 0 && t.TileFrameY == 0;
		}

		public override void Update()
		{
			// Server / single player only.
			if (++dayTimer >= DayTicks) {
				dayTimer = 0;
				OreUsed = 0;
			}
		}

		public void Sync()
		{
			TuningNetwork.MarkDirty();
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.TileEntitySharing, -1, -1, null, ID, Position.X, Position.Y);
		}

		public override void OnKill() => TuningNetwork.MarkDirty();

		public override void SaveData(TagCompound tag) => ArcaneSave.Write(tag, "data", SaveVersion, t => {
			if (!Crystal.IsEmpty)
				t["crystal"] = Crystal.Save();
			t["ore"] = OreUsed;
			t["day"] = dayTimer;
		});

		public override void LoadData(TagCompound tag) => ArcaneSave.Read(tag, "data", SaveVersion, t => {
			Crystal = t.ContainsKey("crystal") ? CrystalData.Load(t.GetCompound("crystal")) : default;
			OreUsed = Math.Clamp(t.GetInt("ore"), 0, DailyOre);
			dayTimer = Math.Clamp(t.GetInt("day"), 0, DayTicks);
		});

		public override void NetSend(BinaryWriter writer) => Crystal.Write(writer);

		public override void NetReceive(BinaryReader reader)
		{
			Crystal = CrystalData.Read(reader);
			TuningNetwork.MarkDirty();
		}
	}

	/// <summary>
	/// 调律塔 (2x4). The crystal ball at the top pulses (4 animation frames, ticks only). Mouse over: beams, tower tendency and what to do next.
	/// Right-click with a crystal on the cursor (stage H3 on): puts it on the tower; Shift + right-click on an empty cursor takes it back.
	/// The placement hook only lets it stand on a ley line (<see cref="TuningNetwork.CanStandAt"/>).
	/// </summary>
	public sealed class TuningTowerTile : ModTile
	{
		public override string LocalizationCategory => "M3A.Tiles";

		/// <summary>Chat message of a refused placement is shown at most this often (ticks).</summary>
		private const int MessageGap = 90;
		private static uint lastMessage;

		public override void SetStaticDefaults()
		{
			Main.tileFrameImportant[Type] = true;
			Main.tileNoAttach[Type] = true;
			Main.tileLavaDeath[Type] = false;
			Main.tileLighted[Type] = true;
			TileObjectData.newTile.CopyFrom(TileObjectData.Style2x2);
			TileObjectData.newTile.Height = 4;
			TileObjectData.newTile.Origin = new Point16(0, 3);
			TileObjectData.newTile.CoordinateHeights = new[] { 16, 16, 16, 16 };
			TileObjectData.newTile.LavaDeath = false;
			TileObjectData.newTile.HookCheckIfCanPlace = new PlacementHook(CheckPlace, -1, 0, true);
			TileObjectData.newTile.HookPostPlaceMyPlayer = ModContent.GetInstance<TuningTowerTE>().Generic_HookPostPlaceMyPlayer;
			TileObjectData.addTile(Type);
			AddMapEntry(new Color(170, 200, 255), CreateMapEntryName());
			AnimationFrameHeight = 72;
			DustType = DustID.Stone;
		}

		/// <summary>PlacementHook: x, y are the top-left tile (processed coordinates). 1 = fine, -1 = refused.</summary>
		private static int CheckPlace(int x, int y, int type, int style, int direction, int alternate)
		{
			if (TuningNetwork.CanStandAt(new Vector2(x + 1, y + 2)))
				return 1;
			if (Main.netMode != NetmodeID.Server && Main.GameUpdateCount - lastMessage > MessageGap) {
				lastMessage = Main.GameUpdateCount;
				Main.NewText(TuningText.Get("Tower.NotOnLine", "A tuning tower has to stand on a ley line: within 8 tiles of a node, or within 12 tiles of the line between two nodes. A divining rod finds them.").Value, new Color(255, 200, 150));
			}
			return -1;
		}

		private static uint lastAnimTick = uint.MaxValue;

		public override void AnimateTile(ref int frame, ref int frameCounter)
		{
			// Vanilla calls this once per Main.DoUpdate call, that is once per drawn frame (Main.AnimateTiles is outside the tick part), so at 240 Hz with
			// Frame Skip Off it would run 4 times too fast. Advance only when a game tick has passed (FrameClock.UiTick). Dark, rising, bright, falling.
			if (FrameClock.UiTick == lastAnimTick)
				return;
			lastAnimTick = FrameClock.UiTick;
			if (++frameCounter >= 12) {
				frameCounter = 0;
				frame = (frame + 1) % 4;
			}
		}

		public static TuningTowerTE Find(int i, int j)
		{
			Point16 tl = TileObjectData.TopLeft(i, j);
			return TileEntity.ByPosition.TryGetValue(tl, out TileEntity te) ? te as TuningTowerTE : null;
		}

		public override void KillMultiTile(int i, int j, int frameX, int frameY)
		{
			TuningTowerTE te = Find(i, j);
			// The crystal on it goes back to the player's world as an item; only the side that owns the world spawns it.
			if (te != null && !te.Crystal.IsEmpty && Main.netMode != NetmodeID.MultiplayerClient)
				Item.NewItem(new EntitySource_TileBreak(i, j), new Rectangle(i * 16, j * 16, 32, 64), ArcaneCrystal.Make(te.Crystal));
			ModContent.GetInstance<TuningTowerTE>().Kill(i, j);
		}

		public override bool RightClick(int i, int j)
		{
			TuningTowerTE te = Find(i, j);
			return te != null && TuningNet.ClientTowerInteract(te, Main.LocalPlayer);
		}

		// The vanilla drop check runs before RightClick and sees the previous tick's noThrow.
		public override void MouseOverFar(int i, int j)
		{
			if (Main.mouseItem.type == ItemID.SoulofNight || Main.mouseItem.ModItem is ArcaneCrystal)
				Main.LocalPlayer.noThrow = 2;
		}

		public override void MouseOver(int i, int j)
		{
			MouseOverFar(i, j);
			Player player = Main.LocalPlayer;
			player.cursorItemIconEnabled = true;
			player.cursorItemIconID = ModContent.ItemType<TuningTowerItem>();
			HoverLine.Remember();
			TuningTowerTE te = Find(i, j);
			if (te == null)
				return;
			string tower = te.Crystal.IsEmpty ? TuningText.Get("Tower.Empty", "no crystal").Value : te.Crystal.AspectText;
			int beams = TuningNetwork.BeamCountOf(te);
			string line = TuningText.Get("Tower.Line", "Tuning tower  |  beams {0}  |  crystal {1}").Format(beams, tower);
			if (HeldItems.Real(player).type == ItemID.SoulofNight) {
				player.cursorItemIconID = ItemID.SoulofNight;
				line += "\n" + Language.GetTextValue(DiscordTideSystem.TidePrefix + (TuningNet.TideBlock(te) ?? "Call"));
			}
			else {
				if (Main.hardMode && beams > 0 && !DiscordTideSystem.Active && ArcaneServerConfig.Instance.DiscordTide && AuraSystem.DissonanceEnabled)
					line += "\n" + TuningText.Get("Tower.Tide", "Right-click with a Soul of Night to call the Discord Tide").Value;
				if (te.Crystal.IsEmpty && Common.Players.ArcaneZones.Stage() >= TuningNet.CrystalStage)
					line += "\n" + TuningText.Get("Tower.Hint", "Right-click with a crystal to set the tendency of the land around").Value;
			}
			player.cursorItemIconText = line;
		}

		public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
		{
			// Only the crystal ball (the upper two tiles) glows; the colour is the crystal's, else a pale blue-white.
			if (Main.tile[i, j].TileFrameY >= 36)
				return;
			TuningTowerTE te = Find(i, j);
			Color c = te == null || te.Crystal.IsEmpty ? new Color(170, 200, 255) : te.Crystal.Color;
			float k = 0.35f;
			r = c.R / 255f * k;
			g = c.G / 255f * k;
			b = c.B / 255f * k;
		}
	}

	/// <summary>调律塔 item. Placed on a ley line only (the tile's placement hook); the recipe waits for the ley note.</summary>
	public sealed class TuningTowerItem : ModItem
	{
		public override string LocalizationCategory => "M3A.Items";

		public override LocalizedText DisplayName => this.GetLocalization(nameof(DisplayName), () => "Tuning Tower");

		public override LocalizedText Tooltip => this.GetLocalization(nameof(Tooltip), () =>
			"Stands on a ley line\nTowers within 60 tiles on the same line are joined by a beam\nUnder a beam the aura rises, and ore slowly grows back in stone\nAfter Plantera a crystal on it sets the tendency of the land around");

		public override void SetDefaults()
		{
			Item.DefaultToPlaceableTile(ModContent.TileType<TuningTowerTile>());
			Item.width = 32;
			Item.height = 48;
			Item.rare = ItemRarityID.Orange;
			Item.value = Item.sellPrice(gold: 2);
		}

		public override void AddRecipes()
		{
			// shortcut: ingredients are guesses; tune when the economy is hand tested.
			CreateRecipe()
				.AddIngredient(ItemID.StoneBlock, 40)
				.AddRecipeGroup(RecipeGroupID.IronBar, 8)
				.AddIngredient(ItemID.Glass, 12)
				.AddIngredient(ItemID.FallenStar, 6)
				.AddTile(TileID.Anvils)
				.AddCondition(ResearchConditions.Unlocked(TuningResearch.Tower))
				.Register();
		}
	}
}
