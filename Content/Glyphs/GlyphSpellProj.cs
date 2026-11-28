using System.Collections.Generic;
using ArcaneResonance.Common.Casting;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>
	/// Base of every glyph spell projectile. ai[0] carries the packed <see cref="SpellCode"/> (form, effects, stage,
	/// colour), so every client resolves and draws the same spell; ai[1] / ai[2] are free for the form.
	/// Spawned by the caster's client only (<see cref="SpellCaster"/>), synced by vanilla like any projectile.
	/// </summary>
	public abstract class GlyphSpellProj : ModProjectile
	{
		public override string Texture => "ArcaneResonance/Content/Glyphs/GlyphBoltProj";

		public SpellCode Code => SpellCode.Unpack(Projectile.ai[0]);

		protected Player Owner => Main.player[Projectile.owner];

		public override void SetDefaults()
		{
			Projectile.DamageType = DamageClass.Magic;
			Projectile.friendly = true;
			Projectile.hostile = false;
			Projectile.ignoreWater = true;
			Projectile.hide = true; // drawn through DrawBehind, under enemy projectiles (chosen-design 6.3)
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 20;
			Defaults();
		}

		protected abstract void Defaults();

		/// <summary>Flying shapes go over NPCs but under every projectile; ground shapes override this to behindNPCs.</summary>
		public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI)
		{
			behindProjectiles.Add(index);
		}

		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
		{
			SpellCode code = Code;
			if (code.Chain.Has(GlyphId.Push)) {
				modifiers.Knockback.Base += SpellBalance.PushKnockback(code.Stage);
				modifiers.HitDirectionOverride = target.Center.X >= PushOrigin.X ? 1 : -1;
			}
		}

		/// <summary>Where Push pushes away from: the caster by default.</summary>
		protected virtual Vector2 PushOrigin => Owner.Center;

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			SpellCode code = Code;
			if (code.Chain.Has(GlyphId.Ignite))
				target.AddBuff(BuffID.OnFire, SpellBalance.IgniteTicks(code.Stage));
			if (code.Chain.Has(GlyphId.Freeze)) {
				target.AddBuff(ModContent.BuffType<GlyphChill>(), SpellBalance.ChillTicks(code.Stage));
				target.AddBuff(BuffID.Frostburn, 60 * code.Stage);
			}
			GlyphFx.HitMark(target.Center, code, Projectile.owner, HitMarkSize);
		}

		protected virtual float HitMarkSize => 1f;

		/// <summary>World use of the effects at a point (caster's client only). Dig needs a tile coordinate.</summary>
		protected void ApplyWorld(Vector2 at, int radiusTiles, Point? digTile = null)
		{
			if (Projectile.owner != Main.myPlayer)
				return;
			SpellCode code = Code;
			if (code.Chain.Has(GlyphId.Freeze))
				GlyphWorld.FreezeWater(Owner, at, radiusTiles + 1, SpellBalance.FreezeTiles(code.Stage));
			if (code.Chain.Has(GlyphId.Ignite))
				GlyphWorld.Cut(Owner, at, radiusTiles, TileID.Cobweb);
			if (code.Chain.Has(GlyphId.Push))
				GlyphWorld.Cut(Owner, at, radiusTiles + 1);
			if (code.Chain.Has(GlyphId.Dig) && digTile is Point d)
				GlyphWorld.Dig(Owner, d.X, d.Y, code.Stage, SpellBalance.DigTiles(code.Stage));
		}

		/// <summary>Plays the cast flash once, on every client, for the first projectile of a cast.</summary>
		protected void CastFlashOnce()
		{
			if (Projectile.localAI[2] != 0f)
				return;
			Projectile.localAI[2] = 1f;
			SpellCode code = Code;
			if (code.Lead && !Main.dedServ)
				GlyphFx.ChainFlash(Owner.MountedCenter, Main.player[Projectile.owner].DirectionTo(Projectile.Center + Projectile.velocity * 4f), code, Projectile.owner);
		}
	}
}
