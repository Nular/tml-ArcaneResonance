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
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using ArcaneResonance.Content.Inlay.Runes;

namespace ArcaneResonance.Content.Inlay
{
	/// <summary>
	/// 镶嵌 0-3 孔 (chosen-design 3.2 / 7.3; plan.md 4.2 B2, 6.2 #2; M3 S5, design 4.2/4.3/4.6/4.7). One socket row on every
	/// vanilla or other-mod magic weapon; nothing from this mod takes one (the glyph book has its book core for the body zone).
	/// Sockets open 0 -> 3 only through the opening rite (design 4.7); nothing here opens one.
	///   insert   hold a crystal (tier 2+) on the cursor, right-click the weapon: fills the lowest-index open empty socket.
	///   take out Shift + right-click with an empty cursor: empties the highest-index filled socket, crystal to the cursor.
	///   effect   while the weapon is held: gear zone + the sum of every filled socket's <see cref="TotalBonus"/> (<see cref="InlayPlayer"/>).
	/// Needs research <see cref="B2ResearchIds.Inlay"/> to insert or take out; existing crystals and their bonus stay without it.
	/// shortcut: only the flat numeric bonus is wired (design 5.3.2); the 18 aspect-triggered effects (G1-G8, U1-U10) and
	/// 符文片 are a separate, not-yet-built file (design 4.6 "InlayEffects"), so a socket today only adds gear-zone %.
	/// </summary>
	public sealed class InlayGlobalItem : GlobalItem
	{
		/// <summary>M3 S5 (design 5.3.2): new crystals give +2% per socket (half at tier 2), down from M2's single +8%.</summary>
		public const float MaxBonus = 0.02f;
		/// <summary>M2's old single-socket bonus, kept only for pieces migrated from a v1 save (design 4.6: "旧晶体" never changes).</summary>
		public const float LegacyMaxBonus = 0.08f;
		public const int MinTier = 2;

		public InlayData Inlay;

		private static Asset<Texture2D> socketFilled, socketEmpty, socketLocked;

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
			if (!Main.dedServ) {
				socketFilled = ModContent.Request<Texture2D>("ArcaneResonance/Content/Inlay/InlaySocket");
				socketEmpty = ModContent.Request<Texture2D>("ArcaneResonance/Content/Inlay/InlaySocket_Empty");
				socketLocked = ModContent.Request<Texture2D>("ArcaneResonance/Content/Inlay/InlaySocket_Locked");
			}
		}

		public override void Unload()
		{
			socketFilled = socketEmpty = socketLocked = null;
		}

		/// <summary>
		/// Gear-zone bonus of one new-style crystal, as a fraction of <see cref="MaxBonus"/>. Tier 2 gives half, tier 3 the full
		/// amount; quality scales from 50% (q 0) to 100% (q 100). Same curve BookCore.BodyBonus and the old M2 single socket used.
		/// </summary>
		public static float Bonus(in CrystalData gem) => BonusOf(gem, MaxBonus);

		/// <summary>A piece migrated from a v1 (M2) save: same curve, the old (larger) cap (design 4.6).</summary>
		public static float LegacyBonus(in CrystalData gem) => BonusOf(gem, LegacyMaxBonus);

		private static float BonusOf(in CrystalData gem, float maxBonus)
		{
			if (gem.IsEmpty || gem.Tier < MinTier)
				return 0f;
			float tierPart = gem.Tier >= CrystalData.MaxGrowTier ? 1f : 0.5f;
			float qualityPart = 0.5f + Math.Clamp((int)gem.Quality, 0, CrystalData.MaxQuality) / (2f * CrystalData.MaxQuality);
			return maxBonus * tierPart * qualityPart;
		}

		/// <summary>Sum of every filled socket's bonus (design 5.3.2: sockets stack additively; legacy and new pieces use their own cap).</summary>
		public static float TotalBonus(in InlayData inlay)
		{
			float total = 0f;
			for (int i = 0; i < inlay.Sockets; i++) {
				InlayPiece p = inlay.PieceAt(i);
				if (p.IsEmpty || p.IsRune)
					continue; // a rune shard gives its effect only, no flat share (round3-plan 6.2)
				total += p.Kind == InlayPieceKind.LegacyCrystal ? LegacyBonus(p.Crystal) : Bonus(p.Crystal);
			}
			return total;
		}

