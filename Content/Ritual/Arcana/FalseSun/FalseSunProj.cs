using System;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Content.Ritual.Arcana.VeinChain;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.FalseSun
{
	/// <summary>
	/// 伪日轮 base effect (chosen-design 5.4): a false sun (a gold disc with a dark disc half over it, an eclipse of its own) hangs where the sigil was aimed for 16 s.
	/// Whatever stands within <see cref="LightRadius"/> of it takes 18 base damage every 30 ticks and, unless it is a boss, burns (Hellfire, 2 s); damage to a boss totals at most 6% of its max life
	/// (<see cref="ArcanaBossCap"/>). The same circle is where the counter looks for Mothron (<see cref="FalseSunRite"/>), so the ring drawn at its edge is the counter's reach too.
	/// Who counts: the owner's client (hits and the 6% budget); the server reads the sun's centre for the counter. Timers run on the tick; Draw only reads.
	/// </summary>
	public sealed class FalseSunProj : ModProjectile
	{
		public const int Duration = 16 * 60;
		public const int PulseDamage = 18;
		public const int HitCooldown = 30;
		public const float LightRadius = 22 * 16f;
		private const int FadeTicks = 40;

		private readonly ArcanaBossCap bossCap = new();

		private static readonly MagicCircle Corona = new MagicCircle()
			.Ring(46f, 1.6f, 0.8f)
			.Ticks(16, 50f, 64f, 2f, spin: 0.35f)
			.Polygon(8, 40f, 1.4f, spin: -0.6f, alpha: 0.7f);

		public override string LocalizationCategory => "M3ArcanaFalseSun.Projectiles";

		public override void SetDefaults()
		{
			Projectile.width = 40;
			Projectile.height = 40;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = Duration;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = HitCooldown;
			Projectile.hide = true; // drawn through DrawBehind
		}

		private float Age => Duration - Projectile.timeLeft;

		private float Fade => Math.Clamp(MathF.Min(Age / FadeTicks, Projectile.timeLeft / (float)FadeTicks), 0f, 1f);

		private static Color Gold => AspectRegistry.Get(AspectRegistry.Order).Color;

		private static Color Flame => AspectRegistry.Get(AspectRegistry.Fire).Color;

		public override void AI()
		{
			Projectile.velocity = Vector2.Zero; // hangs where it was put
			Lighting.AddLight(Projectile.Center, Color.Lerp(Gold, Flame, 0.4f).ToVector3() * 1.1f * Fade);
			if (Main.dedServ)
				return;
			float budget = FxSafety.ParticleScale(Projectile.owner) * Fade;
			if (Main.rand.NextFloat() < FxQuality.Particles(4) / 4f * budget * 0.6f) {
				// Sparks leave the rim of the disc and drift outward: the corona.
				Vector2 dir = Main.rand.NextVector2Unit();
				FxParticles.Spawn(new FxParticle {
					Position = Projectile.Center + dir * 24f,
					Velocity = dir * Main.rand.NextFloat(0.6f, 1.6f),
					Drag = 0.97f,
					Scale = Main.rand.NextFloat(0.2f, 0.34f),
					ScaleEnd = 0f,
					Spin = 0.1f,
					Color = Main.rand.NextBool(3) ? Flame : Gold,
					Glow = true,
					MaxLife = 34,
					Sprite = FxSprite.Spark,
				});
			}
		}

		/// <summary>Everything inside the circle of light, not only what touches the disc.</summary>
		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			Vector2 c = Projectile.Center;
			float x = MathHelper.Clamp(c.X, targetHitbox.Left, targetHitbox.Right);
			float y = MathHelper.Clamp(c.Y, targetHitbox.Top, targetHitbox.Bottom);
			return Vector2.DistanceSquared(c, new Vector2(x, y)) <= LightRadius * LightRadius;
		}

		public override bool? CanHitNPC(NPC target) => bossCap.Spent(target) ? false : null;

		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
		{
			int allow = bossCap.Allow(target, int.MaxValue);
			if (allow < int.MaxValue)
				modifiers.SetMaxDamage(Math.Max(1, allow));
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			// A boss does not burn: a burn is damage over time that the 6% budget cannot see.
			if (!global::ArcaneResonance.Common.BossFight.Counts(target))
				target.AddBuff(BuffID.OnFire3, 120);
			bossCap.Add(target, damageDone);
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
			float k = FxSafety.Intensity(Projectile.owner, Projectile.Center, LightRadius) * Fade;
			Vector2 c = Projectile.Center;
			// M5 E: the edge used to be a new Vector2[49] every frame and a fixed 49 points; now a stack buffer sized by the tier (like every other circle).
			int segs = FxQuality.Segments(LightRadius);
			Span<Vector2> edge = segs <= 256 ? stackalloc Vector2[segs + 1] : new Vector2[segs + 1];
			for (int s = 0; s < edge.Length; s++)
				edge[s] = c + (MathHelper.TwoPi * s / (edge.Length - 1)).ToRotationVector2() * LightRadius;
			FxDraw.BeginPrimsInProjectileDraw();
			{
				// The edge of the light, a thin ring that breathes: where the counter reaches.
				FxPrim.Polyline(edge, true, t => 1.2f, t => FxColor.Glow(Color.Lerp(Gold, Flame, 0.5f + 0.5f * MathF.Sin(t * 24f - time * 3f)), k * 0.22f));
				Corona.DrawLines(c, time, 1f, Math.Clamp(Age / 20f, 0f, 1f), FxColor.Glow(Gold, k * 0.55f), Vector2.One);
			}
			FxDraw.EndPrimsInProjectileDraw();

			SpriteBatch sb = Main.spriteBatch;
			float pulse = 0.85f + 0.15f * MathF.Sin(time * 4f);
			sb.Draw(FxTextures.Glow, c - Main.screenPosition, null, FxColor.Glow(Flame, k * 0.35f), 0f, FxTextures.Glow.Size() / 2f, 3.2f * pulse, SpriteEffects.None, 0f);
			sb.Draw(FxTextures.Glow, c - Main.screenPosition, null, FxColor.Glow(Gold, k * 0.45f), 0f, FxTextures.Glow.Size() / 2f, 1.5f * pulse, SpriteEffects.None, 0f);
			Texture2D tex = TextureAssets.Projectile[Type].Value;
			sb.Draw(tex, c - Main.screenPosition, null, Color.White * Fade, 0f, tex.Size() / 2f, 1.3f, SpriteEffects.None, 0f);
			return false;
		}
	}

	/// <summary>
	/// Counter look on a Mothron: a ring of gold and flame sparks turning round it and a small sun over its head, drawn with the NPC (no world particles on a moving
	/// monster; M1-2). Drawing only: the counter itself is CounterKit's egg block and SigilSystem's area. The turn follows real time; nothing is advanced in Draw.
	/// </summary>
	public sealed class MothronSunFx : GlobalNPC
	{
		private const int Sparks = 6;

		public override bool AppliesToEntity(NPC npc, bool lateInstantiation) => npc.type == NPCID.Mothron;

		public override bool PreDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			if (!npc.HasBuff(ModContent.BuffType<FalseSunDebuff>()) || FxTextures.Spark == null || npc.IsABestiaryIconDummy)
				return true;
			float time = Main.GlobalTimeWrappedHourly;
			float k = FxSafety.MaxGlowOnEnemy * 0.5f;
			float r = Math.Max(npc.width, npc.height) * 0.65f;
			int sparks = FxQuality.Particles(Sparks); // M5 E: the ring follows the effect tier (High = Sparks)
			for (int s = 0; s < sparks; s++) {
				float a = -time * 1.4f + MathHelper.TwoPi * s / sparks;
				Vector2 p = npc.Center + new Vector2(MathF.Cos(a), MathF.Sin(a) * 0.6f) * r - screenPos;
				spriteBatch.Draw(FxTextures.Spark, p, null, FxColor.Glow(s % 2 == 0 ? Gold : Flame, k), a + MathHelper.PiOver2, FxTextures.Spark.Size() / 2f, 0.6f, SpriteEffects.None, 0f);
			}
			if (FxTextures.Glow != null) {
				float pulse = 0.8f + 0.2f * MathF.Sin(time * 4f);
				Vector2 above = new Vector2(npc.Center.X, npc.Top.Y - 22f) - screenPos;
				spriteBatch.Draw(FxTextures.Glow, above, null, FxColor.Glow(Gold, k * pulse), 0f, FxTextures.Glow.Size() / 2f, 0.5f, SpriteEffects.None, 0f);
			}
			return true;
		}

		private static Color Gold => AspectRegistry.Get(AspectRegistry.Order).Color;

		private static Color Flame => AspectRegistry.Get(AspectRegistry.Fire).Color;
	}
}
