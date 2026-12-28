using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Content.Npcs;
using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Craft;
using ArcaneResonance.Content.Ritual.Craft.StarCore;
using ArcaneResonance.Content.Ritual.Arcana.Cultist;
using ArcaneResonance.Content.Ritual.Arcana.Empress;
using Microsoft.Xna.Framework;
using Terraria.ModLoader.IO;

// Rite selection matrix (round3-plan 2.2, T0 acceptance 4). Stub recipes carry the conditions of the real ones (M1 / M2 from the code,
// M3 from round3-plan 3.1); the selection itself is the mod's real RiteDiagram.PickAmong. OldPick is the order before M3 T0, to show
// which cells changed. T4 / T5 workers: add your recipe to the Domain / Mirror / Seal lists below and run again:
//   dotnet run --project tools\rite_matrix

const int Fire = 0, Water = 1, Earth = 2, Air = 3, Life = 4, Void = 5, Order = 6, Chaos = 7;

// ---- the world of one scenario (stub recipes read it) ----
// M4 T0 0-15: windless = the still-wind curse's time (|windSpeedTarget| < 0.1); site tags added by M4: space, temple, ocean, high, dungeon.
bool midnight = false; // M4 T4-b: the middle third of the night, the twilight veil's time (EmpressRite.IsMidnight, Main.time 10800..21600)
bool day = false, rain = false, dusk = false, newMoon = false, windless = false, moonEvent = false; // M4 T3: moonEvent = a Pumpkin or Frost Moon is on (the final moon rite's time)
var site = new HashSet<string>();
var carried = new HashSet<string>();

// ---- the aspect table (M4 T0: AspectRegistry needs a loaded mod to build itself, so it is filled by reflection with the same 18 entries, ids and parents as EnsureBase) ----
{
	Type reg = typeof(AspectRegistry);
	BindingFlags st = BindingFlags.NonPublic | BindingFlags.Static;
	var all = (List<AspectDef>)reg.GetField("all", st).GetValue(null);
	var byName = (Dictionary<string, AspectDef>)reg.GetField("byName", st).GetValue(null);
	var byParents = (Dictionary<(int, int), AspectDef>)reg.GetField("byParents", st).GetValue(null);
	(string name, int pa, int pb)[] defs = {
		("Fire", -1, -1), ("Water", -1, -1), ("Earth", -1, -1), ("Air", -1, -1), ("Life", -1, -1), ("Void", -1, -1), ("Order", -1, -1), ("Chaos", -1, -1),
		("Magma", 0, 2), ("Growth", 4, 1), ("Mist", 1, 3), ("Crystalline", 2, 6), ("Decay", 4, 5), ("Storm", 3, 7), ("Light", 0, 6), ("Spirit", 12, 10), ("Frost", 11, 1), ("Aether", 14, 15),
	};
	foreach ((string name, int pa, int pb) in defs) {
		var def = (AspectDef)Activator.CreateInstance(typeof(AspectDef), BindingFlags.NonPublic | BindingFlags.Instance, null, new object[] { name, Color.White, false, pa, pb }, null);
		typeof(AspectDef).GetProperty("Id").SetValue(def, all.Count);
		all.Add(def);
		byName[name] = def;
		if (pa >= 0)
			byParents[pa < pb ? (pa, pb) : (pb, pa)] = def;
	}
}
int AspectId(string name) => AspectRegistry.TryGet(name, out AspectDef d) ? d.Id : -1;

// ---- helpers ----
CrystalData Core(int a, int b, int tier) => new CrystalData(a, b, 80, tier);
CrystalData Star(int a, int b, int c) => new CrystalData(a, b, 80, 3, CrystalTrait.None, c);
bool Has(CrystalData c, int a) => c.Has(a);
// Aspects in common the way the sigil is matched (composites split, star core as it is): the mod's own Signatures.Match.
int M(CrystalData c, RiteForm form, params int[] aspects) => Signatures.Match(new Signature(aspects, form, 0, 0, null), new SigilData(c, form, false));
int Matches(CrystalData c, params int[] aspects) => aspects.Count(a => Has(c, a));

RiteRecipe Rec(RiteKind kind, string part, Func<CrystalData, bool> coreOk, Func<bool> time, Func<bool> siteOk, string[] offers, bool fallback = false) =>
	new RiteRecipe {
		Kind = kind,
		Key = kind.ToString(),
		CoreOk = coreOk,
		Time = time,
		Site = _ => siteOk(),
		Offerings = () => offers.Select(o => (o.GetHashCode(), 1)).ToArray(),
		Fallback = fallback,
		Part = part == "Stone" ? RitePartKind.StonePedestal : part == "Chain" ? RitePartKind.ChainStake : part == "Purify" ? RitePartKind.PurifyCore : part == "Qiyao" ? RitePartKind.QiyaoAltar : part == "Burst" ? RitePartKind.BurstPedestal : part == "Summon" ? RitePartKind.SummonBell : part == "Anchor" ? RitePartKind.AnchorPile : part == "SkyDial" ? RitePartKind.SkyDial : RitePartKind.MirrorPedestal,
	};

var offerNames = new Dictionary<RiteKind, string[]>();
RiteRecipe Make(RiteKind kind, string part, Func<CrystalData, bool> coreOk, Func<bool> time, Func<bool> siteOk, string[] offers, bool fallback = false)
{
	offerNames[kind] = offers;
	return Rec(kind, part, coreOk, time, siteOk, offers, fallback);
}

// ---- Domain form (stone pedestal). Registration order: M1, M2, then M3. ----
List<RiteRecipe> domain = null;
bool OtherDomainAccepts(CrystalData core, RiteKind self) =>
	domain.Any(r => r.Kind != self && !r.Fallback && r.CoreOk != null && r.CoreOk(core)) || Matches(core, Earth, Water) >= 2; // 重山印 has no CoreOk: its signature (土·水) is what counts
domain = new List<RiteRecipe> {
	Make(RiteKind.MountainSeal, "Stone", null, () => rain, () => site.Contains("surface"), new[] { "Gel", "Mud", "MossTonic" }),
	Make(RiteKind.Hearth, "Stone", c => Has(c, Fire) && Has(c, Life), () => rain, () => site.Contains("snow"), new[] { "Wood", "Fireblossom", "HeartyBroth" }),
	Make(RiteKind.SleepCloud, "Stone", c => Has(c, Life), () => day, () => site.Contains("jungle"), new[] { "JungleSpores", "Hive", "Honey", "Smokedew" }),
	Make(RiteKind.CrimsonTide, "Stone", c => Matches(c, Chaos, Life) >= 2, () => !day, () => site.Contains("surface"), new[] { "BloodWater", "ZombieArm", "SoulSealCommon" }),
	Make(RiteKind.Withering, "Stone", c => Matches(c, Life, Void) >= 2, () => true, () => site.Contains("undergroundJungle"), new[] { "WitherBloom", "Chlorophyte", "Bone" }),
	Make(RiteKind.RustRain, "Stone", c => Matches(c, Earth, Water) >= 2, () => rain && !day, () => site.Contains("underground"), new[] { "IronBar", "RustDraught", "SoulOfMight" }),
	Make(RiteKind.SeaVeil, "Stone", c => Matches(c, Water, Air) >= 2, () => rain, () => site.Contains("surface"), new[] { "WaterBucket", "MistDraught", "SoulOfFlight" }),
	Make(RiteKind.TuneToll, "Stone", c => Matches(c, Chaos, Void) >= 2, () => true, () => site.Contains("nearTower"), new[] { "OffKeyShard", "PurificationPowder" }),
	// M4 T0 (plan 3.2 stub parameters): the still-wind curse (无风 is a time that must hold), the twilight veil, the furnace heart (Frost Moon). Conditions are the plan's defaults, T4 / T5 replace them.
	// M4 T4-a: the real conditions of StillWindRite.cs (no wind = |windSpeedTarget| < 0.1, the ocean, truffle worm / 2 water buckets / 5 souls of flight). Preferred, as in the mod: the last tie
	// (neither the sea veil's rain nor the still wind holds, both sites do) goes to it whatever the registration order.
	Pref(Make(RiteKind.StillWind, "Stone", c => M(c, RiteForm.Domain, Water, Air) >= 2, () => windless, () => site.Contains("ocean"), new[] { "TruffleWorm", "WaterBucket", "SoulOfFlight" })),
	// M4 T4-b: the real twilight veil (EmpressRite): 律·火·风 matched 2+, midnight (night, middle third), hallowed ground, Prismatic Lacewing + 10 souls of light + 3 moonglow.
	Make(RiteKind.TwilightVeil, "Stone", c => M(c, RiteForm.Domain, Order, Fire, Air) >= 2, () => !day && midnight, () => site.Contains("hallow"), new[] { "EmpressButterfly", "SoulOfLight", "Moonglow" }),
	// M4 T5-a: the real hearth core (FrostHearthRite): 火·土 matched 2, any night, the surface, 20 hellstone / a bowl of soup / a soul seal.
	Make(RiteKind.FrostHearth, "Stone", c => M(c, RiteForm.Domain, Fire, Earth) >= 2, () => !day, () => site.Contains("surface"), new[] { "Hellstone", "BowlofSoup", "SoulSealCommon" }),
	// DomainBasic is registered here first on purpose: Fallback must keep it last whatever the order.
	Make(RiteKind.DomainBasic, "Stone", c => !c.IsEmpty && c.Tier >= 2 && !OtherDomainAccepts(c, RiteKind.DomainBasic), () => true, () => true, new[] { "Stone", "Mossbell" }, fallback: true),
};
domain.Insert(0, domain[^1]);
domain.RemoveAt(domain.Count - 1);

// The generic arcana of M4 (plan 0-17 GenericCoreOk): no other non-fallback recipe on the same pedestal accepts the core. The signature check of the real rule is covered by CoreOk here, since every stub signature has one.
bool OtherAccepts(Func<List<RiteRecipe>> list, CrystalData core, RiteKind self) =>
	list().Any(r => r.Kind != self && !r.Fallback && r.CoreOk != null && r.CoreOk(core));

// ---- Mirror form (mirror pedestal) ----
List<RiteRecipe> mirror = null;
mirror = new List<RiteRecipe> {
	Make(RiteKind.MirrorVeil, "Mirror", null, () => !day, () => site.Contains("surface"), new[] { "Glass", "Amethyst", "FireOrderDraught" }),
	Make(RiteKind.TrueSight, "Mirror", c => Has(c, Void), () => !day, () => site.Contains("crimson"), new[] { "Vertebrae", "Crimtane", "BrightEye", "Deathweed" }),
	Make(RiteKind.TwinPrism, "Mirror", c => Matches(c, Fire, Order) >= 2 && c.Tier >= 3, () => !day, () => site.Contains("surface"), new[] { "SoulOfLight", "CrystalShard", "Glass" }),
	Make(RiteKind.FalseSun, "Mirror", c => Matches(c, Fire, Order) >= 2, () => day, () => site.Contains("surface"), new[] { "GoldBar", "Fireblossom", "FireOrderDraught" }),
	// M4 T0: the generic mirror (T5-c): tier 2+, and a core no mirror-form recipe wants. Fallback.
	Make(RiteKind.MirrorBasic, "Mirror", c => !c.IsEmpty && c.Tier >= 2 && !OtherAccepts(() => mirror, c, RiteKind.MirrorBasic), () => true, () => true, new[] { "Glass", "Sapphire" }, fallback: true), // M4 T5-c: the real offerings (20 glass, 1 sapphire)
};

// ---- Seal form (chain stake). T4-a added GearLock (律·土, night, a wire between the stakes, cogs / soul of fright / wire). The other three are the M2 recipes. ----
List<RiteRecipe> seal = null;
seal = new List<RiteRecipe> {
	Make(RiteKind.VeinChain, "Chain", c => Has(c, Void), () => !day && newMoon, () => site.Contains("corrupt"), new[] { "RottenChunk", "DemoniteOre", "SoulSealShatter" }),
	Make(RiteKind.Requiem, "Chain", c => Has(c, Life), () => dusk, () => site.Contains("dungeon"), new[] { "Bone", "HealingPotion" }),
	Make(RiteKind.BrokenPath, "Chain", c => Matches(c, Order, Earth) >= 2, () => day, () => site.Contains("surface"), new[] { "Stone", "TatteredCloth", "OrderDraught" }),
	Make(RiteKind.GearLock, "Chain", c => Matches(c, Order, Earth) >= 2, () => !day, () => site.Contains("wire"), new[] { "Cog", "SoulOfFright", "Wire" }),
	// T5-b: the guard of the Old One's Army ward: 律·土 as well, any hour, an Eternia Crystal stand within 30 tiles, guard draught and stone.
	Make(RiteKind.CrystalGuard, "Chain", c => Matches(c, Order, Earth) >= 2, () => true, () => site.Contains("stand"), new[] { "GuardDraught", "Stone" }),
	// M4 T0 (plan 3.2): the sky seal needs a star core that matches all 3 (虚·律·乱) on a new-moon night in space; the golem writ (土·火·律, day, temple); the magnetic chaos ward (乱·律);
	// the generic bind (T5-b). Seal form. The star core is checked with the sigil match, exactly as the real CoreOk will.
	Make(RiteKind.SkySeal, "Chain", c => c.IsStarCore && M(c, RiteForm.Seal, Void, Order, Chaos) == 3, () => !day && newMoon, () => site.Contains("space"), new[] { "SolarFragment", "VortexFragment", "NebulaFragment", "StardustFragment", "EmberSolar", "EmberVortex", "EmberNebula", "EmberStardust", "CelestialDraught" }),
	// M4 T4-a: the real conditions of GolemEdictRite.cs (day, the core in front of a temple wall, 30 Lihzahrd bricks / 10 sunplate blocks / 1 power cell; 熔·律 matches all three).
	Make(RiteKind.GolemBrickWrit, "Chain", c => M(c, RiteForm.Seal, Earth, Fire, Order) >= 2, () => day, () => site.Contains("temple"), new[] { "LihzahrdBrick", "SunplateBlock", "LihzahrdPowerCell" }),
	// M4 T5-a: the real magnetic chaos ward (MagnetChaosRite): 乱·律 matched 2, any time, the core above half of the surface depth, 50 wire / 10 meteorite bars / an order draught.
	Make(RiteKind.MagnetChaosWard, "Chain", c => M(c, RiteForm.Seal, Chaos, Order) >= 2, () => true, () => site.Contains("high"), new[] { "Wire", "MeteoriteBar", "OrderDraught" }),
	Make(RiteKind.BindBasic, "Chain", c => !c.IsEmpty && c.Tier >= 2 && !OtherAccepts(() => seal, c, RiteKind.BindBasic), () => true, () => true, new[] { "IronBar", "Chain" }, fallback: true),
};

// ---- Burst form (三角基座). T4-b: the basic burst (M2, no core, no CoreOk) and the Queen Slime's shard chime. ----
var burst = new List<RiteRecipe> {
	Make(RiteKind.BurstBasic, "Burst", null, () => true, () => true, new[] { "FallenStar", "Bomb", "Torch" }),
	Make(RiteKind.CrystalFork, "Burst", c => Matches(c, Chaos, Order) >= 2 && c.Tier >= 3, () => day, () => site.Contains("hallow"), new[] { "PinkGel", "CrystalShard" }),
	// M4 T5-a: the real wet-wood curse (WetWoodRite): 水·生 matched 2, rain at night, the surface, 30 pumpkins / 20 ebonwood (shadewood in a crimson world) / 5 bottled water.
	Make(RiteKind.WetWoodCurse, "Burst", c => M(c, RiteForm.Burst, Water, Life) >= 2, () => rain && !day, () => site.Contains("surface"), new[] { "Pumpkin", "Ebonwood", "BottledWater" }),
};

// ---- Summon form (唤引铃座, new in M4): the true-name chant, the four pillars, the generic summon. Pillars and the chant share the 律·虚 core; offerings and site part them. ----
List<RiteRecipe> summon = null;
summon = new List<RiteRecipe> {
	// M4 T4-b: the real true-name chant (TrueNameSongRite): 虚·律 matched 2, any time, dungeon bricks around the core, 30 blue bricks + three souls. Preferred = true as in the mod: where it and the
	// stardust pillar are both fully prepared at the dungeon, the chant (the narrower one) wins whatever the registration order. The "lit half" gate is not part of the selection (Refusal / ExtraBlock).
	Pref(Make(RiteKind.TrueNameSong, "Summon", c => M(c, RiteForm.Summon, Void, Order) >= 2, () => true, () => site.Contains("dungeon"), new[] { "BlueBrick", "SoulOfFright", "SoulOfMight", "SoulOfSight" })),
	Make(RiteKind.PillarSolar, "Summon", c => M(c, RiteForm.Summon, Fire, Order) >= 2, () => true, () => true, new[] { "SolarFragment", "SoulOfFright", "SoulOfMight", "SoulOfSight" }),
	Make(RiteKind.PillarVortex, "Summon", c => M(c, RiteForm.Summon, Air, Order) >= 2, () => true, () => true, new[] { "VortexFragment", "SoulOfFright", "SoulOfMight", "SoulOfSight" }),
	Make(RiteKind.PillarNebula, "Summon", c => M(c, RiteForm.Summon, Chaos, Void) >= 2, () => true, () => true, new[] { "NebulaFragment", "SoulOfFright", "SoulOfMight", "SoulOfSight" }),
	Make(RiteKind.PillarStardust, "Summon", c => M(c, RiteForm.Summon, Order, Void) >= 2, () => true, () => true, new[] { "StardustFragment", "SoulOfFright", "SoulOfMight", "SoulOfSight" }),
	Make(RiteKind.SummonBasic, "Summon", c => !c.IsEmpty && c.Tier >= 2 && !OtherAccepts(() => summon, c, RiteKind.SummonBasic), () => true, () => true, new[] { "SoulOfNight", "ManaFlower" }, fallback: true), // M4 T5-c: the real offerings (3 souls of night, 1 mana flower)
};

