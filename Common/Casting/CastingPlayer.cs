using System;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneResonance.Common.Casting
{
	/// <summary>A held charge projectile that can lose a stage when its owner is hit.</summary>
	public interface IChargeable
	{
		void DropStage();
	}

	/// <summary>
	/// Casting state of one player (chosen-design 9): -20% movement while charging, a hit drops one charge stage.
	/// Nothing here is saved; the charge projectile itself is the synced state.
	/// </summary>
	public sealed class CastingPlayer : ModPlayer
	{
		/// <summary>Ticks left of "charging"; the charge projectile refreshes it every tick.</summary>
		public int ChargingTimer;

		/// <summary>whoAmI of the live charge projectile, or -1.</summary>
		public int ChargeProj = -1;

		public bool Charging => ChargingTimer > 0;

		public void MarkCharging(int projIndex)
		{
			ChargingTimer = 2;
			ChargeProj = projIndex;
		}

		public override void ResetEffects()
		{
			if (ChargingTimer > 0 && --ChargingTimer == 0)
				ChargeProj = -1;
		}

		public override void PostUpdateRunSpeeds()
		{
			if (!Charging)
				return;
			Player.maxRunSpeed *= SpellBalance.ChargeSlow;
			Player.accRunSpeed *= SpellBalance.ChargeSlow;
			Player.runAcceleration *= SpellBalance.ChargeSlow;
		}

		public override void OnHurt(Player.HurtInfo info)
		{
			// The owner's client runs the charge projectile, so only it drops the stage.
			if (Player.whoAmI != Main.myPlayer || !Charging || ChargeProj < 0)
				return;
			Projectile p = Main.projectile[ChargeProj];
			if (p.active && p.owner == Player.whoAmI && p.ModProjectile is IChargeable c)
				c.DropStage();
		}

		/// <summary>Live projectiles of this mod owned by the player (chosen-design 9: at most 60).</summary>
		public int LiveModProjectiles()
		{
			int n = 0;
			foreach (Projectile p in Main.ActiveProjectiles) {
				if (p.owner == Player.whoAmI && p.ModProjectile?.Mod == Mod)
					n++;
			}
			return n;
		}

		// ---------- M3-g1 (m3-glyph-combo 3.2, 3.6, 8): per-page read cursor. Local only, by design: "只有本人需要知道
		//下一发是什么" (联机 table). The wait between releases itself rides the vanilla item-use cooldown
		// (SpellCaster.CastGroup calls Player.SetDummyItemTime with this release's own D / max(D, R)), not a timer here.
		// Not saved: a relog simply starts every page back at cursor 0, which is also where a finished rotation leaves
		// it, so this never desyncs a page's own content from GlyphBook.

		private readonly int[] pageCursor = new int[SpellBalance.Slots];

		private static int ClampSlot(int slot) => Math.Clamp(slot, 0, SpellBalance.Slots - 1);

		// 评审必改 4: the cursor belongs to one version of one page. pageKey is a hash of (binding tier, page cells) taken
		// when the cursor was last used; when the page is edited, the book is re-bound or another book is held, the key
		// no longer matches and the cursor starts over at 0 (a cursor into the old page could land inside a sub-clause).
		private readonly int[] pageKey = new int[SpellBalance.Slots];

		public int CursorOf(int slot, int key)
		{
			slot = ClampSlot(slot);
			if (pageKey[slot] != key) {
				pageKey[slot] = key;
				pageCursor[slot] = 0;
			}
			return pageCursor[slot];
		}

		public void SetCursor(int slot, int cursor, int key)
		{
			slot = ClampSlot(slot);
			pageKey[slot] = key;
			pageCursor[slot] = cursor;
		}
	}

	public static class CastingPlayerExtensions
	{
		public static CastingPlayer Casting(this Player player) => player.GetModPlayer<CastingPlayer>();
	}
}
