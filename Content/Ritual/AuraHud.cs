using System.Collections.Generic;
using ArcaneResonance.Common;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.World;
using ArcaneResonance.Content.World.Tuning;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ObjectData;
using Terraria.UI;
using Terraria.UI.Chat;

namespace ArcaneResonance.Content.Ritual
{
	/// <summary>
	/// 灵气 HUD (chosen-design 11.1 M1 C): one line at the top of the screen while holding a ritual tool
	/// (chalk, rite core, a pedestal, a candle, or the arcane debugger): the local cell's aura, dissonance, tendency,
	/// and the nearest node within 40 tiles. Client only; values are the synced copy of the server grid.
	/// </summary>
	public sealed class AuraHud : ModSystem
	{
		private static LocalizedText line, drained, dense, noNode, node, slowRecover, highWarning;

		/// <summary>M3 S2 (design 2.4.3): dissonance at/above this gets a periodic chat reminder pointing at purify, independent of the HUD line.</summary>
		private const int WarnCooldownTicks = 1200; // ~20 s

		/// <summary>M3 R4: the trend arrow stays this long after the last change: one flow step plus a delta broadcast (1.5 s).</summary>
		private const int TrendHoldTicks = AuraSystem.FlowInterval + 90;

		private static Point lastCell = new(-99999, -99999);
		private static int lastAura = -1;
		private static int trend; // -1 falling, 1 rising, 0 none
		private static uint trendTick;
		private static uint lastWarnTick;

		public override void PostSetupContent()
		{
			line = Mod.GetLocalization("Ritual.Hud.Line", () => "Aura {0}{1}{5}  |  Dissonance {2}{6}  |  Tendency {3}  |  {4}");
			drained = Mod.GetLocalization("Ritual.Hud.Drained", () => " (drained)");
			dense = Mod.GetLocalization("Ritual.Hud.Dense", () => " (dense)");
			noNode = Mod.GetLocalization("Ritual.Hud.NoNode", () => "no node nearby");
			node = Mod.GetLocalization("Ritual.Hud.Node", () => "node: {0}, {1} tiles");
			slowRecover = Mod.GetLocalization("Ritual.Hud.SlowRecover", () => " (recovers x1/{0})");
			highWarning = Mod.GetLocalization("Ritual.Hud.HighWarning", () => "Dissonance is heavy here: spells weaken and aura recovers slower. Purifying speeds that up a lot.");
		}

		/// <summary>M3 S2 (design 2.4.3): a periodic reminder while standing in heavy dissonance, whether or not a ritual tool is held. Client only.</summary>
		public override void PostUpdateEverything()
		{
			Player p = Main.LocalPlayer;
			if (Main.gameMenu || p == null || !p.active || AuraSystem.Grid == null || highWarning == null)
				return;
			Point c = AuraGrid.CellOfWorld(p.Center);
			UpdateTrend(c);
			if (Main.GameUpdateCount - lastWarnTick < WarnCooldownTicks)
				return;
			if (AuraSystem.GetDissonance(c.X, c.Y) >= AuraSystem.HighDissonance) {
				lastWarnTick = Main.GameUpdateCount;
				Main.NewText(highWarning.Value, new Color(230, 160, 255));
			}
		}

		/// <summary>
		/// M3 R4: the arrow is worked out once per tick and kept for <see cref="TrendHoldTicks"/>. It used to compare with the last
		/// drawn frame, so it showed for one frame per change only (one of four at 240 Hz with Frame Skip Off), which read as a flicker.
		/// </summary>
		private static void UpdateTrend(Point c)
		{
			int aura = AuraSystem.GetAura(c.X, c.Y);
			if (c != lastCell || lastAura < 0)
				trend = 0;
			else if (aura != lastAura) {
				trend = aura > lastAura ? 1 : -1;
				trendTick = Main.GameUpdateCount;
			}
			else if (trend != 0 && Main.GameUpdateCount - trendTick > TrendHoldTicks)
				trend = 0;
			lastCell = c;
			lastAura = aura;
		}

		/// <summary>M3 T2-A: "tuning beam here (aura up to +150), tower tendency X" for the local cell, or an empty string.</summary>
		private static string TuningLine(Point c)
		{
			bool beam = TuningNetwork.CellHasBeam(c.X, c.Y);
			int over = TuningTowers.TendencyAt(c);
			if (!beam && over == AspectRegistry.None)
				return "";
			string beamText = beam ? TuningText.Get("Hud.Beam", "Tuning beam crosses this cell (aura up to +{0})").Format(TuningNetwork.MaxBoost) : "";
			string towerText = over != AspectRegistry.None ? TuningText.Get("Hud.Tower", "tower tendency {0}").Format(TuningText.AspectName(over)) : "";
			return beam && over != AspectRegistry.None ? beamText + "  |  " + towerText : beamText + towerText;
		}

		private static bool Holding(Player p)
		{
			int t = p.HeldItem.type;
			return t == ModContent.ItemType<ChalkItem>() || t == ModContent.ItemType<RiteCoreItem>() || t == ModContent.ItemType<MirrorPedestalItem>()
				|| t == ModContent.ItemType<RainBasinItem>() || t == ModContent.ItemType<RiteCandleItem>() || t == ModContent.ItemType<StonePedestalItem>()
				|| t == ModContent.ItemType<Debug.ArcaneDebugger>()
				// M2 pedestals and the ley stake (M2-5)
				|| t == ModContent.ItemType<Purify.PurifyPedestalItem>() || t == ModContent.ItemType<Weather.WindPedestalItem>()
				|| t == ModContent.ItemType<Weather.DuskPedestalItem>() || t == ModContent.ItemType<Anchor.AnchorPileItem>()
				|| t == ModContent.ItemType<LeyStakeItem>() || t == ModContent.ItemType<TuningTowerItem>(); // M3 T2-A: the tower item too
		}

