using System.IO;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Net;
using ArcaneResonance.Common.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Content.Hammers
{
	public sealed class VigilPlayer : ModPlayer
	{
		internal int Echo, Guard, Cooldown, Recovery, Delay, Field;
		internal Vector2 Mark;
		private int markFacing;
		private VigilHammer source, fieldSource, delayedSource;
		private VigilHammer buffered;
		private bool bufferedSlam;

		// Vanilla consumes a right-click before itemAnimation counts down. Catch a fresh tap in the
		// last six ticks, then replay it through the normal item-use path on the first free tick.
		public override bool PreItemCheck()
		{
			if (Player.whoAmI != Main.myPlayer)
				return true;
			if (Player.HeldItem.ModItem is not VigilHammer h || Player.dead || Player.CCed || Player.mouseInterface
				|| Main.playerInventory || Main.HoveringOverAnNPC || Main.SmartInteractShowingGenuine || VigilUI.IsOpen) {
				buffered = null;
				return true;
			}
			if (Player.itemAnimation is > 0 and <= 6) {
				bool right = Player.controlUseTile && Main.mouseRightRelease && !Player.tileInteractionHappened;
				if (right || (Player.controlUseItem && Main.mouseLeftRelease && Player.altFunctionUse == 0)) {
					buffered = h;
					bufferedSlam = right;
				}
			}
			if (Player.itemAnimation <= 1 && Recovery == 0 && buffered == h) {
				Player.releaseUseItem = Player.controlUseItem = true;
				Player.altFunctionUse = bufferedSlam ? 1 : 0;
				buffered = null;
			}
			if (buffered != h || Player.itemAnimation > 6)
				buffered = null;
			return true;
		}

		public override void PostUpdateEquips()
		{
			if (Guard <= 0 || Player.hostile)
				return;
			Player.noKnockback = true;
			Player.Limits().AddDamageReduction(VigilRules.GuardReduction);
		}

		public override void OnEnterWorld()
		{
			Echo = Guard = Cooldown = Recovery = Delay = Field = 0;
			source = fieldSource = delayedSource = buffered = null;
		}

		public override void UpdateDead()
		{
			Echo = Guard = Recovery = Delay = Field = 0;
			source = fieldSource = delayedSource = buffered = null;
			if (Cooldown > 0)
				Cooldown--;
		}

		public override void PostUpdate()
		{
			if (Guard > 0) Guard--;
			if (Cooldown > 0) Cooldown--;
			if (Recovery > 0) Recovery--;
			if (Field > 0 && (--Field == 0 || Player.HeldItem.ModItem != fieldSource)) {
				Field = 0;
				fieldSource = null;
			}
			if (Echo > 0 && (--Echo == 0 || Player.HeldItem.ModItem != source))
				ClearEcho();
			if (Delay > 0 && --Delay == 0 && ArcaneNet.IsAuthority)
				Ring(Mark, markFacing, 96, true);
		}

		internal void ClearEcho()
		{
			Echo = 0;
			source = null;
			Sync();
		}

		// Multiplayer clients never choose recipients or grant a buff.
		internal void Strike(VigilHammer hammer, bool slam, GlyphId grip, int direction, Vector2 location, bool floor)
		{
			if (!ArcaneNet.IsAuthority || Player.hostile || Player.dead || Player.HeldItem.ModItem != hammer)
				return;
			if (!slam) {
				source = hammer;
				Echo = VigilRules.EchoTicks;
				Sync();
				return;
			}
			if (Echo == 0 || source != hammer)
				return;
			if (floor && grip == GlyphId.Pause) {
				if (Delay > 0)
					return;
				Mark = location;
				delayedSource = hammer;
				markFacing = direction;
				Delay = VigilRules.DelayTicks;
				ClearEcho();
			}
			else if (Ring(Player.Center, direction, grip == GlyphId.Area ? 144 : 96, false))
				ClearEcho();
		}

		internal static bool Eligible(Player p) => p.active && !p.dead && !p.hostile && p.GetModPlayer<VigilPlayer>().Cooldown == 0;
		private static bool Visible(Vector2 point, Player p) =>
			Collision.CanHitLine(point, 1, 1, p.position, p.width, p.height);

		private bool Ring(Vector2 center, int facing, int range, bool delayed)
		{
			if (Player.dead || Player.hostile || !Player.active)
				return false;
			bool self = Eligible(Player) && (!delayed || (Player.Distance(center) <= range && Visible(center, Player)));
			Player ally = null;
			float best = float.MaxValue;
			if (Player.team != 0) {
				foreach (Player p in Main.ActivePlayers) {
					if (p == Player || p.team != Player.team || !Eligible(p) ||
						!VigilRules.Behind(center, facing, p.Center, range) || !Visible(center, p))
						continue;
					float dist = Vector2.DistanceSquared(center, p.Center);
					if (dist < best || (dist == best && p.whoAmI < ally.whoAmI)) {
						ally = p;
						best = dist;
					}
				}
			}
			if (self) Protect();
			if (ally != null) ally.GetModPlayer<VigilPlayer>().Protect();
			if (!self && ally == null)
				return false;
			if (Player.HeldItem.ModItem is VigilHammer { Tier: 8 } h && (!delayed || delayedSource == h) && Field == 0) {
				fieldSource = h;
				Field = VigilRules.FieldTicks;
				Sync();
			}
			VigilNet.Bell(center, Player.whoAmI);
			return true;
		}

		internal void Protect()
		{
			Guard = VigilRules.GuardTicks;
			Cooldown = VigilRules.Recovery;
			Sync();
		}

		public override void SyncPlayer(int toWho, int fromWho, bool newPlayer) => Sync(toWho);

		private void Sync(int toWho = -1)
		{
			if (Main.netMode != NetmodeID.Server)
				return;
			var packet = ArcaneNet.Start(VigilMsg.State);
			packet.Write((byte)Player.whoAmI);
			packet.Write((byte)Echo);
			packet.Write((byte)Guard);
			packet.Write((short)Cooldown);
			packet.Write((byte)Delay);
			packet.Write((byte)Field);
			packet.WriteVector2(Mark);
			packet.Send(toWho);
		}

		internal static void Read(BinaryReader reader, int from)
		{
			int who = reader.ReadByte();
			if (who >= Main.maxPlayers)
				return;
			VigilPlayer v = Main.player[who].GetModPlayer<VigilPlayer>();
			v.Echo = reader.ReadByte();
			v.source = v.Echo > 0 ? v.Player.HeldItem.ModItem as VigilHammer : null;
			v.Guard = reader.ReadByte();
			v.Cooldown = reader.ReadInt16();
			v.Delay = reader.ReadByte();
			v.Field = reader.ReadByte();
			v.fieldSource = v.Field > 0 ? v.Player.HeldItem.ModItem as VigilHammer : null;
			v.Mark = reader.ReadVector2();
		}
	}
}
