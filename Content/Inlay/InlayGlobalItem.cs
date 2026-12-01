using System;
using System.Collections.Generic;
using System.IO;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Mana;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Content.Inlay
{
	/// <summary>
	/// 镶嵌 1 孔 (chosen-design 3.2 / 7.3; plan.md 4.2 B2, 6.2 #2). One socket on every vanilla or other-mod magic weapon;
	/// nothing from this mod takes one (the glyph book has its book core for the body zone).
	///   set      hold a crystal (tier 2+) on the cursor and right-click the weapon in the inventory; an old crystal comes back.
	///   take out Shift + right-click the weapon with an empty cursor; the crystal goes to the cursor.
	///   effect   while the weapon is held: gear zone + <see cref="Bonus"/> (see <see cref="InlayPlayer"/>).
	/// Needs research <see cref="B2ResearchIds.Inlay"/> to set; the crystal and its bonus stay without it.
	/// </summary>
	public sealed class InlayGlobalItem : GlobalItem
	{
		/// <summary>Inlay share of the gear zone (gear zone cap +12% also holds this mod's accessories).</summary>
		public const float MaxBonus = 0.08f;
		public const int MinTier = 2;

		public InlayData Inlay;

		private static Asset<Texture2D> socket;

		public override bool InstancePerEntity => true;

		/// <summary>Vanilla or other-mod magic weapon (plan.md 6.2 #2: never this mod's items).</summary>
		public static bool Inlayable(Item item) =>
			!item.IsAir && item.damage > 0 && item.maxStack == 1 && !item.consumable && item.ammo == AmmoID.None
			&& item.CountsAsClass(DamageClass.Magic)
			&& (item.ModItem == null || item.ModItem.Mod != ModContent.GetInstance<ArcaneResonance>());

		public override bool AppliesToEntity(Item entity, bool lateInstantiation) => lateInstantiation && Inlayable(entity);

		public override void Load()
		{
			InlayData.SetReader(item => item.TryGetGlobalItem(out InlayGlobalItem g) ? g.Inlay : null);
			if (!Main.dedServ)
				socket = ModContent.Request<Texture2D>("ArcaneResonance/Content/Inlay/InlaySocket");
		}

		public override void Unload() => socket = null;

		/// <summary>
		/// Gear-zone bonus as a fraction. Tier 2 gives up to half, tier 3 the full <see cref="MaxBonus"/>;
		/// quality scales from 50% (q 0) to 100% (q 100). Example: T3 Q80 = 0.08 x 1 x 0.9 = +7.2%. Same curve as BookCore.BodyBonus.
		/// </summary>
		public static float Bonus(in CrystalData gem)
		{
			if (gem.IsEmpty || gem.Tier < MinTier)
				return 0f;
			float tierPart = gem.Tier >= CrystalData.MaxTier ? 1f : 0.5f;
			float qualityPart = 0.5f + Math.Clamp((int)gem.Quality, 0, CrystalData.MaxQuality) / (2f * CrystalData.MaxQuality);
			return MaxBonus * tierPart * qualityPart;
		}

		private static bool CursorGem(out CrystalData gem)
		{
			gem = Main.mouseItem?.ModItem is ICrystalCarrier c ? c.Data : default;
			return !gem.IsEmpty && gem.Tier >= MinTier;
		}

		private static bool Researched(Player p) => p.Arcane().IsUnlocked(B2ResearchIds.Inlay);

		public override bool CanRightClick(Item item)
		{
			if (CursorGem(out _))
				return Researched(Main.LocalPlayer);
			return Main.mouseItem.IsAir && !Inlay.IsEmpty && Main.keyState.PressingShift();
		}

		public override void RightClick(Item item, Player player)
		{
			if (CursorGem(out CrystalData gem)) {
				InlayData old = Inlay;
				Inlay = new InlayData(gem);
				if (--Main.mouseItem.stack <= 0)
					Main.mouseItem.TurnToAir();
				if (!old.IsEmpty)
					player.QuickSpawnItem(player.GetSource_Misc("ArcaneInlay"), ArcaneCrystal.Make(old.Gem0));
				Feedback(player, gem, B2Text.Get("Inlay.Set").Value);
			}
			else if (!Inlay.IsEmpty) {
				CrystalData out_ = Inlay.Gem0;
				Inlay = default;
				Main.mouseItem = ArcaneCrystal.Make(out_);
				Feedback(player, out_, B2Text.Get("Inlay.Taken").Value);
			}
		}

		public override bool ConsumeItem(Item item, Player player) => false;

		private static void Feedback(Player player, CrystalData gem, string text)
		{
			SoundEngine.PlaySound(SoundID.Item37, player.Center);
			Main.NewText(text, gem.Color);
			InlayFx.SetBurst(player, gem.Color);
		}

		public override void ModifyTooltips(Item item, List<TooltipLine> tooltips)
		{
			if (!Inlay.IsEmpty) {
				CrystalData g = Inlay.Gem0;
				string pct = (Bonus(g) * 100f).ToString("0.#");
				tooltips.Add(new TooltipLine(Mod, "InlayGem", B2Text.Get("Inlay.Filled").Format(g.AspectText, g.Tier, g.Quality, pct)) { OverrideColor = g.Color });
				tooltips.Add(new TooltipLine(Mod, "InlayRemove", B2Text.Get("Inlay.Remove").Value) { OverrideColor = Color.Gray });
			}
			else if (Researched(Main.LocalPlayer))
				tooltips.Add(new TooltipLine(Mod, "InlayEmpty", B2Text.Get("Inlay.Empty").Value) { OverrideColor = Color.LightSkyBlue });
			else
				tooltips.Add(new TooltipLine(Mod, "InlayLocked", B2Text.Get("Inlay.Locked").Value) { OverrideColor = Color.Gray });
		}

		public override void PostDrawInInventory(Item item, SpriteBatch spriteBatch, Vector2 position, Rectangle frame, Color drawColor, Color itemColor, Vector2 origin, float scale)
		{
			// Socket mark at the slot's lower left: grey when empty, the crystal's colour when filled.
			if (socket == null || !socket.IsLoaded || Inlay.IsEmpty && !Researched(Main.LocalPlayer))
				return;
			Texture2D tex = socket.Value;
			Vector2 at = position + new Vector2(-15f, 7f) * Main.inventoryScale;
			Color c = Inlay.IsEmpty ? new Color(150, 150, 160) : Inlay.Gem0.Color;
			spriteBatch.Draw(tex, at, null, c, 0f, tex.Size() / 2f, Main.inventoryScale, SpriteEffects.None, 0f);
		}

		public override bool Shoot(Item item, Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
		{
			// A small spark of the crystal's colour at the muzzle; client of the shooter only.
			if (!Inlay.IsEmpty && !Main.dedServ)
				InlayFx.Muzzle(player, position, velocity, Inlay.Gem0.Color);
			return true;
		}

		public override void SaveData(Item item, TagCompound tag)
		{
			if (!Inlay.IsEmpty)
				tag["inlay"] = Inlay.Save();
		}

		public override void LoadData(Item item, TagCompound tag)
		{
			Inlay = tag.ContainsKey("inlay") ? InlayData.Load(tag.GetCompound("inlay")) : default;
		}

		public override void NetSend(Item item, BinaryWriter writer) => Inlay.Write(writer);

		public override void NetReceive(Item item, BinaryReader reader) => Inlay = InlayData.Read(reader);
	}

	/// <summary>
	/// Feeds the gear zone from the held weapon's inlay, and applies the gear and potion zones to weapons that are not this mod's.
	/// This mod's own spells (glyph book) get the four zones from A2 (<see cref="ArcaneZones.Final"/>), not here.
	/// Vanilla and other-mod weapons: magic = (1 + gear) x (1 + potion), capped by the stage cap; other classes = Final(false), ≤ x1.2.
	/// The environment zone is left out on purpose: aura tuning only touches this mod's spells by default (chosen-design 2.4).
	/// </summary>
	public sealed class InlayPlayer : ModPlayer
	{
		public override void PostUpdateEquips()
		{
			if (InlayData.TryGet(Player.HeldItem, out InlayData inlay))
				Player.Zones().AddGear(InlayGlobalItem.Bonus(inlay.Gem0));
		}

		public override void ModifyWeaponDamage(Item item, ref StatModifier damage)
		{
			if (item.ModItem != null && item.ModItem.Mod == Mod)
				return;
			ArcaneZones z = Player.Zones();
			float f;
			if (item.CountsAsClass(DamageClass.Magic))
				f = Math.Min((1f + z.Gear) * (1f + z.Potion), ArcaneZones.StageCap());
			else
				f = z.Final(false);
			if (f != 1f)
				damage *= f;
		}

		public override void PostUpdate()
		{
			if (!Main.dedServ && InlayData.TryGet(Player.HeldItem, out InlayData inlay))
				InlayFx.HeldGlint(Player, inlay.Gem0.Color);
		}
	}
}
