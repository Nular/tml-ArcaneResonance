using System;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Content.Ritual;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using static ArcaneResonance.Content.Alchemy.CrystalTE;

namespace ArcaneResonance.Content.Alchemy
{
	internal enum CrystalSource
	{
		Magma, Frost, Withering, Discord, Tower, Node, Lava, Honey, Water, Shimmer, Tendency, Soil, Earth
	}

	/// <summary>Keep the cause and the unsorted pair together. CrystalData sorts by id, which can swap the
	/// two aspects and lose the distinction between the surroundings and the ground.</summary>
	internal readonly record struct CrystalReading(CrystalSource Source, int Primary, int Secondary)
	{
		internal CrystalData Preview(bool known) =>
			new(Primary, Hidden(known) ? AspectRegistry.None : Secondary, 0, 2);

		// Withering takes its second aspect from this world's Plantera roll. Never hint at it through the icon either.
		internal bool Hidden(bool known) => Source == CrystalSource.Withering && !known;

		internal bool Ordinary => Source is not (CrystalSource.Magma or CrystalSource.Frost or CrystalSource.Withering or CrystalSource.Discord);

		/// <summary>One controlled change. Only suggest a different base if the main influence is independent
		/// of that base. Changing it must actually produce a different crystal.</summary>
		internal int? SuggestedBase(int aura)
		{
			if (!Ordinary || Source is CrystalSource.Soil or CrystalSource.Earth || aura < DrainedAura || aura >= OrderAura)
				return null;
			if (Primary == AspectRegistry.Fire && Secondary != AspectRegistry.Order)
				return TileID.Glass;
			if (Primary == AspectRegistry.Water && Secondary != AspectRegistry.Earth)
				return TileID.Stone;
			return null;
		}
	}

	/// <summary>Read-only. Both a live tier-up and an unplanted seed call this, with the aura of the target tile.</summary>
	internal static class CrystalGrowth
	{
		internal static int Rate(int aura) => aura < DrainedAura ? 0 : aura / 10;

		internal static int? SecondsLeft(int progress, int aura)
		{
			int rate = Rate(aura);
			return rate == 0 ? null : (ProgressPerTier - Math.Clamp(progress, 0, ProgressPerTier) + rate - 1) / rate;
		}

		internal static CrystalReading Read(int x, int y, int aura)
		{
			int ground = WorldGen.InWorld(x, y + 1) && Main.tile[x, y + 1].HasTile ? Main.tile[x, y + 1].TileType : -1;
			var center = new Vector2(x * 16 + 8, y * 16 + 8);
			if (y >= Main.maxTilesY - 200 && ground is TileID.Hellstone or TileID.Ash &&
				AspectRegistry.TryGet("Magma", out AspectDef magma)) {
				bool order = aura >= MagmaOrderAura && AuraNodes.TryNearest(center, MagmaNodeRange * 16, out _);
				return new(CrystalSource.Magma, magma.Id, order ? AspectRegistry.Order : AspectRegistry.None);
			}
			if (ground is TileID.SnowBlock or TileID.IceBlock && AspectTree.IsLayerOpen(3) &&
				AspectRegistry.TryGet("Frost", out AspectDef frost))
				return new(CrystalSource.Frost, frost.Id, AspectRegistry.None);
			if (y > Main.worldSurface && ground is TileID.JungleGrass or TileID.Mud && NearEvil(x, y)) {
				int other = AspectRegistry.Void;
				if (Signatures.Get(NPCID.Plantera) is { Aspects.Length: > 1 } sig && sig.Aspects[1] != AspectRegistry.Life)
					other = sig.Aspects[1];
				return new(CrystalSource.Withering, AspectRegistry.Life, other);
			}
			if (ground >= 0 && Dissonance.IsDiscordTile(ground))
				return new(CrystalSource.Discord, AspectRegistry.Chaos, AspectRegistry.Void);

			int soil = ground >= 0 ? SoilAspect(ground) : AspectRegistry.None;
			CrystalReading Pair(CrystalSource source, int main) => PairWithSoil(source, main, aura, soil);

			if (TuningTowers.TryNearest(new Point(x, y), NearRange, out TowerInfo tower) && tower.Aspect != AspectRegistry.None)
				return Pair(CrystalSource.Tower, tower.Aspect);
			if (AuraNodes.TryNearest(center, NearRange * 16, out AuraNode node) && node.Aspect != AspectRegistry.None)
				return Pair(CrystalSource.Node, node.Aspect);

			// Preserve the established scan order if several liquids are in range.
			for (int i = x - NearRange; i <= x + NearRange; i++) {
				for (int j = y - NearRange; j <= y + NearRange; j++) {
					if (!WorldGen.InWorld(i, j))
						continue;
					Tile t = Main.tile[i, j];
					if (t.LiquidAmount == 0)
						continue;
					return t.LiquidType switch {
						LiquidID.Lava => Pair(CrystalSource.Lava, AspectRegistry.Fire),
						LiquidID.Honey => Pair(CrystalSource.Honey, AspectRegistry.Life),
						LiquidID.Shimmer => Pair(CrystalSource.Shimmer, AspectRegistry.Water),
						_ => Pair(CrystalSource.Water, AspectRegistry.Water),
					};
				}
			}
			int tendency = TuningTowers.EffectiveTendency(AuraGrid.CellOfTile(x, y));
			if (tendency != AspectRegistry.None)
				return Pair(CrystalSource.Tendency, tendency);
			return soil != AspectRegistry.None ? Pair(CrystalSource.Soil, soil) : Pair(CrystalSource.Earth, AspectRegistry.Earth);
		}

		internal static CrystalReading PairWithSoil(CrystalSource source, int main, int aura, int soil)
		{
			int other = aura >= OrderAura ? AspectRegistry.Order : soil;
			return new(source, main, main == other ? AspectRegistry.None : other);
		}

		private static bool NearEvil(int x, int y)
		{
			if (!WorldGen.InWorld(x, y, WitherRange + 1))
				return false;
			for (int i = x - WitherRange; i <= x + WitherRange; i++) {
				for (int j = y - WitherRange; j <= y + WitherRange; j++) {
					Tile t = Main.tile[i, j];
					if (t.HasTile && (TileID.Sets.Corrupt[t.TileType] || TileID.Sets.Crimson[t.TileType]))
						return true;
				}
			}
			return false;
		}
	}
}
