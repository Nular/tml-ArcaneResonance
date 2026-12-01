using System;
using System.Collections.Generic;
using ArcaneResonance.Common;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Content.Ritual.Arcana.VeinChain;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.Requiem
{
	/// <summary>
	/// 安魂钟 sigil. Base effect = a requiem bell over the caster for 12 s (<see cref="RequiemBellProj"/>).
	/// Use rules, codex record and save live in <see cref="SigilItemBase"/>.
	/// </summary>
	public sealed class RequiemSigil : SigilItemBase
	{
		/// <summary>The sigil the debugger hands out: a core matching this world's Skeletron signature, seal form.</summary>
		public static SigilData Perfect =>
			new(ArcanaAspects.PerfectCore(NPCID.SkeletronHead, AspectRegistry.Life, AspectRegistry.Order), RiteForm.Seal, false);

		protected override string ArcanumId => R4aResearchIds.ArcanumRequiem;

		public override void SetStaticDefaults()
		{
			Mod.GetLocalization($"Items.{Name}.CoreLine", () => "Core: {0}");
			Mod.GetLocalization($"Items.{Name}.ResidualLine", () => "Residual sigil: no counter effect");
		}

		public override void SetDefaults()
		{
			base.SetDefaults();
			Item.damage = 40;
			Item.knockBack = 3f;
			Item.shoot = ModContent.ProjectileType<RequiemBellProj>();
			Item.UseSound = SoundID.Item35 with { Pitch = -0.5f };
		}

		protected override void SpawnBase(Player player, EntitySource_ItemUse_WithAmmo source, int type, int damage, float knockback) =>
			Projectile.NewProjectile(source, player.Center, Vector2.Zero, type, damage, knockback, player.whoAmI);
	}

	/// <summary>
	/// 安魂钟 base effect (chosen-design 5.3): a bell hangs over the caster and follows them for 12 s. Radius 30 tiles:
	///   the bell tolls 3 times (0 s, 4 s, 8 s); each toll hits every enemy inside once with the sigil's damage, undead x1.5;
	///   while it rings, undead enemies inside take +15% damage and other enemies move 30% slower (<see cref="RequiemAuraNPC"/>,
	///   every side the same; bosses and boss parts are left out so this never stacks with a counter);
	///   all damage to a boss group stays within 6% of its max life (<see cref="ArcanaBossCap"/>).
	/// Owner's client decides the toll hits (client-authoritative). Drawn behind NPCs, lines only, no filled area (chosen-design 6.3);
	/// the circle and its particles follow the caster (FxParticle.Follow, M1-8).
	/// </summary>
	public sealed class RequiemBellProj : ModProjectile
	{
		public const int Duration = 12 * 60;
		public const int TollEvery = 4 * 60;
		public const float Radius = 30 * 16f;
		public const float UndeadTollBonus = 1.5f;
		private const int FadeTicks = 30;
		private const int ShockTicks = 45;
		private static readonly Vector2 BellOffset = new(0f, -96f);

		private readonly ArcanaBossCap cap = new();

		private static readonly MagicCircle Aura = new MagicCircle()
			.Ring(Radius, 2.5f)
			.Ticks(96, Radius - 16f, Radius - 4f, 1.2f, spin: 0.03f)
			.Runes(16, Radius - 34f, 1.2f, spin: -0.05f)
			.Ring(Radius - 52f, 1.5f, alpha: 0.7f)
			.Polygon(8, Radius - 56f, 1.5f, spin: 0.04f, alpha: 0.6f)
			.Star(8, 3, Radius - 60f, 1.2f, spin: -0.03f, alpha: 0.45f)
			.Ring(150f, 2f, alpha: 0.8f)
			.Polygon(4, 140f, 1.5f, spin: 0.1f, alpha: 0.7f)
			.Polygon(4, 140f, 1.5f, spin: 0.1f, phase: MathHelper.PiOver4, alpha: 0.5f);

		private static readonly MagicCircle BellRing = new MagicCircle()
			.Ring(46f, 2f)
			.Runes(6, 36f, 0.8f, spin: 0.4f)
			.Ticks(24, 48f, 54f, 1f, spin: -0.3f, alpha: 0.7f);

		public override void SetDefaults()
		{
			Projectile.width = 32;
			Projectile.height = 36;
			Projectile.friendly = false; // tolls strike by hand, through the cap
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = Duration;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.hide = true;
		}

		private int Age => Duration - Projectile.timeLeft;

		private float Fade => Math.Clamp(MathF.Min(Age / (float)FadeTicks, Projectile.timeLeft / (float)FadeTicks), 0f, 1f);

		private static Color LifeC => AspectRegistry.Get(AspectRegistry.Life).Color;

		private static Color Gold => Color.Lerp(LifeC, new Color(255, 230, 160), 0.6f);

		/// <summary>Where the aura is centred: the caster (the bell hangs over them).</summary>
		public Vector2 AuraCenter => Main.player[Projectile.owner].MountedCenter;

		public static bool Inside(Projectile p, Vector2 worldPos) =>
			Vector2.DistanceSquared(Main.player[p.owner].MountedCenter, worldPos) <= Radius * Radius;

		public override void AI()
		{
			Player owner = Main.player[Projectile.owner];
			if (!owner.active || owner.dead) {
				Projectile.Kill();
				return;
			}
			Projectile.velocity = Vector2.Zero;
			Projectile.Center = owner.MountedCenter + BellOffset;
			// Life is a glowing aspect: a soft gold light at the bell.
			Lighting.AddLight(Projectile.Center, Gold.ToVector3() * 0.6f * Fade);
			int phase = Age % TollEvery;
			if (phase == 0 && Age < Duration - FadeTicks) {
				if (Projectile.owner == Main.myPlayer)
					Toll(owner);
				if (!Main.dedServ)
					TollFx(owner);
			}
			if (!Main.dedServ)
				AmbientFx(owner);
		}

		private void Toll(Player owner)
		{
			foreach (NPC n in Main.ActiveNPCs) {
				if (!ArcanaBossCap.Target(n) || !Inside(Projectile, n.Center))
					continue;
				int dmg = RequiemAuraNPC.IsUndead(n) ? (int)(Projectile.damage * UndeadTollBonus) : Projectile.damage;
				cap.Strike(n, dmg, Math.Sign(n.Center.X - owner.Center.X), Projectile.DamageType);
			}
		}

		private void TollFx(Player owner)
		{
			SoundEngine.PlaySound(SoundID.Item35 with { Pitch = -0.7f, Volume = 0.9f }, Projectile.Center);
			float k = FxSafety.Intensity(Projectile.owner, AuraCenter, Radius);
			float budget = FxSafety.ParticleScale(Projectile.owner);
			int n = (int)(FxQuality.Particles(72) * budget);
			byte follow = FxParticles.FollowPlayer(Projectile.owner);
			for (int i = 0; i < n; i++) {
				float a = MathHelper.TwoPi * i / Math.Max(1, n) + Main.rand.NextFloat(0.05f);
				// A ring of motes racing out from the bell to the rim; they move with the caster.
				FxParticles.Spawn(new FxParticle {
					Position = Projectile.Center + a.ToRotationVector2() * 30f,
					Velocity = a.ToRotationVector2() * Main.rand.NextFloat(7f, 10f),
					Drag = 0.985f,
					Scale = 0.35f,
					ScaleEnd = 0.05f,
					Color = i % 4 == 0 ? Color.White : Gold,
					Glow = true,
					MaxLife = 50,
					Motion = FxMotion.Drift,
					Sprite = i % 2 == 0 ? FxSprite.Spark : FxSprite.Glow,
					Layer = FxLayer.BehindNPCs,
					Follow = follow,
					Intensity = k,
				});
			}
		}

		private void AmbientFx(Player owner)
		{
			// Motes orbiting the bell, following the caster; low rate, short life.
			float budget = FxSafety.ParticleScale(Projectile.owner) * Fade;
			if (Main.rand.NextFloat() >= FxQuality.Particles(4) / 4f * budget * 0.5f)
				return;
			FxParticles.Spawn(new FxParticle {
				Position = Projectile.Center,
				Anchor = Projectile.Center,
				Angle = Main.rand.NextFloat(MathHelper.TwoPi),
				Radius = 40f,
				RadiusSpeed = -0.3f,
				AngularSpeed = 0.06f,
				Squash = new Vector2(1f, 0.35f),
				Scale = 0.25f,
				ScaleEnd = 0f,
				Color = Gold,
				Glow = true,
				MaxLife = 45,
				Motion = FxMotion.Orbit,
				Layer = FxLayer.BehindNPCs,
				Follow = FxParticles.FollowPlayer(Projectile.owner),
				Intensity = FxSafety.Intensity(Projectile.owner, Projectile.Center, 60f),
			});
		}

		public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI)
		{
			behindNPCs.Add(index);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			if (!FxPrim.Ready)
				return false;
			float time = Age / 60f;
			Vector2 c = AuraCenter;
			Vector2 bell = Projectile.Center;
			float k = FxSafety.Intensity(Projectile.owner, c, Radius) * Fade;
			float progress = Math.Clamp(Age / 40f, 0f, 1f);
			int phase = Age % TollEvery;
			float shock = phase / (float)ShockTicks;
			// Layers sum to <= 1.0 of k: aura lines 0.25 + bell ring 0.25 + toll shock 0.3 + runes 0.1 + bell glow 0.1.
			Color aura = FxColor.Glow(Gold, k * 0.25f);
			Color ring = FxColor.Glow(Color.Lerp(Gold, Color.White, 0.3f), k * 0.25f);

			FxDraw.BeginPrimsInProjectileDraw();
			{
				Aura.DrawLines(c, time, 1f, progress, aura, Vector2.One);
				BellRing.DrawLines(bell, time, 1f, progress, ring, Vector2.One);
				if (shock < 1f) {
					// Three sound waves leaving the bell, the first one reaching the rim.
					for (int w = 0; w < 3; w++) {
						float t = shock - w * 0.12f;
						if (t <= 0f || t >= 1f)
							continue;
						float r = 30f + (Radius - 30f) * t;
						Color wave = FxColor.Glow(w == 0 ? Color.White : Gold, k * 0.3f * (1f - t) / (1f + w));
						FxShapes.Ellipse(c, r, Vector2.One, 4f * (1f - t) + 1f, wave);
					}
				}
				// Thin rays from the bell down to the circle's rim: a hanging-cage look, slowly turning.
				const int rays = 8;
				for (int s = 0; s < rays; s++) {
					float a = MathHelper.TwoPi * s / rays + time * 0.15f;
					Vector2 rim = c + a.ToRotationVector2() * (Radius - 56f);
					FxPrim.Line(bell, rim, 1.2f, FxColor.Glow(Gold, k * 0.12f), Color.Transparent);
				}
			}
			FxDraw.EndPrimsInProjectileDraw();

			SpriteBatch sb = Main.spriteBatch;
			Aura.DrawRunes(sb, c, time, 1f, progress, FxColor.Glow(LifeC, k * 0.1f), Vector2.One);
			BellRing.DrawRunes(sb, bell, time, 1f, progress, FxColor.Glow(Gold, k * 0.1f), Vector2.One);
			// The bell: lit by the world (bronze), a soft gold glow behind it, swinging harder right after each toll.
			float swing = MathF.Sin(Age * 0.15f) * (0.08f + 0.3f * MathF.Max(0f, 1f - phase / 60f));
			sb.Draw(FxTextures.Glow, bell - Main.screenPosition, null, FxColor.Glow(Gold, k * 0.1f), 0f, FxTextures.Glow.Size() / 2f, 1.6f, SpriteEffects.None, 0f);
			Texture2D tex = Terraria.GameContent.TextureAssets.Projectile[Type].Value;
			Vector2 pivot = new(tex.Width / 2f, 2f);
			sb.Draw(tex, bell - new Vector2(0f, tex.Height / 2f - 2f) - Main.screenPosition, null, FxColor.Lit(Color.White, bell, Fade), swing, pivot, 1f, SpriteEffects.None, 0f);
			return false;
		}
	}

	/// <summary>
	/// Aura of <see cref="RequiemBellProj"/>. Runs on every side (the bell is synced and follows its owner, so every side sees
	/// the same circle). Not on bosses or boss parts (never stacks with a counter), not on town NPCs or critters.
	///   undead inside: +15% damage taken (the side that computes the hit);
	///   others inside: movement x0.7 (position pulled back by part of the velocity, the AI's own velocity is untouched).
	/// </summary>
	public sealed class RequiemAuraNPC : GlobalNPC
	{
		public const float UndeadTaken = 0.15f;
		public const float SlowScale = 0.7f;

		private static readonly List<Projectile> bells = new();
		private static uint bellsTick = uint.MaxValue;

		private static readonly HashSet<int> extraUndead = new() {
			NPCID.Ghost, NPCID.Wraith, NPCID.CursedSkull, NPCID.GiantCursedSkull, NPCID.DungeonSpirit, NPCID.Poltergeist,
			NPCID.DarkCaster, NPCID.Tim, NPCID.Mummy, NPCID.DarkMummy, NPCID.LightMummy, NPCID.BloodMummy, NPCID.Vampire,
			NPCID.VampireBat, NPCID.Reaper, NPCID.Eyezor, NPCID.Frankenstein, NPCID.Necromancer, NPCID.NecromancerArmored,
			NPCID.RaggedCaster, NPCID.RaggedCasterOpenCoat, NPCID.DiabolistRed, NPCID.DiabolistWhite,
		};

		/// <summary>Skeletons and zombies (vanilla sets) plus ghosts, mummies and dungeon casters.</summary>
		public static bool IsUndead(NPC npc) =>
			NPCID.Sets.Skeletons[npc.type] || NPCID.Sets.Zombies[npc.type] || extraUndead.Contains(npc.type);

		private static List<Projectile> Bells()
		{
			if (bellsTick != Main.GameUpdateCount) {
				bellsTick = Main.GameUpdateCount;
				bells.Clear();
				int type = ModContent.ProjectileType<RequiemBellProj>();
				foreach (Projectile p in Main.ActiveProjectiles)
					if (p.type == type)
						bells.Add(p);
			}
			return bells;
		}

		private static bool Affected(NPC npc)
		{
			if (!ArcanaBossCap.Target(npc) || BossFight.Counts(npc) || npc.type == NPCID.SkeletronHand)
				return false;
			return npc.realLife < 0 || npc.realLife >= Main.maxNPCs || !BossFight.Counts(Main.npc[npc.realLife]);
		}

		private static bool InAny(NPC npc)
		{
			foreach (Projectile p in Bells())
				if (RequiemBellProj.Inside(p, npc.Center))
					return true;
			return false;
		}

		public override void PostAI(NPC npc)
		{
			if (Bells().Count == 0 || IsUndead(npc) || !Affected(npc) || !InAny(npc))
				return;
			npc.position -= npc.velocity * (1f - SlowScale);
		}

		public override void ModifyIncomingHit(NPC npc, ref NPC.HitModifiers modifiers)
		{
			if (Bells().Count > 0 && IsUndead(npc) && Affected(npc) && InAny(npc))
				modifiers.FinalDamage *= 1f + UndeadTaken;
		}
	}
}
