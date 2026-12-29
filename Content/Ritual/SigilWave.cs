using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Content.Glyphs;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual
{
	/// <summary>One expanding imprint from the crystal. Carries the familiar glyph effects on hit,
	/// without applying their tile edits or firing any secondary spell from the book.</summary>
	public sealed class SigilWave : GlyphSpellProj
	{
		private const int Travel = 26, Fade = 9;
		private const float Thickness = 24f;

		internal static int Reach(CrystalData core) => 6 + 2 * core.Tier;

		internal static SpellChain Imprint(CrystalData core)
		{
			GlyphId first = GlyphId.None, second = GlyphId.None, third = GlyphId.None;
			void Add(GlyphId glyph)
			{
				if (glyph == GlyphId.None || glyph == first || glyph == second)
					return;
				if (first == GlyphId.None) first = glyph;
				else if (second == GlyphId.None) second = glyph;
				else if (third == GlyphId.None) third = glyph;
			}
			void Read(int aspect)
			{
				if (aspect == M4BIds.AspectAether) {
					Add(GlyphId.Light);
					Add(GlyphId.Bind);
				}
				else
					Add(SpellBalance.ConvertGlyph(aspect));
			}
			if (!core.IsEmpty) {
				Read(core.AspectA);
				Read(core.AspectB);
				Read(core.AspectC);
			}
			return new SpellChain(GlyphId.Self, first, second, third);
		}

		internal static string Describe(CrystalData core)
		{
			var names = new List<string>(3);
			Span<GlyphId> line = stackalloc GlyphId[SpellChain.MaxLength];
			int count = Imprint(core).Glyphs(line);
			for (int i = 1; i < count; i++)
				names.Add(GlyphTable.Get(line[i]).DisplayName.Value);
			return RitualNet.Text("Rite.Wave").Format(Reach(core), string.Join(" · ", names));
		}

		internal static void Release(Player player, IEntitySource source, CrystalData core)
		{
			SpellChain line = Imprint(core);
			var code = new SpellCode(line, core.Tier, core.AspectA, false);
			int damage = (int)player.GetTotalDamage(DamageClass.Magic).ApplyTo(12 + core.Tier * 8 + core.Quality / 5);
			Projectile.NewProjectile(source, player.Center, Vector2.Zero, ModContent.ProjectileType<SigilWave>(), damage,
				1f, player.whoAmI, code.PackChain(), Reach(core), code.PackMeta());
		}

		protected override bool Lands => false;

		protected override void Defaults()
		{
			Projectile.width = Projectile.height = 8;
			Projectile.penetrate = -1;
			Projectile.timeLeft = Travel + Fade;
			Projectile.tileCollide = false;
			Projectile.localNPCHitCooldown = -1;
		}

		private float Progress => Math.Clamp((Travel + Fade - Projectile.timeLeft + 1f) / Travel, 0f, 1f);
		private float Radius => Projectile.ai[1] * 16f * Progress;
		public override bool? CanDamage() => Projectile.timeLeft <= Fade ? false : null;

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			Vector2 p = Projectile.Center;
			Vector2 nearest = Vector2.Clamp(p, targetHitbox.TopLeft(), targetHitbox.BottomRight());
			float near = Vector2.DistanceSquared(p, nearest);
			Vector2 far = new(Math.Max(Math.Abs(p.X - targetHitbox.Left), Math.Abs(p.X - targetHitbox.Right)),
				Math.Max(Math.Abs(p.Y - targetHitbox.Top), Math.Abs(p.Y - targetHitbox.Bottom)));
			float radius = Radius;
			return near <= radius * radius && (radius <= Thickness || far.LengthSquared() >= (radius - Thickness) * (radius - Thickness));
		}

		public override bool PreDraw(ref Color lightColor)
		{
			if (!FxPrim.Ready)
				return false;
			Vector2 c = Projectile.Center;
			float r = Radius;
			float k = FxSafety.Intensity(Projectile.owner, c, r) * Math.Min(1f, Projectile.timeLeft / (float)Fade);
			var look = new SpellLook(Code);
			float spin = Progress * 0.8f;
			FxDraw.PrimsInsideProjectileDraw(() => {
				FxShapes.Ellipse(c, r, Vector2.One, 2.5f, look.Core(k * 0.64f));
				for (int i = 0; i < 6; i++) {
					float a = spin + i * MathHelper.TwoPi / 6;
					FxShapes.Arc(c, r * 0.91f, a - 0.32f, a + 0.32f, 6f, look.AccentGlow(k * 0.42f));
				}
			});
			Span<GlyphId> glyphs = stackalloc GlyphId[SpellChain.MaxLength];
			int n = Code.Chain.Glyphs(glyphs) - 1;
			if (n > 0 && r > 32f) {
				for (int i = 0; i < 6; i++) {
					float a = spin + i * MathHelper.TwoPi / 6;
					Vector2 p = c + a.ToRotationVector2() * (r - 18f) - Main.screenPosition;
					GlyphRunes.Draw(Main.spriteBatch, glyphs[1 + i % n], p, look.Core(k * 0.86f), 0f, 1.15f);
				}
			}
			return false;
		}
	}
}
