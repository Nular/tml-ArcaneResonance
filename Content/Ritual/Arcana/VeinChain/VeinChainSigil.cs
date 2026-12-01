using System;
using System.Collections.Generic;
using System.IO;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.VeinChain
{
	/// <summary>
	/// 脉锁链 sigil. Base effect = a vein chain thrown toward the cursor (<see cref="VeinChainProj"/>).
	/// Use rules, codex record and save live in <see cref="SigilItemBase"/>.
	/// </summary>
	public sealed class VeinChainSigil : SigilItemBase
	{
		/// <summary>The sigil the debugger hands out: a core matching this world's Eater of Worlds signature, seal form.</summary>
		public static SigilData Perfect =>
			new(ArcanaAspects.PerfectCore(NPCID.EaterofWorldsHead, AspectRegistry.Void, AspectRegistry.Earth), RiteForm.Seal, false);

		protected override string ArcanumId => R4aResearchIds.ArcanumVeinChain;

		public override void SetStaticDefaults()
		{
			Mod.GetLocalization($"Items.{Name}.CoreLine", () => "Core: {0}");
			Mod.GetLocalization($"Items.{Name}.ResidualLine", () => "Residual sigil: no counter effect");
		}

		public override void SetDefaults()
		{
			base.SetDefaults();
			Item.damage = 24;
			Item.knockBack = 0f;
			Item.shoot = ModContent.ProjectileType<VeinChainProj>();
			Item.shootSpeed = VeinChainProj.ThrowSpeed;
			Item.UseSound = SoundID.Item8;
		}

		protected override void SpawnBase(Player player, EntitySource_ItemUse_WithAmmo source, int type, int damage, float knockback)
		{
			Vector2 dir = (Main.MouseWorld - player.Center).SafeNormalize(Vector2.UnitX * player.direction);
			Projectile.NewProjectile(source, player.Center, dir * VeinChainProj.ThrowSpeed, type, damage, knockback, player.whoAmI);
		}
	}

	/// <summary>
	/// 脉锁链 base effect (chosen-design 5.3): a chain head flies toward the cursor; the first enemy it touches is linked, then
	/// the chain jumps to the nearest enemy every 3 ticks: up to 6 enemies, and any number of Eater of Worlds segments
	/// (shortcut: 80, more than a full worm). The chain holds 8 s:
	///   every 0.5 s each linked enemy takes the sigil's damage;
	///   15% of any hit the owner lands on a linked enemy passes to its neighbours on the chain (<see cref="VeinChainPlayer"/>);
	///   all damage to a boss group stays within 6% of its max life (<see cref="ArcanaBossCap"/>).
	/// Owner's client decides links and hits (hits are client-authoritative); links are synced with the projectile.
	/// Drawn behind NPCs, lines only (chosen-design 6.3); no world particles on the moving enemies (M1-2).
	/// </summary>
	public sealed class VeinChainProj : ModProjectile
	{
		public const float ThrowSpeed = 18f;
		public const int SeekTicks = 40;
		public const int HoldTicks = 8 * 60;
		public const int LinkEvery = 3;
		public const int PulseEvery = 30;
		public const int MaxLinks = 6;
		public const int MaxEowLinks = 80;
		public const float LinkRange = 22 * 16f;
		public const float EowLinkRange = 10 * 16f;
		public const float SharePart = 0.15f;
		private const int CastCircleTicks = 50;

		private readonly List<int> links = new();
		private int heldFor = -1;
		private int age;
		public readonly ArcanaBossCap Cap = new();

		private static readonly MagicCircle LinkCircle = new MagicCircle()
			.Ring(28f, 2f)
			.Polygon(6, 24f, 1.5f, spin: 0.4f, alpha: 0.8f)
			.Ticks(12, 30f, 34f, 1.2f, spin: -0.3f, alpha: 0.7f);

		private static readonly MagicCircle CastCircle = new MagicCircle()
			.Ring(70f, 2.5f)
			.Ticks(36, 62f, 68f, 1.2f, spin: 0.2f)
			.Runes(6, 50f, 0.9f, spin: -0.25f)
			.Polygon(4, 40f, 2f, spin: 0.5f)
			.Polygon(4, 40f, 2f, spin: 0.5f, phase: MathHelper.PiOver4, alpha: 0.6f)
			.Ring(22f, 2f);

		public IReadOnlyList<int> Links => links;

		public override string Texture => "ArcaneResonance/Content/Ritual/Arcana/VeinChain/VeinChainLink";

		public override void SetDefaults()
		{
			Projectile.width = 20;
			Projectile.height = 20;
			Projectile.friendly = false; // damage goes through the cap by hand, never by contact
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			// Long enough on every side: vanilla does not sync timeLeft, so the owner ends the chain with an explicit Kill (synced).
			Projectile.timeLeft = SeekTicks + HoldTicks + 60;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.hide = true;
		}

		private static Color VoidC => AspectRegistry.Get(AspectRegistry.Void).Color;

		private static Color EarthC => AspectRegistry.Get(AspectRegistry.Earth).Color;

		private bool Mine => Projectile.owner == Main.myPlayer;

		public override void AI()
		{
			Player owner = Main.player[Projectile.owner];
			if (!owner.active || owner.dead) {
				Projectile.Kill();
				return;
			}
			age++;
			if (age == 1 && !Main.dedServ)
				CastFx(owner);
			links.RemoveAll(i => !Main.npc[i].active || Main.npc[i].life <= 0);

			if (links.Count == 0) {
				if (heldFor >= 0) {
					Projectile.Kill(); // everything on the chain died
					return;
				}
				if (Mine) {
					if (age > SeekTicks) {
						Projectile.Kill(); // missed
						return;
					}
					Seek();
				}
				return;
			}

			heldFor++;
			Projectile.velocity = Vector2.Zero;
			Projectile.Center = Main.npc[links[0]].Center;
			Lighting.AddLight(Projectile.Center, VoidC.ToVector3() * 0.3f);
			if (!Mine)
				return;
			if (heldFor >= HoldTicks) {
				Projectile.Kill();
				return;
			}
			if (heldFor % LinkEvery == 0 && TryLinkNext())
				Projectile.netUpdate = true;
			if (heldFor % PulseEvery == PulseEvery - 1)
				Pulse(owner);
		}

		private void Seek()
		{
			Rectangle box = Projectile.Hitbox;
			box.Inflate(12, 12);
			foreach (NPC n in Main.ActiveNPCs) {
				if (!ArcanaBossCap.Target(n) || !n.Hitbox.Intersects(box))
					continue;
				AddLink(n);
				Projectile.netUpdate = true;
				return;
			}
		}

		private void AddLink(NPC n)
		{
			links.Add(n.whoAmI);
			if (!Main.dedServ)
				SoundEngine.PlaySound(SoundID.NPCHit4 with { Pitch = 0.5f, Volume = 0.35f, MaxInstances = 3 }, n.Center);
		}

		private bool TryLinkNext()
		{
			int eow = 0;
			foreach (int i in links)
				if (EowChainSync.IsSegment(Main.npc[i].type))
					eow++;
			int other = links.Count - eow;
			Vector2 from = Main.npc[links[^1]].Center;
			bool lastIsEow = EowChainSync.IsSegment(Main.npc[links[^1]].type);
			NPC best = null;
			float bestD = float.MaxValue;
			// Thread along the worm first: the nearest unlinked segment close to the last one.
			if (lastIsEow && eow < MaxEowLinks)
				best = Nearest(from, EowLinkRange, n => EowChainSync.IsSegment(n.type), ref bestD);
			best ??= Nearest(from, LinkRange, n => EowChainSync.IsSegment(n.type) ? eow < MaxEowLinks : other < MaxLinks, ref bestD);
			if (best == null)
				return false;
			AddLink(best);
			return true;
		}

		private NPC Nearest(Vector2 from, float range, Func<NPC, bool> ok, ref float bestD)
		{
			NPC best = null;
			float r2 = range * range;
			foreach (NPC n in Main.ActiveNPCs) {
				if (!ArcanaBossCap.Target(n) || links.Contains(n.whoAmI) || !ok(n))
					continue;
				float d = Vector2.DistanceSquared(from, n.Center);
				if (d < r2 && d < bestD) {
					bestD = d;
					best = n;
				}
			}
			return best;
		}

		private void Pulse(Player owner)
		{
			foreach (int i in links) {
				NPC n = Main.npc[i];
				Cap.Strike(n, Projectile.damage, Math.Sign(n.Center.X - owner.Center.X), Projectile.DamageType);
			}
			SoundEngine.PlaySound(SoundID.Item9 with { Pitch = -0.4f, Volume = 0.35f }, Projectile.Center);
		}

		/// <summary>Owner's client: 15% of a hit on a linked enemy goes to its chain neighbours (within the same cap).</summary>
		public void Share(NPC target, int damageDone)
		{
			int idx = links.IndexOf(target.whoAmI);
			if (idx < 0 || damageDone <= 0)
				return;
			int part = Math.Max(1, (int)(damageDone * SharePart));
			for (int d = -1; d <= 1; d += 2) {
				int j = idx + d;
				if (j >= 0 && j < links.Count)
					Cap.Strike(Main.npc[links[j]], part, Math.Sign(Main.npc[links[j]].Center.X - target.Center.X), Projectile.DamageType);
			}
		}

		public override void SendExtraAI(BinaryWriter writer)
		{
			writer.Write((short)heldFor);
			writer.Write((byte)links.Count);
			foreach (int i in links)
				writer.Write((byte)i);
		}

		public override void ReceiveExtraAI(BinaryReader reader)
		{
			heldFor = reader.ReadInt16();
			int n = reader.ReadByte();
			links.Clear();
			for (int k = 0; k < n; k++) {
				int i = reader.ReadByte();
				if (i < Main.maxNPCs)
					links.Add(i);
			}
		}

		public override void OnKill(int timeLeft)
		{
			if (Main.dedServ || heldFor >= 0)
				return;
			// Missed: the chain head crumbles where it stopped (a fixed point, so world particles are fine).
			FxParticles.Burst(Projectile.Center, 18, 3f, Color.Lerp(VoidC, EarthC, 0.4f), 0.3f, 22, glow: true, FxLayer.BehindNPCs,
				FxSafety.Intensity(Projectile.owner, Projectile.Center, 40f));
		}

		/// <summary>Sparks spiral in to the caster's hand; they follow the caster (FxParticle.Follow, M1-8).</summary>
		private void CastFx(Player owner)
		{
			float budget = FxSafety.ParticleScale(Projectile.owner);
			int n = (int)(FxQuality.Particles(36) * budget);
			float k = FxSafety.Intensity(Projectile.owner, owner.Center, 80f);
			for (int i = 0; i < n; i++) {
				float a = MathHelper.TwoPi * i / Math.Max(1, n);
				FxParticles.Spawn(new FxParticle {
					Position = owner.Center + a.ToRotationVector2() * 70f,
					Anchor = owner.Center,
					Angle = a,
					Radius = 70f,
					RadiusSpeed = 1.6f,
					AngularSpeed = 0.12f,
					Scale = 0.35f,
					ScaleEnd = 0.1f,
					Color = i % 3 == 0 ? EarthC : VoidC,
					Glow = true,
					MaxLife = 40,
					Motion = FxMotion.Orbit,
					Sprite = i % 2 == 0 ? FxSprite.Spark : FxSprite.Glow,
					Layer = FxLayer.BehindNPCs,
					Follow = FxParticles.FollowPlayer(Projectile.owner),
					Intensity = k,
				});
			}
		}

		public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI)
		{
			behindNPCs.Add(index);
		}

		// Static buffer: no allocation per frame (M1 review 5.3).
		private static readonly List<Vector2> points = new();

		public override bool PreDraw(ref Color lightColor)
		{
			if (!FxPrim.Ready)
				return false;
			Player owner = Main.player[Projectile.owner];
			float time = Main.GlobalTimeWrappedHourly;
			points.Clear();
			points.Add(owner.MountedCenter);
			if (links.Count == 0)
				points.Add(Projectile.Center);
			foreach (int i in links)
				points.Add(Main.npc[i].Center);
			float fade = heldFor < 0 ? 1f : Math.Clamp((HoldTicks - heldFor) / 30f, 0f, 1f);
			float k = FxSafety.Intensity(Projectile.owner, Projectile.Center, 200f) * fade;
			// Layers sum to <= 1.0 of k: core 0.35 + halo 0.12 + beads 0.25 + link circles 0.2 + chain sprites (lit-like 0.08).
			Color core = FxColor.Glow(Color.Lerp(VoidC, Color.White, 0.2f), k * 0.35f);
			Color halo = FxColor.Glow(VoidC, k * 0.12f);
			Color bead = FxColor.Glow(Color.Lerp(EarthC, Color.White, 0.4f), k * 0.25f);
			Color ring = FxColor.Glow(Color.Lerp(VoidC, EarthC, 0.3f), k * 0.2f);
			int beads = Math.Max(1, FxQuality.Particles(3));
			float pulseT = heldFor < 0 ? 1f : (heldFor % PulseEvery) / 12f;

			FxDraw.BeginPrimsInProjectileDraw();
			{
				for (int s = 0; s + 1 < points.Count; s++) {
					Vector2 a = points[s], b = points[s + 1];
					FxPrim.Line(a, b, 7f, halo, halo);
					FxPrim.Line(a, b, 2.2f, core, core);
					for (int q = 0; q < beads; q++) {
						float t = (time * 1.4f + s * 0.27f + q / (float)beads) % 1f;
						Vector2 p0 = Vector2.Lerp(a, b, t), p1 = Vector2.Lerp(a, b, MathF.Min(1f, t + 0.08f));
						FxPrim.Line(p0, p1, 3.5f, Color.Transparent, bead);
					}
				}
				foreach (int i in links) {
					NPC n = Main.npc[i];
					float r = MathF.Max(n.width, n.height) * 0.6f + 10f;
					LinkCircle.DrawLines(n.Center, time, r / 30f, 1f, ring, Vector2.One);
					if (pulseT < 1f)
						FxShapes.Ellipse(n.Center, r * (1f + pulseT * 0.8f), Vector2.One, 3f * (1f - pulseT) + 0.5f, FxColor.Glow(Color.White, k * 0.2f * (1f - pulseT)));
				}
				if (age < CastCircleTicks) {
					float p = age / (float)CastCircleTicks;
					CastCircle.DrawLines(owner.MountedCenter, time, 1f, MathF.Min(1f, p * 2f), FxColor.Glow(VoidC, k * 0.4f * (1f - p * p)), Vector2.One);
				}
			}
			FxDraw.EndPrimsInProjectileDraw();

			SpriteBatch sb = Main.spriteBatch;
			Texture2D tex = Terraria.GameContent.TextureAssets.Projectile[Type].Value;
			Color chain = FxColor.Glow(Color.Lerp(VoidC, EarthC, 0.5f), k * 0.08f) * 1f;
			Color litChain = Color.Lerp(Color.Gray, EarthC, 0.3f);
			for (int s = 0; s + 1 < points.Count; s++) {
				Vector2 a = points[s], b = points[s + 1];
				Vector2 d = b - a;
				float len = d.Length();
				if (len < 1f)
					continue;
				float rot = d.ToRotation() + MathHelper.PiOver2;
				int steps = Math.Min(60, (int)(len / 12f));
				for (int q = 0; q < steps; q++) {
					Vector2 p = Vector2.Lerp(a, b, (q + 0.5f) / steps);
					// Iron links lit by the world, with a faint void glow on top.
					sb.Draw(tex, p - Main.screenPosition, null, FxColor.Lit(litChain, p, 0.8f * fade), rot + (q % 2) * 0.2f, tex.Size() / 2f, 0.9f, SpriteEffects.None, 0f);
					sb.Draw(tex, p - Main.screenPosition, null, chain, rot + (q % 2) * 0.2f, tex.Size() / 2f, 1f, SpriteEffects.None, 0f);
				}
			}
			if (links.Count == 0)
				sb.Draw(FxTextures.Runes, Projectile.Center - Main.screenPosition, FxTextures.RuneFrame(4), FxColor.Glow(VoidC, k * 0.5f),
					time * 6f, new Vector2(FxTextures.RuneSize / 2f), 1.2f, SpriteEffects.None, 0f);
			if (age < CastCircleTicks)
				CastCircle.DrawRunes(sb, owner.MountedCenter, time, 1f, MathF.Min(1f, age / (float)CastCircleTicks * 2f), FxColor.Glow(EarthC, k * 0.2f), Vector2.One);
			return false;
		}
	}

	/// <summary>Owner's client: hits the owner lands on a chained enemy share 15% along the chain (<see cref="VeinChainProj.Share"/>).</summary>
	public sealed class VeinChainPlayer : ModPlayer
	{
		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			if (Player.whoAmI != Main.myPlayer)
				return;
			int type = ModContent.ProjectileType<VeinChainProj>();
			foreach (Projectile p in Main.ActiveProjectiles)
				if (p.type == type && p.owner == Player.whoAmI && p.ModProjectile is VeinChainProj chain)
					chain.Share(target, damageDone);
		}
	}
}
