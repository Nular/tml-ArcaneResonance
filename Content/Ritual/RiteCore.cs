using System;
using System.Collections.Generic;
using System.IO;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Common.Save;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.World;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.ObjectData;

namespace ArcaneResonance.Content.Ritual
{
	/// <summary>Sent over the network; append only.</summary>
	public enum RiteResult : byte
	{
		Success,
		Residual,
		Failed,
		Cancelled,
		Imbalance,
		/// <summary>An imbalance event was handled in time.</summary>
		Steadied,
		WardFull,
		Cooldown,
		NoMeteor,
		NodeBlocked,
		Refused,
	}

	/// <summary>失衡事件 (chosen-design 4.4). Sent over the network; append only.</summary>
	public enum RiteEventKind : byte
	{
		None,
		/// <summary>A pedestal flashes red: right-click it within 10 s (20 mana).</summary>
		Pedestal,
		/// <summary>Two discord wisps appear: kill them within 12 s.</summary>
		Mobs,
		/// <summary>A corner of the circle is marked, then flares after 1.5 s: be out of it.</summary>
		Flare,
	}

	/// <summary>
	/// 阵心 tile entity. Build progress, instability and imbalance events run only on the server / single player (chosen-design 4.4 / 4.8).
	///   start:     daily batches and calling lamps leave the cell untouched. Other rites drain 100 aura from the cell and adds 20 + 20 x instability dissonance (it heals over time, AuraFlow);
	///   every 15 s with no event running: chance = min(90%, instability x 20%) to start an imbalance event;
	///   an event not handled in time = +1 imbalance level; 3 levels = failure
	///     (half the offerings back, core kept, +150 dissonance in the cell; nothing is destroyed);
	///   the starter must stay within 30 tiles, else progress (and event timers) pause;
	///   success: the recipe's result (a sigil, or rain); a residual run when time or site is missed.
	/// Save: a rite in progress is not resumed. Its offerings are kept in the save and dropped at the core on the next load.
	/// </summary>
	public sealed class RiteCoreTE : ModTileEntity
	{
		/// <summary>v3 added the work slot. v4 stores the original bill for interrupted rites.</summary>
		public const int SaveVersion = 4;
		public const int ImbalanceRollTicks = 15 * 60;
		public const int MaxImbalance = 3;
		public const int StartDrain = 100;
		public const int FailDissonance = 150;

		/// <summary>Dissonance a finished rite (not purification) adds to its cell [estimate, hand-test].</summary>
		public const int CompleteDissonance = 40;
		public const int PedestalEventTicks = 10 * 60;
		public const int MobEventTicks = 12 * 60;
		public const int FlareWarnTicks = 90;
		public const float FlareRadius = 40f;
		public const int TendMana = 20;

		public CrystalData Core;
		/// <summary>M3 S3 (design 5.6.2): the item a Craft recipe works on (a book to rebind...). Never null; empty = air.</summary>
		public Item Work = new();
		public bool Running;
		public RiteKind Recipe;
		public int Progress;
		public int Instability;
		public int Imbalance;
		public int Starter = -1;
		public bool Residual;

		public RiteEventKind EventKind;
		public int EventTimer;
		/// <summary>Pedestal event: the pedestal's top tile. Flare event: the flare centre tile.</summary>
		public int EventX, EventY;

		/// <summary>Server only: the wisps of a Mobs event.</summary>
		private readonly List<int> eventMobs = new();

		internal uint SlotRevision;
		private RiteBill paid;
		// Network copies can display the server's receipt but never own a refundable bill.
		private (int type, int stack)[] receivedOfferings = Array.Empty<(int, int)>();
		internal IReadOnlyList<(int type, int stack)> Offerings => Running ? paid?.Items ?? receivedOfferings : Array.Empty<(int, int)>();
		internal bool BillMatches((int type, int stack)[] costs) => paid != null && System.Linq.Enumerable.SequenceEqual(paid.Items, costs);
		internal bool PendingRefund => !Running && paid != null;

		public Vector2 Center => new(Position.X * 16 + 16, Position.Y * 16 + 16);

		public RiteRecipe RecipeDef => RiteRecipes.Get(Recipe);

		private const int SyncInterval = 30;
		private uint receivedAt;

