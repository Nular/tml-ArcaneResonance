using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Npcs;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual.Arcana.Burst;
using ArcaneResonance.Content.Ritual.Arcana.VeinChain;
using ArcaneResonance.Content.Ritual.Counters;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.Pumpkin
{
	/// <summary>Texts of this arcanum: Mods.ArcaneResonance.M4ArcanaPumpkin.* from Localization/*_Mods.ArcaneResonance.M4ArcanaPumpkin.hjson (F1Text style).</summary>
	public static class PumpkinText
	{
		public static LocalizedText Get(string key, string fallback) =>
			ModContent.GetInstance<ArcaneResonance>().GetLocalization("M4ArcanaPumpkin." + key, () => fallback);
	}

	/// <summary>湿木咒 counter on the Mourning Wood(s) the rain falls on. Put on by the server (<see cref="SigilSystem.TryApplyArea"/>, K4); vanilla syncs NPC buffs.</summary>
	public sealed class WetWoodDebuff : ModBuff
	{
		public override string LocalizationCategory => "M4ArcanaPumpkin.Buffs";

		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = true;
			Main.buffNoSave[Type] = true;
		}
	}

	/// <summary>
	/// 湿木咒 (chosen-design 5.2 / 5.4, Pumpkin Moon; M4 plan 3.2, T5-a). Everything registers here:
	///   diagram part  三角基座 (<see cref="BurstPedestalTile"/>, the burst form's pedestal, read only), 1 per side, 3 chalk marks (triangle);
	///   core          <see cref="CoreOk"/>: matches the Mourning Wood's signature (水·生, fixed) in 2 aspects; any other core makes a 残印;
	///   offerings     30 pumpkins, 20 ebonwood (shadewood in a crimson world), 5 bottled water (the plan's "水药剂": a water potion that is only bottled water + a herb has no
	///                 item of its own, so the plain bottle stands in);
	///   time / site   rain at night / the surface; 45 s build; a wrong time or site makes a 残印;
	///   output        <see cref="WetWoodSigil"/>;
	///   signature     Mourning Wood 325 (the Pumpkin Moon's flame thrower): 水·生 fixed, burst form, 20 s;
	///   counter       K4 <see cref="SigilSystem.TryApplyArea"/>: the sigil was cast while the Pumpkin Moon runs, so every Mourning Wood within <see cref="AreaTiles"/>
	///                 of the rain gets the debuff (and the ones that arrive in the 20 s, a rescan every 10 ticks); K3 <see cref="CounterKit.ProjectileTweak"/>: of the
	///                 Flaming Woods (`ProjectileID.FlamingWood`) a marked Mourning Wood throws, <see cref="DropChance"/> never leave it and the rest hit for <see cref="DamageKeep"/> of their damage.
	///   research      the arcanum opens when the player has scanned a Mourning Wood (<see cref="EventScanGate"/>); the burst diagram is needed too.
	///
	/// Basis (decompiled tML 1.4.4.9 Terraria.NPC, docs/dev/m4/t5-a.md section 1): the Mourning Wood (325, aiStyle 57, shared with the Everscream 344) throws projectile
	/// `ProjectileID.FlamingWood` (damage 50, 75 in its second state) with Projectile.NewProjectile(GetSpawnSource_ForProjectile() = EntitySource_Parent(the tree), ...). The Pumpkin Moon is
	/// Main.pumpkinMoon; the sigil system already counts it as an event (EventMask bit 8).
	/// </summary>
	public sealed class WetWoodRite : ModSystem
	{
		public const string ArcanumId = "C.M4r.WetWood";
		public const int CounterTicks = 20 * 60;
		public const int BuildTicks = 45 * 60;
		/// <summary>The plan's "发射间隔 +40%": 1 - 1/1.4 of the flames never leave the tree.</summary>
		public const float DropChance = 0.29f;
		/// <summary>The plan's "伤害 -30%" on the flames that do leave.</summary>
		public const float DamageKeep = 0.7f;
		/// <summary>How far from the rain the counter reaches Mourning Woods (tiles).</summary>
		public const int AreaTiles = 60;
		public const int PumpkinCount = 30, WoodCount = 20, BottleCount = 5;
		/// <summary>A cast sigil finds the rain it just made: the rain is at most this many ticks old when the server looks (a message takes a few).</summary>
		public const int FreshTicks = 180;

		/// <summary>The wood of this world's evil (ebonwood or shadewood).</summary>
		public static int Wood => WorldGen.crimson ? ItemID.Shadewood : ItemID.Ebonwood;

		public override void OnModLoad()
		{
			ResearchIds.RegisterM2(ArcanumId);
			RiteRecipes.Register(new RiteRecipe {
				Kind = RiteKind.WetWoodCurse,
				Key = "WetWood",
				Research = new[] { BurstResearchIds.DiagramBurst, ArcanumId },
				Form = RiteForm.Burst,
				PedestalTile = ModContent.TileType<BurstPedestalTile>,
				Part = RitePartKind.BurstPedestal,
				PedestalItem = ModContent.ItemType<BurstPedestalItem>,
				MinPerSide = 1,
				MinChalk = 3,
				NeedsCore = true,
				CoreOk = CoreOk,
				ResidualAllowed = true,
				Output = RiteOutput.Sigil,
				Offerings = Offerings,
				Time = () => Main.raining && !Main.dayTime,
				Site = te => te.Position.Y < Main.worldSurface,
				DurationTicks = BuildTicks,
				Aspect = AspectRegistry.Water,
				Complete = Complete,
			});

			int buff = ModContent.BuffType<WetWoodDebuff>();
			Signatures.Register(NPCID.MourningWood, new Signature(
				new[] { AspectRegistry.Water, AspectRegistry.Life }, RiteForm.Burst, buff, CounterTicks,
				PumpkinText.Get("Ritual.CounterLine", "Wet wood will not catch - the tree sputters.")));
			// K3: of the flames a marked Mourning Wood throws, some never leave it and the rest are weaker. Server / single player (CounterKitProjectiles).
			CounterKit.ProjectileTweak(NPCID.MourningWood, buff, ProjectileID.FlamingWood, DropChance, Weaken);
			// K4: the Pumpkin Moon has no boss, so the sigil is answered through the event cast.
			SigilSystem.RegisterEventCast(CastInEvent);

			// Discovery (chosen-design 5.2): scanning a Mourning Wood, or the Pumpkin Moon Medallion, reads the fixed aspect (生).
			if (!ResearchData.BossClues.ContainsKey(NPCID.MourningWood))
				ResearchData.AddBossClue(NPCID.MourningWood, AspectRegistry.Life);
			if (!ResearchData.ItemClues.ContainsKey(ItemID.PumpkinMoonMedallion))
				ResearchData.AddItemClue(ItemID.PumpkinMoonMedallion, NPCID.MourningWood, -1);
			if (!ResearchData.Npcs.ContainsKey(NPCID.MourningWood))
				ResearchData.AddNpcPoints(NPCID.MourningWood, (AspectRegistry.Life, 3), (AspectRegistry.Fire, 1));
			EventScanGate.Register(ArcanumId, NPCID.MourningWood, PumpkinText.Get("Ritual.Unlocked", "You have read the burning tree: the arcanum \"Wet Wood Curse\" is noted down."),
				new Color(120, 190, 150));

			Mod.GetLocalization("Ritual.Recipes.WetWood.Name", () => "Wet Wood Curse");
			Mod.GetLocalization("Ritual.Recipes.WetWood.Success", () => "The rain beads on the pumpkins. A wet wood curse sigil settles in your hands.");
			Mod.GetLocalization("Research.Names." + ArcanumId.Replace('.', '_'), () => "Arcanum: Wet Wood Curse");
			PumpkinText.Get("Items.CoreLine", "Core: {0}");
			PumpkinText.Get("Items.ResidualLine", "Residual sigil: no counter effect");

			// The Scholar: one line while the Pumpkin Moon has not been won, and the hint at the fixed aspect once a Mourning Wood has fallen (RegisterBoss).
			ScholarRumors.Register("Mods.ArcaneResonance.M4ArcanaPumpkin.Rumor.Rain", () => NPC.downedPlantBoss && !NPC.downedHalloweenTree);
			ScholarRumors.RegisterBoss(() => NPCID.MourningWood, () => NPC.downedHalloweenTree);
		}

		/// <summary>The offerings: pumpkins, the evil wood, bottled water. Called again by the debugger.</summary>
		public static (int type, int stack)[] Offerings() => new (int, int)[] { (ItemID.Pumpkin, PumpkinCount), (Wood, WoodCount), (ItemID.BottledWater, BottleCount) };

		public static bool CoreOk(CrystalData core) =>
			!core.IsEmpty && Signatures.Get(NPCID.MourningWood) is Signature sig && Signatures.Match(sig, new SigilData(core, RiteForm.Burst, false)) >= 2;

		/// <summary>K3 tweak: the flames that do leave a marked tree hit for <see cref="DamageKeep"/> of their damage.</summary>
		private static void Weaken(Projectile p) => p.damage = Math.Max(1, (int)(p.damage * DamageKeep));

		/// <summary>
		/// Server / single player, a sigil cast while an event runs and no boss counter landed (SigilSystem.ServerCast). The rain this caster just made is the centre of
		/// the counter; no rain of theirs that is still fresh, or no Pumpkin Moon, means this cast is not ours.
		/// </summary>
		private static bool CastInEvent(Player caster, SigilData sigil)
		{
			if (!Main.pumpkinMoon)
				return false;
			int type = ModContent.ProjectileType<WetRainProj>();
			Projectile rain = null;
			foreach (Projectile p in Main.ActiveProjectiles) {
				if (p.type != type || p.owner != caster.whoAmI || WetRainProj.Duration - p.timeLeft > FreshTicks)
					continue;
				if (rain == null || p.timeLeft > rain.timeLeft)
					rain = p;
			}
			return rain != null && SigilSystem.TryApplyArea(NPCID.MourningWood, rain.Center, AreaTiles * 16f, new int[] { NPCID.MourningWood }, sigil, caster.whoAmI, CounterSource.Sigil);
		}

		private static void Complete(RiteCoreTE te, Player starter, bool residual)
		{
			if (starter != null && starter.active) {
				var item = new Item(ModContent.ItemType<WetWoodSigil>());
				((WetWoodSigil)item.ModItem).SetData(new SigilData(te.Core, RiteForm.Burst, residual));
				starter.QuickSpawnItem(starter.GetSource_Misc("ArcaneRite"), item);
				te.Core = default; // the core crystal goes into the sigil
			}
		}
	}

	/// <summary>
	/// 湿木咒 sigil. Base effect = a rain falls where the cursor points (at most 28 tiles from the caster) for 4 s and wets what stands in it (<see cref="WetRainProj"/>).
	/// Use rules, codex record and save live in <see cref="SigilItemBase"/>.
	/// </summary>
	public sealed class WetWoodSigil : SigilItemBase
	{
		/// <summary>How far from the caster the rain may be put (pixels).</summary>
		public const float MaxAim = 28 * 16f;

		/// <summary>What the debugger hands out and a perfect rite makes in this world: a core matching the Mourning Wood's signature, burst form.</summary>
		public static SigilData Perfect =>
			new(ArcanaAspects.PerfectCore(NPCID.MourningWood, AspectRegistry.Water, AspectRegistry.Life), RiteForm.Burst, false);

		public override string LocalizationCategory => "M4ArcanaPumpkin.Items";

		protected override string ArcanumId => WetWoodRite.ArcanumId;

		public override void SetDefaults()
		{
			base.SetDefaults();
			Item.damage = WetRainProj.PulseDamage;
			Item.knockBack = 0f;
			Item.shoot = ModContent.ProjectileType<WetRainProj>();
			Item.UseSound = SoundID.Item21 with { Pitch = -0.3f };
			Item.rare = ItemRarityID.Lime;
		}

		protected override void SpawnBase(Player player, EntitySource_ItemUse_WithAmmo source, int type, int damage, float knockback)
		{
			Vector2 aim = Main.MouseWorld - player.Center;
			if (aim.Length() > MaxAim)
				aim = aim.SafeNormalize(Vector2.UnitY * -1f) * MaxAim;
			Vector2 at = player.Center + aim;
			at.X = MathHelper.Clamp(at.X, 80f, Main.maxTilesX * 16f - 80f);
			at.Y = MathHelper.Clamp(at.Y, 80f, Main.maxTilesY * 16f - 80f);
			Projectile.NewProjectile(source, at, Vector2.Zero, type, damage, knockback, player.whoAmI);
		}

		public override void ModifyTooltips(List<TooltipLine> tooltips)
		{
			if (Data.Core.IsEmpty)
				return;
			tooltips.Add(new TooltipLine(Mod, "SigilCore", PumpkinText.Get("Items.CoreLine", "Core: {0}").Format(Data.Core.AspectText)) { OverrideColor = Data.Core.Color });
			if (Data.Residual)
				tooltips.Add(new TooltipLine(Mod, "SigilResidual", PumpkinText.Get("Items.ResidualLine", "Residual sigil: no counter effect").Value) { OverrideColor = Color.Gray });
		}
	}

	/// <summary>
	/// Counter look on a marked Mourning Wood: a few drops of rain run down in front of it, drawn with the NPC (no world particles on a moving monster; M1-2).
	/// Drawing only: the counter itself is CounterKit's flame tweak. The fall follows real time; nothing is advanced in Draw.
	/// </summary>
	public sealed class WoodRainFx : GlobalNPC
	{
		private const int Drops = 7;

		public override bool AppliesToEntity(NPC npc, bool lateInstantiation) => npc.type == NPCID.MourningWood;

		public override void PostDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			if (!npc.HasBuff(ModContent.BuffType<WetWoodDebuff>()) || FxTextures.Glow == null || npc.IsABestiaryIconDummy)
				return;
			float time = Main.GlobalTimeWrappedHourly;
			float k = FxSafety.MaxGlowOnEnemy * 0.55f;
			Color blue = AspectRegistry.Get(AspectRegistry.Water).Color;
			int drops = FxQuality.Particles(Drops); // M5 E: drops follow the effect tier (High = Drops)
			for (int d = 0; d < drops; d++) {
				float t = (time * 1.1f + d / (float)drops + npc.whoAmI * 0.13f) % 1f;
				float x = (drops > 1 ? d / (float)(drops - 1) - 0.5f : 0f) * npc.width * 0.9f;
				Vector2 p = new Vector2(npc.Center.X + x, npc.Top.Y - 10f + t * (npc.height + 20f)) - screenPos;
				spriteBatch.Draw(FxTextures.Glow, p, null, FxColor.Glow(blue, k * MathF.Sin(t * MathHelper.Pi)), 0f, FxTextures.Glow.Size() / 2f, new Vector2(0.07f, 0.3f), SpriteEffects.None, 0f);
			}
		}
	}
}
