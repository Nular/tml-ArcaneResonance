using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual
{
	/// <summary>镜光 counter on the Eye of Cthulhu. Applied by the server only (SigilSystem); vanilla syncs NPC buffs.</summary>
	public sealed class MirrorGlareDebuff : ModBuff
	{
		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = true;
			Main.buffNoSave[Type] = true;
		}
	}

	/// <summary>
	/// What the counter does (chosen-design 5.3, plan-review 3.4), checked against the 1.4.4.9 Eye of Cthulhu AI (aiStyle 4):
	///   phase 2 is ai[0] == 3; a dash is armed in ai[1] == 1 (normal) or ai[1] == 3 (expert rapid dash), and the next
	///   AI tick sets the dash velocity once and moves to ai[1] == 2 / 4, then the eye coasts on that velocity.
	/// Effect while the debuff is on:
	///   -30% dash speed: when ai[1] goes 1 -> 2 or 3 -> 4, the new velocity is scaled by 0.7 once (never per tick).
	///   +0.4 s between dashes: while a dash is armed, PreAI returns false for 24 ticks (the eye drifts and slows),
	///   so vanilla AI and its ai[] values are untouched; it only runs later.
	/// Also tracks adaptation on the server for every boss in Signatures (Eye of Cthulhu, King Slime): once its counter debuff ends,
	/// the same counter will not apply again this fight. King Slime's own counter lives in MountainSeal.cs.
	/// </summary>
	public sealed class CounterGlobalNPC : GlobalNPC
	{
		public const int ExtraPauseTicks = 24;
		public const float DashScale = 0.7f;

		public override bool InstancePerEntity => true;

		// Every NPC with a registered signature (Signatures.Register runs in OnModLoad, before any NPC is set up).
		public override bool AppliesToEntity(NPC npc, bool lateInstantiation) => Signatures.Has(npc.type);

		private float prevState = -1f;
		private int holdTicks;
		private bool hadCounter;

		/// <summary>Server: counter buff types this NPC has adapted to (chosen-design 4.7).</summary>
		public readonly HashSet<int> Adapted = new();

		public bool AnyAdapted => Adapted.Count > 0;

		private static int Buff => ModContent.BuffType<MirrorGlareDebuff>();

		public override bool PreAI(NPC npc)
		{
			if (npc.type != NPCID.EyeofCthulhu)
				return true;
			if (npc.HasBuff(Buff) && npc.ai[0] == 3f && (npc.ai[1] == 1f || npc.ai[1] == 3f) && holdTicks < ExtraPauseTicks) {
				holdTicks++;
				npc.velocity *= 0.9f;
				prevState = npc.ai[1];
				return false;
			}
			if (npc.ai[1] != 1f && npc.ai[1] != 3f)
				holdTicks = 0;
			prevState = npc.ai[1];
			return true;
		}

		public override void PostAI(NPC npc)
		{
			bool has = npc.HasBuff(Buff);
			bool isEye = npc.type == NPCID.EyeofCthulhu;
			// 1 -> 2: every side runs this vanilla step itself, so every side scales its own dash.
			// 3 -> 4: vanilla computes the rapid dash only on the server / single player and syncs the velocity,
			// so only the authority scales it (a client scaling again would make it x0.49 and desync).
			if (isEye && has && npc.ai[0] == 3f && ((prevState == 1f && npc.ai[1] == 2f)
				|| (prevState == 3f && npc.ai[1] == 4f && Main.netMode != NetmodeID.MultiplayerClient)))
				npc.velocity *= DashScale;

			if (Main.netMode != NetmodeID.MultiplayerClient && Signatures.Get(npc.type) is Signature sig) {
				bool hasCounter = npc.HasBuff(sig.CounterBuff);
				if (hadCounter && !hasCounter)
					Adapted.Add(sig.CounterBuff);
				hadCounter = hasCounter;
			}
		}

		/// <summary>
		/// Gold glints around the rim of the eye, drawn with the eye (not world particles), so they move with it
		/// and leave no trail. Drawn before the body, so the eye itself is never covered.
		/// </summary>
		public override bool PreDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			if (!npc.HasBuff(Buff) || FxTextures.Spark == null)
				return true;
			float time = Main.GlobalTimeWrappedHourly;
			float k = FxSafety.MaxGlowOnEnemy * 0.5f;
			Color gold = FxColor.Glow(AspectRegistry.Get(AspectRegistry.Order).Color, k);
			float radius = npc.width * 0.6f;
			int glints = FxQuality.Particles(GlintCount); // M5 E: the ring follows the effect tier (High = GlintCount)
			for (int s = 0; s < glints; s++) {
				float a = time * 1.5f + MathHelper.TwoPi * s / glints;
				float pulse = 0.6f + 0.4f * MathF.Sin(time * 6f + s * 2.1f);
				Vector2 p = npc.Center + a.ToRotationVector2() * radius - screenPos;
				spriteBatch.Draw(FxTextures.Spark, p, null, gold * pulse, time * 3f + s, FxTextures.Spark.Size() / 2f, 0.7f * pulse, SpriteEffects.None, 0f);
			}
			return true;
		}

		private const int GlintCount = 4;
	}
}
