using System;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>
	/// Enhancement "连锁": a glyph arc from the enemy just hit to the nearest other enemy within 18 tiles. It hits that one
	/// enemy and, while jumps are left, starts the next arc.
	/// ai[1] = target NPC. The first update captures the spawn point before following the target.
	/// </summary>
	public sealed class GlyphArcProj : GlyphSpellProj
	{
		private const int Life = 14;
		private Vector2? origin;

		protected override void Defaults()
		{
			Projectile.width = 12;
			Projectile.height = 12;
			Projectile.penetrate = -1;
			Projectile.timeLeft = Life;
			Projectile.tileCollide = false;
			Projectile.localNPCHitCooldown = -1;
		}

		protected override bool Lands => false;

		private NPC Target => Main.npc[Math.Clamp((int)Projectile.ai[1], 0, Main.maxNPCs - 1)];

		/// <summary>
		/// Owner's client. from = the projectile that just hit <paramref name="hit"/>.
		/// 引雷 prefers marked enemies and adds one jump if the first arc finds one.
		/// </summary>
		public static void Jump(GlyphSpellProj from, NPC hit, SpellCode code)
		{
			Projectile p = from.Projectile;
			if (SpellCaster.ProjectileRoom(Main.player[p.owner]) <= 0)
				return;
			NPC next = null, marked = null;
			float best = SpellBalance.ChainRange * SpellBalance.ChainRange;
			float bestMarked = best;
			foreach (NPC n in Main.ActiveNPCs) {
				if (n.whoAmI == hit.whoAmI || !n.CanBeChasedBy(from.Projectile))
					continue;
				float d = Vector2.DistanceSquared(n.Center, hit.Center);
				if (d >= best && d >= bestMarked)
					continue;
				if (!Collision.CanHitLine(hit.Center, 1, 1, n.Center, 1, 1))
					continue;
				if (d < best) {
					best = d;
					next = n;
				}
				if (n.HasBuff<GlyphMarked>() && d < bestMarked) {
					bestMarked = d;
					marked = n;
				}
			}
			next = marked ?? next;
			if (next == null)
				return;
			int damage = from is GlyphArcProj ? p.damage : Math.Max(1, (int)(p.damage * SpellBalance.ChainDamage));
			bool isFirstJump = from is not GlyphArcProj;
			int nextChildren = code.Children - 1 + (isFirstJump && next == marked ? 1 : 0);
			SpawnFrom<GlyphArcProj>(p, hit.Center, Vector2.Zero, damage, code.AsChild(nextChildren), next.whoAmI);
		}

		public override void AI()
		{
			if (!origin.HasValue) {
				origin = Projectile.Center;
				if (!Main.dedServ)
					SoundEngine.PlaySound(SoundID.Item93 with { Volume = 0.35f, Pitch = 0.4f }, Projectile.Center);
			}
			NPC t = Target;
			if (!t.active) {
				Projectile.Kill();
				return;
			}
			Projectile.Center = t.Center;
			Projectile.velocity = Vector2.Zero;
			if (!Main.dedServ)
				new SpellLook(Code).AddLight(t.Center, 0.6f * Projectile.timeLeft / Life);
		}

		public override bool? CanHitNPC(NPC target) => target.whoAmI == (int)Projectile.ai[1] ? null : false;

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) => Projectile.timeLeft > Life - 4 ? null : false;

		protected override float HitMarkSize => 0.7f;

		// A jump can reuse a projectile slot already updated this tick. In that case Draw runs
		// before AI, and the default coordinates would draw a line all the way to world (0, 0).
		internal bool TryGetArc(out Vector2 start, out Vector2 end)
		{
			start = origin.GetValueOrDefault();
			end = Projectile.Center;
			// A target can also teleport during the fade. Never stretch the visual beyond a hop.
			return origin.HasValue && Vector2.DistanceSquared(start, end) is > 0f and <= SpellBalance.ChainRange * SpellBalance.ChainRange;
		}

		public override bool PreDraw(ref Color lightColor)
		{
			if (!FxPrim.Ready || !TryGetArc(out Vector2 a, out Vector2 b))
				return false;
			var look = new SpellLook(Code);
			float t = Projectile.timeLeft / (float)Life;
			float k = FxSafety.Intensity(Projectile.owner, b, 20f) * t;
			int seed = Projectile.identity * 17 + Projectile.timeLeft / 3;
			FxDraw.PrimsInsideProjectileDraw(() => {
				Span<Vector2> pts = stackalloc Vector2[11];
				FxShapes.Lightning(pts, a, b, 14f, seed);
				FxPrim.Polyline(pts, false, _ => 6f, _ => look.Glows ? look.Body(b, k * 0.7f) : look.AccentGlow(k * 0.6f));
				FxPrim.Polyline(pts, false, _ => 2f, _ => look.Core(k));
			});
			Main.spriteBatch.Draw(FxTextures.Spark, b - Main.screenPosition, null, look.Core(k), t * 4f, FxTextures.Spark.Size() / 2f, 0.8f, SpriteEffects.None, 0f);
			return false;
		}
	}
}
