using ArcaneResonance.Common;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Content.Research;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using Terraria.UI;

namespace ArcaneResonance.Content.Codex
{
	/// <summary>
	/// The synthesis tree page (design m3-systems.md 3.3, 7 节 S4). Background is paper and a decorative border only
	/// (docs/art/m3/CodexTree/SynthesisTreePage.png); every circle and line is drawn here. Only layer 1 is reachable
	/// this round (<see cref="AspectTree.IsLayerOpen"/>); layers 2-4 show as locked grey dots (design "未解禁灰色").
	/// </summary>
	internal sealed class CodexSynthesisTreeView : UIElement
	{
		private readonly record struct Node(bool Root, int RootId, string Product, float Fx, float Fy);

		// Fractional layout on the background image; a first pass (positions, not final pixel art placement).
		private static readonly Node[] Nodes = {
			new(true, AspectRegistry.Fire, null, 0.14f, 0.14f),
			new(true, AspectRegistry.Water, null, 0.38f, 0.14f),
			new(true, AspectRegistry.Earth, null, 0.62f, 0.14f),
			new(true, AspectRegistry.Air, null, 0.86f, 0.14f),
			new(false, 0, "Life", 0.10f, 0.38f),
			new(false, 0, "Void", 0.27f, 0.38f),
			new(false, 0, "Order", 0.44f, 0.38f),
			new(false, 0, "Chaos", 0.61f, 0.38f),
			new(false, 0, "Magma", 0.78f, 0.38f),
			new(false, 0, "Mist", 0.92f, 0.38f),
			new(false, 0, "Growth", 0.14f, 0.62f),
			new(false, 0, "Crystalline", 0.335f, 0.62f),
			new(false, 0, "Decay", 0.53f, 0.62f),
			new(false, 0, "Storm", 0.725f, 0.62f),
			new(false, 0, "Light", 0.90f, 0.62f),
			new(false, 0, "Spirit", 0.38f, 0.82f),
			new(false, 0, "Frost", 0.62f, 0.82f),
			new(false, 0, "Aether", 0.50f, 0.95f),
		};

		public CodexSynthesisTreeView()
		{
			Width.Set(0f, 1f);
			Height.Set(300f, 0f);
		}

		private static ArcaneResonance Mod => ModContent.GetInstance<ArcaneResonance>();

		private static string TreeText(string suffix, string name) => Mod.GetLocalization($"Aspects.Tree.{suffix}.{name}", () => "").Value;

		/// <summary>
		/// The riddle of a node whose layer is open. Layers 1-3 read the main file's Aspects.Tree.Hint.*; the 以太 node (layer 4, M4 T2-F) has no key there
		/// (the main file is not this group's), so it reads M4F.Tree.AetherHint, which says the ingredients without naming the product.
		/// </summary>
		private static string HintOf(string product)
		{
			string text = TreeText("Hint", product);
			return text.Length == 0 && product == "Aether" ? Content.Ritual.Craft.M4FText.Get("Tree.AetherHint", "Two things meet that the world keeps apart: the daylight kept, and what the dead leave behind.").Value : text;
		}

		/// <summary>
		/// What a grey node says. The 以太 node (layer 4) says when it opens: layers 1-3 keep the one line of the main file ("higher things have no shape yet"),
		/// but the 以太 node's layer opens with the Moon Lord, and before that the card names that, not the ingredients.
		/// </summary>
		private static string LockedOf(string product, bool layerOpen)
		{
			if (product == "Aether" && !layerOpen)
				return Content.Ritual.Craft.M4FText.Get("Tree.AetherLocked", "A fifth thing is above the moon. It has no shape until the moon itself falls.").Value;
			return Mod.GetLocalization("Aspects.Tree.Locked", () => "").Value;
		}

		protected override void DrawSelf(SpriteBatch sb)
		{
			CalculatedStyle d = GetDimensions();
			Rectangle rect = d.ToRectangle();
			sb.Draw(UiTex.Get("SynthesisTreePage.png"), rect, Color.White);

			ArcanePlayer ap = Main.LocalPlayer.Arcane();
			bool noteDone = ap.IsUnlocked(S4ResearchIds.NoteAspectSynthesis);
			Point mouse = Main.MouseScreen.ToPoint();
			const float r = 11f;

			foreach (Node n in Nodes) {
				Vector2 p = new(rect.X + n.Fx * rect.Width, rect.Y + n.Fy * rect.Height);
				var hit = new Rectangle((int)(p.X - r), (int)(p.Y - r), (int)(r * 2), (int)(r * 2));
				bool hover = hit.Contains(mouse);

				if (n.Root) {
					ResearchPanel.DrawGem(sb, p, n.RootId, Color.White, 0.9f);
					if (hover)
						UiCard.Show(p, AspectRegistry.Get(n.RootId).DisplayName.Value, "", "");
					continue;
				}

				AspectRecipe recipe = AspectTree.RecipeOf(n.Product);
				bool layerOpen = recipe != null && AspectTree.IsLayerOpen(recipe.Layer);
				bool hasId = AspectRegistry.TryGet(n.Product, out AspectDef def);
				bool discovered = hasId && ap.HasDiscovered(def.Id);

				// shortcut: a flat square token stands in for a drawn circle; the UI branch's final art can redraw this.
				if (discovered) {
					ResearchPanel.DrawGem(sb, p, def.Id, Color.White, 0.9f);
					if (hover)
						UiCard.Show(p, def.DisplayName.Value, "", TreeText("Why", n.Product));
				}
				else if (layerOpen && noteDone) {
					UiDraw.Rect(sb, hit, new Color(170, 150, 110));
					// M5 B: scale 1 (a 22 px node cannot hold "?+?" at that scale); the hover card still says "? + ?"
					UiDraw.Text(sb, "?", p - new Vector2(UiDraw.Width("?", 1f) / 2f, UiDraw.LineHeight(1f) / 2f), Ink.Soft, 1f);
					if (hover)
						UiCard.Show(p, "？＋？", "", HintOf(n.Product));
				}
				else {
					UiDraw.Rect(sb, hit, new Color(110, 100, 94));
					if (hover)
						UiCard.Show(p, "？", "", LockedOf(n.Product, layerOpen));
				}
			}
		}
	}
}
