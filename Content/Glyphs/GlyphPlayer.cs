using System;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Players;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>
	/// Per-player glyph state that is not the charge:
	///   the body zone (research + book core) fed into <see cref="ArcaneZones"/> every tick while a glyph book is held (plan.md 2.2 #1);
	///   the Heal and Drain budgets, which refill at the 7.4 life / mana regen caps (<see cref="ArcaneLimits"/>).
	/// Nothing is saved.
	/// </summary>
	public sealed class GlyphPlayer : ModPlayer
	{
		private float healBudget = SpellBalance.HealBank;
		private float manaBudget = SpellBalance.DrainBank;

		public override void PostUpdateEquips()
		{
			if (Player.HeldItem?.ModItem is GlyphBook book)
				Player.Zones().AddBody(BodyBonus(Player, book.Core) + (book.ActiveHasSeal(GlyphId.Pact) ? SpellBalance.PactBodyBonus : 0f)); // 契约 +3% (m3-systems 5.3.2)
		}

		public override void PostUpdate()
		{
			healBudget = Math.Min(SpellBalance.HealBank, healBudget + ArcaneLimits.MaxLifeRegen / 60f);
			manaBudget = Math.Min(SpellBalance.DrainBank, manaBudget + ArcaneLimits.CastBudgetRegen / 60f);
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

		/// <summary>Heals the local player from the budget. Call on that player's own client.</summary>
		public void BudgetHeal(int amount)
		{
			if (Player.whoAmI != Main.myPlayer || Player.dead)
				return;
			int n = Math.Min(amount, (int)healBudget);
			n = Math.Min(n, Player.statLifeMax2 - Player.statLife);
			if (n <= 0)
				return;
			healBudget -= n;
			Player.Heal(n);
		}

		/// <summary>Restores mana of the local player from the budget.</summary>
		public void BudgetMana(int amount)
		{
			if (Player.whoAmI != Main.myPlayer || Player.dead)
				return;
			int n = Math.Min(amount, (int)manaBudget);
			n = Math.Min(n, Player.statManaMax2 - Player.statMana);
			if (n <= 0)
				return;
			manaBudget -= n;
			Player.statMana += n;
			Player.ManaEffect(n);
		}
	}

	public static class GlyphPlayerExtensions
	{
		public static GlyphPlayer Glyphs(this Player player) => player.GetModPlayer<GlyphPlayer>();
	}
}
