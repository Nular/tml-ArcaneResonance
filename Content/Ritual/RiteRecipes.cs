using System;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Configs;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual
{
	/// <summary>Rite ids. Saved in the core and sent over the network; append only.</summary>
	public enum RiteKind : byte
	{
		MirrorVeil,
		Rain,
	}

	/// <summary>
	/// One rite recipe (chosen-design 4.3): diagram (pedestal type, per side, chalk), core, offerings, time and site, duration,
	/// and what it makes. The core picks the recipe whose pedestal type it finds most of.
	/// </summary>
	public sealed class RiteRecipe
	{
		public RiteKind Kind;
		/// <summary>Localization segment: Mods.ArcaneResonance.Ritual.Recipes.{Key}.*</summary>
		public string Key;
		public string[] Research;
		public RiteForm Form;
		public Func<int> PedestalTile;
		public int MinPerSide;
		public int MinChalk;
		public bool NeedsCore;
		/// <summary>true (arcana): wrong time or site still runs and makes a 残印. false (small rites): wrong time or site blocks the start.</summary>
		public bool ResidualAllowed;
		public Func<(int type, int stack)[]> Offerings;
		public Func<bool> Time;
		public Func<RiteCoreTE, bool> Site;
		public int DurationTicks;
		/// <summary>Aspect whose colour paints the circle.</summary>
		public int Aspect;
		/// <summary>Server / single player: extra start checks (config, cooldown, host only). Null = none.</summary>
		public Func<int, RiteBlock> ExtraBlock;
		/// <summary>Server / single player: success (residual = time or site missed). starter may be null if they left.</summary>
		public Action<RiteCoreTE, Player, bool> Complete;
	}

	public static class RiteRecipes
	{
		private static RiteRecipe[] all;

		public static RiteRecipe[] All => all ??= Build();

		public static RiteRecipe Get(RiteKind kind) => All[Math.Min((int)kind, All.Length - 1)];

		internal static void Unload() => all = null;

		private static RiteRecipe[] Build() => new[] {
			// 镜光帷幕 (chosen-design 5.3): glass x20, gem x3 (fixed to amethyst for M1), one Fire-Order Draught from the clay crucible.
			new RiteRecipe {
				Kind = RiteKind.MirrorVeil,
				Key = "MirrorVeil",
				Research = new[] { ResearchIds.DiagramMirror, ResearchIds.ArcanumMirrorVeil },
				Form = RiteForm.Mirror,
				PedestalTile = ModContent.TileType<MirrorPedestalTile>,
				MinPerSide = 2,
				MinChalk = 4,
				NeedsCore = true,
				ResidualAllowed = true,
				Offerings = () => new (int, int)[] { (ItemID.Glass, 20), (ItemID.Amethyst, 3), (ModContent.ItemType<FireOrderDraught>(), 1) },
				Time = () => !Main.dayTime,
				Site = te => te.Position.Y < Main.worldSurface,
				DurationTicks = 30 * 60,
				Aspect = AspectRegistry.Order,
				Complete = (te, p, residual) => {
					if (p != null && p.active) {
						var item = new Item(ModContent.ItemType<MirrorVeilSigil>());
						((MirrorVeilSigil)item.ModItem).SetData(new SigilData(te.Core, RiteForm.Mirror, residual));
						p.QuickSpawnItem(p.GetSource_Misc("ArcaneRite"), item);
					}
					te.Core = default; // the core crystal goes into the sigil
				},
			},
			// 祈雨 small rite (chosen-design 3.3 / 8.1): no core, starts rain, once per game day.
			new RiteRecipe {
				Kind = RiteKind.Rain,
				Key = "Rain",
				Research = new[] { ResearchIds.RiteRain },
				Form = RiteForm.Summon,
				PedestalTile = ModContent.TileType<RainBasinTile>,
				MinPerSide = 1,
				MinChalk = 4,
				NeedsCore = false,
				ResidualAllowed = false,
				Offerings = () => new (int, int)[] { (ItemID.BottledWater, 5), (ItemID.Waterleaf, 2) },
				Time = () => !Main.raining,
				Site = te => te.Position.Y < Main.worldSurface,
				DurationTicks = 20 * 60,
				Aspect = AspectRegistry.Water,
				ExtraBlock = starter => {
					var cfg = ArcaneServerConfig.Instance;
					if (!cfg.AllowWorldChanges || !cfg.WeatherRituals)
						return RiteBlock.Disabled;
					if (cfg.HostOnlyRituals && Main.netMode == NetmodeID.Server && !NetMessage.DoesPlayerSlotCountAsAHost(starter))
						return RiteBlock.HostOnly;
					return RainRiteSystem.Cooldown > 0 ? RiteBlock.Cooldown : RiteBlock.None;
				},
				Complete = (te, p, residual) => RainRiteSystem.CallRain(),
			},
		};
	}
}
