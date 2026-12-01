using System;
using System.Linq;
using System.Runtime.CompilerServices;
using Terraria.ModLoader;

namespace ArcaneResonance.Common
{
	/// <summary>
	/// M2-9: runs every static initialiser of this mod once, right after content is set up (client and server alike), and logs
	/// each one that throws, by type name. A broken static field (for example a MagicCircle layer with bad arguments) used to
	/// show up only on the first frame that touched the type, as a type-initializer error every frame. Now it is one log line at
	/// load, with the real cause. Nothing here changes behaviour: a type initialiser runs once either way.
	/// </summary>
	public sealed class StaticInitCheck : ModSystem
	{
		public override void PostSetupContent()
		{
			int failed = 0;
			foreach (Type type in Mod.Code.GetTypes().Where(t => !t.IsGenericTypeDefinition && !t.ContainsGenericParameters)) {
				try {
					RuntimeHelpers.RunClassConstructor(type.TypeHandle);
				}
				catch (Exception e) {
					failed++;
					Mod.Logger.Error($"Static initialiser of {type.FullName} failed: {(e is TypeInitializationException { InnerException: { } inner } ? inner : e)}");
				}
			}
			if (failed > 0)
				Mod.Logger.Error($"{failed} static initialiser(s) failed; the effects that use them will not draw.");
		}
	}
}
