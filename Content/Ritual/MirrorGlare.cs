using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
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
	/// Also tracks adaptation on the server: once the debuff ends, the same counter will not apply again this fight.
	/// </summary>
	public sealed class CounterGlobalNPC : GlobalNPC
	{
		public const int ExtraPauseTicks = 24;
		public const float DashScale = 0.7f;

		public override bool InstancePerEntity => true;

		public override bool AppliesToEntity(NPC npc, bool lateInstantiation) => npc.type == NPCID.EyeofCthulhu;

		private float prevState = -1f;
		private int holdTicks;
		private bool hadCounter;

		/// <summary>Server: counter buff types this NPC has adapted to (chosen-design 4.7).</summary>
		public readonly HashSet<int> Adapted = new();

		public bool AnyAdapted => Adapted.Count > 0;

		private static int Buff => ModContent.BuffType<MirrorGlareDebuff>();

		public override bool PreAI(NPC npc)
		{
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
			if (has && npc.ai[0] == 3f && ((prevState == 1f && npc.ai[1] == 2f) || (prevState == 3f && npc.ai[1] == 4f)))
				npc.velocity *= DashScale;

			if (Main.netMode != NetmodeID.MultiplayerClient) {
				if (hadCounter && !has)
					Adapted.Add(Buff);
				hadCounter = has;
			}

			if (has && !Main.dedServ && Main.rand.NextBool(3)) {
				// A few gold glints on the eye; glow, few particles, drawn over NPCs but under projectiles.
				FxParticles.Spawn(new FxParticle {
					Position = npc.Center + Main.rand.NextVector2Circular(npc.width * 0.5f, npc.height * 0.5f),
					Velocity = new Vector2(0f, -0.6f),
					Drag = 0.97f,
					Scale = 0.3f,
					ScaleEnd = 0f,
					Spin = 0.1f,
					Color = AspectRegistry.Get(AspectRegistry.Order).Color,
					Glow = true,
					MaxLife = 30,
					Sprite = FxSprite.Spark,
					Layer = FxLayer.BehindProjectiles,
				});
			}
		}
	}
}
