using System;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Content.BossRewards;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent.Bestiary;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.World.DiscordTide
{
	/// <summary>走调者: the small boss of the discord tide. A hooded robe that hovers over the player, throws fans of <see cref="OffKeyNote"/> and blinks.</summary>
	/// <remarks>
	/// Frame sheet 56x288: 4 frames of 70 px with 2 px between; head icon Content/World/DiscordTide/OffKeyOne_Head_Boss.png (autoloaded).
	/// AI (the server / single player decides, everything it does is synced by netUpdate; ai[0] is a tick counter every side runs, ai[1] = 1 once enraged):
	///   hover   toward a point 230 px above the player, swaying 260 px to either side;
	///   fan     every 110 ticks (80 enraged) a fan of 3 notes (5 enraged) at the player;
	///   blink   every 420 ticks it vanishes and appears 150-250 px from the player (a dust ring at both ends, 0.5 s of warning flicker before);
	///   enrage  below half life, once: two <see cref="DiscordShard"/>s step out of the robe.
	/// Life 4200 (normal), defence 18, contact damage 60. It ends the tide when it dies (<see cref="DiscordTideSystem.OnBossKilled"/>); a boss summoned by
	/// the debugger outside a tide just dies.
	/// </remarks>
	[AutoloadBossHead]
	public sealed class OffKeyOne : ModNPC
	{
		private const int BlinkTicks = 420;
		private static readonly Color Violet = new(170, 90, 230);
		private static readonly Color Acid = new(200, 235, 70);

		public override string LocalizationCategory => "M3C.NPCs";

		public override void SetStaticDefaults()
		{
			Main.npcFrameCount[Type] = 4;
			NPCID.Sets.MPAllowedEnemies[Type] = true;
			NPCID.Sets.TrailCacheLength[Type] = 6;
			NPCID.Sets.TrailingMode[Type] = 0;
		}

		public override void SetDefaults()
		{
			NPC.width = 44;
			NPC.height = 62;
			NPC.lifeMax = 4200;
			NPC.damage = 60;
			NPC.defense = 18;
			NPC.knockBackResist = 0f;
			NPC.noGravity = true;
			NPC.noTileCollide = true;
			NPC.boss = true;
			NPC.aiStyle = -1;
			NPC.npcSlots = 6f;
			NPC.value = Item.buyPrice(gold: 2);
			NPC.HitSound = SoundID.NPCHit54;
			NPC.DeathSound = SoundID.NPCDeath6;
			NPC.buffImmune[BuffID.Confused] = true;
			Music = MusicID.Boss3;
		}

		public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment) =>
			NPC.lifeMax = (int)(NPC.lifeMax * balance * bossAdjustment);

		/// <summary>The boss never despawns by distance; <see cref="DiscordTideSystem"/> ends the tide when it is gone.</summary>
		public override bool CheckActive() => false;

		public override void SetBestiary(BestiaryDatabase database, BestiaryEntry entry) =>
			entry.Info.Add(new FlavorTextBestiaryInfoElement("Mods.ArcaneResonance.BossRewards.OffKeyBestiary"));

		public override void ModifyNPCLoot(NPCLoot npcLoot) =>
			BossDrops.Register<OffKeyBag, OffKeyRelic>(npcLoot, BossDrops.Shards());

		public override void BossLoot(ref int potionType) => potionType = ItemID.GreaterHealingPotion;

		public override void OnKill()
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			NPC.SetEventFlagCleared(ref BossVictories.DownedOffKeyOne, -1);
			DiscordTideSystem.OnBossKilled();
		}

		public override void AI()
		{
			Player t = DiscordTideSystem.TargetFor(NPC);
			if (t == null) {
				NPC.velocity.Y -= 0.12f;
				NPC.EncourageDespawn(120);
				return;
			}
			bool enraged = NPC.life < NPC.lifeMax / 2;
			NPC.ai[0]++;
			float tick = NPC.ai[0];

			// Hover over the player, swaying side to side; smoothed so the robe never snaps.
			Vector2 want = t.Center + new Vector2(MathF.Sin(tick * 0.02f) * 260f, -230f);
			Vector2 d = want - NPC.Center;
			float speed = Math.Min(enraged ? 7f : 5.5f, d.Length() * 0.08f);
			Vector2 dir = d.LengthSquared() > 1f ? Vector2.Normalize(d) : Vector2.Zero;
			NPC.velocity = Vector2.Lerp(NPC.velocity, dir * speed, 0.06f);
			NPC.spriteDirection = NPC.direction = t.Center.X >= NPC.Center.X ? 1 : -1;
			NPC.rotation = NPC.velocity.X * 0.02f;
			Lighting.AddLight(NPC.Center, Violet.ToVector3() * 0.5f);

			// Blink warning flicker for the last 30 ticks before it blinks.
			if (!Main.dedServ && tick % BlinkTicks > BlinkTicks - 30)
				FxParticles.Burst(NPC.Center, 1, 1.5f, Acid, 0.2f, 14, glow: true);

			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;

			int fanEvery = enraged ? 80 : 110;
			if (tick % fanEvery == 0f)
				Fan(t, enraged ? 5 : 3);
			if (tick % BlinkTicks == 0f)
				Blink(t);
			if (enraged && NPC.ai[1] == 0f) {
				NPC.ai[1] = 1f;
				for (int i = -1; i <= 1; i += 2)
					NPC.NewNPC(NPC.GetSource_FromAI(), (int)NPC.Center.X + i * 70, (int)NPC.Center.Y + 40, ModContent.NPCType<DiscordShard>());
				NPC.netUpdate = true;
			}
		}

		private void Fan(Player t, int count)
		{
			Vector2 to = t.Center - NPC.Center;
			float baseAngle = to.ToRotation();
			int damage = NPC.GetAttackDamage_ForProjectiles(32f, 26f);
			for (int i = 0; i < count; i++) {
				float a = baseAngle + (i - (count - 1) / 2f) * 0.32f;
				Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, a.ToRotationVector2() * 6.5f, ModContent.ProjectileType<OffKeyNote>(), damage, 0f, Main.myPlayer);
			}
		}

		private void Blink(Player t)
		{
			Vector2 from = NPC.Center;
			float a = Main.rand.NextFloat(MathHelper.TwoPi);
			Vector2 to = t.Center + new Vector2(MathF.Cos(a) * Main.rand.NextFloat(150f, 250f), -MathF.Abs(MathF.Sin(a)) * 200f - 60f);
			NPC.Center = to;
			NPC.velocity = Vector2.Zero;
			NPC.netUpdate = true;
			DiscordTideFx.RiftBurst(from, closing: true);
			DiscordTideFx.RiftBurst(to, closing: false);
		}

		public override void FindFrame(int frameHeight)
		{
			NPC.frameCounter++;
			NPC.frame.Y = (int)(NPC.frameCounter / 9 % 4) * frameHeight;
		}

		public override void HitEffect(NPC.HitInfo hit)
		{
			if (Main.dedServ)
				return;
			if (NPC.life > 0)
				FxParticles.Burst(NPC.Center, 6, 3f, Violet, 0.25f, 22, glow: true);
			else {
				FxParticles.Burst(NPC.Center, 60, 6f, Violet, 0.35f, 45, glow: true);
				FxParticles.Burst(NPC.Center, 24, 4f, Acid, 0.25f, 40, glow: true);
			}
		}

		public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			// Soft halo and a short trail under the robe; capped like every enemy-side glow. The sprite stays fully visible.
			if (FxTextures.Glow != null) {
				float k = FxSafety.MaxGlowOnEnemy * 0.5f;
				int trail = Math.Min(NPC.oldPos.Length, FxQuality.TrailLength(NPC.oldPos.Length)); // M5 E: trail length follows the effect tier
				for (int i = trail - 1; i >= 0; i--) {
					if (NPC.oldPos[i] == Vector2.Zero)
						continue;
					float f = 1f - i / (float)trail;
					spriteBatch.Draw(FxTextures.Glow, NPC.oldPos[i] + NPC.Size / 2f - screenPos, null, FxColor.Glow(Violet, k * 0.4f * f), 0f,
						FxTextures.Glow.Size() / 2f, 0.9f * f, SpriteEffects.None, 0f);
				}
				spriteBatch.Draw(FxTextures.Glow, NPC.Center - screenPos, null, FxColor.Glow(Violet, k), 0f, FxTextures.Glow.Size() / 2f, 1.3f, SpriteEffects.None, 0f);
			}
			return true;
		}
	}

	/// <summary>
	/// 走调音符: the hostile bolt of the Off-Key One and the noise crystal. Straight flight, 5 s life, ends on a tile. It is drawn from the shard sprite plus a
	/// glow (no sheet of its own); the texture path points at <see cref="OffKeyShard"/>'s image.
	/// </summary>
	public sealed class OffKeyNote : ModProjectile
	{
		private static readonly Color Acid = new(200, 235, 70);

		public override string LocalizationCategory => "M3C.Projectiles";

		public override string Texture => "ArcaneResonance/Content/World/DiscordTide/OffKeyShard";

		public override void SetDefaults()
		{
			Projectile.width = 14;
			Projectile.height = 14;
			Projectile.hostile = true;
			Projectile.friendly = false;
			Projectile.penetrate = 1;
			Projectile.timeLeft = 300;
			Projectile.tileCollide = true;
			Projectile.ignoreWater = true;
			Projectile.aiStyle = -1;
		}

		public override void AI()
		{
			Projectile.rotation += 0.25f;
			Lighting.AddLight(Projectile.Center, Acid.ToVector3() * 0.35f);
			if (!Main.dedServ && Main.rand.NextBool(3))
				FxParticles.Burst(Projectile.Center, 1, 0.6f, Acid, 0.16f, 14, glow: true);
		}

		public override void OnKill(int timeLeft)
		{
			if (!Main.dedServ)
				FxParticles.Burst(Projectile.Center, 8, 2.5f, Acid, 0.2f, 18, glow: true);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Texture2D tex = Terraria.GameContent.TextureAssets.Projectile[Type].Value;
			Vector2 pos = Projectile.Center - Main.screenPosition;
			if (FxTextures.Glow != null)
				Main.EntitySpriteDraw(FxTextures.Glow, pos, null, FxColor.Glow(Acid, FxSafety.MaxGlowOnEnemy * 0.6f), 0f, FxTextures.Glow.Size() / 2f, 0.55f, SpriteEffects.None);
			Main.EntitySpriteDraw(tex, pos, null, Color.White, Projectile.rotation, tex.Size() / 2f, 1f, SpriteEffects.None);
			return false;
		}
	}
}
