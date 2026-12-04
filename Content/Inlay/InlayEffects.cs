using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Players;
using Terraria.Localization;

namespace ArcaneResonance.Content.Inlay
{
	/// <summary>
	/// The inlay effects of M3 (m3-systems 4.4): 8 general effects G1-G8 (one per base aspect), 9 unique effects U1-U3 and U5-U10 (one per
	/// composite aspect; U4 is shelved), 6 rune shard effects R1-R6. Values are saved nowhere: an effect follows from the piece in the socket.
	/// </summary>
	public enum InlayEffect : byte
	{
		None = 0,
		// G1-G8: Fire, Water, Earth, Air, Life, Void, Order, Chaos
		Ember = 1, Soak, Bulwark, Fleet, Leech, Gnaw, Steady, Turbulence,
		// U1 熔心 (Magma), U2 棱镜 (Crystalline), U3 盛放 (Growth), U5 隐雾 (Mist), U6 雷引 (Storm), U7 吞谐 (Decay), U8 夜凛 (Frost), U9 圣辉 (Light), U10 魂归 (Spirit)
		MoltenHeart = 9, Prism, Bloom, Veil, Thunder, Devour, Nightrime, Radiant, Soulbound,
		// R1-R6
		CrystalTear = 18, TwinEye, Rust, Tenon, Thorn, Brick,
		// U11 以太 (Aether, M4 T2-E, m4-systems 5.3): the last one, so every number above stays as it was.
		Aether = 24,
	}

	/// <summary>Budget class of m3-systems 4.4: A damage (gear zone share), B mechanic, C world.</summary>
	public enum InlayClass : byte
	{
		A,
		B,
		C,
	}

	/// <summary>Static facts of each effect: class, first stage, cooldown, and the localization key.</summary>
	public static class InlayEffects
	{
		public const int Count = 25;

		/// <summary>Fewest ticks two triggers of the same effect may be apart for one player, and everything else the effect table says.</summary>
		private readonly record struct Def(InlayClass Class, int MinStage, int CooldownTicks, string Aspect);

		// MinStage: ArcaneZones.Stage() index (3 = H1 hardmode, 4 = H2 three mechanical bosses, 5 = H3 Plantera), from the "阶段" column.
		private static readonly Def[] defs = new Def[Count];

		static InlayEffects()
		{
			Set(InlayEffect.Ember, InlayClass.B, 0, 120, "Fire");
			Set(InlayEffect.Soak, InlayClass.B, 0, 0, "Water");
			Set(InlayEffect.Bulwark, InlayClass.B, 0, 0, "Earth");
			Set(InlayEffect.Fleet, InlayClass.B, 0, 0, "Air");
			Set(InlayEffect.Leech, InlayClass.B, 0, 30, "Life");
			Set(InlayEffect.Gnaw, InlayClass.A, 0, 480, "Void");
			Set(InlayEffect.Steady, InlayClass.B, 0, 480, "Order");
			Set(InlayEffect.Turbulence, InlayClass.B, 0, 0, "Chaos");
			Set(InlayEffect.MoltenHeart, InlayClass.A, 3, 240, "Magma");
			Set(InlayEffect.Prism, InlayClass.B, 3, 0, "Crystalline");
			Set(InlayEffect.Bloom, InlayClass.C, 3, 480, "Growth");
			Set(InlayEffect.Veil, InlayClass.B, 4, 900, "Mist");
			Set(InlayEffect.Thunder, InlayClass.A, 4, 300, "Storm");
			Set(InlayEffect.Devour, InlayClass.C, 4, 180, "Decay");
			Set(InlayEffect.Nightrime, InlayClass.A, 5, 0, "Frost");
			Set(InlayEffect.Radiant, InlayClass.A, 5, 0, "Light");
			Set(InlayEffect.Soulbound, InlayClass.B, 5, 600, "Spirit");
			Set(InlayEffect.CrystalTear, InlayClass.A, 3, 0, null);
			Set(InlayEffect.TwinEye, InlayClass.A, 3, 0, null);
			Set(InlayEffect.Rust, InlayClass.A, 3, 0, null);
			Set(InlayEffect.Tenon, InlayClass.B, 3, 0, null);
			Set(InlayEffect.Thorn, InlayClass.B, 5, 0, null);
			Set(InlayEffect.Brick, InlayClass.B, 5, 0, null);
			// U11: after the Moon Lord (stage index 7), once per weapon per 120 s (AetherWardPlayer keeps the clock; the cooldown here is the table value for the tooltip only).
			Set(InlayEffect.Aether, InlayClass.B, 7, 7200, "Aether");
		}

		private static void Set(InlayEffect e, InlayClass cls, int minStage, int cooldown, string aspect) => defs[(int)e] = new Def(cls, minStage, cooldown, aspect);

		public static InlayClass ClassOf(InlayEffect e) => defs[(int)e].Class;

		public static int MinStage(InlayEffect e) => defs[(int)e].MinStage;

