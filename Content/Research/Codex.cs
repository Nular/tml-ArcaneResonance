using System.Collections.Generic;
using System.Linq;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Ritual;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace ArcaneResonance.Content.Research
{
	/// <summary>图录 (simple M1 version, chosen-design 3.1): a book item that opens the codex panel.</summary>
	public sealed class ArcaneCodex : ModItem
	{
		public override void SetDefaults()
		{
			Item.width = 28;
			Item.height = 30;
			Item.useStyle = ItemUseStyleID.HoldUp;
			Item.useTime = 20;
			Item.useAnimation = 20;
			Item.noMelee = true;
			Item.rare = ItemRarityID.Blue;
			Item.value = Item.sellPrice(silver: 5);
		}

		public override bool? UseItem(Player player)
		{
			if (player.whoAmI == Main.myPlayer && player.ItemAnimationJustStarted)
				CodexUISystem.Toggle();
			return true;
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddRecipeGroup(RecipeGroupID.Wood, 5)
				.AddIngredient(ItemID.Torch, 1)
				.AddTile(TileID.WorkBenches)
				.Register();
		}
	}

	/// <summary>
	/// Codex records that need no other line's code: on each client, a counter debuff seen on a boss within range
	/// is recorded as "this worked on whom" (chosen-design 4.2 step "record"). NPC buffs are synced by vanilla, so this
	/// also works for teammates' sigils. <see cref="RecordAttempt"/> is the hook for the sigil items (see report).
	/// </summary>
	public sealed class CodexSystem : ModSystem
	{
		private const float SeeRange = 150 * 16f;
		private static readonly HashSet<(int npc, int buff)> seenActive = new();

		/// <summary>
		/// Owner's client, after a sigil is released next to a boss: matches = aspects in common with the boss signature
		/// when the form matches (0 = no resonance, 1 = faint, 2+ = worked). Keeps the best result per boss and arcanum.
		/// </summary>
		public static void RecordAttempt(int npcType, string arcanumId, int matches)
		{
			if (Main.dedServ || string.IsNullOrEmpty(arcanumId))
				return;
			ResearchPlayer rp = Main.LocalPlayer.Research();
			var key = (ScanTargets.NpcKey(npcType), arcanumId);
			if (!rp.Attempts.TryGetValue(key, out int best) || matches > best)
				rp.Attempts[key] = matches;
		}

		public override void PostUpdateNPCs()
		{
			if (Main.dedServ || Main.gameMenu || Main.GameUpdateCount % 15 != 0)
				return;
			Player me = Main.LocalPlayer;
			ResearchPlayer rp = me.Research();
			var now = new HashSet<(int, int)>();
			foreach (NPC npc in Main.ActiveNPCs) {
				// Every NPC with a signature (M2-6): bosses, and event monsters countered by wards (blood moon, goblins).
				if (npc.Distance(me.Center) > SeeRange)
					continue;
				Signature sig = Signatures.Get(npc.type);
				if (sig == null || !npc.HasBuff(sig.CounterBuff))
					continue;
				// A boss counts per NPC; event monsters count once per type while any of them has the counter (not once per zombie).
				int who = Common.BossFight.Counts(npc) ? npc.whoAmI : -1 - npc.type;
				if (!now.Add((who, sig.CounterBuff)) || seenActive.Contains((who, sig.CounterBuff)))
					continue;
				var key = (ScanTargets.NpcKey(npc.type), BuffLoader.GetBuff(sig.CounterBuff)?.FullName ?? sig.CounterBuff.ToString());
				rp.Counters[key] = rp.Counters.TryGetValue(key, out int n) ? n + 1 : 1;
				foreach (int a in sig.Aspects)
					SignatureClues.Reveal(me, npc.type, a, ClueSource.Attempt); // a counter that worked shows its signature
			}
			seenActive.Clear();
			seenActive.UnionWith(now);
		}

		public override void OnWorldUnload() => seenActive.Clear();
	}

	/// <summary>The codex panel: a "next step" line and three tabs (scanned, research, arcana).</summary>
	public sealed class CodexPanel : UIState
	{
		private enum Tab { Scans, Research, Arcana }

		private UIPanel root;
		private UIText next;
		private UIList list;
		private Tab tab = Tab.Scans;
		private int lastHash;

		public override void OnInitialize()
		{
			root = new UIPanel();
			root.Width.Set(520f, 0f);
			root.Height.Set(440f, 0f);
			root.HAlign = 0.5f;
			root.Top.Set(110f, 0f);
			root.BackgroundColor = new Color(45, 35, 30, 235);
			Append(root);

			root.Append(new UIText(ResearchText.Get("Codex.Title"), 1.1f));

			next = new UIText("", 0.8f) { IsWrapped = true, TextOriginX = 0f };
			next.Top.Set(28f, 0f);
			next.Width.Set(0f, 1f);
			next.Height.Set(40f, 0f);
			root.Append(next);

			string[] tabs = { "Codex.TabScans", "Codex.TabResearch", "Codex.TabArcana" };
			for (int i = 0; i < tabs.Length; i++) {
				var t = (Tab)i;
				var b = new UITextPanel<string>(ResearchText.Get(tabs[i]).Value, 0.85f);
				b.Left.Set(i * 130f, 0f);
				b.Top.Set(72f, 0f);
				b.Width.Set(124f, 0f);
				b.Height.Set(28f, 0f);
				b.PaddingTop = b.PaddingBottom = 6f;
				b.OnLeftClick += (_, _) => {
					tab = t;
					lastHash = 0;
					SoundEngine.PlaySound(SoundID.MenuTick);
				};
				root.Append(b);
			}

			list = new UIList();
			list.Top.Set(108f, 0f);
			list.Width.Set(-24f, 1f);
			list.Height.Set(-108f, 1f);
			list.ListPadding = 4f;
			root.Append(list);
			var bar = new UIScrollbar();
			bar.Top.Set(108f, 0f);
			bar.Height.Set(-108f, 1f);
			bar.HAlign = 1f;
			list.SetScrollbar(bar);
			root.Append(bar);
		}

		public override void Update(GameTime gameTime)
		{
			base.Update(gameTime);
			Player player = Main.LocalPlayer;
			next.SetText(ResearchText.Format("Codex.Next", NextStep(player)));
			// Rebuild only when the data changed (cheap hash of the counts).
			ResearchPlayer rp = player.Research();
			int hash = ((int)tab + 1) * 7919 + rp.CodexKeys.Count * 31 + player.Arcane().Unlocked.Count * 131
				+ rp.Clues.Sum(c => c.Value.Count) * 17 + rp.Counters.Values.Sum() * 13 + rp.Attempts.Count * 3
				+ rp.PoolScans.Values.Sum();
			if (hash != lastHash) {
				lastHash = hash;
				Rebuild(player);
			}
			if (root.ContainsPoint(Main.MouseScreen))
				player.mouseInterface = true;
		}

		private void Add(string text, Color color, float scale = 0.8f)
		{
			var t = new UIText(text, scale) { IsWrapped = true, TextOriginX = 0f, TextColor = color };
			t.Width.Set(0f, 1f);
			t.Height.Set(scale * 24f, 0f);
			list.Add(t);
		}

		private void Rebuild(Player player)
		{
			list.Clear();
			list.ManualSortMethod = _ => { }; // keep insertion order
			ResearchPlayer rp = player.Research();
			ArcanePlayer ap = player.Arcane();
			Color gold = AspectRegistry.Get(AspectRegistry.Order).Color;
			switch (tab) {
				case Tab.Scans:
					Add(ResearchText.Format("Codex.ScanCount", rp.CodexKeys.Count), gold, 0.9f);
					foreach (string key in rp.CodexKeys.OrderBy(k => k)) {
						int times = rp.TimesForKey(key);
						Add(ResearchText.Format("Codex.ScanRow", ScanTargets.DisplayName(key), System.Math.Min(times, ResearchData.MaxScansPerPool), ResearchData.MaxScansPerPool),
							times >= ResearchData.MaxScansPerPool ? Color.Gray : Color.White);
					}
					break;
				case Tab.Research:
					foreach (ResearchNote note in ResearchData.Notes) {
						string unlocks = string.Join(", ", note.Unlocks.Select(ResearchText.IdName));
						string shown = note.ShownName(ap);
						if (ap.IsUnlocked(note.Id))
							Add(ResearchText.Format("Codex.NoteDone", shown), new Color(140, 200, 140), 0.9f);
						else if (note.RequirementsMet(ap))
							Add(ResearchText.Format("Codex.NoteOpen", shown), Color.White, 0.9f);
						else
							Add(ResearchText.Format("Codex.NoteLocked", shown, note.MissingText(ap)), Color.Gray, 0.9f);
						if (note.IsDiscovered(ap))
							Add("  " + ResearchText.Format("Table.Unlocks", unlocks), Color.LightGray, 0.75f);
					}
					break;
				case Tab.Arcana:
					Add(ResearchText.Get("Codex.KnownArcana").Value, gold, 0.9f);
					string[] arcana = { ResearchIds.ArcanumMirrorVeil, ResearchIds.ArcanumMountainSeal };
					var known = arcana.Where(ap.IsUnlocked).ToList();
					if (known.Count == 0)
						Add(ResearchText.Get("Codex.None").Value, Color.Gray);
					foreach (string id in known)
						Add("  " + ResearchText.IdName(id), Color.White);

					Add(ResearchText.Get("Codex.Clues").Value, gold, 0.9f);
					if (rp.Clues.Count == 0)
						Add(ResearchText.Get("Codex.None").Value, Color.Gray);
					foreach ((string boss, HashSet<string> aspects) in rp.Clues) {
						string shown = string.Join(" ", aspects.Select(a => AspectRegistry.TryGet(a, out AspectDef d) ? d.DisplayName.Value : a));
						int type = ScanTargets.NpcType(boss);
						Signature sig = type > 0 ? Signatures.Get(type) : null;
						int hidden = sig == null ? 1 : System.Math.Max(0, sig.Aspects.Length - aspects.Count);
						Add($"  {ScanTargets.DisplayName(boss)}: {shown}{string.Concat(Enumerable.Repeat(" ?", hidden))}", Color.White);
					}

					Add(ResearchText.Get("Codex.Counters").Value, gold, 0.9f);
					if (rp.Counters.Count == 0)
						Add(ResearchText.Get("Codex.None").Value, Color.Gray);
					foreach (((string boss, string counter), int times) in rp.Counters)
						Add("  " + ResearchText.Format("Codex.CounterRow", ScanTargets.DisplayName(boss), BuffName(counter), times), new Color(255, 220, 140));

					if (rp.Attempts.Count > 0) {
						Add(ResearchText.Get("Codex.Attempts").Value, gold, 0.9f);
						foreach (((string boss, string arcanum), int m) in rp.Attempts) {
							string k = m >= 2 ? "Codex.AttemptWorked" : m == 1 ? "Codex.AttemptWeak" : "Codex.AttemptNone";
							Add("  " + ResearchText.Format(k, ScanTargets.DisplayName(boss), ResearchText.IdName(arcanum)), Color.White);
						}
					}
					break;
			}
		}

		private static string BuffName(string fullName) =>
			ModContent.TryFind(fullName, out ModBuff b) ? Lang.GetBuffName(b.Type) : fullName;

		/// <summary>The "next step" line: the first unmet step of the M1 chain.</summary>
		private static string NextStep(Player player)
		{
			ResearchPlayer rp = player.Research();
			ArcanePlayer ap = player.Arcane();
			const int firstScans = 5;
			if (rp.CodexKeys.Count < firstScans)
				return ResearchText.Format("Codex.Hint.Scan", firstScans - rp.CodexKeys.Count);
			if (!ResearchData.Notes.Any(n => ap.IsUnlocked(n.Id)))
				return ResearchText.Get("Codex.Hint.Table").Value;
			if (!ap.IsUnlocked(ResearchIds.NoteMirror))
				return ResearchText.Get("Codex.Hint.Mirror").Value;
			bool eyeCountered = rp.Counters.Keys.Any(k => k.boss == ScanTargets.NpcKey(NPCID.EyeofCthulhu));
			if (!eyeCountered) {
				bool hasSigil = player.HasItem(ModContent.ItemType<MirrorVeilSigil>());
				bool hasCrystal = player.HasItem(ModContent.ItemType<Alchemy.ArcaneCrystal>());
				if (hasSigil)
					return ResearchText.Get("Codex.Hint.Eye").Value;
				return ResearchText.Get(hasCrystal ? "Codex.Hint.Rite" : "Codex.Hint.Crystal").Value;
			}
			if (!ap.IsUnlocked(ResearchIds.NoteMountain))
				return ResearchText.Get("Codex.Hint.Mountain").Value;
			string open = ResearchData.Notes.Where(n => !ap.IsUnlocked(n.Id) && n.RequirementsMet(ap)).Select(n => n.Name).FirstOrDefault();
			return open != null ? ResearchText.Format("Table.Unlocks", open) : ResearchText.Get("Codex.Hint.Done").Value;
		}
	}

	/// <summary>Hosts <see cref="CodexPanel"/>; client only.</summary>
	public sealed class CodexUISystem : ModSystem
	{
		private static UserInterface ui;
		private static CodexPanel panel;

		public override void Load()
		{
			if (Main.dedServ)
				return;
			ui = new UserInterface();
		}

		public override void Unload()
		{
			ui = null;
			panel = null;
		}

		public static void Toggle()
		{
			if (ui == null)
				return;
			if (ui.CurrentState != null) {
				ui.SetState(null);
				SoundEngine.PlaySound(SoundID.MenuClose);
				return;
			}
			if (panel == null) {
				panel = new CodexPanel(); // built on first open, after localization is loaded
				panel.Activate();
			}
			ui.SetState(panel);
			SoundEngine.PlaySound(SoundID.MenuOpen);
		}

		public override void UpdateUI(GameTime gameTime)
		{
			if (ui?.CurrentState == null)
				return;
			if (Main.LocalPlayer.dead || Main.playerInventory) {
				ui.SetState(null);
				return;
			}
			ui.Update(gameTime);
		}

		public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
		{
			int idx = layers.FindIndex(l => l.Name == "Vanilla: Mouse Text");
			if (idx < 0 || ui == null)
				return;
			layers.Insert(idx, new LegacyGameInterfaceLayer("ArcaneResonance: Codex", () => {
				if (ui.CurrentState != null)
					ui.Draw(Main.spriteBatch, new GameTime());
				return true;
			}, InterfaceScaleType.UI));
		}

		public override void OnWorldUnload() => ui?.SetState(null);
	}
}
