using System.IO;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Configs;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Net;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Glyphs;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Debug
{
	/// <summary>
	/// 奥术调试器 (plan-review 3.3). Only craftable and usable while the server config DebugTools is on.
	/// Right-click: next mode. Left-click: run the mode.
	/// Personal modes run on the client; world modes (aura, time, rain) are requests the server re-checks.
	/// </summary>
	public sealed class ArcaneDebugger : ModItem
	{
		public enum Mode : byte
		{
			AspectPoints,
			UnlockAll,
			Crystal,
			Aura600,
			Night,
			Rain,
			Sigil,
			Kit,
			Dissonance400,
		}

		private const int ModeCount = 9;

		public Mode Current;

		public override void SetDefaults()
		{
			Item.width = 32;
			Item.height = 32;
			Item.useStyle = ItemUseStyleID.HoldUp;
			Item.useTime = 20;
			Item.useAnimation = 20;
			Item.rare = ItemRarityID.Quest;
			Item.UseSound = SoundID.Item4;
		}

		private static LocalizedText Text(string key) => ModContent.GetInstance<ArcaneResonance>().GetLocalization($"Items.ArcaneDebugger.{key}");

		public override bool AltFunctionUse(Player player) => true;

		public override bool CanUseItem(Player player)
		{
			if (!ArcaneServerConfig.Instance.DebugTools) {
				if (player.whoAmI == Main.myPlayer)
					Main.NewText(Text("Disabled").Value, Color.IndianRed);
				return false;
			}
			return true;
		}

		public override bool? UseItem(Player player)
		{
			if (player.whoAmI != Main.myPlayer || !player.ItemAnimationJustStarted)
				return null;
			if (player.altFunctionUse == 2) {
				Current = (Mode)(((int)Current + 1) % ModeCount);
				Main.NewText(Text("Mode").Format(Text("Modes." + Current).Value), Color.LightSkyBlue);
				return true;
			}
			Run(player, Current);
			return true;
		}

		public override void ModifyTooltips(System.Collections.Generic.List<TooltipLine> tooltips)
		{
			tooltips.Add(new TooltipLine(Mod, "DebugMode", Text("Mode").Format(Text("Modes." + Current).Value)) { OverrideColor = Color.LightSkyBlue });
		}

		private static void Run(Player player, Mode mode)
		{
			ArcanePlayer ap = player.Arcane();
			var src = player.GetSource_Misc("ArcaneDebugger");
			switch (mode) {
				case Mode.AspectPoints:
					for (int a = 0; a < AspectRegistry.BaseCount; a++)
						ap.AspectPoints.Add(a, 20);
					break;
				case Mode.UnlockAll:
					foreach (string id in ResearchIds.M1)
						ap.Unlock(id);
					break;
				case Mode.Crystal: {
					var item = new Item(ModContent.ItemType<ArcaneCrystal>());
					((ArcaneCrystal)item.ModItem).SetData(new CrystalData(AspectRegistry.Fire, AspectRegistry.Order, 80, 3));
					player.QuickSpawnItem(src, item);
					break;
				}
				case Mode.Sigil: {
					var item = new Item(ModContent.ItemType<MirrorVeilSigil>());
					((MirrorVeilSigil)item.ModItem).SetData(MirrorVeilSigil.Perfect);
					player.QuickSpawnItem(src, item);
					break;
				}
				case Mode.Kit:
					player.QuickSpawnItem(src, ModContent.ItemType<ObservationPrism>());
					player.QuickSpawnItem(src, ModContent.ItemType<ResearchTableItem>());
					player.QuickSpawnItem(src, ModContent.ItemType<EmberbloomSeeds>(), 5);
					player.QuickSpawnItem(src, ModContent.ItemType<EmberbloomHerb>(), 3);
					player.QuickSpawnItem(src, ModContent.ItemType<CrystalSeed>(), 3);
					player.QuickSpawnItem(src, ModContent.ItemType<RiteCoreItem>());
					player.QuickSpawnItem(src, ModContent.ItemType<MirrorPedestalItem>(), 4);
					player.QuickSpawnItem(src, ItemID.Glass, 20);
					player.QuickSpawnItem(src, ItemID.SuspiciousLookingEye);
					// M1-4: A1 codex, A2 glyph book, B herbs / crucible / offerings, C chalk / candles / rain rite.
					player.QuickSpawnItem(src, ModContent.ItemType<ArcaneCodex>());
					player.QuickSpawnItem(src, ModContent.ItemType<GlyphBook>());
					player.QuickSpawnItem(src, ModContent.ItemType<MossbellSeeds>(), 5);
					player.QuickSpawnItem(src, ModContent.ItemType<RainlilySeeds>(), 5);
					player.QuickSpawnItem(src, ModContent.ItemType<ClayCrucibleItem>());
					player.QuickSpawnItem(src, ItemID.WaterBucket);
					player.QuickSpawnItem(src, ItemID.Bottle, 5);
					player.QuickSpawnItem(src, ItemID.Torch, 5);
					player.QuickSpawnItem(src, ItemID.Amethyst, 3);
					player.QuickSpawnItem(src, ModContent.ItemType<FireOrderDraught>());
					player.QuickSpawnItem(src, ModContent.ItemType<ChalkItem>(), 20);
					player.QuickSpawnItem(src, ModContent.ItemType<RiteCandleItem>(), 2);
					player.QuickSpawnItem(src, ModContent.ItemType<RainBasinItem>(), 2);
					player.QuickSpawnItem(src, ItemID.BottledWater, 5);
					player.QuickSpawnItem(src, ItemID.Waterleaf, 2);
					break;
				default:
					if (Main.netMode == NetmodeID.SinglePlayer)
						DebugNet.Apply(player, mode);
					else {
						ModPacket p = ArcaneNet.Start(ArcaneMessageType.DebugAction);
						p.Write((byte)mode);
						p.Send();
					}
					break;
			}
			Main.NewText(Text("Done").Format(Text("Modes." + mode).Value), Color.LightSkyBlue);
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ItemID.DirtBlock)
				.AddCondition(ResearchConditions.DebugTools)
				.Register();
		}
	}

	/// <summary>Server side of the debugger's world actions.</summary>
	public sealed class DebugNet : ModSystem
	{
		public override void OnModLoad() =>
			ArcaneNet.Register(ArcaneMessageType.DebugAction, NetReceiver.Server, Handle);

		private static void Handle(BinaryReader r, int from)
		{
			var mode = (ArcaneDebugger.Mode)r.ReadByte();
			if (from >= 0 && from < Main.maxPlayers && Main.player[from].active)
				Apply(Main.player[from], mode);
		}

		/// <summary>Server / single player. Uses the server's view of the player's position, never a client value.</summary>
		internal static void Apply(Player player, ArcaneDebugger.Mode mode)
		{
			if (!ArcaneServerConfig.Instance.DebugTools)
				return;
			switch (mode) {
				case ArcaneDebugger.Mode.Aura600: {
					Point c = AuraGrid.CellOfWorld(player.Center);
					AuraSystem.SetAura(c.X, c.Y, 600);
					break;
				}
				case ArcaneDebugger.Mode.Dissonance400: {
					Point c = AuraGrid.CellOfWorld(player.Center);
					AuraSystem.AddDissonance(c.X, c.Y, 400);
					break;
				}
				case ArcaneDebugger.Mode.Night:
					Main.dayTime = !Main.dayTime;
					Main.time = 0;
					if (Main.netMode == NetmodeID.Server)
						NetMessage.SendData(MessageID.WorldData);
					break;
				case ArcaneDebugger.Mode.Rain:
					if (Main.raining)
						Main.StopRain();
					else
						Main.StartRain();
					Main.SyncRain();
					break;
			}
		}
	}
}