		// The desk may straddle two aura cells. Sample where it would read, without predicting tile placement.
		private static void DrawDeskSite(Player p)
		{
			int x = Player.tileTargetX, y = Player.tileTargetY;
			if (Main.gameMenu || Main.mapFullscreen || Main.hideUI || ArcaneUi.AnyOpen || p.mouseInterface || p.dead
				|| !WorldGen.InWorld(x, y, 2) || p.Distance(new Vector2(x * 16 + 8, y * 16 + 8)) > 10 * 16)
				return;
			var data = TileObjectData.GetTileData(ModContent.TileType<ResearchDeskTile>(), 0);
			if (data == null)
				return;
			Point cell = ResearchTableEntity.AuraCell(x - data.Origin.X, y - data.Origin.Y);
			if (!AuraSystem.HasReading(cell)) {
				DrawLine(ResearchText.Get("Table.WaitAura").Value, Color.LightGray, 84);
				return;
			}
			int aura = AuraSystem.GetAura(cell.X, cell.Y);
			int missing = ResearchTableEntity.AuraShortage(aura);
			string text = missing == 0
				? ResearchText.Format("Table.SiteReady", aura, ResearchData.Tier2Aura)
				: ResearchText.Format("Table.SiteLow", aura, ResearchData.Tier2Aura, missing);
			DrawLine(text, missing == 0 ? new Color(175, 235, 210) : new Color(255, 200, 140), 84);
		}

		public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
		{
			int at = layers.FindIndex(l => l.Name == "Vanilla: Resource Bars");
			if (at < 0)
				return;
			layers.Insert(at + 1, new LegacyGameInterfaceLayer("ArcaneResonance: Aura HUD", () => {
				Player p = Main.LocalPlayer;
				if (p == null || !p.active || AuraSystem.Grid == null || line == null)
					return true;
				if (Main.mouseItem.ModItem is ResearchDeskItem || (Main.mouseItem.IsAir && p.HeldItem.ModItem is ResearchDeskItem)) {
					DrawDeskSite(p);
					return true;
				}
				if (!Holding(p))
					return true;
				Point c = AuraGrid.CellOfWorld(p.Center);
				int aura = AuraSystem.GetAura(c.X, c.Y);
				int dissonance = AuraSystem.GetDissonance(c.X, c.Y);
				int tend = TuningTowers.EffectiveTendency(c); // M3 T2-A: a tower's tendency overlay counts
				string tendName = tend == AspectRegistry.None ? "-" : AspectRegistry.Get(tend).DisplayName?.Value ?? AspectRegistry.Get(tend).Name;
				AuraNode? near = AuraNodeSystem.Nearest(p.Center, 40 * 16);
				string nodeText = near is AuraNode n
					? node.Format(AspectRegistry.Get(n.Aspect).DisplayName?.Value ?? AspectRegistry.Get(n.Aspect).Name, (int)(Vector2.Distance(n.World, p.Center) / 16f))
					: noNode.Value;
				string state = aura < AuraSystem.DrainedBelow ? drained.Value : aura >= 600 ? dense.Value : "";
				// M3 S2 (design 2.4.2): trend arrow (worked out per tick in UpdateTrend), and the R3 recovery rate while dissonance is >= 250.
				string arrow = c == lastCell ? (trend > 0 ? "\u2191" : trend < 0 ? "\u2193" : "") : "";
				string recoverText = dissonance >= 250 ? slowRecover.Format(1 + dissonance / 250) : "";
				string text = line.Format(aura, state, dissonance, tendName, nodeText, arrow, recoverText);
				// M3 S2: colour by the worse of dissonance (high = purple) and aura (drained = orange, dense = gold), else the old light blue.
				Color col = dissonance >= AuraSystem.HighDissonance ? new Color(230, 160, 255)
					: aura < AuraSystem.DrainedBelow ? new Color(255, 170, 110)
					: aura >= 600 ? new Color(255, 220, 130)
					: new Color(200, 225, 255);
				float nextY = DrawLine(text, col, 84);
				// M3 T2-A: a second line when a tuning beam crosses this cell or a tower sets its tendency.
				string tuning = TuningLine(c);
				if (tuning.Length > 0)
					DrawLine(tuning, new Color(190, 225, 255), nextY);
				return true;
			}, InterfaceScaleType.UI));
		}

		private static float DrawLine(string text, Color color, float y)
		{
			// The UI layer already uses scaled screen dimensions, as does UpdateUI.
			int room = Main.screenWidth - 28;
			if (UiDraw.Width(text, 1f) > room)
				text = string.Join("\n", UiDraw.Wrap(text, room, 1f));
			Vector2 size = FontAssets.MouseText.Value.MeasureString(text);
			var pos = new Vector2((int)((Main.screenWidth - size.X) / 2), y);
			UiDraw.Nine(Main.spriteBatch, UiTex.Get("Tray.png"), new Rectangle((int)pos.X - 10, (int)y - 3, (int)size.X + 20, (int)size.Y + 6), 8, Color.White * 0.9f);
			ChatManager.DrawColorCodedStringWithShadow(Main.spriteBatch, FontAssets.MouseText.Value, text, pos, color, 0f, Vector2.Zero, Vector2.One);
			return y + size.Y + 8f;
		}
	}
}
