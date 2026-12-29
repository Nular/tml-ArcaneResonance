using System;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Players;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>
	/// Applies research and core bonuses while holding a book. Heal and Drain pay out on each activation.
	/// </summary>
	public sealed class GlyphPlayer : ModPlayer
	{
		public override void PostUpdateEquips()
		{
			if (Player.HeldItem?.ModItem is GlyphBook book)
				Player.Zones().AddBody(BodyBonus(Player, book.Core) + (book.ActiveHasSeal(GlyphId.Pact) ? SpellBalance.PactBodyBonus : 0f)); // 契约 +3% (m3-systems 5.3.2)
		}

		/// <summary>Research share + core share of the body zone, as a fraction.</summary>
		public static float BodyBonus(Player player, CrystalData core)
		{
			ArcanePlayer ap = player.Arcane();
			int known = 0;
			for (int i = 0; i < GlyphTable.Count; i++) {
				if (ap.IsUnlocked(GlyphTable.Get((GlyphId)i).ResearchId))
					known++;
			}
			return SpellBalance.BodyBonus(known, BookCore.BodyBonus(core));
		}

		/// <summary>Heals the local player. Call on that player's own client.</summary>
		public void RestoreLife(int amount)
		{
			if (Player.whoAmI != Main.myPlayer || Player.dead)
				return;
			int n = Math.Min(amount, Player.statLifeMax2 - Player.statLife);
			if (n <= 0)
				return;
			Player.Heal(n);
		}

		/// <summary>Restores mana of the local player.</summary>
		public void RestoreMana(int amount)
		{
			if (Player.whoAmI != Main.myPlayer || Player.dead)
				return;
			int n = Math.Min(amount, Player.statManaMax2 - Player.statMana);
			if (n <= 0)
				return;
			Player.statMana += n;
			Player.ManaEffect(n);
		}
	}

	public static class GlyphPlayerExtensions
	{
		public static GlyphPlayer Glyphs(this Player player) => player.GetModPlayer<GlyphPlayer>();
	}
}
