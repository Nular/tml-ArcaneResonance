using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Npcs;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Npcs
{
	/// <summary>
	/// 学者 (chosen-design 4.6 "学者 NPC 按进度说一句传闻"; plan.md 4.2 A1). Moves in once any player has finished a
	/// research note. Lines follow world progress; one chat in three is a rumor about the next boss, which reveals that
	/// boss's fixed signature aspect (ClueSource.Scholar) the first time. Sells note fragments, the prism and the codex.
	/// </summary>
	[AutoloadHead]
	public sealed class ScholarNPC : ArcaneTownNPCBase
	{
		/// <summary>Bosses in progress order (pre-Hardmode first, then the hardmode ones with a signature), with the flag that says they are down.</summary>
		private static readonly (int type, System.Func<bool> down)[] Order = {
			(NPCID.KingSlime, () => NPC.downedSlimeKing),
			(NPCID.EyeofCthulhu, () => NPC.downedBoss1),
			(NPCID.EaterofWorldsHead, () => NPC.downedBoss2),
			(NPCID.BrainofCthulhu, () => NPC.downedBoss2),
			(NPCID.QueenBee, () => NPC.downedQueenBee),
			(NPCID.SkeletronHead, () => NPC.downedBoss3),
			(NPCID.Deerclops, () => NPC.downedDeerclops),
			(NPCID.WallofFlesh, () => Main.hardMode),
			// M3 T3 (T4-a / T4-b 需集成): the hardmode bosses that have a signature. NextUnknown skips a boss with none (the Twins until T5).
			(NPCID.QueenSlimeBoss, () => NPC.downedQueenSlime),
			(NPCID.TheDestroyer, () => NPC.downedMechBoss1),
			(NPCID.Retinazer, () => NPC.downedMechBoss2),
			(NPCID.SkeletronPrime, () => NPC.downedMechBoss3),
			(NPCID.PirateShip, () => NPC.downedPirates),
			(NPCID.Plantera, () => NPC.downedPlantBoss),
			(NPCID.DD2EterniaCrystal, () => Terraria.GameContent.Events.DD2Event.DownedInvasionT1),
			// The eclipse has no boss and so no "down" flag: Mothron (T5-a) stays in the rumors until the player has read its fixed aspect (NextUnknown skips a known one).
			(NPCID.Mothron, () => false),
		};

		/// <summary>The table above plus the entries whose NPC type only exists after content is loaded (the discord rift, T5-b), so it cannot sit in a static initializer.</summary>
		private static IEnumerable<(int type, System.Func<bool> down)> Bosses()
		{
			foreach ((int type, System.Func<bool> down) in Order)
				yield return (type, down);
			yield return (Ritual.Arcana.TuneToll.TuneTollRite.SignatureNpc, () => World.DiscordTide.DiscordTideSystem.EverStarted);
		}

		public override void SetDefaults()
		{
			base.SetDefaults();
			NPC.defense = 12;
			NPC.lifeMax = 250;
		}

		protected override bool CanMoveIn(int numTownNPCs)
		{
			for (int i = 0; i < Main.maxPlayers; i++) {
				Player p = Main.player[i];
				if (p.active && HasFinishedANote(p.Arcane()))
					return true;
			}
			return false;
		}

		private static bool HasFinishedANote(ArcanePlayer ap)
		{
			foreach (ResearchNote n in ResearchData.Notes)
				if (ap.IsUnlocked(n.Id))
					return true;
			return false;
		}

		public override List<string> SetNPCNameList() => new() { "Alder", "Mirelle", "Oswin", "Teodora", "Corvin", "Isaura" };

		private static string T(string key) => ResearchText.Get("Scholar." + key).Value;

		protected override IReadOnlyList<string> Lines(Player player)
		{
			var lines = new List<string> { T("Line.Any1"), T("Line.Any2") };
			if (!NPC.downedBoss1)
				lines.Add(T("Line.Early"));
			else if (!NPC.downedBoss2)
				lines.Add(T("Line.Eye"));
			else if (!NPC.downedBoss3)
				lines.Add(T("Line.Evil"));
			else if (!Main.hardMode)
				lines.Add(T("Line.Skeletron"));
			else
				lines.Add(T("Line.Hardmode"));
			if (!player.HasItem(ModContent.ItemType<TrueNameBook>()) && NPC.downedBoss1)
				lines.Add(T("Line.Book"));
			return lines;
		}

		/// <summary>The next boss not yet down whose fixed aspect the player does not know, with its signature.</summary>
		private static (int type, int aspect) NextUnknown(Player player)
		{
			foreach ((int type, System.Func<bool> down) in Bosses()) {
				if (down())
					continue;
				Signature sig = Signatures.Get(type);
				if (sig == null || sig.Aspects.Length == 0)
					continue;
				int fixedAspect = sig.Aspects[0];
				foreach (int a in SignatureClues.Known(player, type))
					if (a == fixedAspect)
						fixedAspect = -1;
				if (fixedAspect >= 0)
					return (type, fixedAspect);
			}
			return (-1, -1);
		}

		protected override string Rumor(Player player)
		{
			(int type, int aspect) = NextUnknown(player);
			if (type < 0)
				return null;
			return ResearchText.Format("Scholar.Rumor", Lang.GetNPCNameValue(type), ResearchText.Get("Scholar.AspectHint." + AspectRegistry.Get(aspect).Name).Value);
		}

		/// <summary>Base GetChat asks Rumor before rolling; the reveal must only happen when the rumor is actually said.</summary>
		public override string GetChat()
		{
			Player player = Main.LocalPlayer;
			if (Main.rand.NextBool(3)) {
				(int type, int aspect) = NextUnknown(player);
				string rumor = Rumor(player);
				if (rumor != null) {
					SignatureClues.Reveal(player, type, aspect, ClueSource.Scholar);
					return rumor;
				}
			}
			IReadOnlyList<string> lines = Lines(player);
			return lines[Main.rand.Next(lines.Count)];
		}

		public override void SetChatButtons(ref string button, ref string button2) =>
			button = Language.GetTextValue("LegacyInterface.28"); // "Shop"

		public override void OnChatButtonClicked(bool firstButton, ref string shopName)
		{
			if (firstButton)
				shopName = "Shop";
		}

		protected override void AddShop()
		{
			var afterBoss = new Condition(ResearchText.Get("Scholar.ShopAfterBoss"), () => NPC.downedBoss1 || NPC.downedBoss2 || NPC.downedSlimeKing);
			new NPCShop(Type)
				.Add<ObservationPrism>()
				.Add<ArcaneCodex>()
				.Add(ItemID.Book)
				.Add<NoteFragment>(afterBoss)
				.Register();
		}

		// Town NPC attack (base uses the guide's throw style): a small amethyst bolt.
		public override void TownNPCAttackStrength(ref int damage, ref float knockback)
		{
			damage = 12;
			knockback = 3f;
		}

		public override void TownNPCAttackCooldown(ref int cooldown, ref int randExtraCooldown)
		{
			cooldown = 30;
			randExtraCooldown = 30;
		}

		public override void TownNPCAttackProj(ref int projType, ref int attackDelay)
		{
			projType = ProjectileID.AmethystBolt;
			attackDelay = 1;
		}

		public override void TownNPCAttackProjSpeed(ref float multiplier, ref float gravityCorrection, ref float randomOffset)
		{
			multiplier = 9f;
			randomOffset = 1f;
		}
	}
}
