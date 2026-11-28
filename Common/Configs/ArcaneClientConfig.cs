using System.ComponentModel;
using ArcaneResonance.Common.Fx;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;

namespace ArcaneResonance.Common.Configs
{
	/// <summary>Client-side visual settings (chosen-design 6.4). Each player sets their own.</summary>
	public sealed class ArcaneClientConfig : ModConfig
	{
		public override ConfigScope Mode => ConfigScope.ClientSide;

		public static ArcaneClientConfig Instance => ModContent.GetInstance<ArcaneClientConfig>();

		[Header("Effects")]
		[DefaultValue(FxTier.High)]
		[DrawTicks]
		public FxTier EffectQuality { get; set; } = FxTier.High;

		/// <summary>Drop one tier after 3 s below 50 fps.</summary>
		[DefaultValue(true)]
		public bool AutoDowngrade { get; set; } = true;

		[Range(0, 100)]
		[Increment(5)]
		[Slider]
		[DefaultValue(100)]
		public int ScreenShake { get; set; } = 100;

		[Range(0, 100)]
		[Increment(5)]
		[Slider]
		[DefaultValue(100)]
		public int FlashIntensity { get; set; } = 100;

		/// <summary>Brightness of other players' effects from this mod, in percent (design default 50).</summary>
		[Range(0, 100)]
		[Increment(5)]
		[Slider]
		[DefaultValue(50)]
		public int TeammateEffectBrightness { get; set; } = 50;

		/// <summary>Thin outline on enemy projectiles where this mod's glow is behind them.</summary>
		[DefaultValue(true)]
		public bool EnemyProjectileOutline { get; set; } = true;

		/// <summary>Distortion screen shaders; also off on the Low tier.</summary>
		[DefaultValue(true)]
		public bool Distortion { get; set; } = true;
	}
}