		// Between progress packets animate at most one interval, never predicting completion.
		internal int VisibleProgress => Running && Main.netMode == NetmodeID.MultiplayerClient
			? Math.Min(Progress + (int)Math.Min(Main.GameUpdateCount - receivedAt, SyncInterval), RecipeDef.DurationTicks - 1)
			: Progress;

		public float ProgressFraction => VisibleProgress / (float)RecipeDef.DurationTicks;

		public Vector2 EventWorld => new(EventX * 16 + 8, EventY * 16 + 8);

		public override bool IsTileValidForEntity(int x, int y)
		{
			Tile t = Main.tile[x, y];
			return t.HasTile && t.TileType == ModContent.TileType<RiteCoreTile>() && t.TileFrameX == 0 && t.TileFrameY == 0;
		}

		/// <summary>Client and server: the running rite whose current event of this kind sits at tile (x, y).</summary>
		public static RiteCoreTE FindEventAt(RiteEventKind kind, int x, int y)
		{
			foreach (RiteCoreTE r in All)
				if (r.Running && r.EventKind == kind && r.EventX == x && r.EventY == y)
					return r;
			return null;
		}

		// ---------- list of rite cores (M1 review 5.5) ----------

		private static readonly List<RiteCoreTE> all = new();
		private static int cachedCount = -1;
		private static uint cachedTick;
		private const int RescanTicks = 60;

		/// <summary>
		/// Every rite core in the world, so per-frame code does not walk all of TileEntity.ByID (item frames, mannequins...).
		/// Rebuilt when the number of tile entities changes, and at least once a second. Between rebuilds
		/// TileEntitySharing replaces the instance under the same ID. Follow it on the very next frame.
		/// </summary>
		public static List<RiteCoreTE> All
		{
			get {
				if (TileEntity.ByID.Count != cachedCount || Main.GameUpdateCount - cachedTick >= RescanTicks) {
					all.Clear();
					foreach (TileEntity te in TileEntity.ByID.Values)
						if (te is RiteCoreTE r)
							all.Add(r);
					cachedCount = TileEntity.ByID.Count;
					cachedTick = Main.GameUpdateCount;
				}
				else {
					for (int i = all.Count - 1; i >= 0; i--) {
						if (!TileEntity.ByID.TryGetValue(all[i].ID, out var live) || live is not RiteCoreTE current)
							all.RemoveAt(i);
						else if (current != all[i])
							all[i] = current;
					}
				}
				return all;
			}
		}

		/// <summary>Drops the cache (world unload, a core killed).</summary>
		internal static void ForgetAll()
		{
			all.Clear();
			cachedCount = -1;
		}

		/// <summary>Server / single player.</summary>
		internal void Begin(int starter, RiteCheck check, RiteBill bill)
		{
			SlotRevision++;
			paid = bill;
			Running = true;
			Recipe = check.EffectiveKind;
			Progress = 0;
			Imbalance = 0;
			Instability = check.Instability;
			Residual = check.Residual;
			Starter = starter;
			ClearEvent();
			if (RecipeDef.DisturbsAura) {
				Point cell = AuraGrid.CellOfTile(Position.X, Position.Y);
				if (AuraSystem.DrainEnabled)
					AuraSystem.AddAura(cell.X, cell.Y, -StartDrain);
				AuraSystem.AddDissonance(cell.X, cell.Y, 20 + 20 * Instability);
			}
			Sync();
		}

		public override void Update()
		{
			if (PendingRefund) {
				Refund(null, TakeBill(), 1f);
				ReturnWork(null);
				SlotRevision++;
				Sync();
			}
			if (!Running)
				return;
			Player p = Starter >= 0 && Starter < Main.maxPlayers ? Main.player[Starter] : null;
			if (p == null || !p.active) {
				Finish(RiteResult.Cancelled);
				return;
			}
			if (p.dead || p.Distance(Center) > RiteDiagram.StayRange)
				return; // paused

			Progress++;
			bool changed = UpdateEvent();
			if (EventKind == RiteEventKind.None && CanRollEvent(Progress, RecipeDef.DurationTicks)
				&& Main.rand.NextFloat() < Math.Min(0.9f, Instability * 0.2f)) {
				StartEvent();
				changed = true;
			}
			if (Imbalance >= MaxImbalance) {
				Finish(RiteResult.Failed);
				return;
			}
			if (Progress >= RecipeDef.DurationTicks) {
				Finish(Residual ? RiteResult.Residual : RiteResult.Success);
				return;
			}
			if (changed || Progress % SyncInterval == 0)
				Sync();
		}

