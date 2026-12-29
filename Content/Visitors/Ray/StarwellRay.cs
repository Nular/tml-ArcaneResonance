using ArcaneResonance.Common;
using System;
using System.IO;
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

namespace ArcaneResonance.Content.Visitors.Ray
{
	/// <summary>Players can take a returning droplet for mana and an automatic countershot.
	/// Every drop the ray drinks becomes a real, individually telegraphed lane in its fan.</summary>
	[AutoloadBossHead]
	public sealed class StarwellRay : ModNPC
	{
		internal enum Move { Rise, Spill, Aim, Bank, Warn, Dive, Rest, Leave }
		// Stable true-name ids. A new pattern counts once, regardless of how many droplets it releases.
		internal const int ScatterMove = 701, DrinkMove = 702, FanMove = 703, DiveMove = 704;
		internal const int WingFrames = 12, GatherAt = 98, DrinkAt = 164, WarnTicks = 42;
		internal const int Life = 5600, CounterPower = 72, ManaPerDrop = 8;
		private const int Leash = 140 * 16;
		internal static readonly Color Sea = new(75, 235, 218), Sky = new(116, 179, 255), Sun = new(255, 131, 73);
		internal Move State => (Move)NPC.ai[0];
		internal int Age => (int)NPC.ai[1];
		internal bool Deep => NPC.ai[2] == 1;
		internal int Swallowed => (int)NPC.ai[3];
		internal int DropCount => Deep ? 8 : 6;
		internal int FanCount => 3 + Swallowed;
		internal Vector2 Mouth => NPC.Center + new Vector2(-2, 30).RotatedBy(NPC.rotation);

		// Position of the droplets' landing line, the fan's aim or the next dash direction.
		private Vector2 mark;
		private int side = 1;
		private bool returning;

		public override string LocalizationCategory => "Starwell.NPCs";

		public override void SetStaticDefaults()
		{
			Main.npcFrameCount[Type] = WingFrames;
			NPCID.Sets.MPAllowedEnemies[Type] = true;
			NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, new NPCID.Sets.NPCBestiaryDrawModifiers { Scale = 0.46f, PortraitScale = 0.72f });
		}

		public override void SetDefaults()
		{
			NPC.aiStyle = -1;
			NPC.width = 114;
			NPC.height = 74;
			NPC.boss = true;
			NPC.npcSlots = 8f;
			NPC.lifeMax = Life;
			NPC.damage = 36;
			NPC.defense = 12;
			NPC.knockBackResist = 0f;
			NPC.noGravity = NPC.noTileCollide = true;
			NPC.buffImmune[BuffID.Confused] = true;
			NPC.HitSound = SoundID.NPCHit25;
			NPC.DeathSound = SoundID.NPCDeath6;
			NPC.value = Item.buyPrice(gold: 3);
		}

