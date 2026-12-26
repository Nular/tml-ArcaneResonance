using System;
using System.Collections.Generic;
using System.IO;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Save;
using ArcaneResonance.Content.Alchemy;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>
	/// 字形书 (chosen-design 9, 11.1): up to 6 slots, open count by binding tier (<see cref="Tier"/>, M3 5.2,
	/// <see cref="SpellBalance.SlotsNow"/>), each holding a 页 (M3-g1, m3-glyph-combo 3: a left-to-right sequence of
	/// up to 12 glyphs, read a few sentences at a time — <see cref="GlyphPage"/>); an optional book core crystal.
	/// Left: hold to charge 1-3 stages, release to cast the page's next release. Right (in the world): next slot.
	/// In the inventory: right-click = next preset single-sentence page for the active slot; with a crystal on the
	/// cursor = set the core; Shift + right-click = take the core out. Data lives on the item (save + NetSend).
	/// M3-g1 (design 10 step 1, 7.4): save v4, "pages" replaces "chains"; a v1-v3 book's old chains are not converted
	/// (已定问题 5 — characters can be rebuilt during development), its slots simply start on the default pages below.
	/// </summary>
	public sealed class GlyphBook : ModItem
	{
		/// <summary>
		/// "投射·触发·分裂 → 落雷·点燃·范围｜..." for a whole page (m3-glyph-combo 9's tooltip format): walks the page's
		/// own token order release by release (same loop <see cref="GlyphPage.Check"/>'s 建议 2 and the assembly UI's
		/// preview use) so a 触发/定时 sentence's sub-clause shows its "→" arrow, not just a flat sentence list.
		/// </summary>
		private static string PageDisplay(GlyphPage.Parsed parsed, int tier)
		{
			if (parsed.Sentences.Length == 0)
				return "";
			var sb = new System.Text.StringBuilder();
			int cursor = 0;
			for (int guard = 0; guard <= parsed.Tokens.Length; guard++) {
				GlyphPage.Release rel = GlyphPage.PlanRelease(parsed, tier, cursor);
				if (rel.Sentences.Length == 0)
					break;
				if (sb.Length > 0)
					sb.Append('｜');
				sb.Append(GlyphPage.DisplayText(rel.Sentences, rel.Subs));
				if (rel.Final)
					break;
				cursor = rel.NextCursor;
			}
			return sb.ToString();
		}

		private static GlyphId[][] DefaultSeals()
		{
			var s = new GlyphId[SpellBalance.Slots][];
			for (int i = 0; i < s.Length; i++)
				s[i] = new[] { GlyphId.None, GlyphId.None };
			return s;
		}

		private static GlyphId[][] DefaultPages()
		{
			var p = new GlyphId[SpellBalance.Slots][];
			p[0] = GlyphPage.OfSingle(SpellChain.Presets[0]);
			p[1] = GlyphPage.OfSingle(SpellChain.Presets[1]);
			// Leave two cells for experimenting. The fourth page demonstrates two successive releases.
			p[2] = GlyphPage.OfSingle(new SpellChain(GlyphId.Bolt));
			p[3] = GlyphPage.OfSingle(SpellChain.Presets[0]);
			p[3][2] = GlyphId.Bolt;
			p[3][3] = GlyphId.Push;
			for (int s = 4; s < p.Length; s++)
				p[s] = GlyphPage.OfSingle(SpellChain.Presets[0]);
			return p;
		}

		private GlyphId[][] pages = DefaultPages();
		/// <summary>M3-g5 / T2-G (m3-glyph-combo 7.4 "seals"): <see cref="SpellBalance.MaxSealSlots"/> seal glyphs per page; only the first <see cref="SpellBalance.SealSlotsFor"/> are in play at the current tier.</summary>
		private GlyphId[][] seals = DefaultSeals();
		private byte active;
		private byte tier = 1;
		private static uint lockedMessageTick;

		public CrystalData Core { get; private set; }

		public int ActiveSlot => active;

		/// <summary>装订阶 1-8 (M3 5.7.2: 铅阶..精粹阶). A fresh or M2 book is 1; only a rebinding rite (S3b) or the debugger raises it.</summary>
		public byte Tier => tier;

		/// <summary>Debug only (no player-facing way to change the tier exists yet, Q2's rite is S3b): sets the binding tier directly.</summary>
		public void DebugSetTier(int newTier) => tier = (byte)Math.Clamp(newTier, 1, SpellBalance.BindingDamage.Length);

		/// <summary>Debug only (T2-G's "字形全套" action): sets the tier and writes pages and seals directly, skipping every check (the debugger is the only caller).</summary>
		public void DebugFill(int newTier, GlyphId[][] debugPages, GlyphId[][] debugSeals)
		{
			DebugSetTier(newTier);
			for (int s = 0; s < SpellBalance.Slots; s++) {
				if (s < debugPages.Length) {
					var padded = new GlyphId[GlyphPage.MaxCells];
					for (int i = 0; i < padded.Length; i++)
						padded[i] = i < debugPages[s].Length ? debugPages[s][i] : GlyphId.None;
					pages[s] = padded;
				}
				if (s < debugSeals.Length) {
					for (int c = 0; c < SpellBalance.MaxSealSlots; c++)
						seals[s][c] = c < debugSeals[s].Length ? debugSeals[s][c] : GlyphId.None;
				}
			}
		}

		/// <summary>
		/// M3 S3b (design 5.7.5): the rebinding rite's result. Raises the tier by exactly one; pages, book core and
		/// the selected slot are untouched (单物品方案不需要复制). False (no-op) if newTier is not tier+1 or out of range.
		/// </summary>
		public bool TryRebind(int newTier)
		{
			if (newTier != tier + 1 || newTier < 1 || newTier > SpellBalance.BindingDamage.Length)
				return false;
			tier = (byte)newTier;
			return true;
		}

		/// <summary>Raw page content of a slot (compact, padded with <see cref="GlyphId.None"/>; m3-glyph-combo 7.4).</summary>
		public GlyphId[] PageOf(int slot) => pages[Math.Clamp(slot, 0, SpellBalance.Slots - 1)];

		public GlyphId[] ActivePage => PageOf(active);

		// ---------- M3-g5 / T2-G: the page's seal slots ----------

		/// <summary>Raw seal cells of a page (length <see cref="SpellBalance.MaxSealSlots"/>); only the first <see cref="SpellBalance.SealSlotsFor"/> count.</summary>
		public GlyphId[] SealsOf(int slot) => seals[Math.Clamp(slot, 0, SpellBalance.Slots - 1)];

		/// <summary>True when the page carries this seal in a seal slot this book's tier actually has open.</summary>
		public bool HasSeal(int slot, GlyphId seal)
		{
			GlyphId[] cells = SealsOf(slot);
			int open = Math.Min(cells.Length, SpellBalance.SealSlotsFor(tier));
			for (int i = 0; i < open; i++) {
				if (cells[i] == seal)
					return true;
			}
			return false;
		}

		public bool ActiveHasSeal(GlyphId seal) => HasSeal(active, seal);

		/// <summary>M4 T2-B: the ultimate seal in an open cell of the active page, or <see cref="GlyphId.None"/>. A book carries at most one ultimate in all (m4-systems 3.2).</summary>
		public GlyphId ActiveUltimate()
		{
			GlyphId[] cells = SealsOf(active);
			int open = Math.Min(cells.Length, SpellBalance.SealSlotsFor(tier));
			for (int i = 0; i < open; i++) {
				if (GlyphTable.Get(cells[i])?.Ultimate == true)
					return cells[i];
			}
			return GlyphId.None;
		}

		/// <summary>True when any seal cell of the book, open or not, holds an ultimate other than the one in (<paramref name="slot"/>, <paramref name="cell"/>).</summary>
		public bool HasOtherUltimate(int slot, int cell)
		{
			for (int s = 0; s < seals.Length; s++) {
				for (int i = 0; i < seals[s].Length; i++) {
					if ((s != slot || i != cell) && GlyphTable.Get(seals[s][i])?.Ultimate == true)
						return true;
				}
			}
			return false;
		}

		/// <summary>
		/// Puts <paramref name="seal"/> (or <see cref="GlyphId.None"/> to empty the cell) into one seal cell of a page, same refuse-or-write contract
		/// as <see cref="SetPage"/>: the slot must be open, the cell must exist at this tier, the glyph must be a seal the player has researched
		/// and not already on that page. False (no change) otherwise.
		/// </summary>
		public bool SetSeal(int slot, int cell, GlyphId seal, Player player)
		{
			if (slot < 0 || slot >= SpellBalance.SlotsNow(tier) || cell < 0 || cell >= SpellBalance.SealSlotsFor(tier))
				return false;
			if (seal != GlyphId.None) {
				GlyphDef def = GlyphTable.Get(seal);
				if (def == null || def.Kind != GlyphKind.Seal || (player != null && !player.Arcane().IsUnlocked(def.ResearchId)))
					return false;
				for (int i = 0; i < seals[slot].Length; i++) {
					if (i != cell && seals[slot][i] == seal)
						return false;
				}
				if (def.Ultimate && HasOtherUltimate(slot, cell)) // M4 T2-B: one ultimate per book, not one per page
					return false;
			}
			seals[slot][cell] = seal;
			return true;
		}

		/// <summary>
		/// 转魔: the effect glyph this page's 转魔 seal adds to every sentence, from the book core's main aspect; <see cref="GlyphId.None"/> without the seal or without a core.
		/// </summary>
		public GlyphId ConvertGlyphOf(int slot) =>
			HasSeal(slot, GlyphId.Convert) && !Core.IsEmpty ? SpellBalance.ConvertGlyph(Core.AspectA) : GlyphId.None;

		/// <summary>A slot's page parsed with this book's head slots and its 转魔 seal merged in: what casting, the tooltip and the preview all read.</summary>
		public GlyphPage.Parsed ParsedOf(int slot) =>
			GlyphPage.Parse(PageOf(slot), SpellBalance.PageHeadSlotsFor(tier)).WithConvert(ConvertGlyphOf(slot));

		/// <summary>评审必改 4: identifies this slot's page and binding tier; <see cref="CastingPlayer"/> resets a read cursor whose key changed.</summary>
		public int PageKey(int slot)
		{
			GlyphId[] page = PageOf(slot);
			int h = 17 * 31 + tier;
			for (int i = 0; i < page.Length; i++)
				h = h * 31 + (int)page[i];
			// M3-g5: a changed seal (or core, for 转魔) changes what the page reads, so the cursor starts over too.
			foreach (GlyphId s in SealsOf(slot))
				h = h * 31 + (int)s;
			h = h * 31 + (int)ConvertGlyphOf(slot);
			return h;
		}

		public int ActiveCursor(Player player) => player?.Casting().CursorOf(active, PageKey(active)) ?? 0;

		/// <summary>Parses the active slot's page with this book's current head-slot count (m3-glyph-combo 3.3).</summary>
		public GlyphPage.Parsed ActiveParsed => ParsedOf(active);

		/// <summary>
		/// For the (not yet rewritten) assembly UI and the debugger: writes a page after <see cref="GlyphPage.Check"/>
		/// passes (false, no-op, otherwise — same "refuse, do not half-write" contract <see cref="SetChain"/> had).
		/// </summary>
		public bool SetPage(int slot, ReadOnlySpan<GlyphId> page, Player player)
		{
			if (slot < 0 || slot >= SpellBalance.SlotsNow(tier) || page.Length == 0 || page.Length > GlyphPage.MaxCells)
				return false;
			var padded = new GlyphId[GlyphPage.MaxCells];
			for (int i = 0; i < padded.Length; i++)
				padded[i] = i < page.Length ? page[i] : GlyphId.None;
			if (GlyphPage.Check(padded, player, tier, out _) != PageProblem.None)
				return false;
			pages[slot] = padded;
			return true;
		}

		public override void SetDefaults()
		{
			Item.width = 28;
			Item.height = 30;
			Item.DamageType = DamageClass.Magic;
			Item.damage = SpellBalance.BindingDamageFor(1); // a freshly crafted book starts at tier 1; ModifyWeaponDamage covers loaded/higher tiers
			Item.knockBack = 3f;
			Item.useTime = SpellBalance.UseTime;
			Item.useAnimation = SpellBalance.UseTime;
			Item.useStyle = ItemUseStyleID.Shoot;
			Item.channel = true;
			Item.noMelee = true;
			Item.autoReuse = false;
			Item.mana = 0; // paid on release by SpellCaster, per stage
			Item.shoot = ModContent.ProjectileType<GlyphChargeProj>();
			Item.shootSpeed = 1f;
			Item.rare = ItemRarityID.Blue;
			Item.value = Item.sellPrice(silver: 50);
		}

		// ---------- M3 S3c (design 5.7.2/8 节): the book's sprite follows its binding tier ----------

		private static readonly Asset<Texture2D>[] tierTex = new Asset<Texture2D>[SpellBalance.BindingDamage.Length];

		private static Texture2D TierTexture(int t)
		{
			int i = Math.Clamp(t, 1, tierTex.Length) - 1;
			tierTex[i] ??= ModContent.Request<Texture2D>($"ArcaneResonance/Content/Glyphs/GlyphBookTier{i + 1}");
			return tierTex[i].Value;
		}

		public override bool PreDrawInInventory(SpriteBatch spriteBatch, Vector2 position, Rectangle frame, Color drawColor, Color itemColor, Vector2 origin, float scale)
		{
			Texture2D tex = TierTexture(tier);
			spriteBatch.Draw(tex, position, null, drawColor, 0f, tex.Size() / 2f, scale, SpriteEffects.None, 0f);
			return false;
		}

		public override bool PreDrawInWorld(SpriteBatch spriteBatch, Color lightColor, Color alphaColor, ref float rotation, ref float scale, int whoAmI)
		{
			Texture2D tex = TierTexture(tier);
			Vector2 drawOrigin = tex.Size() / 2f;
			Vector2 drawPosition = Item.Bottom - Main.screenPosition - new Vector2(0, drawOrigin.Y);
			spriteBatch.Draw(tex, drawPosition, null, alphaColor, rotation, drawOrigin, scale, SpriteEffects.None, 0f);
			return false;
		}

		public override void Unload() => Array.Clear(tierTex);

		public override bool AltFunctionUse(Player player) => true;

		/// <summary>M3 5.4: the book's own damage follows its binding tier, not the vanilla Item.damage set once in SetDefaults.</summary>
		public override void ModifyWeaponDamage(Player player, ref StatModifier damage)
		{
			int target = SpellBalance.BindingDamageFor(tier);
			if (target != Item.damage)
				damage.Base += target - Item.damage;
		}

		// Saves and network packets have no owner when read. Recheck the current reader and world
		// before charging and again on release (the player can switch books while charging).
		internal PageProblem CheckPage(int slot, Player player) => CheckPage(slot, player, out _);

		internal PageProblem CheckPage(int slot, Player player, out GlyphDef missing)
		{
			missing = null;
			if (slot < 0 || slot >= SpellBalance.SlotsNow(tier))
				return PageProblem.TooLong;
			PageProblem problem = GlyphPage.Check(pages[slot], player, tier, out int index);
			if (problem != PageProblem.None) {
				if (problem == PageProblem.NotResearched && index >= 0)
					missing = GlyphTable.Get(pages[slot][index]);
				return problem;
			}
			for (int i = 0; i < SpellBalance.SealSlotsFor(tier); i++) {
				GlyphId seal = seals[slot][i];
				if (seal == GlyphId.None)
					continue;
				GlyphDef def = GlyphTable.Get(seal);
				if (def?.Kind != GlyphKind.Seal || !player.Arcane().IsUnlocked(def.ResearchId)) {
					missing = def;
					return PageProblem.NotResearched;
				}
			}
			return PageProblem.None;
		}

		public override bool CanUseItem(Player player)
		{
			if (player.altFunctionUse == 2) {
				Item.useTime = Item.useAnimation = 12;
				return true;
			}
			if (player.whoAmI != Main.myPlayer) {
				Item.useTime = Item.useAnimation = SpellBalance.UseTime;
				return true;
			}
			if (active >= SpellBalance.SlotsNow(tier))
				active = 0;
			// M3-g1: peek at the release the page's cursor would read right now, so useTime/useAnimation (the vanilla
			// cooldown that paces the next press) and the mana gate both match this release, not the old flat UseTime.
			PageProblem problem = CheckPage(active, player, out GlyphDef missing);
			if (problem != PageProblem.None) {
				Item.useTime = Item.useAnimation = SpellBalance.UseTime;
				if (Main.GameUpdateCount - lockedMessageTick > 60) {
					lockedMessageTick = Main.GameUpdateCount;
					string message = problem == PageProblem.TooLong
						? UI.GlyphUIText.Format("Problem.TooLong", SpellBalance.PageCapacityNow(tier))
						: GlyphText.Locked.Value;
					if (missing != null)
						message = UI.GlyphUIText.Format("HoverLocked", missing.DisplayName.Value) + "  " + message;
					Main.NewText(message, Color.Orange);
				}
				return false;
			}
			GlyphPage.Release rel = SpellCaster.PeekRelease(player, this, out _);
			if (rel.Sentences.Length == 0)
				return false;
			Item.useTime = Item.useAnimation = Math.Max(1, rel.Final ? Math.Max(rel.Delay, SpellBalance.MinCycle) : rel.Delay);
			// M3-g5 契约: below half life the page cannot be cast (it never kills, m3-systems 5.2).
			if (!SpellCaster.PactAllows(player, this)) {
				if (Main.GameUpdateCount - lockedMessageTick > 60) {
					lockedMessageTick = Main.GameUpdateCount;
					Main.NewText(M3GText.Get("Pact.TooWeak", "The Pact seal will not answer below half life.").Value, Color.Orange);
				}
				return false;
			}
			return SpellCaster.Affordable(player, this, rel, 1) || (player.manaFlower && !ActiveHasSeal(GlyphId.NameSeal));
		}

		public override bool? UseItem(Player player)
		{
			if (player.altFunctionUse == 2 && player.whoAmI == Main.myPlayer && player.ItemAnimationJustStarted) {
				active = (byte)((active + 1) % SpellBalance.SlotsNow(tier));
				GlyphPage.Parsed parsed = ActiveParsed;
				SpellChain preview = parsed.Sentences.Length > 0 ? parsed.Sentences[0] : SpellChain.Presets[0];
				var look = new SpellLook(new SpellCode(preview, 1, SpellCaster.ColorAspect(preview, Core), false));
				CombatText.NewText(player.Hitbox, look.Main, GlyphText.SlotSwitched.Format(active + 1, PageDisplay(parsed, tier)));
				Terraria.Audio.SoundEngine.PlaySound(SoundID.MenuTick, player.Center);
				if (Main.netMode == NetmodeID.MultiplayerClient)
					NetMessage.SendData(MessageID.SyncEquipment, -1, -1, null, player.whoAmI, player.selectedItem);
			}
			return null;
		}

		public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
		{
			if (player.altFunctionUse == 2)
				return false;
			foreach (Projectile p in Main.ActiveProjectiles) {
				if (p.owner == player.whoAmI && p.type == type)
					return false; // already charging
			}
			GlyphPage.Release rel = SpellCaster.PeekRelease(player, this, out _);
			SpellChain preview = rel.Sentences.Length > 0 ? rel.Sentences[0] : SpellChain.Presets[0];
			var code = new SpellCode(preview, 1, SpellCaster.ColorAspect(preview, Core), false);
			Vector2 aim = (Main.MouseWorld - player.MountedCenter).SafeNormalize(Vector2.UnitX * player.direction);
			Projectile.NewProjectile(source, player.MountedCenter, aim, type, 0, 0f, player.whoAmI, code.PackChain(), 0f, code.PackMeta());
			return false;
		}

		public override void UpdateInventory(Player player)
		{
			// Design A.3: the book comes with the opening glyphs (Bolt, Ignite, Push).
			if (player.whoAmI != Main.myPlayer)
				return;
			ArcanePlayer ap = player.Arcane();
			List<string> learned = null;
			foreach (GlyphId g in GlyphTable.Starter) {
				if (ap.Unlock(GlyphTable.Get(g).ResearchId))
					(learned ??= new()).Add(GlyphTable.Get(g).DisplayName.Value);
			}
			if (learned != null)
				Main.NewText(GlyphText.StarterLearned.Format(string.Join("、", learned)), new Color(255, 214, 120));
		}

		// ---------- inventory right-click: pages and core ----------

		public override bool CanRightClick() => true;

		public override bool ConsumeItem(Player player) => false;

		public override void RightClick(Player player)
		{
			if (player.whoAmI != Main.myPlayer)
				return;
			Item cursor = Main.mouseItem;
			// Book core rules (research, lowest tier) come from the shared BookCore interface (M1-B report 2.4).
			if (BookCore.TryGet(cursor, out CrystalData picked)) {
				if (!BookCore.CanUse(player)) {
					Main.NewText(GlyphText.CoreNeedsResearch.Value, Color.Orange);
					return;
				}
				CrystalData old = Core;
				Core = picked;
				cursor.stack--;
				if (cursor.stack <= 0)
					cursor.TurnToAir();
				if (!old.IsEmpty)
					GiveCrystal(player, old);
				Main.NewText(GlyphText.CoreInserted.Format(Core.AspectText), Core.Color);
				Terraria.Audio.SoundEngine.PlaySound(SoundID.Item4 with { Volume = 0.5f });
				return;
			}
			if (PlayerInput.Triggers.Current.SmartSelect || Main.keyState.PressingShift()) {
				if (!Core.IsEmpty) {
					GiveCrystal(player, Core);
					Core = default;
					Main.NewText(GlyphText.CoreRemoved.Value);
				}
				return;
			}
			if (TryCyclePreset(player, out SpellChain preset)) {
				Main.NewText(GlyphText.PresetChanged.Format(active + 1, preset.DisplayText), new Color(255, 214, 120));
				Terraria.Audio.SoundEngine.PlaySound(SoundID.MenuTick);
			}
		}

		internal bool TryCyclePreset(Player player, out SpellChain preset)
		{
			preset = default;
			if (active >= SpellBalance.SlotsNow(tier))
				active = 0;
			int current = CurrentPresetIndex();
			for (int step = 1; step <= SpellChain.Presets.Length; step++) {
				int next = ((current < 0 ? -1 : current) + step + SpellChain.Presets.Length) % SpellChain.Presets.Length;
				SpellChain c = SpellChain.Presets[next];
				if (next == current || !c.IsUnlockedFor(player))
					continue;
				GlyphId[] candidate = GlyphPage.OfSingle(c);
				if (UsedByOtherSlot(candidate) || !SetPage(active, candidate, player))
					continue;
				preset = c;
				return true;
			}
			return false;
		}

		private int CurrentPresetIndex()
		{
			GlyphId[] activePage = ActivePage;
			for (int i = 0; i < SpellChain.Presets.Length; i++) {
				if (PagesEqual(activePage, GlyphPage.OfSingle(SpellChain.Presets[i])))
					return i;
			}
			return -1;
		}

		private static bool PagesEqual(GlyphId[] a, GlyphId[] b)
		{
			for (int i = 0; i < GlyphPage.MaxCells; i++) {
				if (a[i] != b[i])
					return false;
			}
			return true;
		}

		private bool UsedByOtherSlot(GlyphId[] page)
		{
			// Closed slots still store defaults. They must not reserve a preset the player wants back.
			for (int s = 0; s < SpellBalance.SlotsNow(tier); s++) {
				if (s != active && PagesEqual(pages[s], page))
					return true;
			}
			return false;
		}

		private static void GiveCrystal(Player player, CrystalData data)
		{
			var item = new Item(ModContent.ItemType<ArcaneCrystal>());
			((ArcaneCrystal)item.ModItem).SetData(data);
			player.QuickSpawnItem(player.GetSource_Misc("GlyphBookCore"), item, 1);
		}

		// ---------- tooltip ----------

		/// <summary>"回响、超载" for the seals a page carries in the slots this tier has open; empty when none.</summary>
		private string SealText(int slot)
		{
			var names = new List<string>();
			GlyphId[] cells = SealsOf(slot);
			for (int i = 0; i < Math.Min(cells.Length, SpellBalance.SealSlotsFor(tier)); i++) {
				if (cells[i] != GlyphId.None)
					names.Add(GlyphTable.Get(cells[i]).DisplayName.Value);
			}
			return string.Join("、", names);
		}

		public override void ModifyTooltips(List<TooltipLine> tooltips)
		{
			Player player = Main.LocalPlayer;
			int open = SpellBalance.SlotsNow(tier);
			tooltips.Add(new TooltipLine(Mod, "GlyphBinding", GlyphText.BindingLine.Format(
				GlyphText.TierNames[tier - 1].Value, tier, SpellBalance.BindingBaseDps(tier), SpellBalance.ManaMultiplierFor(tier)))
			{ OverrideColor = new Color(220, 200, 140) });
			// M3 S3c (design 5.7.4 step 0): "下一阶：？" until that tier's stage gate is met, then its name.
			if (tier < SpellBalance.BindingDamage.Length) {
				string next = BindingStage.NextOpen(tier) ? GlyphText.TierNames[tier].Value : GlyphText.NextTierUnknown.Value;
				tooltips.Add(new TooltipLine(Mod, "GlyphNextTier", GlyphText.NextTierLine.Format(next)) { OverrideColor = new Color(180, 170, 150) });
			}
			for (int s = 0; s < SpellBalance.Slots; s++) {
				string mark = s == active ? GlyphText.ActiveMark.Value : "";
				if (s >= open) {
					tooltips.Add(new TooltipLine(Mod, "GlyphSlot" + s, UI.GlyphUIText.ClosedPage(s)) { OverrideColor = Color.Gray });
					continue;
				}
				GlyphPage.Parsed parsed = ParsedOf(s);
				PageProblem problem = CheckPage(s, player);
				bool unlocked = problem == PageProblem.None;
				string display = PageDisplay(parsed, tier);
				string text = problem == PageProblem.TooLong
					? GlyphText.SlotLine.Format(mark, s + 1, UI.GlyphUIText.Format("Problem.TooLong", SpellBalance.PageCapacityNow(tier)))
					: (unlocked ? GlyphText.SlotLine : GlyphText.SlotLocked).Format(mark, s + 1, display);
				Color color = Color.Gray;
				if (unlocked) {
					color = Color.LightGray;
					if (s == active && parsed.Sentences.Length > 0) {
						SpellChain first = parsed.Sentences[0];
						var look = new SpellLook(new SpellCode(first, 1, SpellCaster.ColorAspect(first, Core), false));
						color = look.Main;
					}
				}
				tooltips.Add(new TooltipLine(Mod, "GlyphSlot" + s, text) { OverrideColor = color });
				// M3-g5: the page's seals, one short indented line, only for a tier that has seal slots and a page that carries one.
				string sealText = SealText(s);
				if (sealText.Length > 0)
					tooltips.Add(new TooltipLine(Mod, "GlyphSeal" + s, M3GText.Get("Tooltip.Seals", "  Seals: {0}").Format(sealText)) { OverrideColor = new Color(190, 170, 230) });
			}
			GlyphPage.Release rel = GlyphPage.PlanRelease(ActiveParsed, tier, ActiveCursor(Main.LocalPlayer));
			int m1 = SpellCaster.ManaCost(rel, tier, 1, Core);
			int m2 = SpellCaster.ManaCost(rel, tier, 2, Core);
			int m3 = SpellCaster.ManaCost(rel, tier, 3, Core);
			int maxProj = 0;
			foreach (SpellChain c in rel.Sentences)
				maxProj += SpellBalance.MaxProjectiles(c);
			foreach (SubClause sub in rel.Subs) {
				for (SubClause s = sub; s != null; s = s.Sub)
					maxProj += SpellBalance.MaxProjectiles(s.Chain);
			}
			tooltips.Add(new TooltipLine(Mod, "GlyphStats", GlyphText.StatsLine.Format(m1, m2, m3, maxProj)));
			// M4 T2-B: the ultimate on the active page and its cooldown (it lets go on the next release held to a full charge).
			GlyphId ult = ActiveUltimate();
			if (ult != GlyphId.None) {
				UltimatePlayer up = player.GetModPlayer<UltimatePlayer>();
				string state = up.Ready ? M4BText.Get("Tooltip.UltimateReady", "ready").Value : M4BText.Get("Tooltip.UltimateWait", "{0} s").Format((up.Cooldown + 59) / 60);
				tooltips.Add(new TooltipLine(Mod, "GlyphUltimate", M4BText.Get("Tooltip.Ultimate", "Ultimate: {0} ({1})").Format(GlyphTable.Get(ult).DisplayName.Value, state)) { OverrideColor = new Color(255, 190, 120) });
			}
			if (Core.IsEmpty)
				tooltips.Add(new TooltipLine(Mod, "GlyphCore", GlyphText.NoCore.Value) { OverrideColor = Color.Gray });
			else {
				SpellChain firstActive = rel.Sentences.Length > 0 ? rel.Sentences[0] : SpellChain.Presets[0];
				string bonus = $"x{SpellCaster.DamageZone(player, firstActive, Core):0.00}";
				tooltips.Add(new TooltipLine(Mod, "GlyphCore", GlyphText.CoreLine.Format(Core.AspectText, Core.Quality, bonus)) { OverrideColor = Core.Color });
			}
			tooltips.Add(new TooltipLine(Mod, "GlyphControls", GlyphText.Controls.Value) { OverrideColor = new Color(180, 180, 200) });
			List<string> keys = UI.GlyphAssemblySystem.Keybind?.GetAssignedKeys();
			string hint = keys is { Count: > 0 } && !string.IsNullOrEmpty(keys[0])
				? UI.GlyphUIText.Format("BookHint", keys[0]) : UI.GlyphUIText.Get("BookUnbound").Value;
			tooltips.Add(new TooltipLine(Mod, "GlyphAssembly", hint) { OverrideColor = new Color(180, 180, 200) });
		}

		// ---------- data ----------

		/// <summary>
		/// v1 (M1): "slots" = 3 preset indices. v2 (M2-A2): "chains" = 4 packed chains. v3 (M3 S1, design 5.7.5):
		/// "chains" padded to <see cref="SpellBalance.Slots"/> (6) and a new "tier" byte.
		/// v4 (M3-g1, design 7.4): "pages" (<see cref="SpellBalance.Slots"/> x <see cref="GlyphPage.MaxCells"/> bytes,
		/// flattened) replaces "chains"; an older save's chains are not converted (已定问题 5), every slot just starts
		/// on <see cref="DefaultPages"/> — "tier" and "active" read exactly as before, those keys did not change.
		/// </summary>
		/// <remarks>
		/// v5 (M3-g5 / T2-G, round3-plan 2.4): "seals" = <see cref="SpellBalance.Slots"/> x <see cref="SpellBalance.MaxSealSlots"/> bytes, the seal glyph of
		/// every page (63 = empty). An older book simply has no "seals" key and reads as no seals, so its pages, tier and core come through untouched
		/// and nothing needs a manual rebuild; an unknown or non-seal id in the key reads as empty.
		/// </remarks>
		public const int SaveVersion = 5;

		public override void SaveData(TagCompound tag)
		{
			ArcaneSave.Write(tag, "data", SaveVersion, t => {
				t["pages"] = Flatten(pages);
				t["seals"] = FlattenSeals(seals);
				t["active"] = active;
				t["tier"] = tier;
				if (!Core.IsEmpty)
					t["core"] = Core.Save();
			});
		}

		public override void LoadData(TagCompound tag)
		{
			ArcaneSave.Read(tag, "data", SaveVersion, t => {
				// Review 2 must-fix 1: tier first, the pages are checked against it.
				tier = (byte)Math.Clamp(t.ContainsKey("tier") ? (int)t.GetByte("tier") : 1, 1, SpellBalance.BindingDamage.Length);
				if (t.ContainsKey("pages"))
					LoadPages(t.GetByteArray("pages"));
				LoadSeals(t.ContainsKey("seals") ? t.GetByteArray("seals") : null);
				active = (byte)Math.Clamp((int)t.GetByte("active"), 0, SpellBalance.Slots - 1);
				Core = t.ContainsKey("core") ? CrystalData.Load(t.GetCompound("core")) : default;
			}, migrate: (t, from) => {
				// v1-v3 (已定问题 5): chains are not converted to pages. "tier" / "active" keys are unchanged since v3,
				// read as-is; a book with no "tier" (v1/v2) starts at binding tier 1, same as before.
				if (!t.ContainsKey("tier"))
					t["tier"] = (byte)1;
				return true;
			});
		}

		private static byte[] Flatten(GlyphId[][] p)
		{
			var flat = new byte[SpellBalance.Slots * GlyphPage.MaxCells];
			for (int s = 0; s < SpellBalance.Slots; s++) {
				for (int c = 0; c < GlyphPage.MaxCells; c++)
					flat[s * GlyphPage.MaxCells + c] = (byte)p[s][c];
			}
			return flat;
		}

		private static byte[] FlattenSeals(GlyphId[][] s)
		{
			var flat = new byte[SpellBalance.Slots * SpellBalance.MaxSealSlots];
			for (int p = 0; p < SpellBalance.Slots; p++) {
				for (int c = 0; c < SpellBalance.MaxSealSlots; c++)
					flat[p * SpellBalance.MaxSealSlots + c] = (byte)s[p][c];
			}
			return flat;
		}

		/// <summary>Trust boundary for the seal bytes (save and net): only a real seal glyph survives, and one seal appears at most once per page. Null (an older save) reads as no seals.</summary>
		private void LoadSeals(byte[] flat)
		{
			seals = DefaultSeals();
			if (flat == null)
				return;
			for (int p = 0; p < SpellBalance.Slots; p++) {
				for (int c = 0; c < SpellBalance.MaxSealSlots; c++) {
					int i = p * SpellBalance.MaxSealSlots + c;
					var g = i < flat.Length ? (GlyphId)flat[i] : GlyphId.None;
					if (GlyphTable.Get(g)?.Kind != GlyphKind.Seal || Array.IndexOf(seals[p], g) >= 0)
						g = GlyphId.None;
					else if (GlyphTable.Get(g).Ultimate && HasOtherUltimate(p, c)) // M4 T2-B: a second ultimate in a save or a packet is dropped
						g = GlyphId.None;
					seals[p][c] = g;
				}
			}
		}

		private void LoadPages(byte[] flat)
		{
			for (int s = 0; s < SpellBalance.Slots; s++) {
				var page = new GlyphId[GlyphPage.MaxCells];
				for (int c = 0; c < GlyphPage.MaxCells; c++) {
					int i = s * GlyphPage.MaxCells + c;
					page[c] = i < flat.Length ? (GlyphId)flat[i] : GlyphId.None;
				}
				SetLoadedPage(s, page);
			}
		}

		/// <summary>Trust boundary (save and net both call this): an unknown id becomes <see cref="GlyphId.None"/>, and a page
		/// that fails <see cref="GlyphPage.Check"/> (structure only — no player to check research against here) falls back
		/// to its default (m3-glyph-combo 7.4).</summary>
		private void SetLoadedPage(int slot, GlyphId[] page)
		{
			for (int i = 0; i < page.Length; i++) {
				if (GlyphTable.Get(page[i]) == null && page[i] != GlyphId.None)
					page[i] = GlyphId.None;
			}
			pages[slot] = GlyphPage.Check(page, null, tier, out _, structureOnly: true) == PageProblem.None ? page : DefaultPages()[Math.Clamp(slot, 0, SpellBalance.Slots - 1)];
		}

		public override void NetSend(BinaryWriter writer)
		{
			byte[] flat = Flatten(pages);
			writer.Write(flat);
			writer.Write(active);
			writer.Write(tier);
			writer.Write(FlattenSeals(seals));
			Core.Write(writer);
		}

		public override void NetReceive(BinaryReader reader)
		{
			// Wire order is pages, active, tier (NetSend); the pages are only checked once tier is known (review 2 must-fix 1).
			byte[] flat = reader.ReadBytes(SpellBalance.Slots * GlyphPage.MaxCells);
			active = (byte)Math.Clamp((int)reader.ReadByte(), 0, SpellBalance.Slots - 1);
			tier = (byte)Math.Clamp((int)reader.ReadByte(), 1, SpellBalance.BindingDamage.Length);
			LoadPages(flat);
			LoadSeals(reader.ReadBytes(SpellBalance.Slots * SpellBalance.MaxSealSlots));
			Core = CrystalData.Read(reader);
		}

		public override ModItem Clone(Item newEntity)
		{
			var b = (GlyphBook)base.Clone(newEntity);
			b.pages = new GlyphId[SpellBalance.Slots][];
			for (int s = 0; s < SpellBalance.Slots; s++)
				b.pages[s] = (GlyphId[])pages[s].Clone(); // the array is a reference: the clone gets its own copy
			b.seals = new GlyphId[SpellBalance.Slots][];
			for (int s = 0; s < SpellBalance.Slots; s++)
				b.seals[s] = (GlyphId[])seals[s].Clone();
			b.tier = tier;
			return b;
		}

		public override void AddRecipes()
		{
			// Starter item: wood, fallen stars and a torch at a work bench.
			CreateRecipe()
				.AddRecipeGroup(RecipeGroupID.Wood, 8)
				.AddIngredient(ItemID.FallenStar, 2)
				.AddIngredient(ItemID.Torch, 3)
				.AddTile(TileID.WorkBenches)
				.Register();
		}
	}
}
