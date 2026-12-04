using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Inlay
{
	/// <summary>
	/// U11 以太 (M4 T2-E, m4-systems 5.3): a fatal hit leaves 1 life and 1 second of immunity. Once per weapon per 120 s; only the held weapon's
	/// piece counts, so two aether pieces never stack (the loadout of the held weapon is the single source).
	/// Who counts: the owning client. A player is hurt and killed on its own client (vanilla runs Hurt and KillMe there and tells the others),
	/// so this hook needs no packet of ours; the life value goes out with the usual PlayerLifeMana message.
	/// shortcut: the clock is kept per weapon TYPE (two staffs of one type share it) and in game ticks, so leaving the world and coming back
	/// starts it fresh. Key it by an item id and save it when a second copy or a relog trick shows up in play.
	/// </summary>
	public sealed class AetherWardPlayer : ModPlayer
	{
		/// <summary>1 second of immunity after the save.</summary>
		public const int ImmuneTicks = 60;

		private readonly Dictionary<int, uint> readyAt = new();

		public override void OnEnterWorld() => readyAt.Clear();

		/// <summary>Seconds until the held weapon's aether can save again, 0 when it can now or the weapon has none (tooltip and debugger).</summary>
		public int SecondsLeft(Item weapon)
		{
			if (weapon == null || weapon.IsAir || !readyAt.TryGetValue(weapon.type, out uint at) || Main.GameUpdateCount >= at)
				return 0;
			return (int)((at - Main.GameUpdateCount + 59) / 60);
		}

		public override bool PreKill(double damage, int hitDirection, bool pvp, ref bool playSound, ref bool genGore, ref PlayerDeathReason damageSource)
		{
			if (Player.whoAmI != Main.myPlayer)
				return true;
			Item held = Player.HeldItem;
			InlayLoadout lo = InlayLoadout.For(held);
			if (!lo.Has(InlayEffect.Aether) || SecondsLeft(held) > 0)
				return true;
			readyAt[held.type] = Main.GameUpdateCount + (uint)(InlayEffects.CooldownTicks(InlayEffect.Aether) * lo.Cooldown(InlayEffect.Aether));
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
