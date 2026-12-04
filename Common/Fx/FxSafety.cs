using System;
using ArcaneResonance.Common.Configs;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArcaneResonance.Common.Fx
{
	/// <summary>Colour helpers for the two light rules of chosen-design 6.3.</summary>
	public static class FxColor
	{
		/// <summary>Glowing (additive) colour: rgb scaled by intensity, A = 0. Use for fire, arcane, light, sigils.</summary>
		public static Color Glow(Color c, float intensity)
		{
			intensity = Math.Clamp(intensity, 0f, 1f);
			return new Color((byte)(c.R * intensity), (byte)(c.G * intensity), (byte)(c.B * intensity), (byte)0);
		}

		/// <summary>Lit (alpha-blended) colour: darkens with the tile light at worldPos. Use for earth, water, plants, wind.</summary>
		public static Color Lit(Color c, Vector2 worldPos, float opacity = 1f)
		{
			Color light = Lighting.GetColor((int)(worldPos.X / 16f), (int)(worldPos.Y / 16f));
			return c.MultiplyRGB(light) * opacity;
		}
	}

	/// <summary>
	/// Readability limits (chosen-design 6.3): brightness caps, teammate dimming, flash and shake scales.
	/// Every effect multiplies its glow intensity by <see cref="Intensity"/>.
	/// </summary>
	public static class FxSafety
	{
		/// <summary>Peak brightness of this mod's glow anywhere.</summary>
		public const float MaxGlow = 0.85f;

		/// <summary>Peak brightness where an enemy's hitbox is.</summary>
		public const float MaxGlowOnEnemy = 0.60f;

		public const float TeammateParticleScale = 0.5f;
		public const int MaxFlashTicks = 9;      // 0.15 s
		public const int MaxSigilFlashTicks = 18; // 0.3 s
		public const int MaxShakeTicks = 18;      // 0.3 s
		public const int MaxDistortionTicks = 36; // 0.6 s

		/// <summary>
		/// Glow multiplier for an effect owned by player owner, covering a circle (center, radius) in world pixels.
		/// shortcut: one factor for the whole effect, not per pixel; the caller's layered colours must sum to 1 at most
		/// for the cap to hold. Upgrade to a per-pixel mask only if hand tests show enemies washed out.
		/// </summary>
		public static float Intensity(int owner, Vector2 center, float radius)
		{
			float k = MaxGlow * TeammateScale(owner);
			if (EnemyInside(center, radius))
				k = MathF.Min(k, MaxGlowOnEnemy);
			return k;
		}

		/// <summary>Brightness multiplier for an effect owned by owner: 1 for the local player, the client's teammate setting (default 50%) for anyone else. Split out of <see cref="Intensity"/> in M5 E for effects that draw their own enemy cap.</summary>
		public static float TeammateScale(int owner) => owner == Main.myPlayer ? 1f : (ArcaneClientConfig.Instance?.TeammateEffectBrightness ?? 50) / 100f;

		/// <summary>Particle count multiplier for an effect owned by owner.</summary>
		public static float ParticleScale(int owner) => owner == Main.myPlayer ? 1f : TeammateParticleScale;

		public static float FlashScale => (ArcaneClientConfig.Instance?.FlashIntensity ?? 100) / 100f;

		public static float ShakeScale => (ArcaneClientConfig.Instance?.ScreenShake ?? 100) / 100f;

		public static bool EnemyInside(Vector2 center, float radius)
		{
			var box = new Rectangle((int)(center.X - radius), (int)(center.Y - radius), (int)(radius * 2), (int)(radius * 2));
			foreach (NPC npc in Main.ActiveNPCs) {
				if (!npc.friendly && npc.lifeMax > 5 && npc.Hitbox.Intersects(box))
					return true;
			}
			return false;
		}
	}
}
