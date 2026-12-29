using System;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Data;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>
	/// Cooldown of the ultimate glyph (M4 T2-B, m4-systems 3.2): 30 s, kept on the owner's client (spell projectiles are client authority) and not saved:
	/// a fresh world entry starts ready, which costs nothing because the cooldown only limits a 3-second burst.
	/// </summary>
	public sealed class UltimatePlayer : ModPlayer
	{
		public int Cooldown { get; private set; }

		public bool Ready => Cooldown <= 0;

		public float Fraction => Cooldown / (float)SpellBalance.UltimateCooldownTicks;

		public void Start() => Cooldown = SpellBalance.UltimateCooldownTicks;

		public override void PostUpdate()
		{
			if (Cooldown > 0 && Player.whoAmI == Main.myPlayer)
				Cooldown--;
		}

		public override void OnEnterWorld() => Cooldown = 0;
	}

	/// <summary>
	/// Casts an ultimate (M4 T2-B, m4-systems 3.2). Called once by <see cref="SpellCaster.CastGroup"/>, after the normal release of a charge held to
	/// <see cref="SpellBalance.UltimateMinStage"/> or more, when the held page carries an ultimate seal and the cooldown is ready; costs no mana.
	/// Its total damage scales with the book's damage and casting bonuses, divided over the shape's hits or projectiles.
	/// </summary>
	public static class UltimateCaster
	{
		private static int ProjectilesOf(GlyphId id) => id switch {
			GlyphId.Starshatter => SpellBalance.ShatterShards,
			GlyphId.Starfall => SpellBalance.StarfallStars,
			_ => 1,
		};

		/// <summary>Total damage of one ultimate before it is divided over its hits.</summary>
		public static float Total(Player player, Item book, CrystalData core, float sealBody)
		{
			float seconds = SpellBalance.UltimateSeconds * 60f / SpellBalance.UseTime;
			return player.GetWeaponDamage(book) * seconds * SpellBalance.UltimateDamageScale * SpellCaster.DamageZone(player, default, core, sealBody);
		}

		/// <summary>The cursor, held to 32 tiles from the caster like the strike form's.</summary>
		private static Vector2 Cursor(Player player)
		{
			Vector2 off = Main.MouseWorld - player.Center;
			float range = 16f * 32f;
			return off.Length() > range ? player.Center + off.SafeNormalize(Vector2.UnitX) * range : Main.MouseWorld;
		}

		/// <summary>Spawns the shape and returns whether it created a projectile.</summary>
		public static bool Cast(Player player, Item book, GlyphId id, float total) =>
			CastAt(player, player.GetSource_ItemUse(book), Cursor(player), id, total, groundStars: true);

		internal static bool CastAt(Player player, IEntitySource src, Vector2 at, GlyphId id, float total, bool groundStars)
		{
			if (SpellCaster.ProjectileRoom(player) < ProjectilesOf(id))
				return false;
			float kb = 4f;
			bool spawned = false;
			switch (id) {
				case GlyphId.Sunfall: {
					// The engine retires a projectile when its hitbox crosses the world ceiling.
					float top = Math.Max(Main.topWorld + 1f, at.Y - SpellBalance.SunfallSkyGap);
					Vector2 center = new(at.X, top + SpellBalance.SunfallHeight * 0.5f);
					int damage = Math.Max(1, (int)(total / SpellBalance.SunfallHits));
					return Spawn<UltimateSunfallProj>(src, center, Vector2.Zero, damage, kb, player.whoAmI);
				}
				case GlyphId.Starshatter: {
					int damage = Math.Max(1, (int)(total / SpellBalance.ShatterShards));
					float start = Main.rand.NextFloat(MathHelper.TwoPi);
					for (int i = 0; i < SpellBalance.ShatterShards; i++) {
						float a = start + MathHelper.TwoPi * i / SpellBalance.ShatterShards + Main.rand.NextFloat(-0.08f, 0.08f);
						Vector2 vel = a.ToRotationVector2() * SpellBalance.ShatterSpeed * Main.rand.NextFloat(0.85f, 1.15f);
						spawned |= Spawn<UltimateShardProj>(src, at, vel, damage, kb, player.whoAmI);
					}
					break;
				}
				case GlyphId.NebulaFall: {
					int damage = Math.Max(1, (int)total);
					return Spawn<UltimateNebulaProj>(src, at, Vector2.Zero, damage, kb, player.whoAmI);
				}
				case GlyphId.Starfall: {
					int damage = Math.Max(1, (int)(total / SpellBalance.StarfallStars));
					int stars = SpellBalance.StarfallStars;
					for (int i = 0; i < stars; i++) {
						// Five points spread along the width of the burst (12 tiles either side of the cursor), a little off line so they do not form a comb.
						float fx = (i - (stars - 1) / 2f) / ((stars - 1) / 2f);
						Vector2 point = new(at.X + fx * SpellBalance.StarfallSpread * 0.9f + Main.rand.NextFloat(-24f, 24f), at.Y + Main.rand.NextFloat(-24f, 24f));
						// The book targets terrain. An ember instead bursts around a hit, even high above a platform.
						if (groundStars)
							point = SpellCaster.Ground(point);
						else if (i == stars / 2)
							point = at;
						Vector2 from = point + new Vector2(-16f * 14f, -16f * 44f);
						from.Y = Math.Max(from.Y, 160f);
						spawned |= Spawn<UltimateStarProj>(src, from, Vector2.Zero, damage, kb, player.whoAmI, point.X, point.Y, i * 7f);
					}
					break;
				}
				default:
					return false;
			}
			return spawned;
		}

		private static bool Spawn<T>(IEntitySource source, Vector2 at, Vector2 velocity, int damage, float knockback, int owner,
			float ai0 = 0f, float ai1 = 0f, float ai2 = 0f) where T : ModProjectile
		{
			int who = Projectile.NewProjectile(source, at, velocity, ModContent.ProjectileType<T>(), damage, knockback, owner, ai0, ai1, ai2);
			return who >= 0 && who < Main.maxProjectiles;
		}
	}
}
