using System.IO;
using ArcaneResonance.Common;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Net;
using ArcaneResonance.Common.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Content.Hammers
{
	public sealed class VigilPlayer : ModPlayer
	{
		internal int Echo, Stacks, Guard, Cooldown, Recovery, Delay, Field;
		internal GlyphId EchoGlyph = GlyphId.None;
		internal bool Drawing, Braced;
		internal int BlockFlash;
		private int delayedCharge, delayedStacks;
		internal Vector2 Mark;
		private int markFacing;
		private VigilHammer source, fieldSource, delayedSource;
		private VigilHammer buffered;
		private bool bufferedSlam;

		internal static bool InMenu(Player p) => p.mouseInterface || Main.playerInventory || Main.mapFullscreen ||
			Main.blockInput || Main.drawingPlayerChat || Main.editSign || Main.editChest || ArcaneUi.AnyOpen;

		// CopyInto has read both buttons. Give the new right press priority over auto-swing,
		// then let vanilla arbitrate NPC, tile and projectile interactions exactly once.
		public override void ProcessTriggers(TriggersSet triggersSet)
		{
			Player p = Player;
			if (p.HeldItem.ModItem is not VigilHammer || !p.controlUseTile || !Main.mouseRightRelease ||
				p.altFunctionUse == 2 && p.itemAnimation > 6)
				return;
			p.controlUseItem = false;
			p.releaseUseItem = true;
			p.altFunctionUse = 0;
		}

		// ManageRightClickFeatures has approved alt=1. Preserve one tap until ItemCheck
		// decrements animation 1 -> 0 and promotes alt 1 -> 2 on the first free tick.
		public override bool PreItemCheck()
		{
			Player p = Player;
			if (p.whoAmI != Main.myPlayer)
				return true;
			if (p.HeldItem.ModItem is not VigilHammer hammer) {
				buffered = null;
				return true;
			}
			bool right = p.altFunctionUse == 1;
			if (right) {
				p.altFunctionUse = 0;
				p.controlUseItem = false;
			}
			if (p.dead || p.noItems || p.CCed || InMenu(p) || VigilNet.Busy || p.tileInteractionHappened) {
				buffered = null;
				return true;
			}
			if (buffered != hammer)
				buffered = null;
			if (right || buffered == null && p.itemAnimation is > 0 and <= 6 && p.controlUseItem && Main.mouseLeftRelease) {
				buffered = hammer;
				bufferedSlam = right;
			}
			if (buffered != null && p.itemAnimation <= 1 && Recovery == 0) {
				p.releaseUseItem = p.controlUseItem = true;
				p.altFunctionUse = bufferedSlam ? 1 : 0;
				buffered = null;
			}
			return true;
		}

		// A dodge skips OnHurt. Only spend the first-hit shield on damage that actually landed.
		private bool CanBlock(PlayerDeathReason source, bool dodgeable, bool pvp) =>
			Guard > 0 && Braced && !Player.hostile && !pvp && dodgeable &&
			(source.SourceNPCIndex >= 0 || source.SourceProjectileType > 0);

		public override void ModifyHurt(ref Player.HurtModifiers modifiers)
		{
			if (CanBlock(modifiers.DamageSource, modifiers.Dodgeable, modifiers.PvP))
				modifiers.FinalDamage *= 2f / 3;
		}

		public override void OnHurt(Player.HurtInfo info)
		{
			if (!CanBlock(info.DamageSource, info.Dodgeable, info.PvP))
				return;
			Braced = false;
			BlockFlash = 15;
			VigilFx.Block(Player);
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
			Echo = Stacks = Guard = Cooldown = Recovery = Delay = Field = 0;
			EchoGlyph = GlyphId.None;
			Drawing = Braced = false;
			BlockFlash = 0;
			source = fieldSource = delayedSource = buffered = null;
		}

		public override void UpdateDead()
		{
			Echo = Stacks = Guard = Recovery = Delay = Field = 0;
			EchoGlyph = GlyphId.None;
			Drawing = Braced = false;
			BlockFlash = 0;
			source = fieldSource = delayedSource = buffered = null;
			if (Cooldown > 0)
				Cooldown--;
		}

		public override void PostUpdate()
		{
			if (Guard > 0 && --Guard == 0) Braced = false;
			if (BlockFlash > 0) BlockFlash--;
			if (Cooldown > 0) Cooldown--;
			if (Recovery > 0) Recovery--;
			if (Field > 0 && (--Field == 0 || Player.HeldItem.ModItem != fieldSource)) {
				Field = 0;
				fieldSource = null;
			}
			if (Echo > 0 && (Player.HeldItem.ModItem != source || !Drawing && --Echo == 0))
				ClearEcho();
			Drawing = false;
			if (Delay > 0 && --Delay == 0 && ArcaneNet.IsAuthority)
				Ring(Mark, markFacing, GlyphId.Pause, true, delayedCharge, delayedStacks);
		}

		internal void ClearEcho()
		{
			Echo = Stacks = 0;
			EchoGlyph = GlyphId.None;
			source = null;
			Sync();
		}

		// Multiplayer clients never choose recipients or grant a buff.
		internal void Strike(VigilHammer hammer, bool slam, GlyphId grip, int direction, Vector2 location, bool floor, int charge = 0)
		{
			if (!ArcaneNet.IsAuthority || Player.hostile || Player.dead || Player.HeldItem.ModItem != hammer)
				return;
			if (!slam) {
				Stacks = source == hammer ? System.Math.Min(Stacks + 1, VigilRules.EchoLimit) : 1;
				source = hammer;
				EchoGlyph = hammer.Read(0, Player);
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
				delayedCharge = charge;
				delayedStacks = Stacks;
				markFacing = direction;
				Delay = VigilRules.DelayTicks;
				ClearEcho();
			}
			else {
				// The offensive release works even while the defensive ward is on cooldown.
				Ring(Player.Center, direction, grip, false, charge, Stacks);
				ClearEcho();
			}
		}

		internal static bool Eligible(Player p) => p.active && !p.dead && !p.hostile && p.GetModPlayer<VigilPlayer>().Cooldown == 0;
		private static bool Visible(Vector2 point, Player p) =>
			Collision.CanHitLine(point, 1, 1, p.position, p.width, p.height);

		private void Ring(Vector2 center, int facing, GlyphId grip, bool delayed, int charge, int echoes)
		{
			if (Player.dead || Player.hostile || !Player.active)
				return;
			int range = VigilRules.GuardRange(grip, charge, echoes);
			int duration = VigilRules.GuardTime(charge, echoes);
			bool self = Eligible(Player) && (!delayed || (Player.Distance(center) <= range && Visible(center, Player)));
			bool sounded = self;
			if (self)
				Protect(duration);
			if (Player.team != 0) {
				foreach (Player p in Main.ActivePlayers) {
					if (p == Player || p.team != Player.team || !Eligible(p) || !Visible(center, p))
						continue;
					if (charge > 0 ? p.Distance(center) > range : !VigilRules.Behind(center, facing, p.Center, range))
						continue;
					p.GetModPlayer<VigilPlayer>().Protect(duration);
					sounded = true;
				}
			}
			if (!sounded)
				return;
			if (Player.HeldItem.ModItem is VigilHammer { Tier: 8 } h && (!delayed || delayedSource == h) && Field == 0) {
				fieldSource = h;
				Field = VigilRules.FieldTicks;
				Sync();
			}
			VigilNet.Bell(center, Player.whoAmI, range, charge);
		}

		internal void Protect(int duration = VigilRules.GuardTicks)
		{
			Guard = duration;
			Braced = true;
			BlockFlash = 0;
			Cooldown = VigilRules.Recovery;
			Sync();
		}

		public override void SyncPlayer(int toWho, int fromWho, bool newPlayer) => Sync(toWho);

		private void Sync(int toWho = -1)
		{
			if (Main.netMode != NetmodeID.Server)
				return;
			var packet = ArcaneNet.Start(VigilMsg.State);
			WriteState(packet);
			packet.Send(toWho);
		}

		internal void WriteState(BinaryWriter packet)
		{
			packet.Write((byte)Player.whoAmI);
			packet.Write((byte)Echo);
			packet.Write((byte)Stacks);
			packet.Write((byte)EchoGlyph);
			packet.Write((byte)Guard);
			packet.Write(Braced);
			packet.Write((short)Cooldown);
			packet.Write((byte)Delay);
			packet.Write((byte)Field);
			packet.WriteVector2(Mark);
		}

		internal static void Read(BinaryReader reader, int from)
		{
			int who = reader.ReadByte();
			if (who >= Main.maxPlayers)
				return;
			VigilPlayer v = Main.player[who].GetModPlayer<VigilPlayer>();
			v.Echo = reader.ReadByte();
			v.Stacks = reader.ReadByte();
			v.EchoGlyph = (GlyphId)reader.ReadByte();
			v.source = v.Echo > 0 ? v.Player.HeldItem.ModItem as VigilHammer : null;
			// Vanilla relays HurtInfo to every peer. An echo update in flight cannot restore a spent shield.
			int guard = reader.ReadByte();
			v.Braced = reader.ReadBoolean() && (v.Guard == 0 || v.Braced);
			v.Guard = guard;
			v.Cooldown = reader.ReadInt16();
			v.Delay = reader.ReadByte();
			v.Field = reader.ReadByte();
			v.fieldSource = v.Field > 0 ? v.Player.HeldItem.ModItem as VigilHammer : null;
			v.Mark = reader.ReadVector2();
		}
	}
}
