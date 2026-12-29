using ArcaneResonance.Content.Debug;
using ArcaneResonance.Content.Ritual.Arcana.GenericArcana;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.BasicAnchor
{
	public sealed class AnchorDebug : ModSystem
	{
		public override void OnModLoad()
		{
			ArcaneDebugger.RegisterAction("稳足锚：全套（阵材、祭品、染色晶体、4 枚秘印）",
				p => GenericDebug.Kit<GenericAnchorSigil>(p, RiteKind.AnchorBasic, "稳足锚"));
		}
	}
}