// ---- Anchor form (镇渊铁桩): the M2 abyss nail (core has 熔), the node-creating rite (conditions are T2-D's: a stub that takes a tier 3 crystal), the generic anchor ----
List<RiteRecipe> anchor = null;
anchor = new List<RiteRecipe> {
	Make(RiteKind.AbyssNail, "Anchor", c => c.Has(AspectId("Magma")), () => true, () => site.Contains("underworld"), new[] { "Hellstone", "Obsidian" }),
	// M4 T3: the real node-creating rite of T2-D (RiteKind 90): tier 3+, no 熔 in the core, no time, site = 60 tiles from another node (always true here), offerings 5 lunar bars + 2 ley stakes + 1 order draught.
	Make(RiteKind.NodeCreate, "Anchor", c => !c.IsEmpty && c.Tier >= 3 && !c.Has(AspectId("Magma")), () => true, () => true, new[] { "LunarBar", "LeyStake", "OrderDraught" }),
	Make(RiteKind.AnchorBasic, "Anchor", c => !c.IsEmpty && c.Tier >= 2 && !OtherAccepts(() => anchor, c, RiteKind.AnchorBasic), () => true, () => true, new[] { "Stone", "IronBar" }, fallback: true), // M4 T5-c: the real offerings (50 stone, 5 iron bars)
};

// ---- Sky dial (M4 T2-D, rites 91-93): the real conditions. One pedestal type, no core; the offerings part the rites, then the time. Two complete sets: the first one registered (all three come from one OnModLoad, in this order, so the result is fixed). ----
List<RiteRecipe> sky = new List<RiteRecipe> {
	Make(RiteKind.CallMeteor, "SkyDial", null, () => !day, () => site.Contains("space"), new[] { "MeteoriteBar", "StardustFragment" }),
	Make(RiteKind.StarShower, "SkyDial", null, () => !day, () => site.Contains("space"), new[] { "FallenStar", "ManaFlower" }),
	Make(RiteKind.FinalMoon, "SkyDial", null, () => moonEvent, () => site.Contains("space"), new[] { "Pumpkin", "SoulOfFright", "SoulOfMight", "SoulOfSight" }),
};

// ---- Purify core (shared by the purification rite and the grove altar, T2-B) ----
var purify = new List<RiteRecipe> {
	Make(RiteKind.Purify, "Purify", null, () => true, () => true, new[] { "PurificationPowder", "Daybloom", "BottledWater" }),
	Make(RiteKind.GroveAltar, "Purify", c => Has(c, Life), () => true, () => true, new[] { "Acorn", "GrassSeeds", "Daybloom", "FallenStar" }),
};

// ---- Qiyao altar: rebinding, opening and the T2-E crafting rites. The work item narrows first (PickRecipe step 0), then offerings, core, time, site. ----
CrystalData curCore = default;
string work = "none";
bool Both(CrystalData c, int a, int b) => Has(c, a) && Has(c, b);
bool Plain3(CrystalData c) => CrystalCraft.IsPlain3(c); // the mod's own rule (M4: a star core is not a plain tier 3 crystal)
// T2-E: does the pair (core, work crystal) react in the fusing rite? Stub: always (the real rule, CrystalCraft.TryFuse, is in docs/dev/m3/t2-e.md; a Life·Void core with a
// Water·Air work crystal still reacts as Life + Water = Growth once layer 2 is open, so it is not refused, only 灵 itself is never a product).
bool FusePair() => true;
RiteRecipe Pref(RiteRecipe r) { r.Preferred = true; return r; }
var qiyaoWork = new Dictionary<RiteKind, string[]> {
	[RiteKind.Rebind2] = new[] { "book1" },
	[RiteKind.Open1] = new[] { "weapon0" },
	[RiteKind.Open2] = new[] { "weapon1" },
	[RiteKind.GeoFuseLight] = new[] { "hallowBar" },
	[RiteKind.GeoFuseSpirit] = new[] { "mistCrystal" },
	[RiteKind.Quench] = new[] { "agent" },
	[RiteKind.ForgeRune] = new[] { "shard" },
	[RiteKind.Fuse] = new[] { "crystal", "mistCrystal" },
	[RiteKind.StarCore] = new[] { "crystal" },
	// M4 T2-F: the gold and quintessence tiers work on a book of the tier below; the four forging rites have no work item (WorkFilter null passes whatever lies there).
	[RiteKind.Rebind7] = new[] { "book6" },
	[RiteKind.Rebind8] = new[] { "book7" },
	[RiteKind.ForgeUltSolar] = new[] { "none", "crystal" },
	[RiteKind.ForgeUltVortex] = new[] { "none", "crystal" },
	[RiteKind.ForgeUltNebula] = new[] { "none", "crystal" },
	[RiteKind.ForgeUltStardust] = new[] { "none", "crystal" },
};
// Registration order as in the mod: the geo fusing pair before quench / forge / fuse.
var qiyao = new List<RiteRecipe> {
	Make(RiteKind.Rebind2, "Qiyao", c => Has(c, Order), () => day, () => site.Contains("surface"), new[] { "TinBar", "Gel", "FireOrderDraught" }),
	Make(RiteKind.Open1, "Qiyao", c => c.Tier >= 2, () => true, () => site.Contains("underground"), new[] { "IronBar", "Gel", "Emberbloom" }),
	Make(RiteKind.Open2, "Qiyao", c => c.Tier >= 3 && Has(c, Void), () => !day, () => site.Contains("underground"), new[] { "CobaltBar", "SoulOfLight", "SoulOfNight" }),
	Make(RiteKind.GeoFuseLight, "Qiyao", c => Plain3(c) && Both(c, Fire, Order), () => day, () => site.Contains("hallow"), new[] { "HallowedBar", "SoulOfLight" }),
	Make(RiteKind.GeoFuseSpirit, "Qiyao", c => Plain3(c) && Both(c, Life, Void), () => true, () => site.Contains("dungeon"), new[] { "SoulSealUndead", "SoulOfNight", "SoulOfFright" }),
	// M4 T1 (C7): the star core rite. Real rules of the mod: both crystals ordinary tier 3 (CoreOk / WorkFilter = IsPlain3), night, space, the offerings below. "星数不合" is the recipe's Refusal, checked
	// by the game-outside checks further down (StarCoreRules.TryMake), not by this selection.
	// M4 T3: Preferred = true as in the mod (the last tie of "both offering sets, night, space, aura 500" goes to the star core whatever the registration order).
	Pref(Make(RiteKind.StarCore, "Qiyao", Plain3, () => !day, () => site.Contains("space"), new[] { "StardustFragment", "NebulaFragment", "SoulSealCommon" })),
	Make(RiteKind.Quench, "Qiyao", Plain3, () => true, () => work == "agent", new[] { "MythrilBar" }),
	Make(RiteKind.ForgeRune, "Qiyao", c => !c.IsEmpty && !c.IsStarCore && c.Tier >= 3, () => true, () => work == "shard", new[] { "MythrilBar", "EnchantedMercury" }),
	Make(RiteKind.Fuse, "Qiyao", Plain3, () => true, () => site.Contains("aura500") && FusePair(), new[] { "MythrilBar", "EnchantedMercury" }),
	// M4 T2-F (real conditions of RebindRiteTiers.cs and UltimateForge.cs): gold tier (a 光 core, noon, surface), quintessence tier (an 以太 core, any hour, space; the 8th kind is 95, not the
	// formula's 73), and the four forging rites (a tier 3 crystal with the pillar's aspect or a composite that has it as a part, any hour, space, no work item).
	Make(RiteKind.Rebind7, "Qiyao", c => c.Tier >= 3 && c.Satisfies(AspectId("Light")), () => day, () => site.Contains("surface"), new[] { "GoldBar", "SolarFragment", "HallowedBar" }),
	Make(RiteKind.Rebind8, "Qiyao", c => c.Tier >= 3 && c.Satisfies(AspectId("Aether")), () => true, () => site.Contains("space"),
		new[] { "LeadBar", "TinBar", "IronBar", "CopperBar", "SilverBar", "GoldBar", "EnchantedMercury", "LunarBar" }),
	Make(RiteKind.ForgeUltSolar, "Qiyao", c => UltimateForge.CoreFits(c, Fire), () => true, () => site.Contains("space") && work == "none", new[] { "SolarFragment", "SoulOfLight" }),
	Make(RiteKind.ForgeUltVortex, "Qiyao", c => UltimateForge.CoreFits(c, Air), () => true, () => site.Contains("space") && work == "none", new[] { "VortexFragment", "SoulOfLight" }),
	Make(RiteKind.ForgeUltNebula, "Qiyao", c => UltimateForge.CoreFits(c, Chaos), () => true, () => site.Contains("space") && work == "none", new[] { "NebulaFragment", "SoulOfLight" }),
	Make(RiteKind.ForgeUltStardust, "Qiyao", c => UltimateForge.CoreFits(c, Order), () => true, () => site.Contains("space") && work == "none", new[] { "StardustFragment", "SoulOfLight" }),
};
RiteRecipe NewQ(CrystalData core) =>
	RiteDiagram.PickAmong(new List<RiteRecipe>(qiyao), r => qiyaoWork[r.Kind].Contains(work), core, r => r.Site(null), r => r.Offerings().All(o => carried.Any(c => c.GetHashCode() == o.Item1)));

// ---- the selection under test, and the order before M3 T0 ----
RiteRecipe New(List<RiteRecipe> list, CrystalData core) =>
	RiteDiagram.PickAmong(new List<RiteRecipe>(list), null, core, r => r.Site(null), r => r.Offerings().All(o => carried.Any(c => c.GetHashCode() == o.Item1)));

RiteRecipe Old(List<RiteRecipe> list, CrystalData core)
{
	var tied = new List<RiteRecipe>(list.Where(r => !r.Fallback).Concat(list.Where(r => r.Fallback))); // plain registration order, as before
	void Narrow(Func<RiteRecipe, bool> keep)
	{
		if (tied.Count <= 1) return;
		var pass = tied.FindAll(r => keep(r));
		if (pass.Count == 0) return;
		tied.Clear(); tied.AddRange(pass);
	}
	bool hasCore = !core.IsEmpty;
	Narrow(r => hasCore && r.CoreOk != null && r.CoreOk(core));
	Narrow(r => !hasCore || r.CoreOk == null || r.CoreOk(core));
	Narrow(r => r.Time == null || r.Time());
	Narrow(r => r.Site(null));
	Narrow(r => r.Offerings().All(o => carried.Any(c => c.GetHashCode() == o.Item1)));
	return tied[0];
}

void Setup(RiteKind kind, bool wantDay, bool wantRain, params string[] sites)
{
	day = wantDay; rain = wantRain; dusk = kind == RiteKind.Requiem; newMoon = kind == RiteKind.VeinChain; windless = kind == RiteKind.StillWind; // M4 T4-a: the still-wind curse is made in no wind
	site.Clear(); foreach (string s in sites) site.Add(s);
	carried.Clear(); foreach (string o in offerNames[kind]) carried.Add(o);
}

var sb = new StringBuilder();
void P(string s = "") { sb.AppendLine(s); Console.WriteLine(s); }

var cores = new (string name, CrystalData core)[] {
	("土·水 T3", Core(Earth, Water, 3)), ("火·生 T3", Core(Fire, Life, 3)), ("生 T3", Core(Life, -1, 3)), ("水·风 T3", Core(Water, Air, 3)),
	("乱·虚 T3", Core(Chaos, Void, 3)), ("生·虚 T3", Core(Life, Void, 3)), ("火·律 T3", Core(Fire, Order, 3)), ("乱·律 T3", Core(Chaos, Order, 3)), ("风·土 T2", Core(Air, Earth, 2)), ("风 T1", Core(Air, -1, 1)), ("无阵核", default),
	("律·土 T3", Core(Order, Earth, 3)), ("以太 T3", Core(AspectId("Aether"), -1, 3)),
	("星核 虚·律·乱", Star(Void, Order, Chaos)), ("星核 火·土·律", Star(Fire, Earth, Order)),
};

// ---- the five cases named in round3-plan 2.2 ----
P("### 必测情形（1–5 是 T0 的五条，6 起是各批 worker 往后加的）");
P("| # | 情形 | 新顺序选中 | 旧顺序选中 | 反注册顺序选中 | 期望 |");
P("|---|---|---|---|---|---|");
int failed = 0, exact = 0;
void AfterPayment(List<RiteRecipe> list, RiteKind kind, CrystalData core, string[] bag)
{
	if (!offerNames.TryGetValue(kind, out var costs) || !carried.SetEquals(costs))
		return;
	exact++;
	carried.Clear();
	bool reranked = false;
	var paid = RiteDiagram.Select(list, kind, () => { reranked = true; return New(list, core); });
	if (!Expect(!reranked && paid?.Kind == kind))
		P($"| ✗ 扣完最后一份供品后未能复核 {kind} |");
	carried.UnionWith(bag);
}

bool Expect(bool ok)
{
	if (!ok) failed++;
	return ok;
}

void Case(int n, string text, List<RiteRecipe> list, CrystalData core, bool d, bool r, string[] sites, string[] bag, RiteKind expect)
{
	day = d; rain = r; dusk = false; newMoon = false; site.Clear(); foreach (string s in sites) site.Add(s);
	carried.Clear(); foreach (string b in bag) carried.Add(b);
	RiteKind now = New(list, core).Kind, was = Old(list, core).Kind, rev = New(Enumerable.Reverse(list).ToList(), core).Kind;
	AfterPayment(list, now, core, bag);
	P($"| {n} | {text} | {now} | {was} | {rev} | {expect} {(Expect(now == expect && rev == expect) ? "✓" : "✗")} |");
}
Case(1, "土·水阵核＋重岩基座＋晴天＋只带重山印祭品", domain, Core(Earth, Water, 3), true, false, new[] { "surface" }, offerNames[RiteKind.MountainSeal], RiteKind.MountainSeal);
Case(2, "同阵核＋雨夜地下＋带锈药（锈蚀雨祭品）", domain, Core(Earth, Water, 3), false, true, new[] { "underground" }, offerNames[RiteKind.RustRain], RiteKind.RustRain);
Case(3, "火·律阶3＋镜面基座＋夜晚地表＋只带镜光帷幕祭品", mirror, Core(Fire, Order, 3), false, false, new[] { "surface" }, offerNames[RiteKind.MirrorVeil], RiteKind.MirrorVeil);
Case(4, "同上＋带光明之魂（双镜棱光祭品）", mirror, Core(Fire, Order, 3), false, false, new[] { "surface" }, offerNames[RiteKind.MirrorVeil].Concat(offerNames[RiteKind.TwinPrism]).ToArray(), RiteKind.TwinPrism);
Case(5, "任意阶2晶体（风·土）＋重岩基座＋只带石块和苔铃", domain, Core(Air, Earth, 2), true, false, new[] { "surface" }, offerNames[RiteKind.DomainBasic], RiteKind.DomainBasic);

// ---- T4-b: the shard chime and the universal domain ----
string[] forkBag = offerNames[RiteKind.CrystalFork], burstBag = offerNames[RiteKind.BurstBasic], domainBag = offerNames[RiteKind.DomainBasic];
Case(6, "乱·律阶3＋三角基座＋白天神圣地＋只带碎晶音叉祭品", burst, Core(Chaos, Order, 3), true, false, new[] { "hallow" }, forkBag, RiteKind.CrystalFork);
Case(7, "同上，但夜晚（时辰不对，做出的是残印，仍选碎晶音叉）", burst, Core(Chaos, Order, 3), false, false, new[] { "hallow" }, forkBag, RiteKind.CrystalFork);
Case(8, "乱·律阶3＋白天神圣地＋两套祭品都带（通用爆发与碎晶音叉）", burst, Core(Chaos, Order, 3), true, false, new[] { "hallow" }, forkBag.Concat(burstBag).ToArray(), RiteKind.CrystalFork);
Case(9, "无阵核＋只带通用爆发祭品", burst, default, true, false, new[] { "surface" }, burstBag, RiteKind.BurstBasic);
Case(10, "乱·律阶3＋只带通用爆发祭品（祭品先于阵核）", burst, Core(Chaos, Order, 3), true, false, new[] { "hallow" }, burstBag, RiteKind.BurstBasic);
Case(11, "乱·律阶3＋重岩基座＋只带石块和苔铃（乱·律没有领域形签名要它）", domain, Core(Chaos, Order, 3), true, false, new[] { "surface" }, domainBag, RiteKind.DomainBasic);
Case(12, "土·水阶3＋只带石块和苔铃（阵核被重山印占着：只有通用领域有祭品，成残印，阵核不耗）", domain, Core(Earth, Water, 3), true, false, new[] { "surface" }, domainBag, RiteKind.DomainBasic);
Case(13, "土·水阶3＋雨天＋同时带重山印和通用领域的祭品（通用领域只在没有别的时才选）", domain, Core(Earth, Water, 3), false, true, new[] { "surface" }, offerNames[RiteKind.MountainSeal].Concat(domainBag).ToArray(), RiteKind.MountainSeal);
Case(14, "土·水阶3＋雨夜地下＋锈蚀雨和通用领域的祭品都带", domain, Core(Earth, Water, 3), false, true, new[] { "underground" }, offerNames[RiteKind.RustRain].Concat(domainBag).ToArray(), RiteKind.RustRain);
Case(15, "生·虚阶3＋两套祭品（枯荣轮转和通用领域），地下丛林", domain, Core(Life, Void, 3), true, false, new[] { "undergroundJungle" }, offerNames[RiteKind.Withering].Concat(domainBag).ToArray(), RiteKind.Withering);
Case(16, "风阶1＋只带石块和苔铃（阶1不够，成残印）", domain, Core(Air, -1, 1), true, false, new[] { "surface" }, domainBag, RiteKind.DomainBasic);
Case(17, "乱·律阶3＋重岩基座＋背包空（没有别的秘仪要这颗阵核，通用领域是唯一接受它的）", domain, Core(Chaos, Order, 3), true, false, new[] { "surface" }, Array.Empty<string>(), RiteKind.DomainBasic);
Case(18, "生·虚阶3＋重岩基座＋背包空＋夜晚地下丛林（枯荣轮转接受这颗阵核，通用领域拒绝它；白天的安眠香云也接受生，要靠时辰分开）", domain, Core(Life, Void, 3), false, false, new[] { "undergroundJungle" }, Array.Empty<string>(), RiteKind.Withering);

