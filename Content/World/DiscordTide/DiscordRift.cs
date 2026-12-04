using System;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.World.DiscordTide
{
	/// <summary>走调碎片: dropped by the discord tide (a small share of every monster, 1 or 2 from a rift, 14-20 from the Off-Key One). A material for the tuning-toll ward (T5-b).</summary>
	public sealed class OffKeyShard : ModItem
	{
		public override string LocalizationCategory => "M3C.Items";

		public override void SetStaticDefaults() => Item.ResearchUnlockCount = 25;

		public override void SetDefaults()
		{
			Item.width = 20;
			Item.height = 20;
			Item.maxStack = Item.CommonMaxStack;
			Item.rare = ItemRarityID.Pink;
			Item.value = Item.sellPrice(silver: 40);
		}
	}

	/// <summary>
	/// 裂隙: a standing rift in the ground that the tide opens (<see cref="DiscordTideSystem"/>). It cannot move or hurt by touch; it spawns tide monsters while a player is
	/// within 120 tiles. It can be destroyed (800 life, 20 defence): that closes it and is worth <see cref="DiscordTideSystem.RiftPoints"/> points.
	/// Spawn timer: ai[0] counts down on the server / single player, a monster every 150-240 ticks. The children are made with <see cref="NPC.GetSource_FromAI"/>,
	/// so a summon block that names this NPC as the parent (the tuning-toll ward, CounterKit.SummonBlock) removes its share of them.
	/// Sheet 40x264: 4 frames of 64 px with 2 px between.
	/// </summary>
	public sealed class DiscordRift : ModNPC
	{
		private const float ActiveRange = 120 * 16f;
		private static readonly Color Violet = new(170, 90, 230);
		private static readonly Color Acid = new(200, 235, 70);

		public override string LocalizationCategory => "M3C.NPCs";

		public override void SetStaticDefaults()
		{
			Main.npcFrameCount[Type] = 4;
			NPCID.Sets.ImmuneToRegularBuffs[Type] = true;
		}

		public override void SetDefaults()
		{
			NPC.width = 34;
			NPC.height = 62;
			NPC.lifeMax = 800;
			NPC.damage = 0;
			NPC.defense = 20;
			NPC.knockBackResist = 0f;
			NPC.noGravity = true;
			NPC.noTileCollide = true;
			NPC.aiStyle = -1;
			NPC.lavaImmune = true;
			NPC.value = 0f;
			NPC.HitSound = SoundID.NPCHit5;
			NPC.DeathSound = SoundID.NPCDeath6;
			NPC.dontTakeDamageFromHostiles = true;
		}

		public override bool CheckActive() => false;

		public override void ModifyNPCLoot(NPCLoot npcLoot) =>
			npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<OffKeyShard>(), 1, 1, 2));

		public override void OnKill()
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			DiscordTideSystem.OnRiftClosed(NPC.Center);
		}

		public override void AI()
		{
			Lighting.AddLight(NPC.Center, Violet.ToVector3() * 0.6f + Acid.ToVector3() * 0.15f);
			if (!Main.dedServ && Main.GameUpdateCount % 3 == 0 && FxQuality.Particles(10) > 0) {
				// Sparks rise out of the slit, sampled by the tick (a particle is only made on the client that can see it).
				FxParticles.Spawn(new FxParticle {
					Position = NPC.Center + new Vector2(Main.rand.NextFloat(-5f, 5f), Main.rand.NextFloat(-26f, 26f)),
					Velocity = new Vector2(Main.rand.NextFloat(-0.3f, 0.3f), -Main.rand.NextFloat(0.5f, 1.4f)),
					Drag = 0.98f,
					Scale = Main.rand.NextFloat(0.16f, 0.28f),
					ScaleEnd = 0f,
					Color = Main.rand.NextBool(3) ? Acid : Violet,
					Glow = true,
					MaxLife = 40 + Main.rand.Next(20),
					Sprite = Main.rand.NextBool(3) ? FxSprite.Spark : FxSprite.Glow,
					Intensity = 0.6f,
				});
			}
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			if (DiscordTideSystem.Phase != TidePhase.Rifts) {
				// No tide is running (a rift left over, or one summoned by hand): it closes quietly.
				NPC.active = false;
				NPC.netSkip = -1;
				NPC.life = 0;
				if (Main.netMode == NetmodeID.Server)
					NetMessage.SendData(MessageID.SyncNPC, number: NPC.whoAmI);
				return;
			}
			if (NPC.ai[0] > 0f) {
				NPC.ai[0]--; // TuneTollRite (the 调律长鸣 ward) reads this: it sees ai[0] fall by exactly 1 a tick and puts 0.4 of those ticks back. Change the timing here, change it there.
				return;
			}
			NPC.ai[0] = 150 + Main.rand.Next(90);
			Player near = null;
			foreach (Player p in Main.ActivePlayers)
				if (!p.dead && p.Distance(NPC.Center) < ActiveRange && (near == null || p.Distance(NPC.Center) < near.Distance(NPC.Center)))
					near = p;
			if (near == null || !DiscordTideSystem.CanSpawnMonster())
				return;
			NPC.NewNPC(NPC.GetSource_FromAI(), (int)NPC.Center.X, (int)NPC.Center.Y + 24, DiscordTideSystem.PickMonster());
		}

		public override void FindFrame(int frameHeight)
		{
			NPC.frameCounter++;
			NPC.frame.Y = (int)(NPC.frameCounter / 8 % 4) * frameHeight;
		}

		public override void HitEffect(NPC.HitInfo hit)
		{
			if (!Main.dedServ)
				FxParticles.Burst(NPC.Center, NPC.life > 0 ? 4 : 30, NPC.life > 0 ? 2f : 4f, Violet, 0.25f, 26, glow: true);
		}

		public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			// A breathing halo behind the slit. Its phase comes from the tick counter, not the draw frame; capped like every enemy-side glow.
			if (FxTextures.Glow != null) {
				float pulse = 0.75f + 0.25f * MathF.Sin(Main.GameUpdateCount * 0.07f + NPC.whoAmI);
				spriteBatch.Draw(FxTextures.Glow, NPC.Center - screenPos, null, FxColor.Glow(Violet, FxSafety.MaxGlowOnEnemy * 0.7f * pulse), 0f,
					FxTextures.Glow.Size() / 2f, new Vector2(0.9f, 1.8f), SpriteEffects.None, 0f);
			}
			return true;
		}
	}
}
