using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Research;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Common.Casting
{
	/// <summary>
	/// Glyph ids (chosen-design 9, 11.1). M1 had 0-7; M2-A2 adds 8-24 (25 glyphs in all) and reserves 25 for A3's circle form.
	/// Values are packed into projectile ai (6 bits each since M3-g1, m3-glyph-combo 7.2: ids 28-52 are reserved for the
	/// combination system's new forms, effects and control glyphs, none of them added yet) and saved in books as packed
	/// chains: never renumber.
	/// </summary>
	public enum GlyphId : byte
	{
		// Forms (M1)
		Bolt = 0,
		Touch = 1,
		Self = 2,
		Strike = 3,
		// Effects (M1)
		Ignite = 4,
		Freeze = 5,
		Dig = 6,
		Push = 7,
		// Form (M2)
		Foot = 8,
		// Effects (M2)
		Heal = 9,
		Disrupt = 10,
		Soak = 11,
		Drain = 12,
		Pull = 13,
		Light = 14,
		Corrode = 15,
		Root = 16,
		Gust = 17,
		Shatter = 18,
		Purify = 19,
		// Enhancements (M2)
		Area = 20,
		Split = 21,
		Seek = 22,
		Delay = 23,
		Chain = 24,
		// Forms "阵" (plan.md 4.2 A3). Data lives here; casting goes through <see cref="SpellCasterHooks.CastCircle"/>, set by A3.
		/// <summary>陷阱阵: ground circle, bursts once when an enemy steps in.</summary>
		CircleTrap = 25,
		/// <summary>增幅环: upright ring, buffs magic projectiles flying through.</summary>
		CircleAmp = 26,
		/// <summary>增益区: ground zone, buffs allies and pulses the chain's effects on enemies.</summary>
		CircleZone = 27,
		// 28-31, 39-52 still reserved for m3-glyph-combo's content-group forms/effects/seals (M3-systems 5.2): not
		// implemented yet. 32-38 are M3-g3's 5 control glyphs (双诵/三诵/顿) and 2 enhancements (疾/重) plus the 2
		// trigger glyphs (触发/定时), m3-glyph-combo 2.3.
		/// <summary>疾 (<see cref="GlyphKind.Enhance"/>): bolt speed x1.5, damage x0.9 (m3-glyph-combo 2.3).</summary>
		Haste = 32,
		/// <summary>重 (<see cref="GlyphKind.Enhance"/>): damage x1.25, bolt speed x0.8 (m3-glyph-combo 2.3).</summary>
		Heavy = 33,
		/// <summary>双诵 (<see cref="GlyphKind.Control"/>): the next 2 items read into this same release (m3-glyph-combo 3.2).</summary>
		DoubleCast = 34,
		/// <summary>三诵 (<see cref="GlyphKind.Control"/>): the next 3 items read into this same release.</summary>
		TripleCast = 35,
		/// <summary>顿 (<see cref="GlyphKind.Control"/>): ends the read that is currently running early.</summary>
		Pause = 36,
		/// <summary>触发 (<see cref="GlyphKind.Trigger"/>): the sentence's own primary projectiles each release a
		/// sub-clause on their own first hit (m3-glyph-combo 3.4). Occupies one of the sentence's 3 modifier slots.</summary>
		Trigger = 37,
		/// <summary>定时 (<see cref="GlyphKind.Trigger"/>): releases a sub-clause <see cref="SpellBalance.TimerTicks"/>
		/// ticks after the sentence's bolt is cast (投射 only).</summary>
		Timer = 38,
		// ---- M3-g5 / T2-G (m3-glyph-combo 2.3, m3-systems 5.2): 4 forms / enhancements, 6 effects, 4 seals ----
		/// <summary>射线 (<see cref="GlyphKind.Form"/>, H1): a held beam in front of the caster for a short time.</summary>
		Ray = 28,
		/// <summary>环绕 (<see cref="GlyphKind.Form"/>, H1): runes circling the caster for a few seconds.</summary>
		Orbit = 29,
		/// <summary>召唤 (<see cref="GlyphKind.Form"/>, H3): a familiar that throws the sentence's effects as small bolts.</summary>
		Summon = 30,
		/// <summary>相位 (<see cref="GlyphKind.Enhance"/>, H3): the bolt / ray passes through walls.</summary>
		Phase = 31,
		/// <summary>霜凝 (<see cref="GlyphKind.Effect"/>, 霜): stacking cold; the third stack freezes.</summary>
		Frost = 39,
		/// <summary>雾隐 (<see cref="GlyphKind.Effect"/>, 雾): blinds the enemy (less contact damage) and thins the caster's aggro.</summary>
		Mist = 40,
		/// <summary>晶刺 (<see cref="GlyphKind.Effect"/>, 晶构): crystal spikes rise under the enemy a moment later and pin it.</summary>
		Thorn = 41,
		/// <summary>腐朽 (<see cref="GlyphKind.Effect"/>, 腐): the enemy's defense melts one point per second, up to 10.</summary>
		Decay = 42,
		/// <summary>雷殛 (<see cref="GlyphKind.Effect"/>, 暴): charges the enemy; the next hit arcs to other enemies nearby.</summary>
		Thunder = 43,
		/// <summary>灵缚 (<see cref="GlyphKind.Effect"/>, 灵): leashes the enemy to where it was hit.</summary>
		Bind = 44,
		/// <summary>回响 (<see cref="GlyphKind.Seal"/>, H1): a chance to replay the release 0.6 s later at half damage.</summary>
		Echo = 45,
		/// <summary>超载 (<see cref="GlyphKind.Seal"/>, H2): allows a 4th charge stage.</summary>
		Overload = 46,
		/// <summary>转魔 (<see cref="GlyphKind.Seal"/>, H2): adds the book core's aspect effect to every sentence of the page.</summary>
		Convert = 47,
		/// <summary>契约 (<see cref="GlyphKind.Seal"/>, H3): casting costs 3% of max life, damage +3%.</summary>
		Pact = 48,
		// ---- M4 T0 (plan 2.2 0-6): ids only, no GlyphDef row yet; T2-B adds the rows. Get(id) is null until then. Only 62 is still free. ----
		/// <summary>焚日 (Seal, ultimate, solar): M4 T2-B.</summary>
		Sunfall = 49,
		/// <summary>碎星 (Seal, ultimate, vortex): M4 T2-B.</summary>
		Starshatter = 50,
		/// <summary>星云坠 (Seal, ultimate, nebula): M4 T2-B.</summary>
		NebulaFall = 51,
		/// <summary>星陨 (Seal, ultimate, stardust): M4 T2-B.</summary>
		Starfall = 52,
		/// <summary>吞池 (Seal): a mana pool pays part of each cast. Network message PoolPay, not PoolDraw (a crystal trait name).</summary>
		PoolSwallow = 53,
		/// <summary>逆时 (forbidden): M4 T2-B.</summary>
		Rewind = 54,
		/// <summary>虚步 (forbidden): M4 T2-B.</summary>
		VoidStep = 55,
		/// <summary>群盲 (forbidden): M4 T2-B.</summary>
		Blindcrowd = 56,
		/// <summary>噬灵 (forbidden): M4 T2-B.</summary>
		SoulEat = 57,
		/// <summary>星蚀 (forbidden): M4 T2-B.</summary>
		Eclipse = 58,
		/// <summary>名之缄 (forbidden): M4 T2-B.</summary>
		NameSeal = 59,
		/// <summary>铭痕 (<see cref="GlyphKind.Enhance"/>): part of the hit is stored on the enemy as marks that burn (Content/Glyphs/EtchRules).</summary>
		Etch = 60,
		/// <summary>引爆 (<see cref="GlyphKind.Effect"/>): the hit spends every mark of this player on the enemy at once.</summary>
		Detonate = 61,
		None = 63,
	}

	public enum GlyphKind : byte
	{
		Form,
		Effect,
		/// <summary>增强: changes how the form and effects behave (range, split, homing, delay, chain).</summary>
		Enhance,
		/// <summary>诵 (M3-g3): a standalone page item between sentences, not a sentence modifier (double/triple cast, pause).</summary>
		Control,
		/// <summary>引 (M3-g3): a sentence modifier that attaches a sub-clause, read off the page right after this sentence (触发/定时).</summary>
		Trigger,
		/// <summary>印 (M3-g5 / T2-G): lives in the page's seal slot (<see cref="SpellBalance.SealSlotsFor"/>), not in a cell; acts on the whole page.</summary>
		Seal,
	}

	/// <summary>Static data of one glyph.</summary>
	public sealed class GlyphDef
	{
		public GlyphId Id { get; }
		public GlyphKind Kind { get; }
		public string ResearchId { get; }
		/// <summary>Aspect of the glyph: decides the colour without a book core, and the core match (-10% mana, body-zone bonus).</summary>
		public int Aspect { get; }
		/// <summary>Mana at stage 1. Forms carry the base cost, effects and enhancements add to it.</summary>
		public int Mana { get; }

		/// <summary>
		/// This glyph's own tick delay inside a release's D (m3-glyph-combo 2.2, 3.6, 7.3): every M1/M2 form defaults
		/// to <see cref="SpellBalance.FormDelayTicks"/> and every other old glyph to 0, kept for every glyph added
		/// before M3-g3. A new glyph (control / trigger / M3-g3's two enhancements) sets its own value in the table below.
		/// </summary>
		public int Delay { get; }

		/// <summary>M4 (m4-systems 2): a forbidden glyph. Casting it costs insight (see InsightApi). false for every M1-M3 glyph.</summary>
		public bool Forbidden { get; init; }

		/// <summary>M4 (m4-systems 3): an ultimate glyph (焚日 / 碎星 / 星云坠 / 星陨). false for every M1-M3 glyph.</summary>
		public bool Ultimate { get; init; }

		private readonly string english;

		/// <summary>Rune frame: 0-7 in <see cref="Fx.FxTextures.Runes"/>, 8 and up in the glyph rune sheet (see Content/Glyphs/GlyphRunes).</summary>
		public int Rune => (int)Id;

		/// <summary>Shared with the research condition text: Research.Names.A_Glyph_Bolt, Research.Names.A_M2g_Foot etc.</summary>
		public LocalizedText DisplayName =>
			ResearchId.StartsWith(M3GText.GlyphPrefix, System.StringComparison.Ordinal)
				? M3GText.Get("Glyph." + Id, english) // T2-G's own hjson (Mods.ArcaneResonance.M3G.Glyph.*), not the shared Research.Names block
				: M4BText.IsOwnGlyph(ResearchId)
					? M4BText.Get("Glyph." + Id, english) // M4 T2-B's own hjson (Mods.ArcaneResonance.M4B.Glyph.*)
					: ModContent.GetInstance<ArcaneResonance>().GetLocalization($"Research.Names.{ResearchId.Replace('.', '_')}", () => english);

		internal GlyphDef(GlyphId id, GlyphKind kind, string research, int aspect, int mana, string englishName = null, int? delay = null)
		{
			Id = id;
			Kind = kind;
			ResearchId = research;
			Aspect = aspect;
			Mana = mana;
			english = englishName ?? id.ToString();
			Delay = delay ?? (kind == GlyphKind.Form ? SpellBalance.FormDelayTicks : 0);
		}
	}

	public static class GlyphTable
	{
		private static readonly GlyphDef[] defs = {
			new(GlyphId.Bolt, GlyphKind.Form, ResearchIds.GlyphBolt, AspectRegistry.Order, 5),
			new(GlyphId.Touch, GlyphKind.Form, ResearchIds.GlyphTouch, AspectRegistry.Life, 4),
			new(GlyphId.Self, GlyphKind.Form, ResearchIds.GlyphSelf, AspectRegistry.Void, 10),
			new(GlyphId.Strike, GlyphKind.Form, ResearchIds.GlyphStrike, AspectRegistry.Chaos, 8),
			new(GlyphId.Ignite, GlyphKind.Effect, ResearchIds.GlyphIgnite, AspectRegistry.Fire, 1),
			new(GlyphId.Freeze, GlyphKind.Effect, ResearchIds.GlyphFreeze, AspectRegistry.Water, 2),
			new(GlyphId.Dig, GlyphKind.Effect, ResearchIds.GlyphDig, AspectRegistry.Earth, 1),
			new(GlyphId.Push, GlyphKind.Effect, ResearchIds.GlyphPush, AspectRegistry.Air, 1),
			// ---- M2-A2 ----
			new(GlyphId.Foot, GlyphKind.Form, GlyphResearchIds.Foot, AspectRegistry.Earth, 7, "Underfoot"),
			new(GlyphId.Heal, GlyphKind.Effect, GlyphResearchIds.Heal, AspectRegistry.Life, 3, "Mend"),
			new(GlyphId.Disrupt, GlyphKind.Effect, GlyphResearchIds.Disrupt, AspectRegistry.Chaos, 2, "Disrupt"),
			new(GlyphId.Soak, GlyphKind.Effect, GlyphResearchIds.Soak, AspectRegistry.Water, 1, "Soak"),
			new(GlyphId.Drain, GlyphKind.Effect, GlyphResearchIds.Drain, AspectRegistry.Void, 2, "Drain"),
			new(GlyphId.Pull, GlyphKind.Effect, GlyphResearchIds.Pull, AspectRegistry.Earth, 2, "Pull"),
			new(GlyphId.Light, GlyphKind.Effect, GlyphResearchIds.Light, AspectRegistry.Fire, 2, "Radiance"),
			new(GlyphId.Corrode, GlyphKind.Effect, GlyphResearchIds.Corrode, AspectRegistry.Chaos, 2, "Corrode"),
			new(GlyphId.Root, GlyphKind.Effect, GlyphResearchIds.Root, AspectRegistry.Life, 2, "Root"),
			new(GlyphId.Gust, GlyphKind.Effect, GlyphResearchIds.Gust, AspectRegistry.Air, 1, "Updraft"),
			new(GlyphId.Shatter, GlyphKind.Effect, GlyphResearchIds.Shatter, AspectRegistry.Earth, 2, "Shatter"),
			new(GlyphId.Purify, GlyphKind.Effect, GlyphResearchIds.Purify, AspectRegistry.Order, 2, "Purify"),
			new(GlyphId.Area, GlyphKind.Enhance, GlyphResearchIds.Area, AspectRegistry.Order, 3, "Widen"),
			new(GlyphId.Split, GlyphKind.Enhance, GlyphResearchIds.Split, AspectRegistry.Chaos, 5, "Split"),
			new(GlyphId.Seek, GlyphKind.Enhance, GlyphResearchIds.Seek, AspectRegistry.Air, 3, "Seek"),
			new(GlyphId.Delay, GlyphKind.Enhance, GlyphResearchIds.Delay, AspectRegistry.Void, 2, "Delay"),
			new(GlyphId.Chain, GlyphKind.Enhance, GlyphResearchIds.Chain, AspectRegistry.Air, 5, "Chain"),
			// ---- M2-A3 circles (behaviour in Content/Glyphs/Circle*) ----
			new(GlyphId.CircleTrap, GlyphKind.Form, GlyphResearchIds.CircleTrap, AspectRegistry.Chaos, 8, "Trap Circle"),
			new(GlyphId.CircleAmp, GlyphKind.Form, GlyphResearchIds.CircleAmp, AspectRegistry.Order, 10, "Amplifying Ring"),
			new(GlyphId.CircleZone, GlyphKind.Form, GlyphResearchIds.CircleZone, AspectRegistry.Life, 10, "Blessing Zone"),
			// ---- M3-g3 (m3-glyph-combo 2.3, 10 step 3): 2 enhancements, 3 diviners (诵), 2 triggers (引) ----
			new(GlyphId.Haste, GlyphKind.Enhance, GlyphResearchIds.Haste, AspectRegistry.Air, 2, "Haste", delay: -4),
			new(GlyphId.Heavy, GlyphKind.Enhance, GlyphResearchIds.Heavy, AspectRegistry.Earth, 4, "Weight", delay: 6),
			new(GlyphId.DoubleCast, GlyphKind.Control, GlyphResearchIds.DoubleCast, AspectRegistry.Order, 3, "Double Cast", delay: 2),
			new(GlyphId.TripleCast, GlyphKind.Control, GlyphResearchIds.TripleCast, AspectRegistry.Order, 6, "Triple Cast", delay: 4),
			new(GlyphId.Pause, GlyphKind.Control, GlyphResearchIds.Pause, AspectRegistry.Void, 0, "Pause", delay: 0),
			new(GlyphId.Trigger, GlyphKind.Trigger, GlyphResearchIds.Trigger, AspectRegistry.Chaos, 3, "Trigger", delay: 2),
			new(GlyphId.Timer, GlyphKind.Trigger, GlyphResearchIds.Timer, AspectRegistry.Order, 3, "Timer", delay: 2),
			// ---- M3-g5 / T2-G (m3-glyph-combo 2.3 table; ids 28-31 and 39-48). Aspect ids 10-16 are fixed by AspectRegistry.EnsureBase's registration order. ----
			new(GlyphId.Ray, GlyphKind.Form, M3GIds.Ray, AspectRegistry.Order, 6, "Ray"),
			new(GlyphId.Orbit, GlyphKind.Form, M3GIds.Orbit, AspectRegistry.Air, 6, "Orbit"),
			new(GlyphId.Summon, GlyphKind.Form, M3GIds.Summon, AspectRegistry.Life, 9, "Familiar"),
			new(GlyphId.Phase, GlyphKind.Enhance, M3GIds.Phase, AspectRegistry.Void, 3, "Phase"),
			new(GlyphId.Frost, GlyphKind.Effect, M3GIds.Frost, M3GIds.AspectFrost, 3, "Rime"),
			new(GlyphId.Mist, GlyphKind.Effect, M3GIds.Mist, M3GIds.AspectMist, 2, "Veil of Mist"),
			new(GlyphId.Thorn, GlyphKind.Effect, M3GIds.Thorn, M3GIds.AspectCrystalline, 3, "Crystal Thorn"),
			new(GlyphId.Decay, GlyphKind.Effect, M3GIds.Decay, M3GIds.AspectDecay, 3, "Decay"),
			new(GlyphId.Thunder, GlyphKind.Effect, M3GIds.Thunder, M3GIds.AspectStorm, 3, "Stormstrike"),
			new(GlyphId.Bind, GlyphKind.Effect, M3GIds.Bind, M3GIds.AspectSpirit, 3, "Spirit Bind"),
			// Seals carry no mana of their own (they are not part of a sentence); they never enter a page cell, so Delay stays 0.
			new(GlyphId.Echo, GlyphKind.Seal, M3GIds.Echo, AspectRegistry.Order, 0, "Echo"),
			new(GlyphId.Overload, GlyphKind.Seal, M3GIds.Overload, AspectRegistry.Chaos, 0, "Overload"),
			new(GlyphId.Convert, GlyphKind.Seal, M3GIds.Convert, AspectRegistry.Life, 0, "Transmute"),
			new(GlyphId.Pact, GlyphKind.Seal, M3GIds.Pact, AspectRegistry.Void, 0, "Pact"),
			// ---- M4 T2-B (m4-systems 2, 3). Ultimates and the pool swallow are seals (印位); the forbidden glyphs keep their own kind
			// (逆时 诵, 虚步 形, 群盲 效, 噬灵 效, 星蚀 形, 名之缄 印). Aspect of each: pillar aspect for the ultimates, 水 for the pool,
			// the table of m4-systems 2.2 for the forbidden ones. Seals carry no mana of their own, so Mana stays 0 for them. ----
			new(GlyphId.Sunfall, GlyphKind.Seal, M4Ids.GlyphSunfall, AspectRegistry.Fire, 0, "Sunfall") { Ultimate = true },
			new(GlyphId.Starshatter, GlyphKind.Seal, M4Ids.GlyphStarshatter, AspectRegistry.Air, 0, "Starshatter") { Ultimate = true },
			new(GlyphId.NebulaFall, GlyphKind.Seal, M4Ids.GlyphNebulaFall, AspectRegistry.Chaos, 0, "Nebula Fall") { Ultimate = true },
			new(GlyphId.Starfall, GlyphKind.Seal, M4Ids.GlyphStarfall, AspectRegistry.Order, 0, "Starfall") { Ultimate = true },
			new(GlyphId.PoolSwallow, GlyphKind.Seal, M4Ids.GlyphPoolSwallow, AspectRegistry.Water, 0, "Pool Swallow"),
			new(GlyphId.Rewind, GlyphKind.Control, M4Ids.GlyphRewind, AspectRegistry.Chaos, 4, "Rewind", delay: 4) { Forbidden = true },
			new(GlyphId.VoidStep, GlyphKind.Form, M4Ids.GlyphVoidStep, AspectRegistry.Void, 8, "Void Step", delay: 10) { Forbidden = true },
			new(GlyphId.Blindcrowd, GlyphKind.Effect, M4Ids.GlyphBlindcrowd, AspectRegistry.Chaos, 3, "Blind the Crowd") { Forbidden = true },
			new(GlyphId.SoulEat, GlyphKind.Effect, M4Ids.GlyphSoulEat, M3GIds.AspectSpirit, 3, "Soul Eater") { Forbidden = true },
			new(GlyphId.Eclipse, GlyphKind.Form, M4Ids.GlyphEclipse, M4BIds.AspectAether, 10, "Eclipse", delay: 12) { Forbidden = true },
			new(GlyphId.NameSeal, GlyphKind.Seal, M4Ids.GlyphNameSeal, AspectRegistry.Void, 0, "Name Seal") { Forbidden = true },
			// ---- marks: learned with the other deep glyphs ----
			new(GlyphId.Etch, GlyphKind.Enhance, GlyphResearchIds.Etch, AspectRegistry.Order, 3, "Etch", delay: 2),
			new(GlyphId.Detonate, GlyphKind.Effect, GlyphResearchIds.Detonate, AspectRegistry.Fire, 3, "Detonate", delay: 2),
		};

		/// <summary>Glyphs implemented by A1/A2: ids 0..24 (25 glyphs, counted by the body zone). The circles 25-27 come after.</summary>
		public const int Count = 25;

		/// <summary>Every defined glyph, circles included, in id order.</summary>
		public static IReadOnlyList<GlyphDef> All => defs;

		/// <summary>
		/// Indexed by raw id (fix, found while wiring up M3-g3's palette lanes): <see cref="defs"/> is declared in a
		/// mix of dense (0-27) and sparse (32-38, gap at 28-31) id order, so <c>defs[(int)id]</c> stopped being the
		/// right lookup the moment a non-contiguous id was added. Built once from <see cref="defs"/>, keyed by
		/// <see cref="GlyphDef.Id"/> itself, so a future gap (or reordering) can never silently return the wrong glyph.
		/// </summary>
		private static readonly GlyphDef[] byId = BuildById();

		private static GlyphDef[] BuildById()
		{
			var table = new GlyphDef[(int)GlyphId.None]; // 63: every real id is < None
			foreach (GlyphDef d in defs)
				table[(int)d.Id] = d;
			return table;
		}

		/// <summary>Null for <see cref="GlyphId.None"/> or an unknown value.</summary>
		public static GlyphDef Get(GlyphId id) => (int)id < byId.Length ? byId[(int)id] : null;

		public static bool IsKind(GlyphId id, GlyphKind kind) => Get(id)?.Kind == kind;

		/// <summary>Granted the first time a player holds a glyph book (design A.3: start with Bolt, Ignite, Push).</summary>
		public static readonly GlyphId[] Starter = { GlyphId.Bolt, GlyphId.Ignite, GlyphId.Push };
	}
}
