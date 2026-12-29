using ArcaneResonance.Common;
using System.Collections.Generic;
using System.Linq;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Visitors;
using ArcaneResonance.Common.Players;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace ArcaneResonance.Content.Research
{
	/// <summary>
	/// 真名之书 (chosen-design 3.1, 4.6). Carry it in a boss fight to light the boss's true-name runes; use it to read the
	/// pages grow with discoveries, from a single observed move or clue to a learned glyph.
	/// </summary>
	public sealed class TrueNameBook : ModItem
	{
		public override void SetDefaults()
		{
			Item.width = 28;
			Item.height = 30;
			Item.useStyle = ItemUseStyleID.HoldUp;
			Item.useTime = 20;
			Item.useAnimation = 20;
			Item.noMelee = true;
			Item.rare = ItemRarityID.Green;
			Item.value = Item.sellPrice(silver: 50);
		}

		public override bool? UseItem(Player player)
		{
			if (player.whoAmI == Main.myPlayer && player.ItemAnimationJustStarted) {
				TrueNameUISystem.Toggle();
				TrueNameFx.OpenBurst(player);
			}
			return true;
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ItemID.Book)
				.AddIngredient(ItemID.FallenStar, 2)
				.AddIngredient(ItemID.Lens, 2)
				.AddTile(TileID.WorkBenches)
				.AddCondition(ResearchConditions.Unlocked(A1ResearchIds.TrueNameBook))
				.Register();
		}
	}

	/// <summary>
	/// True-name effects, client only, drawn behind NPCs, lines and runes only:
	///  - a rune lights: above the boss its row of runes shows for 2.5 s and the new one flares (drawn at the boss's
	///    current position every frame; no world particles on the moving boss, M1-2);
	///  - holding the book: a slow upright rune circle behind the player;
	///  - opening the book: motes spiral in and follow the player (FxParticle.Follow).
	/// </summary>
	public sealed class TrueNameFx : ModSystem
	{
		private struct Pop
		{
			public int Npc, Type, Index, Age;
		}

		private const int PopTicks = 150;
		private static readonly List<Pop> pops = new();

		private static readonly MagicCircle HeldCircle = new MagicCircle()
			.Ring(34, 1.2f).Ticks(24, 28, 33, 1f, spin: 0.3f).Star(5, 2, 26, 1f, spin: -0.4f).Runes(8, 42, 0.55f, spin: 0.25f);

		public override void Load()
		{
			if (!Main.dedServ)
				FxSystem.DrawWorldBehindNPCs += Draw;
		}

		public override void Unload()
		{
			if (!Main.dedServ)
				FxSystem.DrawWorldBehindNPCs -= Draw;
			pops.Clear();
		}

		public override void OnWorldUnload() => pops.Clear();

		/// <summary>Called by TrueNames.Observe for the local player when rune index of this boss lights.</summary>
		public static void RuneLit(int npcType, int index)
		{
			if (Main.dedServ)
				return;
			NPC best = null;
			float bestD = float.MaxValue;
			foreach (NPC npc in Main.ActiveNPCs) {
				if (npc.type != npcType)
					continue;
				float d = npc.DistanceSQ(Main.LocalPlayer.Center);
				if (d < bestD) {
					bestD = d;
					best = npc;
				}
			}
			TrueNameNet.Chime(best?.Center ?? Main.LocalPlayer.Center);
			if (best == null)
				return;
			pops.RemoveAll(p => p.Npc == best.whoAmI);
			pops.Add(new Pop { Npc = best.whoAmI, Type = npcType, Index = index });
		}

		/// <summary>Opening the book: two arms of motes spiral in to the player and stay with them.</summary>
		public static void OpenBurst(Player player)
		{
			if (Main.dedServ)
				return;
			Color gold = AspectRegistry.Get(AspectRegistry.Order).Color;
			Color violet = AspectRegistry.Get(AspectRegistry.Void).Color;
			float k = FxSafety.Intensity(player.whoAmI, player.Center, 64f);
			int n = FxQuality.Particles(48);
			for (int i = 0; i < n; i++) {
				FxParticles.Spawn(new FxParticle {
					Anchor = player.Center,
					Angle = MathHelper.TwoPi * i / n * 2f,
					AngularSpeed = 0.14f,
					Radius = 70f + (i % 2) * 12f,
					RadiusSpeed = 1.5f,
					Scale = 0.15f,
					ScaleEnd = 0.03f,
					Color = i % 2 == 0 ? gold : violet,
					Glow = true,
					MaxLife = 40,
					Motion = FxMotion.Orbit,
					Sprite = i % 4 == 0 ? FxSprite.Spark : FxSprite.Glow,
					Follow = FxParticles.FollowPlayer(player.whoAmI),
					Intensity = k,
				});
			}
		}

		public override void PostUpdateEverything()
		{
			if (Main.dedServ)
				return;
			for (int i = pops.Count - 1; i >= 0; i--) {
				Pop p = pops[i];
				NPC npc = Main.npc[p.Npc];
				if (++p.Age >= PopTicks || !npc.active || npc.type != p.Type) {
					pops.RemoveAt(i);
					continue;
				}
				pops[i] = p;
				Lighting.AddLight(RowCenter(npc), TrueNameNet.RuneColor(p.Type).ToVector3() * 0.4f * Fade(p.Age));
			}
		}

		private static Vector2 RowCenter(NPC npc) => npc.Top + new Vector2(0f, -46f);

		private static void Draw()
		{
			Player me = Main.LocalPlayer;
			bool held = !me.dead && me.HeldItem.type == ModContent.ItemType<TrueNameBook>();
			if ((pops.Count == 0 && !held) || !FxPrim.Ready)
				return;
			float time = Main.GlobalTimeWrappedHourly;
			Color gold = AspectRegistry.Get(AspectRegistry.Order).Color;
			FxPrim.Begin();
			if (held) {
				float k = FxSafety.Intensity(Main.myPlayer, me.Center, 48f) * 0.4f;
				HeldCircle.DrawLines(me.Center, time, 1f, 1f, FxColor.Glow(gold, k), Vector2.One);
			}
			foreach (Pop p in pops) {
				NPC npc = Main.npc[p.Npc];
				Vector2 c = RowCenter(npc);
				float fade = Fade(p.Age);
				Color col = TrueNameNet.RuneColor(p.Type);
				float k = FxSafety.Intensity(Main.myPlayer, c, 80f) * fade;
				int n = TrueNames.RuneCount(p.Type);
				float half = (n - 1) * 11f;
				// Base bar with two thin rails, and a small diamond under each slot.
				FxPrim.Line(c + new Vector2(-half - 14f, 12f), c + new Vector2(half + 14f, 12f), 1.6f, FxColor.Glow(col, k * 0.5f), FxColor.Glow(col, k * 0.5f));
				FxPrim.Line(c + new Vector2(-half - 8f, -12f), c + new Vector2(half + 8f, -12f), 1f, FxColor.Glow(gold, k * 0.3f), FxColor.Glow(gold, k * 0.3f));
				for (int i = 0; i < n; i++) {
					Vector2 s = c + new Vector2(-half + i * 22f, 12f);
					Color dc = FxColor.Glow(i <= p.Index ? col : Color.Gray, k * 0.6f);
					FxPrim.Line(s + new Vector2(-3f, 0f), s + new Vector2(0f, -3f), 1f, dc, dc);
					FxPrim.Line(s + new Vector2(0f, -3f), s + new Vector2(3f, 0f), 1f, dc, dc);
				}
				// The new rune: a ring opening around it.
				float t = MathHelper.Clamp(p.Age / 30f, 0f, 1f);
				Vector2 nc = c + new Vector2(-half + p.Index * 22f, 0f);
				int segs = FxQuality.Segments(14f);
				for (int s = 0; s < segs; s++) {
					float a0 = MathHelper.TwoPi * s / segs, a1 = MathHelper.TwoPi * (s + 1) / segs;
					float r = 8f + 10f * t;
					Color rc = FxColor.Glow(col, k * (1f - t));
					FxPrim.Line(nc + a0.ToRotationVector2() * r, nc + a1.ToRotationVector2() * r, 1.5f, rc, rc);
				}
			}
			FxPrim.Flush();

			if (FxTextures.Runes == null)
				return;
			FxDraw.BeginWorld(Main.spriteBatch);
			if (held) {
				float k = FxSafety.Intensity(Main.myPlayer, me.Center, 48f) * 0.5f;
				HeldCircle.DrawRunes(Main.spriteBatch, me.Center, time, 1f, 1f, FxColor.Glow(gold, k), Vector2.One);
			}
			var origin = new Vector2(FxTextures.RuneSize / 2f);
			foreach (Pop p in pops) {
				NPC npc = Main.npc[p.Npc];
				Vector2 c = RowCenter(npc);
				float fade = Fade(p.Age);
				Color col = TrueNameNet.RuneColor(p.Type);
				float k = FxSafety.Intensity(Main.myPlayer, c, 80f) * fade;
				int n = TrueNames.RuneCount(p.Type);
				float half = (n - 1) * 11f;
				for (int i = 0; i < n; i++) {
					Vector2 s = c + new Vector2(-half + i * 22f, 0f) - Main.screenPosition;
					bool lit = i <= p.Index;
					float scale = 1f;
					if (i == p.Index)
						scale += 0.6f * (1f - MathHelper.Clamp(p.Age / 20f, 0f, 1f));
					Color rc = lit ? FxColor.Glow(col, k) : FxColor.Glow(Color.Gray, k * 0.35f);
					Main.spriteBatch.Draw(FxTextures.Runes, s, FxTextures.RuneFrame(TrueNames.RuneOf(p.Type, i)), rc, 0f, origin, scale, SpriteEffects.None, 0f);
				}
			}
			Main.spriteBatch.End();
		}

		private static float Fade(int age) =>
			age < 10 ? age / 10f : age > PopTicks - 30 ? (PopTicks - age) / 30f : 1f;
	}

	/// <summary>
	/// The book's panel: page list on the left, the open page on the right (rune circle, clues, counters).
	/// M3-UI: a wooden frame sized from the screen; the pages are paper slips on a tray, and the page text is limited to the page's height.
	/// </summary>
	public sealed class TrueNamePanel : UIState
	{
		private const int Pad = 28, HeadH = 40, ListW = 176;

		private WoodFrame root;
		private UIList list;
		private InkScrollbar bar;
		private InkLabel title;
		private TrueNamePageView page;
		private readonly List<(int type, DeskNoteSlip slip)> rows = new();
		private Vector2 laidFor;

		/// <summary>NPC type of the open page, or 0.</summary>
		internal int Open;

		public override void OnInitialize()
		{
			root = new WoodFrame();
			root.HAlign = 0.5f;
			root.SetPadding(0f);
			Append(root);

			title = new InkLabel(ResearchText.Get("TrueName.Title").Value, 1f, Ink.Cream, bold: true) { Shadow = Ink.Dark };
			root.Append(title);

			list = new UIList { ListPadding = 3f };
			list.ManualSortMethod = _ => { };
			root.Append(list);
			bar = new InkScrollbar(list, dark: true);
			list.SetScrollbar(bar);
			root.Append(bar);

			page = new TrueNamePageView(this);
			root.Append(page);
		}

		private static void Place(UIElement e, float x, float y, float w, float h)
		{
			e.Left.Set(x, 0f);
			e.Top.Set(y, 0f);
			e.Width.Set(w, 0f);
			e.Height.Set(h, 0f);
		}

		private void Relayout()
		{
			Vector2 scr = UiDraw.UiScreen(this);
			laidFor = scr;
			float w = MathHelper.Clamp(scr.X - 40f, 560f, 680f);
			w = System.Math.Min(w, scr.X - 16f);
			float h = MathHelper.Clamp(scr.Y - 130f, 470f, 520f);
			h = System.Math.Min(h, scr.Y - 60f);
			root.Width.Set(w, 0f);
			root.Height.Set(h, 0f);
			root.Top.Set(System.Math.Max(56f, System.Math.Min((scr.Y - h) * 0.38f, scr.Y - h - 16f)), 0f);
			int lh = (int)System.MathF.Ceiling(UiDraw.LineHeight(1f)); // M5 B: scale 1 text, heights follow the measured line height
			int plaqueH = System.Math.Max(30, lh + 6);
			int mainTop = Pad + System.Math.Max(HeadH, plaqueH + 10), mainH = (int)h - Pad - mainTop;
			int rightX = Pad + ListW + 10;
			root.Plaque = new Rectangle(Pad, Pad, (int)(UiDraw.Width(title.Text, 1f) + 40f), plaqueH);
			root.Trays.Clear();
			root.Trays.Add(new Rectangle(Pad, mainTop, ListW, mainH));
			root.Trays.Add(new Rectangle(rightX, mainTop, (int)w - Pad - rightX, mainH));
			Place(title, Pad + 20f, Pad + (plaqueH - lh) / 2f + 1f, UiDraw.Width(title.Text, 1f), lh);
			Place(list, Pad + 6f, mainTop + 6f, ListW - 12f - 14f, mainH - 12f);
			Place(bar, Pad + ListW - 6f - 12f, mainTop + 6f, 12f, mainH - 12f);
			Place(page, rightX + 8f, mainTop + 6f, w - Pad - rightX - 16f, mainH - 12f);
			Recalculate();
		}

		/// <summary>The book grows when a clue or a move is actually seen.</summary>
		internal static List<int> Pages(Player player) =>
			TrueNamePlayer.BossesSeen(player)
				.Concat(player.Research().Clues.Current().Select(entry => entry.boss))
				.Select(ScanTargets.NpcType).Where(type => type > 0).Distinct().OrderBy(type => type).ToList();

		public override void Update(GameTime gameTime)
		{
			base.Update(gameTime);
			if (laidFor != UiDraw.UiScreen(this) || root.Trays.Count == 0)
				Relayout();
			Player player = Main.LocalPlayer;
			List<int> pages = Pages(player);
			if (!pages.SequenceEqual(rows.Select(r => r.type))) {
				list.Clear();
				rows.Clear();
				foreach (int type in pages) {
					int t = type;
					var slip = new DeskNoteSlip("", () => {
						Open = t;
						SoundEngine.PlaySound(SoundID.MenuTick);
					});
					rows.Add((t, slip));
					list.Add(slip);
				}
				list.Recalculate();
				if (!pages.Contains(Open))
					Open = pages.FirstOrDefault();
			}
			foreach ((int type, DeskNoteSlip slip) in rows)
				slip.Set($"{Lang.GetNPCNameValue(type)}  {TrueNames.Lit(player, type)}/{TrueNames.RuneCount(type)}", TrueNames.Lit(player, type) >= TrueNames.RuneCount(type), true, false, Open == type);
			FrameClock.HoldMouse(root.GetDimensions().ToRectangle().Contains(Main.MouseScreen.ToPoint()));
		}

		public override void Draw(SpriteBatch spriteBatch)
		{
			FrameClock.HoldMouse(root.GetDimensions().ToRectangle().Contains(Main.MouseScreen.ToPoint())); // M3 R4: vanilla clears it every draw frame
			base.Draw(spriteBatch);
		}
	}

	/// <summary>One page: a turning circle with the boss's runes (lit ones in its colour), then clues and counters.</summary>
	internal sealed class TrueNamePageView : UIElement
	{
		private readonly TrueNamePanel panel;

		public TrueNamePageView(TrueNamePanel panel) => this.panel = panel;

		private static void Ring(SpriteBatch sb, Vector2 c, float r, float w, Color col, int segs, float rot = 0f)
		{
			for (int s = 0; s < segs; s++) {
				float a0 = rot + MathHelper.TwoPi * s / segs, a1 = rot + MathHelper.TwoPi * (s + 1) / segs;
				ResearchPanel.DrawLine(sb, c + a0.ToRotationVector2() * r, c + a1.ToRotationVector2() * r, w, col);
			}
		}

		private static void StarPoly(SpriteBatch sb, Vector2 c, float r, int n, int skip, float w, Color col, float rot)
		{
			for (int i = 0; i < n; i++) {
				float a0 = rot + MathHelper.TwoPi * i / n - MathHelper.PiOver2;
				float a1 = rot + MathHelper.TwoPi * ((i + skip) % n) / n - MathHelper.PiOver2;
				ResearchPanel.DrawLine(sb, c + a0.ToRotationVector2() * r, c + a1.ToRotationVector2() * r, w, col);
			}
		}

		protected override void DrawSelf(SpriteBatch sb)
		{
			Player player = Main.LocalPlayer;
			int type = panel.Open;
			CalculatedStyle d = GetDimensions();
			if (type <= 0) {
				UiDraw.Border(sb, UiDraw.Ellipsize(ResearchText.Get("TrueName.Empty").Value, d.Width - 16f, 1f), d.Position() + new Vector2(8f, 8f), Color.LightGray);
				return;
			}
			float time = Main.GlobalTimeWrappedHourly;
			Color col = TrueNameNet.RuneColor(type);
			Color gold = AspectRegistry.Get(AspectRegistry.Order).Color;
			int n = TrueNames.RuneCount(type);
			int lit = TrueNames.Lit(player, type);
			Vector2 c = d.Position() + new Vector2(d.Width / 2f, 122f);

			UiDraw.Border(sb, UiDraw.Ellipsize(Lang.GetNPCNameValue(type), d.Width - 16f, 1f), d.Position() + new Vector2(d.Width / 2f, 4f), col, 0.5f, 0f);
			int segs = FxQuality.Segments(100f);
			Ring(sb, c, 104f, 2f, gold * 0.7f, segs);
			Ring(sb, c, 96f, 1f, gold * 0.35f, segs);
			Ring(sb, c, 56f, 1.2f, col * 0.5f, segs, time * 0.1f);
			StarPoly(sb, c, 94f, 8, 3, 1f, col * (0.25f + 0.35f * lit / n), time * 0.12f);
			StarPoly(sb, c, 54f, 5, 2, 1f, gold * 0.3f, -time * 0.2f);
			for (int t = 0; t < 32; t++) {
				float a = MathHelper.TwoPi * t / 32 - time * 0.05f;
				ResearchPanel.DrawLine(sb, c + a.ToRotationVector2() * 98f, c + a.ToRotationVector2() * (t % 4 == 0 ? 108f : 102f), 1f, gold * 0.5f);
			}

			if (FxTextures.Runes != null && FxTextures.Glow != null) {
				var origin = new Vector2(FxTextures.RuneSize / 2f);
				for (int i = 0; i < n; i++) {
					float a = MathHelper.TwoPi * i / n - MathHelper.PiOver2;
					Vector2 p = c + a.ToRotationVector2() * 78f;
					bool on = i < lit;
					if (on) {
						float pulse = 0.75f + 0.25f * System.MathF.Sin(time * 3f + i);
						sb.Draw(FxTextures.Glow, p, null, FxColor.Glow(col, 0.55f * pulse), 0f, FxTextures.Glow.Size() / 2f, 0.7f, SpriteEffects.None, 0f);
						ResearchPanel.DrawLine(sb, c + a.ToRotationVector2() * 58f, p - a.ToRotationVector2() * 12f, 1f, col * 0.5f);
					}
					Color rc = on ? Color.Lerp(col, Color.White, 0.3f) : new Color(70, 65, 90);
					sb.Draw(FxTextures.Runes, p, FxTextures.RuneFrame(TrueNames.RuneOf(type, i)), rc, 0f, origin, 1.6f, SpriteEffects.None, 0f);
				}
			}
			UiDraw.Border(sb, $"{lit}/{n}", c, lit >= n ? gold : Color.White, 0.5f, 0.5f);

			// Clues and counters under the circle.
			float y = c.Y + 118f;
			float x = d.X + 8f;
			Signature sig = Signatures.Get(type);
			float lineH = UiDraw.LineHeight(1f) + 4f;
			float room = d.Width - 16f;
			if (sig == null) {
				var gift = VisitorMaterial.For(type);
				if (gift != null) {
					bool learned = player.Arcane().IsUnlocked(gift.Glyph.ResearchId);
					string status = ResearchText.Format(learned ? "TrueName.Studied" : "TrueName.Study", gift.Glyph.DisplayName.Value);
					UiDraw.Border(sb, UiDraw.Ellipsize(status, room, 1f), new Vector2(x, y), col);
					y += lineH;
					if (lit >= (n + 1) / 2) {
						foreach (string advice in UiDraw.Wrap(gift.Observation, room, 1f)) {
							if (y + 2 * lineH > d.Y + d.Height)
								break;
							UiDraw.Border(sb, advice, new Vector2(x, y), Color.White);
							y += lineH;
						}
					}
				}
				string verse = ResearchText.Format("TrueName.NoSig", player.GetModPlayer<TrueNamePlayer>().LitInWorld(4));
				UiDraw.Border(sb, UiDraw.Ellipsize(verse, room, 1f), new Vector2(x, y), Color.LightGray);
				return;
			}
			IReadOnlyCollection<int> clues = SignatureClues.Known(player, type);
			string shown = string.Join(" ", clues.Select(a => AspectRegistry.Get(a).DisplayName.Value));
			int hidden = System.Math.Max(0, sig.Aspects.Length - clues.Count);
			string clueLine = ResearchText.Format("TrueName.Clues", (shown + string.Concat(Enumerable.Repeat(" ?", hidden))).Trim());
			UiDraw.Border(sb, UiDraw.Ellipsize(clueLine, room, 1f), new Vector2(x, y), Color.White);
			y += lineH;
			string hint = lit >= (n + 1) / 2 ? ResearchText.Get("TrueName.HalfDone").Value : ResearchText.Format("TrueName.HalfHint", (n + 1) / 2 - lit);
			string match = SigilAdvice.BagHint(player, sig, clues);
			UiDraw.Border(sb, UiDraw.Ellipsize(match ?? hint, room, 1f), new Vector2(x, y), match == null ? Color.LightGray : new Color(150, 235, 175));
			y += lineH;
			ResearchPlayer rp = player.Research();
			string key = ScanTargets.NpcKey(type);
			foreach (((string boss, string counter), int times) in rp.Counters) {
				if (boss != key)
					continue;
				if (y + lineH > d.Y + d.Height)
					break; // no room left in the panel: the rest would be drawn over the frame
				string buff = ModContent.TryFind(counter, out ModBuff b) ? Lang.GetBuffName(b.Type) : counter;
				UiDraw.Border(sb, UiDraw.Ellipsize(ResearchText.Format("TrueName.Counter", buff, times), room, 1f), new Vector2(x, y), new Color(255, 220, 140));
				y += lineH;
			}
		}
	}

	/// <summary>Hosts <see cref="TrueNamePanel"/>; client only (same pattern as the codex).</summary>
	public sealed class TrueNameUISystem : ModSystem
	{
		private static UserInterface ui;
		private static TrueNamePanel panel;

		public static bool IsOpen => ui?.CurrentState != null;

		public override void Load()
		{
			if (!Main.dedServ)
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
				panel = new TrueNamePanel();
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
			layers.Insert(idx, new LegacyGameInterfaceLayer("ArcaneResonance: True Name Book", () => {
				if (ui.CurrentState != null)
					ui.Draw(Main.spriteBatch, new GameTime());
				return true;
			}, InterfaceScaleType.UI));
		}

		public override void OnWorldUnload() => ui?.SetState(null);
	}
}
