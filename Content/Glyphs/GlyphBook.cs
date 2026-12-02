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
	/// <see cref="SpellBalance.SlotsNow"/>), each holding a glyph chain; an optional book core crystal.
	/// Left: hold to charge 1-3 stages, release to cast. Right (in the world): next slot.
	/// In the inventory: right-click = next preset chain for the active slot; with a crystal on the cursor = set the core;
	/// Shift + right-click = take the core out. Data lives on the item (save + NetSend).
	/// M2: slots hold whole chains (save v2), so the A3 drag-and-drop UI can write any valid chain with <see cref="SetChain"/>.
	/// M3 S1 (design 5.4, 5.7): single item + <see cref="Tier"/> field for 装订 1-8 ("铅阶".."精粹阶"), save v3. Tier only ever
	/// goes up through the rebinding rite (S3b, not built yet); the debugger can set it directly for testing (no rite exists).
	/// </summary>
	public sealed class GlyphBook : ModItem
	{
		private static SpellChain[] DefaultChains()
		{
			var c = new SpellChain[SpellBalance.Slots];
			c[0] = SpellChain.Presets[0];
			c[1] = SpellChain.Presets[1];
			c[2] = SpellChain.Presets[4];
			c[3] = SpellChain.Presets[18];
			for (int s = 4; s < c.Length; s++)
				c[s] = SpellChain.Presets[0];
			return c;
		}

		private SpellChain[] chains = DefaultChains();
		private byte active;
		private byte tier = 1;
		private static uint lockedMessageTick;

		public CrystalData Core { get; private set; }

		public int ActiveSlot => active;

		/// <summary>装订阶 1-8 (M3 5.7.2: 铅阶..精粹阶). A fresh or M2 book is 1; only a rebinding rite (S3b) or the debugger raises it.</summary>
		public byte Tier => tier;

		/// <summary>Debug only (no player-facing way to change the tier exists yet, Q2's rite is S3b): sets the binding tier directly.</summary>
		public void DebugSetTier(int newTier) => tier = (byte)Math.Clamp(newTier, 1, SpellBalance.BindingDamage.Length);

		/// <summary>
		/// M3 S3b (design 5.7.5): the rebinding rite's result. Raises the tier by exactly one; chains, book core and
		/// the selected slot are untouched (单物品方案不需要复制). False (no-op) if newTier is not tier+1 or out of range.
		/// </summary>
		public bool TryRebind(int newTier)
		{
			if (newTier != tier + 1 || newTier < 1 || newTier > SpellBalance.BindingDamage.Length)
				return false;
			tier = (byte)newTier;
			return true;
		}

		public SpellChain ChainOf(int slot) => chains[Math.Clamp(slot, 0, SpellBalance.Slots - 1)];

		public SpellChain ActiveChain => ChainOf(active);

		/// <summary>For the A3 assembly UI (local player). False when the chain is invalid or the slot is closed.</summary>
		public bool SetChain(int slot, SpellChain chain)
		{
			if (slot < 0 || slot >= SpellBalance.SlotsNow(tier) || !chain.IsValid)
				return false;
			chains[slot] = chain;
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

		public override bool CanUseItem(Player player)
		{
			if (player.altFunctionUse == 2) {
				Item.useTime = Item.useAnimation = 12;
				return true;
			}
			Item.useTime = Item.useAnimation = SpellBalance.UseTime;
			if (player.whoAmI != Main.myPlayer)
				return true;
			if (active >= SpellBalance.SlotsNow(tier))
				active = 0;
			SpellChain chain = ActiveChain;
			if (!chain.IsUnlockedFor(player, tier)) {
				if (Main.GameUpdateCount - lockedMessageTick > 60) {
					lockedMessageTick = Main.GameUpdateCount;
					Main.NewText(chain.Length > SpellBalance.ChainLengthNow(tier) ? GlyphText.TooLong.Value : GlyphText.Locked.Value, Color.Orange);
				}
				return false;
			}
			return player.statMana >= SpellCaster.ManaCost(chain, 1, Core) || player.manaFlower;
		}

		public override bool? UseItem(Player player)
		{
			if (player.altFunctionUse == 2 && player.whoAmI == Main.myPlayer && player.ItemAnimationJustStarted) {
				active = (byte)((active + 1) % SpellBalance.SlotsNow(tier));
				SpellChain chain = ActiveChain;
				var look = new SpellLook(new SpellCode(chain, 1, SpellCaster.ColorAspect(chain, Core), false));
				CombatText.NewText(player.Hitbox, look.Main, GlyphText.SlotSwitched.Format(active + 1, chain.DisplayText));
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
			SpellChain chain = ActiveChain;
			var code = new SpellCode(chain, 1, SpellCaster.ColorAspect(chain, Core), false);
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

		// ---------- inventory right-click: chains and core ----------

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
			CyclePreset(player);
		}

		private void CyclePreset(Player player)
		{
			if (active >= SpellBalance.SlotsNow(tier))
				active = 0;
			int current = Array.IndexOf(SpellChain.Presets, ActiveChain);
			for (int step = 1; step <= SpellChain.Presets.Length; step++) {
				int next = ((current < 0 ? -1 : current) + step + SpellChain.Presets.Length) % SpellChain.Presets.Length;
				SpellChain c = SpellChain.Presets[next];
				if (!c.IsUnlockedFor(player, tier) || UsedByOtherSlot(c))
					continue;
				chains[active] = c;
				Main.NewText(GlyphText.PresetChanged.Format(active + 1, c.DisplayText), new Color(255, 214, 120));
				Terraria.Audio.SoundEngine.PlaySound(SoundID.MenuTick);
				return;
			}
		}

		private bool UsedByOtherSlot(SpellChain chain)
		{
			for (int s = 0; s < SpellBalance.Slots; s++) {
				if (s != active && chains[s].Equals(chain))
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
				SpellChain chain = chains[s];
				string mark = s == active ? GlyphText.ActiveMark.Value : "";
				if (s >= open) {
					tooltips.Add(new TooltipLine(Mod, "GlyphSlot" + s, GlyphText.SlotClosed.Format(mark, s + 1)) { OverrideColor = Color.Gray });
					continue;
				}
				bool unlocked = chain.IsUnlockedFor(player, tier);
				string text = (unlocked ? GlyphText.SlotLine : GlyphText.SlotLocked).Format(mark, s + 1, chain.DisplayText);
				var look = new SpellLook(new SpellCode(chain, 1, SpellCaster.ColorAspect(chain, Core), false));
				tooltips.Add(new TooltipLine(Mod, "GlyphSlot" + s, text) { OverrideColor = unlocked ? (s == active ? look.Main : Color.LightGray) : Color.Gray });
			}
			SpellChain act = ActiveChain;
			tooltips.Add(new TooltipLine(Mod, "GlyphStats", GlyphText.StatsLine.Format(
				SpellCaster.ManaCost(act, 1, Core), SpellCaster.ManaCost(act, 2, Core), SpellCaster.ManaCost(act, 3, Core),
				SpellBalance.MaxProjectiles(act))));
			if (Core.IsEmpty)
				tooltips.Add(new TooltipLine(Mod, "GlyphCore", GlyphText.NoCore.Value) { OverrideColor = Color.Gray });
			else {
				string bonus = $"x{SpellCaster.DamageZone(player, act, Core):0.00}";
				tooltips.Add(new TooltipLine(Mod, "GlyphCore", GlyphText.CoreLine.Format(Core.AspectText, Core.Quality, bonus)) { OverrideColor = Core.Color });
			}
			tooltips.Add(new TooltipLine(Mod, "GlyphControls", GlyphText.Controls.Value) { OverrideColor = new Color(180, 180, 200) });
			List<string> keys = UI.GlyphAssemblySystem.Keybind?.GetAssignedKeys();
			string key = keys is { Count: > 0 } ? keys[0] : "-";
			tooltips.Add(new TooltipLine(Mod, "GlyphAssembly", UI.GlyphUIText.Format("BookHint", key)) { OverrideColor = new Color(180, 180, 200) });
		}

		// ---------- data ----------

		/// <summary>
		/// v1 (M1): "slots" = 3 preset indices. v2 (M2-A2): "chains" = 4 packed chains.
		/// v3 (M3 S1, design 5.7.5): "chains" padded to <see cref="SpellBalance.Slots"/> (6) and a new "tier" byte.
		/// An M1/M2 book (no "tier") reads as tier 1 ("铅阶"); its slot/chain-length count does not regress (5.2).
		/// </summary>
		public const int SaveVersion = 3;

		public override void SaveData(TagCompound tag)
		{
			ArcaneSave.Write(tag, "data", SaveVersion, t => {
				var packed = new int[SpellBalance.Slots];
				for (int s = 0; s < packed.Length; s++)
					packed[s] = chains[s].Packed;
				t["chains"] = packed;
				t["active"] = active;
				t["tier"] = tier;
				if (!Core.IsEmpty)
					t["core"] = Core.Save();
			});
		}

		public override void LoadData(TagCompound tag)
		{
			ArcaneSave.Read(tag, "data", SaveVersion, t => {
				int[] packed = t.GetIntArray("chains");
				for (int s = 0; s < SpellBalance.Slots && s < packed.Length; s++)
					SetLoaded(s, packed[s]);
				active = (byte)Math.Clamp((int)t.GetByte("active"), 0, SpellBalance.Slots - 1);
				tier = (byte)Math.Clamp(t.ContainsKey("tier") ? (int)t.GetByte("tier") : 1, 1, SpellBalance.BindingDamage.Length);
				Core = t.ContainsKey("core") ? CrystalData.Load(t.GetCompound("core")) : default;
			}, migrate: (t, from) => {
				if (from <= 1) {
					// v1: preset indices -> chains; slots beyond the old 4 keep their default.
					byte[] slots = t.GetByteArray("slots");
					var packed = new int[SpellBalance.Slots];
					for (int s = 0; s < packed.Length; s++)
						packed[s] = s < slots.Length ? SpellChain.Preset(slots[s]).Packed : chains[s].Packed;
					t["chains"] = packed;
				}
				else if (from == 2) {
					// v2: "chains" was only 4 long (the old SpellBalance.Slots); pad it to 6.
					int[] old = t.GetIntArray("chains");
					if (old.Length < SpellBalance.Slots) {
						var packed = new int[SpellBalance.Slots];
						for (int s = 0; s < packed.Length; s++)
							packed[s] = s < old.Length ? old[s] : chains[s].Packed;
						t["chains"] = packed;
					}
				}
				if (!t.ContainsKey("tier"))
					t["tier"] = (byte)1; // M1/M2 books start at binding tier 1 (5.7.5: no migration ritual needed, slots do not regress)
				return true;
			});
		}

		private void SetLoaded(int slot, int packed)
		{
			var c = SpellChain.FromPacked(packed);
			chains[slot] = c.IsValid ? c : SpellChain.Presets[0];
		}

		public override void NetSend(BinaryWriter writer)
		{
			for (int s = 0; s < SpellBalance.Slots; s++)
				writer.Write(chains[s].Packed);
			writer.Write(active);
			writer.Write(tier);
			Core.Write(writer);
		}

		public override void NetReceive(BinaryReader reader)
		{
			for (int s = 0; s < SpellBalance.Slots; s++)
				SetLoaded(s, reader.ReadInt32());
			active = (byte)Math.Clamp((int)reader.ReadByte(), 0, SpellBalance.Slots - 1);
			tier = (byte)Math.Clamp((int)reader.ReadByte(), 1, SpellBalance.BindingDamage.Length);
			Core = CrystalData.Read(reader);
		}

		public override ModItem Clone(Item newEntity)
		{
			var b = (GlyphBook)base.Clone(newEntity);
			b.chains = (SpellChain[])chains.Clone(); // the array is a reference: the clone gets its own copy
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
