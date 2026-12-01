using ArcaneResonance.Common.Research;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.World
{
	/// <summary>
	/// C2 research ids (prefix C.M2b., plan.md 2.3). Registered once from OnModLoad.
	/// shortcut: no research note unlocks them yet (notes belong to A1 / the integrator, see docs/dev/m2/m2-c2.md "需集成");
	/// until then the debugger's "unlock all M2 research" opens them.
	/// </summary>
	public sealed class LeyResearchIds : ModSystem
	{
		/// <summary>占卜叉 and 灵视护符.</summary>
		public const string Divining = "C.M2b.Divining";
		/// <summary>灵桩.</summary>
		public const string LeyStake = "C.M2b.LeyStake";
		/// <summary>唤风基座: call wind, calm wind, stop rain.</summary>
		public const string Wind = "C.M2b.Wind";
		/// <summary>晨昏基座: dawn, dusk, end the blood moon.</summary>
		public const string Twilight = "C.M2b.Twilight";
		/// <summary>锁月相 (on the dusk pedestal with an Order crystal in the core).</summary>
		public const string MoonLock = "C.M2b.MoonLock";

		public override void OnModLoad() => ResearchIds.RegisterM2(Divining, LeyStake, Wind, Twilight, MoonLock);
	}
}
