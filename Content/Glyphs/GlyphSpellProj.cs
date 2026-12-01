using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Casting;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>
	/// Base of every glyph spell projectile. ai[0] / ai[2] carry the packed <see cref="SpellCode"/> (chain, stage, colour,
	/// split / chain budget), so every client resolves and draws the same spell; ai[1] is free for the form.
	/// Spawned by the caster's client only (<see cref="SpellCaster"/>), synced by vanilla like any projectile.
	/// Combat effects of every effect glyph are here (<see cref="OnHitNPC"/>); world uses go through <see cref="ApplyWorld"/>.
	/// <see cref="OnKill"/> raises <see cref="SpellEvents.SpellLanded"/> once per landing spell (plan.md 2.2) and releases Split shards.
	/// </summary>
	public abstract class GlyphSpellProj : ModProjectile
	{
		public override string Texture => "ArcaneResonance/Content/Glyphs/GlyphBoltProj";

		public SpellCode Code => SpellCode.Unpack(Projectile.ai[0], Projectile.ai[2]);

		protected Player Owner => Main.player[Projectile.owner];

		/// <summary>Owner-side: the one-shot world uses (light orb, buffs, switch, server requests) already ran.</summary>
		private bool oneShotDone;
		/// <summary>Owner-side: this projectile already started a chain.</summary>
		private bool chained;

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

		/// <summary>False for helpers that are not a spell landing (charge, chain arcs, heal motes, light orbs, shards).</summary>
		protected virtual bool Lands => true;

		/// <summary>Where the spell ends: SpellLanded position and the origin of Split shards.</summary>
		protected virtual Vector2 LandPosition => Projectile.Center;

		/// <summary>Flying shapes go over NPCs but under every projectile; ground shapes override this to behindNPCs.</summary>
		public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI)
		{
			behindProjectiles.Add(index);
		}

		public static bool IsDiscord(NPC npc) => npc.ModNPC is World.DiscordWisp;

		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
		{
			SpellCode code = Code;
			if (code.Chain.Has(GlyphId.Push)) {
				modifiers.Knockback.Base += SpellBalance.PushKnockback(code.Stage);
				modifiers.HitDirectionOverride = target.Center.X >= PushOrigin.X ? 1 : -1;
			}
			else if (code.Chain.Has(GlyphId.Pull)) {
				// Pull: knockback toward the spell's origin instead of away.
				modifiers.Knockback.Base += SpellBalance.PullKnockback(code.Stage);
				modifiers.HitDirectionOverride = target.Center.X >= PushOrigin.X ? -1 : 1;
			}
			if (code.Chain.Has(GlyphId.Purify) && IsDiscord(target))
				modifiers.SourceDamage *= 1f + SpellBalance.PurifyBonus;
		}

		/// <summary>Where Push pushes away from (and Pull pulls toward): the caster by default.</summary>
		protected virtual Vector2 PushOrigin => Owner.Center;

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			SpellCode code = Code;
			SpellChain c = code.Chain;
			int s = code.Stage;
			if (c.Has(GlyphId.Ignite))
				target.AddBuff(BuffID.OnFire, SpellBalance.IgniteTicks(s));
			if (c.Has(GlyphId.Freeze)) {
				target.AddBuff(ModContent.BuffType<GlyphChill>(), SpellBalance.ChillTicks(s));
				target.AddBuff(BuffID.Frostburn, 60 * s);
			}
			if (c.Has(GlyphId.Disrupt) && !target.boss)
				target.AddBuff(BuffID.Confused, SpellBalance.ConfuseTicks(s));
			if (c.Has(GlyphId.Soak)) {
				target.AddBuff(BuffID.Wet, SpellBalance.WetTicks(s));
				target.AddBuff(ModContent.BuffType<GlyphChill>(), SpellBalance.SoakChillTicks(s));
			}
			if (c.Has(GlyphId.Drain) && Projectile.owner == Main.myPlayer && !target.immortal && target.lifeMax > 5)
				Owner.Glyphs().BudgetMana(SpellBalance.DrainMana(s));
			if (c.Has(GlyphId.Light))
				target.AddBuff(ModContent.BuffType<GlyphMarked>(), SpellBalance.MarkTicks(s));
			if (c.Has(GlyphId.Corrode)) {
				target.AddBuff(BuffID.Poisoned, SpellBalance.PoisonTicks(s));
				target.AddBuff(ModContent.BuffType<GlyphShattered>(), SpellBalance.ShatterTicks(1));
			}
			if (c.Has(GlyphId.Root))
				target.AddBuff(ModContent.BuffType<GlyphRooted>(), SpellBalance.RootTicks(s));
			if (c.Has(GlyphId.Gust) && !target.boss)
				target.AddBuff(ModContent.BuffType<GlyphLofted>(), SpellBalance.LoftTicks);
			if (c.Has(GlyphId.Shatter))
				target.AddBuff(ModContent.BuffType<GlyphShattered>(), SpellBalance.ShatterTicks(s));

			// Chain: the first hit starts an arc to the next enemy; arcs pass the jumps left along (no recursion beyond 3 jumps).
			if (c.Has(GlyphId.Chain) && Projectile.owner == Main.myPlayer && !chained && code.Children > 0 && (!code.Child || this is GlyphArcProj)) {
				chained = true;
				GlyphArcProj.Jump(this, target, code);
			}
			GlyphFx.HitMark(target.Center, code, Projectile.owner, HitMarkSize);
		}

		protected virtual float HitMarkSize => 1f;

		public sealed override void OnKill(int timeLeft)
		{
			OnLand(timeLeft);
			if (!Lands)
				return;
			SpellCode code = Code;
			SpellEvents.RaiseLanded(LandPosition, code.Chain.MainAspect);
			if (Projectile.owner == Main.myPlayer && code.Chain.Has(GlyphId.Split) && code.Children > 0 && !code.Child)
				GlyphShardProj.Release(this, LandPosition, ShardDirection, code);
		}

		/// <summary>The form's own end-of-life effect (was OnKill in M1).</summary>
		protected virtual void OnLand(int timeLeft) { }

		/// <summary>Split shards fan out around this direction; straight up by default.</summary>
		protected virtual Vector2 ShardDirection => -Vector2.UnitY;

		/// <summary>Area enhancement on a pixel radius.</summary>
		protected static float Scaled(SpellCode code, float radius) => code.Chain.Has(GlyphId.Area) ? radius * SpellBalance.AreaScale : radius;

		/// <summary>
		/// Landing effects of the effect glyphs at a point (caster's client only): the M1 world uses, the M2 world uses and the
		/// caster-side support (Heal). Dig needs a tile coordinate. Forms call it once per landing (Self: once per pulse).
		/// </summary>
		protected void ApplyWorld(Vector2 at, int radiusTiles, Point? digTile = null)
		{
			if (Projectile.owner != Main.myPlayer)
				return;
			SpellCode code = Code;
			SpellChain c = code.Chain;
			int s = code.Stage;
			Player owner = Owner;
			if (c.Has(GlyphId.Area))
				radiusTiles = (int)MathF.Ceiling(radiusTiles * SpellBalance.AreaScale);

			// ---- M1 ----
			if (c.Has(GlyphId.Freeze))
				GlyphWorld.FreezeWater(owner, at, radiusTiles + 1, SpellBalance.FreezeTiles(s));
			if (c.Has(GlyphId.Ignite))
				GlyphWorld.Cut(owner, at, radiusTiles, TileID.Cobweb);
			if (c.Has(GlyphId.Push))
				GlyphWorld.Cut(owner, at, radiusTiles + 1);
			if (c.Has(GlyphId.Dig) && digTile is Point d)
				GlyphWorld.Dig(owner, d.X, d.Y, s, SpellBalance.DigTiles(s));

			// ---- M2: every landing ----
			if (c.Has(GlyphId.Heal)) {
				owner.Glyphs().BudgetHeal(SpellBalance.HealAmount(s));
				GlyphHealProj.SendToAllies(this, at, s);
			}
			if (c.Has(GlyphId.Soak))
				GlyphWorld.SoakLava(owner, at, radiusTiles + 1, SpellBalance.FreezeTiles(s));
			if (c.Has(GlyphId.Drain))
				GlyphWorld.DrainLiquid(owner, at, Math.Max(1, radiusTiles), 6 * s);
			if (c.Has(GlyphId.Corrode))
				GlyphWorld.ClearThorns(owner, at, radiusTiles + 1);
			if (c.Has(GlyphId.Shatter))
				GlyphWorld.Shatter(owner, at, Math.Max(1, radiusTiles), 4 * s);

			// ---- M2: once per projectile ----
			if (oneShotDone)
				return;
			oneShotDone = true;
			if (c.Has(GlyphId.Heal))
				GlyphWorldNet.Request(owner, GlyphWorldUse.Grow, at, radiusTiles + 1, s);
			if (c.Has(GlyphId.Root))
				GlyphWorldNet.Request(owner, GlyphWorldUse.Grass, at, radiusTiles + 1, s);
			if (c.Has(GlyphId.Purify))
				GlyphWorldNet.Request(owner, GlyphWorldUse.Purify, at, 0, s);
			if (c.Has(GlyphId.Disrupt))
				GlyphWorld.FlipSwitch(owner, at, radiusTiles + 1);
			if (c.Has(GlyphId.Pull))
				owner.AddBuff(ModContent.BuffType<GlyphMagnet>(), SpellBalance.MagnetTicks(s));
			if (c.Has(GlyphId.Gust))
				owner.AddBuff(BuffID.Featherfall, SpellBalance.FeatherfallTicks(s));
			if (c.Has(GlyphId.Light)) {
				GlyphLightProj.Place(this, at, code);
				owner.AddBuff(BuffID.Spelunker, SpellBalance.SpelunkerTicks(s));
			}
		}

		/// <summary>Seek: turns the velocity toward the nearest enemy that can be chased. Runs on every client, like vanilla homing.</summary>
		protected void Home(float range, float turn)
		{
			NPC best = null;
			float bestD = range * range;
			foreach (NPC n in Main.ActiveNPCs) {
				if (!n.CanBeChasedBy(Projectile))
					continue;
				float d = Vector2.DistanceSquared(n.Center, Projectile.Center);
				if (d < bestD) {
					bestD = d;
					best = n;
				}
			}
			if (best == null)
				return;
			float speed = Projectile.velocity.Length();
			float want = (best.Center - Projectile.Center).ToRotation();
			float now = Projectile.velocity.ToRotation();
			float next = now + MathHelper.Clamp(MathHelper.WrapAngle(want - now), -turn, turn);
			Projectile.velocity = next.ToRotationVector2() * speed;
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

		/// <summary>Spawns another glyph projectile carrying a code (helpers for shards, arcs, motes, orbs).</summary>
		protected internal static int SpawnFrom<T>(Projectile parent, Vector2 pos, Vector2 vel, int damage, SpellCode code, float ai1 = 0f) where T : ModProjectile =>
			Projectile.NewProjectile(parent.GetSource_FromThis(), pos, vel, ModContent.ProjectileType<T>(), damage, parent.knockBack * 0.5f, parent.owner, code.PackChain(), ai1, code.PackMeta());
	}
}
