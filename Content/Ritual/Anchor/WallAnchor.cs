using System;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Anchor
{
	/// <summary>镇渊钉 counter on the Wall of Flesh. Applied by the server (SigilSystem.TryApplyCounter); vanilla syncs NPC buffs.</summary>
	public sealed class AbyssNailDebuff : ModBuff
	{
		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = true;
			Main.buffNoSave[Type] = true;
		}
	}

	/// <summary>
	/// What the counter does, checked against the 1.4.4.9 Wall of Flesh AI (aiStyle 27, decompiled NPC.AI):
	///   every tick the mouth sets velocity.X = ±speed, where speed = 1.5 plus steps when life drops below 75 / 50 / 25 / 10 %
	///   (expert: more steps, then x1.35 + 0.35). It runs on every side, from the synced life value. The eyes (aiStyle 28) follow
	///   the mouth, so only the mouth (NPCID.WallofFlesh) is touched.
	/// Effect while the debuff is on: the speed the mouth had on the first tick of the debuff is the most it can go;
	/// in PostAI |velocity.X| is clamped to it (never raised). ai[] and localAI[] are only read by vanilla, never written here.
	/// Visual: iron chains drawn on the wall with the NPC (no world particles, no trail; M1-2).
	/// </summary>
	public sealed class WallAnchorGlobalNPC : GlobalNPC
	{
		public override bool InstancePerEntity => true;

		public override bool AppliesToEntity(NPC npc, bool lateInstantiation) => npc.type == NPCID.WallofFlesh;

		/// <summary>Speed locked at the start of the counter, or -1.</summary>
		private float lockedSpeed = -1f;

		private static int Buff => ModContent.BuffType<AbyssNailDebuff>();

		public override void PostAI(NPC npc)
		{
			if (!npc.HasBuff(Buff)) {
				lockedSpeed = -1f;
				return;
			}
			float speed = Math.Abs(npc.velocity.X);
			if (lockedSpeed < 0f)
				lockedSpeed = speed;
			else if (speed > lockedSpeed)
				npc.velocity.X = Math.Sign(npc.velocity.X) * lockedSpeed;
		}

		public override bool PreDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			if (!npc.HasBuff(Buff) || FxTextures.Spark == null)
				return true;
			float time = Main.GlobalTimeWrappedHourly;
			// The wall spans the whole draw area; chains run from its top to its bottom a little behind the mouth's edge.
			float top = Main.wofDrawAreaTop > 0 ? Main.wofDrawAreaTop : npc.Top.Y - 300f;
			float bottom = Main.wofDrawAreaBottom > 0 ? Main.wofDrawAreaBottom : npc.Bottom.Y + 300f;
			float k = FxSafety.MaxGlowOnEnemy * 0.5f;
			Color iron = FxColor.Glow(Color.Lerp(AspectRegistry.Get(AspectRegistry.Order).Color, new Color(255, 120, 60), 0.4f), k);
			float x0 = npc.Center.X - npc.direction * npc.width * 0.35f;
			// M5 E: only the part of the wall on screen is drawn (the wall can be thousands of pixels tall), and the link spacing follows the effect tier (22 px on High).
			float viewTop = Math.Max(top, screenPos.Y - 24f), viewBottom = Math.Min(bottom, screenPos.Y + Main.screenHeight + 24f);
			float linkStep = 22f * 100f / FxQuality.Particles(100); // Particles never returns less than 1
			for (int c = -1; c <= 1; c++) {
				float x = x0 + c * 26f;
				float sway = 4f * MathF.Sin(time * 2f + c);
				for (float y = top + MathF.Ceiling((viewTop - top) / linkStep) * linkStep; y < viewBottom; y += linkStep) {
					float pulse = 0.55f + 0.45f * MathF.Sin(time * 5f - y * 0.02f + c);
					Vector2 p = new(x + sway * MathF.Sin(y * 0.01f), y);
					spriteBatch.Draw(FxTextures.Spark, p - screenPos, null, iron * pulse, MathHelper.PiOver4, FxTextures.Spark.Size() / 2f, 0.45f, SpriteEffects.None, 0f);
				}
			}
			// The nail head: a large order rune on the mouth's back edge.
			if (FxTextures.Runes != null)
				spriteBatch.Draw(FxTextures.Runes, new Vector2(x0, npc.Center.Y) - screenPos, FxTextures.RuneFrame(6), iron, 0f,
					new Vector2(FxTextures.RuneSize / 2f), 2.4f + 0.2f * MathF.Sin(time * 3f), SpriteEffects.None, 0f);
			return true;
		}
	}
}
