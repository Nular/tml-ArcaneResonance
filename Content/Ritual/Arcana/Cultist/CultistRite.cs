using System;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Npcs;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual.Arcana.Shared;
using ArcaneResonance.Content.Ritual.Counters;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.Cultist
{
	/// <summary>Texts of this arcanum: Mods.ArcaneResonance.M4ArcanaCultist.* from Localization/*_Mods.ArcaneResonance.M4ArcanaCultist.hjson (F1Text style).</summary>
	public static class CultistText
	{
		public static LocalizedText Get(string key, string fallback) =>
			ModContent.GetInstance<ArcaneResonance>().GetLocalization("M4ArcanaCultist." + key, () => fallback);
	}

	/// <summary>
	/// 真名点唱 counter on the Lunatic Cultist. Put on by the server (SigilSystem.TryApplyCounter); vanilla syncs NPC buffs.
	/// The Lunatic Cultist is immune to every buff but "tag" buffs (NPCID.Sets.ImmuneToRegularBuffs in the decompiled NPCIDSets: 439 has ImmuneToAllBuffsThatAreNotWhips, its clones 440 take none),
	/// so the buff is flagged as one, as the sea veil's is for the pirate cannon.
	/// </summary>
	public sealed class TrueNameCarolDebuff : ModBuff
	{
		public override string LocalizationCategory => "M4ArcanaCultist.Buffs";

		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = true;
			Main.buffNoSave[Type] = true;
			BuffID.Sets.IsATagBuff[Type] = true;
		}
	}

	/// <summary>The part of the rules that needs no game: how much of the true name must be lit. Kept apart so the rite matrix (tools/rite_matrix) can check it outside the game.</summary>
	public static class CultistRules
	{
		/// <summary>Runes lit that open the chant: half of the name, rounded up (m4-systems 10.4; the same threshold as <see cref="TrueNames.SetOnHalfLit"/>).</summary>
		public static int Need => (TrueNames.RuneCount(NPCID.CultistBoss) + 1) / 2;

		public static bool Enough(int lit) => lit >= Need;

		/// <summary>Counter ends after this many clone phases that start after it landed (chosen-design 5.3 "2 轮分身阶段").</summary>
		public const int Rounds = 2;
	}

	/// <summary>
	/// 真名点唱 (chosen-design 5.3, m4-systems 10.4, plan 3.2; M4 T4-b), the Lunatic Cultist's arcanum. Everything registers here (plan 2.1):
	///   diagram part  唤引铃座 (<see cref="SummonBellTile"/>, T1's summon-form pedestal) as <see cref="RitePartKind.SummonBell"/>, 2 per side, 6 chalk;
	///   core          <see cref="CoreOk"/>: matches the signature 虚·律 in both aspects (Match 2); a different core makes a 残印;
	///   offerings     30 blue bricks, 1 soul each of fright, might and sight;
	///   time / site   any time / dungeon bricks around the core (<see cref="OnDungeon"/>); 60 s. A wrong site makes a 残印;
	///   gate          the starter's true-name book must have <see cref="CultistRules.Need"/> runes of the Lunatic Cultist's page lit (half of 8). Under that the preview says so in red
	///                 and the rite does not start (see <see cref="Refusal"/> and <see cref="ExtraBlock"/>);
	///   output        <see cref="TrueNameCarolSigil"/>;
	///   signature     Lunatic Cultist 439: 虚·律 fixed, summon form, 60 s at most;
	///   counter       <c>CounterKit.Reveal</c> (a gold outline on the real one, drawn by CounterKitNPC), ended by <see cref="CultistRoundGlobal"/> after the second clone phase that starts later.
	///
	/// Basis (decompiled tML 1.4.4.9, docs/dev/m4/t4-b.md section 1): the Lunatic Cultist is 439 (aiStyle 84, NPC.AI_084_LunaticCultist); its clone phase is ai[0] == 5, entered when the attack
	/// roll gives 4; at ai[1] == 30 of that phase the server adds 1 to the real one's localAI[1] and makes or moves up to 2 clones (440, ai[3] = the real one's index); the real one is hit
	/// between ai[1] 120 and 420 to end the phase, and a hit on a clone ends it as a penalty (the real one goes to ai[0] 6). The ritual of the devotees and archers at the dungeon entrance
	/// (CultistRitual.CheckRitual) needs only hard mode, Golem and Skeletron down, not "the Cultist is not down", and re-arms 43200 ticks after the tablet is gone: the Cultist can be fought again.
	/// </summary>
	public sealed class TrueNameSongRite : ModSystem
	{
		public const string ArcanumId = "C.M4r.TrueNameSong";
		public const int CounterTicks = 60 * 60;
		public const int BuildTicks = 60 * 60;
		public const int BricksNeeded = 60;
		public const int BrickOffer = 30;

		/// <summary>Request subtype (client to server): the starter's lit count of the Cultist's page, one byte. See <see cref="TrueNameCarolPlayer"/>.</summary>
		public const byte SubLit = 1;
		/// <summary>Event subtype (server to the debugger's client): light the runes locally.</summary>
		public const byte SubDebugLight = 2;

		/// <summary>True-name moves of this rite's own (far above the fallback watcher's 10000 and any real move id): the three things that light the Cultist's page before the fight.</summary>
		public const int MoveDevotee1 = 20001, MoveDevotee2 = 20002, MoveArcher = 20003, MoveScholar = 20004;

		public override void OnModLoad()
		{
			ResearchIds.RegisterM2(ArcanumId);
			RiteRecipes.Register(new RiteRecipe {
				Kind = RiteKind.TrueNameSong,
				Key = "TrueNameSong",
				Research = new[] { SummonBellResearch.DiagramSummon, ArcanumId },
				Form = RiteForm.Summon,
				PedestalTile = ModContent.TileType<SummonBellTile>,
				Part = RitePartKind.SummonBell,
				PedestalItem = ModContent.ItemType<SummonBellItem>,
				MinPerSide = 2,
				MinChalk = 6,
				NeedsCore = true,
				CoreOk = CoreOk,
				ResidualAllowed = true,
				Output = RiteOutput.Sigil,
				Offerings = Offerings,
				Time = () => true,
				Site = te => OnDungeon(te.Position.X, te.Position.Y),
				DurationTicks = BuildTicks,
				Aspect = AspectRegistry.Void,
				// Both rites of the summon pedestal take the 律·虚 core and the three souls; the dungeon site and the bricks part them. Where both are carried and both sites hold
				// (standing at the dungeon with a stardust fragment set too) the chant is the narrower one and wins, whatever the registration order (docs/dev/m4/t3-matrix-2.md, the last open cell).
				Preferred = true,
				ExtraBlock = ExtraBlock,
				Refusal = Refusal,
				Complete = Complete,
			});

			int buff = ModContent.BuffType<TrueNameCarolDebuff>();
			Signatures.Register(NPCID.CultistBoss, new Signature(
				new[] { AspectRegistry.Void, AspectRegistry.Order }, RiteForm.Summon, buff, CounterTicks,
				CultistText.Get("Ritual.CounterLine", "The name is spoken. Only one of you is real.")));
			// K1 is not needed: the buff sits on the real one (the only one that can take it), and a sigil cast at a clone simply tries the next candidate (SigilSystem.CastOnNearest).
			CounterKit.Reveal(NPCID.CultistBoss, buff);

			// Discovery: scanning the Cultist reads its fixed aspect (虚). The devotees and archers light the true-name book (below), each scan once.
			if (!ResearchData.BossClues.ContainsKey(NPCID.CultistBoss))
				ResearchData.AddBossClue(NPCID.CultistBoss, -1);
			if (!ResearchData.Npcs.ContainsKey(NPCID.CultistBoss))
				ResearchData.AddNpcPoints(NPCID.CultistBoss, (AspectRegistry.Void, 3), (AspectRegistry.Order, 1));

			ResearchData.OnFirstScan(OnFirstScan);
			ScholarRumors.Register("Mods.ArcaneResonance.M4ArcanaCultist.Rumor.Names", () => Main.hardMode && NPC.downedGolemBoss && !CultistRules.Enough(LitOf(Main.LocalPlayer)), 2);

			// The starter's lit count goes to the server (the book is on the player's own client, the server has no copy, m4-systems 10.4).
			ArcanaNet.RegisterRequest(RiteKind.TrueNameSong, SubLit, (r, from) => {
				if (from >= 0 && from < Main.maxPlayers && Main.player[from].active)
					Main.player[from].GetModPlayer<TrueNameCarolPlayer>().SyncedLit = Math.Clamp((int)r.ReadByte(), 0, TrueNames.RuneCount(NPCID.CultistBoss));
			});
			ArcanaNet.RegisterEvent(RiteKind.TrueNameSong, SubDebugLight, (r, from) => LightAll());

			Mod.GetLocalization("Ritual.Recipes.TrueNameSong.Name", () => "True Name Chant");
			Mod.GetLocalization("Ritual.Recipes.TrueNameSong.Success", () => "The name is sung through. A true name chant sigil drops into your hands.");
			Mod.GetLocalization("Research.Names." + ArcanumId.Replace('.', '_'), () => "Arcanum: True Name Chant");
		}

		public override void SetStaticDefaults()
		{
			CultistText.Get("Rumor.Names", "The people at the dungeon door say one name over and over. Hear it out, and the book gains a line.");
			CultistText.Get("Refusal.Lit", "The chant needs the Lunatic Cultist's page of your true-name book at least half lit ({0} of {1} now). Scan the devotees and archers at the dungeon door, or watch him fight.");
			CultistText.Get("Notice.Lit", "A rune of the Lunatic Cultist's name lights ({0} of {1} needed).");
			CultistText.Get("Notice.Debug", "The Lunatic Cultist's page is lit to {0}.");
		}

		/// <summary>
		/// Both the research that opens the arcanum and the one that opens the summon-form diagram hang on the true-name note: the diagram's own note ("three stars as one") only appears after the Cultist is
		/// down, and this rite is made before the first fight (m4-systems 10.4). PostSetupContent: the note is registered by another group, and the load order of ModSystems is not a promise.
		/// </summary>
		public override void PostSetupContent() => ResearchData.RegisterUnlock(A1ResearchIds.NoteTrueName, ArcanumId, SummonBellResearch.DiagramSummon);

		public static (int type, int stack)[] Offerings() => new (int, int)[] {
			(ItemID.BlueBrick, BrickOffer), (ItemID.SoulofFright, 1), (ItemID.SoulofMight, 1), (ItemID.SoulofSight, 1),
		};

		/// <summary>The core matches the signature in both aspects (虚 and 律).</summary>
		public static bool CoreOk(CrystalData core) =>
			!core.IsEmpty && Signatures.Get(NPCID.CultistBoss) is Signature sig && Signatures.Match(sig, new SigilData(core, RiteForm.Summon, false)) >= 2;

		/// <summary>
		/// Runes of the Cultist's page the player has lit. On the player's own machine (single player or a client) it is read from the book data; on the server from the
		/// count that player's client sent (<see cref="TrueNameCarolPlayer"/>), since the server has no copy.
		/// </summary>
		public static int LitOf(Player p) =>
			p == null ? 0 : Main.netMode == NetmodeID.Server ? p.GetModPlayer<TrueNameCarolPlayer>().SyncedLit : TrueNames.Lit(p, NPCID.CultistBoss);

		/// <summary>The preview's red line (client; the server cannot read the book and returns null, its own gate is <see cref="ExtraBlock"/>).</summary>
		private static string Refusal(RiteCoreTE te)
		{
			if (Main.netMode == NetmodeID.Server || te.Running)
				return null;
			int lit = LitOf(Main.LocalPlayer);
			return CultistRules.Enough(lit) ? null
				: CultistText.Get("Refusal.Lit", "The chant needs the Lunatic Cultist's page of your true-name book at least half lit ({0} of {1} now).").Format(lit, CultistRules.Need);
		}

		/// <summary>Start check on both sides (server: the count the starter's client sent). Invalid is the same block the preview's red line goes with.</summary>
		private static RiteBlock ExtraBlock(int starter) =>
			starter >= 0 && starter < Main.maxPlayers && CultistRules.Enough(LitOf(Main.player[starter])) ? RiteBlock.None : RiteBlock.Invalid;

		/// <summary>
		/// Dungeon bricks (blue, green, pink and their cracked kinds) in the 81 x 61 box around the core. The dungeon's own coordinates (Main.dungeonX / Y) are not sent to clients
		/// (decompiled NetMessage message 7 and MessageBuffer carry spawn, surface and rock layer but not the dungeon), so the client's preview could not tell where it is. Only runs on rite checks.
		/// </summary>
		public static bool OnDungeon(int x0, int y0)
		{
			int n = 0;
			for (int x = x0 - 40; x <= x0 + 41; x++) {
				for (int y = y0 - 30; y <= y0 + 30; y++) {
					if (!WorldGen.InWorld(x, y))
						continue;
					Tile t = Main.tile[x, y];
					if (t.HasTile && IsDungeonBrick(t.TileType) && ++n >= BricksNeeded)
						return true;
				}
			}
			return false;
		}

		private static bool IsDungeonBrick(int type) =>
			type == TileID.BlueDungeonBrick || type == TileID.GreenDungeonBrick || type == TileID.PinkDungeonBrick
			|| type == TileID.CrackedBlueDungeonBrick || type == TileID.CrackedGreenDungeonBrick || type == TileID.CrackedPinkDungeonBrick;

		private static void Complete(RiteCoreTE te, Player starter, bool residual)
		{
			if (starter != null && starter.active) {
				var item = new Item(ModContent.ItemType<TrueNameCarolSigil>());
				((TrueNameCarolSigil)item.ModItem).SetData(new SigilData(te.Core, RiteForm.Summon, residual));
				starter.QuickSpawnItem(starter.GetSource_Misc("ArcaneRite"), item);
				te.Core = default; // the core crystal goes into the sigil
			}
		}

		// ---- what lights the Cultist's page before the fight (client side, the book is personal) ----

		private static void OnFirstScan(Player player, int type, bool isNpc)
		{
			if (!isNpc || player.whoAmI != Main.myPlayer)
				return;
			switch (type) {
				case NPCID.CultistDevote:
					Light(MoveDevotee1);
					Light(MoveDevotee2);
					break;
				case NPCID.CultistArcherBlue:
				case NPCID.CultistArcherWhite:
					Light(MoveArcher);
					break;
			}
		}

		/// <summary>Client: lights one rune of the Cultist's page through the book's own path (fires the half-lit reveal when it gets there) and says how far it is.</summary>
		internal static void Light(int moveId)
		{
			if (Main.dedServ || Main.gameMenu)
				return;
			int before = TrueNames.Lit(Main.LocalPlayer, NPCID.CultistBoss);
			TrueNames.Observe(NPCID.CultistBoss, moveId);
			int after = TrueNames.Lit(Main.LocalPlayer, NPCID.CultistBoss);
			if (after > before)
				Main.NewText(CultistText.Get("Notice.Lit", "A rune lights ({0} of {1} needed).").Format(after, CultistRules.Need), new Color(200, 170, 255));
		}

		/// <summary>Client, debugger: lights half of the page at once.</summary>
		internal static void LightAll()
		{
			if (Main.dedServ)
				return;
			int[] moves = { MoveDevotee1, MoveDevotee2, MoveArcher, MoveScholar };
			foreach (int m in moves)
				TrueNames.Observe(NPCID.CultistBoss, m);
			Main.NewText(CultistText.Get("Notice.Debug", "The Lunatic Cultist's page is lit to {0}.").Format(TrueNames.Lit(Main.LocalPlayer, NPCID.CultistBoss)), new Color(200, 170, 255));
		}
	}
}
