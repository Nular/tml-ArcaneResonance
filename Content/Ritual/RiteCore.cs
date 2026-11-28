using System;
using System.IO;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Save;
using ArcaneResonance.Content.Alchemy;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.ObjectData;

namespace ArcaneResonance.Content.Ritual
{
	public enum RiteResult : byte
	{
		Success,
		Residual,
		Failed,
		Cancelled,
		Imbalance,
	}

	/// <summary>
	/// 阵心 tile entity. Build progress, instability and imbalance run only on the server / single player (chosen-design 4.4 / 4.8).
	///   every 15 s: chance = instability x 20% to add one imbalance level; 3 levels = failure
	///     (half the offerings back, core kept, +150 dissonance in the cell; nothing is destroyed);
	///   the starter must stay within 30 tiles, else progress pauses;
	///   success: the starter receives the sigil; the core crystal is used up.
	/// shortcut: imbalance has no events to handle yet (pedestal flash, discord mobs); it is only a dice roll.
	/// A rite in progress is not saved: after a reload the core is idle again (offerings are lost).
	/// </summary>
	public sealed class RiteCoreTE : ModTileEntity
	{
		public const int SaveVersion = 1;
		public const int ImbalanceRollTicks = 15 * 60;
		public const int MaxImbalance = 3;

		public CrystalData Core;
		public bool Running;
		public int Progress;
		public int Instability;
		public int Imbalance;
		public int Starter = -1;
		public bool Residual;

		public Vector2 Center => new(Position.X * 16 + 16, Position.Y * 16 + 16);

		public float ProgressFraction => Progress / (float)RiteDiagram.DurationTicks;

		public override bool IsTileValidForEntity(int x, int y)
		{
			Tile t = Main.tile[x, y];
			return t.HasTile && t.TileType == ModContent.TileType<RiteCoreTile>() && t.TileFrameX == 0 && t.TileFrameY == 0;
		}

		/// <summary>Server / single player.</summary>
		public void Begin(int starter, RiteCheck check)
		{
			Running = true;
			Progress = 0;
			Imbalance = 0;
			Instability = check.Instability;
			Residual = check.Residual;
			Starter = starter;
			Sync();
		}

		public override void Update()
		{
			if (!Running)
				return;
			Player p = Starter >= 0 && Starter < Main.maxPlayers ? Main.player[Starter] : null;
			if (p == null || !p.active) {
				Finish(RiteResult.Cancelled);
				return;
			}
			if (p.dead || p.Distance(Center) > RiteDiagram.StayRange)
				return; // paused

			Progress++;
			if (Progress % ImbalanceRollTicks == 0 && Main.rand.NextFloat() < Instability * 0.2f) {
				Imbalance++;
				RitualNet.BroadcastResult(this, RiteResult.Imbalance);
				if (Imbalance >= MaxImbalance) {
					Finish(RiteResult.Failed);
					return;
				}
			}
			if (Progress >= RiteDiagram.DurationTicks) {
				Finish(Residual ? RiteResult.Residual : RiteResult.Success);
				return;
			}
			if (Progress % 30 == 0)
				Sync();
		}

		private void Finish(RiteResult result)
		{
			Player p = Starter >= 0 && Starter < Main.maxPlayers ? Main.player[Starter] : null;
			switch (result) {
				case RiteResult.Success:
				case RiteResult.Residual:
					if (p != null && p.active) {
						var item = new Item(ModContent.ItemType<MirrorVeilSigil>());
						((MirrorVeilSigil)item.ModItem).SetData(new SigilData(Core, RiteForm.Mirror, result == RiteResult.Residual));
						p.QuickSpawnItem(p.GetSource_Misc("ArcaneRite"), item);
					}
					Core = default;
					break;
				case RiteResult.Failed:
					if (p != null && p.active)
						RiteDiagram.Refund(p, 0.5f);
					Point cell = AuraGrid.CellOfTile(Position.X, Position.Y);
					AuraSystem.AddDissonance(cell.X, cell.Y, 150);
					break;
			}
			Running = false;
			Progress = 0;
			Starter = -1;
			RitualNet.BroadcastResult(this, result);
			Sync();
		}

		public void Sync()
		{
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.TileEntitySharing, -1, -1, null, ID, Position.X, Position.Y);
		}

		public override void OnKill()
		{
			// Breaking the core gives the crystal back (server / single player drops it in the world).
			if (Main.netMode != NetmodeID.MultiplayerClient && !Core.IsEmpty) {
				var item = new Item(ModContent.ItemType<ArcaneCrystal>());
				((ArcaneCrystal)item.ModItem).SetData(Core);
				Item.NewItem(new EntitySource_TileBreak(Position.X, Position.Y), Center, item);
			}
		}

		public override void SaveData(TagCompound tag)
		{
			ArcaneSave.Write(tag, "data", SaveVersion, t => t["core"] = Core.Save());
		}

		public override void LoadData(TagCompound tag)
		{
			ArcaneSave.Read(tag, "data", SaveVersion, t => Core = CrystalData.Load(t.GetCompound("core")));
		}