		// ---------- imbalance events (server / single player) ----------

		internal static bool CanRollEvent(int elapsed, int duration) =>
			elapsed % ImbalanceRollTicks == 0 && duration - elapsed >= FlareWarnTicks;

		private void StartEvent()
		{
			RiteCheck check = RiteDiagram.Evaluate(this, Main.player[Starter]);
			int remaining = RecipeDef.DurationTicks - Progress;
			var kinds = new List<RiteEventKind> { RiteEventKind.Flare };
			if (remaining >= MobEventTicks)
				kinds.Add(RiteEventKind.Mobs);
			if (remaining >= PedestalEventTicks && check.Pedestals.Count > 0)
				kinds.Add(RiteEventKind.Pedestal);
			EventKind = kinds[Main.rand.Next(kinds.Count)];
			switch (EventKind) {
				case RiteEventKind.Pedestal: {
					Point ped = check.Pedestals[Main.rand.Next(check.Pedestals.Count)];
					EventX = ped.X;
					EventY = ped.Y;
					EventTimer = PedestalEventTicks;
					break;
				}
				case RiteEventKind.Mobs: {
					eventMobs.Clear();
					int type = ModContent.NPCType<DiscordWisp>();
					var src = new EntitySource_TileEntity(this);
					for (int side = -1; side <= 1; side += 2) {
						int n = NPC.NewNPC(src, (int)Center.X + side * 9 * 16, (int)Center.Y - 4 * 16, type);
						if (n < Main.maxNPCs) {
							eventMobs.Add(n);
							if (Main.netMode == NetmodeID.Server)
								NetMessage.SendData(MessageID.SyncNPC, -1, -1, null, n);
						}
					}
					EventX = Position.X;
					EventY = Position.Y;
					EventTimer = MobEventTicks;
					break;
				}
				case RiteEventKind.Flare:
					EventX = Position.X + 1 + Main.rand.Next(-10, 11);
					EventY = Position.Y + 1;
					EventTimer = FlareWarnTicks;
					break;
			}
		}

		/// <summary>Ticks the running event. Returns true when its state changed (needs a sync).</summary>
		private bool UpdateEvent()
		{
			if (EventKind == RiteEventKind.None)
				return false;
			EventTimer--;
			switch (EventKind) {
				case RiteEventKind.Pedestal:
					if (EventTimer <= 0) {
						EventMissed();
						return true;
					}
					break;
				case RiteEventKind.Mobs: {
					int type = ModContent.NPCType<DiscordWisp>();
					eventMobs.RemoveAll(n => !Main.npc[n].active || Main.npc[n].type != type);
					if (eventMobs.Count == 0) {
						EventHandled();
						return true;
					}
					if (EventTimer <= 0) {
						eventMobs.Clear(); // the wisps stay; they just no longer count
						EventMissed();
						return true;
					}
					break;
				}
				case RiteEventKind.Flare:
					if (EventTimer <= 0) {
						Vector2 at = EventWorld;
						Projectile.NewProjectile(new EntitySource_TileEntity(this), at, Vector2.Zero,
							ModContent.ProjectileType<RiteFlareProj>(), RiteFlareProj.Damage, 0f, Main.myPlayer);
						bool caught = false;
						foreach (Player pl in Main.ActivePlayers)
							caught |= !pl.dead && pl.Hitbox.Distance(at) < FlareRadius;
						if (caught)
							EventMissed();
						else
							EventHandled();
						return true;
					}
					break;
			}
			return false;
		}

		private void EventMissed()
		{
			Imbalance++;
			ClearEvent();
			RitualNet.BroadcastResult(this, RiteResult.Imbalance);
		}

		private void EventHandled()
		{
			ClearEvent();
			RitualNet.BroadcastResult(this, RiteResult.Steadied);
		}

		private void ClearEvent()
		{
			EventKind = RiteEventKind.None;
			EventTimer = 0;
			eventMobs.Clear();
		}

		/// <summary>Server / single player: someone paid mana at the flashing pedestal.</summary>
		public void Tend()
		{
			if (EventKind != RiteEventKind.Pedestal)
				return;
			EventHandled();
			Sync();
		}

