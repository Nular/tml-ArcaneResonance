using ArcaneResonance.Content.Debug;
using ArcaneResonance.Content.Ritual.Arcana.GenericArcana;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.BasicSummon
{
	public sealed class SummonDebug : ModSystem
	{
		public override void OnModLoad()
		{
			ArcaneDebugger.RegisterAction("拾遗铃：全套（阵材、祭品、染色晶体、4 枚秘印）",
				p => GenericDebug.Kit<GenericSummonSigil>(p, RiteKind.SummonBasic, "拾遗铃"));
		}
	}
}
