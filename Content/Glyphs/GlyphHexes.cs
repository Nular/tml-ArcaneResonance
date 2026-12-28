using ArcaneResonance.Common;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>
	/// Buffs of the M2 glyphs. NPC debuffs are added on the hitting client and synced by vanilla (NPC buff message);
	/// their effect runs where the NPC AI runs (server / single player). All share one placeholder icon.
	/// </summary>
	public abstract class GlyphHexBuff : ModBuff
	{
		public override string Texture => "ArcaneResonance/Content/Glyphs/GlyphHexBuff";

		protected virtual bool IsDebuff => true;

		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = IsDebuff;
			Main.buffNoSave[Type] = true;
		}
	}

	/// <summary>缠根 Root: the enemy moves 50% slower (bosses 10%).</summary>
	public sealed class GlyphRooted : GlyphHexBuff { }

	/// <summary>辉光 Radiance: the enemy takes +8% damage from everything and glows.</summary>
	public sealed class GlyphMarked : GlyphHexBuff { }

	/// <summary>碎甲 Shatter (also Corrode): defense -8, applied per hit in <see cref="GlyphHexNPC.ModifyIncomingHit"/>.</summary>
	public sealed class GlyphShattered : GlyphHexBuff { }

	/// <summary>浮空 Updraft: thrown upward once (not bosses, follows knockback resistance).</summary>
	public sealed class GlyphLofted : GlyphHexBuff { }

	/// <summary>牵引 Pull world use: the caster's item grab range is +12 tiles.</summary>
	public sealed class GlyphMagnet : GlyphHexBuff
	{
		protected override bool IsDebuff => false;
	}

	public sealed class GlyphMagnetItem : GlobalItem
	{
		public override void GrabRange(Item item, Player player, ref int grabRange)
		{
			if (player.HasBuff<GlyphMagnet>())
				grabRange += 16 * SpellBalance.MagnetTiles;
		}
	}

	public sealed class GlyphHexNPC : GlobalNPC
	{
		public override bool InstancePerEntity => true;

		private bool lofted;

		public override void PostAI(NPC npc)
		{
			if (npc.HasBuff<GlyphRooted>())
				npc.position -= npc.velocity * (npc.boss ? SpellBalance.RootBossSlow : SpellBalance.RootSlow);

			if (npc.HasBuff<GlyphLofted>()) {
				if (!lofted) {
					lofted = true;
					if (Main.netMode != NetmodeID.MultiplayerClient && !npc.boss && npc.knockBackResist > 0f) {
						npc.velocity.Y = -SpellBalance.LoftSpeed(2) * npc.knockBackResist;
						npc.netUpdate = true;
					}
				}
			}
			else
				lofted = false;

			if (Main.dedServ)
				return;
			if (npc.HasBuff<GlyphMarked>()) {
				Color c = AspectRegistry.Get(AspectRegistry.Fire).Color;
				Lighting.AddLight(npc.Center, c.ToVector3() * 0.35f);
				if (Main.rand.NextBool(6))
					Mote(npc, c, glow: true, up: true);
			}
			if (npc.HasBuff<GlyphRooted>() && Main.rand.NextBool(5))
				Mote(npc, AspectRegistry.Get(AspectRegistry.Life).Color, glow: false, up: false);
			if (npc.HasBuff<GlyphShattered>() && Main.rand.NextBool(7))
				Mote(npc, AspectRegistry.Get(AspectRegistry.Earth).Color, glow: false, up: false);
		}

		private static void Mote(NPC npc, Color c, bool glow, bool up)
		{
			FxParticles.Spawn(new FxParticle {
				Position = Main.rand.NextVector2FromRectangle(npc.Hitbox),
				Velocity = new Vector2(0f, up ? -Main.rand.NextFloat(0.4f, 1f) : Main.rand.NextFloat(0.3f, 0.8f)),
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

		public override void ModifyIncomingHit(NPC npc, ref NPC.HitModifiers modifiers)
		{
			if (npc.HasBuff<GlyphMarked>())
				modifiers.FinalDamage *= 1f + SpellBalance.MarkDamageTaken;
			ArmorBreak.Cut(ref modifiers, DefenseLoss(npc));
		}

		/// <summary>Armour the glyph debuffs take off this hit, before the shared limit. Never written to npc.defense.</summary>
		internal static float DefenseLoss(NPC npc)
		{
			float loss = 0f;
			if (npc.HasBuff<GlyphShattered>())
				loss += SpellBalance.ShatterDefense;
			if (npc.HasBuff<GlyphReactionCorrode>())
				loss += SpellBalance.CorrodeShatterExtraDefense;
			if (npc.HasBuff<GlyphDecayed>())
				loss += GlyphDecayed.Loss(npc.GetGlobalNPC<GlyphM3NPC>().DecayAge);
			return loss;
		}

		public override void DrawEffects(NPC npc, ref Color drawColor)
		{
			if (npc.HasBuff<GlyphRooted>())
				drawColor = Color.Lerp(drawColor, new Color(140, 220, 120, drawColor.A), 0.3f);
			if (npc.HasBuff<GlyphShattered>())
				drawColor = Color.Lerp(drawColor, new Color(200, 170, 130, drawColor.A), 0.25f);
		}
	}
}
