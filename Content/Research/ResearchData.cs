using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Research;
using Terraria.ID;

namespace ArcaneResonance.Content.Research
{
	/// <summary>One scannable kind: first scan gives the full points, later scans give nothing (slice simplification).</summary>
	public sealed record ScanTarget(string Key, (int aspect, int amount)[] Points);

	/// <summary>One fixed research note (M1 uses fixed notes, chosen-design 3.1).</summary>
	public sealed record ResearchNote(string Id, (int aspect, int amount)[] Cost, string[] Unlocks);

	/// <summary>
	/// Data tables of the research line. Slice content: one scannable (a placed torch) and one note (Mirror).
	/// A extends these tables; the shape stays.
	/// </summary>
	public static class ResearchData
	{
		public static readonly Dictionary<int, ScanTarget> TileTargets = new() {
			[TileID.Torches] = new ScanTarget("Tile/Torches", new[] { (AspectRegistry.Fire, 4), (AspectRegistry.Order, 4) }),
		};

		public static readonly ResearchNote MirrorNote = new(
			ResearchIds.NoteMirror,
			new[] { (AspectRegistry.Fire, 3), (AspectRegistry.Order, 3) },
			new[] { ResearchIds.HerbEmberbloom, ResearchIds.CrystalSeed, ResearchIds.DiagramMirror, ResearchIds.ArcanumMirrorVeil });

		public static readonly ResearchNote[] Notes = { MirrorNote };
	}
}