		/// <summary>What the cursor holds that fits a socket: a tier 2+ crystal, or a rune shard (M3 T2-F).</summary>
		private static bool CursorPiece(out InlayPiece piece)
		{
			piece = default;
			Item cursor = Main.mouseItem;
			if (cursor == null || cursor.IsAir)
				return false;
			if (cursor.ModItem is ICrystalCarrier c) {
				CrystalData gem = c.Data;
				if (!gem.IsEmpty && gem.Tier >= MinTier)
					piece = InlayPiece.OfCrystal(gem);
			}
			else if (cursor.ModItem is RuneShardBase rune) {
				piece = InlayPiece.OfRune(rune.RuneIndex);
			}
			return !piece.IsEmpty;
		}

		private static bool Researched(Player p) => p.Arcane().IsUnlocked(B2ResearchIds.Inlay);

		public override bool CanRightClick(Item item)
		{
			if (CursorPiece(out _))
				return Researched(Main.LocalPlayer) && Inlay.FirstEmptySlot() >= 0;
			return Main.mouseItem.IsAir && Main.keyState.PressingShift() && Researched(Main.LocalPlayer) && Inlay.LastFilledSlot() >= 0;
		}

		public override void RightClick(Item item, Player player)
		{
			if (CursorPiece(out InlayPiece piece)) {
				int slot = Inlay.FirstEmptySlot();
				if (slot < 0)
					return; // CanRightClick already gates this; defensive only
				Inlay = Inlay.WithPiece(slot, piece);
				if (--Main.mouseItem.stack <= 0)
					Main.mouseItem.TurnToAir();
				Feedback(player, piece.Color, B2Text.Get("Inlay.Set").Value);
			}
			else {
				int slot = Inlay.LastFilledSlot();
				if (slot < 0)
					return;
				InlayPiece taken = Inlay.PieceAt(slot);
				Inlay = Inlay.WithPiece(slot, default);
				Main.mouseItem = taken.IsRune
					? new Item(RuneNames.TryItemType(taken.Rune - 1, out int runeType) ? runeType : ItemID.None)
					: ArcaneCrystal.Make(taken.Crystal);
				Feedback(player, taken.Color, B2Text.Get("Inlay.Taken").Value);
			}
		}

		public override bool ConsumeItem(Item item, Player player) => false;

		private static void Feedback(Player player, Color color, string text)
		{
			SoundEngine.PlaySound(SoundID.Item37, player.Center);
			Main.NewText(text, color);
			InlayFx.SetBurst(player, color);
		}

