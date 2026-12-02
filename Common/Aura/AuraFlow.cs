using System;

namespace ArcaneResonance.Common.Aura
{
	/// <summary>
	/// One step of aura spread and recovery (chosen-design 3.3 / 8.1). Pure grid math, server / single player only.
	///   aura:       the deviation from Base (drain or surplus) spreads to the 4 neighbours (5% each per step) every step.
	///               A surplus fades by 2.5% per step (at least 1). A drain (M3 S2, design 2.4 R3) only fades on steps
	///               where (stepCount + cell index) % m == 0, m = 1 + floor(dissonance/250): the higher the cell's
	///               dissonance, the less often it heals, down to 1/5 speed at dissonance 1000. Diffusion is never
	///               gated, so a small drain is still smoothed out quickly by its neighbours; R3 only slows recovery of
	///               a whole drained area.
	///   dissonance: spreads 2.5% to each neighbour and fades by 2% per step (at least 2), so it heals too.
	/// With one step every 5 s, a -100 drain with no dissonance is mostly gone after about 3 minutes; at dissonance 1000
	/// a -100 drain over a whole area takes about 5x as long (design 2.4.1).
	/// Cells that did not change are not reported, so a settled world sends nothing.
	/// </summary>
	public static class AuraFlow
	{
		private const int AuraSpreadDiv = 20;   // 1/20 = 5% per neighbour
		private const int AuraFadeDiv = 40;     // 2.5%
		private const int DisSpreadDiv = 40;    // 2.5% per neighbour
		private const int DisFadeDiv = 50;      // 2%
		private const int DisFadeMin = 2;
		/// <summary>R3: dissonance per extra step between two heals of a drain (250 -> every 2nd step, 1000 -> every 5th).</summary>
		private const int SlowRecoverPer = 250;

		private static int[] dev = Array.Empty<int>(), next = Array.Empty<int>();
		private static int stepCount;

		/// <summary>Resets the staggering counter (world unload); the stagger pattern itself needs no save data.</summary>
		public static void Reset() => stepCount = 0;

		/// <summary>Runs one step; <paramref name="changed"/> is called with each cell index whose values changed.</summary>
		public static void Step(AuraGrid g, Action<int> changed)
		{
			int n = g.Aura.Length;
			if (dev.Length != n) {
				dev = new int[n];
				next = new int[n];
			}
			stepCount++;

			// ---- aura: diffuse every step; fade the deviation from Base (drains slowed by R3, surpluses every step) ----
			for (int i = 0; i < n; i++)
				dev[i] = g.Aura[i] - g.Base[i];
			Diffuse(g, AuraSpreadDiv);
			for (int i = 0; i < n; i++) {
				int d = next[i];
				int v = d;
				if (d < 0) {
					int m = 1 + g.Dissonance[i] / SlowRecoverPer;
					if ((stepCount + i) % m == 0)
						v = Fade(d, AuraFadeDiv, 1);
				}
				else
					v = Fade(d, AuraFadeDiv, 1);
				int aura = Math.Clamp(g.Base[i] + v, 0, AuraGrid.MaxValue);
				if (aura != g.Aura[i]) {
					g.Aura[i] = (ushort)aura;
					changed(i);
				}
			}

			// ---- dissonance: diffuse and fade toward 0 ----
			for (int i = 0; i < n; i++)
				dev[i] = g.Dissonance[i];
			Diffuse(g, DisSpreadDiv);
			for (int i = 0; i < n; i++) {
				int v = Math.Clamp(Fade(next[i], DisFadeDiv, DisFadeMin), 0, AuraGrid.MaxValue);
				if (v != g.Dissonance[i]) {
					g.Dissonance[i] = (ushort)v;
					changed(i);
				}
			}
		}

		// next[i] = dev[i] + sum over in-bounds neighbours of (dev[j] - dev[i]) / div. Explicit, stable for div > 8.
		private static void Diffuse(AuraGrid g, int div)
		{
			int w = g.Width, h = g.Height;
			for (int y = 0; y < h; y++) {
				for (int x = 0; x < w; x++) {
					int i = y * w + x;
					int d = dev[i];
					int flow = 0;
					if (x > 0)
						flow += dev[i - 1] - d;
					if (x < w - 1)
						flow += dev[i + 1] - d;
					if (y > 0)
						flow += dev[i - w] - d;
					if (y < h - 1)
						flow += dev[i + w] - d;
					next[i] = d + flow / div;
				}
			}
		}

		private static int Fade(int v, int div, int min)
		{
			if (v > 0)
				return Math.Max(0, v - Math.Max(min, v / div));
			if (v < 0)
				return Math.Min(0, v + Math.Max(min, -v / div));
			return 0;
		}
	}
}
