using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Research;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.World.Tuning
{
	/// <summary>
	/// M3 T2-A research ids (prefixes C.M3t. and B.M3e., reserved in T0 0-6) and where normal play reaches them.
	/// Registered from OnModLoad through the T0 ports; the unlocks hang on two existing M2 notes through
	/// <see cref="ResearchData.RegisterUnlock"/> (no shared research file is edited):
	///   Tower     note "灵脉" (A1ResearchIds.NoteLey): the tuning tower item, its recipe and codex page;
	///   PoolTune  note "酿造" (A1ResearchIds.NoteBrewing): the tuning slot of the mana pool (codex page);
	///   DeepPool  the same note: the deep pool upgrade recipe (the recipe also asks for all three mechanical bosses down).
	/// shortcut: one note per branch (like M2Unlocks) until the progression is tuned; the slots themselves are not gated server side.
	/// </summary>
	public sealed class TuningResearch : ModSystem
	{
		public const string Tower = "C.M3t.Tower";
		public const string PoolTune = "B.M3e.PoolTune";
		public const string DeepPool = "B.M3e.DeepPool";

		public static readonly string[] All = { Tower, PoolTune, DeepPool };

		public override void OnModLoad() => ResearchIds.RegisterM2(All);

		public override void PostSetupContent()
		{
			ResearchData.RegisterUnlock(A1ResearchIds.NoteLey, Tower);
			ResearchData.RegisterUnlock(A1ResearchIds.NoteBrewing, PoolTune, DeepPool);
		}

		public override void SetStaticDefaults()
		{
			// ResearchText reads Research.Names.{id with dots as underscores}; the English default is fixed here, the zh text is in the group hjson.
			Mod.GetLocalization("Research.Names." + Tower.Replace('.', '_'), () => "Tuning tower");
			Mod.GetLocalization("Research.Names." + PoolTune.Replace('.', '_'), () => "Tuned mana pool");
			Mod.GetLocalization("Research.Names." + DeepPool.Replace('.', '_'), () => "Deep pool");
		}
	}
}
