using ArcaneResonance.Content.Debug;
using ArcaneResonance.Content.Ritual.Arcana.GenericArcana;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.BasicBind
{
	public sealed class BindDebug : ModSystem
	{
		public override void OnModLoad()
		{
			ArcaneDebugger.RegisterAction("缚足链：全套（阵材、祭品、染色晶体、4 枚秘印）",
				p => GenericDebug.Kit<GenericBlockSigil>(p, RiteKind.BindBasic, "缚足链"));
		}
	}
}
