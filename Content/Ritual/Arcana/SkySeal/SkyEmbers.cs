using System;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Content.Glyphs;
using ArcaneResonance.Content.Visitors;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.SkySeal
{
	/// <summary>Take the four embers back into battle. Each uses the actual ultimate shape once,
	/// with the seal's power and a weapon hit as its aim. Book seals and their cooldown stay independent.</summary>
	public sealed class SkyEmbers : ModPlayer
	{
		internal const int Interval = 90;
		internal const int Life = SkySealProj.SlowSeconds * 60;
		internal const int Power = 8;
		private static readonly GlyphId[] Order = {
			GlyphId.Sunfall, GlyphId.Starshatter, GlyphId.NebulaFall, GlyphId.Starfall,
		};

		private int left, next, wait, damage;
		internal int Remaining => left > 0 ? Order.Length - next : 0;

		internal void Kindle(int strike)
		{
			left = Life;
			next = wait = 0;
			damage = strike * Power;
		}

		public override void OnEnterWorld() => left = 0;
		public override void UpdateDead() => left = 0;

		public override void PostUpdate()
		{
			if (left <= 0)
				return;
			left--;
			if (wait > 0)
				wait--;
			if (Main.dedServ || Main.GameUpdateCount % 2 != 0)
				return;
			float fade = Math.Min(1f, left / 60f);
			for (int i = next; i < Order.Length; i++) {
				float a = MathHelper.PiOver2 * i + Main.GlobalTimeWrappedHourly * 1.7f;
				bool ready = i == next && wait == 0;
				FxParticles.Spawn(new FxParticle {
					Position = Player.Center + a.ToRotationVector2() * new Vector2(41, 18) - Vector2.UnitY * 31,
					Velocity = Player.velocity * 0.6f - Vector2.UnitY * 0.4f,
					Color = AspectRegistry.Get(GlyphTable.Get(Order[i]).Aspect).Color,
					Scale = ready ? 0.54f : 0.31f,
					ScaleEnd = 0.1f,
					Intensity = fade * (ready ? 0.96f : 0.64f),
					Glow = true,
					MaxLife = 7,
					Sprite = FxSprite.Spark,
					Layer = FxLayer.BehindProjectiles,
				});
			}
		}

		public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone) => Release(target, damageDone);

		public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
		{
			if (proj.owner == Player.whoAmI && proj.ModProjectile is not (SkySealProj or SigilWave or UltimateProj or IVisitorEcho))
				Release(target, damageDone);
		}

		private void Release(NPC target, int dealt)
		{
			if (left <= 0 || wait > 0 || Player.whoAmI != Main.myPlayer || dealt <= 0 || target.friendly || target.immortal)
				return;
			GlyphId glyph = Order[next];
			if (!UltimateCaster.CastAt(Player, Player.GetSource_Misc("ArcaneResonance:SkyEmber"), target.Center, glyph, damage, groundStars: false))
				return;
			next++;
			wait = Interval;
			if (next == Order.Length)
				left = 0;
			if (Main.dedServ)
				return;
			Color light = AspectRegistry.Get(GlyphTable.Get(glyph).Aspect).Color;
			FxParticles.Burst(Player.Center, 12, 3f, light, 0.32f, 20);
			SoundEngine.PlaySound(SoundID.Item4 with { Volume = 0.5f, Pitch = -0.22f + next * 0.15f }, Player.Center);
		}
	}
}