// T4-a: the two new arcana in the other forms' neighbourhood (both rows must match the expectation).
Case(19, "律·土阶3＋锁链桩＋夜晚＋电线＋只带齿轮卡锁祭品", seal, Core(Order, Earth, 3), false, false, new[] { "wire" }, offerNames[RiteKind.GearLock], RiteKind.GearLock);
Case(20, "同阵核＋白天地表＋只带断途石圈祭品（同一种锁链桩）", seal, Core(Order, Earth, 3), true, false, new[] { "surface" }, offerNames[RiteKind.BrokenPath], RiteKind.BrokenPath);
Case(21, "同阵核＋夜晚＋没有电线＋只带齿轮卡锁祭品（地利不对，仍是它，成残印）", seal, Core(Order, Earth, 3), false, false, new[] { "surface" }, offerNames[RiteKind.GearLock], RiteKind.GearLock);
Case(22, "土·水阵核＋雨夜地下＋只带锈蚀雨祭品，同时带着重山印祭品", domain, Core(Earth, Water, 3), false, true, new[] { "underground" }, offerNames[RiteKind.RustRain].Concat(offerNames[RiteKind.MountainSeal]).ToArray(), RiteKind.RustRain);
Case(23, "同上，但晴天地表、两套祭品都带（已知限制：两套祭品都在包里时由阵核判，看下面一行）", domain, Core(Earth, Water, 3), true, false, new[] { "surface" }, offerNames[RiteKind.RustRain].Concat(offerNames[RiteKind.MountainSeal]).ToArray(), RiteKind.RustRain);

// T5-a: the Twins' prism and the eclipse's false sun share the mirror pedestal with the Mirror Veil and the true sight eye. The offerings come first in PickRecipe, so a
// bag with one set picks that set's recipe whatever the hour; the time only parts two complete sets; a core a recipe's CoreOk refuses drops that recipe when another is left.
string[] twinBag = offerNames[RiteKind.TwinPrism], sunBag = offerNames[RiteKind.FalseSun], veilBag = offerNames[RiteKind.MirrorVeil], eyeBag = offerNames[RiteKind.TrueSight];
Case(24, "火·律阶3＋镜面基座＋夜晚地表＋只带双镜棱光祭品", mirror, Core(Fire, Order, 3), false, false, new[] { "surface" }, twinBag, RiteKind.TwinPrism);
Case(25, "火·律阶3＋镜面基座＋白天地表＋只带伪日轮祭品", mirror, Core(Fire, Order, 3), true, false, new[] { "surface" }, sunBag, RiteKind.FalseSun);
Case(26, "火·律阶3＋夜晚地表＋双镜棱光和伪日轮两套祭品都带（时辰分开：夜晚）", mirror, Core(Fire, Order, 3), false, false, new[] { "surface" }, twinBag.Concat(sunBag).ToArray(), RiteKind.TwinPrism);
Case(27, "同上，但白天（时辰分开：白天）", mirror, Core(Fire, Order, 3), true, false, new[] { "surface" }, twinBag.Concat(sunBag).ToArray(), RiteKind.FalseSun);
Case(28, "火·律阶3＋夜晚地表＋镜光帷幕和伪日轮祭品都带（共用火·律药剂；阵核合格，选新的）", mirror, Core(Fire, Order, 3), false, false, new[] { "surface" }, veilBag.Concat(sunBag).ToArray(), RiteKind.FalseSun);
Case(29, "火·律阶3＋白天地表＋只带镜光帷幕祭品（时辰不对，仍选它，成残印；镜光帷幕照旧）", mirror, Core(Fire, Order, 3), true, false, new[] { "surface" }, veilBag, RiteKind.MirrorVeil);
Case(30, "火·律阶2＋夜晚地表＋只带双镜棱光祭品（阶不够，仍选它，成残印）", mirror, Core(Fire, Order, 2), false, false, new[] { "surface" }, twinBag, RiteKind.TwinPrism);
Case(31, "火·律阶2＋夜晚地表＋镜光帷幕和双镜棱光祭品都带（阶 2 过不了双镜棱光的阵核，镜光帷幕照旧）", mirror, Core(Fire, Order, 2), false, false, new[] { "surface" }, veilBag.Concat(twinBag).ToArray(), RiteKind.MirrorVeil);
Case(32, "虚·乱阶3＋夜晚猩红地＋真视之眼祭品（同一种镜座，真视之眼照旧）", mirror, Core(Void, Chaos, 3), false, false, new[] { "crimson" }, eyeBag, RiteKind.TrueSight);
Case(33, "无阵核＋夜晚地表＋只带镜光帷幕祭品（M1 的原样：没有阵核就是镜光帷幕）", mirror, default, false, false, new[] { "surface" }, veilBag, RiteKind.MirrorVeil);

// T5-b: the three event wards. SeaVeil and TuneToll stand on the stone pedestal (domain form) with the real conditions; CrystalGuard on the chain stakes (seal form).
string[] seaBag = offerNames[RiteKind.SeaVeil], tollBag = offerNames[RiteKind.TuneToll], guardBag = offerNames[RiteKind.CrystalGuard];
Case(34, "水·风阶3＋重岩基座＋雨天地表＋只带海雾帷祭品", domain, Core(Water, Air, 3), false, true, new[] { "surface" }, seaBag, RiteKind.SeaVeil);
Case(35, "同阵核＋晴天地表＋只带海雾帷祭品（时辰不对，仍选它，成残印）", domain, Core(Water, Air, 3), true, false, new[] { "surface" }, seaBag, RiteKind.SeaVeil);
Case(36, "水·风阶3＋雨天地表＋同时带重山印和海雾帷的祭品（重山印没有 CoreOk，海雾帷的阵核对上了）", domain, Core(Water, Air, 3), false, true, new[] { "surface" }, offerNames[RiteKind.MountainSeal].Concat(seaBag).ToArray(), RiteKind.SeaVeil);
Case(37, "水·风阶3＋背包空（没有别的秘仪要这颗阵核，通用领域让路）", domain, Core(Water, Air, 3), false, true, new[] { "surface" }, Array.Empty<string>(), RiteKind.SeaVeil);
Case(38, "律·土阶3＋锁链桩＋阵旁有水晶座＋只带守晶叠阵祭品", seal, Core(Order, Earth, 3), false, false, new[] { "stand" }, guardBag, RiteKind.CrystalGuard);
Case(39, "同阵核＋白天地表、没有水晶座＋只带守晶叠阵祭品（地利不对，仍选它，成残印）", seal, Core(Order, Earth, 3), true, false, new[] { "surface" }, guardBag, RiteKind.CrystalGuard);
Case(40, "同阵核＋白天地表＋只带断途石圈祭品（同一种锁链桩，守晶叠阵的祭品不全）", seal, Core(Order, Earth, 3), true, false, new[] { "surface" }, offerNames[RiteKind.BrokenPath], RiteKind.BrokenPath);
Case(41, "同阵核＋夜晚＋有电线、没有水晶座＋齿轮卡锁和守晶叠阵两套祭品都带（地利分开）", seal, Core(Order, Earth, 3), false, false, new[] { "wire" }, offerNames[RiteKind.GearLock].Concat(guardBag).ToArray(), RiteKind.GearLock);
Case(42, "乱·虚阶3＋重岩基座＋塔旁＋只带调律长鸣祭品", domain, Core(Chaos, Void, 3), true, false, new[] { "nearTower" }, tollBag, RiteKind.TuneToll);
Case(43, "同阵核＋20 格内没有塔＋只带调律长鸣祭品（地利不对，仍选它，成残印）", domain, Core(Chaos, Void, 3), true, false, new[] { "surface" }, tollBag, RiteKind.TuneToll);
Case(44, "乱·虚阶3＋背包空（调律长鸣接受这颗阵核，通用领域让路）", domain, Core(Chaos, Void, 3), true, false, new[] { "nearTower" }, Array.Empty<string>(), RiteKind.TuneToll);
Case(45, "乱·虚阶3＋夜晚地下丛林＋同时带枯荣轮转和调律长鸣的祭品（枯荣轮转只认生·虚，乱·虚只有调律长鸣接受）", domain, Core(Chaos, Void, 3), false, false, new[] { "undergroundJungle", "nearTower" }, offerNames[RiteKind.Withering].Concat(tollBag).ToArray(), RiteKind.TuneToll);

// ---- M4 T0 (plan 0-15): the new stub recipes. Case2 sets the extra world flags first. ----
// fixedOrder (M4 T3): the cell is parted only by the registration order of recipes registered together in one OnModLoad, so the order is fixed in the mod; only the forward order is checked.
void Case2(int n, string text, List<RiteRecipe> list, CrystalData core, bool d, bool r, string[] sites, string[] bag, RiteKind expect, bool nm = false, bool wl = false, bool me = false, bool fixedOrder = false, bool mn = false)
{
	day = d; rain = r; dusk = false; newMoon = nm; windless = wl; moonEvent = me; midnight = mn; site.Clear(); foreach (string s in sites) site.Add(s);
	carried.Clear(); foreach (string b in bag) carried.Add(b);
	RiteKind now = New(list, core).Kind, was = Old(list, core).Kind, rev = New(Enumerable.Reverse(list).ToList(), core).Kind;
	AfterPayment(list, now, core, bag);
	bool ok = now == expect && (fixedOrder || rev == expect);
	P($"| {n} | {text} | {now} | {was} | {(fixedOrder ? "（登记顺序固定）" : rev.ToString())} | {expect} {(Expect(ok) ? "✓" : "✗")} |");
	windless = false; moonEvent = false; midnight = false;
}
string[] BagOf(RiteKind k) => offerNames[k];
CrystalData vlc = Star(Void, Order, Chaos);
P();
P("### M4 T0 新增格（桩配方，条件是 plan 3.2 的默认）");
P("| # | 情形 | 新顺序选中 | 旧顺序选中 | 反注册顺序选中 | 期望 |");
P("|---|---|---|---|---|---|");
Case2(46, "星核晶 虚·律·乱＋锁链桩＋新月夜＋太空层＋天穹封印祭品", seal, vlc, false, false, new[] { "space" }, BagOf(RiteKind.SkySeal), RiteKind.SkySeal, nm: true);
Case2(47, "同上，但阵核只是 虚·律 双晶（对上 2 个，CoreOk 拒绝，仍选它，成残印）", seal, Core(Void, Order, 3), false, false, new[] { "space" }, BagOf(RiteKind.SkySeal), RiteKind.SkySeal, nm: true);
Case2(48, "星核晶 虚·律·乱＋背包空（只有天穹封印接受它，通用封锁让路）", seal, vlc, false, false, new[] { "space" }, Array.Empty<string>(), RiteKind.SkySeal, nm: true);
Case2(49, "火·水 阶2＋锁链桩＋背包空（没有别的秘仪要这颗阵核，通用封锁是唯一接受它的）", seal, Core(Fire, Water, 2), true, false, new[] { "surface" }, Array.Empty<string>(), RiteKind.BindBasic);
Case2(50, "土·火·律 星核晶＋锁链桩＋白天＋神庙＋古砖密令祭品（星核晶对石巨人也满 3）", seal, Star(Fire, Earth, Order), true, false, new[] { "temple" }, BagOf(RiteKind.GolemBrickWrit), RiteKind.GolemBrickWrit);
Case2(51, "律·土 阶3＋锁链桩＋夜晚＋有电线＋齿轮卡锁祭品（古砖密令要土·火·律中的 2 个，也接受它；祭品分开）", seal, Core(Order, Earth, 3), false, false, new[] { "wire" }, BagOf(RiteKind.GearLock), RiteKind.GearLock);
Case2(52, "同阵核＋白天神庙＋只带古砖密令祭品", seal, Core(Order, Earth, 3), true, false, new[] { "temple" }, BagOf(RiteKind.GolemBrickWrit), RiteKind.GolemBrickWrit);
Case2(53, "乱·律 阶3＋锁链桩＋高处＋磁乱结界祭品", seal, Core(Chaos, Order, 3), true, false, new[] { "high" }, BagOf(RiteKind.MagnetChaosWard), RiteKind.MagnetChaosWard);
Case2(54, "律·虚 阶3＋唤引铃座＋只带星尘柱祭品", summon, Core(Order, Void, 3), true, false, new[] { "surface" }, BagOf(RiteKind.PillarStardust), RiteKind.PillarStardust);
Case2(55, "同阵核＋地牢＋只带真名点唱祭品", summon, Core(Order, Void, 3), true, false, new[] { "dungeon" }, BagOf(RiteKind.TrueNameSong), RiteKind.TrueNameSong);
Case2(56, "火·律 阶3＋唤引铃座＋只带日耀柱祭品", summon, Core(Fire, Order, 3), true, false, new[] { "surface" }, BagOf(RiteKind.PillarSolar), RiteKind.PillarSolar);
Case2(57, "乱·虚 阶3＋唤引铃座＋只带星云柱祭品", summon, Core(Chaos, Void, 3), true, false, new[] { "surface" }, BagOf(RiteKind.PillarNebula), RiteKind.PillarNebula);
Case2(58, "风·律 阶3＋唤引铃座＋背包空（只有星旋柱接受它，通用唤引让路）", summon, Core(Air, Order, 3), true, false, new[] { "surface" }, Array.Empty<string>(), RiteKind.PillarVortex);
Case2(59, "水·火 阶2＋唤引铃座＋背包空（没人要，通用唤引）", summon, Core(Water, Fire, 2), true, false, new[] { "surface" }, Array.Empty<string>(), RiteKind.SummonBasic);
Case2(60, "水·生 阶3＋三角基座＋夜雨地表＋湿木咒祭品", burst, Core(Water, Life, 3), false, true, new[] { "surface" }, BagOf(RiteKind.WetWoodCurse), RiteKind.WetWoodCurse);
Case2(61, "水·生 阶3＋三角基座＋背包空（湿木咒接受这颗阵核，通用爆发没有 CoreOk，仍可能抢；看下一行）", burst, Core(Water, Life, 3), false, true, new[] { "surface" }, Array.Empty<string>(), RiteKind.WetWoodCurse);
Case2(62, "火·土 阶3＋重岩基座＋夜晚地表＋炉心（霜月）祭品", domain, Core(Fire, Earth, 3), false, false, new[] { "surface" }, BagOf(RiteKind.FrostHearth), RiteKind.FrostHearth);
Case2(63, "律·火·风 星核晶＋重岩基座＋午夜神圣地＋暮帘祭品", domain, Star(Fire, Air, Order), false, false, new[] { "hallow" }, BagOf(RiteKind.TwilightVeil), RiteKind.TwilightVeil, mn: true);
Case2(64, "镜面基座＋阶 2 的 风·土 晶＋背包空（谁都不要，通用镜像）", mirror, Core(Air, Earth, 2), true, false, new[] { "surface" }, Array.Empty<string>(), RiteKind.MirrorBasic);
Case2(65, "镜面基座＋火·律 阶3＋背包空（镜光帷幕、双镜棱光、伪日轮接受它，通用镜像让路）", mirror, Core(Fire, Order, 3), false, false, new[] { "surface" }, Array.Empty<string>(), RiteKind.TwinPrism);
Case2(66, "镇渊铁桩＋熔晶＋地狱＋镇渊钉祭品", anchor, Core(AspectId("Magma"), -1, 3), true, false, new[] { "underworld" }, BagOf(RiteKind.AbyssNail), RiteKind.AbyssNail);
Case2(67, "镇渊铁桩＋水·风 阶2＋背包空（只有通用锚定接受）", anchor, Core(Water, Air, 2), true, false, new[] { "surface" }, Array.Empty<string>(), RiteKind.AnchorBasic);

