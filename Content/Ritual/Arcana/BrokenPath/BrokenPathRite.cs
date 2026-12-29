using ArcaneResonance.Common.Data;
using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Potions2;
using ArcaneResonance.Content.Ritual.Arcana.VeinChain;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.BrokenPath
{
	/// <summary>断途立石: a 1x2 standing stone, the pedestal of the 断途石圈 seal-form diagram (counts as a chain stake part).</summary>
	public sealed class BrokenPathStoneTile : PedestalTileBase
	{
		protected override Color MapColor => new(140, 135, 125);

		protected override int ItemType => ModContent.ItemType<BrokenPathStoneItem>();
	}

	public sealed class BrokenPathStoneItem : ModItem
	{
		public override void SetDefaults()
		{
			Item.DefaultToPlaceableTile(ModContent.TileType<BrokenPathStoneTile>());
			Item.width = 16;
			Item.height = 30;
			Item.maxStack = Item.CommonMaxStack;
			Item.value = Item.sellPrice(silver: 5);
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ItemID.StoneBlock, 15)
				.AddIngredient(ItemID.IronBar, 1)
				.AddTile(TileID.WorkBenches)
				.AddCondition(ResearchConditions.Unlocked(BrokenPathRite.ArcanumId))
				.Register();
		}
	}

	/// <summary>断途石圈 counter mark on Goblin Sorcerers. Put on by the server; vanilla syncs NPC buffs.</summary>
	public sealed class BrokenPathDebuff : ModBuff
	{
		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = true;
			Main.buffNoSave[Type] = true;
		}
	}

	/// <summary>
	/// 断途石圈 (chosen-design 5.2 / 5.4, goblin army ward; plan.md 5 batch 2). Everything registers here (plan.md 2.1):
	///   diagram   断途立石 (registered as a chain stake part, the seal form) at least 2 per side, 8 chalk marks (double ring);
	///   core      must match the goblin army signature (2+ aspects, rolled per world); any other core makes a residual ward;
	///   offerings stone x100, tattered cloth x5, Order Draught x1 (B2);
	///   time/site day / surface; 40 s build;
	///   output    a ward: waits until the goblin army is on and a goblin comes within 80 tiles, then is active 180 s;
	///   general   casters (aiStyle 8) inside the stone ring (25 tiles) cannot teleport;
	///   counter   the first Goblin Sorcerer within 80 tiles asks SigilSystem.TryApplyCounter (Ward); when it lands, every
	///             sorcerer within 80 tiles is marked for the rest of the counter (no teleport anywhere), and goblin army kills
	///             inside the ring count +30% toward the invasion (<see cref="BrokenPathGlobalNPC"/>).
	/// Signature: registered on the Goblin Sorcerer only (one type, one per-world roll).
	/// </summary>
	public sealed class BrokenPathRite : ModSystem
	{
		public const string ArcanumId = "C.M2r.BrokenPath";
		public const int RangeTiles = 80;
		public const int RingTiles = 25;
		public const int EffectTicks = 180 * 60;
		public const int CounterTicks = 20 * 60;
		public const float ProgressBonus = 0.30f;
		public const int SignatureNpc = NPCID.GoblinSorcerer;
		private const int SpreadEvery = 20;

		public static readonly Color Stone = new(200, 190, 160);
		public static readonly Color Order = new(255, 220, 130);

		private sealed class WindowState
		{
			public bool Asked;
			public uint End;
		}

		private static readonly Dictionary<Point, WindowState> windows = new();
		/// <summary>Server: fraction of an invasion slot carried between kills.</summary>
		private static float progressCarry;

		public static int Buff => ModContent.BuffType<BrokenPathDebuff>();

		public static Vector2 Floor(WardData w) => new(w.Core.X * 16 + 16f, w.Core.Y * 16 + 32f);

		public static bool CoreOk(CrystalData core) => ArcanaAspects.HasBase(core, AspectRegistry.Order);

		public override void OnModLoad()
		{
			ResearchIds.RegisterM2(ArcanumId);
			RiteParts.RegisterPart(ModContent.TileType<BrokenPathStoneTile>, RitePartKind.ChainStake, topRowOnly: true);
			RiteRecipes.Register(new RiteRecipe {
				Kind = RiteKind.BrokenPath,
				Key = "BrokenPath",
				Research = new[] { VeinChain.R4aResearchIds.DiagramSeal, ArcanumId }, // seal diagram shared with R4a (M2-6)
				Form = RiteForm.Seal,
				PedestalTile = ModContent.TileType<BrokenPathStoneTile>,
				Part = RitePartKind.ChainStake,
				PedestalItem = ModContent.ItemType<BrokenPathStoneItem>,
				MinPerSide = 2,
				MinChalk = 8,
				NeedsCore = true,
				CoreOk = CoreOk,
				ResidualAllowed = true,
				Output = RiteOutput.Ward,
				Offerings = () => new (int, int)[] { (ItemID.StoneBlock, 100), (ItemID.TatteredCloth, 5), (ModContent.ItemType<OrderDraught>(), 1) },
				Time = () => Main.dayTime,
				Site = te => te.Position.Y < Main.worldSurface,
				DurationTicks = 40 * 60,
				Aspect = AspectRegistry.Order,
				TryComplete = Complete,
			});
			Signatures.Register(SignatureNpc, new Signature(
				new[] { AspectRegistry.Order, AspectRegistry.Earth }, RiteForm.Seal, ModContent.BuffType<BrokenPathDebuff>(), CounterTicks,
				Mod.GetLocalization("Ritual.BrokenPath.CounterLine", () => "The ground holds - no more blinking away!"),
				new[] { AspectRegistry.Earth, AspectRegistry.Air, AspectRegistry.Water, AspectRegistry.Fire }));
			WardSystem.RegisterKind(RiteKind.BrokenPath, OnTrigger, WhileActive, Triggers);
			Mod.GetLocalization("Ritual.Recipes.BrokenPath.Name", () => "Broken Path Ring");
			Mod.GetLocalization("Ritual.Recipes.BrokenPath.Success", () => "The stone ring is set. It waits for the goblins.");
			Mod.GetLocalization("Ritual.BrokenPath.Triggered", () => "The stone ring rises: the ground is locked!");
		}

		public override void ClearWorld()
		{
			windows.Clear();
			progressCarry = 0f;
		}

		public override void Unload() => windows.Clear();

		private static RiteResult Complete(RiteCoreTE te, Player starter, bool residual)
		{
			var ward = new WardData {
				Kind = RiteKind.BrokenPath,
				Core = new Point(te.Position.X, te.Position.Y),
				Band = new Rectangle(te.Position.X - RangeTiles, te.Position.Y - RangeTiles, RangeTiles * 2 + 2, RangeTiles * 2 + 2),
				CoreCrystal = te.Core,
				Form = RiteForm.Seal,
				Residual = residual,
				EffectTicks = EffectTicks,
				Owner = starter?.whoAmI ?? -1,
			};
			return WardSystem.TryPlace(te, ward);
		}

		public static bool InRadius(WardData w, Vector2 world, int tiles) =>
			Vector2.DistanceSquared(Floor(w), world) <= tiles * 16f * tiles * 16f;

		public static bool GoblinArmyOn => Main.invasionType == InvasionID.GoblinArmy;

		private static bool Triggers(WardData w, NPC npc) =>
			GoblinArmyOn && npc.active && NPCID.Sets.BelongsToInvasionGoblinArmy[npc.type] && InRadius(w, npc.Center, RangeTiles);

		private static void OnTrigger(WardData w, NPC npc)
		{
			windows[w.Core] = new WindowState();
			var text = NetworkText.FromKey("Mods.ArcaneResonance.Ritual.BrokenPath.Triggered");
			if (Main.netMode == NetmodeID.Server)
				Terraria.Chat.ChatHelper.BroadcastChatMessage(text, Order);
			else
				Main.NewText(text.ToString(), Order);
		}

		/// <summary>Server only: ask for the counter once (first sorcerer in range), then mark sorcerers in range every 20 ticks.</summary>
		private static void WhileActive(WardData w)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			if (!windows.TryGetValue(w.Core, out WindowState st)) {
				st = new WindowState();
				windows[w.Core] = st;
			}
			uint now = Main.GameUpdateCount;
			if (!st.Asked) {
				foreach (NPC npc in Main.ActiveNPCs) {
					if (npc.type != SignatureNpc || !InRadius(w, npc.Center, RangeTiles))
						continue;
					st.Asked = true;
					if (SigilSystem.TryApplyCounter(npc, w.AsSigil, w.Owner, CounterSource.Ward)) {
						int idx = npc.FindBuffIndex(Buff);
						st.End = now + (uint)(idx >= 0 ? npc.buffTime[idx] : 0);
					}
					break;
				}
			}
			if (st.End <= now || now % SpreadEvery != 0)
				return;
			int left = (int)(st.End - now);
			foreach (NPC npc in Main.ActiveNPCs)
				if (npc.type == SignatureNpc && !npc.HasBuff(Buff) && InRadius(w, npc.Center, RangeTiles))
					npc.AddBuff(Buff, left);
		}

		/// <summary>Server: the counter window of a ward whose ring holds this point is open.</summary>
		public static bool InOpenWindow(Vector2 world)
		{
			uint now = Main.GameUpdateCount;
			foreach (WardData w in WardSystem.All) {
				if (w.Kind != RiteKind.BrokenPath || w.ActiveTicks <= 0 || !InRadius(w, world, RingTiles))
					continue;
				if (windows.TryGetValue(w.Core, out WindowState st) && st.End > now)
					return true;
			}
			return false;
		}

		/// <summary>Every side: an active stone ring holds this point (the general effect: no teleport inside).</summary>
		public static bool InActiveRing(Vector2 world)
		{
			foreach (WardData w in WardSystem.All)
				if (w.Kind == RiteKind.BrokenPath && w.ActiveTicks > 0 && InRadius(w, world, RingTiles))
					return true;
			return false;
		}

		/// <summary>
		/// Server: a goblin army kill inside an open ring. Vanilla (NPC.checkDead, 1.4.4.9) runs NPCLoot (and with it OnKill)
		/// before it takes NPCID.Sets.InvasionSlotCount from Main.invasionSize, reports and sends the progress; so taking the
		/// extra 30% here is reported and synced by vanilla's own message right after.
		/// </summary>
		internal static void AddProgress(NPC npc)
		{
			int slots = NPCID.Sets.InvasionSlotCount[npc.type];
			if (slots <= 0 || Main.invasionSize <= 0)
				return;
			progressCarry += slots * ProgressBonus;
			int whole = (int)progressCarry;
			if (whole <= 0)
				return;
			progressCarry -= whole;
			Main.invasionSize = Math.Max(0, Main.invasionSize - whole);
		}
	}

	/// <summary>
	/// Teleport block and the progress bonus, checked against the 1.4.4.9 NPC.AI aiStyle 8 (decompiled; Goblin Sorcerer = 29):
	///   ai[0] counts up every tick; at 650 the server (netMode != 1) picks a spot near the target with
	///   AI_AttemptToFindTeleportSpot, writes it to ai[2] / ai[3], sets ai[1] = 20 and netUpdate. On the next AI tick, on every
	///   side that has ai[2] and ai[3] non-zero, vanilla plays the teleport dust and sound, sets position from ai[2] / ai[3],
	///   zeroes velocity and clears ai[2] / ai[3]. There is no teleport projectile.
	/// Block (no ai[] written): PreAI notes "a teleport is pending" (ai[2] and ai[3] non-zero, read only) and the position;
	/// PostAI puts the position back when the NPC is marked or stands in an active ring. Every side runs the same rule from
	/// synced data (ai[] from the server's netUpdate, buffs, ward list), so each side undoes the same jump; the server also
	/// sets netUpdate so a client that missed it is pulled back. The sorcerer keeps its timer and its chaos ball cast.
	/// </summary>
	public sealed class BrokenPathGlobalNPC : GlobalNPC
	{
		public override bool InstancePerEntity => true;

		// aiStyle is only set by SetDefaults, so ask after it (lateInstantiation).
		public override bool AppliesToEntity(NPC npc, bool lateInstantiation) =>
			lateInstantiation && (npc.aiStyle == NPCAIStyleID.Caster || NPCID.Sets.BelongsToInvasionGoblinArmy[npc.type]);

		private bool pending;
		private Vector2 before;

		/// <summary>Client FX hook: a blocked jump this tick, from where to where.</summary>
		public static event Action<NPC, Vector2> Blocked;

		public override bool PreAI(NPC npc)
		{
			pending = npc.aiStyle == NPCAIStyleID.Caster && npc.ai[2] != 0f && npc.ai[3] != 0f;
			before = npc.position;
			return true;
		}

		public override void PostAI(NPC npc)
		{
			if (!pending)
				return;
			pending = false;
			if (npc.position == before)
				return; // another mod stopped the AI, or the jump did not happen
			bool marked = npc.HasBuff(BrokenPathRite.Buff);
			if (!marked && !BrokenPathRite.InActiveRing(before + npc.Size / 2f) && !BrokenPathRite.InActiveRing(npc.Center))
				return;
			Vector2 target = npc.Center;
			npc.position = before;
			npc.oldPosition = before;
			npc.velocity = Vector2.Zero;
			if (Main.netMode == NetmodeID.Server)
				npc.netUpdate = true;
			if (!Main.dedServ)
				Blocked?.Invoke(npc, target);
		}

		public override void OnKill(NPC npc)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient || !BrokenPathRite.GoblinArmyOn || !NPCID.Sets.BelongsToInvasionGoblinArmy[npc.type])
				return;
			if (BrokenPathRite.InOpenWindow(npc.Center))
				BrokenPathRite.AddProgress(npc);
		}

		public override void Unload() => Blocked = null;
	}
}
