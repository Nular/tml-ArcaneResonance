using System;
using ArcaneResonance.Common;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Configs;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual.Craft.StarCore;
using ArcaneResonance.Content.World.NodeMove;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Sky
{
	/// <summary>Texts of the sky rites: Mods.ArcaneResonance.M4D.Sky.* from the M4D hjson (the English default is the fallback).</summary>
	public static class SkyText
	{
		public static LocalizedText Get(string key, string fallback) => NodeText.Get("Sky." + key, fallback);
	}

	/// <summary>
	/// Research ids of the sky line (prefix C.M4s., M4 T0 0-13): the note 「天穹盘」 (C.M4s.Note.Sky; the Lunatic Cultist is down) opens the sky disc item and the three rites.
	/// Never rename a shipped id (saves keep them).
	/// </summary>
	public static class SkyIds
	{
		public const string NoteSky = "C.M4s.Note.Sky";
		public const string SkyDisc = "C.M4s.SkyDisc";
		public const string RiteMeteor = "C.M4s.RiteMeteor";
		public const string RiteShower = "C.M4s.RiteShower";
		public const string RiteFinalMoon = "C.M4s.RiteFinalMoon";

		public static readonly string[] All = { NoteSky, SkyDisc, RiteMeteor, RiteShower, RiteFinalMoon };
	}

	/// <summary>天穹盘 (1x2, art SkyDiscTile.png / SkyDiscItem.png): the base of the sky rites. A <see cref="PedestalTileBase"/> like the others; the core scans its top tile as <see cref="RitePartKind.SkyDial"/>.</summary>
	public sealed class SkyDiscTile : PedestalTileBase
	{
		protected override Color MapColor => new(235, 205, 120);

		public override string LocalizationCategory => "M4D.Tiles";

		protected override int ItemType => ModContent.ItemType<SkyDiscItem>();

		public override void SetStaticDefaults()
		{
			base.SetStaticDefaults();
			DustType = DustID.GoldCoin;
		}
	}

	public sealed class SkyDiscItem : ModItem
	{
		public override string LocalizationCategory => "M4D.Items";

		public override void SetDefaults()
		{
			Item.DefaultToPlaceableTile(ModContent.TileType<SkyDiscTile>());
			Item.width = 16;
			Item.height = 30;
			Item.maxStack = Item.CommonMaxStack;
			Item.value = Item.sellPrice(silver: 60);
			Item.rare = ItemRarityID.Pink;
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ItemID.SunplateBlock, 5)
				.AddIngredient(ItemID.GoldBar, 2)
				.AddIngredient(ItemID.FallenStar)
				.AddTile(TileID.Anvils)
				.AddCondition(ResearchConditions.Unlocked(SkyIds.SkyDisc))
				.Register();
		}
	}

	/// <summary>
	/// 天穹仪式 (M4 T2-D, m4-systems 8): 唤陨 (RiteKind 91), 星雨 (92), 终月 (93). One pedestal type, the sky disc, so the diagram is told apart by the offerings, then by the time
	/// (the rites of the night against the one that needs a running moon event), as every pedestal shared by several recipes is (RiteDiagram.PickRecipe).
	/// Shared: Summon form, 1 disc per side, 4 chalk marks, 30 s, space layer (<see cref="StarCoreRite.InSpace"/>), no core, no residue (a wrong time or site blocks the start), the Lunatic
	/// Cultist is down (H4), the server settings AllowWorldChanges and WeatherRituals (off = "turned off") and HostOnlyRituals (only the host), one cooldown each (<see cref="SkyRiteSystem"/>).
	///   唤陨  night; 10 meteorite bars, 3 stardust fragments; a meteor lands (WorldGen.dropMeteor); 3 game days.
	///   星雨  night; 5 fallen stars, 1 mana flower; 60 s of falling stars, at most 10 over each player on or above the surface; 1 game day.
	///   终月  a Pumpkin Moon or Frost Moon is running; 30 pumpkins (Pumpkin Moon) or 100 snow blocks (Frost Moon), 3 each of the souls of fright, might and sight; the moon event
	///         ends early, no event reward (that is the rite's rule, chosen-design 4.7 forbids it only for sigils); 1 game day.
	/// A meteor that cannot land (the sky already holds the vanilla cap of meteorite) gives the offerings back and starts no cooldown.
	/// </summary>
	public sealed class SkyRites : ModSystem
	{
		public const int BuildTicks = 30 * 60;

		public override void OnModLoad()
		{
			RiteParts.RegisterPart(ModContent.TileType<SkyDiscTile>, RitePartKind.SkyDial, topRowOnly: true);

			// Head recipe first: when nothing narrows the choice, the first recipe of the pedestal type is taken.
			Register(RiteKind.CallMeteor, "CallMeteor", SkyIds.RiteMeteor, AspectRegistry.Fire,
				() => new (int, int)[] { (ItemID.MeteoriteBar, 10), (ItemID.FragmentStardust, 3) },
				() => !Main.dayTime, Meteor);
			Register(RiteKind.StarShower, "StarShower", SkyIds.RiteShower, AspectRegistry.Air,
				() => new (int, int)[] { (ItemID.FallenStar, 5), (ItemID.ManaFlower, 1) },
				() => !Main.dayTime, Shower);
			Register(RiteKind.FinalMoon, "FinalMoon", SkyIds.RiteFinalMoon, AspectRegistry.Void,
				MoonOfferings, () => Main.pumpkinMoon || Main.snowMoon, FinalMoon);
		}

		/// <summary>30 pumpkins for a Pumpkin Moon, 100 snow blocks for a Frost Moon (what ends this one), and 3 of each mechanical soul.</summary>
		public static (int type, int stack)[] MoonOfferings() => new (int, int)[] {
			Main.snowMoon ? (ItemID.SnowBlock, 100) : (ItemID.Pumpkin, 30),
			(ItemID.SoulofFright, 3), (ItemID.SoulofMight, 3), (ItemID.SoulofSight, 3),
		};

		private void Register(RiteKind kind, string key, string research, int aspect, Func<(int, int)[]> offerings, Func<bool> time, Action<RiteCoreTE, Player> run)
		{
			RiteRecipes.Register(new RiteRecipe {
				Kind = kind,
				Key = key,
				Research = new[] { SkyIds.SkyDisc, research },
				Form = RiteForm.Summon,
				PedestalTile = ModContent.TileType<SkyDiscTile>,
				Part = RitePartKind.SkyDial,
				PedestalItem = ModContent.ItemType<SkyDiscItem>,
				MinPerSide = 1,
				MinChalk = 4,
				NeedsCore = false,
				ResidualAllowed = false,
				Output = RiteOutput.Effect,
				Offerings = offerings,
				Time = time,
				Site = te => StarCoreRite.InSpace(te.Position.Y),
				DurationTicks = BuildTicks,
				Aspect = aspect,
				ExtraBlock = starter => Block(starter, kind),
				Complete = (te, p, residual) => run(te, p),
			});
		}

		public override void SetStaticDefaults()
		{
			Names(RiteKind.CallMeteor, "CallMeteor", "Call a Meteor", "The sky lets go of a stone.");
			Names(RiteKind.StarShower, "StarShower", "Star Shower", "Stars come loose overhead.");
			Names(RiteKind.FinalMoon, "FinalMoon", "Final Moon", "The moon is let go early.");
		}

		/// <summary>Rite name and result line live in the main key space (Ritual.Recipes.{Key}.*, read by RitualNet); this group's hjson holds the text, the main keys take it as default.</summary>
		private void Names(RiteKind kind, string key, string name, string success)
		{
			Mod.GetLocalization($"Ritual.Recipes.{key}.Name", () => SkyText.Get($"Recipes.{key}.Name", name).Value);
			Mod.GetLocalization($"Ritual.Recipes.{key}.Success", () => SkyText.Get($"Recipes.{key}.Success", success).Value);
		}

		private static RiteBlock Block(int starter, RiteKind kind)
		{
			var cfg = ArcaneServerConfig.Instance;
			if (!cfg.AllowWorldChanges || !cfg.WeatherRituals)
				return RiteBlock.Disabled;
			if (cfg.HostOnlyRituals && Main.netMode == NetmodeID.Server && !NetMessage.DoesPlayerSlotCountAsAHost(starter))
				return RiteBlock.HostOnly;
			if (!NPC.downedAncientCultist)
				return RiteBlock.StageLocked;
			return SkyRiteSystem.CooldownOf(kind) > 0 ? RiteBlock.Cooldown : RiteBlock.None;
		}

		/// <summary>
		/// M5 T6 (t5a S4): <see cref="Block"/> only runs when a rite starts, so two sky discs started together both pass the cooldown. The one that finishes second finds it running,
		/// gives the offerings back and says so. True when the rite may go on.
		/// </summary>
		private static bool StillReady(Player starter, RiteKind kind)
		{
			int left = SkyRiteSystem.CooldownOf(kind);
			if (left <= 0)
				return true;
			if (starter != null && starter.active) {
				RiteDiagram.Refund(starter, RiteRecipes.Get(kind), 1f);
				var text = NetworkText.FromKey("Mods.ArcaneResonance.Ritual.Rite.Block.Cooldown", Math.Max(1, left / 3600));
				if (Main.netMode == NetmodeID.Server)
					Terraria.Chat.ChatHelper.SendChatMessageToClient(text, Color.IndianRed, starter.whoAmI);
				else
					Main.NewText(text.ToString(), Color.IndianRed);
			}
			return false;
		}

		private static void Meteor(RiteCoreTE te, Player starter)
		{
			if (!StillReady(starter, RiteKind.CallMeteor))
				return;
			if (SkyRiteSystem.CallMeteor(out bool capReached)) {
				SkyRiteSystem.StartCooldown(RiteKind.CallMeteor);
				SkyRiteSystem.Sync();
				return;
			}
			// Nothing landed: give the offerings back, no cooldown.
			if (starter != null && starter.active)
				RiteDiagram.Refund(starter, RiteRecipes.Get(RiteKind.CallMeteor), 1f);
			string line = SkyText.Get("MeteorEnough", "The sky already holds enough stone. The rite finds nothing to call.").Value;
			if (Main.netMode == NetmodeID.Server)
				Terraria.Chat.ChatHelper.BroadcastChatMessage(NetworkText.FromKey("Mods.ArcaneResonance.M4D.Sky.MeteorEnough"), Color.IndianRed);
			else
				Main.NewText(line, Color.IndianRed);
		}

		private static void Shower(RiteCoreTE te, Player starter)
		{
			if (!StillReady(starter, RiteKind.StarShower))
				return;
			SkyRiteSystem.StartShower();
			SkyRiteSystem.StartCooldown(RiteKind.StarShower);
			SkyRiteSystem.Sync();
		}

		private static void FinalMoon(RiteCoreTE te, Player starter)
		{
			if (!StillReady(starter, RiteKind.FinalMoon))
				return;
			SkyRiteSystem.EndMoons();
			SkyRiteSystem.StartCooldown(RiteKind.FinalMoon);
			SkyRiteSystem.Sync();
		}
	}

	/// <summary>
	/// The note of the sky line (C.M4s.Note.Sky, "天穹盘"): appears once the Lunatic Cultist is down; opens the sky disc and the three rites.
	/// Board shape of the rebinding notes. The text is in this group's M4D hjson; the main Research.* keys take it as their default at load (see t2-d.md, 需集成).
	/// </summary>
	public sealed class SkyResearch : ModSystem
	{
		private static int C(int q, int r) => HexBoard.Index(q, r);

		public override void OnModLoad()
		{
			ResearchIds.RegisterM2(SkyIds.All);
			ResearchData.RegisterNote(new ResearchNote(
				SkyIds.NoteSky, "M4Sky",
				new[] { (AspectRegistry.Air, 3), (AspectRegistry.Chaos, 3), (AspectRegistry.Fire, 2) },
				new string[0],
				new string[0],
				new[] { (C(-3, 0), AspectRegistry.Air), (C(3, 0), AspectRegistry.Chaos), (C(0, 3), AspectRegistry.Fire) },
				new[] { C(0, -1), C(0, 0) },
				() => NPC.downedAncientCultist,
				"Notes.M4Sky.Gate"));
			ResearchData.RegisterUnlock(SkyIds.NoteSky, SkyIds.SkyDisc, SkyIds.RiteMeteor, SkyIds.RiteShower, SkyIds.RiteFinalMoon);
		}

		public override void SetStaticDefaults()
		{
			Mod.GetLocalization("Research.Notes.M4Sky.Name", () => NodeText.Get("Research.Notes.M4Sky.Name", "The Sky Disc").Value);
			Mod.GetLocalization("Research.Notes.M4Sky.Body", () => NodeText.Get("Research.Notes.M4Sky.Body", "Above the surface line the sky answers a plain disc. It will drop a stone, loosen the stars, or let a hungry moon go early.").Value);
			Mod.GetLocalization("Research.Notes.M4Sky.Gate", () => NodeText.Get("Research.Notes.M4Sky.Gate", "defeat the Lunatic Cultist").Value);
			Mod.GetLocalization("Research.Names." + SkyIds.NoteSky.Replace('.', '_'), () => NodeText.Get("Research.Notes.M4Sky.Name", "The Sky Disc").Value);
			Mod.GetLocalization("Research.Names." + SkyIds.SkyDisc.Replace('.', '_'), () => NodeText.Get("Research.Names." + SkyIds.SkyDisc.Replace('.', '_'), "Sky Disc").Value);
			Mod.GetLocalization("Research.Names." + SkyIds.RiteMeteor.Replace('.', '_'), () => NodeText.Get("Research.Names." + SkyIds.RiteMeteor.Replace('.', '_'), "Rite: Call a Meteor").Value);
			Mod.GetLocalization("Research.Names." + SkyIds.RiteShower.Replace('.', '_'), () => NodeText.Get("Research.Names." + SkyIds.RiteShower.Replace('.', '_'), "Rite: Star Shower").Value);
			Mod.GetLocalization("Research.Names." + SkyIds.RiteFinalMoon.Replace('.', '_'), () => NodeText.Get("Research.Names." + SkyIds.RiteFinalMoon.Replace('.', '_'), "Rite: Final Moon").Value);
		}
	}
}
