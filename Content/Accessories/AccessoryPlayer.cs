using ArcaneResonance.Common.Players;
using ArcaneResonance.Content.Glyphs;
using ArcaneResonance.Content.Mana;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Accessories
{
	/// <summary>
	/// What the three accessories do each tick (M4 T2-E). The items only set flags (reset every tick with the rest of the player); the numbers are applied here,
	/// on the owner's client, through the shared places: <see cref="ArcaneZones"/> for the gear zone, <see cref="ArcaneLimits"/> for the pool regen cap.
	/// The pool swallow share goes through PoolSwallowPlayer.BonusShare (T2-B) and LimitAccumulator.AddManaCut from the item itself.
	/// shortcut: the pendant's extra mana is not paid by the pool (the pool pays the base rate only; at most 2 a second per wearer), so no packet is needed.
	/// Pay it from the pool the way PayRegen does if that ever matters.
	/// </summary>
	public sealed class AccessoryPlayer : ModPlayer
	{
		public bool HasRing, HasPoolHeart, HasStillness;

		private float pending;

		public override void ResetEffects() => HasRing = HasPoolHeart = HasStillness = false;

		/// <summary>The gear zone only matters for this mod's spells and magic weapons, so the ring is counted while one of them is held.</summary>
		/// <summary>Debugger only (single player): adds 10% damage reduction every tick through the shared accumulator, to check the cap holds with the inlay's.</summary>
		public bool StressReduction;

		public override void PostUpdateEquips()
		{
			if (StressReduction)
				Player.Limits().AddDamageReduction(0.10f);
			if (!HasRing)
				return;
			Item held = Player.HeldItem;
			if (held.ModItem is GlyphBook || held.CountsAsClass(DamageClass.Magic))
				Player.Zones().AddGear(OrderRing.GearBonus);
		}

		public override void PostUpdate()
		{
			if (!HasPoolHeart || Player.whoAmI != Main.myPlayer || Player.dead || Player.statMana >= Player.statManaMax2) {
				pending = 0f;
				return;
			}
			float extra = PendantRegen();
			if (extra <= 0f) {
				pending = 0f;
				return;
			}
			pending += extra / 60f;
			while (pending >= 1f && Player.statMana < Player.statManaMax2) {
				Player.statMana++;
				pending -= 1f;
			}
		}

		/// <summary>
		/// Mana a second the pendant adds now: inside 8 tiles of a pool that holds mana, the pool regen rate is raised by 2 and then clamped by the stage cap
		/// (<see cref="ArcaneLimits.ClampManaRegen"/>), so only the part that still fits under the cap counts. The pool serves 6 tiles at the full cap rate,
		/// so by a pool inside 6 tiles the pendant adds nothing at H4 and H5 (the cap is that rate), and between 6 and 8 tiles it gives the 2.
		/// </summary>
		public float PendantRegen()
		{
			float rate = ManaPoolTE.RegenPerSecond;
			if (ManaPoolSystem.Serving(Player) != null)
				return ArcaneLimits.ClampManaRegen(rate + PoolHeartPendant.RegenPerSecond) - ArcaneLimits.ClampManaRegen(rate);
			float range = PoolHeartPendant.RegenRange * 16f;
			foreach (ManaPoolTE pool in ManaPoolSystem.Pools) {
				if (pool.Stored > 0 && Player.DistanceSQ(pool.Center) <= range * range)
					return ArcaneLimits.ClampManaRegen(PoolHeartPendant.RegenPerSecond);
			}
			return 0f;
		}
	}
}