// ---- M4 T1 (plan 2.3, acceptance 3 and 4 and the pillar family): the star core rite on the Qiyao altar, the sky seal and the stardust pillar with their real parameters ----
void CaseQ(int n, string text, CrystalData core, string workName, bool d, string[] sites, string[] bag, RiteKind expect)
{
	day = d; rain = false; dusk = false; newMoon = false; windless = false; site.Clear(); foreach (string s in sites) site.Add(s);
	carried.Clear(); foreach (string b in bag) carried.Add(b);
	work = workName;
	Func<RiteRecipe, bool> workOk = r => qiyaoWork[r.Kind].Contains(work);
	Func<RiteRecipe, bool> offerOk = r => r.Offerings().All(o => carried.Any(c => c.GetHashCode() == o.Item1));
	RiteKind now = RiteDiagram.PickAmong(new List<RiteRecipe>(qiyao), workOk, core, r => r.Site(null), offerOk).Kind;
	RiteKind rev = RiteDiagram.PickAmong(Enumerable.Reverse(qiyao).ToList(), workOk, core, r => r.Site(null), offerOk).Kind;
	P($"| {n} | {text} | {now} | - | {rev} | {expect} {(Expect(now == expect && rev == expect) ? "✓" : "✗")} |");
}
string[] starBag = BagOf(RiteKind.StarCore), fuseBag = BagOf(RiteKind.Fuse);
CaseQ(68, "七曜台＋虚晶阵核＋工件水晶＋夜晚太空层＋只带星核仪式祭品", Core(Void, -1, 3), "crystal", false, new[] { "space" }, starBag, RiteKind.StarCore);
CaseQ(69, "同上，但只带融晶祭品（水晶＋晶体；融晶要灵气 500，这里补上）", Core(Void, -1, 3), "crystal", false, new[] { "space", "aura500" }, fuseBag, RiteKind.Fuse);
CaseQ(70, "同上，但两套祭品都带，夜晚太空层、灵气不到 500（融晶地利不满足，星核仪式满足）", Core(Void, -1, 3), "crystal", false, new[] { "space" }, starBag.Concat(fuseBag).ToArray(), RiteKind.StarCore);
CaseQ(71, "同上，但白天（星核仪式的天时不满足，融晶没有天时，带两套祭品时融晶先）", Core(Void, -1, 3), "crystal", true, new[] { "space", "aura500" }, starBag.Concat(fuseBag).ToArray(), RiteKind.Fuse);
CaseQ(72, "星核晶放进阵核＋工件水晶＋带星核仪式祭品（星核晶不是普通阶 3，没有谁接受它，星核仪式仍是唯一有祭品的）", Star(Void, Order, Chaos), "crystal", false, new[] { "space" }, starBag, RiteKind.StarCore);
Case2(73, "律·虚 阶3 双晶＋锁链桩＋新月夜太空层＋天穹封印祭品（对上 2 个：CoreOk 拒绝，仍选它，预览写原因）", seal, Core(Order, Void, 3), false, false, new[] { "space" }, BagOf(RiteKind.SkySeal), RiteKind.SkySeal, nm: true);
Case2(74, "星核晶 虚·律·乱＋唤引铃座＋地表＋星尘柱祭品（星核晶对星尘柱的 律·虚 也满，选星尘柱）", summon, Star(Void, Order, Chaos), true, false, new[] { "surface" }, BagOf(RiteKind.PillarStardust), RiteKind.PillarStardust);
Case2(75, "星核晶 虚·律·乱＋锁链桩＋白天地表＋天穹封印祭品（天时地利都不对，仍选它，成残印）", seal, Star(Void, Order, Chaos), true, false, new[] { "surface" }, BagOf(RiteKind.SkySeal), RiteKind.SkySeal);

// ---- M4 T3 (T2-D's rites 90-93 with their real conditions; the star core vs fusing cell of docs/dev/m4/t1-slice.md section 5) ----
P();
P("### M4 T3 新增格：立枢（90）、唤陨／星雨／终月（91–93）、星核仪式与融晶的次序格");
P("| # | 情形 | 新顺序选中 | 旧顺序选中 | 反注册顺序选中 | 期望 |");
P("|---|---|---|---|---|---|");
Case2(76, "镇渊铁桩＋地·律 阶3＋只带立枢祭品（阶 ≥ 3、不含熔）", anchor, Core(Earth, Order, 3), true, false, new[] { "surface" }, BagOf(RiteKind.NodeCreate), RiteKind.NodeCreate);
Case2(77, "镇渊铁桩＋熔晶 阶3＋立枢和镇渊钉两套祭品都带、地狱（阵核含熔：立枢拒绝，镇渊钉）", anchor, Core(AspectId("Magma"), -1, 3), true, false, new[] { "underworld" }, BagOf(RiteKind.NodeCreate).Concat(BagOf(RiteKind.AbyssNail)).ToArray(), RiteKind.AbyssNail);
Case2(78, "同上，阵核换成 地·律（不含熔：镇渊钉拒绝，立枢）", anchor, Core(Earth, Order, 3), true, false, new[] { "underworld" }, BagOf(RiteKind.NodeCreate).Concat(BagOf(RiteKind.AbyssNail)).ToArray(), RiteKind.NodeCreate);
Case2(79, "星核晶 火·土·律＋镇渊铁桩＋只带立枢祭品（星核晶不含熔，阶 3，被收下）", anchor, Star(Fire, Earth, Order), true, false, new[] { "surface" }, BagOf(RiteKind.NodeCreate), RiteKind.NodeCreate);
Case2(80, "熔晶 阶3＋镇渊铁桩＋只带立枢祭品（祭品先于阵核：选立枢，由 Refusal 拒绝并写原因）", anchor, Core(AspectId("Magma"), -1, 3), true, false, new[] { "surface" }, BagOf(RiteKind.NodeCreate), RiteKind.NodeCreate);
Case2(81, "天穹盘＋夜晚太空层＋只带唤陨祭品", sky, default, false, false, new[] { "space" }, BagOf(RiteKind.CallMeteor), RiteKind.CallMeteor);
Case2(82, "同上＋只带星雨祭品", sky, default, false, false, new[] { "space" }, BagOf(RiteKind.StarShower), RiteKind.StarShower);
Case2(83, "天穹盘＋夜晚太空层＋月亮事件进行中＋只带终月祭品", sky, default, false, false, new[] { "space" }, BagOf(RiteKind.FinalMoon), RiteKind.FinalMoon, me: true);
Case2(84, "同上，但没有月亮事件（天时不对，仍选终月，预览写原因）", sky, default, false, false, new[] { "space" }, BagOf(RiteKind.FinalMoon), RiteKind.FinalMoon);
Case2(85, "同上，但白天（只带唤陨祭品：天时不对，仍选唤陨）", sky, default, true, false, new[] { "space" }, BagOf(RiteKind.CallMeteor), RiteKind.CallMeteor);
Case2(86, "夜晚太空层＋唤陨和星雨两套祭品都带（天时地利相同，只能按登记顺序：唤陨在前）", sky, default, false, false, new[] { "space" }, BagOf(RiteKind.CallMeteor).Concat(BagOf(RiteKind.StarShower)).ToArray(), RiteKind.CallMeteor, fixedOrder: true);
Case2(87, "夜晚太空层＋月亮事件进行中＋唤陨和终月两套祭品都带（两条天时都成立，按登记顺序：唤陨在前）", sky, default, false, false, new[] { "space" }, BagOf(RiteKind.CallMeteor).Concat(BagOf(RiteKind.FinalMoon)).ToArray(), RiteKind.CallMeteor, me: true, fixedOrder: true);
Case2(88, "夜晚太空层＋唤陨和星雨两套祭品、没有太空层（地利都不满足，仍按登记顺序：唤陨）", sky, default, false, false, new[] { "surface" }, BagOf(RiteKind.CallMeteor).Concat(BagOf(RiteKind.StarShower)).ToArray(), RiteKind.CallMeteor, fixedOrder: true);
CaseQ(89, "星核仪式与融晶：阵核 虚晶＋工件水晶＋两套祭品都带＋夜晚＋太空层＋灵气 500（两条都满足：星核仪式 Preferred，不看登记顺序）", Core(Void, -1, 3), "crystal", false, new[] { "space", "aura500" }, starBag.Concat(fuseBag).ToArray(), RiteKind.StarCore);
CaseQ(90, "同上，但白天（星核仪式的天时不满足，融晶）", Core(Void, -1, 3), "crystal", true, new[] { "space", "aura500" }, starBag.Concat(fuseBag).ToArray(), RiteKind.Fuse);
CaseQ(91, "同上，但夜晚、不在太空层（星核仪式的地利不满足，融晶）", Core(Void, -1, 3), "crystal", false, new[] { "aura500" }, starBag.Concat(fuseBag).ToArray(), RiteKind.Fuse);

// ---- M4 T2-F: the gold and quintessence binding, and the four forging rites (plan T2-F; review M6: Rebind8 must not share a kind with another rite) ----
P();
P("### M4 T2-F 新增格：金阶（72）、精粹阶（95）、铸终（98–101）");
P("| # | 情形 | 新顺序选中 | 旧顺序选中 | 反注册顺序选中 | 期望 |");
P("|---|---|---|---|---|---|");
string[] r7Bag = BagOf(RiteKind.Rebind7), r8Bag = BagOf(RiteKind.Rebind8);
CaseQ(92, "七曜台＋火·律 阶3 阵核＋工件 金阶前一档的书（book6）＋正午地表＋只带金阶祭品", Core(Fire, Order, 3), "book6", true, new[] { "surface" }, r7Bag, RiteKind.Rebind7);
CaseQ(93, "七曜台＋以太晶 阶3 阵核＋工件 book7＋太空层＋只带精粹阶祭品（第 8 档是 95，不是公式的 73）", Core(AspectId("Aether"), -1, 3), "book7", false, new[] { "space" }, r8Bag, RiteKind.Rebind8);
CaseQ(94, "同上，但同时带着融晶的祭品、灵气 500（工件是书：融晶不要书，精粹阶）", Core(AspectId("Aether"), -1, 3), "book7", false, new[] { "space", "aura500" }, r8Bag.Concat(fuseBag).ToArray(), RiteKind.Rebind8);
CaseQ(95, "以太晶阵核＋工件 book7＋不在太空层＋只带精粹阶祭品（地利不对，仍选它，预览写原因）", Core(AspectId("Aether"), -1, 3), "book7", false, new[] { "surface" }, r8Bag, RiteKind.Rebind8);
CaseQ(96, "火·律 阶3 阵核＋工件 book7（第 7 档的书不是金阶要的 book6）＋两套祭品都带（工件分开：精粹阶先看书，阵核是光不是以太，仍按工件选精粹阶）", Core(Fire, Order, 3), "book7", false, new[] { "space", "surface" }, r7Bag.Concat(r8Bag).ToArray(), RiteKind.Rebind8);
CaseQ(97, "火·生 阶3 阵核＋没有工件＋太空层＋只带焚日（日耀碎片、光明之魂）", Core(Fire, Life, 3), "none", false, new[] { "space" }, BagOf(RiteKind.ForgeUltSolar), RiteKind.ForgeUltSolar);
CaseQ(98, "水·风 阶3 阵核＋没有工件＋太空层＋只带碎星（星旋碎片、光明之魂）", Core(Water, Air, 3), "none", false, new[] { "space" }, BagOf(RiteKind.ForgeUltVortex), RiteKind.ForgeUltVortex);
CaseQ(99, "乱·虚 阶3 阵核＋没有工件＋太空层＋只带星云坠（星云碎片、光明之魂）", Core(Chaos, Void, 3), "none", false, new[] { "space" }, BagOf(RiteKind.ForgeUltNebula), RiteKind.ForgeUltNebula);
CaseQ(100, "律·土 阶3 阵核＋没有工件＋太空层＋只带星陨（星尘碎片、光明之魂）", Core(Order, Earth, 3), "none", false, new[] { "space" }, BagOf(RiteKind.ForgeUltStardust), RiteKind.ForgeUltStardust);
CaseQ(101, "火·生 阶3 阵核＋带着日耀和星旋两套碎片（核只含火：焚日，碎星的阵核要风，被拒）", Core(Fire, Life, 3), "none", false, new[] { "space" }, BagOf(RiteKind.ForgeUltSolar).Concat(BagOf(RiteKind.ForgeUltVortex)).ToArray(), RiteKind.ForgeUltSolar);
CaseQ(102, "星核晶 火·土·律＋日耀碎片＋光明之魂（星核晶不是铸终的阵核：没有谁接受它，仍选焚日，由阵核不合成残印）", Star(Fire, Earth, Order), "none", false, new[] { "space" }, BagOf(RiteKind.ForgeUltSolar), RiteKind.ForgeUltSolar);
P();
P("铸终四条里，一颗阵核两柱都认（火·风）又带两套碎片：四条在 `UltimateForge.OnModLoad` 一个循环里按 日耀、星旋、星云、星尘 的顺序登记，所以顺序固定，不依赖加载顺序。");
P("| 阵核 | 带的碎片 | 正序 | 反序 |");
P("|---|---|---|---|");
{
	day = false; rain = false; newMoon = false; site.Clear(); site.Add("space"); work = "none";
	var fl = qiyao.Where(r => r.Kind is RiteKind.ForgeUltSolar or RiteKind.ForgeUltVortex or RiteKind.ForgeUltNebula or RiteKind.ForgeUltStardust).ToList();
	Func<RiteRecipe, bool> workOk3 = r => qiyaoWork[r.Kind].Contains(work);
	Func<RiteRecipe, bool> offerOk3 = r => r.Offerings().All(o => carried.Any(c => c.GetHashCode() == o.Item1));
	foreach ((string name, CrystalData core, RiteKind a, RiteKind b) in new[] { ("火·风", Core(Fire, Air, 3), RiteKind.ForgeUltSolar, RiteKind.ForgeUltVortex), ("乱·律", Core(Chaos, Order, 3), RiteKind.ForgeUltNebula, RiteKind.ForgeUltStardust) }) {
		carried.Clear(); foreach (string s in BagOf(a).Concat(BagOf(b))) carried.Add(s);
		P($"| {name} 阶3 | {a} 与 {b} | {RiteDiagram.PickAmong(new List<RiteRecipe>(fl), workOk3, core, r => r.Site(null), offerOk3).Kind} | {RiteDiagram.PickAmong(Enumerable.Reverse(fl).ToList(), workOk3, core, r => r.Site(null), offerOk3).Kind} |");
	}
}
P();
P("铸终和融晶同带：阵核 火·生 阶3＋工件水晶＋太空层＋灵气 500＋日耀碎片套和融晶套都带（铸终的地利要工件格是空的，工件放了水晶就是融晶的阵，两个顺序都应是融晶）。");
P("| 登记顺序 | 选中 |");
P("|---|---|");
{
	day = false; rain = false; newMoon = false; site.Clear(); foreach (string s in new[] { "space", "aura500" }) site.Add(s);
	carried.Clear(); foreach (string b in BagOf(RiteKind.ForgeUltSolar).Concat(fuseBag)) carried.Add(b);
	work = "crystal";
	Func<RiteRecipe, bool> workOk2 = r => qiyaoWork[r.Kind].Contains(work);
	Func<RiteRecipe, bool> offerOk2 = r => r.Offerings().All(o => carried.Any(c => c.GetHashCode() == o.Item1));
	P($"| 铸终在融晶前 | {RiteDiagram.PickAmong(qiyao.Where(r => r.Kind is RiteKind.ForgeUltSolar or RiteKind.Fuse).OrderBy(r => r.Kind == RiteKind.ForgeUltSolar ? 0 : 1).ToList(), workOk2, Core(Fire, Life, 3), r => r.Site(null), offerOk2).Kind} |");
	P($"| 融晶在铸终前 | {RiteDiagram.PickAmong(qiyao.Where(r => r.Kind is RiteKind.ForgeUltSolar or RiteKind.Fuse).OrderBy(r => r.Kind == RiteKind.Fuse ? 0 : 1).ToList(), workOk2, Core(Fire, Life, 3), r => r.Site(null), offerOk2).Kind} |");
	P("两行相同＝顺序无关（游戏里 CraftRites 和 UltimateForge 谁先加载没核，所以必须相同）。");
}

