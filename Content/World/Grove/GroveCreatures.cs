using System;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.World.Grove
{
	/// <summary>
	/// 林地灵兔: a harmless critter of the grove. Vanilla bunny AI (aiStyle Passive, AIType Bunny: it wanders and hops, flees nothing it
	/// cannot see), own 4-frame sheet: 0 sit, 1 ear twitch, 2 jump up, 3 fall. Spawns only inside <see cref="GroveBiome"/> on grove blocks.
	/// Counts as a critter (no enemy count for events), deals no damage, drops nothing. Server rules spawn and AI; vanilla syncs it.
	/// Sprite faces left (vanilla convention): the art session should confirm the hare is drawn facing left.
	/// </summary>
	public sealed class GroveHare : ModNPC
	{
		public override string LocalizationCategory => "M3B.NPCs";

		public override void SetStaticDefaults()
		{
			Main.npcFrameCount[Type] = 4;
			NPCID.Sets.CountsAsCritter[Type] = true;
		}

		public override void SetDefaults()
		{
			NPC.width = 22;
			NPC.height = 18;
			NPC.aiStyle = NPCAIStyleID.Passive;
			AIType = NPCID.Bunny;
			NPC.damage = 0;
			NPC.defense = 0;
			NPC.lifeMax = 5;
			NPC.knockBackResist = 0.5f;
			NPC.value = 0f;
			NPC.HitSound = SoundID.NPCHit1;
			NPC.DeathSound = SoundID.NPCDeath1;
		}

		public override float SpawnChance(NPCSpawnInfo spawnInfo)
		{
			if (spawnInfo.PlayerInTown || spawnInfo.Water || !spawnInfo.Player.InModBiome<GroveBiome>())
				return 0f;
			int t = spawnInfo.SpawnTileType;
			bool onGrove = t == ModContent.TileType<GroveGrassTile>() || t == ModContent.TileType<GroveLeafTile>();
			return onGrove ? 0.5f : 0f;
		}

		public override void FindFrame(int frameHeight)
		{
			if (NPC.velocity.Y != 0f) {
				NPC.frame.Y = (NPC.velocity.Y < 0f ? 2 : 3) * frameHeight;
				return;
			}
			// Sitting: an ear twitch for 8 of every 90 ticks (FindFrame runs in the game tick).
			NPC.frameCounter++;
			NPC.frame.Y = (NPC.frameCounter % 90 < 8 ? 1 : 0) * frameHeight;
		}
	}

	/// <summary>
	/// 林地灵光: a small light that drifts around the nearest grove altar (or where it appeared). It never attacks and cannot be hurt; it is
	/// there to say "this ground is awake". Own AI (no vanilla style): a slow figure of eight about the anchor, steered by velocity, no tile
	/// collision. 4-frame drift sheet (24x28 frames). Spawns only inside <see cref="GroveBiome"/>, a bit more at night.
	/// Nothing in it is random per client except the spawn itself: the figure of eight comes from the NPC's own tick counter and slot.
	/// </summary>
	public sealed class GroveWisp : ModNPC
	{
		public const float FindRange = 40 * 16f;
		private static readonly Color Leaf = new(130, 240, 170);

		public override string LocalizationCategory => "M3B.NPCs";

		public override void SetStaticDefaults()
		{
			Main.npcFrameCount[Type] = 4;
			NPCID.Sets.CountsAsCritter[Type] = true;
		}

		public override void SetDefaults()
		{
			NPC.width = 18;
			NPC.height = 18;
			NPC.aiStyle = -1;
			NPC.damage = 0;
			NPC.defense = 0;
			NPC.lifeMax = 1;
			NPC.knockBackResist = 0f;
			NPC.noGravity = true;
			NPC.noTileCollide = true;
			NPC.friendly = true;
			NPC.dontTakeDamage = true;
			NPC.value = 0f;
		}

		public override float SpawnChance(NPCSpawnInfo spawnInfo)
		{
			if (spawnInfo.PlayerInTown || !spawnInfo.Player.InModBiome<GroveBiome>())
				return 0f;
			return Main.dayTime ? 0.12f : 0.3f;
		}

		public override void AI()
		{
			// ai[1], ai[2]: the anchor (a fixed point when no altar is near). Looked up again once a second.
			if (NPC.ai[1] == 0f && NPC.ai[2] == 0f) {
				NPC.ai[1] = NPC.Center.X;
				NPC.ai[2] = NPC.Center.Y;
			}
			NPC.ai[0]++;
			if (NPC.ai[0] % 60f == 1f) {
				GroveAltarTE near = null;
				float best = FindRange;
				foreach (GroveAltarTE a in GroveAltarTE.All) {
					float d = a.Center.Distance(NPC.Center);
					if (d < best) {
						best = d;
						near = a;
					}
				}
				if (near != null) {
					NPC.ai[1] = near.Center.X;
					NPC.ai[2] = near.Center.Y;
				}
			}
			float t = NPC.ai[0] * 0.025f + NPC.whoAmI * 1.7f;
			Vector2 want = new Vector2(NPC.ai[1], NPC.ai[2]) + new Vector2(MathF.Cos(t) * 56f, MathF.Sin(t * 2f) * 22f - 36f);
			Vector2 step = (want - NPC.Center) * 0.04f;
			if (step.LengthSquared() > 2.5f * 2.5f)
				step = Vector2.Normalize(step) * 2.5f;
			NPC.velocity = Vector2.Lerp(NPC.velocity, step, 0.1f);
			NPC.rotation = NPC.velocity.X * 0.05f;
			Lighting.AddLight(NPC.Center, Leaf.ToVector3() * 0.35f);
		}

		public override void FindFrame(int frameHeight)
		{
			NPC.frameCounter++;
			NPC.frame.Y = (int)(NPC.frameCounter / 8 % 4) * frameHeight;
		}

		public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			// A soft halo under the body; the sprite itself stays fully visible. Capped like every enemy-side glow.
			if (FxTextures.Glow != null)
				spriteBatch.Draw(FxTextures.Glow, NPC.Center - screenPos, null, FxColor.Glow(Leaf, FxSafety.MaxGlowOnEnemy * 0.6f), 0f,
					FxTextures.Glow.Size() / 2f, 0.7f, SpriteEffects.None, 0f);
			return true;
		}
	}
}
