using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Common.Save;
using ArcaneResonance.Content.Alchemy;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>
	/// 字形书 (chosen-design 9, 11.1 M1): 3 slots, each holding a preset glyph chain; an optional book core crystal.
	/// Left: hold to charge 1-3 stages, release to cast. Right (in the world): next slot.
	/// In the inventory: right-click = next chain for the active slot; with a crystal on the cursor = set the core;
	/// Shift + right-click = take the core out. Data lives on the item (save + NetSend).
	/// </summary>
	public sealed class GlyphBook : ModItem
	{
		private byte slot0 = 0, slot1 = 1, slot2 = 4; // presets: Bolt-Ignite, Bolt-Push, Touch-Ignite
		private byte active;
		private static uint lockedMessageTick;

		public CrystalData Core { get; private set; }

		public int ActiveSlot => active;

		public int PresetOf(int slot) => slot switch { 0 => slot0, 1 => slot1, _ => slot2 };

		public SpellChain ActiveChain => SpellChain.Preset(PresetOf(active));

		public override void SetDefaults()
		{
			Item.width = 28;
			Item.height = 30;
			Item.DamageType = DamageClass.Magic;
			Item.damage = SpellBalance.BaseDamage;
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

		public override bool AltFunctionUse(Player player) => true;

		public override bool CanUseItem(Player player)
		{
			if (player.altFunctionUse == 2) {
				Item.useTime = Item.useAnimation = 12;
				return true;
			}
			Item.useTime = Item.useAnimation = SpellBalance.UseTime;
			if (player.whoAmI != Main.myPlayer)
				return true;
			SpellChain chain = ActiveChain;
			if (!chain.IsUnlockedFor(player)) {
				if (Main.GameUpdateCount - lockedMessageTick > 60) {
					lockedMessageTick = Main.GameUpdateCount;
					Main.NewText(GlyphText.Locked.Value, Color.Orange);
				}
				return false;
			}
			return player.statMana >= SpellCaster.ManaCost(chain, 1, Core) || player.manaFlower;
		}

		public override bool? UseItem(Player player)
		{
			if (player.altFunctionUse == 2 && player.whoAmI == Main.myPlayer && player.ItemAnimationJustStarted) {
				active = (byte)((active + 1) % SpellBalance.Slots);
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
			Projectile.NewProjectile(source, player.MountedCenter, aim, type, 0, 0f, player.whoAmI, code.Pack(), 0f);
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
			int current = PresetOf(active);
			for (int step = 1; step <= SpellChain.Presets.Length; step++) {
				int next = (current + step) % SpellChain.Presets.Length;
				if (!SpellChain.Presets[next].IsUnlockedFor(player) || UsedByOtherSlot(next))
					continue;
				SetPreset(active, next);
				Main.NewText(GlyphText.PresetChanged.Format(active + 1, SpellChain.Presets[next].DisplayText), new Color(255, 214, 120));
				Terraria.Audio.SoundEngine.PlaySound(SoundID.MenuTick);
				return;
			}
		}

		private bool UsedByOtherSlot(int preset)
		{
			for (int s = 0; s < SpellBalance.Slots; s++) {
				if (s != active && PresetOf(s) == preset)
					return true;
			}
			return false;
		}

		private void SetPreset(int slot, int preset)
		{
			byte b = (byte)Math.Clamp(preset, 0, SpellChain.Presets.Length - 1);
			if (slot == 0)
				slot0 = b;
			else if (slot == 1)
				slot1 = b;
			else
				slot2 = b;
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
			for (int s = 0; s < SpellBalance.Slots; s++) {
				SpellChain chain = SpellChain.Preset(PresetOf(s));
				bool unlocked = chain.IsUnlockedFor(player);
				string mark = s == active ? GlyphText.ActiveMark.Value : "";
				string text = (unlocked ? GlyphText.SlotLine : GlyphText.SlotLocked).Format(mark, s + 1, chain.DisplayText);
				var look = new SpellLook(new SpellCode(chain, 1, SpellCaster.ColorAspect(chain, Core), false));
				tooltips.Add(new TooltipLine(Mod, "GlyphSlot" + s, text) { OverrideColor = unlocked ? (s == active ? look.Main : Color.LightGray) : Color.Gray });
			}
			SpellChain act = ActiveChain;
			tooltips.Add(new TooltipLine(Mod, "GlyphStats", GlyphText.StatsLine.Format(
				SpellCaster.ManaCost(act, 1, Core), SpellCaster.ManaCost(act, 2, Core), SpellCaster.ManaCost(act, 3, Core),
				SpellBalance.ProjectileCount(act.Form, 3))));
			if (Core.IsEmpty)
				tooltips.Add(new TooltipLine(Mod, "GlyphCore", GlyphText.NoCore.Value) { OverrideColor = Color.Gray });
			else {
				string bonus = $"x{SpellCaster.DamageZone(player, act, Core):0.00}";
				tooltips.Add(new TooltipLine(Mod, "GlyphCore", GlyphText.CoreLine.Format(Core.AspectText, Core.Quality, bonus)) { OverrideColor = Core.Color });
			}
			tooltips.Add(new TooltipLine(Mod, "GlyphControls", GlyphText.Controls.Value) { OverrideColor = new Color(180, 180, 200) });
		}

		// ---------- data ----------

		public const int SaveVersion = 1;

		public override void SaveData(TagCompound tag)
		{
			ArcaneSave.Write(tag, "data", SaveVersion, t => {
				t["slots"] = new[] { slot0, slot1, slot2 };
				t["active"] = active;
				if (!Core.IsEmpty)
					t["core"] = Core.Save();
			});
		}

		public override void LoadData(TagCompound tag)
		{
			ArcaneSave.Read(tag, "data", SaveVersion, t => {
				byte[] slots = t.GetByteArray("slots");
				for (int s = 0; s < SpellBalance.Slots && s < slots.Length; s++)
					SetPreset(s, slots[s]);
				active = (byte)Math.Clamp((int)t.GetByte("active"), 0, SpellBalance.Slots - 1);
				Core = t.ContainsKey("core") ? CrystalData.Load(t.GetCompound("core")) : default;
			});
		}

		public override void NetSend(BinaryWriter writer)
		{
			writer.Write(slot0);
			writer.Write(slot1);
			writer.Write(slot2);
			writer.Write(active);
			Core.Write(writer);
		}

		public override void NetReceive(BinaryReader reader)
		{
			SetPreset(0, reader.ReadByte());
			SetPreset(1, reader.ReadByte());
			SetPreset(2, reader.ReadByte());
			active = (byte)Math.Clamp((int)reader.ReadByte(), 0, SpellBalance.Slots - 1);
			Core = CrystalData.Read(reader);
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
