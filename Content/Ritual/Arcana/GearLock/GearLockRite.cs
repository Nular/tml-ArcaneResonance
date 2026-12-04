using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual.Arcana.VeinChain;
using ArcaneResonance.Content.Ritual.Counters;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.GearLock
{
	/// <summary>Texts of this arcanum: Mods.ArcaneResonance.M3ArcanaGearLock.* from Localization/*_Mods.ArcaneResonance.M3ArcanaGearLock.hjson (F1Text style).</summary>
	public static class GearText
	{
		public static LocalizedText Get(string key, string fallback) =>
			ModContent.GetInstance<ArcaneResonance>().GetLocalization("M3ArcanaGearLock." + key, () => fallback);
	}

	/// <summary>齿轮卡锁 counter on one of Skeletron Prime's arms. Put on by the server (SigilSystem.TryApplyCounter, K2 picks the arm); vanilla syncs NPC buffs.</summary>
	public sealed class GearLockDebuff : ModBuff
	{
		public override string LocalizationCategory => "M3ArcanaGearLock.Buffs";

		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = true;
			Main.buffNoSave[Type] = true;
		}
	}

	/// <summary>
	/// 齿轮卡锁 (chosen-design 5.3, Skeletron Prime; round3-plan 3.1 T4-a). Everything registers here:
	///   diagram part  锁链桩 (<see cref="ChainStakeTile"/>, the seal form's pedestal, read only), 2 per side, 8 chalk marks (double ring), and a wire run
	///                 from a stake on the left to a stake on the right (<see cref="WiredAcross"/>);
	///   core          <see cref="CoreOk"/>: matches Prime's signature in 2 aspects (律·土 by default);
	///   offerings     10 cogs, 5 soul of fright, 30 wire;
	///   time / site   night / the wire run; 50 s build. A wrong time or site makes a 残印. The wire is looked at again every 60 ticks while
	///                 the rite runs (<see cref="WireWatch"/>): once it was there and is cut, the rite fails as if the imbalance reached level 3;
	///   output        <see cref="GearLockSigil"/>;
	///   signature     Skeletron Prime (127, the mother): 律 fixed + 土 or 风 (per world, random pool of 2), seal form, 20 s.
	///   counter       K1 links the four arms to Prime as singlePart; K2 lets the cast pick the arm nearest to the cursor and only that arm
	///                 gets the buff (CounterKit.Slow on 128..131: the AI waits half the time, so an attack comes about every 2x as late).
	///
	/// Basis (decompiled tML 1.4.4.9 Terraria.NPC, docs/dev/m3/t4-a.md section 1):
	///   SkeletronPrime 127 has aiStyle 32. On its first AI tick (ai[0] 0 -> 1, netMode != 1) it spawns the arms with
	///   NewNPC(GetSpawnSourceForNPCFromNPCAI(), ..., 128 / 129 / 130 / 131, whoAmI) = PrimeCannon, PrimeSaw, PrimeVice, PrimeLaser,
	///   each with ai[1] = Prime's whoAmI. GetSpawnSourceForNPCFromNPCAI() is GetSource_FromAI() = EntitySource_Parent(Prime).
	///   The arms have aiStyle 35 (cannon), 33 (saw), 34 (vice) and 36 (laser) and no realLife, so CounterLinks.SpawnedBy is the test.
	///   They are not boss NPCs (boss is only set on 127, so BossFight.Counts is false for them).
	/// </summary>
	public sealed class GearLockRite : ModSystem
	{
		public const string ArcanumId = "C.M3r.GearLock";
		public const int CounterTicks = 20 * 60;
		public const int BuildTicks = 50 * 60;
		/// <summary>Movement of the locked arm while it is not held (CounterKit.Slow), and how long its AI waits in each 180 ticks: half of the time.</summary>
		public const float ArmMove = 0.75f;
		public const int ArmPause = 90;

		/// <summary>Random part of the signature (chosen-design 4.6): the second aspect is 土 or 风 in this world.</summary>
		private static readonly int[] Pool = { AspectRegistry.Earth, AspectRegistry.Air };

		public static readonly int[] Arms = { NPCID.PrimeCannon, NPCID.PrimeSaw, NPCID.PrimeVice, NPCID.PrimeLaser };

		public override void OnModLoad()
		{
			ResearchIds.RegisterM2(ArcanumId);
			RiteRecipes.Register(new RiteRecipe {
				Kind = RiteKind.GearLock,
				Key = "GearLock",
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
				Offerings = () => new (int, int)[] { (ItemID.Cog, 10), (ItemID.SoulofFright, 5), (ItemID.Wire, 30) },
				Time = () => !Main.dayTime,
				Site = te => WiredAcross(te.Position.X, te.Position.Y),
				DurationTicks = BuildTicks,
				Aspect = AspectRegistry.Order,
				Complete = Complete,
			});

			int buff = ModContent.BuffType<GearLockDebuff>();
			Signatures.Register(NPCID.SkeletronPrime, new Signature(
				new[] { AspectRegistry.Order, AspectRegistry.Earth }, RiteForm.Seal, buff, CounterTicks,
				Mod.GetLocalization("M3ArcanaGearLock.Ritual.CounterLine", () => "One cog jams - and the whole arm stops!"), Pool));

			// K1 + K2: the counter goes on the one arm the cursor was nearest to, not on Prime and not on the other arms.
			CounterLinks.Register(NPCID.SkeletronPrime, Arms, CounterLinks.SpawnedBy, singlePart: true);
			foreach (int arm in Arms)
				CounterKit.Slow(arm, buff, ArmMove, ArmPause);

			// Discovery (chosen-design 5.3): scanning the mechanical skull, or Prime itself, reads the fixed aspect (律).
			if (!ResearchData.BossClues.ContainsKey(NPCID.SkeletronPrime))
				ResearchData.AddBossClue(NPCID.SkeletronPrime, AspectRegistry.Order);
			if (!ResearchData.ItemClues.ContainsKey(ItemID.MechanicalSkull))
				ResearchData.AddItemClue(ItemID.MechanicalSkull, NPCID.SkeletronPrime, -1);
			if (!ResearchData.Npcs.ContainsKey(NPCID.SkeletronPrime))
				ResearchData.AddNpcPoints(NPCID.SkeletronPrime, (AspectRegistry.Order, 3), (AspectRegistry.Earth, 1));
			// The research: hangs on A1's "Second Circles" note, which also opens the seal diagram this rite is drawn with.
			ResearchData.RegisterUnlock(A1ResearchIds.NoteCircles, ArcanumId);

			Mod.GetLocalization("Ritual.Recipes.GearLock.Name", () => "Gear Lock");
			Mod.GetLocalization("Ritual.Recipes.GearLock.Success", () => "The cogs bite and hold. A sigil of the gear lock settles in your hands.");
			Mod.GetLocalization("Research.Names." + ArcanumId.Replace('.', '_'), () => "Arcanum: Gear Lock");
			Mod.GetLocalization("M3ArcanaGearLock.Ritual.WireCut", () => "The wire is cut - the gears spin free, and the lock comes undone!");
		}

		public static bool CoreOk(CrystalData core) =>
			Signatures.Get(NPCID.SkeletronPrime) is Signature sig && Signatures.Match(sig, new SigilData(core, RiteForm.Seal, false)) >= 2;

		// ---------- the wire ----------

		/// <summary>Search box for the wire (tiles): the diagram's own box plus a margin, a few rows more than the stakes' rows (a wire may sag below them).</summary>
		private const int WireMarginX = 2, WireRowsUp = 6, WireRowsDown = 8;

		/// <summary>
		/// "阵两侧基座之间有电线相连": a left stake and a right stake of the diagram are joined by one run of wire of one colour (wire of one colour
		/// carries a signal by orthogonal neighbours; a junction box or a switch in the run does not matter). A stake counts when wire lies on
		/// its two tiles or on a tile next to them. Server / single player and every client may call it (tiles are synced); it only reads.
		/// At most 31 x 15 tiles per colour, so the 60-tick re-scan in <see cref="WireWatch"/> is cheap.
		/// </summary>
		public static bool WiredAcross(int left, int top)
		{
			List<Point> stakes = RiteDiagram.ScanParts(left, top)[RitePartKind.ChainStake];
			var leftStakes = new List<Point>();
			var rightStakes = new List<Point>();
			foreach (Point p in stakes)
				(p.X <= left ? leftStakes : rightStakes).Add(p);
			if (leftStakes.Count == 0 || rightStakes.Count == 0)
				return false;
			int x0 = left - RiteDiagram.SearchHalfWidth - WireMarginX, x1 = left + 1 + RiteDiagram.SearchHalfWidth + WireMarginX;
			int y0 = top - WireRowsUp, y1 = top + WireRowsDown;
			for (int colour = 0; colour < 4; colour++)
				if (Connected(colour, x0, x1, y0, y1, leftStakes, rightStakes))
					return true;
			return false;
		}

		private static bool HasWire(int x, int y, int colour)
		{
			if (!WorldGen.InWorld(x, y))
				return false;
			Tile t = Main.tile[x, y];
			return colour switch { 0 => t.RedWire, 1 => t.BlueWire, 2 => t.GreenWire, _ => t.YellowWire };
		}

		private static bool Connected(int colour, int x0, int x1, int y0, int y1, List<Point> from, List<Point> to)
		{
			var goal = new HashSet<Point>();
			foreach (Point s in to)
				AddAround(s, goal);
			var seen = new HashSet<Point>();
			var queue = new Queue<Point>();
			var start = new HashSet<Point>();
			foreach (Point s in from)
				AddAround(s, start);
			foreach (Point p in start) {
				if (HasWire(p.X, p.Y, colour) && seen.Add(p))
					queue.Enqueue(p);
			}
			while (queue.Count > 0) {
				Point p = queue.Dequeue();
				if (goal.Contains(p))
					return true;
				for (int d = 0; d < 4; d++) {
					var n = new Point(p.X + (d == 0 ? 1 : d == 1 ? -1 : 0), p.Y + (d == 2 ? 1 : d == 3 ? -1 : 0));
					if (n.X < x0 || n.X > x1 || n.Y < y0 || n.Y > y1 || !HasWire(n.X, n.Y, colour) || !seen.Add(n))
						continue;
					queue.Enqueue(n);
				}
			}
			return false;
		}

		/// <summary>The stake's two tiles (top tile and the one below) and the ring of tiles around them.</summary>
		private static void AddAround(Point top, HashSet<Point> into)
		{
			for (int x = top.X - 1; x <= top.X + 1; x++)
				for (int y = top.Y - 1; y <= top.Y + 2; y++)
					into.Add(new Point(x, y));
		}

		private static void Complete(RiteCoreTE te, Player starter, bool residual)
		{
			if (starter != null && starter.active) {
				var item = new Item(ModContent.ItemType<GearLockSigil>());
				((GearLockSigil)item.ModItem).SetData(new SigilData(te.Core, RiteForm.Seal, residual));
				starter.QuickSpawnItem(starter.GetSource_Misc("ArcaneRite"), item);
				te.Core = default;
			}
		}
	}

	/// <summary>
	/// 电线地利 while the rite builds (round3-plan 3.1, the gear lock's "难点"): <see cref="RiteRecipe.Site"/> is only looked at when the rite starts, so this
	/// system looks at the wire again every 60 ticks for every running gear lock rite (server / single player). A rite that began with the wire
	/// in place and then lost it is put on imbalance level 3 (<see cref="RiteCoreTE.MaxImbalance"/>); the core's own Update then ends it as a failed
	/// rite (half of the offerings back, the core kept, extra discord in the cell). A rite that began without the wire is a 残印 run already and is left alone.
	/// shortcut: the per-core "had a wire" flag is not saved; a world saved and loaded mid-rite does not resume the rite anyway (RiteCoreTE keeps no run over a load).
	/// </summary>
	public sealed class WireWatch : ModSystem
	{
		public const int CheckEvery = 60;

		/// <summary>Tile entity id -> the wire was there at the last look.</summary>
		private static readonly Dictionary<int, bool> had = new();
		private static readonly List<int> stale = new();

		public override void ClearWorld() => had.Clear();

		public override void PostUpdateWorld()
		{
			if (Main.netMode == NetmodeID.MultiplayerClient || Main.GameUpdateCount % CheckEvery != 0)
				return;
			stale.Clear();
			foreach (int id in had.Keys)
				stale.Add(id);
			foreach (RiteCoreTE te in RiteCoreTE.All) {
				if (!te.Running || te.Recipe != RiteKind.GearLock)
					continue;
				stale.Remove(te.ID);
				bool wired = GearLockRite.WiredAcross(te.Position.X, te.Position.Y);
				if (!had.TryGetValue(te.ID, out bool before)) {
					had[te.ID] = wired; // first look: the state the rite started with
					continue;
				}
				if (before && !wired && te.Imbalance < RiteCoreTE.MaxImbalance) {
					te.Imbalance = RiteCoreTE.MaxImbalance;
					te.Sync();
					RitualNet.BroadcastResult(te, RiteResult.Imbalance);
					var text = NetworkText.FromKey("Mods.ArcaneResonance.M3ArcanaGearLock.Ritual.WireCut");
					if (Main.netMode == NetmodeID.Server)
						Terraria.Chat.ChatHelper.BroadcastChatMessage(text, new Color(255, 200, 110));
					else
						Main.NewText(text.ToString(), new Color(255, 200, 110));
				}
				had[te.ID] = wired;
			}
			foreach (int id in stale)
				had.Remove(id);
		}

		public override void Unload() => had.Clear();
	}

	/// <summary>
	/// 齿轮卡锁 sigil. Base effect = a gear-lock rune thrown toward the cursor (<see cref="GearLockRuneProj"/>): the first enemy it hits is held.
	/// Use rules, codex record and save live in <see cref="SigilItemBase"/>.
	/// </summary>
	public sealed class GearLockSigil : SigilItemBase
	{
		/// <summary>What the debugger hands out and a perfect rite makes in this world: a core matching Prime's signature, seal form.</summary>
		public static SigilData Perfect =>
			new(ArcanaAspects.PerfectCore(NPCID.SkeletronPrime, AspectRegistry.Order, AspectRegistry.Earth), RiteForm.Seal, false);

		public override string LocalizationCategory => "M3ArcanaGearLock.Items";

		protected override string ArcanumId => GearLockRite.ArcanumId;

		public override void SetStaticDefaults()
		{
			GearText.Get("Items.GearLockSigil.CoreLine", "Core: {0}");
			GearText.Get("Items.GearLockSigil.ResidualLine", "Residual sigil: no counter effect");
		}

		public override void SetDefaults()
		{
			base.SetDefaults();
			Item.damage = 24;
			Item.knockBack = 0f;
			Item.shoot = ModContent.ProjectileType<GearLockRuneProj>();
			Item.shootSpeed = GearLockRuneProj.Speed;
			Item.UseSound = SoundID.Item8;
		}

		protected override void SpawnBase(Player player, EntitySource_ItemUse_WithAmmo source, int type, int damage, float knockback)
		{
			Vector2 dir = (Main.MouseWorld - player.Center).SafeNormalize(Vector2.UnitX * player.direction);
			Projectile.NewProjectile(source, player.Center, dir * GearLockRuneProj.Speed, type, damage, knockback, player.whoAmI);
		}

		public override void ModifyTooltips(List<TooltipLine> tooltips)
		{
			if (Data.Core.IsEmpty)
				return;
			tooltips.Add(new TooltipLine(Mod, "SigilCore", GearText.Get("Items.GearLockSigil.CoreLine", "Core: {0}").Format(Data.Core.AspectText)) { OverrideColor = Data.Core.Color });
			if (Data.Residual)
				tooltips.Add(new TooltipLine(Mod, "SigilResidual", GearText.Get("Items.GearLockSigil.ResidualLine", "Residual sigil: no counter effect").Value) { OverrideColor = Color.Gray });
		}
	}
}