		public override void ModifyTooltips(Item item, List<TooltipLine> tooltips)
		{
			bool researched = Researched(Main.LocalPlayer);
			if (Inlay.Sockets == 0) {
				tooltips.Add(researched
					? new TooltipLine(Mod, "InlayNoSocket", B2Text.Get("Inlay.NoSocket").Value) { OverrideColor = Color.Gray }
					: new TooltipLine(Mod, "InlayLocked", B2Text.Get("Inlay.Locked").Value) { OverrideColor = Color.Gray });
				return;
			}
			for (int i = 0; i < Inlay.Sockets; i++) {
				InlayPiece p = Inlay.PieceAt(i);
				if (p.IsEmpty) {
					tooltips.Add(new TooltipLine(Mod, "InlaySlot" + i, B2Text.Get("Inlay.Empty").Format(i + 1, Inlay.Sockets)) { OverrideColor = Color.LightSkyBlue });
					continue;
				}
				if (p.IsRune) {
					string runeName = RuneNames.TryItemType(p.Rune - 1, out int rt) ? Lang.GetItemNameValue(rt) : "?";
					tooltips.Add(new TooltipLine(Mod, "InlaySlot" + i, Language.GetTextValue("Mods.ArcaneResonance.M3F.Tooltip.RuneSlot", i + 1, Inlay.Sockets, runeName)) { OverrideColor = p.Color });
				}
				else {
					CrystalData g = p.Crystal;
					float pct = (p.Kind == InlayPieceKind.LegacyCrystal ? LegacyBonus(g) : Bonus(g)) * 100f;
					string key = p.Kind == InlayPieceKind.LegacyCrystal ? "Inlay.FilledLegacy" : "Inlay.Filled";
					tooltips.Add(new TooltipLine(Mod, "InlaySlot" + i, B2Text.Get(key).Format(i + 1, Inlay.Sockets, g.AspectText, g.Tier, g.Quality, pct.ToString("0.#"))) { OverrideColor = g.Color });
					if (g.Trait != 0)
						tooltips.Add(new TooltipLine(Mod, "InlayTrait" + i, Language.GetTextValue("Mods.ArcaneResonance.M3F.Tooltip.Trait", CrystalTraits.Name(g.TraitValue), CrystalTraits.Line(g.TraitValue, "Inlay"))) { OverrideColor = Color.Lerp(g.Color, Color.White, 0.5f) });
				}
				// One line per effect of this socket (T2-F): name, class, the numbers of its tier and quality, and a dim note when the world is not there yet.
				foreach ((InlayEffect e, float s, float _) in InlayLoadout.EffectsOf(p, out int _, out bool _)) {
					bool awake = InlayEffects.Awake(e);
					string line = Language.GetTextValue("Mods.ArcaneResonance.M3F.Tooltip.Effect", InlayEffects.Name(e), InlayEffects.Desc(e), (s * 100f).ToString("0"));
					if (!awake)
						line += Language.GetTextValue("Mods.ArcaneResonance.M3F.Tooltip.Asleep", Language.GetTextValue(InlayEffects.StageKey(e)));
					tooltips.Add(new TooltipLine(Mod, $"InlayEffect{i}_{e}", line) { OverrideColor = awake ? Color.White : Color.Gray });
				}
			}
			// M4 T2-E: a weapon with two sockets, once the Lunatic Cultist is down, carries the riddle of the third door (the codex page opens from the same rumor).
			if (researched && Inlay.Sockets == 2 && NPC.downedAncientCultist)
				tooltips.Add(new TooltipLine(Mod, "InlayGate3", Language.GetTextValue("Mods.ArcaneResonance.M4E.Gate3.Riddle")) { OverrideColor = new Color(170, 150, 215) });
			// U11 以太: how long until it can save this weapon's owner again.
			int wait = Main.LocalPlayer.GetModPlayer<AetherWardPlayer>().SecondsLeft(item);
			if (wait > 0 && InlayLoadout.For(item).RawStrength(InlayEffect.Aether) > 0f)
				tooltips.Add(new TooltipLine(Mod, "InlayAetherWait", Language.GetTextValue("Mods.ArcaneResonance.M4E.Aether.Wait", wait)) { OverrideColor = Color.Gray });
			if (researched && Inlay.LastFilledSlot() >= 0)
				tooltips.Add(new TooltipLine(Mod, "InlayRemove", B2Text.Get("Inlay.Remove").Value) { OverrideColor = Color.Gray });
		}

		public override void PostDrawInInventory(Item item, SpriteBatch spriteBatch, Vector2 position, Rectangle frame, Color drawColor, Color itemColor, Vector2 origin, float scale)
		{
			// M3 S5: up to 3 small marks stacked at the slot's lower left, one per socket row (locked / open-empty / filled-colour).
			if (socketFilled == null || !socketFilled.IsLoaded || socketEmpty?.IsLoaded != true || socketLocked?.IsLoaded != true)
				return;
			if (Inlay.Sockets == 0 && !Researched(Main.LocalPlayer))
				return;
			for (int i = 0; i < InlayData.MaxSockets; i++) {
				bool open = i < Inlay.Sockets;
				InlayPiece p = Inlay.PieceAt(i);
				Texture2D tex = !open ? socketLocked.Value : p.IsEmpty ? socketEmpty.Value : socketFilled.Value;
				Color c = !open ? new Color(90, 85, 100) : p.IsEmpty ? new Color(150, 150, 160) : p.Color;
				Vector2 at = position + new Vector2(-15f, 7f + i * 11f) * Main.inventoryScale;
				spriteBatch.Draw(tex, at, null, c, 0f, tex.Size() / 2f, Main.inventoryScale, SpriteEffects.None, 0f);
			}
		}

		public override bool Shoot(Item item, Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
		{
			// A small spark of the first filled socket's colour at the muzzle; client of the shooter only.
			int slot = Inlay.LastFilledSlot();
			if (slot >= 0 && !Main.dedServ)
				InlayFx.Muzzle(player, position, velocity, InlayFx.Tint(Inlay.PieceAt(slot).Color, InlayLoadout.For(Inlay).Bright));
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
}