		/// <summary>
		/// Design share of a class A effect in the gear zone at strength 1 (m3-systems 5.3.2: G6 1.5%, U1 2.5%, U6 2%, U8 and U9 3%, R1 1%, R2 2%, R3 2%).
		/// 0 for B and C effects. M4 T3: <see cref="ArcaneZones.ClassAScale"/> holds the sum of these, with the flat gear bonus, to 20%.
		/// </summary>
		public static float GearShare(InlayEffect e) => e switch {
			InlayEffect.Gnaw => 0.015f,
			InlayEffect.MoltenHeart => 0.025f,
			InlayEffect.Thunder => 0.02f,
			InlayEffect.Nightrime => 0.03f,
			InlayEffect.Radiant => 0.03f,
			InlayEffect.CrystalTear => 0.01f,
			InlayEffect.TwinEye => 0.02f,
			InlayEffect.Rust => 0.02f,
			_ => 0f,
		};

		public static int CooldownTicks(InlayEffect e) => defs[(int)e].CooldownTicks;

		/// <summary>True when the world has reached the stage this effect wakes at.</summary>
		public static bool Awake(InlayEffect e) => e != InlayEffect.None && ArcaneZones.Stage() >= defs[(int)e].MinStage;

		/// <summary>
		/// Localization key of the stage an effect wakes at: Stage.H1 (hardmode), H2 (three mechanical bosses), H3 (Plantera) in the M3F text,
		/// H4 (Lunatic Cultist) and H5 (Moon Lord) in the M4E text (M4 T2-E; the M3F file is not this group's).
		/// </summary>
		public static string StageKey(InlayEffect e)
		{
			int h = Math.Clamp(defs[(int)e].MinStage - 2, 1, 5);
			return h >= 4 ? $"Mods.ArcaneResonance.M4E.Stage.H{h}" : $"Mods.ArcaneResonance.M3F.Stage.H{h}";
		}

		/// <summary>Localization segment: Mods.ArcaneResonance.M3F.Effects.{name}.Name / .Desc (U11 Aether: the M4E text, same shape).</summary>
		public static string Key(InlayEffect e) => e.ToString();

		private static string Root(InlayEffect e) => e == InlayEffect.Aether ? "M4E" : "M3F";

		public static string Name(InlayEffect e) => Language.GetTextValue($"Mods.ArcaneResonance.{Root(e)}.Effects.{Key(e)}.Name");

		public static string Desc(InlayEffect e) => Language.GetTextValue($"Mods.ArcaneResonance.{Root(e)}.Effects.{Key(e)}.Desc");

		private static Dictionary<int, InlayEffect> byAspect;

		/// <summary>The effect an aspect gives (by aspect name, so ids never matter), None for an aspect without one.</summary>
		public static InlayEffect ForAspect(int aspectId)
		{
			if (byAspect == null) {
				byAspect = new Dictionary<int, InlayEffect>();
				for (int i = 1; i < Count; i++) {
					string name = defs[i].Aspect;
					if (name != null && AspectRegistry.TryGet(name, out AspectDef def))
						byAspect[def.Id] = (InlayEffect)i;
				}
			}
			return aspectId >= 0 && byAspect.TryGetValue(aspectId, out InlayEffect e) ? e : InlayEffect.None;
		}

		/// <summary>Effect of rune 1-6 (R1-R6).</summary>
		public static InlayEffect ForRune(int rune) => rune >= 1 && rune <= RuneNames.Count ? (InlayEffect)((int)InlayEffect.CrystalTear + rune - 1) : InlayEffect.None;

		internal static void Unload() => byAspect = null;
	}

	/// <summary>
	/// What one weapon's sockets add up to: per effect a strength (the "numbers" factor), a cooldown factor, and the trait extras.
	/// Immutable; built from <see cref="InlayData"/> and cached by value. Strength reads 0 while the world is before the effect's stage.
	/// Rules (m3-systems 4.4/4.5, 5.6.7, round3-plan 6.2): tier 2 x0.5, tier 3 x1, tier 4 x1.25; quality 0.5 + 0.5 q/100 (crystals only);
	/// 共鸣 x1.15; 厚重 x1.3 on G3 and G7; the same effect twice counts once (the stronger); a crystal with two aspects gives each aspect's effect,
	/// but only the stronger of two class-A effects; class A is held to x1.25 so one piece stays within its 3% share.
	/// </summary>
	public sealed class InlayLoadout
	{
		public static readonly InlayLoadout None = new();

		public const float MaxClassAStrength = 1.25f;
		private const int MaxCache = 48;
		private static readonly Dictionary<InlayData, InlayLoadout> cache = new();

		private readonly float[] strength = new float[InlayEffects.Count];
		private readonly float[] cooldown = new float[InlayEffects.Count];

		/// <summary>Mana on a kill (汲池: +2), 0 without it.</summary>
		public int KillMana { get; private set; }

		/// <summary>明辉: an effect colour is brightened (look only).</summary>
		public bool Bright { get; private set; }

		public bool Any { get; private set; }

		/// <summary>Strength of an effect: 0 when absent or asleep.</summary>
		public float Strength(InlayEffect e) => Any && strength[(int)e] > 0f && InlayEffects.Awake(e) ? strength[(int)e] : 0f;