		// ---------- end ----------

		internal readonly record struct Settlement(RiteResult Result, RiteBill Refund, float Fraction, int Pollution);

		/// <summary>Consume the pending transaction exactly once. Only a delivered effect earns completion pollution.</summary>
		internal Settlement? Settle(RiteRecipe recipe, Player p, RiteResult result)
		{
			if (!Running)
				return null;
			if (result is RiteResult.Success or RiteResult.Residual) {
				if (recipe.Output == RiteOutput.Craft) {
					if (!FinishCraft(recipe, p, result == RiteResult.Residual))
						result = RiteResult.Refused;
				}
				else
					result = recipe.Resolve(this, p, result == RiteResult.Residual);
			}

			Running = false;
			RiteBill bill = TakeBill();
			if (result is RiteResult.Success or RiteResult.Residual) {
				bool quiet = !recipe.DisturbsAura || recipe.Kind is RiteKind.Purify or RiteKind.GroveAltar;
				return new Settlement(result, null, 0f, quiet ? 0 : CompleteDissonance);
			}
			bool failed = result == RiteResult.Failed;
			return new Settlement(result, bill, failed ? Craft.CoreTraits.FailRefundFraction(Core) : 1f, failed ? FailDissonance : 0);
		}

		private void Finish(RiteResult result)
		{
			Player p = Starter >= 0 && Starter < Main.maxPlayers ? Main.player[Starter] : null;
			if (p?.active != true)
				p = null;
			if (Settle(RecipeDef, p, result) is not Settlement outcome)
				return;
			if (outcome.Refund != null) {
				Refund(p, outcome.Refund, outcome.Fraction);
				ReturnWork(p);
			}
			if (outcome.Result == RiteResult.Failed) {
				Point cell = AuraGrid.CellOfTile(Position.X, Position.Y);
				AuraSystem.AddDissonance(cell.X, cell.Y, outcome.Pollution);
			}
			else if (outcome.Pollution > 0)
				Dissonance.Pollute(Center, DissonanceSource.Rite, outcome.Pollution);

			Progress = 0;
			Starter = -1;
			ClearEvent();
			RitualNet.BroadcastResult(this, outcome.Result);
			Sync();
		}

		/// <summary>M3 S3 (design 5.6.3 step 6): the common plumbing for every Output == Craft recipe.</summary>
		private bool FinishCraft(RiteRecipe recipe, Player p, bool residual)
		{
			Item[] produced = recipe.Produce?.Invoke(this, p, residual) ?? Array.Empty<Item>();
			if (!Array.Exists(produced, item => item != null && !item.IsAir))
				return false;
			var src = new EntitySource_TileEntity(this);
			foreach (Item item in produced) {
				if (item != null && !item.IsAir)
					Item.NewItem(src, Center, item.Clone());
			}
			Work = new Item();
			if (recipe.ReturnCore && !Core.IsEmpty && p != null) {
				RiteDiagram.GiveCrystal(p, Core);
				Core = default;
			}
			return true;
		}

		/// <summary>M3 S3 (design 5.6.4): gives the work item back unchanged, to the starter if present, else dropped at the core.</summary>
		private void ReturnWork(Player p)
		{
			if (Work.IsAir)
				return;
			if (p != null && p.active)
				p.QuickSpawnItem(p.GetSource_Misc("ArcaneRiteWork"), Work.Clone());
			else
				Item.NewItem(new EntitySource_TileEntity(this), Center, Work.Clone());
			Work = new Item();
		}

		/// <summary>Detach the bill before issuing anything, including on kill or immediate re-save.</summary>
		internal RiteBill TakeBill()
		{
			var bill = paid;
			paid = null;
			return bill;
		}

		private void Refund(Player player, RiteBill bill, float fraction)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			if (bill == null)
				return;
			if (player != null)
				bill.Refund(fraction, (type, n) => player.QuickSpawnItem(player.GetSource_Misc("ArcaneRiteRefund"), type, n));
			else
				bill.Refund(fraction, (type, n) => Item.NewItem(new EntitySource_TileEntity(this), Center, type, n));
		}

