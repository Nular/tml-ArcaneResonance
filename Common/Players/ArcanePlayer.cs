using System.Collections.Generic;
using System.Linq;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Aura;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Common.Players
{
	/// <summary>
	/// Per-player data (personal progress, chosen-design 10.2). Placeholder fields for group A to fill.
	/// Not synced to other clients: only the owner needs it. Team sharing (server config) comes later.
	/// </summary>
	public sealed class ArcanePlayer : ModPlayer
	{
		/// <summary>Bump when the save layout changes, and add a step to <see cref="Migrate"/>.</summary>
		public const int SaveVersion = 1;

		/// <summary>魔素点 (research currency), per aspect.</summary>
		public AspectList AspectPoints { get; } = new();

		/// <summary>Finished research ids, e.g. "A.Glyph.Bolt".</summary>
		public HashSet<string> ResearchDone { get; } = new();

		/// <summary>Things already scanned with the prism, e.g. "Item/Terraria/DirtBlock".</summary>
		public HashSet<string> Scanned { get; } = new();

		public override void Initialize()
		{
			AspectPoints.Clear();
			ResearchDone.Clear();
			Scanned.Clear();
		}

		public override void SaveData(TagCompound tag)
		{
			tag["ver"] = SaveVersion;
			tag["points"] = AspectPoints.Save();
			tag["research"] = ResearchDone.ToList();
			tag["scanned"] = Scanned.ToList();
		}

		public override void LoadData(TagCompound tag)
		{
			int ver = tag.ContainsKey("ver") ? tag.GetInt("ver") : 0;
			if (ver > SaveVersion) {
				Mod.Logger.Warn($"Player save version {ver} is newer than {SaveVersion}; loading what is readable.");
			}
			Migrate(tag, ver);

			AspectPoints.Load(tag.GetList<TagCompound>("points"));
			ResearchDone.UnionWith(tag.GetList<string>("research"));
			Scanned.UnionWith(tag.GetList<string>("scanned"));
		}

		/// <summary>Rewrites old tags in place to the current layout. Version 0 = no data yet.</summary>
		private static void Migrate(TagCompound tag, int fromVersion)
		{
			// Version 1 is the first layout; nothing to migrate yet.
		}

		public override void OnEnterWorld()
		{
			// Ask the server for the aura cells around us (the grid is server authoritative).
			if (Main.netMode == NetmodeID.MultiplayerClient)
				AuraSystem.RequestRegionAround(Player.Center);
		}
	}

	public static class ArcanePlayerExtensions
	{
		public static ArcanePlayer Arcane(this Player player) => player.GetModPlayer<ArcanePlayer>();
	}
}
