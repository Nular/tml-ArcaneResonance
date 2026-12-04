using System;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.World.DiscordTide
{
	/// <summary>
	/// The common part of the four discord tide monsters (不谐怪, round3-plan T2-C). They never spawn by themselves (no SpawnChance): <see cref="DiscordRift"/> makes them
	/// while the tide runs. A kill (server / single player, <see cref="ModNPC.OnKill"/>) is worth <see cref="Points"/> on the tide's bar and calms its aura cell by
	/// <see cref="CalmOnKill"/>, like the wisp does. Monsters left over when the tide ends are removed by <see cref="DiscordTideSystem.End"/>.
	/// Frame sheets have 2 px between frames (frame height = sheet height / frame count, the 2 px inside it), like vanilla's own.
	/// Art facing: the sheets are drawn symmetric enough that they are flipped by direction (vanilla convention: the sprite faces left, direction 1 flips it).
	/// </summary>
	public abstract class TideMonster : ModNPC
	{
		public const int CalmOnKill = 10;
		protected static readonly Color Violet = new(170, 90, 230);
		protected static readonly Color Acid = new(200, 235, 70);

		public override string LocalizationCategory => "M3C.NPCs";

		/// <summary>Points on the tide's bar.</summary>
		protected abstract int Points { get; }

		/// <summary>One in this many kills drops a <see cref="OffKeyShard"/>.</summary>
		protected abstract int ShardChance { get; }

		public override void OnKill()
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			Point c = AuraGrid.CellOfWorld(NPC.Center);
			AuraSystem.AddDissonance(c.X, c.Y, -CalmOnKill);
			DiscordTideSystem.OnMonsterKilled(Points);
		}

		public override void ModifyNPCLoot(NPCLoot npcLoot) =>
			npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<OffKeyShard>(), ShardChance));

		/// <summary>
		/// Vanilla's fighter AI (the golem's) encourages a despawn by day on the surface (NPC.AI_003_Fighter: Main.IsItDay and above worldSurface, decompiled from
		/// tModLoader 1.4.4.9). A tide monster must stay as long as a living player is within 3000 px; only past that does the vanilla despawn run.
		/// </summary>
		public override bool CheckActive()
		{
			foreach (Player p in Main.ActivePlayers)
				if (!p.dead && p.Distance(NPC.Center) < 3000f)
					return false;
			return true;
		}

		public override void HitEffect(NPC.HitInfo hit)
		{
			if (Main.dedServ)
				return;
			if (NPC.life > 0)
				FxParticles.Burst(NPC.Center, 5, 2.5f, Violet, 0.22f, 20, glow: true);
			else {
				FxParticles.Burst(NPC.Center, 26, 4.5f, Violet, 0.3f, 32, glow: true);
				FxParticles.Burst(NPC.Center, 10, 3f, Acid, 0.22f, 28, glow: true);
			}
		}

		/// <summary>The target to chase, or null (and a gentle despawn) when nobody is left.</summary>
		protected Player Target()
		{
			NPC.TargetClosest(true);
			Player t = Main.player[NPC.target];
			if (t.active && !t.dead)
				return t;
			NPC.velocity.Y -= 0.05f;
			NPC.EncourageDespawn(60);
			return null;
		}

		protected void Face() => NPC.spriteDirection = NPC.direction = NPC.velocity.X >= 0f ? 1 : -1;

		protected void Cycle(int frameHeight, int frames, int ticksPerFrame)
		{
			NPC.frameCounter++;
			NPC.frame.Y = (int)(NPC.frameCounter / ticksPerFrame % frames) * frameHeight;
		}

		/// <summary>A faint halo under the body; the sprite stays fully visible. Capped like every enemy-side glow.</summary>
		protected void Halo(SpriteBatch spriteBatch, Vector2 screenPos, Color color, float scale)
		{
			if (FxTextures.Glow != null)
				spriteBatch.Draw(FxTextures.Glow, NPC.Center - screenPos, null, FxColor.Glow(color, FxSafety.MaxGlowOnEnemy * 0.5f), 0f,
					FxTextures.Glow.Size() / 2f, scale, SpriteEffects.None, 0f);
		}
	}

	/// <summary>失谐游魂: floats through walls toward the nearest player with a slow bob. 4 frames (30x36).</summary>
	public sealed class DiscordGhost : TideMonster
	{
		protected override int Points => 3;
		protected override int ShardChance => 12;

		public override void SetStaticDefaults() => Main.npcFrameCount[Type] = 4;

		public override void SetDefaults()
		{
			NPC.width = 24;
			NPC.height = 32;
			NPC.lifeMax = 140;
			NPC.damage = 42;
			NPC.defense = 10;
			NPC.knockBackResist = 0.5f;
			NPC.noGravity = true;
			NPC.noTileCollide = true;
			NPC.aiStyle = -1;
			NPC.value = 300f;
			NPC.HitSound = SoundID.NPCHit36;
			NPC.DeathSound = SoundID.NPCDeath39;
		}

		public override void AI()
		{
			Player t = Target();
			if (t == null)
				return;
			NPC.ai[0]++;
			Vector2 d = t.Center - NPC.Center;
			if (d.LengthSquared() > 1f)
				d.Normalize();
			Vector2 bob = new(0f, MathF.Sin(NPC.ai[0] * 0.06f + NPC.whoAmI) * 0.9f);
			NPC.velocity = Vector2.Lerp(NPC.velocity, d * 3.4f + bob, 0.04f);
			NPC.rotation = NPC.velocity.X * 0.04f;
			Face();
			Lighting.AddLight(NPC.Center, Violet.ToVector3() * 0.3f);
		}

		public override void FindFrame(int frameHeight) => Cycle(frameHeight, 4, 8);

		public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			Halo(spriteBatch, screenPos, Violet, 0.8f);
			return true;
		}
	}

	/// <summary>碎音傀儡: a stone walker (vanilla fighter AI, the armored skeleton's). 4 frames (38x50); frame 0 stands, 1-3 walk.</summary>
	public sealed class DiscordGolem : TideMonster
	{
		protected override int Points => 6;
		protected override int ShardChance => 6;

		public override void SetStaticDefaults() => Main.npcFrameCount[Type] = 4;

		public override void SetDefaults()
		{
			NPC.width = 30;
			NPC.height = 48;
			NPC.lifeMax = 320;
			NPC.damage = 56;
			NPC.defense = 20;
			NPC.knockBackResist = 0.2f;
			NPC.aiStyle = NPCAIStyleID.Fighter;
			AIType = NPCID.ArmoredSkeleton;
			NPC.value = 600f;
			NPC.HitSound = SoundID.Tink;
			NPC.DeathSound = SoundID.NPCDeath14;
		}

		public override void AI() => Lighting.AddLight(NPC.Center, Violet.ToVector3() * 0.25f);

		public override void FindFrame(int frameHeight)
		{
			if (NPC.velocity.Y != 0f || Math.Abs(NPC.velocity.X) < 0.2f) {
				NPC.frameCounter = 0;
				NPC.frame.Y = 0;
				return;
			}
			NPC.frameCounter++;
			NPC.frame.Y = (1 + (int)(NPC.frameCounter / 7 % 3)) * frameHeight;
		}
	}

	/// <summary>走音蝠: a fast bat that zigzags toward the player. 4 frames (48x32).</summary>
	public sealed class DiscordBat : TideMonster
	{
		protected override int Points => 3;
		protected override int ShardChance => 12;

		public override void SetStaticDefaults() => Main.npcFrameCount[Type] = 4;

		public override void SetDefaults()
		{
			NPC.width = 36;
			NPC.height = 24;
			NPC.lifeMax = 90;
			NPC.damage = 44;
			NPC.defense = 6;
			NPC.knockBackResist = 0.7f;
			NPC.noGravity = true;
			NPC.aiStyle = -1;
			NPC.value = 250f;
			NPC.HitSound = SoundID.NPCHit1;
			NPC.DeathSound = SoundID.NPCDeath4;
		}

		public override void AI()
		{
			Player t = Target();
			if (t == null)
				return;
			NPC.ai[0]++;
			Vector2 d = t.Center - NPC.Center;
			if (d.LengthSquared() > 1f)
				d.Normalize();
			Vector2 side = new(-d.Y, d.X);
			float zig = MathF.Sin(NPC.ai[0] * 0.12f + NPC.whoAmI * 2f);
			NPC.velocity = Vector2.Lerp(NPC.velocity, d * 5.2f + side * zig * 3f, 0.06f);
			NPC.rotation = NPC.velocity.X * 0.05f;
			Face();
			Lighting.AddLight(NPC.Center, Acid.ToVector3() * 0.15f);
		}

		public override void FindFrame(int frameHeight) => Cycle(frameHeight, 4, 5);
	}

	/// <summary>
	/// 噪晶: a floating crystal that keeps 200-300 px from the player and throws an <see cref="OffKeyNote"/> every 2.5 s (server / single player spawns it;
	/// clients get it through the normal projectile sync). 3 frames (32x40), the core pulses.
	/// </summary>
	public sealed class DiscordShard : TideMonster
	{
		private const int FireTicks = 150;

		protected override int Points => 5;
		protected override int ShardChance => 6;

		public override void SetStaticDefaults() => Main.npcFrameCount[Type] = 3;

		public override void SetDefaults()
		{
			NPC.width = 26;
			NPC.height = 34;
			NPC.lifeMax = 200;
			NPC.damage = 30;
			NPC.defense = 12;
			NPC.knockBackResist = 0.3f;
			NPC.noGravity = true;
			NPC.noTileCollide = true;
			NPC.aiStyle = -1;
			NPC.value = 450f;
			NPC.HitSound = SoundID.Item27;
			NPC.DeathSound = SoundID.Item107;
		}

		public override void AI()
		{
			Player t = Target();
			if (t == null)
				return;
			NPC.ai[0]++;
			Vector2 to = t.Center - NPC.Center;
			float len = to.Length();
			Vector2 dir = len > 1f ? to / len : Vector2.Zero;
			Vector2 want = len > 300f ? dir * 2f : len < 200f ? -dir * 1.6f : new Vector2(-dir.Y, dir.X) * 1f;
			want.Y += MathF.Sin(NPC.ai[0] * 0.05f + NPC.whoAmI) * 0.5f;
			NPC.velocity = Vector2.Lerp(NPC.velocity, want, 0.04f);
			NPC.rotation = 0f;
			if (Main.netMode != NetmodeID.MultiplayerClient && NPC.ai[0] % FireTicks == 0f && len < 700f) {
				int damage = NPC.GetAttackDamage_ForProjectiles(26f, 20f);
				Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, dir * 6f, ModContent.ProjectileType<OffKeyNote>(), damage, 0f, Main.myPlayer);
			}
			Lighting.AddLight(NPC.Center, Acid.ToVector3() * 0.3f);
		}

		public override void FindFrame(int frameHeight) => Cycle(frameHeight, 3, 10);

		public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			Halo(spriteBatch, screenPos, Acid, 0.7f);
			return true;
		}
	}
}
