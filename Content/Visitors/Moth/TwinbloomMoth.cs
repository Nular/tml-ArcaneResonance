using ArcaneResonance.Common;
using System;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.BossRewards;
using ArcaneResonance.Content.Research;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.Bestiary;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Visitors.Moth
{
	/// <summary>Both pairs of flowers can be cut. Interrupt both, and the moth misses its dive.</summary>
	[AutoloadBossHead]
	public sealed class TwinbloomMoth : ModNPC
	{
		// Move ids are written into the Book of True Names. Keep existing values stable.
		internal enum Move { Approach, Pollinate, Reverse, Aim, Dive, Open, Rain, Leave }

		internal const int Opening = 48, Stagger = 120, AimTime = 48, DiveTime = 30;
		internal const float Leash = 140 * 16;
		internal Move State => (Move)NPC.ai[0];
		internal int Age => (int)NPC.ai[1];
		private int interrupted;
		private bool announcedReverse;
		internal bool Blooming => State is Move.Pollinate or Move.Reverse;
		internal bool Late => 2 * NPC.life <= NPC.lifeMax;
		private Vector2 Mark => new(NPC.ai[2], NPC.ai[3]);
		internal Vector2 DiveVelocity => (Mark - NPC.Center).SafeNormalize(Vector2.UnitY) * (Late ? 14f : 12f);
		internal static readonly Color Fire = new(255, 115, 77), Dew = new(84, 212, 255), Gold = new(255, 217, 115);
		public override string LocalizationCategory => "Twinbloom.NPCs";

		public override void SetStaticDefaults()
		{
			Main.npcFrameCount[Type] = 8;
			NPCID.Sets.MPAllowedEnemies[Type] = true;
			NPCID.Sets.TrailCacheLength[Type] = 5;
			NPCID.Sets.TrailingMode[Type] = 0;
			NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, new NPCID.Sets.NPCBestiaryDrawModifiers {
				Scale = 0.42f, PortraitScale = 0.72f
			});
		}

		public override void SetBestiary(BestiaryDatabase database, BestiaryEntry entry)
		{
			entry.Info.Add(BestiaryDatabaseNPCsPopulator.CommonTags.SpawnConditions.Biomes.Surface);
			entry.Info.Add(new FlavorTextBestiaryInfoElement("Mods.ArcaneResonance.Twinbloom.Bestiary"));
		}

		public override void SetDefaults()
		{
			NPC.width = 80;
			NPC.height = 78;
			NPC.lifeMax = 2200;
			NPC.damage = 30;
			NPC.defense = 8;
			NPC.knockBackResist = 0f;
			NPC.aiStyle = -1;
			NPC.npcSlots = 6f;
			NPC.noGravity = NPC.noTileCollide = true;
			NPC.boss = NPC.netAlways = true;
			NPC.value = Item.buyPrice(gold: 1, silver: 20);
			NPC.buffImmune[BuffID.Confused] = true;
			NPC.HitSound = SoundID.NPCHit5;
			NPC.DeathSound = SoundID.NPCDeath15;
		}

		public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment) =>
			NPC.lifeMax = (int)(NPC.lifeMax * balance * bossAdjustment);

		public override void ModifyNPCLoot(NPCLoot npcLoot) =>
			BossDrops.Register<TwinbloomBag, TwinbloomRelic>(npcLoot, new ParticipantMaterial(ModContent.ItemType<TwinBud>()),
				BossDrops.Seeds<EmberbloomSeeds>(), BossDrops.Seeds<RainlilySeeds>());

		public override void BossLoot(ref int potionType) => potionType = ItemID.LesserHealingPotion;

		public override bool CheckActive() => false;

		// Only the core body deals contact damage, and only on the straight, telegraphed dive.
		public override bool CanHitPlayer(Player target, ref int cooldownSlot) => State == Move.Dive && Age < DiveTime;

		public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
		{
			if (State == Move.Open)
				modifiers.FinalDamage *= 1.3f;
		}

		private void Begin(Move move, Vector2 mark)
		{
			NPC.ai[0] = (int)move;
			NPC.ai[1] = 0;
			NPC.ai[2] = mark.X;
			NPC.ai[3] = mark.Y;
			NPC.netUpdate = true;
			if (move is Move.Pollinate or Move.Reverse or Move.Dive or Move.Rain)
				TrueNameNet.ReportMove(NPC, (int)move);
		}

		private void Approach(Vector2 goal, float limit)
		{
			Vector2 d = goal - NPC.Center;
			NPC.velocity = Vector2.Lerp(NPC.velocity, d.SafeNormalize(Vector2.Zero) * Math.Min(limit, d.Length() * 0.09f), 0.16f);
		}

		private Player Target()
		{
			Player closest = null;
			float best = Leash * Leash;
			foreach (Player p in Main.ActivePlayers) {
				if (p.dead)
					continue;
				float d = p.DistanceSQ(NPC.Center);
				if (d < best) {
					closest = p;
					best = d;
				}
			}
			return closest;
		}

		public override void AI()
		{
			bool host = Main.netMode != NetmodeID.MultiplayerClient;
			Player target = Target();
			if (host && target == null && State != Move.Leave) {
				Begin(Move.Leave, default);
				Dismiss();
			}
			NPC.ai[1]++;
			if (State == Move.Leave) {
				NPC.velocity = Vector2.Lerp(NPC.velocity, new Vector2(0, -10), 0.08f);
				NPC.alpha = Math.Min(255, Age * 4);
				if (host && Age >= 64)
					Retire(NPC);
				return;
			}
			if (target == null)
				return;
			if (host)
				NPC.target = target.whoAmI;
			int age = Age;
			switch (State) {
				case Move.Approach:
					Approach(target.Center + new Vector2(-190, -145), 8);
					if (host && age >= Opening)
						Sow(target);
					break;
				case Move.Pollinate:
				case Move.Reverse:
					// The line of blossoms stays where the player stood at the start. Give them room to move.
					Approach(Mark + new Vector2(180f * MathF.Sin(age * 0.032f), -84f + 32 * MathF.Sin(age * 0.06f)), 8f);
					if (host && age >= FlowerPod.LastRelease(State == Move.Reverse)) {
						FlowerPod.RemoveAll(NPC.whoAmI);
						Begin(Move.Aim, target.Center);
					}
					break;
				case Move.Aim:
					NPC.velocity *= 0.75f;
					if (host && age >= AimTime) {
						NPC.velocity = DiveVelocity;
						Begin(Move.Dive, default);
					}
					break;
				case Move.Dive:
					if (host && age >= DiveTime)
						StartRain(target);
					break;
				case Move.Open:
					Approach(target.Center + new Vector2(70 * MathF.Sin(age * 0.044f), -29), 7.5f);
					if (host && age >= Stagger)
						StartRain(target);
					break;
				case Move.Rain:
					float x = Mark.X + MathHelper.Lerp(-272, 272, MathHelper.Clamp((age - 34) / 80f, 0, 1));
					Approach(new Vector2(x, Mark.Y - 200 + 12 * MathF.Sin(age * 0.12f)), 10);
					int gap = Late ? 12 : 18;
					if (host && age >= 48 && age <= 122 && (age - 48) % gap == 0)
						CinderSeed.Launch(NPC, NPC.Center + new Vector2(0, 24), new Vector2(0, 4.7f));
					if (host && age >= 150)
						Sow(target);
					break;
			}
			float tilt = State == Move.Open ? 0.2f * MathF.Sin(age * 0.12f) : NPC.velocity.X * 0.024f;
			NPC.rotation = MathHelper.Lerp(NPC.rotation, tilt, 0.15f);
			if (!Main.dedServ) {
				if (!announcedReverse && State == Move.Reverse) {
					announcedReverse = true;
					MothArt.Notice(NPC, "Reverse", Dew);
				}
				MothArt.Idle(this);
			}
		}

		private void StartRain(Player player)
		{
			NPC.velocity *= 0.25f;
			Begin(Move.Rain, player.Center);
		}

		private void Sow(Player player)
		{
			bool reverse = Late;
			interrupted = 0;
			Begin(reverse ? Move.Reverse : Move.Pollinate, player.Center - new Vector2(0, 100));
			for (int side = -1; side <= 1; side += 2)
				FlowerPod.Plant(NPC, Mark, side);
		}

		// Only the server (or a solo game) handles a flower death. Both flowers vanish together.
		internal void CutPair()
		{
			if (Blooming && ++interrupted == 2)
				Begin(Move.Open, default);
		}

		internal static void Retire(NPC n)
		{
			n.active = false;
			n.life = 0;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.SyncNPC, number: n.whoAmI);
		}

		private void Dismiss()
		{
			FlowerPod.RemoveAll(NPC.whoAmI);
			foreach (Projectile p in Main.ActiveProjectiles)
				if (p.ModProjectile is CinderSeed && (int)p.ai[0] == NPC.whoAmI)
					p.Kill();
		}

		public override void OnKill()
		{
			Dismiss();
			NPC.SetEventFlagCleared(ref BossVictories.DownedTwinbloomMoth, -1);
		}

		public override void FindFrame(int frameHeight)
		{
			int duration = State switch { Move.Open => 10, Move.Aim or Move.Dive => 2, _ => 4 };
			NPC.frameCounter += 1d / duration;
			NPC.frame.Y = (int)NPC.frameCounter % 8 * frameHeight;
		}

		public override void HitEffect(NPC.HitInfo hit)
		{
			if (Main.dedServ)
				return;
			FxParticles.Burst(NPC.Center, NPC.life > 0 ? 2 : 32, 4, Fire, 0.25f, 25);
			FxParticles.Burst(NPC.Center, NPC.life > 0 ? 2 : 32, 4, Dew, 0.25f, 25);
		}

		public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			MothArt.Draw(spriteBatch, this, screenPos, drawColor, TextureAssets.Npc[Type].Value);
			return false;
		}
	}
}
