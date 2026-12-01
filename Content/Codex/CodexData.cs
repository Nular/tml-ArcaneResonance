using ArcaneResonance.Content.Research;

namespace ArcaneResonance.Content.Codex
{
	/// <summary>
	/// The entry table. One partial file per category (CodexData.Guide.cs ...): each has a method that calls
	/// <see cref="CodexRegistry.Add"/> for its pages. Text is in the Codex hjson files, not here.
	/// </summary>
	public static partial class CodexData
	{
		public static void Register()
		{
			// Display order of the tree. Names: Categories.{id}.Name in the hjson.
			foreach (string cat in new[] { "guide", "aspects", "research", "glyph", "alchemy", "herbs", "rite", "arcana", "world", "npc", "settings", "records" })
				CodexRegistry.AddCategory(cat);

			Guide();
		}

		private static void Guide()
		{
			CodexRegistry.Add("guide.home", "guide").Item<ArcaneCodex>().See("guide.prism", "guide.mirror");
			CodexRegistry.Add("guide.prism", "guide").Locked(CodexCond.Owned<ObservationPrism>()).Item<ObservationPrism>().See("guide.mirror");
			CodexRegistry.Add("guide.mirror", "guide").Locked(CodexCond.Scans(5)).See("guide.home");
		}
	}
}
