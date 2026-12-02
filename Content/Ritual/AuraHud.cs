using System.Collections.Generic;
using ArcaneResonance.Common;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Content.World;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent;
using Terraria.Localization;
using Terraria.ModLoader;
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

		private static Point lastCell = new(-99999, -99999);
		private static int lastAura = -1;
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
			if (Main.GameUpdateCount - lastWarnTick < WarnCooldownTicks)
				return;
			Point c = AuraGrid.CellOfWorld(p.Center);
			if (AuraSystem.GetDissonance(c.X, c.Y) >= AuraSystem.HighDissonance) {
				lastWarnTick = Main.GameUpdateCount;
				Main.NewText(highWarning.Value, new Color(230, 160, 255));
			}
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
				|| t == ModContent.ItemType<LeyStakeItem>();
		}

		public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
		{
			int at = layers.FindIndex(l => l.Name == "Vanilla: Resource Bars");
			if (at < 0)
				return;
			layers.Insert(at + 1, new LegacyGameInterfaceLayer("ArcaneResonance: Aura HUD", () => {
				Player p = Main.LocalPlayer;
				if (p == null || !p.active || !Holding(p) || AuraSystem.Grid == null || line == null)
					return true;
				Point c = AuraGrid.CellOfWorld(p.Center);
				int aura = AuraSystem.GetAura(c.X, c.Y);
				int dissonance = AuraSystem.GetDissonance(c.X, c.Y);
				byte tend = AuraSystem.GetTendency(c.X, c.Y);
				string tendName = tend == AspectRegistry.None ? "-" : AspectRegistry.Get(tend).DisplayName?.Value ?? AspectRegistry.Get(tend).Name;
				AuraNode? near = AuraNodeSystem.Nearest(p.Center, 40 * 16);
				string nodeText = near is AuraNode n
					? node.Format(AspectRegistry.Get(n.Aspect).DisplayName?.Value ?? AspectRegistry.Get(n.Aspect).Name, (int)(Vector2.Distance(n.World, p.Center) / 16f))
					: noNode.Value;
				string state = aura < AuraSystem.DrainedBelow ? drained.Value : aura >= 600 ? dense.Value : "";
				// M3 S2 (design 2.4.2): trend arrow from the last drawn frame's value in this same cell, and the R3 recovery rate while dissonance is >= 250.
				string trend = c == lastCell && lastAura >= 0 ? (aura > lastAura ? "\u2191" : aura < lastAura ? "\u2193" : "") : "";
				lastCell = c;
				lastAura = aura;
				string recoverText = dissonance >= 250 ? slowRecover.Format(1 + dissonance / 250) : "";
				string text = line.Format(aura, state, dissonance, tendName, nodeText, trend, recoverText);
				Vector2 size = FontAssets.MouseText.Value.MeasureString(text);
				var pos = new Vector2(Main.screenWidth / 2f - size.X / 2f, 84f);
				// M3-UI: keep the line on the screen (a long node line was cut at the edges) and put it on a dark wood plate so it reads on any sky
				pos.X = MathHelper.Clamp(pos.X, 14f, System.Math.Max(14f, Main.screenWidth - size.X - 14f));
				UiDraw.Nine(Main.spriteBatch, UiTex.Get("Tray.png"), new Rectangle((int)pos.X - 10, (int)pos.Y - 3, (int)size.X + 20, (int)size.Y + 6), 8, Color.White * 0.9f);
				// M3 S2: colour by the worse of dissonance (high = purple) and aura (drained = orange, dense = gold), else the old light blue.
				Color col = dissonance >= AuraSystem.HighDissonance ? new Color(230, 160, 255)
					: aura < AuraSystem.DrainedBelow ? new Color(255, 170, 110)
					: aura >= 600 ? new Color(255, 220, 130)
					: new Color(200, 225, 255);
				ChatManager.DrawColorCodedStringWithShadow(Main.spriteBatch, FontAssets.MouseText.Value, text, pos, col, 0f, Vector2.Zero, Vector2.One);
				return true;
			}, InterfaceScaleType.UI));
		}
	}
}
