using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.TrueSight
{
	/// <summary>真视 counter on the Brain of Cthulhu. Applied by the server (SigilSystem.TryApplyCounter); vanilla syncs NPC buffs.</summary>
	public sealed class TrueSightDebuff : ModBuff
	{
		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = true;
			Main.buffNoSave[Type] = true;
		}
	}

	/// <summary>
	/// The one part of the 真视 counter CounterKit does not cover: the phase-2 phantoms. Checked against 1.4.4.9:
	///   phantoms are not NPCs. Main.DrawNPC (type 266) draws 4 extra copies mirrored around the LOCAL player whenever
	///   life &lt; lifeMax and the world is expert / for-the-worthy; their alpha is ((1 - life / lifeMax) x2 in expert)^2, clamped.
	///   Phase 1 the brain has dontTakeDamage (creepers alive), so life == lifeMax and the copies only show in phase 2.
	/// While the debuff is on (this client only, draw only): PreDraw lifts npc.life to lifeMax for the length of the vanilla
	/// draw, so vanilla draws the real body alone; the phantoms are drawn here at <see cref="PhantomKeep"/> of their alpha.
	/// PostDraw puts life back before anything else reads it (health bars are drawn later, in the interface pass).
	/// shortcut: borrowing npc.life for one draw call is the only hook without IL editing Main.DrawNPC; if another mod draws
	/// the brain's life inside its own PreDraw / PostDraw it sees full life during this one call. Upgrade to an IL edit if that matters.
	/// ai[], localAI[] and the brain's real life are never changed.
	/// </summary>
	public sealed class BrainPhantomGlobalNPC : GlobalNPC
	{
		public const float PhantomKeep = 0.35f;

		public override bool InstancePerEntity => true;

		public override bool AppliesToEntity(NPC npc, bool lateInstantiation) => npc.type == NPCID.BrainofCthulhu;

		private int borrowedLife = -1;

		private static int Buff => ModContent.BuffType<TrueSightDebuff>();

		public override bool PreDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			borrowedLife = -1;
			if (npc.IsABestiaryIconDummy || !npc.HasBuff(Buff) || npc.life >= npc.lifeMax || !(Main.expertMode || Main.getGoodWorld))
				return true;
			DrawPhantoms(npc, spriteBatch, screenPos, drawColor);
			borrowedLife = npc.life;
			npc.life = npc.lifeMax; // vanilla now skips its own phantom copies for this draw call
			return true;
		}

		public override void PostDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			if (borrowedLife >= 0) {
				npc.life = borrowedLife;
				borrowedLife = -1;
			}
		}

		/// <summary>The same four copies as vanilla (same places, same frame), at PhantomKeep of vanilla's alpha.</summary>
		private static void DrawPhantoms(NPC npc, SpriteBatch sb, Vector2 screenPos, Color drawColor)
		{
			Texture2D tex = TextureAssets.Npc[npc.type].Value;
			float fade = 1f - npc.life / (float)npc.lifeMax;
			if (Main.expertMode)
				fade *= 2f;
			fade *= fade;
			if (Main.getGoodWorld)
				fade = 1f;
			fade = MathHelper.Clamp(fade, 0f, 1f) * PhantomKeep;
			Color c = npc.GetAlpha(drawColor) * fade;
			Rectangle frame = npc.frame;
			Vector2 origin = frame.Size() / 2f;
			// Vanilla draws the body centre at (Center.X, Bottom.Y - frameHeight * scale / 2 + 4 + gfxOffY).
			Vector2 bodyOffset = new(0f, npc.height / 2f - frame.Height * npc.scale / 2f + 4f + npc.gfxOffY);
			SpriteEffects fx = npc.spriteDirection == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
			Vector2 me = Main.player[Main.myPlayer].Center;
			float dx = Math.Abs(npc.Center.X - me.X), dy = Math.Abs(npc.Center.Y - me.Y);
			for (int i = 0; i < 4; i++) {
				Vector2 at = new(i == 0 || i == 2 ? me.X + dx : me.X - dx, i == 0 || i == 1 ? me.Y + dy : me.Y - dy);
				sb.Draw(tex, at + bodyOffset - screenPos, frame, c, npc.rotation, origin, npc.scale, fx, 0f);
			}
		}
	}
}
