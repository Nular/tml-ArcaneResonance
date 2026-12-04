using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>Freeze glyph debuff: the enemy moves 35% slower (bosses 10%). Applied on the hitting client, synced by vanilla.</summary>
	public sealed class GlyphChill : ModBuff
	{
		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = true;
			Main.buffNoSave[Type] = true;
		}
	}

	public sealed class GlyphChillNPC : GlobalNPC
	{
		public const float Slow = 0.35f;
		public const float BossSlow = 0.10f;

		public override void PostAI(NPC npc)
		{
			if (!npc.HasBuff<GlyphChill>())
				return;
			// Position is advanced by velocity after AI; taking back a share of this tick's step slows the NPC
			// without touching its velocity, so accelerating AIs do not compound the slow.
			// M5 D (M4 review S5 rule): only the side that owns NPC movement (server / single player) takes the step back; a client that does it too fights the position the server syncs and the enemy jitters.
			float slow = npc.boss ? BossSlow : Slow;
			if (Main.netMode != NetmodeID.MultiplayerClient)
				npc.position -= npc.velocity * slow;

			if (!Main.dedServ && Main.rand.NextBool(4)) {
				Color ice = AspectRegistry.Get(AspectRegistry.Water).Color;
				FxParticles.Spawn(new FxParticle {
					Position = Main.rand.NextVector2FromRectangle(npc.Hitbox),
					Velocity = new Vector2(0f, Main.rand.NextFloat(0.3f, 0.9f)),
					Drag = 0.97f,
					Scale = 0.25f,
					ScaleEnd = 0f,
					Spin = 0.05f,
					Color = Color.Lerp(ice, Color.White, 0.6f),
					Glow = false,
					MaxLife = 30,
					Motion = FxMotion.Drift,
					Sprite = FxSprite.Spark,
					Layer = FxLayer.BehindNPCs,
				});
			}
		}

		public override void DrawEffects(NPC npc, ref Color drawColor)
		{
			if (npc.HasBuff<GlyphChill>())
				drawColor = Color.Lerp(drawColor, new Color(150, 200, 255, drawColor.A), 0.35f);
		}
	}
}
