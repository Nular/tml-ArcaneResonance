using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Content.Ritual.Arcana.VeinChain;
using ArcaneResonance.Content.Ritual.Counters;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.Requiem
{
	/// <summary>
	/// 安魂钟 (chosen-design 5.3, Skeletron; plan.md 5 batch 1). Everything registers here (plan.md 2.1):
	///   diagram part  锁链桩 (<see cref="ChainStakeTile"/>, registered by <see cref="VeinChainRite"/>), 2 per side (双环), 6 chalk;
	///                 脉锁链 uses the same stake: CoreOk (生 vs 虚), Time (dusk vs new moon) and Site (dungeon vs corruption)
	///                 tell them apart in RiteDiagram.PickRecipe (M2-5b);
	///   core          must contain 生 (Life, the signature's fixed aspect), else only a residual sigil;
	///   offerings     bone x50, healing potion x3 (vanilla);
	///   time          dusk: 18:00 - 21:00 (day time >= 48600 or night time &lt; 5400);
	///   site          within 80 tiles across / 50 up-down of the dungeon entrance, and 4 rite candles (M1 稳定烛台) in 2 mirrored pairs;
	///   signature     Skeletron head (NPCID 35): 生 fixed + 1 from {律, 虚, 风} (default 生·律), seal form, 15 s;
	///   counter       hands swing 40% less often (<see cref="SkeletronHandCounter"/>, boss-specific) and take +10%
	///                 (CounterKit.Mark on SkeletronHand; the head's debuff is copied to its hands by <see cref="RequiemHandSync"/>).
	/// </summary>
	public sealed class RequiemRite : ModSystem
	{
		public const int CounterTicks = 15 * 60;
		public const float HandDamageTaken = 0.10f;
		public const int DungeonRangeX = 80;
		public const int DungeonRangeY = 50;
		public const int CandlePairsNeeded = 2;
		public const double DuskStartDay = 48600; // 18:00 (day starts 4:30, 13.5 h)
		public const double DuskEndNight = 5400;  // 21:00 (night starts 19:30, 1.5 h)

		public static bool IsDusk() => Main.dayTime ? Main.time >= DuskStartDay : Main.time < DuskEndNight;

		public override void OnModLoad()
		{
			RiteRecipes.Register(new RiteRecipe {
				Kind = RiteKind.Requiem,
				Key = "Requiem",
				Research = new[] { R4aResearchIds.DiagramSeal, R4aResearchIds.ArcanumRequiem },
				Form = RiteForm.Seal,
				PedestalTile = ModContent.TileType<ChainStakeTile>,
				Part = RitePartKind.ChainStake,
				PedestalItem = ModContent.ItemType<ChainStakeItem>,
				MinPerSide = 2,
				MinChalk = 6,
				NeedsCore = true,
				CoreOk = core => ArcanaAspects.HasBase(core, AspectRegistry.Life),
				ResidualAllowed = true,
				Output = RiteOutput.Sigil,
				Offerings = () => new (int, int)[] { (ItemID.Bone, 50), (ItemID.HealingPotion, 3) },
				Time = IsDusk,
				Site = te => NearDungeon(te.Position.X, te.Position.Y) && MirroredCandlePairs(te.Position.X, te.Position.Y) >= CandlePairsNeeded,
				DurationTicks = 40 * 60,
				Aspect = AspectRegistry.Life,
				Complete = Complete,
			});

			int buff = ModContent.BuffType<RequiemDebuff>();
			Signatures.Register(NPCID.SkeletronHead, new Signature(
				new[] { AspectRegistry.Life, AspectRegistry.Order }, RiteForm.Seal, buff, CounterTicks,
				Mod.GetLocalization("Ritual.Requiem.CounterLine", () => "The requiem tolls - rest, restless hands!"),
				new[] { AspectRegistry.Order, AspectRegistry.Void, AspectRegistry.Air }));
			CounterKit.Mark(NPCID.SkeletronHand, buff, HandDamageTaken);

			Mod.GetLocalization("Ritual.Recipes.Requiem.Name", () => "Requiem Bell");
			Mod.GetLocalization("Ritual.Recipes.Requiem.Success", () => "The bell is cast. A Requiem Bell sigil appears.");
		}

		public static bool NearDungeon(int x, int y) =>
			Math.Abs(x - Main.dungeonX) <= DungeonRangeX && Math.Abs(y - Main.dungeonY) <= DungeonRangeY;

		/// <summary>Rite candles in the core's diagram box that have a mirror partner (RiteDiagram's mirror rule), counted in pairs.</summary>
		public static int MirroredCandlePairs(int left, int top)
		{
			List<Point> candles = RiteDiagram.ScanParts(left, top)[RitePartKind.Candle];
			var set = new HashSet<Point>(candles);
			int pairs = 0;
			foreach (Point p in candles)
				if (p.X <= left && set.Contains(new Point(2 * left + 1 - p.X, p.Y)))
					pairs++;
			return pairs;
		}

		private static void Complete(RiteCoreTE te, Player starter, bool residual)
		{
			if (starter != null && starter.active) {
				var item = new Item(ModContent.ItemType<RequiemSigil>());
				((RequiemSigil)item.ModItem).SetData(new SigilData(te.Core, RiteForm.Seal, residual));
				starter.QuickSpawnItem(starter.GetSource_Misc("ArcaneRite"), item);
				te.Core = default;
			}
		}
	}

	/// <summary>安魂 counter on Skeletron. The server puts it on the head (SigilSystem.TryApplyCounter); <see cref="RequiemHandSync"/> copies it to the hands.</summary>
	public sealed class RequiemDebuff : ModBuff
	{
		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = true;
			Main.buffNoSave[Type] = true;
		}
	}

	/// <summary>
	/// Server / single player: while Skeletron's head has the counter, each of its hands (ai[1] = head index, read only)
	/// gets the debuff with the head's time left, so CounterKit's Mark rule on SkeletronHand applies (+10% taken) and every
	/// side's <see cref="SkeletronHandCounter"/> sees it. Checked every 10 ticks, only hands missing it are sent (AddBuff syncs).
	/// </summary>
	public sealed class RequiemHandSync : ModSystem
	{
		public override void PostUpdateNPCs()
		{
			if (Main.netMode == NetmodeID.MultiplayerClient || Main.GameUpdateCount % 10 != 0)
				return;
			int buff = ModContent.BuffType<RequiemDebuff>();
			foreach (NPC hand in Main.ActiveNPCs) {
				if (hand.type != NPCID.SkeletronHand || hand.HasBuff(buff))
					continue;
				int h = (int)hand.ai[1];
				if (h < 0 || h >= Main.maxNPCs)
					continue;
				NPC head = Main.npc[h];
				int idx = head.active && head.type == NPCID.SkeletronHead ? head.FindBuffIndex(buff) : -1;
				if (idx >= 0)
					hand.AddBuff(buff, head.buffTime[idx]);
			}
		}
	}

	/// <summary>
	/// The hand-swing part of the counter, checked against the 1.4.4.9 Skeletron hand AI (aiStyle 12, decompiled NPC.AI):
	///   while the head is in its normal phase (head ai[1] == 0) a hand idles in ai[2] == 0 (or 3, after a slam) and counts
	///   ai[3] += 1 per tick (+0.5 more in expert); at 300 it starts a swing (ai[2] 0 -> 1 slam, 3 -> 4 sweep) and sets netUpdate.
	///   Every side runs this count; the server's sync corrects the clients.
	/// Effect while the hand has the debuff: in that idle state, PreAI skips 0.4 of every 1.4 ticks, so the count runs at
	/// 1 / 1.4 speed and the time between swings is 40% longer (300 -> 420 ticks; expert 200 -> 280). A skipped tick only
	/// lets the hand coast on its velocity for one frame (never a stop over 2 s). ai[] is only read, never written.
	/// Swings already started, the spin phase and daytime rage are not touched.
	/// Look: a pale gold halo and a life rune over each slowed hand, drawn before the hand (so it is never covered).
	/// </summary>
	public sealed class SkeletronHandCounter : GlobalNPC
	{
		public const float ExtraInterval = 0.4f;

		public override bool InstancePerEntity => true;

		public override bool AppliesToEntity(NPC npc, bool lateInstantiation) => npc.type == NPCID.SkeletronHand;

		private float skip;

		private static int Buff => ModContent.BuffType<RequiemDebuff>();

		/// <summary>The hand is in the idle phase where vanilla counts toward its next swing.</summary>
		public static bool Counting(NPC hand)
		{
			int h = (int)hand.ai[1];
			if (h < 0 || h >= Main.maxNPCs || !Main.npc[h].active || Main.npc[h].type != NPCID.SkeletronHead)
				return false;
			return (hand.ai[2] == 0f || hand.ai[2] == 3f) && Main.npc[h].ai[1] == 0f;
		}

		public override bool PreAI(NPC npc)
		{
			if (!npc.HasBuff(Buff) || !Counting(npc)) {
				skip = 0f;
				return true;
			}
			skip += ExtraInterval / (1f + ExtraInterval);
			if (skip >= 1f) {
				skip -= 1f;
				return false;
			}
			return true;
		}

		public override bool PreDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			if (!npc.HasBuff(Buff) || FxTextures.Glow == null)
				return true;
			float time = Main.GlobalTimeWrappedHourly;
			float k = FxSafety.MaxGlowOnEnemy * 0.5f;
			Color life = AspectRegistry.Get(AspectRegistry.Life).Color;
			Color gold = Color.Lerp(life, new Color(255, 230, 160), 0.6f);
			float pulse = 0.7f + 0.3f * MathF.Sin(time * 3f + npc.whoAmI);
			Vector2 c = npc.Center - screenPos;
			spriteBatch.Draw(FxTextures.Glow, c, null, FxColor.Glow(gold, k * 0.6f * pulse), 0f, FxTextures.Glow.Size() / 2f,
				npc.width / (float)FxTextures.Glow.Width * 2.2f, SpriteEffects.None, 0f);
			if (FxTextures.Runes != null)
				spriteBatch.Draw(FxTextures.Runes, c - new Vector2(0f, npc.height * 0.7f), FxTextures.RuneFrame(4), FxColor.Glow(gold, k * pulse), 0f,
					new Vector2(FxTextures.RuneSize / 2f), 1f + 0.1f * MathF.Sin(time * 5f), SpriteEffects.None, 0f);
			return true;
		}
	}

	/// <summary>Look of the counter on the head: a ghostly bell outline ringing over the skull, drawn before the head.</summary>
	public sealed class SkeletronHeadCounterLook : GlobalNPC
	{
		public override bool AppliesToEntity(NPC npc, bool lateInstantiation) => npc.type == NPCID.SkeletronHead;

		public override bool PreDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			if (!npc.HasBuff(ModContent.BuffType<RequiemDebuff>()) || FxTextures.Runes == null)
				return true;
			float time = Main.GlobalTimeWrappedHourly;
			float k = FxSafety.MaxGlowOnEnemy * 0.5f;
			Color gold = Color.Lerp(AspectRegistry.Get(AspectRegistry.Life).Color, new Color(255, 230, 160), 0.6f);
			int bells = FxQuality.Particles(4); // M5 E: the ring follows the effect tier (High = 4)
			for (int s = 0; s < bells; s++) {
				float a = time * 1.2f + MathHelper.TwoPi * s / bells;
				Vector2 p = npc.Center + new Vector2(MathF.Cos(a) * npc.width * 0.8f, MathF.Sin(a) * npc.height * 0.35f - npc.height * 0.55f) - screenPos;
				spriteBatch.Draw(FxTextures.Runes, p, FxTextures.RuneFrame(4 + s % 3), FxColor.Glow(gold, k * (0.6f + 0.4f * MathF.Sin(time * 4f + s))), 0f,
					new Vector2(FxTextures.RuneSize / 2f), 0.9f, SpriteEffects.None, 0f);
			}
			return true;
		}
	}
}
