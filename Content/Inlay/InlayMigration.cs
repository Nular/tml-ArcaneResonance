using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Content.Mana;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Content.Inlay
{
	/// <summary>
	/// M3 S5 one-time migration (design 4.6, section 7 S5): in M2 "every researched magic weapon can take 1 crystal" was
	/// an ability (gated by research), not a saved field. M3 makes sockets a real per-item number, so the first time a
	/// character (or the world) loads under M3, already-held magic weapons with sockets still 0 are written sockets=1
	/// once; a flag records that the pass ran, so new weapons picked up afterwards go through 开孔·壹 like normal.
	/// Idempotent: only sockets==0 items are touched, so running it again (or missing the flag once) does no harm.
	/// </summary>
	public sealed class InlayPlayerMigration : ModPlayer
	{
		private bool inlayMig;

		/// <summary>A brand-new character never had the M2 ability, so it needs no migration.</summary>
		public override void Initialize() => inlayMig = true;

		public override void OnEnterWorld()
		{
			if (inlayMig)
				return;
			inlayMig = true;
			// Design 4.6: a character that never researched Inlay had no M2 ability to carry over either.
			if (Player.Arcane().IsUnlocked(B2ResearchIds.Inlay))
				MigrateItems(Player);
		}

		/// <summary>Inventory, equips, the 4 banks, the trash slot, and the cursor (design 4.6's "随身存储").</summary>
		private static void MigrateItems(Player p)
		{
			Migrate(p.inventory);
			Migrate(p.bank?.item);
			Migrate(p.bank2?.item);
			Migrate(p.bank3?.item);
			Migrate(p.bank4?.item);
			MigrateOne(p.trashItem);
			if (p.whoAmI == Main.myPlayer)
				MigrateOne(Main.mouseItem);
		}

		private static void Migrate(Item[] items)
		{
			if (items == null)
				return;
			foreach (Item item in items)
				MigrateOne(item);
		}

		/// <summary>Writes sockets=1 on one Inlayable item whose sockets are still 0. A no-op for anything else.</summary>
		internal static void MigrateOne(Item item)
		{
			if (item == null || item.IsAir || !InlayGlobalItem.Inlayable(item))
				return;
			if (InlayData.TryGetRaw(item, out InlayData d) && d.Sockets > 0)
				return; // already migrated, or a weapon picked up after M3 that already went through 开孔·壹
			if (item.TryGetGlobalItem(out InlayGlobalItem g))
				g.Inlay = g.Inlay.WithSocketOpened();
		}

		public override void SaveData(TagCompound tag)
		{
			if (inlayMig)
				tag["inlayMig"] = true;
		}

		public override void LoadData(TagCompound tag) => inlayMig = tag.ContainsKey("inlayMig") && tag.GetBool("inlayMig");
	}

	/// <summary>
	/// World half of the migration (design 4.6): every chest's magic weapons, run once, server / single player only
	/// (clients do not hold the whole world's chest contents). Unlike the player pass, this does not check research:
	/// a chest's contents have no owner, so (design's words) "一律迁" -- any M2 researcher could have used that socket.
	/// </summary>
	public sealed class InlayWorldMigration : ModSystem
	{
		private bool inlayWorldMig;
		private bool checkedThisLoad;

		public override void ClearWorld()
		{
			inlayWorldMig = false;
			checkedThisLoad = false;
		}

		public override void SaveWorldData(TagCompound tag)
		{
			if (inlayWorldMig)
				tag["inlayWorldMig"] = true;
		}

		public override void LoadWorldData(TagCompound tag) => inlayWorldMig = tag.ContainsKey("inlayWorldMig") && tag.GetBool("inlayWorldMig");

		/// <summary>First tick after the world is up, server / single player only, before this matters to any player.</summary>
		public override void PostUpdateWorld()
		{
			if (checkedThisLoad || Main.netMode == NetmodeID.MultiplayerClient)
				return;
			checkedThisLoad = true;
			if (inlayWorldMig)
				return;
			inlayWorldMig = true;
			foreach (Chest chest in Main.chest) {
				if (chest == null)
					continue;
				foreach (Item item in chest.item)
					InlayPlayerMigration.MigrateOne(item);
			}
		}
	}
}
