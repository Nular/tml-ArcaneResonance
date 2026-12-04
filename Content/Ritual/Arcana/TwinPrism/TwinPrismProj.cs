using System;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Content.Ritual.Arcana.VeinChain;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.TwinPrism
{
	/// <summary>
	/// 双镜棱光 base effect (chosen-design 5.3): for 16 s two prisms float in front of the caster, on the cursor's side, and every 40 ticks each throws a light bolt at the
	/// nearest enemy within 36 tiles (<see cref="PrismBoltProj"/>, 30 base damage). The prisms are also what the counter works on: where one touches a laser
	/// of the laser eye, <see cref="PrismLaserGlobal"/> turns it back (server side; the prisms' places are computed from this projectile's synced state, <see cref="PrismPos"/>).
	/// Who counts: the owner's client (the bolts and their hits are client-authoritative; one 6% budget per boss for the whole cast, one <see cref="ArcanaBossCap"/> per
	/// director, bolts and turned lasers together); the server and single player read the prism places for the refraction. Timers run on the tick; Draw only reads.
	/// M5 S4 (M3 t7-fix): the budget belongs to the director that made the bolt (its whoAmI is the bolt's ai[1]); two casts overlapping each keep their own 6%. A turned laser goes
	/// to the owner's newest living director (<see cref="CapOfNewest"/>).
	/// shortcut: a turned laser whose director has already ended gets a fresh budget of its own (the server judged it against a live prism, the owner's client may see it a moment later).
	/// </summary>
	public sealed class TwinPrismProj : ModProjectile
	{
		public const int Duration = 16 * 60;
		public const int BoltDamage = 30;
		public const int BoltEvery = 40;
		public const float BoltRange = 36 * 16f;
		/// <summary>Distance of the prisms from the caster, the angle between each prism and the cursor direction, and a prism's reach for a laser (pixels / radians).</summary>
		public const float Radius = 56f;
		public const float Spread = 0.42f;
		public const float HitRadius = 30f;
		private const int FadeTicks = 30;

		/// <summary>The 6% budgets of the living casts (owner's client), by director whoAmI. A bolt takes its cast's budget at its spawn and keeps it, so it still counts after the director is gone.</summary>
		private static readonly System.Collections.Generic.Dictionary<int, ArcanaBossCap> caps = new();

		private ArcanaBossCap cap;

		internal static ArcanaBossCap CapOf(int director) => caps.TryGetValue(director, out ArcanaBossCap c) ? c : null;

		/// <summary>The budget of the owner's newest living cast (the one with the most time left), or null.</summary>
		internal static ArcanaBossCap CapOfNewest(int owner)
		{
			int type = ModContent.ProjectileType<TwinPrismProj>();
			Projectile best = null;
			foreach (Projectile p in Main.ActiveProjectiles)
				if (p.type == type && p.owner == owner && (best == null || p.timeLeft > best.timeLeft))
					best = p;
			return best == null ? null : CapOf(best.whoAmI);
		}

		public override string LocalizationCategory => "M3ArcanaTwinPrism.Projectiles";

		public override void SetDefaults()
		{
			Projectile.width = 24;
			Projectile.height = 24;
			Projectile.friendly = false; // no contact damage; the damage field is only the bolts' damage
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = Duration;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.hide = true; // drawn through DrawBehind
		}

		private float Age => Duration - Projectile.timeLeft;

		private float Fade => Math.Clamp(MathF.Min(Age / FadeTicks, Projectile.timeLeft / (float)FadeTicks), 0f, 1f);

		/// <summary>Where prism 0 or 1 of this director is, from its synced centre and facing and the tick age. Every side computes the same place.</summary>
		public static Vector2 PrismPos(Projectile director, int index)
		{
			float age = Duration - director.timeLeft;
			float a = director.ai[0] + (index == 0 ? -Spread : Spread) + 0.06f * MathF.Sin(age * 0.07f + index * 3f);
			float r = Radius + 3f * MathF.Sin(age * 0.09f + index * 1.7f);
			return director.Center + a.ToRotationVector2() * r;
		}

		public override void OnSpawn(IEntitySource source)
		{
			if (Projectile.owner == Main.myPlayer)
				caps[Projectile.whoAmI] = cap = new ArcanaBossCap();
		}

		public override void OnKill(int timeLeft)
		{
			if (cap != null && caps.TryGetValue(Projectile.whoAmI, out ArcanaBossCap c) && c == cap)
				caps.Remove(Projectile.whoAmI);
		}

		public override void AI()
		{
			Player owner = Main.player[Projectile.owner];
			if (!owner.active || owner.dead) {
				Projectile.Kill();
				return;
			}
			Projectile.Center = owner.Center;
			if (Projectile.owner == Main.myPlayer) {
				// The facing follows the cursor smoothly; the net copy (ai[1]) is only pushed when it moved enough (as the mirror veil).
				float want = (Main.MouseWorld - owner.Center).ToRotation();
				float next = Utils.AngleLerp(Projectile.ai[0], want, 0.15f);
				if (Math.Abs(MathHelper.WrapAngle(next - Projectile.ai[1])) > 0.2f) {
					Projectile.ai[1] = next;
					Projectile.netUpdate = true;
				}
				Projectile.ai[0] = next;
				ThrowBolts();
			}
			Color light = Spectrum(Age / 60f * 0.4f);
			for (int i = 0; i < 2; i++)
				Lighting.AddLight(PrismPos(Projectile, i), light.ToVector3() * 0.5f * Fade);
			if (!Main.dedServ)
				AmbientFx();
		}

		/// <summary>Owner's client: every <see cref="BoltEvery"/> ticks one of the prisms (they take turns, half a step apart) throws a bolt at the nearest enemy it can see.</summary>
		private void ThrowBolts()
		{
			float age = Age;
			if (age < FadeTicks || Projectile.timeLeft < 10)
				return;
			int step = (int)age % BoltEvery;
			if (step != 0 && step != BoltEvery / 2)
				return;
			int index = step == 0 ? 0 : 1;
			Vector2 from = PrismPos(Projectile, index);
			NPC best = null;
			float bestDist = BoltRange;
			foreach (NPC npc in Main.ActiveNPCs) {
				if (!ArcanaBossCap.Target(npc) || (cap ??= new ArcanaBossCap()).Spent(npc))
					continue;
				float d = Vector2.Distance(from, npc.Center);
				if (d < bestDist) {
					bestDist = d;
					best = npc;
				}
			}
			if (best == null)
				return;
			Vector2 vel = (best.Center - from).SafeNormalize(Vector2.UnitX) * PrismBoltProj.Speed;
			Projectile.NewProjectile(Projectile.GetSource_FromThis(), from, vel, ModContent.ProjectileType<PrismBoltProj>(), Projectile.damage, Projectile.knockBack,
				Projectile.owner, PrismBoltProj.ModeBase, Projectile.whoAmI);
		}

		/// <summary>Colour of the light split by a prism: hue from t (turns), fixed saturation and lightness.</summary>
		internal static Color Spectrum(float t, float lightness = 0.62f) => Main.hslToRgb(t - MathF.Floor(t), 0.85f, lightness);

		private void AmbientFx()
		{
			float budget = FxSafety.ParticleScale(Projectile.owner) * Fade;
			for (int i = 0; i < 2; i++) {
				if (Main.rand.NextFloat() >= FxQuality.Particles(4) / 4f * budget * 0.5f)
					continue;
				FxParticles.Spawn(new FxParticle {
					Position = PrismPos(Projectile, i) + Main.rand.NextVector2Circular(8f, 8f),
					Follow = FxParticles.FollowPlayer(Projectile.owner),
					Velocity = Main.rand.NextVector2Circular(0.5f, 0.5f) + new Vector2(0f, -0.3f),
					Drag = 0.96f,
					Scale = Main.rand.NextFloat(0.2f, 0.32f),
					ScaleEnd = 0f,
					Spin = 0.1f,
					Color = Spectrum(Main.rand.NextFloat()),
					Glow = true,
					MaxLife = 26,
					Sprite = FxSprite.Spark,
				});
			}
		}

		public override void DrawBehind(int index, System.Collections.Generic.List<int> behindNPCsAndTiles, System.Collections.Generic.List<int> behindNPCs,
			System.Collections.Generic.List<int> behindProjectiles, System.Collections.Generic.List<int> overPlayers, System.Collections.Generic.List<int> overWiresUI)
		{
			behindNPCs.Add(index);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			if (!FxPrim.Ready)
				return false;
			float time = Age / 60f; // ticks, so the same at 60 and 240 Hz
			float k = FxSafety.Intensity(Projectile.owner, Projectile.Center, 120f) * Fade;
			Vector2 a = PrismPos(Projectile, 0), b = PrismPos(Projectile, 1);
			var chord = new Vector2[9];
			for (int s = 0; s < chord.Length; s++) {
				float t = s / (float)(chord.Length - 1);
				// The chord bows toward the caster, like light bent between two glasses.
				chord[s] = Vector2.Lerp(a, b, t) + (Projectile.Center - Vector2.Lerp(a, b, 0.5f)) * 0.35f * MathF.Sin(MathF.PI * t);
			}
			FxDraw.PrimsInsideProjectileDraw(() => {
				FxPrim.Polyline(chord, false, t => 1.2f + 1.6f * MathF.Sin(MathF.PI * t), t => FxColor.Glow(Spectrum(t * 0.5f + time * 0.3f), k * 0.5f));
				for (int i = 0; i < 2; i++) {
					Vector2 p = i == 0 ? a : b;
					Vector2 outward = (p - Projectile.Center).SafeNormalize(Vector2.UnitX);
					for (int ray = 0; ray < 3; ray++)
						FxPrim.Beam(p, p + outward.RotatedBy((ray - 1) * 0.35f) * 26f, 1.5f, FxColor.Glow(Spectrum(ray * 0.18f + time * 0.25f + i * 0.5f), k * 0.4f));
				}
			});

			SpriteBatch sb = Main.spriteBatch;
			Texture2D tex = TextureAssets.Projectile[Type].Value;
			for (int i = 0; i < 2; i++) {
				Vector2 p = i == 0 ? a : b;
				float rot = (p - Projectile.Center).ToRotation() + MathHelper.PiOver2;
				Color glow = FxColor.Glow(Spectrum(time * 0.3f + i * 0.5f), k * 0.35f);
				sb.Draw(FxTextures.Glow, p - Main.screenPosition, null, glow, 0f, FxTextures.Glow.Size() / 2f, 0.55f, SpriteEffects.None, 0f);
				sb.Draw(tex, p - Main.screenPosition, null, Color.Lerp(lightColor, Color.White, 0.6f) * Fade, rot, tex.Size() / 2f, 1f, SpriteEffects.None, 0f);
			}
			return false;
		}
	}

	/// <summary>
	/// The friendly bolt of 双镜棱光: ai[0] = <see cref="ModeBase"/> a bolt a prism throws, <see cref="ModeRefract"/> a laser turned back (<see cref="PrismLaserGlobal"/>).
	/// Both deal their damage inside the cast's 6% budget (<see cref="TwinPrismProj.CapOf"/>); a boss group is the laser eye or the fire eye by itself. A bolt a prism throws has the
	/// director's whoAmI in ai[1].
	/// Who counts: the owner's client. Timers run on the tick.
	/// </summary>
	public sealed class PrismBoltProj : ModProjectile
	{
		public const float ModeBase = 0f, ModeRefract = 1f;
		public const float Speed = 13f;
		private const int Trail = 14;

		public override string LocalizationCategory => "M3ArcanaTwinPrism.Projectiles";

		public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.MagicMissile}";

		private bool Refracted => Projectile.ai[0] == ModeRefract;

		public override void SetStaticDefaults()
		{
			ProjectileID.Sets.TrailCacheLength[Type] = Trail;
			ProjectileID.Sets.TrailingMode[Type] = 0;
		}

		public override void SetDefaults()
		{
			Projectile.width = 10;
			Projectile.height = 10;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = 1;
			Projectile.extraUpdates = 1;
			Projectile.timeLeft = 150;
			Projectile.tileCollide = true;
			Projectile.ignoreWater = true;
			Projectile.alpha = 255;
		}

		private ArcanaBossCap cap;

		/// <summary>The budget of the cast this bolt belongs to (owner's client; a lazy fresh one when the cast is already gone, see the director's shortcut).</summary>
		private ArcanaBossCap Cap => cap ??= new ArcanaBossCap();

		public override void OnSpawn(IEntitySource source)
		{
			if (Refracted)
				Projectile.penetrate = 2; // a turned laser keeps part of the laser's reach (the original laser pierces 3)
			if (Projectile.owner == Main.myPlayer)
				cap = Refracted ? TwinPrismProj.CapOfNewest(Projectile.owner) : TwinPrismProj.CapOf((int)Projectile.ai[1]);
		}

		public override void AI()
		{
			Projectile.rotation = Projectile.velocity.ToRotation();
			Lighting.AddLight(Projectile.Center, TwinPrismProj.Spectrum(Projectile.timeLeft / 40f).ToVector3() * 0.5f);
		}

		public override bool? CanHitNPC(NPC target) => Cap.Spent(target) ? false : null;

		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
		{
			int allow = Cap.Allow(target, int.MaxValue);
			if (allow < int.MaxValue)
				modifiers.SetMaxDamage(Math.Max(1, allow));
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			Cap.Add(target, damageDone);
			if (Main.dedServ)
				return;
			float k = FxSafety.Intensity(Projectile.owner, target.Center, 120f);
			FxParticles.Burst(target.Center, 18, 4f, TwinPrismProj.Spectrum(Main.rand.NextFloat()), 0.3f, 22, glow: true, FxLayer.BehindProjectiles, k);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			if (!FxPrim.Ready)
				return false;
			float k = FxSafety.Intensity(Projectile.owner, Projectile.Center, 120f);
			var pts = new System.Collections.Generic.List<Vector2>(Trail + 1);
			Vector2 half = Projectile.Size / 2f;
			for (int i = Trail - 1; i >= 0; i--)
				if (Projectile.oldPos[i] != Vector2.Zero)
					pts.Add(Projectile.oldPos[i] + half);
			pts.Add(Projectile.Center);
			if (pts.Count < 2)
				return false;
			bool turned = Refracted;
			Vector2[] path = pts.ToArray();
			FxDraw.PrimsInsideProjectileDraw(() => {
				FxPrim.Polyline(path, false, t => 1f + (turned ? 5f : 3.5f) * t,
					t => FxColor.Glow(turned ? TwinPrismProj.Spectrum(t * 0.6f + Projectile.timeLeft / 90f) : Color.Lerp(AspectRegistry.Get(AspectRegistry.Fire).Color, Color.White, t), k * t * (turned ? 0.9f : 0.7f)));
			});
			return false;
		}
	}
}