// ---- M4 T4-a: the ancient brick writ (Golem, seal form) and the still-wind curse (Duke Fishron, domain form), with their real conditions ----
P();
P("### M4 T4-a 新增格：古砖密令（RiteKind 104）、静风咒（105）；格号 103–119");
P("| # | 情形 | 新顺序选中 | 旧顺序选中 | 反注册顺序选中 | 期望 |");
P("|---|---|---|---|---|---|");
CrystalData magmaOrder = Core(AspectId("Magma"), Order, 3);
string[] golemBag = BagOf(RiteKind.GolemBrickWrit), brokenBag = BagOf(RiteKind.BrokenPath), gearBag = BagOf(RiteKind.GearLock);
Case2(103, "熔·律 阶3（对石巨人 土·火·律 满 3）＋锁链桩＋白天＋神庙＋只带古砖密令祭品", seal, magmaOrder, true, false, new[] { "temple" }, golemBag, RiteKind.GolemBrickWrit);
Case2(104, "同阵核＋白天神庙＋背包空（断途石圈、守晶叠阵、齿轮卡锁也收这颗阵核，天时地利把它们筛掉，只剩古砖密令）", seal, magmaOrder, true, false, new[] { "temple" }, Array.Empty<string>(), RiteKind.GolemBrickWrit);
Case2(105, "同阵核＋夜晚神庙＋只带古砖密令祭品（天时不对，仍选它，成残印）", seal, magmaOrder, false, false, new[] { "temple" }, golemBag, RiteKind.GolemBrickWrit);
Case2(106, "律·土 阶3＋白天＋神庙＋古砖密令和断途石圈两套祭品都带（两套天时都成立，地利分开：神庙里没有地表）", seal, Core(Order, Earth, 3), true, false, new[] { "temple" }, golemBag.Concat(brokenBag).ToArray(), RiteKind.GolemBrickWrit);
Case2(107, "同上，但在地表、不在神庙（古砖密令的地利不满足，断途石圈的满足）", seal, Core(Order, Earth, 3), true, false, new[] { "surface" }, golemBag.Concat(brokenBag).ToArray(), RiteKind.BrokenPath);
Case2(108, "律·土 阶3＋夜晚＋有电线＋神庙＋齿轮卡锁和古砖密令两套祭品都带（天时分开：夜晚只有齿轮卡锁成立）", seal, Core(Order, Earth, 3), false, false, new[] { "wire", "temple" }, gearBag.Concat(golemBag).ToArray(), RiteKind.GearLock);
Case2(109, "火·水 阶2（对石巨人一个都对不上）＋白天神庙＋只带古砖密令祭品（祭品先于阵核，仍选它，成残印）", seal, Core(Fire, Water, 2), true, false, new[] { "temple" }, golemBag, RiteKind.GolemBrickWrit);
Case2(110, "水·风 阶3（别的阵核）＋白天神庙＋背包空（没有谁要这颗阵核，通用封锁）", seal, Core(Water, Air, 3), true, false, new[] { "temple" }, Array.Empty<string>(), RiteKind.BindBasic);
string[] stillBag = BagOf(RiteKind.StillWind), seaBag2 = BagOf(RiteKind.SeaVeil);
CrystalData waterAir = Core(Water, Air, 3);
Case2(111, "水·风 阶3＋重岩基座＋无风＋海边＋只带静风咒祭品", domain, waterAir, false, false, new[] { "ocean", "surface" }, stillBag, RiteKind.StillWind, wl: true);
Case2(112, "同上，但风大（天时不对；预览的拒绝会拦住开始，选配方仍是它）", domain, waterAir, false, false, new[] { "ocean", "surface" }, stillBag, RiteKind.StillWind);
Case2(113, "水·风 阶3＋雨天地表＋只带海雾帷祭品（同基座同签名，海雾帷照旧）", domain, waterAir, false, true, new[] { "surface" }, seaBag2, RiteKind.SeaVeil);
Case2(114, "水·风 阶3＋无风＋不下雨＋海边＋静风咒和海雾帷两套祭品都带（无风的是静风咒，下雨的才是海雾帷）", domain, waterAir, false, false, new[] { "ocean", "surface" }, stillBag.Concat(seaBag2).ToArray(), RiteKind.StillWind, wl: true);
Case2(115, "水·风 阶3＋下雨＋风大＋海边＋两套祭品都带（下雨的是海雾帷）", domain, waterAir, false, true, new[] { "ocean", "surface" }, stillBag.Concat(seaBag2).ToArray(), RiteKind.SeaVeil);
Case2(116, "水·风 阶3＋下雨＋无风＋海边＋两套祭品都带（两边天时地利都成立：静风咒 Preferred，不看登记顺序）", domain, waterAir, false, true, new[] { "ocean", "surface" }, stillBag.Concat(seaBag2).ToArray(), RiteKind.StillWind, wl: true);
Case2(117, "水·风 阶3＋晴天＋风大＋海边＋背包空（评审 S6 那一格：两边天时都不满足、地利都满足；静风咒 Preferred）", domain, waterAir, false, false, new[] { "ocean", "surface" }, Array.Empty<string>(), RiteKind.StillWind);
Case2(118, "同上，但在内陆地表（静风咒的地利不满足，海雾帷的满足）", domain, waterAir, false, false, new[] { "surface" }, Array.Empty<string>(), RiteKind.SeaVeil);
Case2(119, "水·风 阶3＋无风＋晴天＋内陆地表＋背包空（天时分开：无风的是静风咒；地利不满足但天时先筛）", domain, waterAir, false, false, new[] { "surface" }, Array.Empty<string>(), RiteKind.StillWind, wl: true);

// ---- M4 T4-b: the twilight veil (domain form, midnight, hallowed ground) and the true-name chant (summon form, dungeon), real parameters ----
P();
P("### M4 T4-b 新增格：暮帘（RiteKind 106）、真名点唱（107）；格号 120–132（T4-b 报告里原编 103–115，集成时统一 +17）");
P("| # | 情形 | 新顺序选中 | 旧顺序选中 | 反注册顺序选中 | 期望 |");
P("|---|---|---|---|---|---|");
string[] duskBag = BagOf(RiteKind.TwilightVeil), songBag = BagOf(RiteKind.TrueNameSong), pillarBag = BagOf(RiteKind.PillarStardust);
CrystalData lightAir = Core(AspectId("Light"), Air, 3);
Case2(120, "律·火·风 星核晶＋重岩基座＋午夜神圣地＋只带暮帘祭品", domain, Star(Fire, Air, Order), false, false, new[] { "hallow" }, duskBag, RiteKind.TwilightVeil, mn: true);
Case2(121, "同上，但白天（时辰不对，仍选暮帘，成残印）", domain, Star(Fire, Air, Order), true, false, new[] { "hallow" }, duskBag, RiteKind.TwilightVeil);
Case2(122, "同上，夜晚但不是午夜（时辰不对，仍选暮帘，成残印）", domain, Star(Fire, Air, Order), false, false, new[] { "hallow" }, duskBag, RiteKind.TwilightVeil);
Case2(123, "光·风 阶3 晶体（光 = 火＋律，对上 3 个）＋午夜神圣地＋只带暮帘祭品", domain, lightAir, false, false, new[] { "hallow" }, duskBag, RiteKind.TwilightVeil, mn: true);
Case2(124, "火·律 阶3 晶体（对上 2 个）＋午夜神圣地＋背包空（只有暮帘接受它，通用领域让路）", domain, Core(Fire, Order, 3), false, false, new[] { "hallow" }, Array.Empty<string>(), RiteKind.TwilightVeil, mn: true);
Case2(125, "风·土 阶2 晶体（只对上风 1 个，没人要）＋重岩基座＋背包空（通用领域）", domain, Core(Air, Earth, 2), false, false, new[] { "hallow" }, Array.Empty<string>(), RiteKind.DomainBasic, mn: true);
Case2(126, "水·风 阶3＋雨夜神圣地＋暮帘和海雾帷两套祭品都带（暮帘的阵核只对上风 1 个，拒绝；海雾帷）", domain, Core(Water, Air, 3), false, true, new[] { "hallow", "surface" }, duskBag.Concat(BagOf(RiteKind.SeaVeil)).ToArray(), RiteKind.SeaVeil, mn: true);
Case2(127, "律·虚 阶3＋唤引铃座＋地牢＋星尘柱和真名点唱两套祭品都带（两条地利都满足：真名点唱 Preferred，不看登记顺序）", summon, Core(Order, Void, 3), true, false, new[] { "dungeon" }, pillarBag.Concat(songBag).ToArray(), RiteKind.TrueNameSong);
Case2(128, "同上，但在地表（真名点唱的地利不满足，星尘柱）", summon, Core(Order, Void, 3), true, false, new[] { "surface" }, pillarBag.Concat(songBag).ToArray(), RiteKind.PillarStardust);
Case2(129, "律·虚 阶3＋地牢＋只带星尘柱祭品（祭品先于地利：星尘柱）", summon, Core(Order, Void, 3), true, false, new[] { "dungeon" }, pillarBag, RiteKind.PillarStardust);
Case2(130, "乱·虚 阶3＋地牢＋只带真名点唱祭品（阵核对不上 虚·律，仍选它，成残印）", summon, Core(Chaos, Void, 3), true, false, new[] { "dungeon" }, songBag, RiteKind.TrueNameSong);
Case2(131, "星核晶 虚·律·乱＋地牢＋只带真名点唱祭品（对上 虚·律 两个，过）", summon, Star(Void, Order, Chaos), false, false, new[] { "dungeon" }, songBag, RiteKind.TrueNameSong);
Case2(132, "律·虚 阶3＋地牢＋背包空（真名点唱和星尘柱的阵核都收，地利分开：真名点唱）", summon, Core(Order, Void, 3), true, false, new[] { "dungeon" }, Array.Empty<string>(), RiteKind.TrueNameSong);
midnight = false;

// ---- M4 T5-a: the wet-wood curse (burst form, Pumpkin Moon), the hearth core (domain form ward, Frost Moon) and the magnetic chaos ward (seal form ward, Martian Madness), real parameters ----
P();
P("### M4 T5-a 新增格：湿木咒（RiteKind 109）、炉心（110）、磁乱结界（111）；格号 133–152（T5-bc 用 160 起）");
P("| # | 情形 | 新顺序选中 | 旧顺序选中 | 反注册顺序选中 | 期望 |");
P("|---|---|---|---|---|---|");
string[] wetBag = BagOf(RiteKind.WetWoodCurse), hearthBag = BagOf(RiteKind.FrostHearth), magnetBag = BagOf(RiteKind.MagnetChaosWard), hearthfireBag = BagOf(RiteKind.Hearth);
CrystalData waterLife = Core(Water, Life, 3), fireEarth = Core(Fire, Earth, 3), chaosOrder = Core(Chaos, Order, 3);
Case2(133, "水·生 阶3＋三角基座＋夜雨地表＋只带湿木咒祭品", burst, waterLife, false, true, new[] { "surface" }, wetBag, RiteKind.WetWoodCurse);
Case2(134, "同上，但晴天（天时不对，仍选湿木咒，成残印）", burst, waterLife, false, false, new[] { "surface" }, wetBag, RiteKind.WetWoodCurse);
Case2(135, "同上，但白天下雨（不是夜里，仍选湿木咒，成残印）", burst, waterLife, true, true, new[] { "surface" }, wetBag, RiteKind.WetWoodCurse);
Case2(136, "水·生 阶3＋夜雨地表＋背包空（只有湿木咒接受这颗阵核，通用爆发没有 CoreOk，让位给“阵核对上的”）", burst, waterLife, false, true, new[] { "surface" }, Array.Empty<string>(), RiteKind.WetWoodCurse);
Case2(137, "水·生 阶3＋夜雨地表＋湿木咒和通用爆发两套祭品都带（阵核先于时辰：湿木咒）", burst, waterLife, false, true, new[] { "surface" }, wetBag.Concat(burstBag).ToArray(), RiteKind.WetWoodCurse);
Case2(138, "乱·律 阶3（碎晶音叉的阵核）＋夜雨地表＋只带湿木咒祭品（阵核对不上 水·生，仍选它，成残印）", burst, chaosOrder, false, true, new[] { "surface" }, wetBag, RiteKind.WetWoodCurse);
Case2(139, "无阵核＋夜雨地表＋只带湿木咒祭品（祭品先于阵核；没有阵核做不出秘印，由阵图拦住）", burst, default, false, true, new[] { "surface" }, wetBag, RiteKind.WetWoodCurse);
Case2(140, "火·土 阶3＋重岩基座＋夜晚地表＋只带炉心祭品", domain, fireEarth, false, false, new[] { "surface" }, hearthBag, RiteKind.FrostHearth);
Case2(141, "同上，但白天（天时不对，仍选炉心，成残印）", domain, fireEarth, true, false, new[] { "surface" }, hearthBag, RiteKind.FrostHearth);
Case2(142, "火·土 阶3＋夜晚地表＋背包空（只有炉心接受这颗阵核，通用领域让路）", domain, fireEarth, false, false, new[] { "surface" }, Array.Empty<string>(), RiteKind.FrostHearth);
Case2(143, "火·土 阶3＋雨夜雪地＋炉心和炉心篝火两套祭品都带（篝火要火·生的阵核，火·土拒绝；炉心）", domain, fireEarth, false, true, new[] { "snow", "surface" }, hearthBag.Concat(hearthfireBag).ToArray(), RiteKind.FrostHearth);
Case2(144, "火·生 阶3＋雨天雪地＋只带炉心篝火祭品（独眼巨鹿的炉心篝火照旧）", domain, Core(Fire, Life, 3), true, true, new[] { "snow" }, hearthfireBag, RiteKind.Hearth);
Case2(145, "火·生 阶3＋夜晚地表＋炉心和炉心篝火两套祭品都带（火·生只对上火 1 个：炉心的阵核拒绝，篝火的收下）", domain, Core(Fire, Life, 3), false, true, new[] { "snow", "surface" }, hearthBag.Concat(hearthfireBag).ToArray(), RiteKind.Hearth);
Case2(146, "乱·律 阶3＋锁链桩＋高处＋只带磁乱结界祭品", seal, chaosOrder, true, false, new[] { "high" }, magnetBag, RiteKind.MagnetChaosWard);
Case2(147, "同上，但在地表、不在高处（地利不对，仍选磁乱结界，成残印）", seal, chaosOrder, true, false, new[] { "surface" }, magnetBag, RiteKind.MagnetChaosWard);
Case2(148, "乱·律 阶3＋高处＋背包空（只有磁乱结界接受这颗阵核：古砖密令要对上土·火·律中的 2 个，乱·律只有律 1 个）", seal, chaosOrder, true, false, new[] { "high" }, Array.Empty<string>(), RiteKind.MagnetChaosWard);
Case2(149, "律·土 阶3＋白天＋高处＋磁乱结界和断途石圈两套祭品都带（磁乱结界的阵核拒绝律·土，断途石圈）", seal, Core(Order, Earth, 3), true, false, new[] { "high", "surface" }, magnetBag.Concat(brokenBag).ToArray(), RiteKind.BrokenPath);
Case2(150, "乱·律 阶3＋夜晚＋高处＋磁乱结界和齿轮卡锁两套祭品都带（齿轮卡锁要律·土，拒绝乱·律；磁乱结界）", seal, chaosOrder, false, false, new[] { "high", "wire" }, magnetBag.Concat(gearBag).ToArray(), RiteKind.MagnetChaosWard);
Case2(151, "土·火·律 星核晶＋高处＋只带磁乱结界祭品（星核晶对 乱·律 只有律 1 个：阵核拒绝，仍选它，成残印）", seal, Star(Fire, Earth, Order), true, false, new[] { "high" }, magnetBag, RiteKind.MagnetChaosWard);
Case2(152, "同上但带古砖密令祭品＋白天神庙（高处＋神庙都成立；祭品先于阵核：古砖密令）", seal, Star(Fire, Earth, Order), true, false, new[] { "high", "temple" }, BagOf(RiteKind.GolemBrickWrit), RiteKind.GolemBrickWrit);
midnight = false;
// ---- M4 T5-b: the three other pillars (solar, vortex, nebula; the stardust row is T1's) and the generic block, real parameters. Cells 160-179 (T5-a has 133 on). ----
P();
P("### M4 T5-b 新增格：四柱共振·日耀／星旋／星云（RiteKind 112–114）、通用封锁（116）；格号 160–179");
P("| # | 情形 | 新顺序选中 | 旧顺序选中 | 反注册顺序选中 | 期望 |");
P("|---|---|---|---|---|---|");
string[] solarBag = BagOf(RiteKind.PillarSolar), vortexBag = BagOf(RiteKind.PillarVortex), nebulaBag = BagOf(RiteKind.PillarNebula), allPillarBags = solarBag.Concat(vortexBag).Concat(nebulaBag).Concat(pillarBag).ToArray();
string[] bindBag = BagOf(RiteKind.BindBasic), gearBag2 = BagOf(RiteKind.GearLock);
Case2(160, "火·律 阶3＋唤引铃座＋只带日耀柱祭品", summon, Core(Fire, Order, 3), true, false, new[] { "surface" }, solarBag, RiteKind.PillarSolar);
Case2(161, "风·律 阶3＋唤引铃座＋只带星旋柱祭品", summon, Core(Air, Order, 3), true, false, new[] { "surface" }, vortexBag, RiteKind.PillarVortex);
Case2(162, "乱·虚 阶3＋唤引铃座＋只带星云柱祭品", summon, Core(Chaos, Void, 3), true, false, new[] { "surface" }, nebulaBag, RiteKind.PillarNebula);
Case2(163, "风·律 阶3 阵核＋只带日耀柱祭品（祭品先于阵核；对不上 火·律，仍选日耀，成残印，照样留余烬）", summon, Core(Air, Order, 3), true, false, new[] { "surface" }, solarBag, RiteKind.PillarSolar);
Case2(164, "火·律 阶3＋四根柱的碎片套都带（阵核决定：只有日耀接受 火·律 两个）", summon, Core(Fire, Order, 3), true, false, new[] { "surface" }, allPillarBags, RiteKind.PillarSolar);
Case2(165, "风·律 阶3＋四套都带（星旋 风·律 对上 2，日耀、星尘只对上 律 1 个）", summon, Core(Air, Order, 3), true, false, new[] { "surface" }, allPillarBags, RiteKind.PillarVortex);
Case2(166, "乱·虚 阶3＋四套都带（星云 乱·虚 对上 2，星尘只对上 虚 1 个）", summon, Core(Chaos, Void, 3), true, false, new[] { "surface" }, allPillarBags, RiteKind.PillarNebula);
Case2(167, "律·虚 阶3＋四套都带＋地表（星尘 律·虚 对上 2，其余只对上 1 个；真名点唱的祭品没带）", summon, Core(Order, Void, 3), true, false, new[] { "surface" }, allPillarBags, RiteKind.PillarStardust);
Case2(168, "星核晶 火·律·乱＋四套都带（日耀 火·律 2；星旋、星尘各 1，星云 乱·虚 1）", summon, Star(Fire, Order, Chaos), true, false, new[] { "surface" }, allPillarBags, RiteKind.PillarSolar);
Case2(169, "火·律 阶3＋背包空（日耀接受它，通用唤引让路）", summon, Core(Fire, Order, 3), true, false, new[] { "surface" }, Array.Empty<string>(), RiteKind.PillarSolar);
Case2(170, "乱·虚 阶3＋背包空（星云接受它，通用唤引让路）", summon, Core(Chaos, Void, 3), true, false, new[] { "surface" }, Array.Empty<string>(), RiteKind.PillarNebula);
Case2(171, "火·水 阶2＋锁链桩＋背包空（没有封锁形秘仪要这颗阵核，通用封锁是唯一接受它的）", seal, Core(Fire, Water, 2), true, false, new[] { "surface" }, Array.Empty<string>(), RiteKind.BindBasic);
Case2(172, "同阵核＋只带通用封锁祭品（铁锭 10、锁链 10）", seal, Core(Fire, Water, 2), true, false, new[] { "surface" }, bindBag, RiteKind.BindBasic);
Case2(173, "律·土 阶3 阵核＋只带通用封锁祭品（阵核被断途石圈、齿轮卡锁占着，只有通用封锁有祭品：选它，成残印，阵核不耗）", seal, Core(Order, Earth, 3), true, false, new[] { "surface" }, bindBag, RiteKind.BindBasic);
Case2(174, "律·土 阶3＋夜晚＋有电线＋齿轮卡锁和通用封锁两套祭品都带（通用封锁只在没有别的可选时才选）", seal, Core(Order, Earth, 3), false, false, new[] { "wire" }, gearBag2.Concat(bindBag).ToArray(), RiteKind.GearLock);
Case2(175, "风 阶1＋只带通用封锁祭品（阶 1 不够，成残印，仍选它）", seal, Core(Air, -1, 1), true, false, new[] { "surface" }, bindBag, RiteKind.BindBasic);
Case2(176, "无阵核＋只带通用封锁祭品", seal, default, true, false, new[] { "surface" }, bindBag, RiteKind.BindBasic);
Case2(177, "水·风 阶3（海雾帷、静风咒都是领域形，不抢封锁形）＋锁链桩＋背包空", seal, Core(Water, Air, 3), true, false, new[] { "surface" }, Array.Empty<string>(), RiteKind.BindBasic);
Case2(178, "星核晶 虚·律·乱＋锁链桩＋带通用封锁祭品（阵核被天穹封印占着，祭品先于阵核：通用封锁，成残印）", seal, Star(Void, Order, Chaos), true, false, new[] { "surface" }, bindBag, RiteKind.BindBasic);
Case2(179, "火·水 阶2＋只带古砖密令祭品＋白天神庙（别的秘仪的祭品先于通用封锁）", seal, Core(Fire, Water, 2), true, false, new[] { "temple" }, BagOf(RiteKind.GolemBrickWrit), RiteKind.GolemBrickWrit);

