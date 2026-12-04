using System;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Configs;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>
	/// The chain / page interpreter: turns (page, stage, book core) into mana, damage and projectiles. Runs on the
	/// caster's client only; projectiles are synced by vanilla (chosen-design 10.2, conventions 5). Enforces
	/// chosen-design 9: at most 12 projectiles per cast (split shards and chain arcs included), no recursion, at most
	/// 60 live per player. Damage goes through ArcaneZones (plan.md 2.2 #1): body zone from the book, the other zones
	/// from gear, environment and potions, all capped by the stage cap. Every cast adds dissonance (2.2 #5).
	/// M3-g1 (m3-glyph-combo 10 step 1): <see cref="CastGroup"/> replaces the old single-chain "Cast" — it reads the
	/// active page's next release (<see cref="GlyphPage.PlanRelease"/>) and casts every sentence in it, each sentence's
	/// damage sharing the release's single arrangement cap (k) and stage factor (σ(stage, D), m3-glyph-combo 3.6/3.7).
	/// A single-sentence page's D always equals the old <see cref="SpellBalance.UseTime"/> is NOT guaranteed by itself;
	/// what makes a single-sentence page's DPS match the pre-M3-g1 numbers is that k stays 1 and σ's own cap (σmax)
	/// always engages for D ≤ UseTime (every tier's single-sentence D is ≤ UseTime, m3-glyph-combo 3.6) — see
	/// docs/dev/m3/g1-order.md for the worked comparison.
	/// </summary>
	public static class SpellCaster
	{
		/// <summary>
		/// Mana of a single chain after the book core discount (capped at -35%). Kept tier-less for the not-yet-rewritten
		/// single-chain assembly UI preview (<see cref="UI.ChainRules.Mana"/>); the real per-release cost a book charges
		/// is <see cref="ManaCost(in GlyphPage.Release, int, int, CrystalData)"/>.
		/// </summary>
		public static int ManaCost(SpellChain chain, int stage, CrystalData core)
		{
			float cut = CoreMatches(chain, core) ? SpellBalance.CoreManaCut : 0f;
			cut = ManaCutNow(cut);
			return Math.Max(1, (int)MathF.Round(chain.BaseMana * SpellBalance.StageMana[stage - 1] * (1f - cut)));
		}

		public static bool CoreMatches(SpellChain chain, CrystalData core)
		{
			if (core.IsEmpty)
				return false;
			Span<GlyphId> g = stackalloc GlyphId[SpellChain.MaxLength];
			int n = chain.Glyphs(g);
			for (int i = 0; i < n; i++) {
				if (core.Has(GlyphTable.Get(g[i]).Aspect))
					return true;
			}
			return false;
		}

		/// <summary>
		/// Damage multiplier of the four zones with this book's body zone, capped by the stage cap (chosen-design 7.2 / 7.3).
		/// While the book is held this equals <see cref="ArcaneZones.Final"/>(true); it also works for the tooltip of a book that is not held.
		/// </summary>
		public static float DamageZone(Player player, SpellChain chain, CrystalData core, float sealBody = 0f)
		{
			ArcaneZones z = player.Zones();
			float body = Math.Max(0f, GlyphPlayer.BodyBonus(player, core) + sealBody); // sealBody: 契约 +3%, m3-systems 5.3.2
			return ArcaneZones.Compose(body, z.Gear, z.Potion, z.Env, true);
		}

		public static int ColorAspect(SpellChain chain, CrystalData core)
		{
			if (core.IsEmpty)
				return chain.MainAspect;
			// Prefer the core aspect that the chain shares; else the core's first aspect.
			if (core.IsComposite && core.Has(chain.MainAspect))
				return chain.MainAspect;
			return core.AspectA;
		}

		// ---------- M3-g1: release-level numbers (m3-glyph-combo 3.6-3.8) ----------

		private static float CoreCut(SpellChain[] sentences, CrystalData core)
		{
			float cut = 0f;
			if (!core.IsEmpty) {
				bool same = false;
				foreach (SpellChain c in sentences) {
					if (CoreMatches(c, core)) {
						same = true;
						break;
					}
				}
				// M3 T3 (T2-E 需集成): the trait columns of the book core. A plain core still gives -10% on a same-aspect glyph;
				// 共鸣 makes it -15% (replaces), 汲池 adds -5% beside a mana pool (with or without a same-aspect glyph).
				bool nearPool = core.TraitValue == CrystalTrait.PoolDraw && !Main.dedServ && Mana.ManaPoolSystem.Serving(Main.LocalPlayer) != null;
				cut = BookCore.ManaCut(core, same, nearPool);
			}
			// M3 R7 (T2-A, round3-plan 6.2): a mana pool beside the caster that tunes a glyph's aspect cuts its cost by 10%.
			// Takes the larger of the two, they do not add (design 5.3.3); the 35% mod-wide cap still applies. Local player only.
			Span<GlyphId> g = stackalloc GlyphId[SpellChain.MaxLength];
			Span<int> aspects = stackalloc int[SpellChain.MaxLength * Math.Max(1, sentences.Length)];
			int n = 0;
			foreach (SpellChain c in sentences) {
				int m = c.Glyphs(g);
				for (int i = 0; i < m; i++)
					aspects[n++] = GlyphTable.Get(g[i]).Aspect;
			}
			cut = Math.Max(cut, Mana.ManaPoolTuning.LocalCutOf(aspects.Slice(0, n)));
			return ManaCutNow(cut);
		}

		/// <summary>
		/// M4 T0 0-8 (m4-systems 2.4): the one place a mana cut is read. The cut of this cast (book core or pool tuning, the larger of the two as in M3)
		/// goes into the local player accumulator, which multiplies it with the tick sources (pool swallow, pendant) and caps the total at 35%.
		/// With no tick source the result is the old ClampManaCut(cut). The dedicated server has no local player and keeps the old clamp.
		/// </summary>
		private static float ManaCutNow(float castCut)
		{
			if (Main.dedServ)
				return ArcaneLimits.ClampManaCut(castCut);
			LimitAccumulator acc = Main.LocalPlayer.Limits();
			acc.SetCastManaCut(castCut);
			return acc.ManaCutNow;
		}

		/// <summary>
		/// 每发耗魔 (m3-glyph-combo 3.8, 已定问题 2): only each sentence's form is scaled by the book's binding tier.
		/// Pass <paramref name="tier"/> = 1 for the un-scaled number <see cref="SpellBalance.Pollution"/> must use
		/// (its own doc comment): <see cref="SpellBalance.ManaMultiplierFor"/>(1) is exactly 1.0, so that call reduces
		/// to the pre-M3-g1 "Σ每句BaseMana" total, with the same stage / arrangement-cap / core-cut factors as the real cost.
		/// </summary>
		public static int ManaCost(in GlyphPage.Release rel, int tier, int stage, CrystalData core)
		{
			// Review 2 must-fix 6 and 11: includes sub-clauses and every chant glyph's base cost, and the last release of a rotation uses max(D, R).
			if (rel.Sentences.Length == 0)
				return 0;
			float cap = GlyphPage.Cap(GlyphPage.Arrange(rel.Sentences, rel.Subs, rel.Delay, rel.Final));
			float cut = CoreCut(rel.Sentences, core);
			float baseMana = GlyphPage.SumManaBase(rel.Sentences, rel.Subs, tier, rel.ControlMana);
			return Math.Max(1, (int)MathF.Round(baseMana * SpellBalance.StageManaOf(stage) * cap * (1f - cut)));
		}

		/// <summary>Peeks at the release the active page's cursor would read right now, without casting or moving the cursor (<see cref="GlyphBook.CanUseItem"/> / its tooltip).</summary>
		public static GlyphPage.Release PeekRelease(Player player, GlyphBook book, out GlyphPage.Parsed parsed)
		{
			parsed = book.ActiveParsed;
			int cursor = player?.whoAmI == Main.myPlayer ? book.ActiveCursor(player) : 0;
			return GlyphPage.PlanRelease(parsed, book.Tier, cursor);
		}

		/// <summary>
		/// Casts the active page's next release on the local client (m3-glyph-combo 10 step 1; replaces the old
		/// single-chain Cast). Returns false when nothing was cast (empty page, no mana, cap reached); advances the
		/// page's cursor exactly when something was.
		/// </summary>
		public static bool CastGroup(Player player, Item book, GlyphBook glyphBook, int stage, CrystalData core, Vector2 aim, EchoReplay replay = null)
		{
			if (player.whoAmI != Main.myPlayer)
				return false;
			// M3-g5 回响: a replay re-spawns an earlier release's sentences (no sub-clauses), at half damage, for no mana, without moving the cursor.
			bool replaying = replay != null;
			CastingPlayer casting = player.Casting();
			int slot = glyphBook.ActiveSlot;
			GlyphPage.Parsed parsed = glyphBook.ActiveParsed;
			int cursor = replaying ? 0 : casting.CursorOf(slot, glyphBook.PageKey(slot));
			GlyphPage.Release rel = replaying ? replay.Rel : GlyphPage.PlanRelease(parsed, glyphBook.Tier, cursor);
			if (rel.Sentences.Length == 0)
				return false;
			if (!replaying && !PactAllows(player, glyphBook))
				return false;

			// Stage 4 (超载) exists only on a page that carries the seal; everything else tops out at 3.
			stage = replaying ? stage : Math.Clamp(stage, 1, glyphBook.ActiveHasSeal(GlyphId.Overload) ? 4 : 3);
			// Not enough mana for the charged stage: fall back to what can be paid.
			while (!replaying && stage > 1 && player.statMana < ManaCost(rel, glyphBook.Tier, stage, core))
				stage--;
			int mana = replaying ? 0 : ManaCost(rel, glyphBook.Tier, stage, core);
			// 回环 (T2-E): a full-stage cast costs no mana with a small chance. Rolled here, on the casting client, once per cast.
			if (mana > 0 && stage >= 3 && Main.rand.NextFloat() < BookCore.FreeCastChance(core))
				mana = 0;
			float damageScale = replaying ? SpellBalance.EchoDamage : 1f;
			float pactBonus = glyphBook.ActiveHasSeal(GlyphId.Pact) ? SpellBalance.PactBodyBonus : 0f;
			int rawStage = stage; // mana, sigma and pollution use it; everything the projectiles read (colour, counts, durations) tops out at 3
			float sigma = SpellBalance.StageFactor(rawStage, rel.Delay);
			stage = Math.Min(stage, 3);

			bool anyCircle = false;
			foreach (SpellChain c in rel.Sentences) {
				if (CircleGlyphs.IsCircle(c.Form))
					anyCircle = true;
			}
			if (anyCircle && SpellCasterHooks.CastCircle == null) {
				Main.NewText(GlyphText.NoCircle.Value, Color.Orange);
				return false;
			}
			if (!replaying && !player.CheckMana(book, mana, pay: false))
				return false;

			// Caps: the book's own design caps and the server settings, whichever is lower (M1 review 2.2), shared
			// across every sentence in this release (m3-glyph-combo 3.9 rule 9: the whole release stays within 12).
			var cfg = ArcaneServerConfig.Instance;
			int perCastCap = Math.Min(SpellBalance.MaxProjectilesPerCast, Math.Max(1, cfg.MaxProjectilesPerCast));
			int livePerPlayer = Math.Min(SpellBalance.MaxLiveProjectilesPerPlayer, Math.Max(1, cfg.MaxProjectilesPerPlayer));
			int room = Math.Min(perCastCap, livePerPlayer - casting.LiveModProjectiles());
			if (room <= 0) {
				Main.NewText(GlyphText.TooMany.Value, Color.Orange);
				return false;
			}

			float capK = GlyphPage.Cap(GlyphPage.Arrange(rel.Sentences, rel.Subs, rel.Delay, rel.Final));
			IEntitySource src = player.GetSource_ItemUse(book);
			aim = aim.SafeNormalize(Vector2.UnitX * player.direction);
			float kb = player.GetWeaponKnockback(book);
			bool lead = true;
			bool anySpawned = false;
			// M3-g3 (m3-glyph-combo 7.2 必改 2, 6.1): one snapshot per release, used only as the owner-local Boss-ledger
			// key (GlyphPayloads) and to bucket this release's own trigger count; never synced, never stored on a projectile's ai.
			uint releaseTag = replaying ? replay.Tag : GlyphPayloads.NewReleaseTag();
			int triggerDepthBudget = SpellBalance.PageTriggerDepthFor(glyphBook.Tier);

			for (int si = 0; si < rel.Sentences.Length && room > 0; si++) {
				SpellChain chain = rel.Sentences[si];
				SubClause sub = !replaying && si < rel.Subs.Length ? rel.Subs[si] : null; // 必改 3: a replay never fires a trigger
				int design = Math.Min(SpellBalance.ProjectileCount(chain.Form, stage), SpellBalance.MaxProjectilesPerCast);
				int count = Math.Min(design, room);
				if (count <= 0)
					continue;

				float r = SpellBalance.DamageRatio(chain);
				float speed = SpellBalance.SpeedFactor(chain);
				float total = player.GetWeaponDamage(book) * r * capK * sigma * damageScale * DamageZone(player, chain, core, pactBonus);
				Vector2 chainAim = aim;
				if (chain.Has(GlyphId.Seek) && chain.Form == GlyphId.Touch && NearestEnemy(player.Center, 16f * 10f, out Vector2 foe))
					chainAim = (foe - player.Center).SafeNormalize(aim);
				Vector2 hand = player.MountedCenter + chainAim * 16f;

				if (CircleGlyphs.IsCircle(chain.Form)) {
					if (SpellCasterHooks.CastCircle(player, src, new SpellCode(chain, stage, ColorAspect(chain, core), lead), Math.Max(1, (int)total), kb, ClampedCursor(player, 32))) {
						lead = false;
						anySpawned = true;
					}
					continue; // CastCircle keeps its own cap (at most 3 per player); it does not draw from room.
				}

				int children = SpellBalance.ChildrenPerPrimary(chain, count);
				int childRoom = Math.Max(0, Math.Min(room, perCastCap) - count) / Math.Max(1, count);
				children = Math.Min(children, childRoom);
				int damage = Math.Max(1, (int)(total / design));
				var code = new SpellCode(chain, stage, ColorAspect(chain, core), lead: false, children: children);

				// M3-g3 (m3-glyph-combo 3.4, 3.7): a 触发/定时 sentence's sub-clause total is computed once here (the
				// same W x r x k x σ x 区 formula as any sentence) and divided by this sentence's own primaries — "子句
				// 伤害按母句分裂前的主弹幕数平分" — so every primary below gets the same per-trigger share registered.
				int subDamage = 0;
				if (sub != null) {
					float subR = SpellBalance.DamageRatio(sub.Chain);
					float subTotal = player.GetWeaponDamage(book) * subR * capK * sigma * damageScale * DamageZone(player, sub.Chain, core, pactBonus);
					subDamage = Math.Max(1, (int)(subTotal / Math.Max(1, count)));
				}

				switch (chain.Form) {
					case GlyphId.Bolt: {
						float spread = count == 1 ? 0f : 0.11f;
						for (int i = 0; i < count; i++) {
							float off = (i - (count - 1) / 2f) * spread;
							int who = Spawn<GlyphBoltProj>(src, hand, chainAim.RotatedBy(off) * GlyphBoltProj.Speed * speed, damage, kb, player, code.WithLead(lead && i == 0));
							RegisterRelease(who, releaseTag, sub, triggerDepthBudget, subDamage, code.ColorAspect, kb, src);
						}
						break;
					}
					case GlyphId.Touch: {
						int who = Spawn<GlyphTouchProj>(src, player.MountedCenter, Vector2.Zero, damage, kb * 1.3f, player, code.WithLead(lead), chainAim.ToRotation());
						RegisterRelease(who, releaseTag, sub, triggerDepthBudget, subDamage, code.ColorAspect, kb, src);
						break;
					}
					case GlyphId.Self: {
						// One aura per player: a new one replaces the old.
						KillOwn<GlyphSelfProj>(player);
						int pulses = Math.Max(1, GlyphSelfProj.Duration(stage) / GlyphSelfProj.PulseTicks);
						int who = Spawn<GlyphSelfProj>(src, player.MountedCenter, Vector2.Zero, Math.Max(1, (int)(total / pulses)), kb, player, code.WithLead(lead));
						RegisterRelease(who, releaseTag, null, 0, 0, code.ColorAspect, kb, src); // review 2 suggestion 2: counts toward the Boss ledger
						break;
					}
					case GlyphId.Foot: {
						// Cast at the feet; it stays where it was cast. One per player.
						KillOwn<GlyphFootProj>(player);
						int who = Spawn<GlyphFootProj>(src, Ground(player.Bottom - new Vector2(0f, 8f)), Vector2.Zero, Math.Max(1, (int)(total / GlyphFootProj.Pulses)), kb, player, code.WithLead(lead));
						RegisterRelease(who, releaseTag, null, 0, 0, code.ColorAspect, kb, src);
						break;
					}
					case GlyphId.Strike: {
						Vector2 target = ClampedCursor(player, 32);
						if (chain.Has(GlyphId.Seek) && NearestEnemy(target, 16f * 8f, out Vector2 foe2))
							target = foe2;
						for (int i = 0; i < count; i++) {
							// Main strike on the cursor, side strikes alternate left / right and fall a little later.
							int side = i == 0 ? 0 : (i % 2 == 1 ? -1 : 1) * ((i + 1) / 2);
							Vector2 at = Ground(target + new Vector2(side * 16f * 4.5f, 0f));
							int who = Spawn<GlyphStrikeProj>(src, at, Vector2.Zero, damage, kb, player, code.WithLead(lead && i == 0), i * 7f);
							RegisterRelease(who, releaseTag, sub, triggerDepthBudget, subDamage, code.ColorAspect, kb, src);
						}
						break;
					}
					// ---- M3-g5 / T2-G forms: each one's total damage is the sentence's own, spread over the hits it can make ----
					case GlyphId.Ray: {
						// Velocity = the aim direction (unit); the owner keeps it pointed at the cursor while the beam lives.
						int who = Spawn<GlyphRayProj>(src, player.MountedCenter, chainAim, Math.Max(1, (int)(total / SpellBalance.RayHits(stage))), kb, player, code.WithLead(lead));
						RegisterRelease(who, releaseTag, null, 0, 0, code.ColorAspect, kb, src);
						break;
					}
					case GlyphId.Orbit: {
						KillOwn<GlyphOrbitProj>(player);
						int hits = Math.Max(1, SpellBalance.OrbitLife(stage) / SpellBalance.OrbitHitTicks);
						int who = Spawn<GlyphOrbitProj>(src, player.MountedCenter, Vector2.Zero, Math.Max(1, (int)(total / hits)), kb, player, code.WithLead(lead));
						RegisterRelease(who, releaseTag, null, 0, 0, code.ColorAspect, kb, src);
						break;
					}
					case GlyphId.Summon: {
						KillOwn<GlyphFamiliarProj>(player);
						int who = Spawn<GlyphFamiliarProj>(src, player.MountedCenter - new Vector2(0f, 40f), Vector2.Zero, Math.Max(1, (int)(total / SpellBalance.FamiliarShots)), kb, player, code.WithLead(lead));
						RegisterRelease(who, releaseTag, null, 0, 0, code.ColorAspect, kb, src);
						break;
					}
				}
				lead = false;
				room -= count + count * children;
				anySpawned = true;
			}

			if (!anySpawned)
				return false;
			if (replaying) {
				SoundEngine.PlaySound(SoundID.Item8 with { Volume = 0.35f, Pitch = 0.4f }, player.Center);
				return true;
			}
			if (!player.CheckMana(book, mana, pay: true))
				return false;
			player.manaRegenDelay = (int)player.maxRegenDelay;
			casting.SetCursor(slot, rel.NextCursor, glyphBook.PageKey(slot));
			PayPact(player, glyphBook);
			// Pollution must use the un-scaled mana (SpellBalance.Pollution's doc), via tier 1 (see ManaCost's doc above).
			int unscaledMana = ManaCost(rel, 1, rawStage, core);
			// 固灵 (T2-E): the trait cuts the dissonance a cast adds by 40%.
			Dissonance.Pollute(player.Center, DissonanceSource.Spell, Math.Max(1, (int)MathF.Round(SpellBalance.Pollution(unscaledMana) * BookCore.DissonanceMult(core))));
			// 回响: a chance to replay this release 0.6 s later. A replay never rolls again, and carries no sub-clauses (so none are queued from a replayed release).
			if (glyphBook.ActiveHasSeal(GlyphId.Echo) && Main.rand.NextFloat() < SpellBalance.EchoChance)
				player.GetModPlayer<GlyphSealPlayer>().QueueEcho(new EchoReplay(new GlyphPage.Release(rel.Sentences, new SubClause[rel.Sentences.Length], rel.NextCursor, rel.Final, rel.Delay, rel.ControlMana), releaseTag), rawStage);
			SoundEngine.PlaySound((stage == 3 ? SoundID.Item117 : SoundID.Item8) with { Volume = 0.5f + 0.15f * stage, Pitch = 0.15f * (stage - 1) }, player.Center);
			return true;
		}

		/// <summary>契约: false below <see cref="SpellBalance.PactMinLife"/> of max life (only for a page carrying the seal).</summary>
		public static bool PactAllows(Player player, GlyphBook glyphBook) =>
			!glyphBook.ActiveHasSeal(GlyphId.Pact) || player.statLife >= player.statLifeMax2 * SpellBalance.PactMinLife;

		/// <summary>契约: pays 3% of max life per release, never below 1 (the cast gate above already keeps it at half life or more).</summary>
		private static void PayPact(Player player, GlyphBook glyphBook)
		{
			if (!glyphBook.ActiveHasSeal(GlyphId.Pact))
				return;
			int cost = Math.Max(1, (int)(player.statLifeMax2 * SpellBalance.PactLifeCost));
			player.statLife = Math.Max(1, player.statLife - cost);
			player.netLife = true; // vanilla syncs the life change to other clients
			CombatText.NewText(player.Hitbox, new Color(190, 60, 80), -cost);
		}

		private static Vector2 ClampedCursor(Player player, int tiles)
		{
			Vector2 target = Main.MouseWorld;
			Vector2 off = target - player.Center;
			float range = 16f * tiles;
			return off.Length() > range ? player.Center + off.SafeNormalize(Vector2.UnitX) * range : target;
		}

		private static bool NearestEnemy(Vector2 from, float range, out Vector2 at)
		{
			at = from;
			float best = range * range;
			bool found = false;
			foreach (NPC n in Main.ActiveNPCs) {
				if (!n.CanBeChasedBy())
					continue;
				float d = Vector2.DistanceSquared(n.Center, from);
				if (d < best) {
					best = d;
					at = n.Center;
					found = true;
				}
			}
			return found;
		}

		private static void KillOwn<T>(Player player) where T : ModProjectile
		{
			int type = ModContent.ProjectileType<T>();
			foreach (Projectile p in Main.ActiveProjectiles) {
				if (p.owner == player.whoAmI && p.type == type)
					p.Kill();
			}
		}

		private static int Spawn<T>(IEntitySource src, Vector2 pos, Vector2 vel, int damage, float kb, Player player, SpellCode code, float ai1 = 0f) where T : ModProjectile =>
			Projectile.NewProjectile(src, pos, vel, ModContent.ProjectileType<T>(), damage, kb, player.whoAmI, code.PackChain(), ai1, code.PackMeta());

		/// <summary>M3-g3: registers a just-spawned primary with <see cref="GlyphPayloads"/> — every primary counts toward its release's Boss ledger; one with a sub-clause (<paramref name="sub"/>) may also fire it once (m3-glyph-combo 3.4, 6.1).</summary>
		private static void RegisterRelease(int projWhoAmI, uint releaseTag, SubClause sub, int depthBudget, int subDamage, int colorAspect, float knockback, IEntitySource source)
		{
			if (projWhoAmI < 0 || projWhoAmI >= Main.maxProjectiles) // NewProjectile answers maxProjectiles when no slot is free
				return;
			if (sub != null)
				GlyphPayloads.Register(projWhoAmI, releaseTag, sub, depthBudget, subDamage, colorAspect, knockback, source);
			else
				GlyphPayloads.RegisterReleaseTag(projWhoAmI, releaseTag);
		}

		/// <summary>Snaps a point down to the first solid ground within 24 tiles; returns the point itself in mid-air.</summary>
		public static Vector2 Ground(Vector2 world)
		{
			Point p = world.ToTileCoordinates();
			for (int dy = 0; dy < 24; dy++) {
				int y = p.Y + dy;
				if (!WorldGen.InWorld(p.X, y, 10))
					break;
				Tile t = Main.tile[p.X, y];
				if (t.HasTile && (Main.tileSolid[t.TileType] || Main.tileSolidTop[t.TileType]) && !t.IsActuated)
					return new Vector2(world.X, y * 16f - 2f);
			}
			return world;
		}
	}
}
