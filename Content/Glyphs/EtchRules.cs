using System;
using System.Numerics;
using ArcaneResonance.Common.Casting;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>The four voices an effect glyph can sing in. A burst mixes every voice its target carries.</summary>
	[Flags]
	internal enum EtchTone : byte
	{
		None = 0,
		Flame = 1,
		Frost = 2,
		Blight = 4,
		Storm = 8,
	}

	/// <summary>
	/// 铭痕 (Etch) stores part of a hit as marks that burn slowly; 引爆 (Detonate) or a heavy hammer blow spends them at once.
	/// Numbers and pure rules only, shared by the book and the hammer. State lives in <see cref="EtchSystem"/>. All [estimate].
	/// </summary>
	internal static class EtchRules
	{
		internal const int Tones = 4;
		internal const int MaxLayers = 10;
		/// <summary>One voice adds a layer at most this often, so mixed voices fill the ring faster than one repeated glyph.</summary>
		internal const int LayerTicks = 15;
		/// <summary>An etching hit keeps this much of its direct damage and stores this share of the full hit.</summary>
		internal const float DirectShare = 0.7f, StoreShare = 0.5f;
		/// <summary>Marks burn out in twelve payments, 8 seconds in all, when nobody detonates them.</summary>
		internal const int BurnTicks = 40, BurnSteps = 12;
		internal const float LayerBonus = 0.02f, ChordBonus = 0.1f, ChargeBonus = 0.12f;

		// Side effects. Each is scaled by its voice's weight in the burst and never hits the detonated body again.
		internal const float FlameShare = 0.5f, FlameRadius = 16 * 6;
		internal const int FlameTargets = 8;
		internal const float StormShare = 0.5f, StormRadius = 16 * 15;
		internal const int StormTargets = 3;
		/// <summary>Blight hands on stored marks, not burst damage, and less than it had: a crowd cannot grow it without end.</summary>
		internal const float BlightShare = 0.6f, BlightEach = 0.3f, BlightRadius = 16 * 10;
		internal const int BlightTargets = 4;
		internal const float FrostRadius = 16 * 6;
		internal const int FrostTicks = 45, FrostNearTicks = 150;
		/// <summary>One enemy takes side damage at most once in this many ticks, however many neighbours burst.</summary>
		internal const int SideGuard = 12;

		internal static EtchTone Of(GlyphId id) => id switch {
			GlyphId.Ignite or GlyphId.Light => EtchTone.Flame,
			GlyphId.Freeze or GlyphId.Frost or GlyphId.Soak or GlyphId.Mist => EtchTone.Frost,
			GlyphId.Corrode or GlyphId.Decay or GlyphId.Shatter or GlyphId.Drain or GlyphId.SoulEat => EtchTone.Blight,
			GlyphId.Push or GlyphId.Pull or GlyphId.Gust or GlyphId.Thunder => EtchTone.Storm,
			_ => EtchTone.None
		};

		internal static EtchTone Of(SpellChain c) => Of(c.EffectA) | Of(c.EffectB) | Of(c.EffectC);

		/// <summary>Whether this sentence trades direct damage for marks. A sentence that detonates only spends them.</summary>
		internal static bool Stores(SpellChain c) => c.Has(GlyphId.Etch) && !c.Has(GlyphId.Detonate) && Of(c) != EtchTone.None;

		/// <summary>Marks bought by a hit that already lost its share. Reads the damage dealt, so defense counts once.</summary>
		internal static float Stored(int damageDone) => damageDone * (StoreShare / DirectShare);

		internal static int Voices(EtchTone tones) => BitOperations.PopCount((uint)tones);
		internal static float Chord(EtchTone tones) => 1 + ChordBonus * Math.Max(0, Voices(tones) - 1);
		internal static float Charge(int steps) => 1 + ChargeBonus * Math.Max(0, steps);

		internal static float Power(int layers, EtchTone tones, float charge) =>
			(1 + LayerBonus * Math.Clamp(layers, 0, MaxLayers)) * Chord(tones) * charge;

		/// <summary>Key under Mods.ArcaneResonance.Etch; null when a single voice makes no chord.</summary>
		internal static string ChordKey(EtchTone tones) => Voices(tones) switch {
			2 => "Chord" + (int)tones, 3 => "Triad", 4 => "Tutti", _ => null
		};
	}
}
