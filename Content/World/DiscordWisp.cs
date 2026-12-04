using System;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.World
{
	/// <summary>
	/// 不谐小怪: a weak floating wisp (chosen-design 3.3 "不谐高了冒小怪").
	/// Appears naturally where the cell's dissonance is 300+ (and dissonance is on), and from rite imbalance events.
	/// Killing one calms its cell: -25 dissonance (server).
	/// </summary>
	public sealed class DiscordWisp : ModNPC
	{
		public const int CalmOnKill = 25;
		private static readonly Color Purple = new(170, 90, 230);

		public override void SetStaticDefaults()
		{
			Main.npcFrameCount[Type] = 1;
			NPCID.Sets.TrailCacheLength[Type] = 6;
			NPCID.Sets.TrailingMode[Type] = 0;
		}

		public override void SetDefaults()
		{
			NPC.width = 20;
			NPC.height = 20;
			NPC.lifeMax = 30;
			NPC.damage = 12;
			NPC.defense = 2;
			NPC.knockBackResist = 0.6f;
			NPC.noGravity = true;
			NPC.noTileCollide = true;
			NPC.HitSound = SoundID.NPCHit36;
			NPC.DeathSound = SoundID.NPCDeath39;
			NPC.value = 20f;
			NPC.aiStyle = -1;
		}

		public override float SpawnChance(NPCSpawnInfo spawnInfo)
		{
			if (!AuraSystem.DissonanceEnabled || spawnInfo.Player == null)
				return 0f;
			Point c = AuraGrid.CellOfWorld(spawnInfo.Player.Center);
			int d = AuraSystem.GetDissonance(c.X, c.Y);
			return d < AuraSystem.HighDissonance ? 0f : 0.05f + 0.25f * (d - AuraSystem.HighDissonance) / 700f;
		}

		public override void AI()
		{
			// Drift toward the nearest player with a slow wobble; never fast, it is a nuisance, not a threat.
			NPC.TargetClosest(false);
			Player target = Main.player[NPC.target];
			Vector2 want = target.active && !target.dead ? target.Center - NPC.Center : new Vector2(0f, -1f);
			if (want.LengthSquared() > 1f)
				want.Normalize();
			NPC.ai[0]++;
			Vector2 wobble = new(MathF.Sin(NPC.ai[0] * 0.07f + NPC.whoAmI), MathF.Cos(NPC.ai[0] * 0.05f) * 0.6f);
			NPC.velocity = Vector2.Lerp(NPC.velocity, want * 2.4f + wobble, 0.05f);
			NPC.rotation = NPC.velocity.X * 0.08f;
			if (!target.active || target.dead)
				NPC.EncourageDespawn(10);
			Lighting.AddLight(NPC.Center, Purple.ToVector3() * 0.35f);
		}

		public override void OnKill()
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			Point c = AuraGrid.CellOfWorld(NPC.Center);
			AuraSystem.AddDissonance(c.X, c.Y, -CalmOnKill);
		}

		public override void HitEffect(NPC.HitInfo hit)
		{
			if (!Main.dedServ && NPC.life <= 0)
				FxParticles.Burst(NPC.Center, 30, 4f, Purple, 0.3f, 30, glow: true);
		}

		public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			// Small soft halo under the body (glow, capped) + a short trail. The body sprite stays fully visible.
			if (FxTextures.Glow != null) {
				float k = FxSafety.MaxGlowOnEnemy * 0.6f;
				int trail = Math.Min(NPC.oldPos.Length, FxQuality.TrailLength(NPC.oldPos.Length)); // M5 E: trail length follows the effect tier
				for (int i = trail - 1; i >= 0; i--) {
					if (NPC.oldPos[i] == Vector2.Zero)
						continue;
					float a = 1f - i / (float)trail;
					spriteBatch.Draw(FxTextures.Glow, NPC.oldPos[i] + NPC.Size / 2f - screenPos, null, FxColor.Glow(Purple, k * 0.4f * a), 0f,
						FxTextures.Glow.Size() / 2f, 0.5f * a, SpriteEffects.None, 0f);
				}
				spriteBatch.Draw(FxTextures.Glow, NPC.Center - screenPos, null, FxColor.Glow(Purple, k), 0f, FxTextures.Glow.Size() / 2f, 0.8f, SpriteEffects.None, 0f);
			}
			return true;
		}
	}
}