// ---- M4 T5-c: the generic mirror, anchor and summon, real offerings. Cells 180-199. ----
P();
P("### M4 T5-c 新增格：通用镜像（117）、通用锚定（118）、通用唤引（119）；格号 180–199");
P("| # | 情形 | 新顺序选中 | 旧顺序选中 | 反注册顺序选中 | 期望 |");
P("|---|---|---|---|---|---|");
string[] mirrorBag = BagOf(RiteKind.MirrorBasic), anchorBag = BagOf(RiteKind.AnchorBasic), summonBag = BagOf(RiteKind.SummonBasic), nodeBag = BagOf(RiteKind.NodeCreate), nailBag = BagOf(RiteKind.AbyssNail);
string[] veilBag2 = BagOf(RiteKind.MirrorVeil), prismBag = BagOf(RiteKind.TwinPrism), chantBag = BagOf(RiteKind.TrueNameSong);
Case2(180, "风·土 阶2＋镜面基座＋背包空（谁都不要这颗阵核，通用镜像）", mirror, Core(Air, Earth, 2), true, false, new[] { "surface" }, Array.Empty<string>(), RiteKind.MirrorBasic);
Case2(181, "同阵核＋只带通用镜像祭品（玻璃 20、蓝宝石 1）", mirror, Core(Air, Earth, 2), true, false, new[] { "surface" }, mirrorBag, RiteKind.MirrorBasic);
Case2(182, "火·律 阶3＋夜晚地表＋只带通用镜像祭品（阵核被双镜棱光、伪日轮占着；祭品先于阵核：通用镜像，成残印，阵核不耗）", mirror, Core(Fire, Order, 3), false, false, new[] { "surface" }, mirrorBag, RiteKind.MirrorBasic);
Case2(183, "火·律 阶3＋夜晚地表＋镜光帷幕和通用镜像两套祭品都带（通用镜像的阵核规则拒绝 火·律，镜光帷幕没有阵核规则，留下）", mirror, Core(Fire, Order, 3), false, false, new[] { "surface" }, veilBag2.Concat(mirrorBag).ToArray(), RiteKind.MirrorVeil);
Case2(184, "水·风 阶3＋夜晚地表＋镜光帷幕和通用镜像两套祭品都带（没人要这颗阵核：通用镜像有阵核规则且接受，镜光帷幕没有阵核规则，先看接受的一边，所以通用镜像）", mirror, Core(Water, Air, 3), false, false, new[] { "surface" }, veilBag2.Concat(mirrorBag).ToArray(), RiteKind.MirrorBasic);
Case2(185, "火·律 阶3＋夜晚地表＋双镜棱光和通用镜像两套祭品都带", mirror, Core(Fire, Order, 3), false, false, new[] { "surface" }, prismBag.Concat(mirrorBag).ToArray(), RiteKind.TwinPrism);
Case2(186, "水·虚 阶3＋夜晚猩红之地＋背包空（真视之眼接受含虚的阵核，通用镜像让路）", mirror, Core(Water, Void, 3), false, false, new[] { "crimson" }, Array.Empty<string>(), RiteKind.TrueSight);
Case2(187, "水·风 阶2＋镇渊铁桩＋背包空（谁都不要，通用锚定）", anchor, Core(Water, Air, 2), true, false, new[] { "surface" }, Array.Empty<string>(), RiteKind.AnchorBasic);
Case2(188, "同阵核＋只带通用锚定祭品（石块 50、铁锭 5）", anchor, Core(Water, Air, 2), true, false, new[] { "surface" }, anchorBag, RiteKind.AnchorBasic);
Case2(189, "地·律 阶3＋背包空（立枢要阶 3 且不含熔，接受这颗阵核，通用锚定让路）", anchor, Core(Earth, Order, 3), true, false, new[] { "surface" }, Array.Empty<string>(), RiteKind.NodeCreate);
Case2(190, "地·律 阶2＋立枢和通用锚定两套祭品都带（立枢要阶 3，拒绝；只剩通用锚定接受）", anchor, Core(Earth, Order, 2), true, false, new[] { "surface" }, nodeBag.Concat(anchorBag).ToArray(), RiteKind.AnchorBasic);
Case2(191, "熔晶 阶3＋地狱＋镇渊钉和通用锚定两套祭品都带（熔晶是镇渊钉的阵核）", anchor, Core(AspectId("Magma"), -1, 3), true, false, new[] { "underworld" }, nailBag.Concat(anchorBag).ToArray(), RiteKind.AbyssNail);
Case2(192, "水·火 阶2＋唤引铃座＋背包空（谁都不要，通用唤引）", summon, Core(Water, Fire, 2), true, false, new[] { "surface" }, Array.Empty<string>(), RiteKind.SummonBasic);
Case2(193, "同阵核＋只带通用唤引祭品（暗影之魂 3、魔力花 1）", summon, Core(Water, Fire, 2), true, false, new[] { "surface" }, summonBag, RiteKind.SummonBasic);
Case2(194, "火·律 阶3＋只带通用唤引祭品（阵核被日耀柱占着；祭品先于阵核：通用唤引，成残印，阵核不耗）", summon, Core(Fire, Order, 3), true, false, new[] { "surface" }, summonBag, RiteKind.SummonBasic);
Case2(195, "火·律 阶3＋日耀柱和通用唤引两套祭品都带（通用唤引只在没有别的可选时才选）", summon, Core(Fire, Order, 3), true, false, new[] { "surface" }, solarBag.Concat(summonBag).ToArray(), RiteKind.PillarSolar);
Case2(196, "水·火 阶2＋四根柱的碎片套和通用唤引祭品全带（没有柱接受这颗阵核，通用唤引接受）", summon, Core(Water, Fire, 2), true, false, new[] { "surface" }, allPillarBags.Concat(summonBag).ToArray(), RiteKind.SummonBasic);
Case2(197, "律·虚 阶3＋地牢＋真名点唱和通用唤引两套祭品都带", summon, Core(Order, Void, 3), true, false, new[] { "dungeon" }, chantBag.Concat(summonBag).ToArray(), RiteKind.TrueNameSong);
Case2(198, "风·土 阶2＋唤引铃座＋背包空（没人要，通用唤引）", summon, Core(Air, Earth, 2), true, false, new[] { "surface" }, Array.Empty<string>(), RiteKind.SummonBasic);
Case2(199, "水·火 阶2＋四根柱的碎片套都带、没有通用祭品（没有谁接受阵核，四条都有祭品，只能按登记顺序：日耀在前；四条在同一个 OnModLoad 循环里登记，顺序固定）", summon, Core(Water, Fire, 2), true, false, new[] { "surface" }, allPillarBags, RiteKind.PillarSolar, fixedOrder: true);

// ---- the cell of plan-review S6 / plan 0-15: 水·风 core on the stone pedestal, no offerings, still-wind curse vs sea veil (same pedestal, same signature) ----
P();
P("### 评审 S6 那一格：阵核 水·风 阶3＋重岩基座＋两边祭品都不带（静风咒 vs 海雾帷）");
P("静风咒的天时是\"无风\"（`windless`），海雾帷的天时是\"雨天\"。表中每行一个世界；`注册顺序` 是 静风咒先／海雾帷先 两种加载顺序下选中的配方。");
P();
P("| 无风 | 雨 | 地点 | 静风咒先注册 | 海雾帷先注册 | 结论 |");
P("|---|---|---|---|---|---|");
{
	var sea = domain.Find(r => r.Kind == RiteKind.SeaVeil);
	var still = domain.Find(r => r.Kind == RiteKind.StillWind);
	foreach (bool wl in new[] { true, false }) foreach (bool rn in new[] { true, false }) foreach (string place in new[] { "ocean", "inland" }) {
		day = false; rain = rn; windless = wl; newMoon = false; site.Clear(); site.Add(place == "ocean" ? "ocean" : "surface"); if (place == "ocean") site.Add("surface");
		carried.Clear();
		RiteKind a = New(new List<RiteRecipe> { still, sea }, Core(Water, Air, 3)).Kind, b = New(new List<RiteRecipe> { sea, still }, Core(Water, Air, 3)).Kind;
		P($"| {(wl ? "是" : "否")} | {(rn ? "是" : "否")} | {(place == "ocean" ? "海洋" : "内陆地表")} | {a} | {b} | {(a == b ? "确定：" + a : "⚠ 顺序相关（两边天时都不满足，地利也都满足）")} |");
	}
	windless = false;
}

// ---- 律·虚 shared by the true-name chant (dungeon) and the stardust pillar (any site), both with their own offerings ----
P();
P("### 律·虚 阶3＋唤引铃座：真名点唱与星尘柱共用签名，两套祭品都带");
P("| 地点 | 星尘柱先注册 | 真名点唱先注册 | 结论 |");
P("|---|---|---|---|");
foreach (string place in new[] { "surface", "dungeon" }) {
	day = true; rain = false; site.Clear(); site.Add(place);
	carried.Clear(); foreach (string o in offerNames[RiteKind.PillarStardust].Concat(offerNames[RiteKind.TrueNameSong])) carried.Add(o);
	var songR = summon.Find(r => r.Kind == RiteKind.TrueNameSong); var pillarR = summon.Find(r => r.Kind == RiteKind.PillarStardust);
	RiteKind a = New(new List<RiteRecipe> { pillarR, songR }, Core(Order, Void, 3)).Kind, b = New(new List<RiteRecipe> { songR, pillarR }, Core(Order, Void, 3)).Kind;
	P($"| {(place == "dungeon" ? "地牢" : "地表")} | {a} | {b} | {(a == b ? "确定：" + a : "⚠ 顺序相关")} |");
}

// ---- intended recipe x core grid ----
void Grid(string title, List<RiteRecipe> list)
{
	P();
	P($"### {title}：打算做的配方（祭品、天时、地利都按它自己的）× 阵核 → 新顺序选中（旧顺序不同时括号写旧）");
	P("| 打算做 | " + string.Join(" | ", cores.Select(c => c.name)) + " |");
	P("|---|" + string.Concat(cores.Select(_ => "---|")));
	foreach (RiteRecipe want in list) {
		var cells = new List<string>();
		foreach ((string _, CrystalData core) in cores) {
			bool d = want.Kind is RiteKind.SleepCloud or RiteKind.FalseSun or RiteKind.BrokenPath or RiteKind.CrystalFork or RiteKind.GolemBrickWrit;
			bool r = want.Kind is RiteKind.MountainSeal or RiteKind.Hearth or RiteKind.RustRain or RiteKind.SeaVeil or RiteKind.WetWoodCurse;
			string[] sites = want.Kind switch {
				RiteKind.Hearth => new[] { "snow" }, RiteKind.SleepCloud => new[] { "jungle" }, RiteKind.Withering => new[] { "undergroundJungle" },
				RiteKind.RustRain => new[] { "underground" }, RiteKind.TuneToll => new[] { "nearTower" }, RiteKind.TrueSight => new[] { "crimson" },
				RiteKind.VeinChain => new[] { "corrupt" }, RiteKind.Requiem => new[] { "dungeon" }, RiteKind.GearLock => new[] { "wire" },
				RiteKind.CrystalFork => new[] { "hallow" }, RiteKind.CrystalGuard => new[] { "stand" },
				RiteKind.MagnetChaosWard => new[] { "high" }, // M4 T5-a: the core above half of the surface depth
				RiteKind.GolemBrickWrit => new[] { "temple" }, RiteKind.StillWind => new[] { "ocean", "surface" }, // M4 T4-a: a temple wall behind the core; the ocean beach is also surface

				_ => new[] { "surface" },
			};
			midnight = want.Kind == RiteKind.TwilightVeil;
			Setup(want.Kind, d, r, sites);
			RiteKind now = New(list, core).Kind, was = Old(list, core).Kind;
			cells.Add(now == was ? now.ToString() : $"{now} (旧:{was})");
		}
		P($"| {want.Kind} | " + string.Join(" | ", cells) + " |");
	}
}
Grid("领域形（石座）", domain);
Grid("镜像形（镜座）", mirror);
Grid("封锁形（锁链桩）", seal);
Grid("爆发形（三角基座）", burst);
Grid("唤引形（唤引铃座，M4 新）", summon);
Grid("锚定形（镇渊铁桩）", anchor);
Grid("净化基座（净化与林地祭坛）", purify);
midnight = false;

// ---- Qiyao altar: intended rite (its own work item, offerings, time and site) x core ----
P();
P("### 七曜台：打算做的仪式（带着它自己的工件和祭品、天时地利都按它自己的）× 阵核 → 选中");
P("| 打算做 | " + string.Join(" | ", cores.Select(c => c.name)) + " |");
P("|---|" + string.Concat(cores.Select(_ => "---|")));
foreach (RiteRecipe want in qiyao) {
	var cells = new List<string>();
	foreach ((string _, CrystalData core) in cores) {
		curCore = core;
		work = want.Kind == RiteKind.Fuse ? "crystal" : qiyaoWork[want.Kind][0];
		day = want.Kind is RiteKind.Rebind2 or RiteKind.Rebind7 or RiteKind.GeoFuseLight;
		site.Clear();
		foreach (string s in want.Kind switch {
			RiteKind.Rebind2 or RiteKind.Rebind7 => new[] { "surface" }, RiteKind.Open1 or RiteKind.Open2 => new[] { "underground" }, RiteKind.GeoFuseLight => new[] { "hallow" },
			RiteKind.GeoFuseSpirit => new[] { "dungeon" }, RiteKind.Fuse => new[] { "aura500" },
			RiteKind.StarCore or RiteKind.Rebind8 or RiteKind.ForgeUltSolar or RiteKind.ForgeUltVortex or RiteKind.ForgeUltNebula or RiteKind.ForgeUltStardust => new[] { "space" },
			_ => Array.Empty<string>() })
			site.Add(s);
		carried.Clear(); foreach (string o in offerNames[want.Kind]) carried.Add(o);
		RiteKind now = NewQ(core).Kind;
		cells.Add(now == want.Kind ? now.ToString() : $"**{now}**");
	}
	P($"| {want.Kind} | " + string.Join(" | ", cells) + " |");
}
// The pair that must not read as plain fusing: 腐 core + 雾 work crystal, with the offerings of both rites, in the dungeon and elsewhere.
P();
P("### 七曜台：腐晶阵核＋雾晶工件，带两套祭品（融晶、地利融晶·灵）");
P("| 地点 | 选中 |");
P("|---|---|");
foreach (string where in new[] { "dungeon", "aura500" }) {
	curCore = Core(Life, Void, 3); work = "mistCrystal"; day = false;
	site.Clear(); site.Add(where);
	carried.Clear(); foreach (string o in offerNames[RiteKind.Fuse].Concat(offerNames[RiteKind.GeoFuseSpirit])) carried.Add(o);
	P($"| {(where == "dungeon" ? "地牢" : "灵气 500 的普通地")} | {NewQ(curCore).Kind} |");
}