		/// <summary>Strength ignoring the world stage (tooltips show an effect that has not woken yet).</summary>
		public float RawStrength(InlayEffect e) => strength[(int)e];

		/// <summary>Cooldown factor of an effect (固灵 x0.7 for class C, 回环 x0.9).</summary>
		public float Cooldown(InlayEffect e) => cooldown[(int)e] > 0f ? cooldown[(int)e] : 1f;

		public bool Has(InlayEffect e) => Strength(e) > 0f;

		/// <summary>Sum of design share x strength over the awake class A effects of this loadout (before <see cref="ArcaneZones.ClassAScale"/>).</summary>
		public float ClassAShare()
		{
			float sum = 0f;
			for (int i = 1; i < InlayEffects.Count; i++) {
				var e = (InlayEffect)i;
				float share = InlayEffects.GearShare(e);
				if (share > 0f)
					sum += share * Strength(e);
			}
			return sum;
		}

		public static InlayLoadout For(in InlayData data)
		{
			if (data.Sockets == 0)
				return None;
			if (cache.TryGetValue(data, out InlayLoadout hit))
				return hit;
			if (cache.Count >= MaxCache)
				cache.Clear();
			var made = new InlayLoadout();
			made.Build(data);
			cache[data] = made;
			return made;
		}

		public static InlayLoadout For(Terraria.Item item) => InlayData.TryGet(item, out InlayData d) ? For(d) : None;

		internal static void Unload() => cache.Clear();

		private void Build(in InlayData data)
		{
			for (int i = 0; i < data.Sockets; i++) {
				var effects = EffectsOf(data.PieceAt(i), out int km, out bool br);
				foreach ((InlayEffect e, float s, float cd) in effects)
					Add(e, s, cd);
				// 汲池 and 明辉 only count when the piece is a crystal that carries them (EffectsOf reports 0 / false otherwise).
				KillMana = Math.Max(KillMana, km);
				Bright |= br;
			}
		}

		/// <summary>
		/// The effects one piece gives, each with its strength and cooldown factor (before the stage test and the same-effect rule). A crystal gives the effect
		/// of each of its aspects; with two class-A effects only the first stays. A legacy (M2) crystal and an empty socket give nothing.
		/// </summary>
		public static List<(InlayEffect effect, float strength, float cooldown)> EffectsOf(InlayPiece p, out int killMana, out bool bright)
		{
			var list = new List<(InlayEffect, float, float)>(2);
			killMana = 0;
			bright = false;
			if (p.IsEmpty || p.Kind == InlayPieceKind.LegacyCrystal)
				return list;
			if (p.IsRune) {
				list.Add((InlayEffects.ForRune(p.Rune), TierFactor(p.RuneTier), 1f));
				return list;
			}
			CrystalData c = p.Crystal;
			float q = 0.5f + Math.Clamp((int)c.Quality, 0, CrystalData.MaxQuality) / (2f * CrystalData.MaxQuality);
			float m = TierFactor(c.Tier) * q;
			CrystalTrait trait = c.TraitValue;
			if (trait == CrystalTrait.Resonance)
				m *= CrystalTraits.ResonanceInlayMult;
			float cd = trait == CrystalTrait.Loop ? CrystalTraits.LoopInlayCooldownMult : 1f;
			if (trait == CrystalTrait.PoolDraw)
				killMana = CrystalTraits.PoolDrawInlayKillMana;
			bright = trait == CrystalTrait.Radiance;
			InlayEffect ea = InlayEffects.ForAspect(c.AspectA), eb = c.IsComposite ? InlayEffects.ForAspect(c.AspectB) : InlayEffect.None;
			// Two class-A effects on one crystal: keep one, so a piece never exceeds its share.
			if (ea != InlayEffect.None && eb != InlayEffect.None && InlayEffects.ClassOf(ea) == InlayClass.A && InlayEffects.ClassOf(eb) == InlayClass.A)
				eb = InlayEffect.None;
			foreach (InlayEffect e in new[] { ea, eb }) {
				if (e == InlayEffect.None)
					continue;
				float s = m;
				if (trait == CrystalTrait.Heft && (e == InlayEffect.Bulwark || e == InlayEffect.Steady))
					s *= CrystalTraits.HeftInlayG3G7Mult;
				float cdm = cd * (trait == CrystalTrait.Fixation && InlayEffects.ClassOf(e) == InlayClass.C ? CrystalTraits.FixationInlayCooldownMult : 1f);
				list.Add((e, s, cdm));
			}
			return list;
		}

		private static float TierFactor(int tier) => tier switch {
			<= 1 => 0f,
			2 => 0.5f,
			3 => 1f,
			_ => CrystalTraits.InlayTier4Mult,
		};

		private void Add(InlayEffect e, float s, float cd)
		{
			if (e == InlayEffect.None || s <= 0f)
				return;
			if (InlayEffects.ClassOf(e) == InlayClass.A)
				s = Math.Min(s, MaxClassAStrength);
			Any = true;
			if (s > strength[(int)e]) {
				strength[(int)e] = s;
				cooldown[(int)e] = cd;
			}
		}
	}
}
