using System;

namespace ArcaneResonance.Common.Aura
{
	/// <summary>
	/// One step of aura spread and recovery (chosen-design 3.3 / 8.1). Pure grid math, server / single player only.
	///   aura:       the deviation from Base (drain or surplus) spreads to the 4 neighbours (5% each per step)
	///               and fades by 2.5% per step (at least 1), so every disturbance heals back to the natural level.
	///   dissonance: spreads 2.5% to each neighbour and fades by 2% per step (at least 2), so it heals too.
	/// With one step every 5 s, a -100 drain is mostly gone after about 3 minutes and 150 dissonance after about 5.
	/// Cells that did not change are not reported, so a settled world sends nothing.
	/// </summary>
	public static class AuraFlow
	{
		private const int AuraSpreadDiv = 20;   // 1/20 = 5% per neighbour
		private const int AuraFadeDiv = 40;     // 2.5%
		private const int DisSpreadDiv = 40;    // 2.5% per neighbour
		private const int DisFadeDiv = 50;      // 2%
		private const int DisFadeMin = 2;

		private static int[] dev = Array.Empty<int>(), next = Array.Empty<int>();

		/// <summary>Runs one step; <paramref name="changed"/> is called with each cell index whose values changed.</summary>
		public static void Step(AuraGrid g, Action<int> changed)
		{
			int n = g.Aura.Length;
			if (dev.Length != n) {
				dev = new int[n];
				next = new int[n];
			}

			// ---- aura: diffuse and fade the deviation from Base ----
			for (int i = 0; i < n; i++)
				dev[i] = g.Aura[i] - g.Base[i];
			Diffuse(g, AuraSpreadDiv);
			for (int i = 0; i < n; i++) {
				int v = Fade(next[i], AuraFadeDiv, 1);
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