		public void Sync()
		{
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.TileEntitySharing, -1, -1, null, ID, Position.X, Position.Y);
		}

		public override void OnKill()
		{
			ForgetAll();
			// Breaking the core gives the crystal back (server / single player drops it in the world).
			if (Main.netMode == NetmodeID.MultiplayerClient) {
				Running = false;
				return;
			}
			if (!Core.IsEmpty) {
				var item = new Item(ModContent.ItemType<ArcaneCrystal>());
				((ArcaneCrystal)item.ModItem).SetData(Core);
				Item.NewItem(new EntitySource_TileBreak(Position.X, Position.Y), Center, item);
			}
			if (!Work.IsAir) // M3 S3: the work item is never destroyed, even when the core itself is broken
				Item.NewItem(new EntitySource_TileBreak(Position.X, Position.Y), Center, Work.Clone());
			Refund(null, TakeBill(), Running ? 0.5f : 1f);
		}

		public override void SaveData(TagCompound tag)
		{
			ArcaneSave.Write(tag, "data", SaveVersion, t => {
				t["core"] = Core.Save();
				if (!Work.IsAir)
					t["work"] = ItemIO.Save(Work);
				if (paid != null) {
					t["pending"] = (byte)Recipe;
					t["paid"] = paid.Save();
				}
			});
		}

		public override void LoadData(TagCompound tag)
		{
			ArcaneSave.Read(tag, "data", SaveVersion, t => {
				Core = CrystalData.Load(t.GetCompound("core"));
				Work = t.ContainsKey("work") ? ItemIO.Load(t.GetCompound("work")) : new Item();
				LoadBill(t);
			}, migrate: (t, from) => from >= 1);
		}

		internal void LoadBill(TagCompound t)
		{
			paid = null;
			if (!t.ContainsKey("pending"))
				return;
			Recipe = (RiteKind)t.GetByte("pending");
			if (t.ContainsKey("paid"))
				paid = RiteBill.Load(t.GetList<TagCompound>("paid"));
			else if (t.GetInt(ArcaneSave.VersionKey) < 4 && RiteRecipes.IsKnown(Recipe))
				paid = new RiteBill(RecipeDef.Offerings());
		}

		public override void NetSend(BinaryWriter writer)
		{
			writer.Write(SlotRevision);
			Core.Write(writer);
			ItemIO.Send(Work, writer, writeStack: true);
			writer.Write(Running);
			writer.Write((byte)Recipe);
			writer.Write((ushort)Math.Clamp(Progress, 0, ushort.MaxValue));
			writer.Write((byte)Imbalance);
			writer.Write((byte)Math.Clamp(Instability, 0, 255));
			writer.Write(Residual);
			writer.Write((short)Starter);
			writer.Write((byte)EventKind);
			writer.Write((ushort)Math.Clamp(EventTimer, 0, ushort.MaxValue));
			writer.Write((short)EventX);
			writer.Write((short)EventY);
			if (Running) {
				var stacks = Offerings;
				writer.Write(checked((byte)stacks.Count)); // One kind per occupied inventory slot at most.
				for (int i = 0; i < stacks.Count; i++) {
					writer.Write7BitEncodedInt(stacks[i].type);
					writer.Write7BitEncodedInt(stacks[i].stack);
				}
			}
		}

		public override void NetReceive(BinaryReader reader)
		{
			SlotRevision = reader.ReadUInt32();
			Core = CrystalData.Read(reader);
			Work = ItemIO.Receive(reader, readStack: true);
			Running = reader.ReadBoolean();
			Recipe = RiteRecipes.Sanitize(reader.ReadByte());
			Progress = reader.ReadUInt16();
			Imbalance = reader.ReadByte();
			Instability = reader.ReadByte();
			Residual = reader.ReadBoolean();
			Starter = reader.ReadInt16();
			byte ev = reader.ReadByte();
			EventKind = ev <= (byte)RiteEventKind.Flare ? (RiteEventKind)ev : RiteEventKind.None;
			EventTimer = reader.ReadUInt16();
			EventX = reader.ReadInt16();
			EventY = reader.ReadInt16();
			receivedAt = Main.GameUpdateCount;
			int count = Running ? reader.ReadByte() : 0;
			receivedOfferings = count == 0 ? Array.Empty<(int, int)>() : new (int, int)[count];
			for (int i = 0; i < count; i++)
				receivedOfferings[i] = (reader.Read7BitEncodedInt(), reader.Read7BitEncodedInt());
		}
	}

	/// <summary>
	/// 阵心 (2x2). Right-click: holding a crystal and the core is empty = set it as the rite core;
	/// otherwise preview, then right-click again to confirm. Shift + right-click = take the crystal back.
	/// </summary>
	public sealed class RiteCoreTile : ModTile
	{
		public override void SetStaticDefaults()
		{
			Main.tileFrameImportant[Type] = true;
			Main.tileNoAttach[Type] = true;
			Main.tileLavaDeath[Type] = false;
			Main.tileLighted[Type] = true;
			TileObjectData.newTile.CopyFrom(TileObjectData.Style2x2);
			TileObjectData.newTile.Origin = new Point16(0, 1);
			TileObjectData.newTile.CoordinateHeights = new[] { 16, 16 };
			TileObjectData.newTile.HookPostPlaceMyPlayer = ModContent.GetInstance<RiteCoreTE>().Generic_HookPostPlaceMyPlayer;
			TileObjectData.addTile(Type);
			AddMapEntry(new Color(255, 200, 110), CreateMapEntryName());
			DustType = DustID.Stone;
		}

		public static RiteCoreTE Find(int i, int j)
		{
			Point16 tl = TileObjectData.TopLeft(i, j);
			return TileEntity.ByPosition.TryGetValue(tl, out TileEntity te) ? te as RiteCoreTE : null;
		}

		public override void KillMultiTile(int i, int j, int frameX, int frameY)
		{
			ModContent.GetInstance<RiteCoreTE>().Kill(i, j);
		}

		public override bool RightClick(int i, int j)
		{
			RiteCoreTE te = Find(i, j);
			if (te != null)
				RitualNet.ClientInteract(te, Main.LocalPlayer);
			return true;
		}

		/// <summary>F6: see CrucibleTileBase.MouseOverFar. A crystal on the cursor must reach RightClick, not the ground.</summary>
		public override void MouseOverFar(int i, int j)
		{
			if (!Main.mouseItem.IsAir)
				Main.LocalPlayer.noThrow = 2;
		}

		public override void MouseOver(int i, int j)
		{
			Player player = Main.LocalPlayer;
			if (!Main.mouseItem.IsAir)
				player.noThrow = 2;
			player.cursorItemIconEnabled = true;
			player.cursorItemIconID = ModContent.ItemType<RiteCoreItem>();
			Common.HoverLine.Remember();
			RiteCoreTE te = Find(i, j);
			if (te == null)
				return;
			string core = te.Core.IsEmpty ? "-" : te.Core.AspectText;
			player.cursorItemIconText = te.Running ? $"{core} {(int)(te.ProgressFraction * 100)}% {new string('!', te.Imbalance)}" : core;
		}

		public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
		{
			RiteCoreTE te = Find(i, j);
			if (te == null || te.Core.IsEmpty && !te.Running)
				return;
			Color col = te.Core.IsEmpty ? Common.Aspects.AspectRegistry.Get(te.RecipeDef.Aspect).Color : te.Core.Color;
			Vector3 c = col.ToVector3() * (te.Running ? 0.8f : 0.3f);
			r = c.X;
			g = c.Y;
			b = c.Z;
		}
	}

	public sealed class RiteCoreItem : ModItem
	{
		// Rain Calling teaches the rite core itself. It needs neither an arcanum diagram nor a crystal.
		internal static readonly string[] ResearchOptions = {
			ResearchIds.RiteRain, ResearchIds.DiagramMirror, ResearchIds.DiagramDomain, ResearchIds.DiagramAnchor,
			Arcana.VeinChain.R4aResearchIds.DiagramSeal, Arcana.Burst.BurstResearchIds.DiagramBurst,
		};

		public override void SetDefaults()
		{
			Item.DefaultToPlaceableTile(ModContent.TileType<RiteCoreTile>());
			Item.width = 32;
			Item.height = 32;
			Item.rare = ItemRarityID.Blue;
			Item.value = Item.sellPrice(silver: 50);
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ItemID.StoneBlock, 20)
				.AddIngredient(ItemID.FallenStar, 2)
				.AddTile(TileID.Anvils)
				.AddCondition(ResearchConditions.UnlockedAny(ResearchOptions))
				.Register();
		}
	}
}
