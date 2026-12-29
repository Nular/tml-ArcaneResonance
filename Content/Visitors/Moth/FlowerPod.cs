using System;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.Bestiary;
using Terraria.ID;
using Terraria.ModLoader;
using static ArcaneResonance.Content.Visitors.Moth.TwinbloomMoth;

namespace ArcaneResonance.Content.Visitors.Moth
{
	/// <summary>Two breakable ends of a pollination lane. The moth's clock drives both ends.</summary>
	public sealed class FlowerPod : ModNPC
	{
		public override string LocalizationCategory => "Twinbloom.NPCs";
		internal int Parent => (int)NPC.ai[0];
		private int Mate => (int)NPC.ai[1];
		private bool Outer => Math.Abs(NPC.ai[2]) == 2;
		internal Color Hue => Outer ? Fire : Dew;
		internal bool Donor(bool reversed) => Outer != reversed;
		internal static int FirstRelease(bool reversed) => reversed ? 112 : 126;
		internal static int LastRelease(bool reversed) => FirstRelease(reversed) + 52;
		internal int ReleaseAt(bool reversed) => FirstRelease(reversed) + (NPC.ai[2] < 0 ? 0 : 36);
		internal static int VolleySize(bool reversed) => reversed ? 6 : 4;
		internal static Vector2 LaunchVector(int i, bool reversed)
		{
			float angle = (i / 2) switch { 0 => 0.36f, 1 => 0.79f, _ => 1.22f };
			return Vector2.UnitY.RotatedBy(i % 2 == 0 ? angle : -angle) * (reversed ? 5.2f : 4.7f);
		}

		public override void SetStaticDefaults()
		{
			Main.npcFrameCount[Type] = 4;
			NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, new NPCID.Sets.NPCBestiaryDrawModifiers { Hide = true });
		}

		public override void SetDefaults()
		{
			NPC.width = 40;
			NPC.height = 44;
			NPC.lifeMax = 23;
			NPC.damage = NPC.defense = 0;
			NPC.noGravity = NPC.noTileCollide = true;
			NPC.aiStyle = -1;
			NPC.knockBackResist = 0f;
			NPC.npcSlots = 0;
			NPC.dontCountMe = true;
			NPC.netAlways = true;
			NPC.HitSound = SoundID.Grass;
			NPC.DeathSound = SoundID.Grass;
			NPC.buffImmune[BuffID.Confused] = true;
		}

		public override bool CheckActive() => false;

		internal static void Plant(NPC boss, Vector2 center, int side)
		{
			int Spawn(int rank, int offset)
			{
				Vector2 site = center + new Vector2(side * offset, 0);
				// Float clear of platforms and low walls. Both ends are deliberately non-contact.
				for (int dy = 0; dy <= 96; dy += 16) {
					if (!Collision.SolidCollision(site - new Vector2(20, 22 + dy), 40, 44)) {
						site.Y -= dy;
						break;
					}
				}
				return NPC.NewNPC(boss.GetSource_FromAI(), (int)site.X, (int)site.Y + 22,
					ModContent.NPCType<FlowerPod>(), ai0: boss.whoAmI, ai1: -1, ai2: side * rank);
			}

			int left = Spawn(1, 96);
			if (left >= Main.maxNPCs)
				return;
			int right = Spawn(2, 272);
			if (right >= Main.maxNPCs) {
				Retire(Main.npc[left]);
				return;
			}
			Main.npc[left].ai[1] = right;
			Main.npc[right].ai[1] = left;
			Main.npc[left].netUpdate = Main.npc[right].netUpdate = true;
		}

		private TwinbloomMoth Owner => Main.npc[Parent] is { active: true, ModNPC: TwinbloomMoth moth } && moth.Blooming ? moth : null;

		private NPC Partner => Mate >= 0 && Mate < Main.maxNPCs && Main.npc[Mate] is { active: true, ModNPC: FlowerPod other }
			&& other.Parent == Parent && other.Mate == NPC.whoAmI ? Main.npc[Mate] : null;

		internal static void RemoveAll(int owner)
		{
			foreach (NPC n in Main.ActiveNPCs)
				if (n.ModNPC is FlowerPod bud && bud.Parent == owner)
					Retire(n);
		}