		public override void NetSend(BinaryWriter writer)
		{
			Core.Write(writer);
			writer.Write(Running);
			writer.Write((ushort)Math.Clamp(Progress, 0, ushort.MaxValue));
			writer.Write((byte)Imbalance);
			writer.Write((byte)Math.Clamp(Instability, 0, 255));
			writer.Write(Residual);
			writer.Write((short)Starter);
		}

		public override void NetReceive(BinaryReader reader)
		{
			Core = CrystalData.Read(reader);
			Running = reader.ReadBoolean();
			Progress = reader.ReadUInt16();
			Imbalance = reader.ReadByte();
			Instability = reader.ReadByte();
			Residual = reader.ReadBoolean();
			Starter = reader.ReadInt16();
		}
	}

	/// <summary>
	/// 阵心 (2x2). Right-click: holding a crystal and the core is empty = set it as the rite core;
	/// otherwise = start the rite (shows what is missing). Shift + right-click = take the crystal back.
	/// </summary>
	public sealed class RiteCoreTile : ModTile
	{
		public override void SetStaticDefaults()
		{
			Main.tileFrameImportant[Type] = true;
			Main.tileNoAttach[Type] = true;
			Main.tileLavaDeath[Type] = false;
			Main.tileLighted[Type] = true;
			TileObjectData.newTile.CopyFrom(TileObjectData.Style2x2);
			TileObjectData.newTile.Origin = new Point16(0, 1);
			TileObjectData.newTile.CoordinateHeights = new[] { 16, 16 };
			TileObjectData.newTile.HookPostPlaceMyPlayer = ModContent.GetInstance<RiteCoreTE>().Generic_HookPostPlaceMyPlayer;
			TileObjectData.addTile(Type);
			AddMapEntry(new Color(255, 200, 110), CreateMapEntryName());
			DustType = DustID.Stone;
		}

		public static RiteCoreTE Find(int i, int j)
		{
			Point16 tl = TileObjectData.TopLeft(i, j);
			return TileEntity.ByPosition.TryGetValue(tl, out TileEntity te) ? te as RiteCoreTE : null;
		}

		public override void KillMultiTile(int i, int j, int frameX, int frameY)
		{
			ModContent.GetInstance<RiteCoreTE>().Kill(i, j);
		}

		public override bool RightClick(int i, int j)
		{
			RiteCoreTE te = Find(i, j);
			if (te != null)
				RitualNet.ClientInteract(te, Main.LocalPlayer);
			return true;
		}

		public override void MouseOver(int i, int j)
		{
			Player player = Main.LocalPlayer;
			player.noThrow = 2;
			player.cursorItemIconEnabled = true;
			player.cursorItemIconID = ModContent.ItemType<RiteCoreItem>();
			RiteCoreTE te = Find(i, j);
			if (te == null)
				return;
			string core = te.Core.IsEmpty ? "-" : te.Core.AspectText;
			player.cursorItemIconText = te.Running ? $"{core} {(int)(te.ProgressFraction * 100)}%" : core;
		}

		public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
		{
			RiteCoreTE te = Find(i, j);
			if (te == null || te.Core.IsEmpty)
				return;
			Vector3 c = te.Core.Color.ToVector3() * (te.Running ? 0.8f : 0.3f);
			r = c.X;
			g = c.Y;
			b = c.Z;
		}
	}

	public sealed class RiteCoreItem : ModItem
	{
		public override void SetDefaults()
		{
			Item.DefaultToPlaceableTile(ModContent.TileType<RiteCoreTile>());
			Item.width = 32;
			Item.height = 32;
			Item.rare = ItemRarityID.Blue;
			Item.value = Item.sellPrice(silver: 50);
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ItemID.StoneBlock, 20)
				.AddIngredient(ItemID.FallenStar, 2)
				.AddTile(TileID.Anvils)
				.AddCondition(Common.Research.ResearchConditions.Unlocked(Common.Research.ResearchIds.DiagramMirror))
				.Register();
		}
	}

	/// <summary>镜面基座 (1x2). No logic; the rite core scans for it.</summary>
	public sealed class MirrorPedestalTile : ModTile
	{
		public override void SetStaticDefaults()
		{
			Main.tileFrameImportant[Type] = true;
			Main.tileNoAttach[Type] = true;
			Main.tileLavaDeath[Type] = false;
			TileObjectData.newTile.CopyFrom(TileObjectData.Style1x2);
			TileObjectData.newTile.CoordinateHeights = new[] { 16, 16 };
			TileObjectData.addTile(Type);
			AddMapEntry(new Color(190, 235, 255), CreateMapEntryName());
			DustType = DustID.Glass;
		}
	}

	public sealed class MirrorPedestalItem : ModItem
	{
		public override void SetDefaults()
		{
			Item.DefaultToPlaceableTile(ModContent.TileType<MirrorPedestalTile>());
			Item.width = 16;
			Item.height = 30;
			Item.maxStack = Item.CommonMaxStack;
			Item.value = Item.sellPrice(silver: 5);
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ItemID.Glass, 5)
				.AddIngredient(ItemID.StoneBlock, 5)
				.AddTile(TileID.WorkBenches)
				.AddCondition(Common.Research.ResearchConditions.Unlocked(Common.Research.ResearchIds.DiagramMirror))
				.Register();
		}
	}
}
