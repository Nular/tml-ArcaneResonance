using System;
using System.Collections.Generic;
using System.IO;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Content.Glyphs;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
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
		private GlyphId grip = GlyphId.None, face = GlyphId.None, form = GlyphId.None, modifier = GlyphId.None;
		private float distance = 240f;
		private bool field, released, committed, struck;
		private int held, charge, echoes;
		private GlyphId imprint = GlyphId.None;
		internal int Charge => charge;
		internal GlyphId Face => face;
		internal float Spread => VigilRules.Spread(charge, echoes);
		private float HeadSize => (1.4f + (hammer.Tier - 1) * 0.035f) * Spread;
		private float HeadRadius => Radius * (HeadSize / 1.4f);
		private Vector2? floor;
		internal VigilArt Art { get; private set; }
		private readonly HashSet<int> damagedBodies = new();
		private readonly record struct ContactHit(int Body, float Damage, bool Combo, bool Inscribe, Vector2 At);
		private int age, facing, first = -1, impact = -100;
		private float aim, reach;
		private bool hitTerrain;
		private int revision;
		private long? receivedSerial;
		private int receivedRevision;
		private Vector2 offset, rebound;
		// The head, the form attack and the splash each keep their own list, so a close fight earns both hits.
		private readonly HashSet<int> bodies = new(), artHits = new(), splashed = new();
		private readonly Dictionary<int, ContactHit> contacts = new(3);
		private readonly List<(float distance, int index)> near = new();
		private readonly Vector2[] trail = new Vector2[11];
		private int trails, paused;
		private List<(float distance, NPC npc, int body, int type, int dir, int damage)> splash;

		// The projectile stays by its wielder even if the visible hammer has crossed the screen.
		public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 1400;

		public override void SetDefaults()
		{
			Projectile.width = Projectile.height = Radius * 2;
			Projectile.DamageType = DamageClass.Melee;
			Projectile.noEnchantments = true;
			Projectile.friendly = true;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			// Each swept contact below checks the actual exposed part of the target. Vanilla's
			// second centre-to-centre test rejects slimes just over the lip of a step.
			Projectile.ownerHitCheck = false;
			Projectile.penetrate = -1;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = -1;
			Projectile.timeLeft = 1200;
		}

		public override bool ShouldUpdatePosition() => false;
		public override bool? CanCutTiles() => false;
		public override bool? CanDamage() => contacts.Count != 0 && Projectile.owner == Main.myPlayer;
		public override bool? CanHitNPC(NPC target) => contacts.ContainsKey(target.whoAmI) ? null : false;
		public override bool CanHitPvp(Player target) => false;
		// CanHitNPC already narrowed the set to the swept head, including the path between frames.
		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) => contacts.Count != 0;

		public override void OnSpawn(IEntitySource source)
		{
			if (Projectile.owner == Main.myPlayer)
				CaptureAim(Owner);
		}

		private void CaptureAim(Player player)
		{
			Vector2 mouse = Main.MouseWorld;
			if (player.gravDir < 0)
				mouse.Y = Main.screenPosition.Y + Main.screenHeight - Main.mouseY;
			Vector2 delta = mouse - player.MountedCenter;
			distance = delta.Length();
			Projectile.ai[0] = delta.SafeNormalize(Vector2.UnitX * player.direction).ToRotation();
			if (MathF.Abs(mouse.X - player.Center.X) > 3)
				Projectile.ai[2] = mouse.X >= player.Center.X ? 1 : -1;
		}

		// Verify the equipped copy, not just its type. Late aim updates never restart a strike.
		public override void SendExtraAI(BinaryWriter writer)
		{
			var item = hammer ?? Owner.HeldItem.ModItem as VigilHammer;
			writer.Write(item?.Serial ?? 0L);
			writer.Write(item?.Revision ?? 0);
			writer.Write(distance);
			writer.Write((byte)held);
			writer.Write(committed);
			// Observers do not have the attacker's private research list.
			int side = Projectile.ai[1] < 0 ? 1 : 0;
			writer.Write((byte)(item?.Read(Carving.Form(side), Owner) ?? GlyphId.None));
			writer.Write((byte)(item?.Read(Carving.Mod(side), Owner) ?? GlyphId.None));
			writer.Write((byte)(item?.Read(side, Owner) ?? GlyphId.None));
			writer.Write((byte)(item?.Read(2, Owner) ?? GlyphId.None));
		}

		public override void ReceiveExtraAI(BinaryReader reader)
		{
			receivedSerial = reader.ReadInt64();
			receivedRevision = reader.ReadInt32();
			float d = reader.ReadSingle();
			if (float.IsFinite(d) && !released)
				distance = Math.Clamp(d, 1, 1024);
			int elapsed = reader.ReadByte();
			bool letGo = reader.ReadBoolean();
			if (!committed && !released) {
				held = Math.Min(elapsed, VigilRules.MaxCharge((Owner.HeldItem.ModItem as VigilHammer)?.Tier ?? 1) * VigilRules.ChargeTicks);
				committed = letGo;
			}
			var style = (GlyphId)reader.ReadByte();
			var enhancement = (GlyphId)reader.ReadByte();
			var effect = (GlyphId)reader.ReadByte();
			var handle = (GlyphId)reader.ReadByte();
			if (Main.netMode == NetmodeID.MultiplayerClient && Projectile.owner != Main.myPlayer && !released) {
				form = style;
				modifier = enhancement;
				face = effect;
				grip = handle;
			}
		}

		private bool Begin(Player p)
		{
			hammer = p.HeldItem.ModItem as VigilHammer;
			if (hammer == null || !float.IsFinite(Projectile.ai[0]) || !float.IsFinite(Projectile.ai[1]))
				return false;
			bool slam = Projectile.ai[1] < 0;
			// The signed duration comes from the item's actual animation and travels with the projectile.
			// All peers use it so a fast swing has the same contact and release ticks everywhere.
			int ticks = Math.Clamp((int)MathF.Abs(Projectile.ai[1]), MinDuration, 540);
			if (Main.netMode == NetmodeID.Server) {
				var state = p.GetModPlayer<VigilPlayer>();
				if (state.Recovery > 4 || receivedSerial != hammer.Serial || receivedRevision != hammer.Revision)
					return false;
				state.Recovery = ticks;
			}
			revision = hammer.Revision;
			motion = new(slam, ticks);
			int side = slam ? 1 : 0;
			if (Main.netMode != NetmodeID.MultiplayerClient || Projectile.owner == Main.myPlayer) {
				grip = hammer.Read(2, p);
				face = hammer.Read(side, p);
				form = hammer.Read(Carving.Form(side), p);
				modifier = hammer.Read(Carving.Mod(side), p);
			}
			field = hammer.Tier == 8 && p.GetModPlayer<VigilPlayer>().Field > 0;
			reach = VigilRules.Reach(hammer.Tier, grip);
			facing = Projectile.ai[2] < 0 ? -1 : 1;
			return true;
		}

		// Hold the last part of the wind-up, never the impact or recovery. A tap keeps
		// the normal timing. The owner sends a final locked aim, even on a quick release.
		private bool WindUp(Player p, VigilPlayer state)
		{
			bool local = Projectile.owner == Main.myPlayer;
			int cap = VigilRules.MaxCharge(hammer.Tier);
			if (committed) {
				charge = Math.Min(cap, held / VigilRules.ChargeTicks);
				if (local)
					Projectile.netUpdate = true;
				return false;
			}
			if (held < cap * VigilRules.ChargeTicks)
				held++;
			int level = held / VigilRules.ChargeTicks;
			if (level > charge)
				VigilFx.Chime(p.MountedCenter + offset, level, Projectile.owner, face, level == cap);
			charge = level;
			if (local && Main.GameUpdateCount % 6 == 0)
				Projectile.netUpdate = true;
			int remaining = motion.Duration - age;
			p.itemTime = p.itemAnimation = remaining;
			// PostUpdate has already counted this tick, before the projectile AI.
			state.Recovery = remaining - 1;
			Projectile.timeLeft = 1200;
			float lift = 0.04f * MathF.Sin((float)Main.GameUpdateCount * 0.12f);
			offset = motion.Offset(motion.Start, aim, facing, p.gravDir, reach)
				.RotatedBy((lift - 0.06f * charge) * facing * p.gravDir);
			Pose(p);
			VigilFx.Gather(Projectile.Center, p, charge, face);
			return true;
		}

		private void Pose(Player p)
		{
			Projectile.Center = p.MountedCenter + offset;
			Projectile.rotation = offset.ToRotation();
			float rotation = Projectile.rotation - MathHelper.PiOver2;
			p.SetCompositeArmBack(true, Player.CompositeArmStretchAmount.ThreeQuarters, rotation - 0.36f * facing);
			p.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, rotation);
		}

		public override void AI()
		{
			contacts.Clear();
			if (released && splash != null)
				FinishSplash();
			if (Projectile.owner >= Main.maxPlayers || !Owner.active || Owner.dead || Owner.noItems || Owner.CCed
				|| (age == 0 && !Begin(Owner)) || Owner.HeldItem.ModItem != hammer || hammer.Revision != revision
				|| (receivedSerial.HasValue && (receivedSerial != hammer.Serial || receivedRevision != hammer.Revision))) {
				Projectile.Kill();
				return;
			}
			Player p = Owner;
			if (age >= motion.Duration) {
				// A long throw can finish after the arms are free. Never overwrite a later swing's pose.
				if (Art?.Active != true) {
					Projectile.Kill();
					return;
				}
				Projectile.Center = p.MountedCenter;
				if (motion.Slam && !struck && echoes > 0)
					p.GetModPlayer<VigilPlayer>().Drawing = true;
				Art.Tick();
				return;
			}
			if (age <= motion.AimLockTick && Projectile.owner == Main.myPlayer && !committed) {
				if (motion.Slam) {
					if (VigilPlayer.InMenu(p)) {
						Projectile.Kill();
						return;
					}
					// Latch release even before the charge pose. A second press cannot turn a tap into a hold.
					committed = !p.controlUseTile;
				}
				CaptureAim(p);
				if (!motion.Slam && age == motion.AimLockTick)
					Projectile.netUpdate = true;
			}
			if (age < motion.Start && float.IsFinite(Projectile.ai[0])) {
				aim = Projectile.ai[0];
				facing = Projectile.ai[2] < 0 ? -1 : 1;
			}
			p.ChangeDir(facing);
			p.heldProj = Projectile.whoAmI;
			if (motion.Slam && (age <= motion.End + paused || !struck && echoes > 0 && Art?.Active == true)) {
				var state = p.GetModPlayer<VigilPlayer>();
				state.Drawing = true;
				if (age == motion.AimLockTick) {
					if (WindUp(p, state))
						return;
					echoes = state.Stacks;
					imprint = state.EchoGlyph;
					reach *= Spread;
				}
			}
			if (age == motion.Start - 1)
				VigilFx.Wind(p.MountedCenter, motion.Slam);
			int tick = age - paused;
			bool freeze = !hitTerrain && age - impact is 1 or 2;
			if (freeze)
				paused++;
			else if (tick == motion.End) {
				released = true;
				FinishSplash();
				if (form is not (GlyphId.None or GlyphId.Touch) || floor.HasValue || field) {
					Art = new VigilArt(this, p, form, modifier, hammer.Tier, facing, aim.ToRotationVector2(), distance, floor, field);
				}
			}
			if (Art?.Active == true)
				Art.Tick();

			offset = motion.Offset(tick + 1, aim, facing, p.gravDir, reach);
			if (motion.Active(tick) && !hitTerrain && !freeze)
				Sweep(p, tick);
			int since = age - impact;
			if (freeze || since == 0)
				offset = rebound;
			else if (hitTerrain) {
				// Two ticks of hit stop are part of the existing animation. No frozen player or extra hit.
				float kick = MathF.Sin(MathF.PI * Ease((since - 1) / 6f));
				Vector2 bounce = rebound.RotatedBy(-0.28f * kick * facing * p.gravDir) * (1 - 0.1f * kick);
				// Recover from the actual point of contact instead of finishing the arc through the floor.
				Vector2 rest = rebound.RotatedBy(-0.48f * facing * p.gravDir) * 0.85f;
				offset = Vector2.Lerp(bounce, rest, Ease((since - 2) / 11f));
			}
			Pose(p);
			if (tick >= motion.Start && tick < motion.End + trail.Length
				&& (trails == 0 || Vector2.DistanceSquared(trail[0], Projectile.Center) > 1)) {
				for (int i = trail.Length - 1; i > 0; i--)
					trail[i] = trail[i - 1];
				trail[0] = Projectile.Center;
				trails = Math.Min(trails + 1, trail.Length);
			}
			if (++age >= motion.Duration && Art?.Active != true && contacts.Count == 0)
				Projectile.Kill();
		}

		private static bool Target(NPC n) => n.type == NPCID.TargetDummy ||
			(n.life > 0 && !n.friendly && !n.dontTakeDamage && !n.immortal && !n.CountsAsACritter);

		private void Sweep(Player p, int tick)
		{
			Vector2 at = p.MountedCenter;
			Vector2 prev = at + motion.Offset(tick, aim, facing, p.gravDir, reach);
			float scale = VigilRules.ShapeScale(form, modifier);
			float radius = HeadRadius;
			int steps = Math.Max(2, (int)MathF.Ceiling(reach * scale * 3.6f / ((motion.End - motion.Start) * 5)));
			for (int j = 1; j <= steps; j++) {
				Vector2 pt = at + motion.Offset(tick + j / (float)steps, aim, facing, p.gravDir, reach);
				Contact terrain = motion.Slam ? Terrain(prev, pt, p) : Contact.Air;
				Vector2 head = terrain == Contact.Air ? pt : prev;
				// Sweep a broad blade from the leading hand out to the rim. The first enemy
				// gives the hit stop, but never truncates the rest of the arc or the floor hit.
				Vector2 rim = at + (head - at) * scale;
				near.Clear();
				foreach (NPC n in Main.ActiveNPCs) {
					if (!Target(n) || bodies.Contains(VigilRules.Body(n)) || !Crosses(at, rim, radius * (scale > 1 ? 1.26f : 1f), n)
						|| !VigilGround.Exposed(at, n) && !VigilGround.Exposed(at - Vector2.UnitY * (p.gravDir * 15), n))
						continue;
					near.Add((Vector2.DistanceSquared(head, n.Center), n.whoAmI));
				}
				near.Sort();
				foreach (var pair in near) {
					NPC n = Main.npc[pair.index];
					int body = VigilRules.Body(n);
					if (!bodies.Add(body))
						continue;
					bool outer = scale > 1 && !Crosses(at, head, radius, n);
					float power = outer ? 1.03f : VigilRules.ContactPower(hammer.Tier);
					Vector2 contact = Vector2.Clamp(outer ? rim : head, n.position, n.position + n.Size);
					contacts.Add(n.whoAmI, new(body, power, first < 0, motion.Slam || first < 0 || grip == GlyphId.Touch, contact));
					if (first < 0) {
						FirstHit(n, contact);
						StopAt(head - at);
						if (Main.myPlayer != Projectile.owner)
							VigilFx.Impact(contact, facing, motion.Slam, false, Projectile.owner, face, Spread);
					}
				}
				if (terrain != Contact.Air) {
					hitTerrain = true;
					StopAt(prev - at);
					VigilFx.Impact(head, facing, true, true, Projectile.owner, face, Spread);
					// A hammer approaching the lip from the side may touch the riser a frame
					// before crossing the top. Let the wave mount that step, never a tall wall.
					bool top = VigilGround.Floor(pt + Vector2.UnitY * p.gravDir * GroundEdge, p.gravDir,
						32, 5, out var ground, !p.controlDown);
					if (!top)
						ground = prev;
					Vector2 above = ground - Vector2.UnitY * (p.gravDir * 12);
					if ((terrain == Contact.Floor || top) && (VigilGround.Visible(at, above)
						|| VigilGround.Visible(at - Vector2.UnitY * (p.gravDir * 15), above) || VigilGround.Visible(at, ground))) {
						if (top) {
							// Plant the enlarged metal rim on the surface instead of burying the face.
							float edge = MathF.Max(GroundEdge, 18 * HeadSize - 5);
							rebound.Y = ground.Y - at.Y - edge * p.gravDir;
						}
						if (form == GlyphId.None && hammer.Tier >= 2)
							floor = ground;
						if (first < 0)
							StrikeOnce(ground, true);
					}
					break;
				}
				prev = pt;
			}
		}

		private static bool Crosses(Vector2 origin, Vector2 rim, float radius, NPC n)
		{
			if (DistanceSquared(rim, n.Hitbox) <= radius * radius)
				return true;
			float along = 0;
			Vector2 hand = Vector2.Lerp(origin, rim, 0.12f);
			return Collision.CheckAABBvLineCollision(n.position, n.Size, hand, rim, radius * 2, ref along);
		}

		private void FirstHit(NPC n, Vector2 location)
		{
			first = n.whoAmI;
			if (Main.netMode == NetmodeID.Server && n.type != NPCID.TargetDummy)
				StrikeOnce(location, false);
		}

		private void StrikeOnce(Vector2 point, bool ground)
		{
			if (struck)
				return;
			struck = true;
			Owner.GetModPlayer<VigilPlayer>().Strike(hammer, motion.Slam, grip, facing, point, ground, charge);
		}

		// The form attack lands once per body, on top of the hammer head. A body the head already struck
		// never stops a throw or a shard. A follow-up can hit the same body again.
		internal NPC Project(Vector2 at, float radius, float damage, bool repeat = false) =>
			Project(at, radius, damage, out _, repeat);

		internal NPC Project(Vector2 at, float radius, float damage, out NPC firstContact, bool repeat = false)
		{
			firstContact = null;
			near.Clear();
			foreach (NPC n in Main.ActiveNPCs) {
				if (DistanceSquared(at, n.Hitbox) > radius * radius ||
					!Target(n) || !VigilGround.Exposed(at, n))
					continue;
				int root = VigilRules.Body(n);
				if (!repeat && artHits.Contains(root))
					continue;
				near.Add((Vector2.DistanceSquared(at, n.Center), n.whoAmI));
			}
			near.Sort();
			NPC hit = null;
			foreach (var pair in near) {
				NPC n = Main.npc[pair.index];
				int root = VigilRules.Body(n);
				if ((!repeat && artHits.Contains(root)) || AlreadyHere(root))
					continue;
				bool overlap = !repeat && bodies.Contains(root);
				if (!repeat)
					artHits.Add(root);
				bool primary = first < 0 && !repeat;
				contacts.Add(n.whoAmI, new(root, damage, primary, true, at));
				firstContact ??= n;
				if ((repeat || overlap) && Projectile.localNPCImmunity != null)
					Projectile.localNPCImmunity[n.whoAmI] = 0;
				if (primary)
					FirstHit(n, at);
				if (!overlap)
					hit ??= n;
			}
			if (hit != null && Projectile.owner != Main.myPlayer && !repeat && form is not (GlyphId.Strike or GlyphId.Foot))
				VigilFx.Impact(at, facing, motion.Slam, false, Projectile.owner, face, Spread);
			return hit;
		}

		internal bool HasHit(NPC n) => bodies.Contains(VigilRules.Body(n)) || artHits.Contains(VigilRules.Body(n));

		private bool AlreadyHere(int body)
		{
			foreach (var hit in contacts.Values)
				if (hit.Body == body)
					return true;
			return false;
		}

		private void StopAt(Vector2 point)
		{
			impact = age;
			rebound = point;
		}

		private SpellChain Chain => new(GlyphId.Touch, face);

		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
		{
			if (!contacts.TryGetValue(target.whoAmI, out var hit))
				return;
			modifiers.SourceDamage *= hit.Damage * VigilRules.Force(charge, echoes);
			bool react = hit.Combo || echoes > 0 && hit.Inscribe && !damagedBodies.Contains(hit.Body);
			if (react && imprint is GlyphId.Freeze or GlyphId.Soak && face == GlyphId.Push && !target.HasBuff<GlyphChill>())
				modifiers.SourceDamage *= GlyphImpact.IceBonus;
			if (react && imprint is GlyphId.Push or GlyphId.Pull && face is not (GlyphId.Push or GlyphId.Pull))
				GlyphImpact.Modify(target, new(GlyphId.Touch, imprint), 1, Owner.Center, ref modifiers, false);
			if (hit.Inscribe)
				GlyphImpact.Modify(target, Chain, 1, Owner.Center, ref modifiers, react);
			if (Etches)
				modifiers.FinalDamage *= EtchRules.DirectShare;
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			if (damageDone <= 0 || Projectile.owner != Main.myPlayer)
				return;
			if (!contacts.TryGetValue(target.whoAmI, out var contact))
				return;
			bool firstDamage = damagedBodies.Add(contact.Body);
			bool react = contact.Combo || echoes > 0 && contact.Inscribe && firstDamage;
			// Echoes carry the light face to the new target before the heavy glyph reacts.
			if (react && imprint != GlyphId.None && imprint != face)
				GlyphImpact.Apply(target, new(GlyphId.Touch, imprint), 1);
			if (contact.Combo) {
				// Brands and falling hammers already play a landing impact, even on a miss.
				if (!released || form is not (GlyphId.Strike or GlyphId.Foot))
					VigilFx.Impact(contact.At, facing, motion.Slam, false, Projectile.owner, face, Spread);
				if (target.type != NPCID.TargetDummy)
					StrikeOnce(contact.At, false);
			}
			if (react && GlyphImpact.React(target, Chain))
				QueueSplash(target, damageDone);
			if (contact.Inscribe)
				GlyphImpact.Apply(target, Chain, 1);
			// Every enemy a light blow reaches is marked. Any heavy hit spends them, its own face joining the chord.
			if (Etches)
				EtchSystem.Add(target, EtchRules.Stored(damageDone), EtchRules.Of(face), Projectile.DamageType);
			else if (grip == GlyphId.Etch && motion.Slam)
				EtchSystem.Detonate(target, EtchRules.Of(face), EtchRules.Charge(charge), Projectile.DamageType, Projectile.owner);
		}

		private bool Etches => grip == GlyphId.Etch && !motion.Slam && EtchRules.Of(face) != EtchTone.None;

		private void QueueSplash(NPC target, int damage)
		{
			splash ??= new();
			int splashDamage = Math.Max(1, (int)(damage * SpellBalance.VaporShare));
			int source = VigilRules.Body(target);
			foreach (NPC n in Main.ActiveNPCs) {
				float d = Vector2.DistanceSquared(target.Center, n.Center);
				int body = VigilRules.Body(n);
				if (body != source && d <= 64 * 64 && n.CanBeChasedBy(Projectile) &&
					VigilGround.Exposed(target.Center, n))
					splash.Add((d, n, body, n.type, n.Center.X >= target.Center.X ? 1 : -1, splashDamage));
			}
		}

		public override void OnKill(int timeLeft) => FinishSplash();

		private void FinishSplash()
		{
			if (splash == null || Main.myPlayer != Projectile.owner)
				return;
			splash.Sort((a, b) => a.distance != b.distance ? a.distance.CompareTo(b.distance) : a.npc.whoAmI.CompareTo(b.npc.whoAmI));
			foreach (var s in splash) {
				if (s.type != s.npc.type || !s.npc.CanBeChasedBy(Projectile) || VigilRules.Body(s.npc) != s.body || !splashed.Add(s.body))
					continue;
				s.npc.SimpleStrikeNPC(s.damage, s.dir, false, 0, DamageClass.Melee);
			}
			splash = null;
		}

		public override bool PreDraw(ref Color lightColor)
		{
			if (age > 0 && hammer != null && age < motion.Duration) {
				if (motion.Slam && held > 0 && age <= motion.Start && !committed)
					VigilFx.Charge(Projectile.Center, Owner, held, VigilRules.MaxCharge(hammer.Tier), face);
				if (form == GlyphId.Touch && !hitTerrain && age >= motion.Start && age - paused <= motion.End + 4)
					VigilFx.Projection(Projectile, Owner.MountedCenter + offset * VigilRules.ShapeScale(form, modifier),
						Projectile.rotation, HeadSize * 1.55f, face);
				if (Art?.InFlight != true)
					VigilFx.Draw(Projectile, Owner, face, motion.Slam, facing, trail, trails, age - paused - motion.End, lightColor,
						HeadSize, VigilRules.ShapeScale(form, modifier));
			}
			if (Art?.Active == true)
				Art.Draw(face);
			return false;
		}
	}
}
