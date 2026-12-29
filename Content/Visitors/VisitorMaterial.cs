using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Visitors.Curator;
using ArcaneResonance.Content.Visitors.Moth;
using ArcaneResonance.Content.Visitors.Ray;
using Microsoft.Xna.Framework;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria;

namespace ArcaneResonance.Content.Visitors
{
	/// <summary>The first specimen teaches the bearer a glyph. Sharing the item shares the discovery.</summary>
	public abstract class VisitorMaterial : ModItem
	{
		protected abstract GlyphId Lesson { get; }

		// Watching the visitor with the book and examining its gift teach the same thing.
		internal static VisitorMaterial For(int npcType)
		{
			if (npcType == ModContent.NPCType<TwinbloomMoth>())
				return ModContent.GetInstance<TwinBud>();
			if (npcType == ModContent.NPCType<StarwellRay>())
				return ModContent.GetInstance<TideBladder>();
			if (npcType == ModContent.NPCType<MisboundCurator>())
				return ModContent.GetInstance<CarbonLeaf>();
			return null;
		}

		internal GlyphDef Glyph => GlyphTable.Get(Lesson);
		internal string Observation => this.GetLocalization("Observation").Value;
		internal FieldStudy Study(ArcanePlayer player) => new FieldStudy(Glyph).Learn(player);

		public override void UpdateInventory(Player player)
		{
			if (player.whoAmI == Main.myPlayer)
				Teach(player);
		}

		internal bool Teach(Player player)
		{
			FieldStudy learned = Study(player.Arcane());
			if (!learned.Any)
				return false;
			Color ink = Color.Lerp(learned.Color, Color.White, 0.4f);
			CombatText.NewText(player.Hitbox, ink, learned.Name);
			Main.NewText(learned.Lesson, ink);
			SoundEngine.PlaySound(SoundID.Item4 with { Pitch = 0.45f }, player.Center);
			return true;
		}
	}
}
