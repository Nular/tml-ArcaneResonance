using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Research;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>What a circle does once placed (chosen-design 9, form "阵").</summary>
	public enum CircleKind : byte
	{
		/// <summary>陷阱: ground circle, bursts once when an enemy steps in.</summary>
		Trap,
		/// <summary>增幅环: upright ring in the air; magic projectiles flying through hit harder, allies inside get the environment zone.</summary>
		Amp,
		/// <summary>增益区: ground circle; allies inside regenerate and take less damage, enemies inside take the chain's effects.</summary>
		Zone,
	}

	/// <summary>
	/// The three "阵" form glyphs of A3 and every number they use (one table, like SpellBalance).
	/// A3 may not edit Common/Casting, so the three <see cref="GlyphDef"/>s live here and integration appends them to
	/// GlyphTable (docs/dev/m2/m2-a3.md "需集成" #1).
	/// shortcut: the GlyphId values 25-27 are placeholders right after A2's 25 glyphs; integration sets the final values
	/// when it merges A2's GlyphId enum. Until then GlyphTable.Get returns null for them and the book cannot cast them.
	/// </summary>
	public sealed class CircleGlyphs : ModSystem
	{
		public const GlyphId Trap = (GlyphId)25;
		public const GlyphId Amp = (GlyphId)26;
		public const GlyphId Zone = (GlyphId)27;

		// Research ids (A3 prefix A.M2u., plan.md 2.3).
		public const string ResearchTrap = "A.M2u.CircleTrap";
		public const string ResearchAmp = "A.M2u.CircleAmp";
		public const string ResearchZone = "A.M2u.CircleZone";

		/// <summary>Live circles per player, any kind (chosen-design 9: "最多 3 个"). The 4th replaces the oldest.</summary>
		public const int MaxPerPlayer = 3;

		/// <summary>Farthest a circle can be placed from the caster, in pixels (20 tiles).</summary>
		public const float PlaceRange = 16f * 20f;

		/// <summary>Defs to append to GlyphTable. Forms: the first glyph of a chain.</summary>
		public static readonly GlyphDef[] Defs = {
			new(Trap, GlyphKind.Form, ResearchTrap, AspectRegistry.Chaos, 8),
			new(Amp, GlyphKind.Form, ResearchAmp, AspectRegistry.Order, 10),
			new(Zone, GlyphKind.Form, ResearchZone, AspectRegistry.Life, 10),
		};

		public static bool IsCircle(GlyphId g) => g == Trap || g == Amp || g == Zone;

		public static CircleKind KindOf(GlyphId g) => g == Amp ? CircleKind.Amp : g == Zone ? CircleKind.Zone : CircleKind.Trap;

		/// <summary>Def by id: GlyphTable first (after integration), else this file's copy.</summary>
		public static GlyphDef Get(GlyphId g)
		{
			GlyphDef d = GlyphTable.Get(g);
			if (d != null)
				return d;
			foreach (GlyphDef c in Defs) {
				if (c.Id == g)
					return c;
			}
			return null;
		}

		// ---- numbers [estimate, hand-test] ----

		/// <summary>Seconds a circle lasts before it fades (trap: until it fires or this runs out).</summary>
		public static int LifeTicks(CircleKind kind, int stage) => kind switch {
			CircleKind.Trap => 60 * 30,
			CircleKind.Amp => 60 * (5 + 3 * stage),   // 8 / 11 / 14 s
			_ => 60 * (6 + 4 * stage),                 // 10 / 14 / 18 s
		};

		/// <summary>Radius in pixels.</summary>
		public static float Radius(CircleKind kind, int stage) => 16f * kind switch {
			CircleKind.Trap => 2f + 0.5f * stage,      // 2.5 / 3 / 3.5 tiles
			CircleKind.Amp => 2f + 1f * stage,         // 3 / 4 / 5
			_ => 3f + 1f * stage,                      // 4 / 5 / 6
		};

		/// <summary>Whole-cast damage multiplier on top of SpellCaster.CastDamage (trap: one burst; zone: all pulses together).</summary>
		public static float DamageMult(CircleKind kind) => kind switch {
			CircleKind.Trap => 1.6f, // must be set up in advance
			CircleKind.Zone => 0.6f, // the zone mostly buffs
			_ => 0f,                 // the ring deals no damage itself
		};

		/// <summary>Trap: ticks after placing before it can fire.</summary>
		public const int TrapArmTicks = 30;

		/// <summary>Zone: ticks between damage pulses on enemies inside (only when the chain has effects).</summary>
		public const int ZonePulseTicks = 60;

		/// <summary>Amp ring: environment-zone bonus (fraction) for allies inside and for projectiles flying through.</summary>
		public static float AmpBonus(int stage) => 0.04f + 0.02f * stage; // 6 / 8 / 10 %, capped by ArcaneZones.EnvCap

		/// <summary>Zone: life regen in HP per second, capped by ArcaneLimits.ClampLifeRegen.</summary>
		public static float ZoneRegen(int stage) => 1f + stage;               // 2 / 3 / 4

		/// <summary>Zone: damage reduction, capped by ArcaneLimits.ClampDamageReduction.</summary>
		public static float ZoneDefense(int stage) => 0.02f + 0.02f * stage;  // 4 / 6 / 8 %

		public override void OnModLoad()
		{
			ResearchIds.RegisterM2(ResearchTrap, ResearchAmp, ResearchZone);
		}

		public override void SetStaticDefaults()
		{
			// Glyph names share the research-name key (GlyphDef.DisplayName); register the English default first.
			GlyphName(ResearchTrap, "Trap Circle");
			GlyphName(ResearchAmp, "Amplifying Ring");
			GlyphName(ResearchZone, "Blessing Zone");
		}

		private void GlyphName(string id, string english) =>
			Mod.GetLocalization($"Research.Names.{id.Replace('.', '_')}", () => english);
	}
}
