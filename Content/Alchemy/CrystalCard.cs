using System;
using System.Collections.Generic;
using System.Linq;
using ArcaneResonance.Common;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Research;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.Localization;

namespace ArcaneResonance.Content.Alchemy
{
	/// <summary>A field note. The harvest row always comes from the actual drop, even when the next tier would change it.</summary>
	internal sealed class CrystalCard
	{
		private const int Padding = 12;
		private const int GemSpace = 22;
		private readonly List<(string text, Color ink, CrystalData gems)> rows = new(5);
		internal IReadOnlyList<(string text, Color ink, CrystalData gems)> Rows => rows;
		internal int? Progress { get; private set; }
		internal int Tier { get; private init; } // zero is an empty site

		private static string T(string key, params object[] args) =>
			Language.GetTextValue("Mods.ArcaneResonance.Alchemy.Lens." + key, args);

		internal static CrystalCard Read(Player player, Point tile, CrystalTE te, bool fresh)
		{
			var card = new CrystalCard { Tier = te?.Tier ?? 0 };
			if (te != null && te.Tier >= 2 && !te.Data.IsEmpty)
				card.rows.Add((T("Harvest", te.Tier, te.Data.AspectText, te.Data.Quality), Ink.Good, te.Data));
			else if (te != null)
				card.rows.Add((T("Seedling"), Ink.Soft, default));
			if (card.Tier >= CrystalData.MaxGrowTier) {
				card.rows.Add((T("Mature"), Ink.Soft, default));
				return card;
			}

			Point cell = AuraGrid.CellOfTile(tile.X, tile.Y);
			int aura = AuraSystem.GetAura(cell.X, cell.Y);
			CrystalReading site = CrystalGrowth.Read(tile.X, tile.Y, aura);
			bool known = site.Source != CrystalSource.Withering || SignatureClues.Known(player, NPCID.Plantera).Contains(site.Secondary);
			CrystalData predicted = site.Preview(known);
			string pair = predicted.AspectText + (site.Hidden(known) ? "·?" : "");
			string title = te == null ? T("Plant", pair) : T("Next", te.Tier + 1, pair);
			card.rows.Add((title, Ink.LinkPage, predicted));

			string cause = T("Source." + site.Source, AspectRegistry.Get(site.Primary).DisplayName.Value);
			if (site.Ordinary && site.Secondary != AspectRegistry.None)
				cause = aura >= CrystalTE.OrderAura ? T("Dense", cause, CrystalTE.OrderAura)
					: T("Ground", cause, AspectRegistry.Get(site.Secondary).DisplayName.Value);
			card.rows.Add((cause, Ink.Text, default));

			if (te != null && fresh)
				card.Progress = te.Progress;
			int? left = CrystalGrowth.SecondsLeft(te?.Progress ?? 0, aura);
			string time = !left.HasValue ? T("Stopped", CrystalTE.DrainedAura)
				: !fresh ? T("Syncing") : T("Estimate", $"{left.Value / 60}:{left.Value % 60:00}");
			string percent = card.Progress is int value ? $"   {value * 100 / CrystalTE.ProgressPerTier}%" : "";
			card.rows.Add((T("Aura", aura, time) + percent, left.HasValue ? Ink.Soft : Ink.Red, default));

			// Offer one experiment before planting. A planted crystal could break if the player removed its base.
			if (te == null && site.SuggestedBase(aura) is int ground) {
				CrystalData other = CrystalGrowth.PairWithSoil(site.Source, site.Primary, aura, CrystalTE.SoilAspect(ground)).Preview(known: true);
				card.rows.Add((T(ground == TileID.Glass ? "OnGlass" : "OnStone", other.AspectText), Ink.LinkItem, other));
			}
			return card;
		}

		/// <summary>Prefer beside the cursor, then above or below it on narrow screens.</summary>
		internal static Rectangle Place(Point mouse, int w, int h, int width, int height)
		{
			const int edge = 6, gap = 24;
			int x = mouse.X + gap;
			int y = mouse.Y - height / 2;
			if (x + width + edge > w) {
				x = mouse.X - gap - width;
				if (x < edge) {
					x = mouse.X - width / 2;
					y = mouse.Y + gap + height + edge <= h ? mouse.Y + gap : mouse.Y - gap - height;
				}
			}
			return new Rectangle(Math.Clamp(x, edge, Math.Max(edge, w - width - edge)),
				Math.Clamp(y, edge, Math.Max(edge, h - height - edge)), width, height);
		}

		private static int Icons(CrystalData gems) => gems.IsEmpty ? 0 : gems.IsComposite ? GemSpace * 2 : GemSpace;

		internal void Draw(SpriteBatch sb, Vector2 mouse)
		{
			// In a UI layer PlayerInput.SetZoom_UI already scales both the mouse and screen dimensions.
			int line = Math.Max(24, (int)Math.Ceiling(UiDraw.LineHeight(1f)));
			int width = 188;
			foreach (var row in rows)
				width = Math.Max(width, (int)Math.Ceiling(UiDraw.Width(row.text, 1f)) + Icons(row.gems) + 2 * Padding + 6);
			int height = 2 * Padding + line * rows.Count + (Progress.HasValue ? 8 : 0);
			width = Math.Min(width, Main.screenWidth - 12);
			Rectangle box = Place(mouse.ToPoint(), Main.screenWidth, Main.screenHeight, width, height);
			UiDraw.Shadow(sb, box, 4, 0.4f);
			UiDraw.Nine(sb, UiTex.Get("Card.png"), box, 12, Color.White);
			int y = box.Y + Padding;
			foreach (var row in rows) {
				int room = width - 2 * Padding - Icons(row.gems);
				UiDraw.Text(sb, UiDraw.Ellipsize(row.text, room, 1f), new Vector2(box.X + Padding, y), row.ink, 1f);
				if (!row.gems.IsEmpty) {
					var gem = new Vector2(box.Right - Padding - Icons(row.gems) + GemSpace / 2, y + line / 2);
					ResearchPanel.DrawGem(sb, gem, row.gems.AspectA, Color.White, 0.5f);
					if (row.gems.IsComposite)
						ResearchPanel.DrawGem(sb, gem + new Vector2(GemSpace, 0), row.gems.AspectB, Color.White, 0.5f);
				}
				y += line;
			}
			if (Progress is int value) {
				var track = new Rectangle(box.X + Padding, y + 3, width - 2 * Padding, 5);
				UiDraw.Rect(sb, track, Ink.Faint * 0.45f);
				track.Width = track.Width * value / CrystalTE.ProgressPerTier;
				if (track.Width > 0)
					UiDraw.Rect(sb, track, Ink.LinkPage);
			}
		}
	}
}
