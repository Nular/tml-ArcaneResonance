using System;
using System.IO;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Configs;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Net;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Glyphs;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Debug
{
	/// <summary>
	/// 奥术调试器 (plan-review 3.3). Only craftable and usable while the server config DebugTools is on.
	/// Right-click: the searchable action menu (<see cref="DebugMenu"/>). Left-click: run the selected mode again.
	/// Personal modes run on the client; world modes (aura, time, rain) are requests the server re-checks.
	/// </summary>
	public sealed class ArcaneDebugger : ModItem
	{
		public enum Mode : byte
		{
			AspectPoints,
			UnlockAll,
			Crystal,
			Aura600,
			// M3 S2 (design 2.4.1 R2 hand-test): push a cell right to the floor to check aura never dips below it
			Aura100,
			Night,
			Rain,
			Sigil,
			Kit,
			Dissonance400,
			MountainKit,
			// M2-2 (plan.md 2.3)
			UnlockAllM2,
			KitM2,
			MoonPhase,
			SummonBoss,
			PlaceNode,
			// M2-4
			AbyssKit,
			// M2-5
			SoulJarFill,
			// M2-6
			ArcanaKit,
			// M3 S1 (design 5.4, 5.7): no player-facing way to raise a book's binding tier exists yet (the rite is S3b)
			BookTier,
			// M3-g1 (m3-glyph-combo 10 step 1): no assembly UI writes a multi-sentence page yet; writes one into the
			// held book's active slot so B (施放延迟), the rotation and the per-release numbers can be hand-tested
			// across binding tiers (together with BookTier).
			PageTest,
			// M3 S4 (design 3.2, 3.3): research the synthesis note and give 20 of each root aspect, for hand-testing the tree.
			AspectSynthKit,
			// M3 S3c (design 5.7.4): flip the non-M4 rebinding stage gates (downedBoss3, hardmode, the 3 mech bosses,
			// Plantera) at once, so 铁/铜/汞/银 can be hand-tested without actually playing to them. Does not touch
			// the M4-only gates (教徒/日耀柱): 金阶 and 精粹阶 stay unreachable on purpose, matching the design.
			RebindStagesAll,
		}

		/// <summary>Number of built-in modes (the enum above). Registered actions (<see cref="RegisterAction"/>) follow them.</summary>
		internal const int BuiltInModes = 23;

		private static int ModeCount => BuiltInModes + registered.Count;

		private static readonly System.Collections.Generic.List<(string name, Action<Player> act)> registered = new();

		/// <summary>
		/// M3 round 3 (round3-plan 0-9): a group's own debugger action, registered from OnModLoad. It appears after the built-in modes,
		/// the right-click menu lists it by name, running it calls <paramref name="act"/> on the server / single player (multiplayer goes through the
		/// DebugAction message, checked against the DebugTools config on the server like every other mode). So the action must only
		/// change world or player state through server-safe calls (QuickSpawnItem, NetMessage, ...) and say its result with <see cref="Reply"/>.
		/// <paramref name="name"/> is shown as it is (debug only, not localized). Order of registration = mode number, same on both sides.
		/// </summary>
		public static void RegisterAction(string name, Action<Player> act)
		{
			if (string.IsNullOrWhiteSpace(name) || act == null)
				throw new ArgumentException("A debugger action needs a name and a body.");
			if (BuiltInModes + registered.Count >= 255)
				throw new InvalidOperationException("Too many debugger actions: the mode is sent as a byte.");
			registered.Add((name, act));
		}

		/// <summary>Says a line to a player: in single player into the chat, on the server as a chat message to that client.</summary>
		public static void Reply(Player player, string text)
		{
			if (Main.netMode == NetmodeID.Server)
				Terraria.Chat.ChatHelper.SendChatMessageToClient(NetworkText.FromLiteral(text), Color.LightSkyBlue, player.whoAmI);
			else if (player.whoAmI == Main.myPlayer)
				Main.NewText(text, Color.LightSkyBlue);
		}

		internal static void RunRegistered(int index, Player player)
		{
			if (index >= 0 && index < registered.Count)
				registered[index].act(player);
		}

		private static string ModeName(Mode mode)
		{
			int i = (int)mode - BuiltInModes;
			return i >= 0 && i < registered.Count ? registered[i].name : Text("Modes." + mode).Value;
		}

		public override void Unload() => registered.Clear();

		/// <summary>Bosses "summon test boss" cycles through, one per use (M1 and M2 bosses).</summary>
		internal static readonly int[] TestBosses = {
			NPCID.KingSlime, NPCID.EyeofCthulhu, NPCID.EaterofWorldsHead, NPCID.BrainofCthulhu,
			NPCID.QueenBee, NPCID.SkeletronHead, NPCID.Deerclops, NPCID.WallofFlesh,
		};

		private static int nextBoss;

		public Mode Current;

		public override void SetDefaults()
		{
			Item.width = 32;
			Item.height = 32;
			Item.useStyle = ItemUseStyleID.HoldUp;
			Item.useTime = 20;
			Item.useAnimation = 20;
			Item.rare = ItemRarityID.Quest;
			Item.UseSound = SoundID.Item4;
		}

		internal static LocalizedText Text(string key) => ModContent.GetInstance<ArcaneResonance>().GetLocalization($"Items.ArcaneDebugger.{key}");

		// English default until the integrator adds both languages to the hjson (plan.md 3 step 7).
		public override void SetStaticDefaults()
		{
			Mod.GetLocalization("Items.ArcaneDebugger.Modes.AbyssKit", () => "Give the Abyss Nail rite kit");
			Mod.GetLocalization("Items.ArcaneDebugger.Modes.SoulJarFill", () => "Empty soul jars +5 souls (kind by your biome)");
			Mod.GetLocalization("Items.ArcaneDebugger.Modes.ArcanaKit", () => "Give the next M2 arcanum's kit (sigil, pedestals, chalk, core, offerings)");
			Mod.GetLocalization("Items.ArcaneDebugger.ArcanaKitGiven", () => "Kit: {0}");
			Mod.GetLocalization("Items.ArcaneDebugger.Modes.BookTier", () => "Cycle a carried glyph book's binding tier (debug only, no rite yet)");
			Mod.GetLocalization("Items.ArcaneDebugger.BookTierSet", () => "Book bound to tier {0} ({1}): base DPS {2:0.0}, mana x{3:0.0}");
			Mod.GetLocalization("Items.ArcaneDebugger.NoBook", () => "No glyph book in your inventory.");
			Mod.GetLocalization("Items.ArcaneDebugger.Modes.AspectSynthKit", () => "Research 'Aspect Synthesis' and give 20 of each root aspect");
			Mod.GetLocalization("Items.ArcaneDebugger.Modes.RebindStagesAll", () => "Flip the stage gates for rebinding tiers 3-6 (not the M4 ones)");
			Mod.GetLocalization("Items.ArcaneDebugger.Modes.PageTest", () => "Write a 2-sentence test page into the held book's active slot");
			Mod.GetLocalization("Items.ArcaneDebugger.PageTestDone", () => "Test page written to slot {0}: {1} | {2}. D={3} B={4} S={5} wait={6}");
		}

		public override bool AltFunctionUse(Player player) => true;

		public override bool CanUseItem(Player player)
		{
			if (!ArcaneServerConfig.Instance.DebugTools) {
				// CanUseItem is asked every tick while a refused use is held (M1-2): say it once per press.
				if (player.whoAmI == Main.myPlayer && Main.GameUpdateCount > lastRefusalTick + 1)
					Main.NewText(Text("Disabled").Value, Color.IndianRed);
				lastRefusalTick = Main.GameUpdateCount;
				return false;
			}
			return true;
		}

		private static uint lastRefusalTick;

		public override bool? UseItem(Player player)
		{
			if (player.whoAmI != Main.myPlayer || !player.ItemAnimationJustStarted)
				return null;
			if (player.altFunctionUse == 2)
				DebugMenu.Toggle(this);
			else
				RunMode(player, Current);
			return true;
		}

		/// <summary>Runs one action for the local player: from the item or from the menu (<see cref="DebugMenu"/>).</summary>
		internal static void RunMode(Player player, Mode mode) => Run(player, mode, ModeName(mode));

		/// <summary>Every action in mode-number order. The key is the enum name of a built-in mode, null for a registered one.</summary>
		internal static System.Collections.Generic.IEnumerable<(string Name, string Key)> AllModes()
		{
			for (int i = 0; i < ModeCount; i++)
				yield return (ModeName((Mode)i), i < BuiltInModes ? ((Mode)i).ToString() : null);
		}

		public override void ModifyTooltips(System.Collections.Generic.List<TooltipLine> tooltips)
		{
			tooltips.Add(new TooltipLine(Mod, "DebugMode", Text("Mode").Format(ModeName(Current))) { OverrideColor = Color.LightSkyBlue });
		}

		private static void Run(Player player, Mode mode, string modeName)
		{
			ArcanePlayer ap = player.Arcane();
			var src = player.GetSource_Misc("ArcaneDebugger");
			switch (mode) {
				case Mode.AspectPoints:
					for (int a = 0; a < AspectRegistry.BaseCount; a++)
						ap.AspectPoints.Add(a, 20);
					break;
				case Mode.UnlockAll:
					foreach (string id in ResearchIds.M1)
						ap.Unlock(id);
					break;
				case Mode.UnlockAllM2:
					foreach (string id in ResearchIds.M2)
						ap.Unlock(id);
					break;
				case Mode.AspectSynthKit:
					ap.Unlock(S4ResearchIds.NoteAspectSynthesis);
					for (int a = AspectRegistry.Fire; a <= AspectRegistry.Air; a++)
						ap.AspectPoints.Add(a, 20);
					break;
				case Mode.AbyssKit: {
					// 镇渊钉 (M2-4): Magma·Order core, 2 abyss piles, rite core, chalk, offerings, a Guide Voodoo Doll to summon the Wall.
					var item = new Item(ModContent.ItemType<ArcaneCrystal>());
					((ArcaneCrystal)item.ModItem).SetData(new CrystalData(Content.Ritual.Anchor.AbyssNailRite.MagmaId, AspectRegistry.Order, 80, 3));
					player.QuickSpawnItem(src, item);
					player.QuickSpawnItem(src, ModContent.ItemType<Content.Ritual.Anchor.AnchorPileItem>(), 2);
					player.QuickSpawnItem(src, ModContent.ItemType<RiteCoreItem>());
					player.QuickSpawnItem(src, ModContent.ItemType<ChalkItem>(), 10);
					player.QuickSpawnItem(src, ModContent.ItemType<CrystalSeed>(), 2);
					player.QuickSpawnItem(src, ItemID.HellstoneBar, 10);
					player.QuickSpawnItem(src, ItemID.Bone, 30);
					player.QuickSpawnItem(src, ModContent.ItemType<FireOrderDraught>());
					player.QuickSpawnItem(src, ItemID.GuideVoodooDoll);
					break;
				}
				case Mode.KitM2:
					GiveKitM2(player, src);
					break;
				case Mode.ArcanaKit:
					GiveArcanaKit(player, src);
					break;
				case Mode.BookTier: {
					GlyphBook book = FindBook(player);
					if (book == null) {
						Main.NewText(Text("NoBook").Value, Color.Orange);
						return;
					}
					int next = book.Tier >= SpellBalance.BindingDamage.Length ? 1 : book.Tier + 1;
					book.DebugSetTier(next);
					if (Main.netMode == NetmodeID.MultiplayerClient)
						NetMessage.SendData(MessageID.SyncEquipment, -1, -1, null, player.whoAmI, player.selectedItem);
					Main.NewText(Text("BookTierSet").Format(next, GlyphText.TierNames[next - 1].Value, SpellBalance.BindingBaseDps(next), SpellBalance.ManaMultiplierFor(next)), Color.LightSkyBlue);
					return;
				}
				case Mode.PageTest: {
					// M3-g1 (m3-glyph-combo 10 step 1): "投射·点燃" then "投射·推开", so the rotation and the per-release
					// numbers (D, wait) are visible without the M3-g2 page UI. Both glyphs are in the M1 starter set,
					// so this never needs its own research unlock.
					GlyphBook book = FindBook(player);
					if (book == null) {
						Main.NewText(Text("NoBook").Value, Color.Orange);
						return;
					}
					var sentenceA = new SpellChain(GlyphId.Bolt, GlyphId.Ignite);
					var sentenceB = new SpellChain(GlyphId.Bolt, GlyphId.Push);
					var page = new GlyphId[GlyphPage.MaxCells];
					Span<GlyphId> g = stackalloc GlyphId[SpellChain.MaxLength];
					int n = sentenceA.Glyphs(g);
					for (int i = 0; i < n; i++)
						page[i] = g[i];
					int m = sentenceB.Glyphs(g);
					for (int i = 0; i < m; i++)
						page[n + i] = g[i];
					int slot = book.ActiveSlot;
					if (!book.SetPage(slot, page, player)) {
						// shortcut: reuses "NoBook"'s wording for "refused" too (tier 1 pre-boss's capacity is 3, this page is
						// 4): a debug tool, upgrade to its own message only if that is ever confusing in practice.
						Main.NewText(Text("NoBook").Value, Color.Orange);
						return;
					}
					if (Main.netMode == NetmodeID.MultiplayerClient)
						NetMessage.SendData(MessageID.SyncEquipment, -1, -1, null, player.whoAmI, player.selectedItem);
					GlyphPage.Release rel = SpellCaster.PeekRelease(player, book, out _);
					int wait = rel.Final ? Math.Max(rel.Delay, SpellBalance.MinCycle) : rel.Delay;
					Main.NewText(Text("PageTestDone").Format(slot + 1, sentenceA.DisplayText, sentenceB.DisplayText,
						rel.Delay, SpellBalance.ReleaseBaseDelayFor(book.Tier), SpellBalance.CastsPerReleaseFor(book.Tier), wait), Color.LightSkyBlue);
					return;
				}
				case Mode.SoulJarFill:
					// Five ordinary kills next to the player: corrupt / crimson / common souls by the biome (undead need real undead).
					for (int i = 0; i < 5; i++)
						SoulJarSystem.ClientKill(NPCID.BlueSlime, player.Center);
					break;
				case Mode.Crystal: {
					var item = new Item(ModContent.ItemType<ArcaneCrystal>());
					((ArcaneCrystal)item.ModItem).SetData(new CrystalData(AspectRegistry.Fire, AspectRegistry.Order, 80, 3));
					player.QuickSpawnItem(src, item);
					break;
				}
				case Mode.Sigil: {
					var item = new Item(ModContent.ItemType<MirrorVeilSigil>());
					((MirrorVeilSigil)item.ModItem).SetData(MirrorVeilSigil.Perfect);
					player.QuickSpawnItem(src, item);
					var seal = new Item(ModContent.ItemType<MountainSealSigil>());
					((MountainSealSigil)seal.ModItem).SetData(MountainSealSigil.Perfect);
					player.QuickSpawnItem(src, seal);
					break;
				}
				case Mode.Kit:
					player.QuickSpawnItem(src, ModContent.ItemType<ObservationPrism>());
					player.QuickSpawnItem(src, ModContent.ItemType<ResearchTableItem>());
					player.QuickSpawnItem(src, ModContent.ItemType<EmberbloomSeeds>(), 5);
					player.QuickSpawnItem(src, ModContent.ItemType<EmberbloomHerb>(), 3);
					player.QuickSpawnItem(src, ModContent.ItemType<CrystalSeed>(), 3);
					player.QuickSpawnItem(src, ModContent.ItemType<RiteCoreItem>());
					player.QuickSpawnItem(src, ModContent.ItemType<MirrorPedestalItem>(), 4);
					player.QuickSpawnItem(src, ItemID.Glass, 20);
					player.QuickSpawnItem(src, ItemID.SuspiciousLookingEye);
					// M1-4: A1 codex, A2 glyph book, B herbs / crucible / offerings, C chalk / candles / rain rite.
					player.QuickSpawnItem(src, ModContent.ItemType<ArcaneCodex>());
					player.QuickSpawnItem(src, ModContent.ItemType<GlyphBook>());
					player.QuickSpawnItem(src, ModContent.ItemType<MossbellSeeds>(), 5);
					player.QuickSpawnItem(src, ModContent.ItemType<RainlilySeeds>(), 5);
					player.QuickSpawnItem(src, ModContent.ItemType<ClayCrucibleItem>());
					player.QuickSpawnItem(src, ItemID.WaterBucket);
					player.QuickSpawnItem(src, ItemID.Bottle, 5);
					player.QuickSpawnItem(src, ItemID.Torch, 5);
					player.QuickSpawnItem(src, ItemID.Amethyst, 3);
					player.QuickSpawnItem(src, ModContent.ItemType<FireOrderDraught>());
					player.QuickSpawnItem(src, ModContent.ItemType<ChalkItem>(), 20);
					player.QuickSpawnItem(src, ModContent.ItemType<RiteCandleItem>(), 2);
					player.QuickSpawnItem(src, ModContent.ItemType<RainBasinItem>(), 2);
					player.QuickSpawnItem(src, ItemID.BottledWater, 5);
					player.QuickSpawnItem(src, ItemID.Waterleaf, 2);
					break;
				case Mode.MountainKit: {
					// 重山印 rite: Water·Earth core, 4 stone pedestals, core, chalk for the round diagram, offerings, and a crown to test on King Slime.
					var item = new Item(ModContent.ItemType<ArcaneCrystal>());
					((ArcaneCrystal)item.ModItem).SetData(new CrystalData(AspectRegistry.Water, AspectRegistry.Earth, 80, 3));
					player.QuickSpawnItem(src, item);
					player.QuickSpawnItem(src, ModContent.ItemType<StonePedestalItem>(), 4);
					player.QuickSpawnItem(src, ModContent.ItemType<RiteCoreItem>());
					player.QuickSpawnItem(src, ModContent.ItemType<ChalkItem>(), 10);
					player.QuickSpawnItem(src, ModContent.ItemType<RiteCandleItem>(), 2);
					player.QuickSpawnItem(src, ItemID.Gel, 30);
					player.QuickSpawnItem(src, ItemID.MudBlock, 20);
					player.QuickSpawnItem(src, ModContent.ItemType<MossTonic>());
					player.QuickSpawnItem(src, ItemID.SlimeCrown);
					break;
				}
				default: {
					byte arg = 0;
					if (mode == Mode.SummonBoss) {
						arg = (byte)nextBoss;
						nextBoss = (nextBoss + 1) % TestBosses.Length;
					}
					if (Main.netMode == NetmodeID.SinglePlayer)
						DebugNet.Apply(player, mode, arg);
					else {
						ModPacket p = ArcaneNet.Start(ArcaneMessageType.DebugAction);
						p.Write((byte)mode);
						p.Write(arg);
						p.Send();
					}
					break;
				}
			}
			Main.NewText(Text("Done").Format(modeName), Color.LightSkyBlue);
		}

		private static int nextArcanum;

		/// <summary>The M2 arcana the "arcanum kit" mode cycles through: rite, the NPC whose signature the core must match, sigil.</summary>
		private static readonly (RiteKind kind, int npc, System.Func<Item> sigil)[] ArcanaKits = {
			(RiteKind.VeinChain, NPCID.EaterofWorldsHead, () => Sigil<Ritual.Arcana.VeinChain.VeinChainSigil>(Ritual.Arcana.VeinChain.VeinChainSigil.Perfect)),
			(RiteKind.Requiem, NPCID.SkeletronHead, () => Sigil<Ritual.Arcana.Requiem.RequiemSigil>(Ritual.Arcana.Requiem.RequiemSigil.Perfect)),
			(RiteKind.Hearth, NPCID.Deerclops, () => Sigil<Ritual.Arcana.Hearth.HearthSigil>(Ritual.Arcana.Hearth.HearthSigil.Perfect)),
			(RiteKind.BurstBasic, -1, () => Sigil<Ritual.Arcana.Burst.BurstSigil>(Ritual.Arcana.Burst.BurstSigil.Perfect)),
			(RiteKind.TrueSight, NPCID.BrainofCthulhu, () => Sigil<Ritual.Arcana.TrueSight.TrueSightSigil>(Ritual.Arcana.TrueSight.TrueSightSigil.Perfect)),
			(RiteKind.SleepCloud, NPCID.QueenBee, () => Sigil<Ritual.Arcana.SleepCloud.SleepCloudSigil>(Ritual.Arcana.SleepCloud.SleepCloudSigil.Perfect)),
			(RiteKind.CrimsonTide, Ritual.Arcana.CrimsonTide.CrimsonTideRite.SignatureNpc, null), // wards: no sigil item
			(RiteKind.BrokenPath, Ritual.Arcana.BrokenPath.BrokenPathRite.SignatureNpc, null),
		};

		private static Item Sigil<T>(SigilData data) where T : SigilItemBase
		{
			var item = new Item(ModContent.ItemType<T>());
			((T)item.ModItem).SetData(data);
			return item;
		}

		/// <summary>The held glyph book, else the first one in the inventory; null if none (M3 S1, mirrors GlyphAssemblySystem.FindBook).</summary>
		private static GlyphBook FindBook(Player player)
		{
			if (player.HeldItem?.ModItem is GlyphBook held)
				return held;
			for (int i = 0; i < 50; i++) {
				if (player.inventory[i].ModItem is GlyphBook b)
					return b;
			}
			return null;
		}

		/// <summary>
		/// M2-6: one arcanum per use. A finished sigil (Perfect data for this world's signature), and everything to build the
		/// rite: pedestals (both sides), chalk, candles, a core matching this world's signature, the offerings. All read from
		/// the registered recipe, so the kit stays right when a recipe changes.
		/// </summary>
		private static void GiveArcanaKit(Player player, Terraria.DataStructures.IEntitySource src)
		{
			var (kind, npc, sigil) = ArcanaKits[nextArcanum];
			nextArcanum = (nextArcanum + 1) % ArcanaKits.Length;
			RiteRecipe r = RiteRecipes.Get(kind);
			if (sigil != null)
				player.QuickSpawnItem(src, sigil());
			player.QuickSpawnItem(src, r.PedestalItem(), System.Math.Max(2, r.MinPerSide * 2));
			player.QuickSpawnItem(src, ModContent.ItemType<RiteCoreItem>());
			player.QuickSpawnItem(src, ModContent.ItemType<ChalkItem>(), System.Math.Max(10, r.MinChalk + 4));
			player.QuickSpawnItem(src, ModContent.ItemType<RiteCandleItem>(), 6);
			if (r.NeedsCore && Signatures.Get(npc) is Signature sig) {
				var item = new Item(ModContent.ItemType<ArcaneCrystal>());
				int b = sig.Aspects.Length > 1 ? sig.Aspects[1] : AspectRegistry.None;
				((ArcaneCrystal)item.ModItem).SetData(new CrystalData(sig.Aspects[0], b, 80, 3));
				player.QuickSpawnItem(src, item);
			}
			foreach ((int type, int stack) in r.Offerings())
				player.QuickSpawnItem(src, type, stack);
			Main.NewText(Text("ArcanaKitGiven").Format(RitualNet.RecipeName(r)), Color.LightSkyBlue);
		}

		/// <summary>M2-5: every M2 group's hand-test kit (docs/dev/m2/m2-5-integrate.md, hand tests).</summary>
		private static void GiveKitM2(Player player, Terraria.DataStructures.IEntitySource src)
		{
			void Give(int type, int stack = 1) => player.QuickSpawnItem(src, type, stack);
			void GiveCrystal(int a, int b, int tier)
			{
				var item = new Item(ModContent.ItemType<ArcaneCrystal>());
				((ArcaneCrystal)item.ModItem).SetData(new CrystalData(a, b, 80, tier));
				player.QuickSpawnItem(src, item);
			}
			int Herb(string name) => ModContent.Find<ModItem>("ArcaneResonance/" + name).Type;

			// A1 research
			Give(ModContent.ItemType<TrueNameBook>());
			Give(ModContent.ItemType<NoteFragment>(), 5);
			Give(ModContent.ItemType<ResearchDeskItem>());
			// B1 breeding
			Give(ModContent.ItemType<BrassCrucibleItem>());
			Give(ModContent.ItemType<MithrilCrucibleItem>()); // M3 R3: fuse hand-test (design 3.3)
			Give(ModContent.ItemType<EmptySoulJar>());
			Give(ModContent.ItemType<SoulSealUndead>());
			Give(ModContent.ItemType<SoulSealShatter>());
			Give(ModContent.ItemType<SoulSealBlood>());
			Give(ModContent.ItemType<SoulSealCommon>());
			Give(ModContent.ItemType<HeartyBroth>());
			Give(ModContent.ItemType<BloodWater>());
			Give(Herb("SmokedewSeeds"), 3);
			Give(Herb("Smokedew"), 3);
			foreach (string parent in new[] { "Windbell", "Snowpuff", "Sandthorn", "Vineheart" })
				Give(Herb(parent + "Seeds"), 3);
			Give(ModContent.ItemType<EmbermossItem>(), 5);
			Give(ModContent.ItemType<FrostfernItem>(), 5);
			Give(ModContent.ItemType<BloodmossItem>(), 5);
			Give(ItemID.CopperOre, 6);
			// B2 devices
			Give(ModContent.ItemType<Mana.ManaPoolItem>());
			Give(ModContent.ItemType<Mana.ManaBloomSeeds>(), 12);
			Give(ModContent.ItemType<Potions2.BrightEyeDraught>(), 3);
			Give(ModContent.ItemType<Potions2.OrderDraught>(), 3);
			Give(ModContent.ItemType<Potions2.HeartguardDraught>(), 3);
			Give(ItemID.WandofSparking);
			GiveCrystal(AspectRegistry.Fire, AspectRegistry.Order, 3);
			GiveCrystal(AspectRegistry.Water, AspectRegistry.Life, 3);
			// C1 purification (core, chalk below)
			Give(ModContent.ItemType<Ritual.Purify.PurifyPedestalItem>(), 2);
			Give(ModContent.ItemType<RiteCoreItem>());
			Give(ItemID.PurificationPowder, 20);
			Give(ItemID.Sunflower, 3);
			Give(ItemID.BottledWater, 3);
			// C2 ley lines and sky rites
			Give(ModContent.ItemType<World.DiviningRod>());
			Give(ModContent.ItemType<World.LeySightCharm>());
			Give(ModContent.ItemType<World.LeyStakeItem>(), 3);
			Give(ModContent.ItemType<Ritual.Weather.WindPedestalItem>(), 2);
			Give(ModContent.ItemType<Ritual.Weather.DuskPedestalItem>(), 2);
			Give(ModContent.ItemType<ChalkItem>(), 20); // C1 10 + C2 10
			Give(ItemID.Cobweb, 10);
			Give(ItemID.Torch, 10);
			Give(ItemID.FallenStar, 5);
			GiveCrystal(AspectRegistry.Order, AspectRegistry.None, 2);
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ItemID.DirtBlock)
				.AddCondition(ResearchConditions.DebugTools)
				.Register();
		}
	}

	/// <summary>Server side of the debugger's world actions.</summary>
	public sealed class DebugNet : ModSystem
	{
		public override void OnModLoad() =>
			ArcaneNet.Register(ArcaneMessageType.DebugAction, NetReceiver.Server, Handle);

		private static void Handle(BinaryReader r, int from)
		{
			var mode = (ArcaneDebugger.Mode)r.ReadByte();
			byte arg = r.ReadByte();
			if (from >= 0 && from < Main.maxPlayers && Main.player[from].active)
				Apply(Main.player[from], mode, arg);
		}

		/// <summary>
		/// The Wall of Flesh 75 tiles behind the player (opposite to where they face), so it walks the way they look: into the
		/// abyss band they built ahead (M2-4). Outside the underworld it falls back to vanilla, which refuses there.
		/// </summary>
		private static void SpawnWallBehind(Player player)
		{
			if (player.Center.Y / 16f < Main.maxTilesY - 200 || NPC.AnyNPCs(NPCID.WallofFlesh)) {
				NPC.SpawnWOF(player.Center);
				return;
			}
			int x = (int)(player.Center.X - player.direction * 75 * 16);
			int y = (int)player.Center.Y;
			int idx = NPC.NewNPC(new Terraria.DataStructures.EntitySource_BossSpawn(player), x, y, NPCID.WallofFlesh);
			if (idx < Main.maxNPCs && Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.SyncNPC, number: idx);
		}

		/// <summary>Server / single player. Uses the server's view of the player's position, never a client value.</summary>
		internal static void Apply(Player player, ArcaneDebugger.Mode mode, byte arg = 0)
		{
			if (!ArcaneServerConfig.Instance.DebugTools)
				return;
			if ((int)mode >= ArcaneDebugger.BuiltInModes) {
				ArcaneDebugger.RunRegistered((int)mode - ArcaneDebugger.BuiltInModes, player);
				return;
			}
			switch (mode) {
				case ArcaneDebugger.Mode.Aura600: {
					Point c = AuraGrid.CellOfWorld(player.Center);
					AuraSystem.SetAura(c.X, c.Y, 600);
					break;
				}
				case ArcaneDebugger.Mode.Aura100: {
					Point c = AuraGrid.CellOfWorld(player.Center);
					AuraSystem.SetAura(c.X, c.Y, 100);
					break;
				}
				case ArcaneDebugger.Mode.Dissonance400: {
					Point c = AuraGrid.CellOfWorld(player.Center);
					AuraSystem.AddDissonance(c.X, c.Y, 400);
					break;
				}
				case ArcaneDebugger.Mode.Night:
					Main.dayTime = !Main.dayTime;
					Main.time = 0;
					if (Main.netMode == NetmodeID.Server)
						NetMessage.SendData(MessageID.WorldData);
					break;
				case ArcaneDebugger.Mode.Rain:
					if (Main.raining)
						Main.StopRain();
					else
						Main.StartRain();
					Main.SyncRain();
					break;
				case ArcaneDebugger.Mode.MoonPhase:
					// Toggle full moon (0) / new moon (4).
					Main.moonPhase = Main.moonPhase == 0 ? 4 : 0;
					if (Main.netMode == NetmodeID.Server)
						NetMessage.SendData(MessageID.WorldData);
					break;
				case ArcaneDebugger.Mode.SummonBoss: {
					int type = ArcaneDebugger.TestBosses[arg % ArcaneDebugger.TestBosses.Length];
					if (type == NPCID.WallofFlesh)
						SpawnWallBehind(player);
					else
						NPC.SpawnOnPlayer(player.whoAmI, type);
					break;
				}
				case ArcaneDebugger.Mode.PlaceNode: {
					// A node just above the player's head (R1 needs one in the underworld).
					int x = (int)(player.Center.X / 16f), y = (int)(player.Top.Y / 16f) - 3;
					Point c = AuraGrid.CellOfTile(x, y);
					byte tendency = AuraSystem.GetTendency(c.X, c.Y);
					World.AuraNodeSystem.AddNode(x, y, tendency, 250);
					break;
				}
				case ArcaneDebugger.Mode.RebindStagesAll:
					NPC.downedBoss3 = true;
					Main.hardMode = true;
					NPC.downedMechBoss1 = NPC.downedMechBoss2 = NPC.downedMechBoss3 = true;
					NPC.downedPlantBoss = true;
					// M3 R3: the rites now also need their research note (RiteRecipe.Research), so unlock the matching
					// ones here too, otherwise this mode would stop working after flipping only the world flags.
					player.Arcane().Unlock(M3cResearchIds.NoteRebindIron);
					player.Arcane().Unlock(M3cResearchIds.NoteRebindCopper);
					player.Arcane().Unlock(M3cResearchIds.NoteRebindMercury);
					player.Arcane().Unlock(M3cResearchIds.NoteRebindSilver);
					if (Main.netMode == NetmodeID.Server)
						NetMessage.SendData(MessageID.WorldData);
					break;
			}
		}
	}
}
