using System;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Configs;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Content.World;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Weather
{
	/// <summary>
	/// The C2 weather rites (天象, chosen-design 3.3 / 8.1, plan.md 4.2 C2). Small rites: no core needed, no residual,
	/// surface only, 1 pedestal per side, 4 chalk marks, 20 s, once per game day each, nothing is left behind.
	///
	/// The core picks a recipe by pedestal type (RiteDiagram.PickRecipe), so one pedestal type opens one recipe. Two pedestal
	/// types carry seven rites; the world decides which one runs, read on every side from synced state:
	///   唤风基座  raining -> 止雨 StopRain; else wind |target| >= 0.4 -> 止风 CalmWind; else 唤风 CallWind (head recipe);
	///   晨昏基座  an Order (律) crystal in the core -> 锁月相 LockMoon (the crystal is used up, needs its own research);
	///            else blood moon night -> 提前结束血月 EndBloodMoon; else night -> 跳到黎明 Dawn (head); day -> 跳到黄昏 Dusk.
	/// The variant is fixed when the rite starts (server), runs on success, and becomes the core's Recipe before the result
	/// is broadcast, so the chat line and FX name the rite that actually ran.
	/// Permissions: AllowWorldChanges and WeatherRituals off -> "turned off"; HostOnlyRituals -> only the host
	/// (RiteBlock.HostOnly), as the M1 rain rite does.
	/// </summary>
	public sealed class WeatherRites : ModSystem
	{
		public const int DurationTicks = 20 * 60;

		private static uint hintTick;
		private static LocalizedText hint;

		public static bool IsWeather(RiteKind kind) => Array.IndexOf(RainRiteSystem.Kinds, kind) >= 0;

		public static RiteKind WindVariant() =>
			Main.raining ? RiteKind.StopRain : Math.Abs(Main.windSpeedTarget) >= RainRiteSystem.WindyAt ? RiteKind.CalmWind : RiteKind.CallWind;

		public static RiteKind TwilightVariant(RiteCoreTE te)
		{
			if (te != null && te.Core.Has(AspectRegistry.Order))
				return RiteKind.LockMoon;
			if (!Main.dayTime)
				return Main.bloodMoon ? RiteKind.EndBloodMoon : RiteKind.Dawn;
			return RiteKind.Dusk;
		}

		public override void OnModLoad()
		{
			RiteParts.RegisterPart(ModContent.TileType<WindPedestalTile>, RitePartKind.WindPedestal, topRowOnly: true);
			RiteParts.RegisterPart(ModContent.TileType<DuskPedestalTile>, RitePartKind.DuskPedestal, topRowOnly: true);

			Func<(int, int)[]> windOfferings = () => new (int, int)[] { (ItemID.Cobweb, 10), (ItemID.FallenStar, 1) };
			Func<(int, int)[]> duskOfferings = () => new (int, int)[] { (ItemID.Torch, 10), (ItemID.FallenStar, 2) };
			Func<RiteCoreTE, RiteKind> wind = _ => WindVariant();
			Func<RiteCoreTE, RiteKind> dusk = TwilightVariant;

			// Head recipes first: PickRecipe takes the first recipe of a pedestal type.
			Register(RiteKind.CallWind, "CallWind", RitePartKind.WindPedestal, ModContent.TileType<WindPedestalTile>, ModContent.ItemType<WindPedestalItem>,
				windOfferings, LeyResearchIds.Wind, AspectRegistry.Air, wind, "Rite of Winds", "The wind rises and holds its course.");
			Register(RiteKind.Dawn, "Dawn", RitePartKind.DuskPedestal, ModContent.TileType<DuskPedestalTile>, ModContent.ItemType<DuskPedestalItem>,
				duskOfferings, LeyResearchIds.Twilight, AspectRegistry.Fire, dusk, "Rite of Twilight", "The sky hurries toward dawn.");
			// Variants: never picked by the diagram, they give the result line its name and text.
			Register(RiteKind.CalmWind, "CalmWind", RitePartKind.WindPedestal, ModContent.TileType<WindPedestalTile>, ModContent.ItemType<WindPedestalItem>,
				windOfferings, LeyResearchIds.Wind, AspectRegistry.Air, wind, "Calm Wind", "The wind settles.");
			Register(RiteKind.StopRain, "StopRain", RitePartKind.WindPedestal, ModContent.TileType<WindPedestalTile>, ModContent.ItemType<WindPedestalItem>,
				windOfferings, LeyResearchIds.Wind, AspectRegistry.Air, wind, "Stop Rain", "The wind tears the clouds apart. The rain stops.");
			Register(RiteKind.Dusk, "Dusk", RitePartKind.DuskPedestal, ModContent.TileType<DuskPedestalTile>, ModContent.ItemType<DuskPedestalItem>,
				duskOfferings, LeyResearchIds.Twilight, AspectRegistry.Fire, dusk, "Dusk", "The sun hurries down toward dusk.");
			Register(RiteKind.EndBloodMoon, "EndBloodMoon", RitePartKind.DuskPedestal, ModContent.TileType<DuskPedestalTile>, ModContent.ItemType<DuskPedestalItem>,
				duskOfferings, LeyResearchIds.Twilight, AspectRegistry.Life, dusk, "End the Blood Moon", "The red drains from the moon.");
			Register(RiteKind.LockMoon, "LockMoon", RitePartKind.DuskPedestal, ModContent.TileType<DuskPedestalTile>, ModContent.ItemType<DuskPedestalItem>,
				duskOfferings, LeyResearchIds.Twilight, AspectRegistry.Order, dusk, "Lock the Moon", "The moon is held: the same phase for the next 3 nights.");

			hint = Mod.GetLocalization("Ritual.Weather.Hint", () => "{0}: this time it will be \"{1}\".");
			Mod.GetLocalization("Ritual.Weather.NeedMoonLock", () => "Locking the moon needs its own research.");
		}

		private void Register(RiteKind kind, string key, RitePartKind part, Func<int> tile, Func<int> item, Func<(int, int)[]> offerings,
			string research, int aspect, Func<RiteCoreTE, RiteKind> variant, string name, string success)
		{
			Mod.GetLocalization($"Ritual.Recipes.{key}.Name", () => name);
			Mod.GetLocalization($"Ritual.Recipes.{key}.Success", () => success);
			RiteRecipes.Register(new RiteRecipe {
				Kind = kind,
				Key = key,
				Research = new[] { research },
				Form = RiteForm.Summon,
				PedestalTile = tile,
				Part = part,
				PedestalItem = item,
				MinPerSide = 1,
				MinChalk = 4,
				NeedsCore = false,
				ResidualAllowed = false,
				Output = RiteOutput.Effect,
				Offerings = offerings,
				Time = () => true,
				Site = te => Site(te, variant),
				VariantOnly = kind is not (RiteKind.Dawn or RiteKind.CallWind),
				Variant = variant,
				DurationTicks = DurationTicks,
				Aspect = aspect,
				ExtraBlock = starter => Block(starter, kind),
				TryComplete = Complete,
			});
		}

		/// <summary>Surface only (the sky must be reachable); the time skips also wait for a running fast-forward.</summary>
		private static bool Site(RiteCoreTE te, Func<RiteCoreTE, RiteKind> variant)
		{
			RiteKind v = te.Running ? te.Recipe : variant(te);
			if (te.Position.Y >= Main.worldSurface)
				return false;
			return !(v is RiteKind.Dawn or RiteKind.Dusk && Main.IsFastForwardingTime());
		}

		private static RiteBlock Block(int starter, RiteKind kind)
		{
			var cfg = ArcaneServerConfig.Instance;
			if (!cfg.AllowWorldChanges || !cfg.WeatherRituals)
				return RiteBlock.Disabled;
			if (cfg.HostOnlyRituals && Main.netMode == NetmodeID.Server && !NetMessage.DoesPlayerSlotCountAsAHost(starter))
				return RiteBlock.HostOnly;
			if (kind == RiteKind.LockMoon && starter >= 0 && starter < Main.maxPlayers && !Main.player[starter].Arcane().IsUnlocked(LeyResearchIds.MoonLock)) {
				if (!Main.dedServ && starter == Main.myPlayer)
					Main.NewText(ModContent.GetInstance<ArcaneResonance>().GetLocalization("Ritual.Weather.NeedMoonLock").Value, Color.IndianRed);
				return RiteBlock.NotResearched;
			}
			if (RainRiteSystem.CooldownOf(kind) > 0)
				return RiteBlock.Cooldown;
			// Client: say which rite this diagram will run (once per click; single player evaluates twice in one tick).
			if (!Main.dedServ && starter == Main.myPlayer && hintTick != Main.GameUpdateCount) {
				hintTick = Main.GameUpdateCount;
				RiteRecipe head = RiteRecipes.Get(kind is RiteKind.CallWind or RiteKind.CalmWind or RiteKind.StopRain ? RiteKind.CallWind : RiteKind.Dawn);
				Main.NewText(hint.Format(RitualNet.RecipeName(head), RitualNet.RecipeName(RiteRecipes.Get(kind))), new Color(200, 220, 255));
			}
			return RiteBlock.None;
		}

		private static RiteResult Complete(RiteCoreTE te, Player starter, bool residual)
		{
			var cfg = ArcaneServerConfig.Instance;
			if (!cfg.AllowWorldChanges || !cfg.WeatherRituals)
				return RiteResult.Refused;
			if (RainRiteSystem.CooldownOf(te.Recipe) > 0)
				return RiteResult.Cooldown;
			if (te.Recipe == RiteKind.LockMoon)
				te.Core = default;
			RainRiteSystem.Perform(te.Recipe, starter?.direction ?? 1);
			return RiteResult.Success;
		}
	}
}
