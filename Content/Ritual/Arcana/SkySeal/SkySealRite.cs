using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Potions2;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual.Arcana.PillarResonance;
using ArcaneResonance.Content.Ritual.Arcana.VeinChain;
using ArcaneResonance.Content.Ritual.Counters;
using ArcaneResonance.Content.Ritual.Craft.StarCore;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.SkySeal
{
	/// <summary>Texts of this arcanum: Mods.ArcaneResonance.M4ArcanaSkySeal.* from Localization/*_Mods.ArcaneResonance.M4ArcanaSkySeal.hjson (F1Text style).</summary>
	public static class SkyText
	{
		public static LocalizedText Get(string key, string fallback) =>
			ModContent.GetInstance<ArcaneResonance>().GetLocalization("M4ArcanaSkySeal." + key, () => fallback);
	}

	/// <summary>天穹封印 counter on the Moon Lord: an indicator on the core and its parts until the one ray it is meant for has left, then it is taken off again.</summary>
	public sealed class SkySealDebuff : ModBuff
	{
		public override string LocalizationCategory => "M4ArcanaSkySeal.Buffs";

		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = true;
			Main.buffNoSave[Type] = true;
		}
	}

	/// <summary>
	/// 天穹封印 (chosen-design 5.3 / 11.1, m4-systems 10.3; M4 T1 step 5), the Moon Lord's arcanum and the gate of M4. Everything registers here:
	///   diagram part  锁链桩 (the seal form's pedestal, read only), 2 per side, 8 chalk marks (double ring), left and right mirrored;
	///   core          <see cref="CoreOk"/>: a star core whose three aspects are all the signature's (虚·律·乱, <see cref="Signatures.Match"/> = 3). Anything else is refused
	///                 with a reason (<see cref="RiteRecipe.Refusal"/>): this rite does not make a lesser sigil for a wrong core;
	///   offerings     the four resonance embers (one each) and one celestial draught;
	///   time / site   any time in space, once the Lunatic Cultist is down;
	///                 a wrong site makes a 残印 (no counter);
	///   output        <see cref="SkySealSigil"/>;
	///   signature     Moon Lord core (398): 虚·律·乱 fixed, seal form, <see cref="CounterTicks"/> ticks;
	///   counter       the next ray from the head or a free eye shatters on a matching star core. Other matching seal sigils
	///                 multiply the turn per tick by <see cref="RaySlow"/>. Either consumes the counter for the whole group.
	///
	/// Basis (decompiled tML 1.4.4.9 Terraria.NPC and Terraria.Projectile, docs/dev/m4/t1-slice.md section 1):
	///   Moon Lord core 398 (aiStyle 77) spawns the head 396 (aiStyle 79) and the two hands 397 (aiStyle 78) with NewNPC(GetSpawnSourceForNPCFromNPCAI(), ..., whoAmI),
	///   then writes the core's index into each part's ai[3]. When a head or a hand dies its HitEffect spawns a free eye 400 (aiStyle 81) and copies ai[3] into it.
	///   The death ray 455 is spawned in exactly two places: the head (NPC.cs 38662, damage 75) and the free eye (NPC.cs 39412, damage 50), both once, at the
	///   attack timer 180, with ai[0] = (+-)2*pi/540 (turn per tick) and ai[1] = the shooter's NPC index. The hands never fire it; NPC.cs 38833 is dead code
	///   (a local that is always 0). The projectile adds ai[0] to its own angle every tick (Projectile.cs 36116-36121) and ends after localAI[0] reaches 180.
	/// </summary>
	public sealed class SkySealRite : ModSystem
	{
		public const string ArcanumId = "C.M4r.SkySeal";
		/// <summary>
		/// How long the counter waits for a ray [estimate: one head ray in about 10 s of an attack cycle, MoonLordAttacksArray; a free eye fires on its own cycle].
		/// M4 review S7: 40 s -> 60 s, because the head may be in another attack and both free eyes may not be out yet when the counter lands.
		/// M5 S7: the clock does not run until the first ray (see <see cref="HoldCapTicks"/>), then this much is left (x0.8 expert, x0.65 master, as the sigil system sets it).
		/// </summary>
		public const int CounterTicks = 60 * 60;
		/// <summary>
		/// M5 S7 (plan 3.2): the counter's clock stands still until a ray is fired, for at most this long (a constant, not scaled by difficulty); after that the rest of the counter
		/// time runs out. Done in <see cref="CounterLinkSync"/> (one tick added per tick), never written back to <see cref="CounterTicks"/>.
		/// shortcut: the 3 minutes are a round number, not measured; upgrade when a hand test shows the head or the free eyes take longer than that to fire the first ray.
		/// </summary>
		public const int HoldCapTicks = 180 * 60;
		public const int BuildTicks = 30 * 60;
		/// <summary>Factor on the ray's turn per tick: 70% (m4-systems 10.3 path A).</summary>
		public const float RaySlow = 0.7f;
		public const int DeathRay = ProjectileID.PhantasmalDeathray;
		public const int PotionCount = 1;

		/// <summary>Parts the counter reaches (K1). The core is the mother.</summary>
		public static readonly int[] Parts = { NPCID.MoonLordHead, NPCID.MoonLordHand, NPCID.MoonLordFreeEye };

		/// <summary>The signature's aspects, in the order the sigil is made for (虚·律·乱).</summary>
		public static readonly int[] SignatureAspects = { AspectRegistry.Void, AspectRegistry.Order, AspectRegistry.Chaos };

		public override void OnModLoad()
		{
			ResearchIds.RegisterM2(ArcanumId);
			RiteRecipes.Register(new RiteRecipe {
				Kind = RiteKind.SkySeal,
				Key = "SkySeal",
				Research = new[] { R4aResearchIds.DiagramSeal, ArcanumId },
				Form = RiteForm.Seal,
				PedestalTile = ModContent.TileType<ChainStakeTile>,
				Part = RitePartKind.ChainStake,
				PedestalItem = ModContent.ItemType<ChainStakeItem>,
				MinPerSide = 2,
				MinChalk = 8,
				NeedsCore = true,
				CoreOk = CoreOk,
				ResidualAllowed = true,
				Output = RiteOutput.Sigil,
				Offerings = Offerings,
				Time = () => true,
				Site = te => StarCoreRite.InSpace(te.Position.Y),
				DurationTicks = BuildTicks,
				Aspect = AspectRegistry.Void,
				ExtraBlock = starter => NPC.downedAncientCultist ? RiteBlock.None : RiteBlock.StageLocked,
				Refusal = te => CoreOk(te.Core) ? null : SkyText.Get("Refusal.Core",
					"The sky seal takes a star core with all three of Void, Order and Chaos. What lies in the core now: {0}.").Format(te.Core.AspectText),
				Complete = Complete,
			});

			int buff = ModContent.BuffType<SkySealDebuff>();
			Signatures.Register(NPCID.MoonLordCore, new Signature(
				SignatureAspects, RiteForm.Seal, buff, CounterTicks,
				SkyText.Get("Ritual.CounterLine", "The seal is ready for the next deathray!")));

			// K1: the parts belong to the core by ai[3] (a free eye is spawned by the dying head or hand, so the spawn source alone would not say whose it is).
			CounterLinks.Register(NPCID.MoonLordCore, Parts, OwnedByCore);
			// The clock stands still until the first ray consumes the counter, at most HoldCapTicks.
			CounterLinkSync.RegisterHold(NPCID.MoonLordCore, HoldCapTicks);

			// Discovery: scanning the Moon Lord reads its fixed aspect (虚), the celestial sigil too.
			if (!ResearchData.BossClues.ContainsKey(NPCID.MoonLordCore))
				ResearchData.AddBossClue(NPCID.MoonLordCore, AspectRegistry.Void);
			if (!ResearchData.ItemClues.ContainsKey(ItemID.CelestialSigil))
				ResearchData.AddItemClue(ItemID.CelestialSigil, NPCID.MoonLordCore, -1);

			Mod.GetLocalization("Ritual.Recipes.SkySeal.Name", () => "Sky Seal");
			Mod.GetLocalization("Ritual.Recipes.SkySeal.Success", () => "The seal closes over the stars. A sky seal sigil drops into your hands.");
			Mod.GetLocalization("Research.Names." + ArcanumId.Replace('.', '_'), () => "Arcanum: Sky Seal");
		}

		/// <summary>Each pillar has already been visited. No pillar has to die for the seal.</summary>
		public static (int type, int stack)[] Offerings() => new (int, int)[] {
			(ModContent.ItemType<EmberSolar>(), 1), (ModContent.ItemType<EmberVortex>(), 1), (ModContent.ItemType<EmberNebula>(), 1), (ModContent.ItemType<EmberStardust>(), 1),
			(ModContent.ItemType<CelestialDraught>(), PotionCount),
		};

		/// <summary>A star core that matches all three aspects of the Moon Lord's signature (m4-systems 10.3: "only 2 does not count").</summary>
		public static bool CoreOk(CrystalData core) =>
			core.IsStarCore && Signatures.Get(NPCID.MoonLordCore) is Signature sig && Signatures.Match(sig, new SigilData(core, RiteForm.Seal, false)) == sig.Aspects.Length;

		/// <summary>Part test of the K1 link: the part's ai[3] is the core's NPC index (vanilla writes it for the head, the hands and, by copying, the free eyes).</summary>
		internal static bool OwnedByCore(NPC core, NPC part) => core.type == NPCID.MoonLordCore && part.ai[3] == core.whoAmI;

		/// <summary>
		/// The core owns the counter. A newly released eye can fire before the next 10-tick transfer to parts.
		/// Consume the entire group at spawn, even if a second eye is about to fire in this very tick.
		/// </summary>
		internal static bool TrySpend(NPC shooter, out int shatterOwner)
		{
			shatterOwner = -1;
			if (shooter.type is not (NPCID.MoonLordHead or NPCID.MoonLordFreeEye)
				|| !CounterLinks.TryGetParent(shooter, out NPC core, out _))
				return false;
			int buff = ModContent.BuffType<SkySealDebuff>();
			int i = core.FindBuffIndex(buff);
			if (i < 0)
				return false;
			shatterOwner = core.GetGlobalNPC<SkySealCharge>().ShatterOwner;
			// The first ray can arrive before PostAI has seen the buff even once.
			core.GetGlobalNPC<CounterGlobalNPC>().Adapted.Add(buff);
			core.DelBuff(i);
			foreach (NPC n in Main.ActiveNPCs) {
				if (!CounterLinks.IsPartType(n.type) || !CounterLinks.IsPartOf(core, n))
					continue;
				i = n.FindBuffIndex(buff);
				if (i >= 0)
					n.DelBuff(i);
			}
			return true;
		}

		private static void Complete(RiteCoreTE te, Player starter, bool residual)
		{
			if (starter != null && starter.active) {
				var item = new Item(ModContent.ItemType<SkySealSigil>());
				((SkySealSigil)item.ModItem).SetData(new SigilData(te.Core, RiteForm.Seal, residual));
				starter.QuickSpawnItem(starter.GetSource_Misc("ArcaneRite"), item);
				te.Core = default; // the star core goes into the sigil
			}
		}
	}
}
