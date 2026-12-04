using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>
	/// The art session's effect textures for the four ultimates and two forbidden forms (M4 T4, docs/art/m4/manifest.md), in Content/Glyphs/Fx/. Client only, loaded on first use.
	/// The projectiles keep drawing their glow, trail and rings by code and put these on top of / inside them:
	///   UltSunProj 30x30 (焚日 小日)   UltStarProj 18x18 (碎星 星屑)   UltNebulaProj 40x40 (星云坠 云团)   UltMeteorProj 32x36 (星陨 陨星，头在左下)
	///   VoidDotProj 16x16 (虚步的虚点)   EclipsePillar 24x96 (星蚀柱，纵向周期 16 px，可竖向平铺)
	/// </summary>
	public static class GlyphFxArt
	{
		private static Texture2D sun, star, nebula, meteor, voidDot, pillar;

		public static Texture2D Sun => sun ??= Load("UltSunProj");

		public static Texture2D Star => star ??= Load("UltStarProj");

		public static Texture2D Nebula => nebula ??= Load("UltNebulaProj");

		public static Texture2D Meteor => meteor ??= Load("UltMeteorProj");

		public static Texture2D VoidDot => voidDot ??= Load("VoidDotProj");

		public static Texture2D Pillar => pillar ??= Load("EclipsePillar");

		private static Texture2D Load(string name) => ModContent.Request<Texture2D>("ArcaneResonance/Content/Glyphs/Fx/" + name).Value;
	}
}
