using System;
using System.Collections.Generic;
using System.IO;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Content.Glyphs;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static ArcaneResonance.Content.Hammers.VigilMotion;

namespace ArcaneResonance.Content.Hammers
{
	public sealed class VigilSwing : ModProjectile
	{
		private Player Owner => Main.player[Projectile.owner];
		private VigilHammer hammer;
		private VigilMotion motion;
		private GlyphId grip, face;
		private int age, facing, first = -1, impact = -100;
		private float aim, reach;
		private bool stopped;
		private long? receivedSerial;
		private int receivedRevision;
		private Vector2 offset, rebound;
		private readonly List<int> bodies = new(3);
		private readonly List<int> contacts = new(3);
		private readonly List<(float distance, int index)> near = new();
		private readonly Vector2[] trail = new Vector2[6];
		private int trails, paused;
		private List<(float distance, NPC npc, int body, int type, int dir)> splash;
		private int splashDamage;

		public override void SetDefaults()
		{
			Projectile.width = Projectile.height = Radius * 2;
			Projectile.DamageType = DamageClass.Melee;
			Projectile.noEnchantments = true;
			Projectile.friendly = true;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.ownerHitCheck = true;
			Projectile.penetrate = -1;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = -1;
			Projectile.timeLeft = 1200;
		}

		public override bool ShouldUpdatePosition() => false;
		public override bool? CanCutTiles() => false;
		public override bool? CanDamage() => contacts.Count != 0 && Projectile.owner == Main.myPlayer;
		public override bool? CanHitNPC(NPC target) => contacts.Contains(target.whoAmI) ? null : false;
		public override bool CanHitPvp(Player target) => false;
		// CanHitNPC already narrowed the set to the swept head, including the path between frames.
		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) => contacts.Count != 0;

		// Verify the equipped copy, not just its type. Late aim updates never restart a strike.
		public override void SendExtraAI(BinaryWriter writer)
		{
			var item = hammer ?? Owner.HeldItem.ModItem as VigilHammer;
			writer.Write(item?.Serial ?? 0L);
			writer.Write(item?.Revision ?? 0);
		}

		public override void ReceiveExtraAI(BinaryReader reader)
		{
			receivedSerial = reader.ReadInt64();
			receivedRevision = reader.ReadInt32();
		}

		private bool Begin(Player p)
		{
			hammer = p.HeldItem.ModItem as VigilHammer;
			if (hammer == null || !float.IsFinite(Projectile.ai[0]) || !float.IsFinite(Projectile.ai[1]))
				return false;
			bool slam = Projectile.ai[1] < 0;
			int ticks = Math.Clamp((int)MathF.Abs(Projectile.ai[1]), 12, 540);
			if (Main.netMode == NetmodeID.Server) {
				var state = p.GetModPlayer<VigilPlayer>();
				if (state.Recovery > 4 || receivedSerial != hammer.Serial || receivedRevision != hammer.Revision)
					return false;
				ticks = Math.Max(ticks, hammer.Ticks(p, slam) - 1);
				state.Recovery = ticks;
			}
			motion = new(slam, ticks);
			grip = hammer.Read(2, p);
			face = hammer.Read(slam ? 1 : 0, p);
			reach = VigilRules.Reach(hammer.Tier, grip);
			facing = Projectile.ai[2] < 0 ? -1 : 1;
			return true;
		}