		public override void AI()
		{
			NPC.velocity = Vector2.Zero;
			TwinbloomMoth moth = Owner;
			NPC partner = Partner;
			if (moth == null || partner == null) {
				if (Main.netMode != NetmodeID.MultiplayerClient)
					Retire(NPC);
				return;
			}
			bool reversed = moth.State == Move.Reverse;
			int remaining = ReleaseAt(reversed) - moth.Age;
			if (!Main.dedServ)
				Lighting.AddLight(NPC.Center, Hue.ToVector3() * (remaining < 32 ? 0.75f : 0.35f));
			if (Donor(reversed) || remaining > 0 || Main.netMode == NetmodeID.MultiplayerClient)
				return;
			for (int i = 0; i < VolleySize(reversed); i++)
				CinderSeed.Launch(moth.NPC, NPC.Center, LaunchVector(i, reversed));
			Retire(partner);
			Retire(NPC);
		}

		public override void OnKill()
		{
			if (Main.netMode == NetmodeID.MultiplayerClient || Owner is not { } moth || Partner is not NPC mate)
				return;
			// A gardener who clears the blossoms is contributing to the fight too.
			foreach (Player p in Main.ActivePlayers)
				if (NPC.playerInteraction[p.whoAmI] && !moth.NPC.playerInteraction[p.whoAmI])
					moth.NPC.PlayerInteraction(p.whoAmI);
			moth.CutPair();
			Retire(mate);
		}

		public override void HitEffect(NPC.HitInfo hit)
		{
			if (NPC.life <= 0 && !Main.dedServ)
				FxParticles.Burst(NPC.Center, 12, 4f, Gold, 0.25f, 26);
		}

		internal int PetalFrame(bool reversed, int left) =>
			(Outer ? 0 : 2) + (left <= (Donor(reversed) ? 78 : 32) ? 1 : 0);

		public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			if (Owner is not { } moth || Partner is not NPC mate)
				return false;
			bool reversed = moth.State == Move.Reverse;
			int left = ReleaseAt(reversed) - moth.Age;
			if (Donor(reversed))
				MothArt.PollenPath(spriteBatch, NPC.Center, mate.Center, screenPos, left);
			else if (left <= 36)
				MothArt.FanWarning(spriteBatch, NPC.Center - screenPos, left, reversed);
			MothArt.Halo(spriteBatch, NPC.Center - screenPos, Hue, 0.9f, left < 40 ? 0.38f : 0.18f);
			spriteBatch.Draw(TextureAssets.Npc[Type].Value, NPC.Center - screenPos,
				new Rectangle(0, PetalFrame(reversed, left) * 44, 40, 44), Color.Lerp(drawColor, Color.White, 0.68f), 0f, NPC.Size / 2f, 1f, SpriteEffects.None, 0);
			return false;
		}
	}

	/// <summary>Finite, moving shots. A mirror can intercept them by their ordinary flight properties.</summary>
	public sealed class CinderSeed : ModProjectile
	{
		public override string LocalizationCategory => "Twinbloom.Projectiles";

		internal static void Launch(NPC boss, Vector2 start, Vector2 velocity)
		{
			int damage = boss.GetAttackDamage_ForProjectiles(10f, 9f);
			Projectile.NewProjectile(boss.GetSource_FromAI(), start, velocity, ModContent.ProjectileType<CinderSeed>(),
				damage, 0, Main.myPlayer, boss.whoAmI);
		}

		public override void SetDefaults()
		{
			Projectile.width = 12;
			Projectile.height = 16;
			Projectile.hostile = true;
			Projectile.friendly = false;
			Projectile.aiStyle = -1;
			Projectile.timeLeft = 145;
			Projectile.tileCollide = true;
			Projectile.penetrate = 1;
			Projectile.ignoreWater = true;
		}

		public override void AI()
		{
			if (Main.npc[(int)Projectile.ai[0]] is not { active: true, ModNPC: TwinbloomMoth moth } || moth.State == Move.Leave) {
				Projectile.Kill();
				return;
			}
			Projectile.rotation = Projectile.velocity.ToRotation() - MathHelper.PiOver2;
			if (Main.dedServ)
				return;
			Lighting.AddLight(Projectile.Center, Fire.ToVector3() * 0.6f);
			if (Projectile.timeLeft % 3 == 0)
				FxParticles.Burst(Projectile.Center, 1, 0.35f, Gold, 0.12f, 9);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Texture2D texture = TextureAssets.Projectile[Type].Value;
			Vector2 p = Projectile.Center - Main.screenPosition;
			MothArt.Halo(Main.spriteBatch, p, Fire, 0.56f, 0.42f);
			Main.EntitySpriteDraw(texture, p, null, Color.White, Projectile.rotation, texture.Size() / 2, 1f, SpriteEffects.None);
			return false;
		}
	}
}
