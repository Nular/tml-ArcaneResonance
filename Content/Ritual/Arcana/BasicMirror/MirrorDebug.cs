using ArcaneResonance.Content.Debug;
using ArcaneResonance.Content.Ritual.Arcana.GenericArcana;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.BasicMirror
{
	public sealed class MirrorDebug : ModSystem
	{
		public override void OnModLoad()
		{
			ArcaneDebugger.RegisterAction("折光镜幕：全套（阵材、祭品、染色晶体、4 枚秘印）",
				p => GenericDebug.Kit<GenericMirrorSigil>(p, RiteKind.MirrorBasic, "折光镜幕"));
		}
	}
}