// Both offerings sets in the bag (the grove and the purification rite share Daybloom): the core decides, then the registration order.
P();
P("### 净化基座：两套祭品都带着");
P("| 阵核 | 选中 |");
P("|---|---|");
day = true; rain = false; site.Clear();
carried.Clear(); foreach (string o in offerNames[RiteKind.Purify].Concat(offerNames[RiteKind.GroveAltar])) carried.Add(o);
foreach ((string name, CrystalData core) in cores)
	P($"| {name} | {New(purify, core).Kind} |");

// ---- T0 acceptance checks that can run outside the game (no Terraria world state): 2 (zone tables), 3 / 9 (crystal v3: save, network, stack, craft refusal), Match = 3 ----
P();
P("### T0 验收：能在游戏外跑的检查");
P("| 项 | 结果 |");
P("|---|---|");
void Check(string name, bool ok, string detail = "")
{
	P($"| {name} | {(Expect(ok) ? "✓" : "✗")} {detail} |");
}
// 2: the stage tables
{
	Type zones = typeof(ArcaneResonance.Common.Players.ArcaneZones);
	float[] Arr(string n) => (float[])zones.GetField(n, BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
	float[] oldStage = { 1.25f, 1.30f, 1.35f, 1.40f, 1.42f, 1.45f }, oldBody = { 0.25f, 0.25f, 0.25f, 0.26f, 0.30f, 0.33f }, oldGear = { 0.12f, 0.12f, 0.12f, 0.12f, 0.12f, 0.16f };
	float[] oldPool = { 2f, 2f, 2f, 4f, 4f, 6f };
	string[] names = { "stageCaps", "bodyCaps", "gearCaps", "potionCaps", "poolRegens" };
	foreach (string n in names)
		Check($"2 ArcaneZones.{n} 有 8 项", Arr(n).Length == 8, string.Join(" / ", Arr(n)));
	Check("2 P0-H3 阶段上限与旧代码逐档相同", Arr("stageCaps").Take(6).SequenceEqual(oldStage));
	Check("2 P0-H3 身体区上限相同", Arr("bodyCaps").Take(6).SequenceEqual(oldBody));
	Check("2 P0-H3 装备区上限相同", Arr("gearCaps").Take(6).SequenceEqual(oldGear));
	Check("2 P0-H3 药剂区上限相同（8%）", Arr("potionCaps").Take(6).All(v => v == 0.08f));
	Check("2 P0-H3 池旁回魔相同", Arr("poolRegens").Take(6).SequenceEqual(oldPool));
	Check("2 H4 = 阶段 1.50 / 身体 33% / 装备 20% / 药剂 10% / 回魔 6", Arr("stageCaps")[6] == 1.50f && Arr("bodyCaps")[6] == 0.33f && Arr("gearCaps")[6] == 0.20f && Arr("potionCaps")[6] == 0.10f && Arr("poolRegens")[6] == 6f);
	Check("2 H5 = 阶段 1.55 / 身体 33% / 装备 20% / 药剂 10% / 回魔 8", Arr("stageCaps")[7] == 1.55f && Arr("bodyCaps")[7] == 0.33f && Arr("gearCaps")[7] == 0.20f && Arr("potionCaps")[7] == 0.10f && Arr("poolRegens")[7] == 8f);
}
// 3 / 9: the crystal
{
	CrystalData star = Star(Chaos, Void, Order); // given out of order on purpose
	Check("3 星核晶三槽按 id 升序、阶 3、无特性", star.IsStarCore && star.AspectA == Void && star.AspectB == Order && star.AspectC == Chaos && star.Tier == 3 && star.Trait == 0);
	CrystalData plain = Core(Void, Order, 3), old2 = Core(Fire, -1, 2);
	Check("3 两槽晶体 AspectC = None、不是星核晶", plain.AspectC == AspectRegistry.None && !plain.IsStarCore && old2.AspectC == AspectRegistry.None);
	// an old (v2) save has no "c" key
	var v2 = new TagCompound { ["ver"] = 2, ["a"] = "Void", ["b"] = "Order", ["q"] = 80, ["t"] = 3 };
	CrystalData fromV2 = CrystalData.Load(v2);
	Check("3 旧档（v2，没有 c 键）读出 AspectC = None，内容与原晶体相等", fromV2.AspectC == AspectRegistry.None && fromV2 == plain);
	CrystalData back = CrystalData.Load(star.Save());
	Check("3 星核晶存读档往返：三魔素、相等；两槽晶体不写 c 键", back == star && back.AspectC == Chaos && star.Save().ContainsKey("c") && !plain.Save().ContainsKey("c"));
	byte[] bytes;
	using (var ms = new MemoryStream()) { using (var w = new BinaryWriter(ms)) star.Write(w); bytes = ms.ToArray(); }
	CrystalData net;
	using (var r = new BinaryReader(new MemoryStream(bytes))) net = CrystalData.Read(r);
	Check("3 网络往返：6 字节，三魔素、相等", bytes.Length == 6 && net == star && net.IsStarCore, $"（{bytes.Length} 字节）");
	Check("3 堆叠：星核晶 ≠ 同 A、B 的两槽晶体；两颗同样的星核晶相等", star != Core(Void, Order, 3) && star == Star(Void, Order, Chaos) && star.GetHashCode() == Star(Order, Chaos, Void).GetHashCode());
	Check("3 三个槽要是三个不同的基础魔素：重复或带复合时丢掉第三槽", !new CrystalData(Void, Void, 80, 3, CrystalTrait.None, Order).IsStarCore && !new CrystalData(Void, Order, 80, 3, CrystalTrait.None, AspectId("Magma")).IsStarCore);
	Check("3 WithTier / WithTrait 带上第三槽，阶仍是 3、不带特性", star.WithTier(4).AspectC == Chaos && star.WithTier(4).Tier == 3 && star.WithTrait(CrystalTrait.Resonance).AspectC == Chaos && star.WithTrait(CrystalTrait.Resonance).Trait == 0);
	var sealSig = new Signature(new[] { Void, Order, Chaos }, RiteForm.Summon, 0, 0, null);
	Check("3 Signatures.Match：星核晶 虚·律·乱 对月总签名 = 3", Signatures.Match(sealSig, new SigilData(star, RiteForm.Summon, false)) == 3);
	Check("3 同签名，虚·律 双晶 = 2、虚晶 = 1", Signatures.Match(sealSig, new SigilData(plain, RiteForm.Summon, false)) == 2 && Signatures.Match(sealSig, new SigilData(Core(Void, -1, 3), RiteForm.Summon, false)) == 1);
	Check("3 星核晶 火·土·律 对石巨人签名 土·火·律 = 3", Signatures.Match(new Signature(new[] { Earth, Fire, Order }, RiteForm.Seal, 0, 0, null), new SigilData(Star(Fire, Earth, Order), RiteForm.Seal, false)) == 3);
	Check("9 Has：三个槽都认；Satisfies 认以槽中两个基础魔素为父母的复合", star.Has(Void) && star.Has(Order) && star.Has(Chaos) && !star.Has(Fire) && Star(Fire, Order, Void).Satisfies(AspectId("Light")) && !Star(Fire, Void, Chaos).Satisfies(AspectId("Light")));
	Check("9 IsPlain3 拒收星核晶（融晶、地利融晶、淬晶的阵核和工件都过它）", !CrystalCraft.IsPlain3(star) && CrystalCraft.IsPlain3(plain));
	Check("9 TryFuse 拒收星核晶", !CrystalCraft.TryFuse(star, plain, out _) && !CrystalCraft.TryFuse(plain, star, out _));
	Check("9 铸符 RuneCoreOk 拒收星核晶", Enumerable.Range(0, 6).All(i => !CrystalCraft.RuneCoreOk(i, star)));
	Check("9 镶嵌件 InlayPiece.OfCrystal 拒收星核晶", InlayPiece.OfCrystal(star).IsEmpty && !InlayPiece.OfCrystal(plain).IsEmpty);
	Check("3 default(CrystalData) 空、AspectC = None", default(CrystalData).IsEmpty && default(CrystalData).AspectC == AspectRegistry.None && !default(CrystalData).IsStarCore);
	Check("以太：id 17，父母 光·灵（本表由反射按 EnsureBase 的顺序灌入，真实登记要进游戏看）", AspectId("Aether") == 17 && AspectRegistry.Get(17).ParentA == AspectId("Light") && AspectRegistry.Get(17).ParentB == AspectId("Spirit"));
}
// M4 T1: the star core rule (StarCoreRules is the mod's own code), T1 acceptance 4, and the sky seal's core test with the real signature rule
{
	int magma = AspectId("Magma");
	CrystalData made;
	bool ok1 = StarCoreRules.TryMake(Core(Void, -1, 3), Core(Order, Chaos, 3), out made);
	Check("T1-4 虚晶＋律·乱晶 → 虚·律·乱 星核晶，阶 3、品质 = 均值 − 10", ok1 && made.IsStarCore && made.AspectA == Void && made.AspectB == Order && made.AspectC == Chaos && made.Tier == 3 && made.Quality == 70);
	bool ok2 = StarCoreRules.TryMake(Core(magma, -1, 3), Core(Order, -1, 3), out made);
	Check("T1-4 熔晶（火·土）＋律晶 → 火·土·律", ok2 && made.IsStarCore && made.AspectA == Fire && made.AspectB == Earth && made.AspectC == Order);
	Check("T1-4 虚晶＋虚晶 → 只有 1 种魔素，星数不合（不做）", !StarCoreRules.TryMake(Core(Void, -1, 3), Core(Void, -1, 3), out _) && StarCoreRules.Count(StarCoreRules.Mask(Core(Void, -1, 3)) | StarCoreRules.Mask(Core(Void, -1, 3))) == 1);
	Check("T1-4 火·水＋土·风 → 4 种魔素，星数不合（不封顶）", !StarCoreRules.TryMake(Core(Fire, Water, 3), Core(Earth, Air, 3), out _) && StarCoreRules.Count(StarCoreRules.Mask(Core(Fire, Water, 3)) | StarCoreRules.Mask(Core(Earth, Air, 3))) == 4);
	Check("T1-4 复合魔素一直拆到底：灵（腐＋雾）与 光 的并集", StarCoreRules.Mask(AspectId("Spirit")) == (1 << Life | 1 << Void | 1 << Water | 1 << Air) && StarCoreRules.Count(StarCoreRules.Mask(AspectId("Aether"))) == 6);
	Check("T1-4 星核晶或带特性的晶体不能做输入", !StarCoreRules.TryMake(Star(Void, Order, Chaos), Core(Void, -1, 3), out _) && !StarCoreRules.TryMake(Core(Void, -1, 3).WithTrait(CrystalTrait.Resonance), Core(Order, Chaos, 3), out _) && !StarCoreRules.TryMake(Core(Void, -1, 2), Core(Order, Chaos, 3), out _));
	var seal3 = new Signature(new[] { Void, Order, Chaos }, RiteForm.Seal, 0, 0, null);
	bool SealCoreOk(CrystalData c) => c.IsStarCore && Signatures.Match(seal3, new SigilData(c, RiteForm.Seal, false)) == seal3.Aspects.Length; // the same test as SkySealRite.CoreOk
	Check("T1-3 天穹封印的阵核：星核晶 虚·律·乱 过；虚·律 双晶、星核晶 火·土·律、虚·律·乱 的复合替身都不过", SealCoreOk(Star(Void, Order, Chaos)) && !SealCoreOk(Core(Void, Order, 3)) && !SealCoreOk(Star(Fire, Earth, Order)) && !SealCoreOk(Star(Void, Order, Fire)) && !SealCoreOk(Core(AspectId("Decay"), Order, 3)));
	var stardust = new Signature(new[] { Order, Void }, RiteForm.Summon, 0, 0, null);
	Check("T1 星尘柱：律·虚 双晶对上 2；星核晶 虚·律·乱 也是 2（够）；火·律 只有 1", Signatures.Match(stardust, new SigilData(Core(Order, Void, 3), RiteForm.Summon, false)) == 2
		&& Signatures.Match(stardust, new SigilData(Star(Void, Order, Chaos), RiteForm.Summon, false)) == 2 && Signatures.Match(stardust, new SigilData(Core(Fire, Order, 3), RiteForm.Summon, false)) == 1);
}
// M4 T2-F: no two rites on one number (plan review M6), the aether crystal, the gates of the two last binding tiers, the forging core test
{
	string[] kindNames = Enum.GetNames(typeof(RiteKind));
	int[] kindValues = Enum.GetValues(typeof(RiteKind)).Cast<object>().Select(v => Convert.ToInt32(v)).ToArray();
	Check("T2-F RiteKind 枚举里没有两个名字同一个号", kindValues.Distinct().Count() == kindNames.Length, $"（{kindNames.Length} 个名字，{kindValues.Distinct().Count()} 个号）");
	var every = new[] { domain, mirror, seal, burst, summon, anchor, purify, qiyao, sky }.SelectMany(l => l).ToList();
	var twice = every.GroupBy(r => r.Kind).Where(g => g.Count() > 1).Select(g => g.Key.ToString()).ToList();
	Check("T2-F 本表所有配方里没有两个同 Kind（游戏里 RiteRecipes.Register 对重复 Kind 抛错）", twice.Count == 0, twice.Count == 0 ? $"（{every.Count} 条）" : string.Join(", ", twice));
	Check("T2-F 号公式 68 + 8 − 3 = 73 正是融晶，所以第 8 档显式传 Rebind8 = 95", (RiteKind)(68 + 8 - 3) == RiteKind.Fuse && (int)RiteKind.Rebind8 == 95 && RiteKind.Rebind8 != RiteKind.Fuse);
	Check("T2-F 铸终的号是 98–101", (int)RiteKind.ForgeUltSolar == 98 && (int)RiteKind.ForgeUltVortex == 99 && (int)RiteKind.ForgeUltNebula == 100 && (int)RiteKind.ForgeUltStardust == 101);
	CrystalData fireLife = Core(Fire, Life, 3), airOnly = Core(Air, -1, 3), magma3 = Core(AspectId("Magma"), -1, 3), tier2 = Core(Fire, -1, 2);
	Check("T2-F 铸终阵核：含火的 阶3 晶体过（火·生、熔 = 火·土 的复合），阶 2、星核晶、不含该魔素的不过",
		UltimateForge.CoreFits(fireLife, Fire) && UltimateForge.CoreFits(magma3, Fire) && !UltimateForge.CoreFits(tier2, Fire) && !UltimateForge.CoreFits(Star(Fire, Earth, Order), Fire) && !UltimateForge.CoreFits(airOnly, Fire) && UltimateForge.CoreFits(airOnly, Air));
	try {
		Terraria.NPC.downedMoonlord = false;
		CrystalData light = Core(AspectId("Light"), -1, 3), spirit = Core(AspectId("Spirit"), -1, 3);
		bool before = CrystalCraft.TryFuse(light, spirit, out _);
		Terraria.NPC.downedMoonlord = true;
		bool after = CrystalCraft.TryFuse(light, spirit, out CrystalData aeth);
		Check("T2-F 光晶＋灵晶：月亮领主前不起反应，月后融成以太晶（单魔素、阶 3、品质 = 均值 − 10 = 70）", !before && after && CrystalCraft.IsAether(aeth) && aeth.Tier == 3 && aeth.Quality == 70 && aeth.AspectB == AspectRegistry.None);
		Check("T2-F IsAether：以太晶是，光晶不是，星核晶不是", CrystalCraft.IsAether(aeth) && !CrystalCraft.IsAether(light) && !CrystalCraft.IsAether(Star(Fire, Earth, Order)));
		Check("T2-F 以太晶是精粹阶阵核：Satisfies(以太)，光晶不满足", aeth.Satisfies(AspectId("Aether")) && !light.Satisfies(AspectId("Aether")));
		Terraria.NPC.downedMoonlord = false;
		bool closed = ArcaneResonance.Common.Casting.BindingStage.NextOpen(7);
		Terraria.NPC.downedMoonlord = true;
		bool open = ArcaneResonance.Common.Casting.BindingStage.NextOpen(7);
		Terraria.NPC.downedMoonlord = false;
		Terraria.NPC.downedAncientCultist = true; Terraria.NPC.downedTowerSolar = false;
		bool goldNoPillar = ArcaneResonance.Common.Casting.BindingStage.NextOpen(6);
		Terraria.NPC.downedTowerSolar = true;
		bool gold = ArcaneResonance.Common.Casting.BindingStage.NextOpen(6);
		Terraria.NPC.downedAncientCultist = false; Terraria.NPC.downedTowerSolar = false;
		Check("T2-F 阶段门：精粹阶（7→8）读月亮领主；金阶（6→7）要教徒和日耀柱都倒", !closed && open && !goldNoPillar && gold);
	}
	catch (Exception e) {
		P($"| T2-F 以太晶与阶段门的运行检查 | 未跑：{e.GetType().Name}（读 Terraria.NPC 的静态字段要游戏外初始化过；这几项改到游戏里看） |");
	}
}
// M4 T4-b: the rules of the two arcana that need no world (CultistRules is the mod's own code; the signatures are the ones EmpressRite and TrueNameSongRite register)
{
	var empress = new Signature(new[] { Order, Fire, Air }, RiteForm.Domain, 0, 0, null);
	Check("T4-b 暮帘签名 律·火·风：光·风 晶对上 3；火·律 晶 2；水·风 晶 1；星核晶 律·火·风 3", Signatures.Match(empress, new SigilData(lightAir, RiteForm.Domain, false)) == 3 && Signatures.Match(empress, new SigilData(Core(Fire, Order, 3), RiteForm.Domain, false)) == 2
		&& Signatures.Match(empress, new SigilData(Core(Water, Air, 3), RiteForm.Domain, false)) == 1 && Signatures.Match(empress, new SigilData(Star(Fire, Air, Order), RiteForm.Domain, false)) == 3);
	Check("T4-b 暮帘的签名只认领域形：同一颗星核晶做成封锁形秘印对不上（0）", Signatures.Match(empress, new SigilData(Star(Fire, Air, Order), RiteForm.Seal, false)) == 0);
	Check("T4-b 暮帘的午夜窗口：夜的中间三分之一，含午夜 16200", EmpressRite.MidnightFrom == 10800.0 && EmpressRite.MidnightTo == 21600.0 && EmpressRite.MidnightFrom < 16200.0 && 16200.0 < EmpressRite.MidnightTo);
	Check("T4-b 暮帘克制：彩虹弹每刻走 80%（位置每刻拉回速度的 20%）", EmpressRite.RainbowKeep == 0.8f);
	var chant = new Signature(new[] { Void, Order }, RiteForm.Summon, 0, 0, null);
	Check("T4-b 真名点唱签名 虚·律：虚·律 双晶对上 2；虚晶 1；星核晶 虚·律·乱 2；封锁形的虚·律 0", Signatures.Match(chant, new SigilData(Core(Void, Order, 3), RiteForm.Summon, false)) == 2 && Signatures.Match(chant, new SigilData(Core(Void, -1, 3), RiteForm.Summon, false)) == 1
		&& Signatures.Match(chant, new SigilData(Star(Void, Order, Chaos), RiteForm.Summon, false)) == 2 && Signatures.Match(chant, new SigilData(Core(Void, Order, 3), RiteForm.Seal, false)) == 0);
	Check("T4-b 真名书开阵门槛：8 枚的一半 = 4（和 SetOnHalfLit 同一个阈值）；3 枚不够、4 枚够、8 枚够", CultistRules.Need == 4 && !CultistRules.Enough(0) && !CultistRules.Enough(3) && CultistRules.Enough(4) && CultistRules.Enough(8));
	Check("T4-b 开阵前能凑够：扫描信徒 2 + 弓箭手 1 + 学者 1 = 4 个不同的 move id，都在 10000 兜底段之上",
		new[] { TrueNameSongRite.MoveDevotee1, TrueNameSongRite.MoveDevotee2, TrueNameSongRite.MoveArcher, TrueNameSongRite.MoveScholar }.Distinct().Count() == CultistRules.Need
		&& TrueNameSongRite.MoveDevotee1 > 10000 + 32);
	Check("T4-b 克制 2 轮分身、最长 60 秒", CultistRules.Rounds == 2 && TrueNameSongRite.CounterTicks == 60 * 60);
}
// M4 T5-a: the signatures of the three event arcana (the aspects and forms WetWoodRite, FrostHearthRite and MagnetChaosRite register) and their numbers
{
	var wet = new Signature(new[] { Water, Life }, RiteForm.Burst, 0, 0, null);
	Check("T5-a 湿木咒签名 水·生（爆发形）：水·生 晶对上 2；生·火 晶 1；星核晶 水·生·虚 2；领域形的水·生 0", Signatures.Match(wet, new SigilData(Core(Water, Life, 3), RiteForm.Burst, false)) == 2 && Signatures.Match(wet, new SigilData(Core(Life, Fire, 3), RiteForm.Burst, false)) == 1
		&& Signatures.Match(wet, new SigilData(Star(Water, Life, Void), RiteForm.Burst, false)) == 2 && Signatures.Match(wet, new SigilData(Core(Water, Life, 3), RiteForm.Domain, false)) == 0);
	var hearth = new Signature(new[] { Fire, Earth }, RiteForm.Domain, 0, 0, null);
	Check("T5-a 炉心签名 火·土（领域形）：火·土 晶 2；熔晶（火＋土）2；火·生 晶 1；残印 0", Signatures.Match(hearth, new SigilData(Core(Fire, Earth, 3), RiteForm.Domain, false)) == 2 && Signatures.Match(hearth, new SigilData(Core(AspectId("Magma"), -1, 3), RiteForm.Domain, false)) == 2
		&& Signatures.Match(hearth, new SigilData(Core(Fire, Life, 3), RiteForm.Domain, false)) == 1 && Signatures.Match(hearth, new SigilData(Core(Fire, Earth, 3), RiteForm.Domain, true)) == 0);
	var magnet = new Signature(new[] { Chaos, Order }, RiteForm.Seal, 0, 0, null);
	Check("T5-a 磁乱结界签名 乱·律（封锁形）：乱·律 晶 2；星核晶 虚·律·乱 2；律·土 晶 1（古砖密令的阵核不过）；火·土·律 星核晶 1", Signatures.Match(magnet, new SigilData(Core(Chaos, Order, 3), RiteForm.Seal, false)) == 2 && Signatures.Match(magnet, new SigilData(Star(Void, Order, Chaos), RiteForm.Seal, false)) == 2
		&& Signatures.Match(magnet, new SigilData(Core(Order, Earth, 3), RiteForm.Seal, false)) == 1 && Signatures.Match(magnet, new SigilData(Star(Fire, Earth, Order), RiteForm.Seal, false)) == 1);
	Check("T5-a 三个 RiteKind 号是 109、110、111", (int)RiteKind.WetWoodCurse == 109 && (int)RiteKind.FrostHearth == 110 && (int)RiteKind.MagnetChaosWard == 111);
}
// M4 T5-b / T5-c: the numbers of the four generic arcana (m4-systems 10.2) and the shared core rule (GenericCore is the mod's own code), no world needed
{
	Check("T5 通用封锁：定身 1.5 秒（90 刻）、Boss 慢一成 8 秒；非 Boss 整步拉回，Boss 只拉回 10%", ArcaneResonance.Content.Ritual.Arcana.BasicBind.BindDebuff.EnemyTicks == 90 && ArcaneResonance.Content.Ritual.Arcana.BasicBind.BindDebuff.BossTicks == 480
		&& ArcaneResonance.Content.Ritual.Arcana.BasicBind.BindDebuff.PullEnemy == 1f && ArcaneResonance.Content.Ritual.Arcana.BasicBind.BindDebuff.PullBoss == 0.10f);
	Check("T5 通用镜像：镜幕 8 秒（镜光帷幕 12 秒，少 4 秒）", ArcaneResonance.Content.Ritual.Arcana.BasicMirror.MirrorCurtainProj.Duration == 8 * 60 && ArcaneResonance.Content.Ritual.MirrorVeilProj.Duration - ArcaneResonance.Content.Ritual.Arcana.BasicMirror.MirrorCurtainProj.Duration == 4 * 60);
	Check("T5 通用锚定：20 秒、半径 20 格、非 Boss 慢 20%", ArcaneResonance.Content.Ritual.Arcana.BasicAnchor.AnchorProj.Duration == 20 * 60 && ArcaneResonance.Content.Ritual.Arcana.BasicAnchor.AnchorProj.Radius == 20 * 16f && ArcaneResonance.Content.Ritual.Arcana.BasicAnchor.AnchorDebuff.Pull == 0.20f);
	Check("T5 通用唤引：2 秒拉、40 格内、收尾炸一次半径 8 格", ArcaneResonance.Content.Ritual.Arcana.BasicSummon.SummonProj.PullTicks == 2 * 60 && ArcaneResonance.Content.Ritual.Arcana.BasicSummon.SummonProj.PullRadius == 40 * 16f && ArcaneResonance.Content.Ritual.Arcana.BasicSummon.SummonProj.BurstRadius == 8 * 16f);
	Check("T5 四个通用秘仪的号是 116–119，且都是 Fallback 配方（这里的桩）", (int)RiteKind.BindBasic == 116 && (int)RiteKind.MirrorBasic == 117 && (int)RiteKind.AnchorBasic == 118 && (int)RiteKind.SummonBasic == 119
		&& new[] { RiteKind.BindBasic, RiteKind.MirrorBasic, RiteKind.AnchorBasic, RiteKind.SummonBasic }.All(k => new[] { domain, mirror, seal, burst, summon, anchor }.SelectMany(l => l).Any(r => r.Kind == k && r.Fallback)));
	try {
		new ArcaneResonance.Content.Ritual.Arcana.GenericArcana.BasicsNote().OnModLoad();
		ArcaneResonance.Content.Research.ResearchData.Validate(); // the note table's own load-time check: anchors on the board, reachable, known requirements
		Check("T5 笔记「五形之余」：登记成功，整张笔记表的加载检查（锚点、可达、前置）通过", ArcaneResonance.Content.Research.ResearchData.Notes.Any(n => n.Id == ArcaneResonance.Content.Ritual.Arcana.GenericArcana.BasicsNote.NoteId));
		ArcaneResonance.Content.Research.ResearchData.RegisterUnlock(ArcaneResonance.Content.Ritual.Arcana.GenericArcana.BasicsNote.NoteId, "C.M4r.BasicBind", "C.M4r.BasicMirror", "C.M4r.BasicAnchor", "C.M4r.BasicSummon");
		Check("T5 笔记「五形之余」一次解锁四个通用秘仪", ArcaneResonance.Content.Research.ResearchData.Notes.First(n => n.Id == ArcaneResonance.Content.Ritual.Arcana.GenericArcana.BasicsNote.NoteId).Unlocks.Length == 4);
	}
	catch (Exception e) {
		Check("T5 笔记「五形之余」的登记与加载检查", false, e.GetType().Name + ": " + e.Message);
	}
	CrystalData free = Core(Water, Fire, 2);
	Check("T5 GenericCoreOk：空晶、阶 1 不过；没有登记签名与配方时阶 2 过",
		!ArcaneResonance.Content.Ritual.Arcana.Shared.GenericCore.GenericCoreOk(default(CrystalData), RiteForm.Seal, RitePartKind.ChainStake)
		&& !ArcaneResonance.Content.Ritual.Arcana.Shared.GenericCore.GenericCoreOk(Core(Water, Fire, 1), RiteForm.Seal, RitePartKind.ChainStake)
		&& ArcaneResonance.Content.Ritual.Arcana.Shared.GenericCore.GenericCoreOk(free, RiteForm.Seal, RitePartKind.ChainStake));
	Check("T5 四柱的签名对子：日耀 火·律、星旋 风·律、星云 乱·虚、星尘 律·虚（行表与 m4-systems 10.1 一致）",
		ArcaneResonance.Content.Ritual.Arcana.PillarResonance.PillarResonanceRite.Rows.Select(r => (r.Kind, r.AspectA, r.AspectB)).SequenceEqual(new[] {
			(RiteKind.PillarSolar, Fire, Order), (RiteKind.PillarVortex, Air, Order), (RiteKind.PillarNebula, Chaos, Void), (RiteKind.PillarStardust, Order, Void) }));
}
// M5 S4: which ember a pillar cast earns (EmberGrant.RowFor, the mod's own code; the pillars' signatures are the ones PillarResonanceRite.OnModLoad registers, as stubs here)
{
	var rows = ArcaneResonance.Content.Ritual.Arcana.PillarResonance.PillarResonanceRite.Rows;
	int[] towers = rows.Select(r => r.Tower).ToArray();
	CrystalData[] own = rows.Select(r => Core(r.AspectA, r.AspectB, 3)).ToArray();
	var none = new int[0];
	// The test of PillarResonanceRite.CoreOk (2 aspects of the pillar's pair, summon form), with the pair taken from the row: Signatures.Get needs the server config of a running game.
	bool PairOk(ArcaneResonance.Content.Ritual.Arcana.PillarResonance.PillarRow row, CrystalData core) =>
		Signatures.Match(new Signature(new[] { row.AspectA, row.AspectB }, RiteForm.Summon, 0, 0, null), new SigilData(core, RiteForm.Summon, false)) >= 2;
	int RowFor(int aimed, int[] fallen, CrystalData core) => ArcaneResonance.Content.Ritual.Arcana.PillarResonance.EmberGrant.RowFor(aimed, fallen, core, PairOk);
	Check("S4 对准某根柱、阵核和它配对：给这一行（四行各一格）", Enumerable.Range(0, 4).All(i => RowFor(towers[i], none, own[i]) == i));
	Check("S4 阵核和对准的柱不配对（日耀的核对准星旋）：不给", RowFor(towers[1], none, own[0]) == -1);
	Check("S4 阵核和任何柱都不配对（火·水、水·土）：不给，也不会被死柱规则捡走", RowFor(towers[0], towers, Core(Fire, Water, 3)) == -1 && RowFor(-1, towers, Core(Water, Earth, 3)) == -1);
	Check("S4 朝空地放（没有对准的柱）、没有倒下的柱：不给", Enumerable.Range(0, 4).All(i => RowFor(-1, none, own[i]) == -1));
	Check("S4 放宽版：这一行的柱已倒，朝空地放也给一次；别的行倒了不算", RowFor(-1, new[] { towers[2] }, own[2]) == 2 && RowFor(-1, new[] { towers[2] }, own[1]) == -1);
	Check("S4 对准一根活着的柱且配对时，按对准的算（不被已倒的柱抢走）", RowFor(towers[0], new[] { towers[3] }, own[0]) == 0);
	Check("S4 四种双晶各只配一根柱（四个对子互不相同，行不会串）", Enumerable.Range(0, 4).All(i => Enumerable.Range(0, 4).Count(j => RowFor(towers[j], none, own[i]) == j) == (RowFor(towers[i], none, own[i]) == i ? 1 : 0)));
	Check("S7 天穹封印：冻结上限是常量 180 秒（不随难度缩），克制时长常量仍是 60 秒（专家 48、大师 39 由 SigilSystem 缩，不写回常量）",
		ArcaneResonance.Content.Ritual.Arcana.SkySeal.SkySealRite.HoldCapTicks == 180 * 60 && ArcaneResonance.Content.Ritual.Arcana.SkySeal.SkySealRite.CounterTicks == 60 * 60
		&& (int)(ArcaneResonance.Content.Ritual.Arcana.SkySeal.SkySealRite.CounterTicks * 0.8f) == 48 * 60 && (int)(ArcaneResonance.Content.Ritual.Arcana.SkySeal.SkySealRite.CounterTicks * 0.65f) == 39 * 60);
	bool holdZeroThrows = false;
	try { ArcaneResonance.Content.Ritual.Counters.CounterLinkSync.RegisterHold(900003, 0); } catch (ArgumentOutOfRangeException) { holdZeroThrows = true; }
	Check("S7 RegisterHold：上限 0 或负数抛错", holdZeroThrows);
	var ledger = new HashSet<(string, int)>();
	Check("S4 记账：同一人同一行第二次不给，另一行或另一个人照给；记账键是名字", ledger.Add(("甲", 0)) && !ledger.Add(("甲", 0)) && ledger.Add(("甲", 1)) && ledger.Add(("乙", 0)));
}
// signature stubs: a stub gives way to the real registration, whichever comes first
{
	var sig = new Signature(new[] { Fire, Order }, RiteForm.Summon, 0, 0, null);
	Signatures.RegisterStub(900001, sig);
	bool stubIn = Signatures.Has(900001);
	bool replaced = true;
	try { Signatures.Register(900001, sig); } catch { replaced = false; }
	bool twiceThrows = false;
	try { Signatures.Register(900001, sig); } catch (InvalidOperationException) { twiceThrows = true; }
	Signatures.Register(900002, sig);
	Signatures.RegisterStub(900002, sig); // a stub after the real one does nothing
	Check("登记：桩可被真签名替换；真签名重复仍抛错；真签名之后的桩被忽略", stubIn && replaced && twiceThrows);
}
// scholar rumors: the registry (the conditions of the M3 lines read Terraria world flags, which need a running world)
{
	new ScholarRumorSystem().OnModLoad();
	Check("0-9 M3 的学者传闻挪成登记后仍是 8 条（2 条常驻、5 条按进度互斥、1 条真名书）", ScholarRumors.Count == 8, $"（{ScholarRumors.Count} 条）");
	bool dupThrows = false;
	try { ScholarRumors.Register("Line.Any1", () => true); } catch (InvalidOperationException) { dupThrows = true; }
	Check("0-9 同一个 key 登记两次抛错", dupThrows);
}
P();
P("### M6-A 回归检查");
P("| 项 | 结果 |");
P("|---|---|");
Check("恰好一份供品的矩阵用例", exact >= 92, exact.ToString());
Terraria.Program.SavePath = AppContext.BaseDirectory;
M6Regression.Run((name, ok) => Check(name, ok));
P();
P("### 晶种试种与采收");
P("| 项 | 结果 |");
P("|---|---|");
CrystalRegression.Run((name, ok) => Check(name, ok));
P();
P("### 图录与字形拼装");
P("| 项 | 结果 |");
P("|---|---|");
UiRegression.Run((name, ok) => Check(name, ok));
GlyphFeedbackRegression.Run((name, ok) => Check(name, ok));
ResearchUiRegression.Run((name, ok) => Check(name, ok));
P();
P("### 开局与第一发");
P("| 项 | 结果 |");
P("|---|---|");
FirstStepsRegression.Run((name, ok) => Check(name, ok));
P();
P(failed == 0 ? "**游戏外检查：全部通过。**" : $"**游戏外检查：{failed} 项未通过。**");

File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "matrix.md"), sb.ToString(), new UTF8Encoding(false));
Environment.ExitCode = failed == 0 ? 0 : 1;
