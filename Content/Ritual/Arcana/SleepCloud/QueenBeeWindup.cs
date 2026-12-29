using System;
using System.IO;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Content.Research;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Content.Ritual.Arcana.SleepCloud
{
	/// <summary>Queen Bee (AI 43) commits to a dash by advancing ai[1] from even to odd and setting velocity.
	/// Hold that exact direction, giving the player the length of the pollen burst to step out of the way.</summary>
	public sealed class QueenBeeWindup : GlobalNPC
	{
		private bool liningUp;
		private int left;

		public override bool InstancePerEntity => true;
		public override bool AppliesToEntity(NPC npc, bool lateInstantiation) => npc.type == NPCID.QueenBee;

		public override bool PreAI(NPC npc)
		{
			if (left > 0)
				left--;
			liningUp = npc.ai[0] == 0f && npc.ai[1] % 2f == 0f;
			return left == 0;
		}

		public override void PostAI(NPC npc)
		{
			if (liningUp && npc.ai[0] == 0f && npc.ai[1] % 2f == 1f) {
				TrueNameNet.ReportMove(npc, TrueNameSummon.QueenDash);
				if (npc.HasBuff<SleepCloudDebuff>())
					left = SleepCloudRite.DashWindupTicks;
			}
			// PostAI still runs while vanilla AI is held. UpdateNPC adds velocity after it.
			// Cancelling the step, rather than reducing speed, leaves the eventual charge intact.
			if (left > 0)
				npc.position -= npc.velocity;
		}

		// Vanilla already syncs as the queen commits to each dash.
		public override void SendExtraAI(NPC npc, BitWriter bits, BinaryWriter writer) => writer.Write((byte)left);

		public override void ReceiveExtraAI(NPC npc, BitReader bits, BinaryReader reader) => left = reader.ReadByte();

		public override bool PreDraw(NPC npc, SpriteBatch batch, Vector2 screenPos, Color drawColor)
		{
			if (left == 0 || FxTextures.Spark == null || npc.IsABestiaryIconDummy)
				return true;
			Vector2 forward = npc.velocity.SafeNormalize(Vector2.UnitX * npc.direction);
			Vector2 side = new(-forward.Y, forward.X);
			float phase = 1f - (float)left / SleepCloudRite.DashWindupTicks;
			float glow = FxSafety.MaxGlowOnEnemy * (0.55f + 0.4f * MathF.Sin(phase * MathF.PI));
			var pollen = FxColor.Glow(new Color(255, 223, 121), glow);
			Vector2 front = npc.Center - screenPos + forward * (npc.width * 0.5f + 8f + 24f * phase);
			int n = FxQuality.Particles(6);
			for (int i = -n; i <= n; i++) {
				float spread = i / (float)n;
				Vector2 pos = front + side * (spread * (12f + phase * 54f)) - forward * (MathF.Abs(spread) * 24f);
				batch.Draw(FxTextures.Spark, pos, null, pollen, forward.ToRotation() + MathHelper.PiOver2 + spread * 0.8f,
					FxTextures.Spark.Size() * 0.5f, i == 0 ? 1f : 0.55f, SpriteEffects.None, 0f);
			}
			return true;
		}
	}
}
