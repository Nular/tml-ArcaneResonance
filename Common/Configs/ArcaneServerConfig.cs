using System.ComponentModel;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;

namespace ArcaneResonance.Common.Configs
{
	public enum DiscordLandMode
	{
		Off,
		Mild,
		Standard,
	}

	public enum AuraSpellMode
	{
		Off,
		Weak,
		Standard,
	}

	/// <summary>World and balance settings (chosen-design 8.1, 10.2, 12). The server's copy is the truth.</summary>
	public sealed class ArcaneServerConfig : ModConfig
	{
		public override ConfigScope Mode => ConfigScope.ServerSide;

		public static ArcaneServerConfig Instance => ModContent.GetInstance<ArcaneServerConfig>();

		// Default ModConfig accepts changes from any client; only the host may change world rules.
		public override bool AcceptClientChanges(ModConfig pendingConfig, int whoAmI, ref NetworkText message)
		{
			if (NetMessage.DoesPlayerSlotCountAsAHost(whoAmI))
				return true;
			message = NetworkText.FromKey("Mods.ArcaneResonance.Common.ConfigHostOnly");
			return false;
		}

		/// <summary>Master switch for every block / weather / biome change this mod makes.</summary>
		[Header("World")]
		[DefaultValue(true)]
		public bool AllowWorldChanges { get; set; } = true;

		/// <summary>Dissonance (不谐) layer: rites and failures pollute, wisps spawn where it is high. Off = none is added, what is left fades.</summary>
		[DefaultValue(true)]
		public bool Dissonance { get; set; } = true;

		/// <summary>
		/// M3 S2 (design 2.4 R1/R2): mana blooms past the free 6 per cell, and casting / alchemy / rites, draw down aura.
		/// Off = M2 behaviour: nothing draws aura down (dissonance from <see cref="Dissonance"/> can still build up and
		/// slow its own recovery, R3, independently). A world saved before this existed gets a one-time chat notice.
		/// </summary>
		[DefaultValue(true)]
		public bool AuraDrain { get; set; } = true;

		[DefaultValue(DiscordLandMode.Mild)]
		[DrawTicks]
		public DiscordLandMode DiscordLand { get; set; } = DiscordLandMode.Mild;

		[DefaultValue(true)]
		public bool DiscordTide { get; set; } = true;

		[DefaultValue(true)]
		public bool OreRegrowth { get; set; } = true;

		[DefaultValue(true)]
		public bool WeatherRituals { get; set; } = true;

		[DefaultValue(false)]
		public bool PurifyHallow { get; set; } = false;

		[Range(20, 80)]
		[Increment(5)]
		[Slider]
		[DefaultValue(80)]
		public int ArcaneGroveRadius { get; set; } = 80;

		/// <summary>Generate nodes and the aura grid in worlds made before this mod.</summary>
		[DefaultValue(true)]
		[ReloadRequired]
		public bool BackfillOldWorlds { get; set; } = true;

		/// <summary>Large rituals, weather and biome changes only by the host / admin.</summary>
		[DefaultValue(false)]
		public bool HostOnlyRituals { get; set; } = false;

		[DefaultValue(true)]
		public bool Backlash { get; set; } = true;

		[Header("Balance")]
		[DefaultValue(AuraSpellMode.Standard)]
		[DrawTicks]
		public AuraSpellMode AuraAffectsSpells { get; set; } = AuraSpellMode.Standard;

		/// <summary>Off = aura changes only this mod's spells (design default).</summary>
		[DefaultValue(false)]
		public bool AuraAffectsAllMagic { get; set; } = false;

		/// <summary>Boss signatures partly random per world (one fixed aspect).</summary>
		[DefaultValue(true)]
		public bool RandomSignatures { get; set; } = true;

		[DefaultValue(false)]
		public bool ShareResearchWithTeam { get; set; } = false;

		/// <summary>Projectiles one cast may create (design cap 12). Read by SpellCaster as min(this, the book's own count).</summary>
		[Header("Limits")]
		[Range(1, 12)]
		[DefaultValue(12)]
		public int MaxProjectilesPerCast { get; set; } = 12;

		/// <summary>This mod's projectiles alive per player (design cap 60). Read by SpellCaster as min(this, 60).</summary>
		[Range(1, 60)]
		[DefaultValue(60)]
		public int MaxProjectilesPerPlayer { get; set; } = 60;

		/// <summary>Arcane Debugger recipe and actions (give points, unlock research, set aura, time, weather). Off by default.</summary>
		[Header("Debug")]
		[DefaultValue(false)]
		public bool DebugTools { get; set; } = false;
	}
}
