using ArcaneResonance.Common.Data;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Inlay
{
	/// <summary>
	/// Marks the shots of a weapon that carries an inlay (m3-systems 4.6 "触发点"; this replaces the old shortcut of reading the held item
	/// when the hit lands, so a shot keeps the sockets it was fired with even after the player swaps weapons).
	///   fired by the weapon          <see cref="Loadout"/> = the weapon's loadout at that moment, <see cref="Child"/> = false (a main shot);
	///   split off a marked shot      same loadout, Child = true: it still gives the per-hit effects but never the "every N-th hit" counters
	///                                (m3-systems 4.5 蓄力与连发: the count only follows the main shot).
	/// Runs where the projectile is created (the owner's client, single player); remote copies never hit anything for the owner.
	/// </summary>
	public sealed class InlayProjectile : GlobalProjectile
	{
		public override bool InstancePerEntity => true;

		public InlayLoadout Loadout;
		public bool Child;

		public override void OnSpawn(Projectile projectile, IEntitySource source)
		{
			// Enemy shots have owner 255, other players' copies another owner: only our own shots are marked.
			if (projectile.owner != Main.myPlayer)
				return;
			if (source is EntitySource_ItemUse use && use.Item != null) {
				if (InlayData.TryGet(use.Item, out InlayData d)) {
					InlayLoadout lo = InlayLoadout.For(d);
					if (lo.Any)
						Loadout = lo;
				}
			}
			else if (source is EntitySource_Parent parent && parent.Entity is Projectile pp && pp.TryGetGlobalProjectile(out InlayProjectile g) && g.Loadout != null) {
				Loadout = g.Loadout;
				Child = true;
			}
		}

		public override bool OnTileCollide(Projectile projectile, Vector2 oldVelocity)
		{
			// U2 棱镜: a main shot that ends against a block counts. (A shot that bounces off it counts every time it touches.)
			if (Loadout != null && !Child && projectile.owner == Main.myPlayer)
				Main.LocalPlayer.GetModPlayer<InlayPlayer>().PrismImpact(projectile, Loadout, null);
			return true;
		}
	}
}
