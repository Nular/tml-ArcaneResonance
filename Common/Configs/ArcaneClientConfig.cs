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

		// M4 T2-A (m4-systems 1.4): the three insight settings. Their texts are in Localization/*_Mods.ArcaneResonance.M4A.hjson (LabelKey / TooltipKey),
		// so the shared hjson is not touched. They sit under the Effects header above.

		/// <summary>How strongly the local hallucinations show, in percent of their brightness cap (40% white). 0 turns them off.</summary>
		[LabelKey("$Mods.ArcaneResonance.M4A.Config.HallucinationStrength.Label")]
		[TooltipKey("$Mods.ArcaneResonance.M4A.Config.HallucinationStrength.Tooltip")]
		[Range(0, 100)]
		[Increment(5)]
		[Slider]
		[DefaultValue(100)]
		public int HallucinationStrength { get; set; } = 100;

		/// <summary>Keep the hallucinations coming while a boss fight is on (default off).</summary>
		[LabelKey("$Mods.ArcaneResonance.M4A.Config.HallucinationInBossFights.Label")]
		[TooltipKey("$Mods.ArcaneResonance.M4A.Config.HallucinationInBossFights.Tooltip")]
		[DefaultValue(false)]
		public bool HallucinationInBossFights { get; set; } = false;

		/// <summary>The lowered, far-off whisper sound that is one of the four hallucinations (default on).</summary>
		[LabelKey("$Mods.ArcaneResonance.M4A.Config.WhisperSound.Label")]
		[TooltipKey("$Mods.ArcaneResonance.M4A.Config.WhisperSound.Tooltip")]
		[DefaultValue(true)]
		public bool WhisperSound { get; set; } = true;
	}
}
