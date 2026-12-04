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
	/// Total damage = 3 s of the book's output at the arrangement ceiling = W x (3 x 60 / UseTime) x 1.61 x zones, divided by the hits its shape can make on one target.
	/// Every projectile carries the release's tag, so the hit ledger of the same release (10% of a Boss) and the ultimate's own 6% both apply, and the smaller wins.
	/// </summary>
	public static class UltimateCaster
	{
		/// <summary>Projectiles each shape adds (for the live cap of 60 per player).</summary>
		public static int ProjectilesOf(GlyphId id) => id switch {
			GlyphId.Starshatter => SpellBalance.ShatterShards,
			GlyphId.Starfall => SpellBalance.StarfallStars,
			_ => 1,
		};

		/// <summary>Total damage of one ultimate before it is divided over its hits.</summary>
		public static float Total(Player player, Item book, CrystalData core, float sealBody)
		{
			float seconds = SpellBalance.UltimateSeconds * 60f / SpellBalance.UseTime;
			return player.GetWeaponDamage(book) * seconds * SpellBalance.ArrangeCap * SpellCaster.DamageZone(player, default, core, sealBody);
		}

		/// <summary>The cursor, held to 32 tiles from the caster like the strike form's.</summary>
		private static Vector2 Cursor(Player player)
		{
			Vector2 off = Main.MouseWorld - player.Center;
			float range = 16f * 32f;
			return off.Length() > range ? player.Center + off.SafeNormalize(Vector2.UnitX) * range : Main.MouseWorld;
		}

		/// <summary>Spawns the shape. False (nothing spawned, cooldown untouched) when the player has no room for it under the live cap.</summary>
		public static bool Cast(Player player, Item book, GlyphId id, uint tag, float total, int liveCap)
		{
			if (player.Casting().LiveModProjectiles() + ProjectilesOf(id) > liveCap)
				return false;
			IEntitySource src = player.GetSource_ItemUse(book);
			Vector2 at = Cursor(player);
			float kb = 4f;
			switch (id) {
				case GlyphId.Sunfall: {
					Vector2 center = new(at.X, at.Y - SpellBalance.SunfallSkyGap + SpellBalance.SunfallHeight * 0.5f);
					int damage = Math.Max(1, (int)(total / SpellBalance.SunfallHits));
					Register(Projectile.NewProjectile(src, center, Vector2.Zero, ModContent.ProjectileType<UltimateSunfallProj>(), damage, kb, player.whoAmI), tag);
					break;
				}
				case GlyphId.Starshatter: {
					int damage = Math.Max(1, (int)(total / SpellBalance.ShatterShards));
					float start = Main.rand.NextFloat(MathHelper.TwoPi);
					for (int i = 0; i < SpellBalance.ShatterShards; i++) {
						float a = start + MathHelper.TwoPi * i / SpellBalance.ShatterShards + Main.rand.NextFloat(-0.08f, 0.08f);
						Vector2 vel = a.ToRotationVector2() * SpellBalance.ShatterSpeed * Main.rand.NextFloat(0.85f, 1.15f);
						Register(Projectile.NewProjectile(src, at, vel, ModContent.ProjectileType<UltimateShardProj>(), damage, kb, player.whoAmI), tag);
					}
					break;
				}
				case GlyphId.NebulaFall: {
					int damage = Math.Max(1, (int)total);
					Register(Projectile.NewProjectile(src, at, Vector2.Zero, ModContent.ProjectileType<UltimateNebulaProj>(), damage, kb, player.whoAmI), tag);
					break;
				}
				case GlyphId.Starfall: {
					int damage = Math.Max(1, (int)(total / SpellBalance.StarfallStars));
					int stars = SpellBalance.StarfallStars;
					for (int i = 0; i < stars; i++) {
						// Five points spread along the width of the burst (12 tiles either side of the cursor), a little off line so they do not form a comb.
						float fx = (i - (stars - 1) / 2f) / ((stars - 1) / 2f);
						Vector2 point = new(at.X + fx * SpellBalance.StarfallSpread * 0.9f + Main.rand.NextFloat(-24f, 24f), at.Y + Main.rand.NextFloat(-24f, 24f));
						point = SpellCaster.Ground(point);
						Vector2 from = point + new Vector2(-16f * 14f, -16f * 44f);
						from.Y = Math.Max(from.Y, 160f);
						Register(Projectile.NewProjectile(src, from, Vector2.Zero, ModContent.ProjectileType<UltimateStarProj>(), damage, kb, player.whoAmI, point.X, point.Y, i * 7f), tag);
					}
					break;
				}
				default:
					return false;
			}
			return true;
		}

		private static void Register(int who, uint tag)
		{
			if (who >= 0 && who < Main.maxProjectiles)
				GlyphPayloads.RegisterReleaseTag(who, tag);
		}
	}

	/// <summary>Clears the 6% ledgers when the mod unloads.</summary>
	public sealed class UltimateSystem : ModSystem
	{
		public override void Unload() => UltimateLedger.Unload();

		public override void OnWorldUnload() => UltimateLedger.Unload();
	}
}
