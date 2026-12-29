using ArcaneResonance.Common;
using System;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Content.BossRewards;
using ArcaneResonance.Content.Research;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameContent.Bestiary;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Visitors.Curator
{
	/// <summary>Writes three positions and stamps them in reverse. Each mark carries its own clock
	/// and the optional underline, so a client joining after the record pass can still dodge it.</summary>
	[AutoloadBossHead]
	public sealed class MisboundCurator : ModNPC
	{
		internal enum Act { Arrive, Write, Open, Quills, Leave }
		internal const int Intro = 75, Reading = 100, Aim = 22, Fire = 54, Volley = 76;
		private const float Reach = 180 * 16;
		private Vector2 previous; // Only the server records and places marks.
		internal Act Action => (Act)NPC.ai[0];
		internal int Age => (int)NPC.ai[1];
		private float AimAngle => NPC.ai[2];
		internal bool Torn => NPC.ai[3] != 0;
		private bool Exposed => Action == Act.Open;

		public override string LocalizationCategory => "Curator.NPCs";

		public override void SetStaticDefaults()
		{
			Main.npcFrameCount[Type] = 16;
			NPCID.Sets.MPAllowedEnemies[Type] = true;
			NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, new NPCID.Sets.NPCBestiaryDrawModifiers {
				Scale = 0.39f, PortraitScale = 0.74f
			});
		}

		public override void SetDefaults()
		{
			NPC.width = 124;
			NPC.height = 92;
			NPC.lifeMax = 24000;
			NPC.defense = 24;
			NPC.damage = 62;
			NPC.knockBackResist = 0f;
			NPC.noGravity = NPC.noTileCollide = NPC.lavaImmune = true;
			NPC.netAlways = NPC.boss = true;
			NPC.aiStyle = -1;
			NPC.npcSlots = 8f;
			NPC.value = Item.buyPrice(gold: 5);
			NPC.HitSound = SoundID.NPCHit54;
			NPC.DeathSound = SoundID.NPCDeath6;
			NPC.buffImmune[BuffID.Confused] = true;
		}

		public override void SetBestiary(BestiaryDatabase database, BestiaryEntry entry) =>
			entry.Info.Add(new FlavorTextBestiaryInfoElement(this.GetLocalization("Bestiary").Key));

		public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment) =>
			NPC.lifeMax = (int)(NPC.lifeMax * balance * bossAdjustment);

		public override void ModifyNPCLoot(NPCLoot npcLoot) =>
			BossDrops.Register<CuratorBag, CuratorRelic>(npcLoot, new ParticipantMaterial(ModContent.ItemType<CarbonLeaf>()));

		public override void BossLoot(ref int potionType) => potionType = ItemID.GreaterHealingPotion;

		public override void OnKill() => NPC.SetEventFlagCleared(ref BossVictories.DownedMisboundCurator, -1);

		public override bool CheckActive() => false;

		public override bool CanHitPlayer(Player target, ref int cooldownSlot) => Action is Act.Write or Act.Quills;

		public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
		{
			if (Exposed)
				modifiers.FinalDamage *= 1.30f;
		}

		// Slots are fixed before the first mark. A threshold crossed mid-page must not change its timings.
		internal static int Sample(int page, bool torn) => 12 + page * (torn ? 32 : 38);
		internal static int Stamp(int page, bool torn) => (torn ? 130 : 148) + (2 - page) * (torn ? 24 : 30);
		internal static int FanCount(bool torn) => torn ? 7 : 5;
		internal static float FanAngle(float aim, int i, bool torn) =>
			aim + (i - FanCount(torn) / 2) * (torn ? 0.245f : 0.31f);

		private void Start(Act next)
		{
			NPC.ai[0] = (int)next;
			NPC.ai[1] = 0;
			if (next == Act.Write)
				NPC.ai[3] = NPC.life * 2 <= NPC.lifeMax ? 1f : 0f;
			if (Main.netMode != NetmodeID.MultiplayerClient)
				NPC.netUpdate = true;
		}

		private Player Reader()
		{
			Player Valid(int slot) => slot >= 0 && slot < Main.maxPlayers && Main.player[slot] is { active: true, dead: false } p &&
				p.WithinRange(NPC.Center, Reach) ? p : null;

			if (Valid(NPC.target) is Player current)
				return current;
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return null;
			NPC.TargetClosest(faceTarget: false);
			NPC.netUpdate = true;
			return Valid(NPC.target);
		}

		public override void AI()
		{
			if (Action == Act.Leave) {
				NPC.velocity = Vector2.Lerp(NPC.velocity, -Vector2.UnitY * 13f, 0.08f);
				NPC.alpha = Math.Min(255, Age * 4);
				if (++NPC.ai[1] >= 68 && Main.netMode != NetmodeID.MultiplayerClient) {
					NPC.active = false;
					if (Main.netMode == NetmodeID.Server)
						NetMessage.SendData(MessageID.SyncNPC, number: NPC.whoAmI);
				}
				return;
			}
			Player target = Reader();
			if (target == null) {
				if (Main.netMode != NetmodeID.MultiplayerClient)
					Start(Act.Leave);
				return;
			}
			if (Action == Act.Arrive)
				NPC.alpha = Math.Max(0, 205 - Age * 5);
			if (!Main.dedServ)
				Ambient();

			switch (Action) {
				case Act.Arrive:
					Hover(target.Center + new Vector2(-190f, -250f), 8f);
					if (++NPC.ai[1] >= Intro)
						Start(Act.Write);
					break;

				case Act.Write:
					Hover(target.Center + new Vector2(280f * MathF.Sin(Age * 0.025f), -238f), 11f);
					for (int page = 0; page < 3; page++)
						if (Age == Sample(page, Torn))
							Record(target.Center, page);
					if (Age == Sample(2, Torn) + 1)
						Signal(Torn ? 5 : 2);
					if (++NPC.ai[1] >= Stamp(0, Torn) + 7)
						Start(Act.Open);
					break;

				case Act.Open:
					// The unfurled spine drifts into melee reach and doesn't deal contact damage.
					Hover(target.Center - Vector2.UnitY * 108f, 9.5f);
					if (Age == 0) {
						Signal(3);
						if (!Main.dedServ) {
							FxParticles.Burst(NPC.Center, 18, 5f, InkArt.Gold, 0.32f, 28);
							SoundEngine.PlaySound(SoundID.Item4 with { Volume = 0.65f }, NPC.Center);
						}
					}
					if (++NPC.ai[1] >= Reading)
						Start(Act.Quills);
					break;

				case Act.Quills:
					int pass = Age / Volley, beat = Age % Volley;
					if (beat < Aim || beat >= Fire)
						Hover(target.Center + new Vector2(pass % 2 == 0 ? 305f : -305f, -204f), 14f);
					else
						NPC.velocity *= 0.86f;
					if (beat == Aim && Main.netMode != NetmodeID.MultiplayerClient) {
						NPC.ai[2] = (target.Center - NPC.Center).ToRotation();
						NPC.netUpdate = true;
					}
					if (beat == Fire)
						ThrowQuills();
					if (++NPC.ai[1] >= Volley * (Torn ? 3 : 2))
						Start(Act.Write);
					break;
			}
			NPC.rotation = NPC.velocity.X * 0.012f;
		}

		private void Hover(Vector2 goal, float speed)
		{
			Vector2 d = goal - NPC.Center;
			Vector2 want = d.SafeNormalize(Vector2.Zero) * Math.Min(speed, d.Length() * 0.065f);
			NPC.velocity = Vector2.Lerp(NPC.velocity, want, 0.115f);
		}

		private void Signal(int move)
		{
			if (Main.netMode != NetmodeID.MultiplayerClient)
				TrueNameNet.ReportMove(NPC, move);
		}

		private void Record(Vector2 at, int page)
		{
			if (!Main.dedServ)
				SoundEngine.PlaySound(SoundID.Item8 with { Pitch = -0.3f + 0.25f * page, Volume = 0.48f }, at);
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			if (page == 0)
				Signal(1);
			Vector2 line = Torn && page > 0 ? previous - at : Vector2.Zero;
			if (line.LengthSquared() > RevisionMark.LineLimit * RevisionMark.LineLimit)
				line = Vector2.Normalize(line) * RevisionMark.LineLimit;
			previous = at;
			Projectile.NewProjectile(NPC.GetSource_FromAI(), at, line, ModContent.ProjectileType<RevisionMark>(),
				NPC.GetAttackDamage_ForProjectiles(43f, 34f), 0f, Main.myPlayer, Stamp(page, Torn) - Age, page + 1, NPC.whoAmI);
		}

		private void ThrowQuills()
		{
			if (!Main.dedServ) {
				FxParticles.Burst(NPC.Center, 12, 4f, InkArt.Rose, 0.3f, 24);
				SoundEngine.PlaySound(SoundID.Item17 with { Volume = 0.6f }, NPC.Center);
			}
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			Signal(4);
			int damage = NPC.GetAttackDamage_ForProjectiles(35f, 28f);
			for (int i = 0; i < FanCount(Torn); i++) {
				Vector2 v = FanAngle(AimAngle, i, Torn).ToRotationVector2();
				Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center + v * 50f, v * (Torn ? 11.5f : 9f),
					ModContent.ProjectileType<InkQuill>(), damage, 0f, Main.myPlayer, NPC.whoAmI);
			}
		}

		private void Ambient()
		{
			Lighting.AddLight(NPC.Center, (Exposed ? InkArt.Gold : InkArt.Teal).ToVector3() * 0.62f);
			if (Age % 5 == 0)
				FxParticles.Burst(NPC.Center + Main.rand.NextVector2Circular(78f, 43f), 1, 1f,
					Exposed ? InkArt.Gold : InkArt.Teal, 0.22f, 26);
		}

		public override void HitEffect(NPC.HitInfo hit)
		{
			if (Main.dedServ)
				return;
			if (NPC.life <= 0) {
				FxParticles.Burst(NPC.Center, 52, 8.5f, InkArt.Gold, 0.42f, 52);
				FxParticles.Burst(NPC.Center, 36, 5f, InkArt.Teal, 0.25f, 34);
			}
			else
				FxParticles.Burst(NPC.Center, 2, 1.6f, Exposed ? InkArt.Gold : InkArt.Rose, 0.22f, 18);
		}

		public override void FindFrame(int frameHeight)
		{
			++NPC.frameCounter;
			int frame = (int)(NPC.frameCounter / 6) % 8;
			if (Exposed)
				frame = 12 + (int)(NPC.frameCounter / 5) % 4;
			else if (Action == Act.Write && Age >= Sample(2, Torn))
				frame = 8 + Math.Min(3, (Age - Sample(2, Torn)) / 6);
			NPC.frame.Y = frame * frameHeight;
		}

		public override bool PreDraw(SpriteBatch sb, Vector2 screenPos, Color drawColor)
		{
			var tex = TextureAssets.Npc[Type].Value;
			float k = NPC.Opacity;
			Vector2 pos = NPC.Center - screenPos;
			float t = (float)Main.timeForVisualEffects / 60f;
			if (!NPC.IsABestiaryIconDummy) {
				InkArt.Pages(sb, pos, t, NPC.scale, k, Torn, Exposed);
				int beat = Age % Volley;
				if (Action == Act.Quills && beat > Aim && beat <= Fire)
					InkArt.Fan(sb, pos, (beat - Aim) / (float)(Fire - Aim), AimAngle, Torn);
			}
			Color cover = Color.Lerp(drawColor, Color.White, Exposed ? 0.85f : 0.60f) * k;
			sb.Draw(tex, pos, NPC.frame, cover, NPC.rotation, NPC.frame.Size() * 0.5f, NPC.scale, SpriteEffects.None, 0f);
			if (!NPC.IsABestiaryIconDummy)
				InkArt.Spine(sb, pos, t, NPC.scale, k, Exposed);
			return false;
		}
	}
}
