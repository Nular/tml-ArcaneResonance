using System.Collections.Generic;
using ArcaneResonance.Common.Npcs;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Content.Ritual.Arcana.SleepCloud;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Mana;
using ArcaneResonance.Content.Potions2;
using Terraria;
using Terraria.GameContent.Personalities;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Npcs
{
	/// <summary>
	/// 女巫 (chosen-design 11.1 M2 B; plan.md 4.2 B2). Town NPC on <see cref="ArcaneTownNPCBase"/>.
	///   moves in  after the Eye of Cthulhu, or once any player has researched the clay crucible (B's first step);
	///   talk      lines by the local player's progress (no crucible yet / no mana pool yet / pre-Wall / hardmode);
	///   rumor     which of her draughts the next rite needs (Brain or Eater, Goblins), 1 in 3 (base class);
	///   shop      bottles, M1 herb seeds and crystal seeds once researched, mana bloom seeds and the M2 draughts once researched.
	/// The draughts in her shop cost more than their ingredients, so brewing stays the main way (offerings for R5 rites).
	/// shortcut: placeholder sheet with the Guide's frame layout (25 frames); sit / attack frames come with the art in M5 (plan.md 7).
	/// </summary>
	[AutoloadHead]
	public sealed class WitchNpc : ArcaneTownNPCBase
	{
		public override LocalizedText DisplayName => this.GetLocalization(nameof(DisplayName), () => "Witch");

		private LocalizedText Line(string key, string english) => this.GetLocalization("Dialogue." + key, () => english);

		public override void SetStaticDefaults()
		{
			base.SetStaticDefaults();
			NPC.Happiness
				.SetBiomeAffection<JungleBiome>(AffectionLevel.Like)
				.SetBiomeAffection<SnowBiome>(AffectionLevel.Dislike)
				.SetNPCAffection(NPCID.Dryad, AffectionLevel.Like)
				.SetNPCAffection(NPCID.Merchant, AffectionLevel.Dislike);
		}

		public override List<string> SetNPCNameList() => new() { "Morwen", "Hesper", "Isolde", "Agatha", "Briony", "Wren" };

		protected override bool CanMoveIn(int numTownNPCs)
		{
			if (NPC.downedBoss1)
				return true;
			foreach (Player p in Main.ActivePlayers)
				if (p.Arcane().IsUnlocked(ResearchIds.CrucibleClay))
					return true;
			return false;
		}

		protected override IReadOnlyList<string> Lines(Player player)
		{
			var lines = new List<string> {
				Line("Greeting", "Mind the pot. Anything that bubbles in this house is either supper or a curse.").Value,
				Line("Herbs", "Herbs listen to the moon and the aura more than to the gardener.").Value,
			};
			var arcane = player.Arcane();
			if (arcane.IsUnlocked(M4Ids.RecipeCelestial))
				lines.Add(this.GetLocalization("Dialogue.FieldDraught").Value);
			else if (!arcane.IsUnlocked(GlyphResearchIds.Heal))
				lines.Add(this.GetLocalization("Dialogue.FieldMend").Value);
			else if (!arcane.IsUnlocked(GlyphResearchIds.Gust))
				lines.Add(this.GetLocalization("Dialogue.FieldGust").Value);
			else if (!arcane.IsUnlocked(SleepCloudRite.ArcanumId))
				lines.Add(this.GetLocalization(player.HasItem(BiomeHerbs.Get("Smokedew").Seeds.Type)
					? "Dialogue.FieldCloud" : "Dialogue.FieldPollen").Value);
			if (!arcane.IsUnlocked(ResearchIds.CrucibleClay))
				lines.Add(Line("NoCrucible", "No crucible yet? Clay, a furnace and a little patience. Your notes will tell you the rest.").Value);
			if (!arcane.IsUnlocked(B2ResearchIds.ManaPool))
				lines.Add(Line("NoPool", "You drain your own mana for every brew? Grow mana blooms around a pool, like a sensible witch.").Value);
			else
				lines.Add(Line("Pool", "Blooms on a ley line fill a pool twice as fast. Dense aura helps too.").Value);
			if (arcane.IsUnlocked(B2ResearchIds.Inlay))
				lines.Add(Line("Inlay", "A crystal in a wand's socket sings when the wand is in your hand, and only then.").Value);
			if (!Main.hardMode)
				lines.Add(Line("PreWall", "Something under the world hums like a nail waiting for a hammer.").Value);
			else
				lines.Add(Line("Hardmode", "The world broke open. Even my tea tastes of chaos now.").Value);
			return lines;
		}

		protected override string Rumor(Player player)
		{
			if (!NPC.downedBoss2)
				return Line("RumorBrain", "They say the brain in the crimson hides behind its own eyes. A Bright Eye Draught sees through such tricks.").Value;
			if (!NPC.downedGoblins)
				return Line("RumorGoblin", "Goblin sorcerers blink about like fleas. A circle of stone and an Order Draught keeps them in place.").Value;
			return null;
		}

		protected override void AddShop()
		{
			new NPCShop(Type)
				.Add(ItemID.Bottle)
				.Add(ItemID.BottledWater)
				.Add<EmberbloomSeeds>(ResearchConditions.Unlocked(ResearchIds.HerbEmberbloom))
				.Add<MossbellSeeds>(ResearchConditions.Unlocked(ResearchIds.HerbMossbell))
				.Add<RainlilySeeds>(ResearchConditions.Unlocked(ResearchIds.HerbRainlily))
				.Add<CrystalSeed>(ResearchConditions.Unlocked(ResearchIds.CrystalSeed))
				.Add<ManaBloomSeeds>(ResearchConditions.Unlocked(B2ResearchIds.ManaPool))
				.Add(new Item(ModContent.ItemType<BrightEyeDraught>()) { shopCustomPrice = Item.buyPrice(silver: 50) }, ResearchConditions.Unlocked(B2ResearchIds.Potions))
				.Add(new Item(ModContent.ItemType<OrderDraught>()) { shopCustomPrice = Item.buyPrice(silver: 80) }, ResearchConditions.Unlocked(B2ResearchIds.Potions))
				.Register();
		}

		public override void TownNPCAttackStrength(ref int damage, ref float knockback)
		{
			damage = 14;
			knockback = 3f;
		}

		public override void TownNPCAttackCooldown(ref int cooldown, ref int randExtraCooldown)
		{
			cooldown = 30;
			randExtraCooldown = 30;
		}

		public override void TownNPCAttackProj(ref int projType, ref int attackDelay)
		{
			projType = ProjectileID.Shuriken;
			attackDelay = 1;
		}

		public override void TownNPCAttackProjSpeed(ref float multiplier, ref float gravityCorrection, ref float randomOffset)
		{
			multiplier = 10f;
			randomOffset = 1f;
		}
	}
}
