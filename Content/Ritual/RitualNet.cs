using System.IO;
using System.Linq;
using ArcaneResonance.Common;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Net;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Codex;
using ArcaneResonance.Content.Glyphs;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Visitors;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual
{
	/// <summary>
	/// Rite core interaction. The client handles its own inventory (vanilla style) and sends a request;
	/// the server re-checks everything, applies it, and refunds what it rejects. Single player calls the
	/// server functions directly, so both paths run the same code.
	/// </summary>
	public sealed class RitualNet : ModSystem
	{
		private static readonly RiteConfirmation confirmation = new();
		private static RiteKind? lastOffering;

		public override void ClearWorld() => confirmation.Clear();

		public override void OnModLoad()
		{
			ArcaneNet.Register(RitualMsg.InsertCore, NetReceiver.Server, (r, from) => {
				int x = r.ReadInt16(), y = r.ReadInt16();
				CrystalData data = CrystalData.Read(r);
				ServerInsert(from, x, y, data, r.ReadByte());
			});
			ArcaneNet.Register(RitualMsg.TakeCore, NetReceiver.Server, (r, from) => ServerTake(from, r.ReadInt16(), r.ReadInt16()));
			ArcaneNet.Register(RitualMsg.StartRequest, NetReceiver.Server, (r, from) => {
				int x = r.ReadInt16(), y = r.ReadInt16();
				byte ticket = r.ReadByte();
				ServerStart(from, x, y, ticket, (RiteKind)r.ReadByte(), r.ReadBytes(RitePlan.StampSize));
			});
			ArcaneNet.Register(RitualMsg.StartRejected, NetReceiver.Client, (r, from) => {
				var reason = (RiteBlock)r.ReadByte();
				ShowBlock(reason, null, new RiteCheck { EffectiveKind = (RiteKind)r.ReadByte() });
			});
			ArcaneNet.Register(RitualMsg.RiteResult, NetReceiver.Client, (r, from) => {
				int x = r.ReadInt16(), y = r.ReadInt16();
				var result = (RiteResult)r.ReadByte();
				RiteKind kind = RiteRecipes.Sanitize(r.ReadByte());
				ShowResult(x, y, result, kind);
			});
			ArcaneNet.Register(RitualMsg.TendPedestal, NetReceiver.Server, (r, from) => ServerTend(from, r.ReadInt16(), r.ReadInt16()));
			// M3 S3 (design 5.6.3): the Craft rites' work slot. Ids live in Common.Net.ArcaneMessageType (core range), not
			// RitualMsg, because RitualMsg's own sub-range (128-136) has no room left before C1's DiscordMsg at 137.
			ArcaneNet.Register(Common.Net.ArcaneMessageType.RiteWorkInsert, NetReceiver.Server, (r, from) => {
				int x = r.ReadInt16(), y = r.ReadInt16();
				Item item = Terraria.ModLoader.IO.ItemIO.Receive(r, readStack: true);
				byte ticket = r.ReadByte();
				ServerInsertWork(from, x, y, item, ticket);
			});
			ArcaneNet.Register(Common.Net.ArcaneMessageType.RiteWorkTake, NetReceiver.Server, (r, from) => ServerTakeWork(from, r.ReadInt16(), r.ReadInt16()));
		}

		public override void Unload()
		{
			confirmation.Clear();
			RiteRecipes.Unload();
			RiteParts.Unload();
		}

		private static Mod ModRef => ModContent.GetInstance<ArcaneResonance>();

		/// <summary>Mods.ArcaneResonance.Ritual.{key}; english is the default written to the hjson if the key is missing.</summary>
		internal static LocalizedText Text(string key, string english = null) =>
			english == null ? ModRef.GetLocalization($"Ritual.{key}") : ModRef.GetLocalization($"Ritual.{key}", () => english);

		internal static string RecipeName(RiteRecipe r) => Text($"Recipes.{r.Key}.Name", r.Key).Value;

		// ---------- client ----------

		public static void ClientInteract(RiteCoreTE te, Player player)
		{
			int x = te.Position.X, y = te.Position.Y;
			Item held = HeldItems.Real(player); // F1: the cursor item itself when one is on the cursor (HeldItem is a clone then)

			if (Main.keyState.PressingShift()) {
				confirmation.Clear();
				if (te.Running)
					return;
				// M3 S3: take the work item back first (it is usually the personal one, a half-rebound book);
				// Shift + right-click on an empty cursor takes the core only once Work is already empty.
				if (!te.Work.IsAir) {
					Send(Common.Net.ArcaneMessageType.RiteWorkTake, x, y, null, () => ServerTakeWork(player.whoAmI, x, y));
					return;
				}
				if (te.Core.IsEmpty)
					return;
				Send(RitualMsg.TakeCore, x, y, null, () => ServerTake(player.whoAmI, x, y));
				return;
			}

			if (!te.Running && te.Core.IsEmpty && held.ModItem is ArcaneCrystal crystal && !crystal.Data.IsEmpty) {
				confirmation.Clear();
				CrystalData data = crystal.Data;
				Item paid = held.Clone();
				paid.stack = 1;
				held.stack--;
				if (held.stack <= 0)
					held.TurnToAir();
				byte ticket = ClientRefunds.Record(paid);
				Send(RitualMsg.InsertCore, x, y, w => { data.Write(w); w.Write(ticket); }, () => ServerInsert(player.whoAmI, x, y, data, ticket));
				return;
			}

			// M3 S3 (design 5.6.3 step 1): put an item in the work slot. Accepted if some registered Craft recipe
			// would take it (RiteDiagram.PickRecipe sorts out *which* recipe once pedestals and core narrow it down).
			if (!te.Running && te.Work.IsAir && !held.IsAir && RiteRecipes.AcceptsAsWork(held)) {
				confirmation.Clear();
				Item paid = held.Clone();
				paid.stack = 1;
				held.stack--;
				if (held.stack <= 0)
					held.TurnToAir();
				byte ticket = ClientRefunds.Record(paid);
				Send(Common.Net.ArcaneMessageType.RiteWorkInsert, x, y,
					w => { Terraria.ModLoader.IO.ItemIO.Send(paid, w, writeStack: true); w.Write(ticket); },
					() => ServerInsertWork(player.whoAmI, x, y, paid, ticket));
				return;
			}

			bool cycle = Main.keyState.IsKeyDown(Keys.LeftControl) || Main.keyState.IsKeyDown(Keys.RightControl);
			uint now = Main.GameUpdateCount;
			// Switching offerings asks for a new preview. Holding the same one leaves a Ctrl selection alone.
			RiteKind? offering = CallingRites.Offering(held);
			RiteKind? selected = confirmation.Selected(te.ID, now);
			if (offering != null && (selected == null || offering != lastOffering))
				selected = offering;
			lastOffering = offering;
			RiteCheck check = RiteDiagram.Evaluate(te, player, null, selected, cycle);
			if (check.Recipe == null) {
				confirmation.Clear();
				if (check.Block == RiteBlock.NeedPedestals && RainRiteSystem.Enabled && player.Arcane().IsUnlocked(ResearchIds.RiteRain)
					&& !player.GetModPlayer<CodexPlayer>().WitnessedRain)
					Main.NewText(Text("Rite.RainLayout").Value, Color.LightBlue);
				else
					ShowBlock(check.Block, null);
				return;
			}
			var bill = new RiteBill(check.Recipe.Offerings());
			if (check.Block != RiteBlock.None || !bill.CanPay(player)) {
				confirmation.Clear();
				if (!te.Running) {
					// An unavailable recipe must not trap Ctrl-cycling, or authorize the next click.
					if (check.Choices > 1)
						confirmation.RememberBlocked(new RitePlan(te, check, bill), now);
					ShowPreview(check, bill, te);
				}
				if (check.Block == RiteBlock.None)
					ShowShortage(bill, player);
				else
					ShowBlock(check.Block, check.Recipe, check);
				return;
			}

			var plan = new RitePlan(te, check, bill);
			if (!confirmation.Confirm(plan, now, cycle)) {
				ShowPreview(check, bill, te);
				Main.NewText(Text("Rite.Confirm").Format(RitePlan.ConfirmSeconds), Color.Gold);
				return;
			}

			if (Main.netMode == NetmodeID.SinglePlayer) {
				// In single player the same inventory is available after validation. Pay there, once.
				ServerStart(player.whoAmI, x, y, 0, plan.Kind, plan.Stamp);
				return;
			}
			if (!bill.TryPay(player)) {
				ShowShortage(bill, player);
				return;
			}
			byte offerTicket = ClientRefunds.Record(bill.Items);
			Send(RitualMsg.StartRequest, x, y, w => { w.Write(offerTicket); w.Write((byte)plan.Kind); w.Write(plan.Stamp); }, null);
		}

		/// <summary>Client: right-click on a flashing pedestal. Pays the mana here (vanilla style), the server checks the rest.</summary>
		public static void ClientTend(RiteCoreTE te, int x, int y, Player player)
		{
			if (player.Distance(new Vector2(x * 16 + 8, y * 16 + 16)) > 10 * 16)
				return;
			if (!player.CheckMana(RiteCoreTE.TendMana, true)) {
				Main.NewText(Text("Rite.TendNoMana", "Not enough mana to steady the pedestal ({0}).").Format(RiteCoreTE.TendMana), Color.IndianRed);
				return;
			}
			player.manaRegenDelay = (int)player.maxRegenDelay;
			Send(RitualMsg.TendPedestal, x, y, null, () => ServerTend(player.whoAmI, x, y));
		}

		private static void ShowRebind(GlyphBook book, int newTier)
		{
			int before = SpellBalance.CastsPerReleaseFor(book.Tier), after = SpellBalance.CastsPerReleaseFor(newTier);
			string line = before == after ? "" : Text("Rite.RebindRead").Format(after, before);
			int active = book.ActiveSlot;
			if (!book.ActiveHasSeal(GlyphId.NameSeal)
				&& book.CheckPage(active, Main.LocalPlayer) == PageProblem.None) {
				int oldCost = RebindRiteTiers.FirstTap(book, book.Tier), newCost = RebindRiteTiers.FirstTap(book, newTier);
				if (oldCost != newCost)
					line += (line.Length == 0 ? "" : " ") + Text("Rite.RebindCost").Format(active + 1, oldCost, newCost);
			}
			if (line.Length > 0)
				Main.NewText(line, Color.LightBlue);
		}

		/// <summary>One chat line with every part of the recipe (chosen-design 4.4 "法阵预览").</summary>
		private static void ShowPreview(RiteCheck c, RiteBill bill, RiteCoreTE te)
		{
			if (Main.dedServ)
				return;
			RiteRecipe r = c.Recipe;
			CrystalData crystal = te.Core;
			string ok = Text("Rite.Ok", "yes").Value, no = Text("Rite.No", "NO").Value;
			int pedItem = r.PedestalItem();
			string line = Text("Rite.Preview", "{0}: {1} L{2} R{3} (>= {4} each) | chalk {5}/{6} | candles {7} | instability {8} | time {9} | site {10}")
				.Format(RecipeName(RiteRecipes.Get(c.EffectiveKind)), Lang.GetItemNameValue(pedItem), c.LeftPedestals, c.RightPedestals, r.MinPerSide,
					c.Chalk, r.MinChalk, c.Candles, c.Instability, c.TimeOk ? ok : no, c.SiteOk ? ok : no);
			Main.NewText(line, new Color(200, 220, 255));
			string costs = string.Join(", ", bill.Items.Select(o => $"{Lang.GetItemNameValue(o.type)} ×{o.stack}"));
			string core = !r.NeedsCore ? Text("Rite.Unneeded").Value
				: crystal.IsEmpty ? no : c.CoreOk ? crystal.AspectText : crystal.AspectText + " · " + no;
			Main.NewText(Text("Rite.Quote").Format(costs, core), new Color(200, 220, 255));
			if (r.RebindTier > 0 && c.WorkOk && te.Work.ModItem is GlyphBook book)
				ShowRebind(book, r.RebindTier);
			if (r.Part == RitePartKind.CallingLamp && c.Block == RiteBlock.None)
				Main.NewText(Text($"Recipes.{r.Key}.Warning").Format(CallingRites.Seconds), new Color(255, 158, 125));
			if (r.Standalone)
				Main.NewText(Text("Rite.Standalone").Value, Color.LightGreen);
			else if (c.Residual && r.ResidualAllowed)
				Main.NewText(Text(r.Output == RiteOutput.Sigil ? "Rite.ResidualSpell" : "Rite.ResidualWarning").Value, Color.Orange);
			else if (r.Output == RiteOutput.Sigil && c.Block == RiteBlock.None && !crystal.IsEmpty)
				Main.NewText(SigilWave.Describe(crystal), Color.LightBlue);
			if (c.Instability > 0)
				Main.NewText(Text("Rite.UnstableParts").Format(c.Instability), Color.Orange);
			if (c.Choices > 1)
				Main.NewText(Text("Rite.Cycle").Format(c.Choices), Color.LightBlue);
			// M3 S3 (design 5.6.3): a Craft recipe also shows whether its work slot is filled and qualifies.
			if (r.WorkFilter != null)
				Main.NewText(Text("Rite.PreviewWork", "Work item: {0}").Format(c.WorkOk ? ok : no), new Color(200, 220, 255));
			// M4 T1: a recipe that refuses this core (star core "星数不合", sky seal "只认星核晶") says why, in red, right under the preview.
			if (c.Refusal != null)
				Main.NewText(c.Refusal, Color.IndianRed);
		}

		/// <summary>
		/// Sends a request in multiplayer, or runs <paramref name="local"/> in single player. Generic (M3 S3) so the
		/// work-slot messages, which live in Common.Net.ArcaneMessageType rather than RitualMsg (no id room left there,
		/// see OnModLoad), can reuse this without a second copy of the same plumbing.
		/// </summary>
		private static void Send<T>(T msg, int x, int y, System.Action<BinaryWriter> payload, System.Action local) where T : struct, System.Enum
		{
			if (Main.netMode == NetmodeID.SinglePlayer) {
				local?.Invoke();
				return;
			}
			ModPacket p = ArcaneNet.Start(msg);
			p.Write((short)x);
			p.Write((short)y);
			payload?.Invoke(p);
			p.Send();
		}

		// Report what remains on the same quote we showed, even for recipes with dynamic costs.
		private static void ShowShortage(RiteBill bill, Player player)
		{
			string missing = string.Join(", ", bill.Missing(player).Select(o => $"{Lang.GetItemNameValue(o.type)} ×{o.stack}"));
			Main.NewText(missing.Length > 0 ? Text("Rite.Block.NoOfferingsList").Format(missing)
				: Text("Rite.Block.NoOfferings").Value, Color.IndianRed);
		}

		private static void ShowBlock(RiteBlock block, RiteRecipe recipe) => ShowBlock(block, recipe, default);

		private static int CooldownOf(RiteKind kind) =>
			Sky.SkyRiteSystem.IsSky(kind) ? Sky.SkyRiteSystem.CooldownOf(kind) : RainRiteSystem.CooldownOf(kind);

		private static void ShowBlock(RiteBlock block, RiteRecipe recipe, RiteCheck check)
		{
			if (Main.dedServ || block == RiteBlock.None)
				return;
			string text = block switch {
				RiteBlock.NeedPedestals when recipe != null =>
					Text("Rite.NeedPedestalsOf", "{0}: left {1}, right {2}; at least {3} on each side, mirrored around the core.")
						.Format(Lang.GetItemNameValue(recipe.PedestalItem()),
							check.LeftPedestals, check.RightPedestals, recipe.MinPerSide),
				RiteBlock.NoChalk when recipe != null =>
					Text("Rite.Block.NoChalkCount", "Draw the diagram first: {0} of {1} chalk marks (mirrored).").Format(check.Chalk, recipe.MinChalk),
				RiteBlock.Cooldown when check.EffectiveKind == RiteKind.Rain && Main.netMode == NetmodeID.MultiplayerClient =>
					Text("Rite.RainRest").Value, // the client only knows the last WorldData snapshot
				RiteBlock.Cooldown =>
					Text("Rite.Block.Cooldown", "The sky is still settling. Try again in about {0} min.").Format(System.Math.Max(1, CooldownOf(check.EffectiveKind) / 3600)),
				RiteBlock.Invalid when check.Refusal != null => string.Empty, // the preview already said why, in red (M4 T1)
				RiteBlock.NoChalk => Text("Rite.Block.NoChalk", "Not enough chalk marks.").Value,
				RiteBlock.WrongConditions when recipe?.Kind == RiteKind.CallRay =>
					Text("Rite.Block.PoolForRay").Format(CallingRites.PoolRange),
				RiteBlock.StageLocked when recipe?.Kind == RiteKind.CallCurator =>
					Text("Rite.Block.MachineForCurator").Value,
				RiteBlock.WrongConditions when recipe?.Kind == RiteKind.Rain =>
					Text(check.SiteOk ? "Rite.Block.AlreadyRaining" : "Rite.Block.RainSurface").Value,
				RiteBlock.WrongConditions => Text("Rite.Block.WrongConditions", "Wrong time or place for this rite.").Value,
				RiteBlock.Disabled => Text("Rite.Block.Disabled", "Weather and world rites are turned off in the server settings.").Value,
				RiteBlock.HostOnly => Text("Rite.Block.HostOnly", "Only the host may start this rite.").Value,
				RiteBlock.RecipeChanged => Text("Rite.Block.RecipeChanged").Value,
				_ => Text("Rite.Block." + block).Value,
			};
			if (text.Length > 0)
				Main.NewText(text, Color.IndianRed);
		}

		private static void ShowResult(int x, int y, RiteResult result, RiteKind kind)
		{
			if (Main.dedServ)
				return;
			var center = new Vector2(x * 16 + 16, y * 16 + 16);
			RiteRecipe recipe = RiteRecipes.Get(kind);
			RiteFx.OnResult(center, result, recipe);
			Main.LocalPlayer.GetModPlayer<CodexPlayer>().ObserveRite(kind, result, center);
			if (Main.LocalPlayer.Distance(center) > 100 * 16)
				return;
			string text = result switch {
				RiteResult.Imbalance => Text("Rite.ImbalanceLevel", "Imbalance! ({0}/{1})").Format(LevelAt(x, y), RiteCoreTE.MaxImbalance),
				RiteResult.WardFull => Text("Rite.WardFull").Value,
				RiteResult.NoMeteor => Sky.SkyText.Get("MeteorEnough", "The meteor could not land.").Value,
				RiteResult.Cooldown => Text("Rite.Block.Cooldown").Format(System.Math.Max(1, CooldownOf(kind) / 3600)),
				RiteResult.Steadied => Text("Rite.Steadied", "The circle steadies.").Value,
				RiteResult.Success when kind == RiteKind.Rain => Text("Recipes.Rain.Success", "The rite is done. Clouds gather: rain is coming.").Value,
				RiteResult.Success when kind == RiteKind.MountainSeal => Text("Recipes.MountainSeal.Success", "The rite is complete. A Mountain Seal sigil appears.").Value,
				// Recipes registered later (M2) bring their own success line: Ritual.Recipes.{Key}.Success.
				RiteResult.Success when kind != RiteKind.MirrorVeil => Text($"Recipes.{recipe.Key}.Success", "The rite is complete.").Value,
				_ => Text("Rite.Result." + result).Value,
			};
			Color col = result switch {
				RiteResult.Success or RiteResult.Steadied => Color.Gold,
				RiteResult.Imbalance => new Color(255, 90, 90),
				_ => Color.Orange,
			};
			Main.NewText(text, col);
			if (result is RiteResult.NoMeteor or RiteResult.Cooldown)
				Main.NewText(Text("Rite.Returned").Value, col);
		}

		private static int LevelAt(int x, int y) =>
			TileEntity.ByPosition.TryGetValue(new Point16(x, y), out TileEntity te) && te is RiteCoreTE r ? r.Imbalance : 0;

		// ---------- server / single player ----------

		private static RiteCoreTE TEAt(int x, int y) =>
			WorldGen.InWorld(x, y) && TileEntity.ByPosition.TryGetValue(new Point16(x, y), out TileEntity te) ? te as RiteCoreTE : null;

		private static bool InReach(Player p, RiteCoreTE te) => p.active && !p.dead && p.Distance(te.Center) < 20 * 16;

		private static void ServerInsert(int from, int x, int y, CrystalData data, byte ticket)
		{
			if (from < 0 || from >= Main.maxPlayers)
				return;
			Player p = Main.player[from];
			RiteCoreTE te = TEAt(x, y);
			if (data.IsEmpty || te == null || te.Running || te.PendingRefund || !te.Core.IsEmpty || !InReach(p, te)) {
				ClientRefunds.SendRefund(from, ticket); // rejected: the client takes its crystal back from its own ledger
				return;
			}
			te.Core = data;
			ClientRefunds.SendRefund(from, ticket, 0f);
			te.SlotRevision++;
			te.Sync();
		}

		private static void ServerTake(int from, int x, int y)
		{
			if (from < 0 || from >= Main.maxPlayers)
				return;
			Player p = Main.player[from];
			RiteCoreTE te = TEAt(x, y);
			if (te == null || te.Running || te.Core.IsEmpty || !InReach(p, te))
				return;
			RiteDiagram.GiveCrystal(p, te.Core);
			te.Core = default;
			te.SlotRevision++;
			te.Sync();
		}

		/// <summary>M3 S3 (design 5.6.3/5.6.5): server-side insert of the work item. Never creates an item: it only keeps or refunds what the client already paid.</summary>
		private static void ServerInsertWork(int from, int x, int y, Item item, byte ticket)
		{
			if (from < 0 || from >= Main.maxPlayers)
				return;
			Player p = Main.player[from];
			RiteCoreTE te = TEAt(x, y);
			if (item == null || item.IsAir || item.stack != 1 || te == null || te.Running || te.PendingRefund || !te.Work.IsAir || !InReach(p, te) || !RiteRecipes.AcceptsAsWork(item)) {
				ClientRefunds.SendRefund(from, ticket);
				return;
			}
			te.Work = item;
			ClientRefunds.SendRefund(from, ticket, 0f);
			te.SlotRevision++;
			te.Sync();
		}

		private static void ServerTakeWork(int from, int x, int y)
		{
			if (from < 0 || from >= Main.maxPlayers)
				return;
			Player p = Main.player[from];
			RiteCoreTE te = TEAt(x, y);
			if (te == null || te.Running || te.Work.IsAir || !InReach(p, te))
				return;
			p.QuickSpawnItem(p.GetSource_Misc("ArcaneRiteWork"), te.Work.Clone());
			te.Work = new Item();
			te.SlotRevision++;
			te.Sync();
		}

		private static void ServerStart(int from, int x, int y, byte ticket, RiteKind paidFor, byte[] stamp)
		{
			if (from < 0 || from >= Main.maxPlayers)
				return;
			Player p = Main.player[from];
			RiteCoreTE te = TEAt(x, y);
			RiteCheck check = RiteDiagram.Evaluate(te, p, paidFor);
			RiteBill bill = null;
			if (check.Block == RiteBlock.None && (!InReach(p, te) || (Main.netMode == NetmodeID.Server && ticket == 0)))
				check.Block = RiteBlock.Invalid;
			if (check.Block == RiteBlock.None) {
				bill = new RiteBill(check.Recipe.Offerings());
				if (!new RitePlan(te, check, bill).Matches(stamp))
					check.Block = RiteBlock.RecipeChanged;
				else if (Main.netMode == NetmodeID.SinglePlayer && !bill.TryPay(p))
					check.Block = RiteBlock.NoOfferings;
			}
			if (check.Block != RiteBlock.None) {
				ClientRefunds.SendRefund(from, ticket); // the client paid; it refunds itself from its own ledger (M1 review 1.6)
				if (Main.netMode == NetmodeID.Server) {
					ModPacket pk = ArcaneNet.Start(RitualMsg.StartRejected);
					pk.Write((byte)check.Block);
					pk.Write((byte)check.EffectiveKind);
					pk.Send(toClient: from);
				}
				else
					ShowBlock(check.Block, check.Recipe, check);
				return;
			}
			// shortcut: an accepted start still trusts that the client paid the offerings (the server cannot see inventories
			// without server-side characters, same as vanilla). The later half / full refunds of a failed or abandoned rite stay
			// server-side because the rite was accepted. Upgrade: let the server take the offerings when SSC is used.
			ClientRefunds.SendRefund(from, ticket, 0f);
			te.Begin(from, check, bill);
		}

		private static void ServerTend(int from, int x, int y)
		{
			if (from < 0 || from >= Main.maxPlayers || !WorldGen.InWorld(x, y))
				return;
			Player p = Main.player[from];
			RiteCoreTE te = RiteCoreTE.FindEventAt(RiteEventKind.Pedestal, x, y);
			if (te == null || !p.active || p.dead || p.Distance(new Vector2(x * 16 + 8, y * 16 + 16)) > 12 * 16)
				return;
			te.Tend();
		}

		/// <summary>Server / single player: tells clients how a rite ended, wobbled or steadied.</summary>
		public static void BroadcastResult(RiteCoreTE te, RiteResult result)
		{
			if (Main.netMode == NetmodeID.Server) {
				ModPacket p = ArcaneNet.Start(RitualMsg.RiteResult);
				p.Write((short)te.Position.X);
				p.Write((short)te.Position.Y);
				p.Write((byte)result);
				p.Write((byte)te.Recipe);
				p.Send();
			}
			else
				ShowResult(te.Position.X, te.Position.Y, result, te.Recipe);
		}
	}
}