		public override void AI()
		{
			contacts.Clear();
			if (Projectile.owner >= Main.maxPlayers || !Owner.active || Owner.dead || Owner.noItems || Owner.CCed
				|| (age == 0 && !Begin(Owner)) || Owner.HeldItem.ModItem != hammer || age >= motion.Duration) {
				Projectile.Kill();
				return;
			}
			Player p = Owner;
			if (age <= motion.Start - 4 && Projectile.owner == Main.myPlayer) {
				Vector2 mouse = Main.MouseWorld;
				if (p.gravDir < 0)
					mouse.Y = Main.screenPosition.Y + Main.screenHeight - Main.mouseY;
				Projectile.ai[0] = (mouse - p.MountedCenter).SafeNormalize(Vector2.UnitX * facing).ToRotation();
				if (MathF.Abs(mouse.X - p.Center.X) > 3)
					Projectile.ai[2] = mouse.X >= p.Center.X ? 1 : -1;
				if (age == motion.Start - 4)
					Projectile.netUpdate = true;
			}
			if (age < motion.Start && float.IsFinite(Projectile.ai[0])) {
				aim = Projectile.ai[0];
				facing = Projectile.ai[2] < 0 ? -1 : 1;
			}
			p.ChangeDir(facing);
			p.heldProj = Projectile.whoAmI;
			if (age == motion.Start - 1)
				VigilFx.Wind(p.MountedCenter, motion.Slam);
			int tick = age - paused;
			bool freeze = !stopped && age - impact is 1 or 2;
			if (freeze)
				paused++;
			else if (tick == motion.End)
				FinishSplash();

			offset = motion.Offset(tick + 1, aim, facing, p.gravDir, reach);
			if (motion.Active(tick) && !stopped && !freeze)
				Sweep(p, tick);
			int since = age - impact;
			if (freeze || since == 0)
				offset = rebound;
			else if (stopped) {
				// Two ticks of hit stop are part of the existing animation. No frozen player or extra hit.
				float kick = MathF.Sin(MathF.PI * Ease((since - 1) / 6f));
				Vector2 bounce = rebound.RotatedBy(-0.28f * kick * facing * p.gravDir) * (1 - 0.1f * kick);
				offset = Vector2.Lerp(bounce, offset, Ease((since - 2) / 11f));
			}
			Projectile.Center = p.MountedCenter + offset;
			Projectile.rotation = offset.ToRotation();
			float rotation = Projectile.rotation - MathHelper.PiOver2;
			p.SetCompositeArmBack(true, Player.CompositeArmStretchAmount.ThreeQuarters, rotation - 0.36f * facing);
			p.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, rotation);
			if (tick >= motion.Start && tick < motion.End + trail.Length) {
				for (int i = trail.Length - 1; i > 0; i--)
					trail[i] = trail[i - 1];
				trail[0] = Projectile.Center;
				trails = Math.Min(trails + 1, trail.Length);
			}
			if (++age >= motion.Duration)
				Projectile.Kill();
		}

		private void Sweep(Player p, int tick)
		{
			Vector2 at = p.MountedCenter;
			Vector2 prev = at + motion.Offset(tick, aim, facing, p.gravDir, reach);
			int limit = motion.Slam ? 1 : 3;
			// Sample in time order. Resolve ties by distance, then NPC index, before the engine visits NPCs.
			int steps = Math.Max(2, (int)MathF.Ceiling(reach * 3.6f / ((motion.End - motion.Start) * 4)));
			for (int j = 1; j <= steps && bodies.Count < limit; j++) {
				Vector2 pt = at + motion.Offset(tick + j / (float)steps, aim, facing, p.gravDir, reach);
				if (motion.Slam) {
					Contact terrain = Terrain(prev, pt, p);
					if (terrain != Contact.Air) {
						StopAt(pt - at);
						VigilFx.Impact(pt, facing, true, true, Projectile.owner);
						if (terrain == Contact.Floor && Collision.CanHitLine(at, 1, 1, prev, 1, 1))
							p.GetModPlayer<VigilPlayer>().Strike(hammer, true, grip, facing, prev, true);
						break;
					}
				}
				prev = pt;
				near.Clear();
				foreach (NPC n in Main.ActiveNPCs) {
					if (DistanceSquared(pt, n.Hitbox) > Radius * Radius || bodies.Contains(VigilRules.Body(n)) ||
						(!n.CanBeChasedBy(Projectile) && n.type != NPCID.TargetDummy) ||
						!Collision.CanHitLine(at, 1, 1, pt, 1, 1) || !Collision.CanHitLine(at, 1, 1, n.position, n.width, n.height))
						continue;
					near.Add((Vector2.DistanceSquared(pt, n.Center), n.whoAmI));
				}
				near.Sort();
				foreach (var pair in near) {
					NPC n = Main.npc[pair.index];
					int body = VigilRules.Body(n);
					if (bodies.Contains(body))
						continue;
					bodies.Add(body);
					contacts.Add(n.whoAmI);
					if (first < 0) {
						first = n.whoAmI;
						StopAt(pt - at);
						// The server replays geometry for the bell only. Native projectile hits run on the owner.
						if (Main.netMode == NetmodeID.Server && n.type != NPCID.TargetDummy)
							p.GetModPlayer<VigilPlayer>().Strike(hammer, motion.Slam, grip, facing, pt, false);
						if (Main.myPlayer != Projectile.owner)
							VigilFx.Impact(pt, facing, motion.Slam, false, Projectile.owner);
					}
					if (bodies.Count >= limit)
						break;
				}
			}
		}

		private void StopAt(Vector2 point)
		{
			stopped = motion.Slam;
			impact = age;
			rebound = point;
		}

		private SpellChain Chain => new(GlyphId.Touch, face);

		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
		{
			bool primary = target.whoAmI == first;
			if (primary || grip == GlyphId.Touch)
				GlyphImpact.Modify(target, Chain, 1, Owner.Center, ref modifiers, primary);
			int cap = VigilRules.BossCap(Main.npc[VigilRules.Body(target)]);
			if (cap != int.MaxValue)
				modifiers.SetMaxDamage(cap);
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			if (damageDone <= 0 || Projectile.owner != Main.myPlayer)
				return;
			bool primary = target.whoAmI == first;
			if (primary) {
				VigilFx.Impact(Owner.MountedCenter + rebound, facing, motion.Slam, false, Projectile.owner);
				if (target.type != NPCID.TargetDummy)
					Owner.GetModPlayer<VigilPlayer>().Strike(hammer, motion.Slam, grip, facing, target.Center, false);
				if (GlyphImpact.React(target, Chain))
					QueueSplash(target, damageDone);
			}
			if (primary || grip == GlyphId.Touch)
				GlyphImpact.Apply(target, Chain, 1);
		}

		private void QueueSplash(NPC target, int damage)
		{
			splash = new();
			splashDamage = Math.Max(1, (int)(damage * SpellBalance.VaporShare));
			foreach (NPC n in Main.ActiveNPCs) {
				float d = Vector2.DistanceSquared(target.Center, n.Center);
				if (d <= 64 * 64 && n.CanBeChasedBy(Projectile) &&
					Collision.CanHitLine(target.position, target.width, target.height, n.position, n.width, n.height))
					splash.Add((d, n, VigilRules.Body(n), n.type, n.Center.X >= target.Center.X ? 1 : -1));
			}
		}

		public override void OnKill(int timeLeft) => FinishSplash();

		private void FinishSplash()
		{
			if (splash == null || Main.myPlayer != Projectile.owner)
				return;
			splash.Sort((a, b) => a.distance != b.distance ? a.distance.CompareTo(b.distance) : a.npc.whoAmI.CompareTo(b.npc.whoAmI));
			int left = 2;
			foreach (var s in splash) {
				if (s.type != s.npc.type || !s.npc.CanBeChasedBy(Projectile) || VigilRules.Body(s.npc) != s.body || bodies.Contains(s.body))
					continue;
				bodies.Add(s.body);
				int amount = Math.Min(splashDamage, VigilRules.BossCap(Main.npc[s.body]));
				s.npc.SimpleStrikeNPC(amount, s.dir, false, 0, DamageClass.Melee);
				if (--left == 0)
					break;
			}
			splash = null;
		}

		public override bool PreDraw(ref Color lightColor)
		{
			if (age > 0 && hammer != null)
				VigilFx.Draw(Projectile, Owner, face, motion.Slam, facing, trail, trails, age - paused - motion.End, lightColor);
			return false;
		}
	}
}
