using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Content.Inlay
{
	/// <summary>
	/// U11 以太 (M4 T2-E, m4-systems 5.3): a fatal hit leaves 1 life and 1 second of immunity. Once per weapon per 120 s; only the held weapon's
	/// piece counts, so two aether pieces never stack (the loadout of the held weapon is the single source).
	/// Who counts: the owning client. A player is hurt and killed on its own client (vanilla runs Hurt and KillMe there and tells the others),
	/// so this hook needs no packet of ours; the life value goes out with the usual PlayerLifeMana message.
	/// M5 T6 (t5a S7): the clock counts down in the player's own ticks and is saved with the character (by item name), so leaving the world, relogging or joining a
	/// server no longer starts it fresh.
	/// shortcut: the clock is kept per weapon TYPE (two staffs of one type share it); a second weapon type with its own aether piece has its own clock (the design's per-weapon rule).
	/// </summary>
	public sealed class AetherWardPlayer : ModPlayer
	{
		/// <summary>1 second of immunity after the save.</summary>
		public const int ImmuneTicks = 60;

		/// <summary>Ticks left per weapon type; counts down in <see cref="PostUpdate"/>, saved by item name, not cleared on entering a world.</summary>
		private readonly Dictionary<int, int> left = new();

		public override void PostUpdate()
		{
			if (left.Count == 0)
				return;
			foreach (int type in new List<int>(left.Keys)) {
				if (--left[type] <= 0)
					left.Remove(type);
			}
		}

		public override void SaveData(TagCompound tag)
		{
			var list = new List<TagCompound>();
			foreach (var kv in left)
				if (kv.Value > 0 && kv.Key > 0 && kv.Key < ItemLoader.ItemCount)
					list.Add(new TagCompound { ["item"] = ItemID.Search.GetName(kv.Key), ["left"] = kv.Value });
			if (list.Count > 0)
				tag["aetherReady"] = list;
		}

		public override void LoadData(TagCompound tag)
		{
			left.Clear();
			foreach (TagCompound e in tag.GetList<TagCompound>("aetherReady"))
				if (ItemID.Search.TryGetId(e.GetString("item"), out int type) && e.GetInt("left") > 0)
					left[type] = System.Math.Min(e.GetInt("left"), 7200); // never more than the longest clock (120 s)
		}

		/// <summary>Seconds until the held weapon's aether can save again, 0 when it can now or the weapon has none (tooltip and debugger).</summary>
		public int SecondsLeft(Item weapon)
		{
			if (weapon == null || weapon.IsAir || !left.TryGetValue(weapon.type, out int ticks) || ticks <= 0)
				return 0;
			return (ticks + 59) / 60;
		}

		public override bool PreKill(double damage, int hitDirection, bool pvp, ref bool playSound, ref bool genGore, ref PlayerDeathReason damageSource)
		{
			if (Player.whoAmI != Main.myPlayer)
				return true;
			Item held = Player.HeldItem;
			InlayLoadout lo = InlayLoadout.For(held);
			if (!lo.Has(InlayEffect.Aether) || SecondsLeft(held) > 0)
				return true;
			left[held.type] = (int)(InlayEffects.CooldownTicks(InlayEffect.Aether) * lo.Cooldown(InlayEffect.Aether));
			Player.statLife = 1;
			Player.SetImmuneTimeForAllTypes(ImmuneTicks);
			if (Main.netMode == NetmodeID.MultiplayerClient)
				NetMessage.SendData(MessageID.PlayerLifeMana, -1, -1, null, Player.whoAmI);
			Main.NewText(Language.GetTextValue("Mods.ArcaneResonance.M4E.Aether.Saved"), new Color(220, 225, 255));
			Burst(Player.Center);
			return false;
		}

		private static void Burst(Vector2 at)
		{
			if (Main.dedServ)
				return;
			SoundEngine.PlaySound(SoundID.Item29, at);
			for (int i = 0; i < 32; i++) {
				Vector2 dir = Vector2.UnitX.RotatedBy(MathHelper.TwoPi * i / 32f);
				Dust d = Dust.NewDustPerfect(at + dir * 18f, DustID.WhiteTorch, dir * 4f, 100, new Color(220, 225, 255), 1.4f);
				d.noGravity = true;
			}
		}
	}
}
