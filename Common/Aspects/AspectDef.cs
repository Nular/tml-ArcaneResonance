using Microsoft.Xna.Framework;
using Terraria.Localization;

namespace ArcaneResonance.Common.Aspects
{
	/// <summary>
	/// One aspect (魔素). Base aspects have no parents; a composite has exactly two parents.
	/// Ids are runtime indices and are only stable within one load; save files store <see cref="Name"/>.
	/// </summary>
	public sealed class AspectDef
	{
		public int Id { get; internal set; }

		/// <summary>Stable code name, also the localization key segment and the save key.</summary>
		public string Name { get; }

		/// <summary>Main colour used by FX and UI.</summary>
		public Color Color { get; }

		/// <summary>FX rule (chosen-design 6.3): true = glows and adds light, false = lit body that darkens in shadow.</summary>
		public bool Glows { get; }

		public int ParentA { get; } = -1;
		public int ParentB { get; } = -1;

		public bool IsComposite => ParentA >= 0;

		/// <summary>Localized name, key Mods.ArcaneResonance.Aspects.{Name}.DisplayName.</summary>
		public LocalizedText DisplayName { get; internal set; }

		internal AspectDef(string name, Color color, bool glows, int parentA = -1, int parentB = -1)
		{
			Name = name;
			Color = color;
			Glows = glows;
			ParentA = parentA;
			ParentB = parentB;
		}

		public override string ToString() => Name;
	}
}
