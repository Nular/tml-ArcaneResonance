using System;
using System.Collections.Generic;
using ArcaneResonance.Content.Glyphs.UI;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Codex;
using ArcaneResonance.Content.Debug;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Hammers;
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

		/// <summary>The codex panel (M2-F2 gave CodexUISystem a public IsOpen).</summary>
		public static bool CodexOpen => CodexUISystem.IsOpen;

		/// <summary>True while any large panel of this mod is on screen.</summary>
		public static bool AnyOpen => ResearchUISystem.IsOpen || GlyphAssemblySystem.IsOpen || TrueNameUISystem.IsOpen || CodexOpen || VigilUI.IsOpen || DebugMenu.IsOpen || BrewingUI.IsOpen;

		private static int lastMask;

		private static int OpenMask() =>
			(ResearchUISystem.IsOpen ? 1 : 0) | (GlyphAssemblySystem.IsOpen ? 2 : 0) | (TrueNameUISystem.IsOpen ? 4 : 0) | (CodexOpen ? 8 : 0) | (VigilUI.IsOpen ? 16 : 0) | (DebugMenu.IsOpen ? 32 : 0) | (BrewingUI.IsOpen ? 64 : 0);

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
				if ((mask & 16) != 0 && keep != 16)
					VigilUI.Close();
				if ((mask & 32) != 0 && keep != 32)
					DebugMenu.Close();
				if ((mask & 64) != 0 && keep != 64)
					BrewingUI.Close();
				mask = keep;
			}
			lastMask = mask;
		}

		// F6 (review F5 must-fix 1): vanilla builds its interface layer objects once and reuses them every frame, so a layer
		// switched off here stayed off for the whole session. Now every layer this class switches off is remembered, switched
		// back on at the start of the next frame, and switched off again only while a panel is still open. A layer somebody else
		// had already switched off is never touched, so it is never switched on by us either.
		private static readonly List<GameInterfaceLayer> hidden = new();

		private static void RestoreHud()
		{
			foreach (GameInterfaceLayer layer in hidden)
				layer.Active = true;
			hidden.Clear();
		}

		public override void Unload() => RestoreHud();

		public override void OnWorldUnload() => RestoreHud();

		public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
		{
			// The list is shared with every mod that comes after this one, so the layer looks at the full list when it runs.
			layers.Insert(0, new LegacyGameInterfaceLayer(GuardLayerName, () => {
				RestoreHud();
				if (AnyOpen)
					HideHud(layers);
				return true;
			}, InterfaceScaleType.UI));
		}

		private static void HideHud(List<GameInterfaceLayer> layers)
		{
			foreach (GameInterfaceLayer layer in layers) {
				string name = layer.Name;
				if (name == null || name == GuardLayerName || !layer.Active)
					continue;
				bool off;
				if (name.StartsWith("Vanilla:", StringComparison.Ordinal))
					off = HiddenVanilla.Contains(name);
				else if (name.StartsWith("ArcaneResonance:", StringComparison.Ordinal))
					off = name.Contains("Aura HUD", StringComparison.Ordinal);
				else
					off = !ContainsAny(name, KeepWords);
				if (off) {
					layer.Active = false;
					hidden.Add(layer);
				}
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
