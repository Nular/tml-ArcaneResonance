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
	/// The chain interpreter: turns (chain, stage, book core) into mana, damage and projectiles.
	/// Runs on the caster's client only; projectiles are synced by vanilla (chosen-design 10.2, conventions 5).
	/// Enforces chosen-design 9: at most 12 projectiles per cast (split shards and chain arcs included), no recursion,
	/// at most 60 live per player. Damage goes through ArcaneZones (plan.md 2.2 #1): body zone from the book, the other
	/// zones from gear, environment and potions, all capped by the stage cap. Every cast adds dissonance (2.2 #5).
	/// </summary>
	public static class SpellCaster
	{
		/// <summary>Mana of a cast after the book core discount (capped at -35%).</summary>
		public static int ManaCost(SpellChain chain, int stage, CrystalData core)
		{
			float cut = CoreMatches(chain, core) ? SpellBalance.CoreManaCut : 0f;
			cut = ArcaneLimits.ClampManaCut(cut);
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
		public static float DamageZone(Player player, SpellChain chain, CrystalData core)
		{
			ArcaneZones z = player.Zones();
			float body = Math.Clamp(GlyphPlayer.BodyBonus(player, core), 0f, ArcaneZones.BodyCap);
			float total = (1f + body) * (1f + z.Gear) * (1f + z.Env) * (1f + z.Potion);
			return Math.Min(total, ArcaneZones.StageCap());
		}

		/// <summary>Total damage of one cast, before it is split between its projectiles.</summary>
		public static float CastDamage(Player player, Item book, SpellChain chain, int stage, CrystalData core)
		{
			float d = player.GetWeaponDamage(book) * SpellBalance.FormDamage(chain.Form) * SpellBalance.StageDamage[stage - 1] * DamageZone(player, chain, core);
			if (chain.Has(GlyphId.Delay))
				d *= SpellBalance.DelayDamage;
			return d;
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

		/// <summary>Casts on the local client. Returns false when nothing was cast (locked, no mana, cap reached).</summary>
		/// <param name="bookTier">The book's binding tier (M3 5.2), for slots / chain length; <see cref="Content.Glyphs.GlyphBook.Tier"/>.</param>
		public static bool Cast(Player player, Item book, SpellChain chain, int stage, CrystalData core, Vector2 aim, int bookTier)
		{
			if (player.whoAmI != Main.myPlayer || !chain.IsValid)
				return false;
			if (!chain.IsUnlockedFor(player, bookTier)) {
				Main.NewText(chain.Length > SpellBalance.ChainLengthNow(bookTier) ? GlyphText.TooLong.Value : GlyphText.Locked.Value, Color.Orange);
				return false;
			}
			if (CircleGlyphs.IsCircle(chain.Form) && SpellCasterHooks.CastCircle == null) {
				Main.NewText(GlyphText.NoCircle.Value, Color.Orange);
				return false;
			}
			stage = Math.Clamp(stage, 1, 3);
			// Not enough mana for the charged stage: fall back to what can be paid.
			while (stage > 1 && player.statMana < ManaCost(chain, stage, core))
				stage--;
			int mana = ManaCost(chain, stage, core);

			// Caps: the book's own design caps and the server settings, whichever is lower (M1 review 2.2).
			// ArcaneServerConfig is server-side, so this client reads the server's synced copy.
			var cfg = ArcaneServerConfig.Instance;
			int design = Math.Min(SpellBalance.ProjectileCount(chain.Form, stage), SpellBalance.MaxProjectilesPerCast);
			int perCast = Math.Min(SpellBalance.MaxProjectilesPerCast, Math.Max(1, cfg.MaxProjectilesPerCast));
			int planned = Math.Min(design, perCast);
			int livePerPlayer = Math.Min(SpellBalance.MaxLiveProjectilesPerPlayer, Math.Max(1, cfg.MaxProjectilesPerPlayer));
			int room = livePerPlayer - player.Casting().LiveModProjectiles();
			int count = Math.Min(planned, room);
			if (count <= 0) {
				Main.NewText(GlyphText.TooMany.Value, Color.Orange);
				return false;
			}
			// Split / chain children: primaries + children stay within the per-cast cap and the live room.
			int children = SpellBalance.ChildrenPerPrimary(chain, count);
			int childRoom = Math.Max(0, Math.Min(perCast, room) - count) / count;
			children = Math.Min(children, childRoom);

			// Damage per projectile uses the design count (before any setting or live cap),
			// so a lower cap only removes projectiles and never makes the remaining ones hit harder.
			float total = CastDamage(player, book, chain, stage, core);
			int damage = Math.Max(1, (int)(total / design));
			float kb = player.GetWeaponKnockback(book);
			var code = new SpellCode(chain, stage, ColorAspect(chain, core), lead: false, children: children);
			IEntitySource src = player.GetSource_ItemUse(book);
			aim = aim.SafeNormalize(Vector2.UnitX * player.direction);
			if (chain.Has(GlyphId.Seek) && chain.Form == GlyphId.Touch && NearestEnemy(player.Center, 16f * 10f, out Vector2 foe))
				aim = (foe - player.Center).SafeNormalize(aim);
			Vector2 hand = player.MountedCenter + aim * 16f;

			if (CircleGlyphs.IsCircle(chain.Form)) {
				if (!player.CheckMana(book, mana, pay: false) || !SpellCasterHooks.CastCircle(player, src, code.WithLead(true), Math.Max(1, (int)total), kb, ClampedCursor(player, 32)))
					return false;
			}
			if (!player.CheckMana(book, mana, pay: true))
				return false;
			player.manaRegenDelay = (int)player.maxRegenDelay;

			switch (chain.Form) {
				case GlyphId.Bolt: {
					float spread = count == 1 ? 0f : 0.11f;
					for (int i = 0; i < count; i++) {
						float off = (i - (count - 1) / 2f) * spread;
						Spawn<GlyphBoltProj>(src, hand, aim.RotatedBy(off) * GlyphBoltProj.Speed, damage, kb, player, code.WithLead(i == 0));
					}
					break;
				}
				case GlyphId.Touch:
					Spawn<GlyphTouchProj>(src, player.MountedCenter, Vector2.Zero, damage, kb * 1.3f, player, code.WithLead(true), aim.ToRotation());
					break;
				case GlyphId.Self: {
					// One aura per player: a new one replaces the old.
					KillOwn<GlyphSelfProj>(player);
					int pulses = Math.Max(1, GlyphSelfProj.Duration(stage) / GlyphSelfProj.PulseTicks);
					Spawn<GlyphSelfProj>(src, player.MountedCenter, Vector2.Zero, Math.Max(1, (int)(total / pulses)), kb, player, code.WithLead(true));
					break;
				}
				case GlyphId.Foot: {
					// Cast at the feet; it stays where it was cast. One per player.
					KillOwn<GlyphFootProj>(player);
					Spawn<GlyphFootProj>(src, Ground(player.Bottom - new Vector2(0f, 8f)), Vector2.Zero, Math.Max(1, (int)(total / GlyphFootProj.Pulses)), kb, player, code.WithLead(true));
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
						Spawn<GlyphStrikeProj>(src, at, Vector2.Zero, damage, kb, player, code.WithLead(i == 0), i * 7f);
					}
					break;
				}
			}
			// M3 S2 (design 2.4 R2): mana here must stay unscaled by the book's binding tier (SpellBalance.Pollution's doc).
			Dissonance.Pollute(player.Center, DissonanceSource.Spell, SpellBalance.Pollution(mana));
			SoundEngine.PlaySound((stage == 3 ? SoundID.Item117 : SoundID.Item8) with { Volume = 0.5f + 0.15f * stage, Pitch = 0.15f * (stage - 1) }, player.Center);
			return true;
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

		private static void Spawn<T>(IEntitySource src, Vector2 pos, Vector2 vel, int damage, float kb, Player player, SpellCode code, float ai1 = 0f) where T : ModProjectile =>
			Projectile.NewProjectile(src, pos, vel, ModContent.ProjectileType<T>(), damage, kb, player.whoAmI, code.PackChain(), ai1, code.PackMeta());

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
