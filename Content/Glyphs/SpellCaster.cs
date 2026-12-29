using System;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Configs;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Content.Codex;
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
	/// caster's client only. Each sentence retains its own damage. A charged fan divides that sentence's
	/// damage and its attached clauses between the actual primary projectiles.
	/// </summary>
	public static class SpellCaster
	{
		internal static int ProjectileRoom(Player player)
		{
			int limit = ArcaneServerConfig.Instance?.MaxProjectilesPerPlayer ?? 0;
			return limit <= 0 ? Main.maxProjectiles : Math.Max(0, limit - player.Casting().LiveModProjectiles());
		}

		/// <summary>
		/// Mana of a single chain after the book core discount. Kept tier-less for the not-yet-rewritten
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
		/// Combined damage multiplier using this book’s research, core and pact.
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

		/// <summary>书芯和深池调谐各自降低剩下的耗魔。吞池再从折后价格里支付自己的份额。</summary>
		internal static float CombinedManaCut(float coreCut, float tunedCut) =>
			tunedCut == 0f ? coreCut : 1f - (1f - coreCut) * (1f - tunedCut);

		private static float RawCoreCut(in GlyphPage.Release rel, CrystalData core)
		{
			// 后续法术同样付费，也参与魔素匹配。每个法术最多占四格，连同页首的效果一起检查。
			Span<int> aspects = stackalloc int[GlyphPage.MaxCells * SpellChain.MaxLength];
			int n = 0;
			for (int i = 0; i < rel.Sentences.Length; i++) {
				n += WriteAspects(rel.Sentences[i], aspects[n..]);
				for (SubClause sc = rel.Subs[i]; sc != null; sc = sc.Sub)
					n += WriteAspects(sc.Chain, aspects[n..]);
			}
			bool same = false;
			if (!core.IsEmpty) {
				foreach (int aspect in aspects[..n])
					if (core.Has(aspect)) {
						same = true;
						break;
					}
			}
			bool nearPool = core.TraitValue == CrystalTrait.PoolDraw && !Main.dedServ && Mana.ManaPoolSystem.Serving(Main.LocalPlayer) != null;
			return CombinedManaCut(BookCore.ManaCut(core, same, nearPool), Mana.ManaPoolTuning.LocalCutOf(aspects[..n]));
		}

		private static int WriteAspects(SpellChain chain, Span<int> dest)
		{
			Span<GlyphId> glyphs = stackalloc GlyphId[SpellChain.MaxLength];
			int count = chain.Glyphs(glyphs);
			for (int i = 0; i < count; i++)
				dest[i] = GlyphTable.Get(glyphs[i]).Aspect;
			return count;
		}

		private static float ManaCutNow(float castCut)
		{
			if (Main.dedServ)
				return castCut;
			LimitAccumulator acc = Main.LocalPlayer.Limits();
			acc.SetCastManaCut(castCut);
			return acc.ManaCutNow;
		}

		/// <summary>
		/// 每发耗魔 (m3-glyph-combo 3.8, 已定问题 2): only each sentence's form is scaled by the book's binding tier.
		/// Pass <paramref name="tier"/> = 1 for the un-scaled number <see cref="SpellBalance.Pollution"/> must use
		/// (its own doc comment): <see cref="SpellBalance.ManaMultiplierFor"/>(1) is exactly 1.0, so that call reduces
		/// to the pre-M3-g1 "Σ每句BaseMana" total, with the same stage / group discount / core-cut factors as the real cost.
		/// </summary>
		public static int ManaCost(in GlyphPage.Release rel, int tier, int stage, CrystalData core)
		{
			// Review 2 must-fix 6 and 11: includes sub-clauses and every chant glyph's base cost, and the last release of a rotation uses max(D, R).
			if (rel.Sentences.Length == 0)
				return 0;
			float manaFactor = GlyphPage.ManaFactor(GlyphPage.Arrange(rel.Sentences, rel.Subs, rel.Delay, rel.Final));
			float cut = ManaCutNow(RawCoreCut(rel, core));
			float baseMana = GlyphPage.SumManaBase(rel.Sentences, rel.Subs, tier, rel.ControlMana);
			return Math.Max(1, (int)MathF.Round(baseMana * SpellBalance.StageManaOf(stage) * manaFactor * (1f - cut)));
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
			// M3-g5 回响: a replay re-spawns an earlier release's sentences, at half damage, for no mana, without moving the cursor.
			bool replaying = replay != null;
			CastingPlayer casting = player.Casting();
			int slot = glyphBook.ActiveSlot;
			if (!replaying && glyphBook.CheckPage(slot, player) != PageProblem.None)
				return false;
			int cursor = replaying ? 0 : casting.CursorOf(slot, glyphBook.PageKey(slot));
			GlyphPage.Release rel = replaying ? replay.Rel : GlyphPage.PlanRelease(glyphBook.ActiveParsed, glyphBook.Tier, cursor);
			if (rel.Sentences.Length == 0)
				return false;
			bool nameSeal = !replaying && glyphBook.ActiveHasSeal(GlyphId.NameSeal);
			bool rewinding = replaying && replay.IsRewind;
			Vector2 mount = rewinding ? replay.Origin : player.MountedCenter;

			// Stage 4 (超载) exists only on a page that carries the seal; everything else tops out at 3.
			stage = replaying ? stage : Math.Clamp(stage, 1, glyphBook.ActiveHasSeal(GlyphId.Overload) ? 4 : 3);
			// Not enough mana (or, under 名之缄, life) for the charged stage: fall back to what can be paid.
			while (!replaying && stage > 1 && !Affordable(player, glyphBook, rel, stage))
				stage--;
			int mana = replaying ? 0 : ManaCost(rel, glyphBook.Tier, stage, core);
			// 回环 (T2-E): a full-stage cast costs no mana with a small chance. Rolled here, on the casting client, once per cast.
			if (mana > 0 && stage >= 3 && Main.rand.NextFloat() < BookCore.FreeCastChance(core))
				mana = 0;
			float pactBonus = glyphBook.ActiveHasSeal(GlyphId.Pact) ? SpellBalance.PactBodyBonus : 0f;
			int rawStage = stage; // 超载也增加主弹数量。弹幕的外观和持续时间沿用第三级。
			// M4 T2-B 吞池: what the pool owes for this cast (the player's own price already carries the cut, through the accumulator).
			PoolSwallowPlayer pool = player.GetModPlayer<PoolSwallowPlayer>();
			int poolShare = !replaying && mana > 0 && pool.Active ? PoolShareOf(rel, glyphBook.Tier, rawStage, core, pool.Share) : 0;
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
			int life = replaying ? 0 : LifeCost(player, glyphBook, rel, mana);
			if (!replaying && (!LifeAllows(player, life) || (!nameSeal && !player.CheckMana(book, mana, pay: false))))
				return false;

			if (ProjectileRoom(player) < rel.PrimaryCount(rawStage)) {
				Main.NewText(GlyphText.TooMany.Value, Color.Orange);
				return false;
			}

			IEntitySource src = player.GetSource_ItemUse(book);
			aim = aim.SafeNormalize(Vector2.UnitX * player.direction);
			float kb = replay?.Knockback ?? player.GetWeaponKnockback(book);
			bool lead = true;
			bool anySpawned = false;
			BoltTrial trial = BoltTrial.None;
			// 同一发的挖掘、冻水、净化共用地形修改记录。
			uint releaseTag = replaying ? replay.Tag : GlyphPayloads.NewReleaseTag();
			float power = replay?.Power ?? player.GetWeaponDamage(book) * sigma * DamageZone(player, default, core, pactBonus);

			for (int si = 0; si < rel.Sentences.Length; si++) {
				SpellChain chain = rel.Sentences[si];
				SubClause sub = rel.Subs[si];
				int count = SpellBalance.ProjectileCount(chain.Form, rawStage);
				float speed = SpellBalance.SpeedFactor(chain);
				float total = power * SpellBalance.DamageRatio(chain);
				Vector2 chainAim = aim;
				if (chain.Has(GlyphId.Seek) && chain.Form == GlyphId.Touch && NearestEnemy(player.Center, 16f * 10f, out Vector2 foe))
					chainAim = (foe - player.Center).SafeNormalize(aim);
				Vector2 hand = mount + chainAim * 16f;

				int children = SpellBalance.ChildrenPerPrimary(chain);
				if (CircleGlyphs.IsCircle(chain.Form)) {
					if (SpellCasterHooks.CastCircle(player, src, new SpellCode(chain, stage, ColorAspect(chain, core), lead, children: children), Math.Max(1, (int)total), kb, ClampedCursor(player, 32))) {
						lead = false;
						anySpawned = true;
					}
					continue;
				}

				int damage = Math.Max(1, (int)(total / count));
				var code = new SpellCode(chain, stage, ColorAspect(chain, core), lead: false, children: children);

				// 每层触发都有自己的形态与效果。出手时一起结算，避免下一层沿用上一层的伤害。
				int depth = 0;
				for (SubClause sc = sub; sc != null; sc = sc.Sub)
					depth++;
				int[] subDamage = depth == 0 ? Array.Empty<int>() : new int[depth];
				int layer = 0;
				for (SubClause sc = sub; sc != null; sc = sc.Sub) {
					float subTotal = power * SpellBalance.DamageRatio(sc.Chain);
					subDamage[layer++] = Math.Max(1, (int)(subTotal / count));
				}

				switch (chain.Form) {
					case GlyphId.Bolt: {
						float spread = count == 1 ? 0f : 0.11f;
						for (int i = 0; i < count; i++) {
							float off = (i - (count - 1) / 2f) * spread;
							int who = Spawn<GlyphBoltProj>(src, hand, chainAim.RotatedBy(off) * GlyphBoltProj.Speed * speed, damage, kb, player, code.WithLead(lead && i == 0));
							RegisterRelease(who, releaseTag, sub, subDamage, code.ColorAspect, kb, src);
							trial = CodexPlayer.ObserveBolt(trial, chain, who);
						}
						break;
					}
					case GlyphId.Touch: {
						int who = Spawn<GlyphTouchProj>(src, mount, Vector2.Zero, damage, kb * 1.3f, player, code.WithLead(lead), chainAim.ToRotation());
						RegisterRelease(who, releaseTag, sub, subDamage, code.ColorAspect, kb, src);
						break;
					}
					case GlyphId.Self: {
						int pulses = Math.Max(1, GlyphSelfProj.Duration(stage) / GlyphSelfProj.PulseTicks);
						int who = Spawn<GlyphSelfProj>(src, player.MountedCenter, Vector2.Zero, Math.Max(1, (int)(total / pulses)), kb, player, code.WithLead(lead));
						RegisterRelease(who, releaseTag, null, default, code.ColorAspect, kb, src);
						break;
					}
					case GlyphId.Foot: {
						int who = Spawn<GlyphFootProj>(src, Ground((rewinding ? replay.Foot : player.Bottom) - new Vector2(0f, 8f)), Vector2.Zero, Math.Max(1, (int)(total / GlyphFootProj.Pulses)), kb, player, code.WithLead(lead));
						RegisterRelease(who, releaseTag, null, default, code.ColorAspect, kb, src);
						break;
					}
					case GlyphId.Strike: {
						Vector2 target = rewinding ? replay.Cursor : ClampedCursor(player, 32);
						if (chain.Has(GlyphId.Seek) && NearestEnemy(target, 16f * 8f, out Vector2 foe2))
							target = foe2;
						for (int i = 0; i < count; i++) {
							// Main strike on the cursor, side strikes alternate left / right and fall a little later.
							int side = i == 0 ? 0 : (i % 2 == 1 ? -1 : 1) * ((i + 1) / 2);
							Vector2 at = Ground(target + new Vector2(side * 16f * 4.5f, 0f));
							int who = Spawn<GlyphStrikeProj>(src, at, Vector2.Zero, damage, kb, player, code.WithLead(lead && i == 0), i * 7f);
							RegisterRelease(who, releaseTag, sub, subDamage, code.ColorAspect, kb, src);
						}
						break;
					}
					// ---- M3-g5 / T2-G forms: each one's total damage is the sentence's own, spread over the hits it can make ----
					case GlyphId.Ray: {
						// Velocity = the aim direction (unit); the owner keeps it pointed at the cursor while the beam lives.
						int who = Spawn<GlyphRayProj>(src, mount, chainAim, Math.Max(1, (int)(total / SpellBalance.RayHits(stage))), kb, player, code.WithLead(lead));
						RegisterRelease(who, releaseTag, null, default, code.ColorAspect, kb, src);
						break;
					}
					case GlyphId.Orbit: {
						int hits = Math.Max(1, SpellBalance.OrbitLife(stage) / SpellBalance.OrbitHitTicks);
						int who = Spawn<GlyphOrbitProj>(src, player.MountedCenter, Vector2.Zero, Math.Max(1, (int)(total / hits)), kb, player, code.WithLead(lead));
						RegisterRelease(who, releaseTag, null, default, code.ColorAspect, kb, src);
						break;
					}
					case GlyphId.Summon: {
						int who = Spawn<GlyphFamiliarProj>(src, player.MountedCenter - new Vector2(0f, 40f), Vector2.Zero, Math.Max(1, (int)(total / SpellBalance.FamiliarShots)), kb, player, code.WithLead(lead));
						RegisterRelease(who, releaseTag, null, default, code.ColorAspect, kb, src);
						break;
					}
					// ---- M4 T2-B forbidden forms ----
					case GlyphId.VoidStep: {
						int who = Spawn<GlyphVoidProj>(src, hand, chainAim * SpellBalance.VoidStepSpeed, damage, kb, player, code.WithLead(lead));
						RegisterRelease(who, releaseTag, null, default, code.ColorAspect, kb, src);
						break;
					}
					case GlyphId.Eclipse: {
						Vector2 at = Ground(rewinding ? replay.Cursor : ClampedCursor(player, 32));
						int who = Spawn<GlyphEclipseProj>(src, at, Vector2.Zero, Math.Max(1, (int)(total / SpellBalance.EclipseHits)), kb, player, code.WithLead(lead));
						RegisterRelease(who, releaseTag, null, default, code.ColorAspect, kb, src);
						break;
					}
				}
				lead = false;
				anySpawned = true;
			}

			if (!anySpawned)
				return false;
			if (replaying) {
				SoundEngine.PlaySound(SoundID.Item8 with { Volume = 0.35f, Pitch = 0.4f }, player.Center);
				return true;
			}
			if (!nameSeal && !player.CheckMana(book, mana, pay: true))
				return false;
			PayLife(player, life);
			player.manaRegenDelay = (int)player.maxRegenDelay;
			// 星蚀: the column eats the quiet after it, 3 s without natural mana regeneration (m4-systems 2.2).
			foreach (SpellChain c in rel.Sentences) {
				if (c.Form == GlyphId.Eclipse)
					player.manaRegenDelay = Math.Max(player.manaRegenDelay, SpellBalance.EclipseRegenDelay);
			}
			casting.SetCursor(slot, rel.NextCursor, glyphBook.PageKey(slot));
			if (trial != BoltTrial.None)
				player.GetModPlayer<CodexPlayer>().RecordTrial(trial);
			if (poolShare > 0)
				pool.Pay(poolShare);
			float insight = ForbiddenRules.InsightOf(rel, nameSeal);
			if (insight > 0f)
				player.GetModPlayer<ForbiddenPlayer>().AddInsight(insight);
			// Pollution must use the un-scaled mana (SpellBalance.Pollution's doc), via tier 1 (see ManaCost's doc above).
			int unscaledMana = ManaCost(rel, 1, rawStage, core);
			// 固灵 (T2-E): the trait cuts the dissonance a cast adds by 40%.
			Dissonance.Pollute(player.Center, DissonanceSource.Spell, Math.Max(1, (int)MathF.Round(SpellBalance.Pollution(unscaledMana) * BookCore.DissonanceMult(core))));
			// 回响和逆时保留原法术的触发链。重放在上方已返回，不会再安排重放。
			if (glyphBook.ActiveHasSeal(GlyphId.Echo) && Main.rand.NextFloat() < SpellBalance.EchoChance)
				player.GetModPlayer<GlyphSealPlayer>().QueueEcho(new EchoReplay(rel, releaseTag, glyphBook, power, kb), rawStage);
			if (rel.Rewind)
				player.GetModPlayer<GlyphSealPlayer>().QueueEcho(new EchoReplay(rel, releaseTag, glyphBook, power, kb, true, mount, aim, ClampedCursor(player, 32), player.Bottom), rawStage);
			// 本页的终极字形一起出手，等这一发都处理完再开始冷却。
			if (rawStage >= SpellBalance.UltimateMinStage && player.GetModPlayer<UltimatePlayer>().Ready) {
				Span<GlyphId> ultimates = stackalloc GlyphId[SpellBalance.MaxSealSlots];
				int count = glyphBook.ActiveUltimates(ultimates);
				bool fired = false;
				for (int i = 0; i < count; i++)
					fired |= UltimateCaster.Cast(player, book, ultimates[i], UltimateCaster.Total(player, book, core, pactBonus));
				if (fired)
					player.GetModPlayer<UltimatePlayer>().Start();
			}
			SoundEngine.PlaySound((stage == 3 ? SoundID.Item117 : SoundID.Item8) with { Volume = 0.5f + 0.15f * stage, Pitch = 0.15f * (stage - 1) }, player.Center);
			return true;
		}

		// ---------- M4 T2-B: 吞池 and 名之缄 ----------

		/// <summary>The mana of a release before the book core's cut and the tick sources': base price x stage x group discount. What a pool's share is a part of.</summary>
		private static float PriceBeforeCut(in GlyphPage.Release rel, int tier, int stage)
		{
			float manaFactor = GlyphPage.ManaFactor(GlyphPage.Arrange(rel.Sentences, rel.Subs, rel.Delay, rel.Final));
			return GlyphPage.SumManaBase(rel.Sentences, rel.Subs, tier, rel.ControlMana) * SpellBalance.StageManaOf(stage) * manaFactor;
		}

		/// <summary>
		/// The pool contributes its share of the price after core and tuning discounts.
		/// </summary>
		public static int PoolShareOf(in GlyphPage.Release rel, int tier, int stage, CrystalData core, float share)
		{
			if (rel.Sentences.Length == 0 || share <= 0f)
				return 0;
			return Math.Max(0, (int)MathF.Round(PriceBeforeCut(rel, tier, stage) * (1f - RawCoreCut(rel, core)) * share));
		}

		/// <summary>名之缄: every point of mana becomes this much life, at least 1 when there is a price.</summary>
		public static int LifeCostOf(int mana) => mana <= 0 ? 0 : Math.Max(1, (int)MathF.Ceiling(mana * SpellBalance.NameSealLifePerMana));

		internal static int ExtraLife(in GlyphPage.Release rel, bool nameSeal, int pact, int overflow) =>
			pact + (overflow > 0 && ForbiddenRules.InsightOf(rel, nameSeal) > 0f ? overflow : 0);

		internal static int LifeCost(Player player, GlyphBook book, in GlyphPage.Release rel, int mana)
		{
			bool nameSeal = book.ActiveHasSeal(GlyphId.NameSeal);
			int pact = book.ActiveHasSeal(GlyphId.Pact) ? PactCostOf(player.statLifeMax2) : 0;
			return (nameSeal ? LifeCostOf(mana) : 0) + ExtraLife(rel, nameSeal, pact, ForbiddenRules.OverflowCost(player));
		}

		internal static bool LifeAllows(Player player, int cost) => player.statLife > cost;

		private static void PayLife(Player player, int cost)
		{
			if (cost <= 0)
				return;
			player.statLife -= cost;
			player.netLife = true;
			CombatText.NewText(player.Hitbox, new Color(190, 60, 80), -cost);
		}

		/// <summary>Whether the cast of <paramref name="rel"/> at <paramref name="stage"/> can be paid: mana, or life under 名之缄. The charge and the use gate ask this instead of reading statMana.</summary>
		public static bool Affordable(Player player, GlyphBook book, in GlyphPage.Release rel, int stage)
		{
			int mana = ManaCost(rel, book.Tier, stage, book.Core);
			return LifeAllows(player, LifeCost(player, book, rel, mana))
				&& (book.ActiveHasSeal(GlyphId.NameSeal) || player.statMana >= mana);
		}

		internal static int PactCostOf(int maxLife) => Math.Max(1, (int)(maxLife * SpellBalance.PactLifeCost));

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

		private static int Spawn<T>(IEntitySource src, Vector2 pos, Vector2 vel, int damage, float kb, Player player, SpellCode code, float ai1 = 0f) where T : ModProjectile =>
			Projectile.NewProjectile(src, pos, vel, ModContent.ProjectileType<T>(), damage, kb, player.whoAmI, code.PackChain(), ai1, code.PackMeta());

		private static void RegisterRelease(int projWhoAmI, uint releaseTag, SubClause sub, ReadOnlyMemory<int> subDamage, int colorAspect, float knockback, IEntitySource source)
		{
			if (projWhoAmI < 0 || projWhoAmI >= Main.maxProjectiles) // NewProjectile answers maxProjectiles when no slot is free
				return;
			if (sub != null)
				GlyphPayloads.Register(projWhoAmI, releaseTag, sub, subDamage, colorAspect, knockback, source);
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
