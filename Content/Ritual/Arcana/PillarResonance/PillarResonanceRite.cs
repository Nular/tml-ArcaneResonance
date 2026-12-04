using System;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Npcs;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual.Arcana.Shared;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.PillarResonance
{
	/// <summary>Texts of this arcanum: Mods.ArcaneResonance.M4ArcanaPillarResonance.* from Localization/*_Mods.ArcaneResonance.M4ArcanaPillarResonance.hjson (F1Text style).</summary>
	public static class PillarText
	{
		public static LocalizedText Get(string key, string fallback) =>
			ModContent.GetInstance<ArcaneResonance>().GetLocalization("M4ArcanaPillarResonance." + key, () => fallback);
	}

	/// <summary>
	/// 四柱共振 counter on a celestial pillar: an indicator only (the counter itself is the shield count, <see cref="PillarShield"/>). One buff for all four pillars.
	/// Put on by the server (<see cref="SigilSystem.TryApplyPillar"/>); vanilla syncs NPC buffs.
	/// </summary>
	public sealed class PillarResonanceDebuff : ModBuff
	{
		public override string LocalizationCategory => "M4ArcanaPillarResonance.Buffs";

		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = true;
			Main.buffNoSave[Type] = true;
		}
	}

	/// <summary>
	/// The one thing this arcanum changes in the world (the 6th counter means of chosen-design 4.9, m4-systems 10.1, plan K5): the shield count of a celestial pillar.
	/// Vanilla keeps one number per pillar (NPC.ShieldStrengthTowerSolar / Vortex / Nebula / Stardust), set to <c>NPC.ShieldStrengthTowerMax</c> (100, after the Moon Lord 50) when
	/// the event starts, lowered by 1 each time a vortex-like hit kills one of the pillar's enemies (Projectile 629) and sent with message 101 (UpdateTowerShieldStrengths);
	/// a pillar takes damage once its count is 0 (NPC.cs 42017-42026). Server / single player only, once per pillar per event (the caller is <see cref="SigilSystem.TryApplyPillar"/>).
	/// </summary>
	public static class PillarShield
	{
		/// <summary>25% of the maximum, as the design says ("少 25% 击杀").</summary>
		public const float Fraction = 0.25f;

		public static int Get(int towerType) => towerType switch {
			NPCID.LunarTowerSolar => NPC.ShieldStrengthTowerSolar,
			NPCID.LunarTowerVortex => NPC.ShieldStrengthTowerVortex,
			NPCID.LunarTowerNebula => NPC.ShieldStrengthTowerNebula,
			NPCID.LunarTowerStardust => NPC.ShieldStrengthTowerStardust,
			_ => 0,
		};

		private static void Set(int towerType, int value)
		{
			switch (towerType) {
				case NPCID.LunarTowerSolar: NPC.ShieldStrengthTowerSolar = value; break;
				case NPCID.LunarTowerVortex: NPC.ShieldStrengthTowerVortex = value; break;
				case NPCID.LunarTowerNebula: NPC.ShieldStrengthTowerNebula = value; break;
				case NPCID.LunarTowerStardust: NPC.ShieldStrengthTowerStardust = value; break;
			}
		}

		/// <summary>
		/// Lowers the count by <paramref name="fraction"/> of the maximum, rounded down, never below 1 (the shield itself is not broken: the pillar still has to be
		/// fought for), then sends message 101. A count already at 0 or 1 is left alone. Returns the count after. Clients do nothing.
		/// </summary>
		public static int Reduce(int towerType, float fraction = Fraction)
		{
			int now = Get(towerType);
			if (Main.netMode == NetmodeID.MultiplayerClient || now <= 1)
				return now;
			int next = Math.Max(1, now - (int)(NPC.ShieldStrengthTowerMax * fraction));
			if (next == now)
				return now;
			Set(towerType, next);
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.UpdateTowerShieldStrengths);
			return next;
		}
	}

	/// <summary>One pillar of the family: which tower, which two aspects counter it, which fragment is the offering, which items belong to it.</summary>
	public sealed record PillarRow(RiteKind Kind, string Key, int Tower, int AspectA, int AspectB, int Fragment, Func<int> Sigil, Func<int> Ember);

	/// <summary>
	/// 四柱共振 (chosen-design 5.1, m4-systems 10.1; M4 T1 step 4, T5-b): one recipe family, one row per pillar (T1 wrote the stardust row, T5-b the other three). Registers here (plan 2.1):
	///   diagram part  唤引铃座 (<see cref="SummonBellTile"/>, the summon form's pedestal) as <see cref="RitePartKind.SummonBell"/>, at least 2 per side, 6 chalk marks;
	///   core          <see cref="CoreOk"/>: matches the pillar's signature in 2 aspects (日耀 火·律, 星旋 风·律, 星云 乱·虚, 星尘 律·虚);
	///   offerings     10 fragments of the pillar, one soul each of fright, might and sight; any time, any place; 30 s; a wrong core makes a 残印;
	///   output        the pillar's sigil (<see cref="PillarSigilBase"/>); a 共振余烬 comes from aiming it at a pillar its core matches (M5 S4, <see cref="EmberGrant"/>);
	///   signature     the pillar's tower NPC, summon form, fixed pair;
	///   counter       not a debuff effect: the shield count of that pillar goes down by 25% of the maximum (<see cref="PillarShield"/>), once per pillar per event, through
	///                 <see cref="SigilSystem.TryApplyPillar"/>, which does not touch the team counter cap (plan-review M1). The shield is cut by the
	///                 <see cref="SigilSystem.PillarCounterApplied"/> event, so every path that counters a pillar (this handler, the debugger's stub) ends in the same place.
	/// Basis (decompiled tML 1.4.4.9, docs/dev/m4/t1-slice.md section 1): the shield counts, their maximum, the lowering by projectile 629, message 101 and the
	/// 60 seconds between the last pillar and the Moon Lord. BossFight.Counts is true for the four towers (NPCID.Sets.ShouldBeCountedAsBoss: 517, 422, 507, 493), so
	/// a sigil cast in the moon event would also try the ordinary boss path, which is why this handler takes every cast that matches a pillar, countered or not.
	/// </summary>
	public sealed class PillarResonanceRite : ModSystem
	{
		public const string ArcanumId = "C.M4r.Pillar";
		public const int BuildTicks = 30 * 60;
		/// <summary>How long the indicator buff stays on the tower (the effect is the shield count, which does not depend on it).</summary>
		public const int CounterTicks = 15 * 60;

		/// <summary>The four rows, in the order of <see cref="SigilSystem.PillarTypes"/> (solar, vortex, nebula, stardust). Index = the row number the sigil and the ember carry.</summary>
		public static readonly PillarRow[] Rows = {
			new(RiteKind.PillarSolar, "PillarSolar", NPCID.LunarTowerSolar, AspectRegistry.Fire, AspectRegistry.Order, ItemID.FragmentSolar,
				ModContent.ItemType<PillarSolarSigil>, ModContent.ItemType<EmberSolar>),
			new(RiteKind.PillarVortex, "PillarVortex", NPCID.LunarTowerVortex, AspectRegistry.Air, AspectRegistry.Order, ItemID.FragmentVortex,
				ModContent.ItemType<PillarVortexSigil>, ModContent.ItemType<EmberVortex>),
			new(RiteKind.PillarNebula, "PillarNebula", NPCID.LunarTowerNebula, AspectRegistry.Chaos, AspectRegistry.Void, ItemID.FragmentNebula,
				ModContent.ItemType<PillarNebulaSigil>, ModContent.ItemType<EmberNebula>),
			new(RiteKind.PillarStardust, "PillarStardust", NPCID.LunarTowerStardust, AspectRegistry.Order, AspectRegistry.Void, ItemID.FragmentStardust,
				ModContent.ItemType<PillarStardustSigil>, ModContent.ItemType<EmberStardust>),
		};

		public override void OnModLoad()
		{
			ResearchIds.RegisterM2(ArcanumId);
			int buff = ModContent.BuffType<PillarResonanceDebuff>();
			foreach (PillarRow row in Rows) {
				Signatures.Register(row.Tower, new Signature(new[] { row.AspectA, row.AspectB }, RiteForm.Summon, buff, CounterTicks,
					PillarText.Get("Ritual.CounterLine", "One shield thinner - the pillar answers.")));
				PillarRow r = row;
				RiteRecipes.Register(new RiteRecipe {
					Kind = row.Kind,
					Key = row.Key,
					Research = new[] { SummonBellResearch.DiagramSummon, ArcanumId },
					Form = RiteForm.Summon,
					PedestalTile = ModContent.TileType<SummonBellTile>,
					Part = RitePartKind.SummonBell,
					PedestalItem = ModContent.ItemType<SummonBellItem>,
					MinPerSide = 2,
					MinChalk = 6,
					NeedsCore = true,
					CoreOk = core => CoreOk(r, core),
					ResidualAllowed = true,
					Output = RiteOutput.Sigil,
					Offerings = () => new (int, int)[] { (r.Fragment, 10), (ItemID.SoulofFright, 1), (ItemID.SoulofMight, 1), (ItemID.SoulofSight, 1) },
					Time = () => true,
					Site = _ => true,
					DurationTicks = BuildTicks,
					Aspect = row.AspectA,
					Complete = (te, p, residual) => Complete(r, te, p, residual),
				});
			}

			// The one handler for the moon event (runs before the team cap is read), and the one place the shield is cut.
			SigilSystem.RegisterPillarCast(Cast);
			SigilSystem.PillarCounterApplied += tower => PillarShield.Reduce(tower.type);

			// Scholar: two lines of the pillars' news (the registry is M4 T0's, plan 2.2 0-9).
			ScholarRumors.Register("Mods.ArcaneResonance.M4ArcanaPillarResonance.Rumor.FirstPillar", () => AnyPillarDown && !AllPillarsDown);
			ScholarRumors.Register("Mods.ArcaneResonance.M4ArcanaPillarResonance.Rumor.AllPillars", () => AllPillarsDown);

			foreach (PillarRow row in Rows) {
				string pillar = row.Key.Substring("Pillar".Length); // Solar, Vortex, Nebula, Stardust
				Mod.GetLocalization($"Ritual.Recipes.{row.Key}.Name", () => "Pillar Resonance: " + pillar);
				Mod.GetLocalization($"Ritual.Recipes.{row.Key}.Success", () => $"The bells ring once together. A resonance sigil of the {pillar.ToLowerInvariant()} pillar drops into your hands.");

				// Scanning a pillar reads its first aspect (the clue is the signature's fixed aspect, -1) and gives scan points in its two aspects (T5-b; T1 left the stardust pillar without).
				if (!ResearchData.BossClues.ContainsKey(row.Tower))
					ResearchData.AddBossClue(row.Tower, -1);
				if (!ResearchData.Npcs.ContainsKey(row.Tower))
					ResearchData.AddNpcPoints(row.Tower, (row.AspectA, 3), (row.AspectB, 2));
			}
			Mod.GetLocalization("Research.Names." + ArcanumId.Replace('.', '_'), () => "Arcanum: Pillar Resonance");
		}

		public override void SetStaticDefaults()
		{
			PillarText.Get("Rumor.FirstPillar", "One pillar has gone dark and its light went somewhere. The others burn brighter for the loss.");
			PillarText.Get("Rumor.AllPillars", "All four pillars are down. Sixty heartbeats of quiet, then something comes down from the moon.");
			PillarText.Get("Ember.None", "The pillars are not standing. The sigil burns out and leaves no ember.");
			PillarText.Get("Ember.NotAimed", "That cast was not aimed at a matching pillar. No ember.");
			PillarText.Get("Ember.Already", "This pillar's ember is already in your hands.");
		}

		public static bool AnyPillarDown => NPC.downedTowerSolar || NPC.downedTowerVortex || NPC.downedTowerNebula || NPC.downedTowerStardust;

		public static bool AllPillarsDown => NPC.downedTowerSolar && NPC.downedTowerVortex && NPC.downedTowerNebula && NPC.downedTowerStardust;

		public static PillarRow RowOfTower(int towerType)
		{
			foreach (PillarRow r in Rows)
				if (r.Tower == towerType)
					return r;
			return null;
		}

		/// <summary>The core matches the pillar's signature in 2 aspects or more (the same test the counter makes).</summary>
		public static bool CoreOk(PillarRow row, CrystalData core) =>
			Signatures.Get(row.Tower) is Signature sig && Signatures.Match(sig, new SigilData(core, RiteForm.Summon, false)) >= 2;

		private static void Complete(PillarRow row, RiteCoreTE te, Player starter, bool residual)
		{
			if (starter != null && starter.active) {
				var item = new Item(row.Sigil());
				((SigilItemBase)item.ModItem).SetData(new SigilData(te.Core, RiteForm.Summon, residual));
				starter.QuickSpawnItem(starter.GetSource_Misc("ArcaneRite"), item);
				te.Core = default; // the core crystal goes into the sigil
			}
		}

		/// <summary>
		/// Server / single player, in the moon event, before the team cap (<see cref="SigilSystem.RegisterPillarCast"/>). The pillar nearest to the cursor takes the counter when
		/// the sigil matches it in 2 aspects and is not residual. A matching sigil is always taken (true), even when that pillar already had its counter this event, so the
		/// cast does not fall through to the boss path (the towers count as bosses) and spend a team slot on a pillar.
		/// </summary>
		private static bool Cast(Player caster, SigilData sigil)
		{
			if (sigil.Form != RiteForm.Summon || sigil.Residual)
				return false;
			NPC tower = SigilSystem.NearestPillar(caster, SigilSystem.CastAim);
			if (tower == null || Signatures.Get(tower.type) is not Signature sig || Signatures.Match(sig, sigil) < 2)
				return false;
			SigilSystem.TryApplyPillar(tower, sigil, caster.whoAmI);
			return true;
		}
	}
}
