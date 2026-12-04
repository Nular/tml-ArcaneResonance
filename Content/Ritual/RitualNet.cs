using System.IO;
using System.Linq;
using ArcaneResonance.Common;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Net;
using ArcaneResonance.Content.Alchemy;
using Microsoft.Xna.Framework;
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
				ServerStart(from, x, y, ticket, (RiteKind)r.ReadByte());
			});
			ArcaneNet.Register(RitualMsg.StartRejected, NetReceiver.Client, (r, from) => ShowBlock((RiteBlock)r.ReadByte(), null));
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

			RiteCheck check = RiteDiagram.Evaluate(te, player);
			if (!te.Running)
				ShowPreview(check);
			if (check.Block != RiteBlock.None) {
				ShowBlock(check.Block, check.Recipe, check);
				return;
			}
			if (!RiteDiagram.HasOfferings(player, check.Recipe)) {
				ShowBlock(RiteBlock.NoOfferings, check.Recipe);
				return;
			}
			RiteDiagram.ConsumeOfferings(player, check.Recipe);
			byte offerTicket = ClientRefunds.Record(check.Recipe.Offerings());
			if (check.Residual)
				Main.NewText(Text("Rite.ResidualWarning").Value, Color.Gray);
			if (check.Instability > 0)
				Main.NewText(Text("Rite.UnstableParts", "Unstable diagram (instability {0}): imbalance events may break the rite.").Format(check.Instability), Color.Orange);
			// The recipe this client paid for goes with the request; the server starts only that one (review 3.1).
			RiteKind paidFor = check.Recipe.Kind;
			Send(RitualMsg.StartRequest, x, y, w => { w.Write(offerTicket); w.Write((byte)paidFor); },
				() => ServerStart(player.whoAmI, x, y, offerTicket, paidFor));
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

		/// <summary>One chat line with every part of the recipe (chosen-design 4.4 "法阵预览").</summary>
		private static void ShowPreview(RiteCheck c)
		{
			if (Main.dedServ)
				return;
			RiteRecipe r = c.Recipe;
			string ok = Text("Rite.Ok", "yes").Value, no = Text("Rite.No", "NO").Value;
			int pedItem = r.PedestalItem();
			string line = Text("Rite.Preview", "{0}: {1} L{2} R{3} (>= {4} each) | chalk {5}/{6} | candles {7} | instability {8} | time {9} | site {10}")
				.Format(RecipeName(r), Lang.GetItemNameValue(pedItem), c.LeftPedestals, c.RightPedestals, r.MinPerSide,
					c.Chalk, r.MinChalk, c.Candles, c.Instability, c.TimeOk ? ok : no, c.SiteOk ? ok : no);
			Main.NewText(line, new Color(200, 220, 255));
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

		private static void ShowBlock(RiteBlock block, RiteRecipe recipe) => ShowBlock(block, recipe, default);

		/// <summary>
		/// Ticks left on the rite this diagram runs. A weather head recipe (call wind, dawn) stands for the variant the last
		/// diagram check chose (C2 需集成 #2).
		/// shortcut: a multiplayer client that never checked this diagram itself may hold another core's variant; it then
		/// falls back to the head recipe's own cooldown. Send the variant with the block reply if that shows wrong minutes.
		/// </summary>
		private static int CooldownOf(RiteRecipe recipe)
		{
			if (recipe == null)
				return RainRiteSystem.CooldownOf(RiteKind.Rain);
			RiteKind kind = recipe.Kind;
			if (Weather.WeatherRites.IsWeather(kind) && RiteRecipes.Get(Weather.WeatherRites.LastVariant)?.Part == recipe.Part)
				kind = Weather.WeatherRites.LastVariant;
			if (Sky.SkyRiteSystem.IsSky(kind)) // M4 T3 (t2-d.md 8.1): the sky rites (91-93) keep their own cooldowns
				return Sky.SkyRiteSystem.CooldownOf(kind);
			return RainRiteSystem.CooldownOf(kind);
		}

		private static void ShowBlock(RiteBlock block, RiteRecipe recipe, RiteCheck check)
		{
			if (Main.dedServ || block == RiteBlock.None)
				return;
			string text = block switch {
				RiteBlock.NeedPedestals when recipe != null =>
					Text("Rite.NeedPedestalsOf", "{0}: left {1}, right {2}; at least {3} on each side, mirrored around the core.")
						.Format(Lang.GetItemNameValue(recipe.PedestalItem()),
							check.LeftPedestals, check.RightPedestals, recipe.MinPerSide),
				RiteBlock.NoOfferings when recipe != null =>
					Text("Rite.Block.NoOfferingsList", "Offerings needed in your inventory: {0}.")
						.Format(string.Join(", ", recipe.Offerings().Select(o => $"{Lang.GetItemNameValue(o.type)} {o.stack}"))),
				RiteBlock.NoChalk when recipe != null =>
					Text("Rite.Block.NoChalkCount", "Draw the diagram first: {0} of {1} chalk marks (mirrored).").Format(check.Chalk, recipe.MinChalk),
				RiteBlock.Cooldown =>
					Text("Rite.Block.Cooldown", "The sky is still settling. Try again in about {0} min.").Format(System.Math.Max(1, CooldownOf(recipe) / 3600)),
				RiteBlock.Invalid when check.Refusal != null => string.Empty, // the preview already said why, in red (M4 T1)
				RiteBlock.NoChalk => Text("Rite.Block.NoChalk", "Not enough chalk marks.").Value,
				RiteBlock.WrongConditions => Text("Rite.Block.WrongConditions", "Wrong time or place for this rite.").Value,
				RiteBlock.Disabled => Text("Rite.Block.Disabled", "Weather and world rites are turned off in the server settings.").Value,
				RiteBlock.HostOnly => Text("Rite.Block.HostOnly", "Only the host may start this rite.").Value,
				RiteBlock.RecipeChanged => Text("Rite.Block.RecipeChanged", "The server reads this diagram as another rite. Your offerings are returned; check the preview and try again.").Value,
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
			if (Main.LocalPlayer.Distance(center) > 100 * 16)
				return;
			string text = result switch {
				RiteResult.Imbalance => Text("Rite.ImbalanceLevel", "Imbalance! ({0}/{1})").Format(LevelAt(x, y), RiteCoreTE.MaxImbalance),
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
			if (data.IsEmpty)
				return;
			if (te == null || te.Running || !te.Core.IsEmpty || !InReach(p, te)) {
				ClientRefunds.SendRefund(from, ticket); // rejected: the client takes its crystal back from its own ledger
				return;
			}
			te.Core = data;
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
			te.Sync();
		}

		/// <summary>M3 S3 (design 5.6.3/5.6.5): server-side insert of the work item. Never creates an item: it only keeps or refunds what the client already paid.</summary>
		private static void ServerInsertWork(int from, int x, int y, Item item, byte ticket)
		{
			if (from < 0 || from >= Main.maxPlayers)
				return;
			Player p = Main.player[from];
			RiteCoreTE te = TEAt(x, y);
			if (item == null || item.IsAir)
				return;
			if (te == null || te.Running || !te.Work.IsAir || !InReach(p, te) || !RiteRecipes.AcceptsAsWork(item)) {
				ClientRefunds.SendRefund(from, ticket);
				return;
			}
			te.Work = item;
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
			te.Sync();
		}

		private static void ServerStart(int from, int x, int y, byte ticket, RiteKind paidFor)
		{
			if (from < 0 || from >= Main.maxPlayers)
				return;
			Player p = Main.player[from];
			RiteCoreTE te = TEAt(x, y);
			RiteCheck check = RiteDiagram.Evaluate(te, p);
			if (check.Block == RiteBlock.None && !InReach(p, te))
				check.Block = RiteBlock.Invalid;
			// The offerings the client paid were for paidFor; a different pick here (the inventory step of PickRecipe can
			// differ between the two sides) must not start a rite nobody paid for.
			if (check.Block == RiteBlock.None && check.Recipe.Kind != paidFor)
				check.Block = RiteBlock.RecipeChanged;
			if (check.Block != RiteBlock.None) {
				ClientRefunds.SendRefund(from, ticket); // the client paid; it refunds itself from its own ledger (M1 review 1.6)
				if (Main.netMode == NetmodeID.Server) {
					ModPacket pk = ArcaneNet.Start(RitualMsg.StartRejected);
					pk.Write((byte)check.Block);
					pk.Send(toClient: from);
				}
				else
					ShowBlock(check.Block, check.Recipe, check);
				return;
			}
			// shortcut: an accepted start still trusts that the client paid the offerings (the server cannot see inventories
			// without server-side characters, same as vanilla). The later half / full refunds of a failed or abandoned rite stay
			// server-side because the rite was accepted. Upgrade: let the server take the offerings when SSC is used.
			te.Begin(from, check);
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