		public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment) =>
			NPC.lifeMax = (int)(NPC.lifeMax * balance * bossAdjustment * 0.78f);

		public override void SetBestiary(BestiaryDatabase database, BestiaryEntry entry) =>
			entry.Info.Add(new FlavorTextBestiaryInfoElement("Mods.ArcaneResonance.Starwell.Bestiary"));

		public override void ModifyNPCLoot(NPCLoot npcLoot) =>
			BossDrops.Register<StarwellBag, StarwellRelic>(npcLoot, new ParticipantMaterial(ModContent.ItemType<TideBladder>()));

		public override void BossLoot(ref int potionType) => potionType = ItemID.HealingPotion;

		public override void SendExtraAI(BinaryWriter writer)
		{
			writer.Write(mark.X);
			writer.Write(mark.Y);
			writer.Write((sbyte)side);
			writer.Write(returning);
		}

		public override void ReceiveExtraAI(BinaryReader reader)
		{
			mark = new Vector2(reader.ReadSingle(), reader.ReadSingle());
			side = reader.ReadSByte();
			returning = reader.ReadBoolean();
		}

		// Leave deliberately after a wipe. Do not select a player across the world.
		public override bool CheckActive() => false;

		private Player Target()
		{
			if ((uint)NPC.target < Main.maxPlayers && Main.player[NPC.target] is { active: true, dead: false } current &&
				current.WithinRange(NPC.Center, Leash))
				return current;
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return null;
			Player best = null;
			float distance = Leash * Leash;
			foreach (Player candidate in Main.ActivePlayers) {
				float d = candidate.DistanceSQ(NPC.Center);
				if (!candidate.dead && d < distance) {
					best = candidate;
					distance = d;
				}
			}
			if (best != null) {
				NPC.target = best.whoAmI;
				NPC.netUpdate = true;
			}
			return best;
		}

		private void Begin(Move move, Vector2 point)
		{
			NPC.ai[0] = (int)move;
			NPC.ai[1] = 0;
			mark = point;
			NPC.netUpdate = true;
		}

		public override void AI()
		{
			bool authority = Main.netMode != NetmodeID.MultiplayerClient;
			Player player = Target();
			if (player == null && State != Move.Leave) {
				if (!authority)
					return;
				ClearHazards();
				Begin(Move.Leave, default);
			}

			NPC.ai[1]++;
			int t = Age;
			switch (State) {
				case Move.Rise:
					Steer(player.Center - new Vector2(0, 218), 15f);
					if (authority && t >= 66) {
						NPC.ai[2] = NPC.life * 2 <= NPC.lifeMax ? 1 : 0;
						NPC.ai[3] = 0;
						NPC.velocity = Vector2.Zero;
						NPC.rotation = 0f;
						Begin(Move.Spill, player.Center);
						TrueNameNet.ReportMove(NPC, ScatterMove);
						for (int i = 0; i < DropCount; i++) {
							Vector2 end = Landing(mark, i, DropCount);
							Projectile.NewProjectile(NPC.GetSource_FromAI(), Mouth, Vector2.Zero, ModContent.ProjectileType<StarwellDew>(),
								0, 0f, Main.myPlayer, NPC.whoAmI, end.X, end.Y);
						}
					}
					break;
				case Move.Spill:
					NPC.velocity = Vector2.Zero;
					if (authority && t == GatherAt)
						TrueNameNet.ReportMove(NPC, DrinkMove);
					if (authority && t >= DrinkAt + 5) {
						Begin(Move.Aim, player.Center);
						TrueNameNet.ReportMove(NPC, FanMove);
					}
					break;
				case Move.Aim:
					NPC.velocity = Vector2.Zero;
					if (authority && t >= WarnTicks) {
						FireFan();
						Begin(Move.Bank, player.Center + new Vector2(side * 345, -46));
					}
					break;
				case Move.Bank:
					Steer(mark, 16f);
					if (authority && t >= 52) {
						Vector2 aim = (player.Center - NPC.Center).SafeNormalize(-side * Vector2.UnitX);
						NPC.velocity = Vector2.Zero;
						Begin(Move.Warn, aim);
						TrueNameNet.ReportMove(NPC, DiveMove);
					}
					break;
				case Move.Warn:
					NPC.velocity = Vector2.Zero;
					if (authority && t >= (Deep ? 30 : WarnTicks)) {
						NPC.velocity = mark * (Deep ? 19f : 16f);
						Begin(Move.Dive, mark);
					}
					break;
				case Move.Dive:
					if (authority && t >= (Deep ? 33 : 39)) {
						side = -side;
						if (Deep && !returning) {
							returning = true;
							Begin(Move.Bank, player.Center + new Vector2(side * 345, -78));
						}
						else {
							returning = false;
							Begin(Move.Rest, player.Center - new Vector2(0, 78));
						}
					}
					break;
				case Move.Rest:
					// Bank low for a melee opening between patterns.
					Steer(mark, 10f);
					if (authority && t >= 100)
						Begin(Move.Rise, default);
					break;
				case Move.Leave:
					NPC.velocity = Vector2.Lerp(NPC.velocity, -Vector2.UnitY * 13f, 0.1f);
					NPC.Opacity = Math.Max(0f, 1f - t / 60f);
					if (authority && t >= 60) {
						NPC.active = false;
						if (Main.netMode == NetmodeID.Server)
							NetMessage.SendData(MessageID.SyncNPC, number: NPC.whoAmI);
					}
					break;
			}
			NPC.rotation = MathHelper.Lerp(NPC.rotation, NPC.velocity.X * 0.014f, 0.13f);
			if (!Main.dedServ)
				Cues();
		}

		// At a standstill the ray is hovering just above the field. Its open mouth is dangerous;
		// the wing tips and the long tail, outside the body hitbox, are not.
		public override bool CanHitPlayer(Player target, ref int cooldownSlot) => State != Move.Leave && (State != Move.Rise || Age > 30);

		private void Steer(Vector2 point, float speed)
		{
			Vector2 d = point - NPC.Center;
			NPC.velocity = Vector2.Lerp(NPC.velocity, d.SafeNormalize(Vector2.Zero) * Math.Min(speed, d.Length() * 0.09f), 0.17f);
		}

		internal static Vector2 Landing(Vector2 center, int i, int count)
		{
			float lane = i - (count - 1) * 0.5f;
			// A planted lawn and a platform arena both provide a clear, reachable lower row.
			Vector2 pos = center + new Vector2(lane * 620f / count, (i % 3 == 1) ? -68f : -4f);
			for (int step = 0; step < 6 && Collision.SolidCollision(pos - new Vector2(10), 20, 20); step++)
				pos.Y -= 16;
			return pos;
		}

		internal void Drink()
		{
			NPC.ai[3]++;
			NPC.netUpdate = true;
		}

		internal Vector2 FanDirection(int i)
		{
			float step = Math.Min(0.35f, 2.45f / (FanCount - 1));
			float delta = step * (i - (FanCount - 1) * 0.5f);
			return (mark - Mouth).SafeNormalize(Vector2.UnitY).RotatedBy(delta);
		}

		private void FireFan()
		{
			int damage = NPC.GetAttackDamage_ForProjectiles(18f, 14f);
			for (int i = 0; i < FanCount; i++)
				Projectile.NewProjectile(NPC.GetSource_FromAI(), Mouth, FanDirection(i) * (Deep ? 8.5f : 7f),
					ModContent.ProjectileType<StarwellNeedle>(), damage, 0f, Main.myPlayer, NPC.whoAmI);
		}

		public override void OnKill()
		{
			ClearHazards();
			NPC.SetEventFlagCleared(ref BossVictories.DownedStarwellRay, -1);
		}

		private void ClearHazards()
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			foreach (Projectile p in Main.ActiveProjectiles)
				if (p.ai[0] == NPC.whoAmI && p.ModProjectile is StarwellDew or StarwellNeedle)
					p.Kill();
		}

		private void Cues()
		{
			Lighting.AddLight(NPC.Center, Sea.ToVector3() * 0.55f);
			if (Age == 1 && State == Move.Spill)
				SoundEngine.PlaySound(SoundID.Item21 with { Pitch = -0.3f, Volume = 0.7f }, Mouth);
			if (State == Move.Spill && Age == GatherAt)
				SoundEngine.PlaySound(SoundID.Item29 with { Volume = 0.7f }, Mouth);
			if (Age == 1 && State is Move.Warn or Move.Aim)
				SoundEngine.PlaySound(SoundID.Item15 with { Pitch = 0.37f, Volume = 0.55f }, Mouth);
			if (Age == 1 && State is Move.Bank or Move.Dive)
				SoundEngine.PlaySound(SoundID.Item72 with { Volume = 0.6f }, NPC.Center);
			if (State == Move.Spill && Age >= GatherAt - 18 && Age < DrinkAt) {
				var d = Main.rand.NextVector2Unit();
				FxParticles.Spawn(new FxParticle {
					Position = Mouth + d * 42f, Velocity = d * -2.6f, Scale = 0.24f, ScaleEnd = 0.05f,
					Color = Sea, Glow = true, Intensity = 0.55f, MaxLife = 16, Sprite = FxSprite.Spark, Layer = FxLayer.BehindNPCs
				});
			}
			if (State == Move.Dive)
				FxParticles.Burst(NPC.Center, 3, 1.8f, Sun, 0.27f, 14, intensity: 0.44f);
		}

		public override void HitEffect(NPC.HitInfo hit)
		{
			if (!Main.dedServ && NPC.life <= 0) {
				FxParticles.Burst(NPC.Center, 65, 5f, Sea, 0.41f, 50, intensity: 0.65f);
				FxParticles.Burst(NPC.Center, 34, 3f, Sky, 0.3f, 38, intensity: 0.6f);
			}
		}

		public override void FindFrame(int frameHeight)
		{
			NPC.frameCounter += State == Move.Dive ? 2 : State == Move.Spill ? 0.75 : 1;
			NPC.frame.Y = (int)(NPC.frameCounter / 5 % WingFrames) * frameHeight;
		}

		public override bool PreDraw(SpriteBatch sb, Vector2 screenPos, Color drawColor)
		{
			Texture2D body = TextureAssets.Npc[Type].Value;
			Texture2D membrane = ModContent.Request<Texture2D>("ArcaneResonance/Content/Visitors/Ray/StarwellMembrane").Value;
			Vector2 pos = NPC.Center - screenPos;
			Vector2 pivot = NPC.frame.Size() * 0.5f;
			Color light = Color.Lerp(drawColor, Color.White, 0.72f) * NPC.Opacity;
			float t = Main.GlobalTimeWrappedHourly;
			bool attacking = State is Move.Warn or Move.Dive or Move.Aim;
			float pulse = 0.5f + 0.5f * MathF.Sin(t * 7f);
			if (!NPC.IsABestiaryIconDummy) {
				if (State == Move.Aim)
					for (int i = 0; i < FanCount; i++)
						RayLight.Guide(sb, Mouth - screenPos, FanDirection(i), 342f, Age / (float)WarnTicks);
				if (State == Move.Warn)
					RayLight.Guide(sb, pos, mark, 624f, Age / (Deep ? 30f : WarnTicks), true);
				RayLight.Halo(sb, pos, attacking ? Sun : Sea, 2.4f, 0.16f * NPC.Opacity);
			}
			sb.Draw(membrane, pos, NPC.frame, light * (0.72f + pulse * 0.12f), NPC.rotation, pivot, NPC.scale, SpriteEffects.None, 0f);
			sb.Draw(body, pos, NPC.frame, light, NPC.rotation, pivot, NPC.scale, SpriteEffects.None, 0f);
			if (!NPC.IsABestiaryIconDummy) {
				Vector2 core = pos + new Vector2(-2f, -6f).RotatedBy(NPC.rotation) * NPC.scale;
				RayLight.Halo(sb, core, Deep ? Sun : Sea, 0.78f, 0.3f + pulse * 0.24f);
				if (State == Move.Spill && Age > GatherAt - 26) {
					float glow = Math.Min((Age - GatherAt + 26) / 26f, 1f);
					var mouth = ModContent.Request<Texture2D>("ArcaneResonance/Content/Visitors/Ray/StarwellMouth").Value;
					var jaw = mouth.Frame(1, 4, 0, Math.Min((int)(glow * 4f), 3));
					sb.Draw(mouth, Mouth - screenPos, jaw, light, NPC.rotation, jaw.Size() * 0.5f, NPC.scale, SpriteEffects.None, 0f);
					RayLight.Halo(sb, Mouth - screenPos, Sea, 1.5f, glow * 0.55f);
				}
				if (State is Move.Spill or Move.Aim) {
					for (int i = 0; i < Swallowed; i++)
						RayLight.Spark(sb, core + (i * MathHelper.TwoPi / Swallowed + t * 1.6f).ToRotationVector2() * 42, Sun, 0.42f);
				}
			}
			return false;
		}
	}
}
