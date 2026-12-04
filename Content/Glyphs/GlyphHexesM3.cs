using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Glyphs
{
	// M3-g5 / T2-G: the six new effects' buffs. Same rules as GlyphHexes.cs: NPC debuffs are added on the hitting client and
	// synced by vanilla; their effect runs where the NPC AI runs, in GlyphM3NPC below. All share the placeholder hex icon.
	// None of them adds damage: they only control or set up (m3-glyph-combo 2.3: "伤害中性，只做控制和配伍").

	/// <summary>Base of this file's buffs: texts live in T2-G's own hjson (Mods.ArcaneResonance.M3G.Buffs.*).</summary>
	public abstract class GlyphM3Buff : GlyphHexBuff
	{
		public override string LocalizationCategory => "M3G.Buffs";
	}

	/// <summary>霜凝: slowed 35% (boss 10%); a second hit while still frosted freezes a normal enemy for half a second (once per 6 s).</summary>
	public sealed class GlyphFrosted : GlyphM3Buff { }

	/// <summary>Keeps 霜凝's freeze from repeating (invisible bookkeeping, same convention as the reaction buffs).</summary>
	public sealed class GlyphFrostCool : GlyphM3Buff { }

	/// <summary>雾隐: the enemy's contact damage x0.75 (boss x0.9).</summary>
	public sealed class GlyphMisted : GlyphM3Buff { }

	/// <summary>雾隐 on the caster: aggro -300, so enemies pick other targets.</summary>
	public sealed class GlyphMistCloak : GlyphM3Buff
	{
		protected override bool IsDebuff => false;

		public override void Update(Player player, ref int buffIndex) => player.aggro -= SpellBalance.MistAggro;
	}

	/// <summary>晶刺: spikes rise under the enemy 0.5 s later and pin it for 0.6 s (boss: slowed 15% for that time).</summary>
	public sealed class GlyphThorned : GlyphM3Buff { }

	/// <summary>腐朽: defense -2 at once, -1 more every 0.75 s, at most -10.</summary>
	public sealed class GlyphDecayed : GlyphM3Buff
	{
		public override void Update(NPC npc, ref int buffIndex)
		{
			int age = npc.GetGlobalNPC<GlyphM3NPC>().DecayAge;
			npc.defense -= System.Math.Min(SpellBalance.DecayMaxDefense, SpellBalance.DecayStartDefense + age / SpellBalance.DecayStepTicks);
		}
	}

	/// <summary>雷殛: charged; the next hit it takes from a glyph spell arcs to up to 2 other enemies (<see cref="GlyphReactions"/>).</summary>
	public sealed class GlyphCharged : GlyphM3Buff { }

	/// <summary>灵缚: held inside a 5-tile leash around where it was bound (boss: slowed 10%).</summary>
	public sealed class GlyphBound : GlyphM3Buff { }

	public sealed class GlyphM3NPC : GlobalNPC
	{
		public override bool InstancePerEntity => true;

		/// <summary>Ticks 腐朽 has been on this enemy; read by <see cref="GlyphDecayed"/>.</summary>
		public int DecayAge;
		private int thornAge, pinTicks;
		private bool bound;
		private Vector2 anchor;

		public override void PostAI(NPC npc)
		{
			// M5 D (M4 review S5 rule): every position change below (frost slow, pin, leash) is made only where NPC movement is owned (server / single player), not on a multiplayer client.
			// The timers (thornAge, pinTicks, bound, anchor) still run on every side; only the writes to position / velocity are skipped.
			bool owner = Main.netMode != NetmodeID.MultiplayerClient;
			if (owner && npc.HasBuff<GlyphFrosted>())
				npc.position -= npc.velocity * (npc.boss ? SpellBalance.FrostBossSlow : SpellBalance.FrostSlow);

			DecayAge = npc.HasBuff<GlyphDecayed>() ? DecayAge + 1 : 0;

			// 晶刺: a short fuse, then the pin.
			if (pinTicks <= 0 && npc.HasBuff<GlyphThorned>()) {
				if (++thornAge >= SpellBalance.ThornFuseTicks) {
					pinTicks = SpellBalance.ThornPinTicks;
					thornAge = 0;
					int i = npc.FindBuffIndex(ModContent.BuffType<GlyphThorned>());
					if (i >= 0)
						npc.DelBuff(i);
					if (!Main.dedServ)
						SpikeBurst(npc);
				}
			}
			else if (pinTicks <= 0)
				thornAge = 0;
			if (pinTicks > 0) {
				pinTicks--;
				if (owner)
					npc.position -= npc.velocity * (npc.boss ? SpellBalance.ThornBossSlow : 1f);
			}

			// 灵缚: the leash.
			if (npc.HasBuff<GlyphBound>()) {
				if (!bound) {
					bound = true;
					anchor = npc.Center;
				}
				if (npc.boss) {
					if (owner)
						npc.position -= npc.velocity * SpellBalance.BindBossSlow;
				}
				else if (owner) {
					Vector2 off = npc.Center - anchor;
					if (off.LengthSquared() > SpellBalance.BindRadius * SpellBalance.BindRadius) {
						Vector2 dir = off.SafeNormalize(Vector2.UnitX);
						npc.Center = anchor + dir * SpellBalance.BindRadius;
						float outward = Vector2.Dot(npc.velocity, dir);
						if (outward > 0f)
							npc.velocity -= dir * outward; // cancel only the part that pulls against the leash
					}
				}
			}
			else
				bound = false;

			if (Main.dedServ)
				return;
			if (npc.HasBuff<GlyphFrosted>() && Main.rand.NextBool(6))
				Mote(npc, AspectRegistry.Get(M3GIds.AspectFrost).Color, glow: false);
			if (npc.HasBuff<GlyphMisted>() && Main.rand.NextBool(6))
				Mote(npc, AspectRegistry.Get(M3GIds.AspectMist).Color, glow: false);
			if (npc.HasBuff<GlyphDecayed>() && Main.rand.NextBool(7))
				Mote(npc, AspectRegistry.Get(M3GIds.AspectDecay).Color, glow: false);
			if (npc.HasBuff<GlyphCharged>() && Main.rand.NextBool(5)) {
				Color storm = AspectRegistry.Get(M3GIds.AspectStorm).Color;
				Lighting.AddLight(npc.Center, storm.ToVector3() * 0.3f);
				Mote(npc, storm, glow: true);
			}
			if (npc.HasBuff<GlyphBound>() && Main.rand.NextBool(6))
				Mote(npc, AspectRegistry.Get(M3GIds.AspectSpirit).Color, glow: true);
		}

		private static void SpikeBurst(NPC npc)
		{
			Color c = AspectRegistry.Get(M3GIds.AspectCrystalline).Color;
			float budget = FxSafety.ParticleScale(Main.myPlayer);
			int n = (int)(FxQuality.Particles(10) * budget);
			for (int i = 0; i < n; i++) {
				FxParticles.Spawn(new FxParticle {
					Position = new Vector2(Main.rand.NextFloat(npc.Left.X, npc.Right.X), npc.Bottom.Y),
					Velocity = new Vector2(Main.rand.NextFloat(-0.6f, 0.6f), -Main.rand.NextFloat(2f, 4.5f)),
					Drag = 0.92f,
					Scale = Main.rand.NextFloat(0.2f, 0.34f),
					ScaleEnd = 0f,
					Color = c,
					Glow = true,
					MaxLife = 22,
					Motion = FxMotion.Drift,
					Sprite = FxSprite.Spark,
					Layer = FxLayer.BehindNPCs,
				});
			}
		}

		private static void Mote(NPC npc, Color c, bool glow)
		{
			FxParticles.Spawn(new FxParticle {
				Position = Main.rand.NextVector2FromRectangle(npc.Hitbox),
				Velocity = new Vector2(0f, -Main.rand.NextFloat(0.2f, 0.7f)),
				Drag = 0.96f,
				Scale = 0.22f,
				ScaleEnd = 0f,
				Spin = 0.05f,
				Color = c,
				Glow = glow,
				MaxLife = 28,
				Motion = FxMotion.Drift,
				Sprite = FxSprite.Spark,
				Layer = FxLayer.BehindNPCs,
			});
		}

		public override void ModifyHitPlayer(NPC npc, Player target, ref Player.HurtModifiers modifiers)
		{
			if (npc.HasBuff<GlyphMisted>())
				modifiers.SourceDamage *= npc.boss ? SpellBalance.MistBossDamage : SpellBalance.MistDamage;
		}

		public override void DrawEffects(NPC npc, ref Color drawColor)
		{
			if (npc.HasBuff<GlyphFrosted>())
				drawColor = Color.Lerp(drawColor, new Color(170, 215, 245, drawColor.A), 0.3f);
			if (npc.HasBuff<GlyphMisted>())
				drawColor = Color.Lerp(drawColor, new Color(200, 215, 225, drawColor.A), 0.25f);
			if (npc.HasBuff<GlyphDecayed>())
				drawColor = Color.Lerp(drawColor, new Color(120, 100, 130, drawColor.A), 0.25f);
		}
	}
}
