using System;
using System.Collections.Generic;
using System.Reflection;
using ArcaneResonance.Content.Glyphs.UI;
using ArcaneResonance.Content.Research;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.UI;

namespace ArcaneResonance.Common
{
	/// <summary>
	/// F1: one place that knows which big panels of this mod are open (research table, glyph assembly, true name book,
	/// codex). Opening one closes the others, and while any is open the HUD layers that would draw over it are switched off.
	/// </summary>
	public sealed class ArcaneUi : ModSystem
	{
		public const string GuardLayerName = "ArcaneResonance: UI Guard";

		// Vanilla text layers that sit in the corners of the screen. Switched off while one of our panels is open.
		private static readonly HashSet<string> HiddenVanilla = new() {
			"Vanilla: Info Accessories Bar", "Vanilla: Debug Stuff", "Vanilla: Diagnose Net", "Vanilla: Diagnose Video",
		};

		// Layers of other mods that must stay (cursor, hover text, chat, tooltips).
		private static readonly string[] KeepWords = { "Cursor", "Mouse", "Hover", "Tooltip", "Chat", "Pointer" };

		private static FieldInfo codexUi;
		private static bool codexLookedUp;

		public static bool CodexOpen
		{
			get {
				// shortcut: reads CodexUISystem's private user interface by name (Codex.cs belongs to another group).
				// Replace with a CodexUISystem.IsOpen property once that file has one.
				if (!codexLookedUp) {
					codexLookedUp = true;
					codexUi = typeof(CodexUISystem).GetField("ui", BindingFlags.NonPublic | BindingFlags.Static);
				}
				return (codexUi?.GetValue(null) as UserInterface)?.CurrentState != null;
			}
		}

		/// <summary>True while any large panel of this mod is on screen.</summary>
		public static bool AnyOpen => ResearchUISystem.IsOpen || GlyphAssemblySystem.IsOpen || TrueNameUISystem.IsOpen || CodexOpen;

		private static int lastMask;

		private static int OpenMask() =>
			(ResearchUISystem.IsOpen ? 1 : 0) | (GlyphAssemblySystem.IsOpen ? 2 : 0) | (TrueNameUISystem.IsOpen ? 4 : 0) | (CodexOpen ? 8 : 0);

		/// <summary>
		/// Two panels must never be open together. The one that opened last stays; the others close.
		/// Done here, once per tick, so the panels' own files (and the codex file) need no change.
		/// </summary>
		public override void UpdateUI(GameTime gameTime)
		{
			int mask = OpenMask();
			if ((mask & (mask - 1)) != 0) {
				int fresh = mask & ~lastMask;
				int keep = fresh != 0 ? fresh & -fresh : mask & -mask; // lowest bit of the newly opened ones, else the lowest open
				if ((mask & 1) != 0 && keep != 1)
					ResearchUISystem.Close();
				if ((mask & 2) != 0 && keep != 2)
					GlyphAssemblySystem.Close();
				if ((mask & 4) != 0 && keep != 4)
					TrueNameUISystem.Toggle();
				if ((mask & 8) != 0 && keep != 8)
					CodexUISystem.Toggle();
				mask = keep;
			}
			lastMask = mask;
		}
		public override void Unload()
		{
			codexUi = null;
			codexLookedUp = false;
		}

		public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
		{
			// The list is shared with every mod that comes after this one, so the layer looks at the full list when it runs.
			layers.Insert(0, new LegacyGameInterfaceLayer(GuardLayerName, () => {
				if (AnyOpen)
					HideHud(layers);
				return true;
			}, InterfaceScaleType.UI));
		}

		private static void HideHud(List<GameInterfaceLayer> layers)
		{
			foreach (GameInterfaceLayer layer in layers) {
				string name = layer.Name;
				if (name == null || name == GuardLayerName)
					continue;
				if (name.StartsWith("Vanilla:", StringComparison.Ordinal)) {
					if (HiddenVanilla.Contains(name))
						layer.Active = false;
				}
				else if (name.StartsWith("ArcaneResonance:", StringComparison.Ordinal)) {
					if (name.Contains("Aura HUD", StringComparison.Ordinal))
						layer.Active = false;
				}
				else if (!ContainsAny(name, KeepWords))
					layer.Active = false;
			}
		}

		private static bool ContainsAny(string name, string[] words)
		{
			foreach (string w in words) {
				if (name.Contains(w, StringComparison.OrdinalIgnoreCase))
					return true;
			}
			return false;
		}
	}
}
