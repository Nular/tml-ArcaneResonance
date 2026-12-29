using System;
using ArcaneResonance.Common.Casting;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using static ArcaneResonance.Common.Casting.GlyphId;

namespace ArcaneResonance.Content.Hammers
{
	// One controller per swing, including fragments and follow-ups. No spawned child can cast again.
	internal sealed class VigilArt
	{
		private readonly VigilSwing swing;
		private readonly Player owner;
		private readonly GlyphId form, mod;
		private readonly int tier, facing;
		private readonly float size, gravity;
		private readonly Vector2 origin, target;
		private bool pulsePending;
		private int age, follow, splitLife;
		private float waveDistance;
		private bool returning, done;
		private float traveled;
		private Vector2 point, velocity, impact, from;
		private Vector2[] shards, speeds, trail;
		private NPC followTarget;

		internal bool Active => !done || follow > 0 || splitLife > 0 || pulsePending;
		internal bool Returning => returning;
		internal bool InFlight => form == Bolt && !done;

		internal VigilArt(VigilSwing swing, Player p, GlyphId form, GlyphId mod, int tier, int facing,
			Vector2 direction, float distance, Vector2? floor, bool field)
		{
			this.swing = swing;
			owner = p;
			this.form = form;
			this.mod = mod;
			this.tier = tier;
			this.facing = facing;
			pulsePending = field;
			size = (mod == Area ? 1.35f : 1) * swing.Spread;
			gravity = p.gravDir;
			origin = p.MountedCenter;
			float limit = form == Foot ? 30 * 16 : VigilRules.ThrowRange(tier);
			target = origin + direction * Math.Clamp(distance, 1, limit);
			point = origin;
			switch (form) {
				case Bolt:
					velocity = direction * VigilRules.ThrowSpeed(tier);
					if (!Main.dedServ) {
						trail = new Vector2[5];
						Array.Fill(trail, origin);
					}
					break;
				case Strike:
					target = VigilGround.ClampAim(origin, target);
					point = from = DropStart(target);
					break;
				case Foot:
					point = VigilGround.Brand(origin, target, gravity);
					break;
				case None when floor.HasValue:
					point = floor.Value;
					break;
				case Orbit:
					break;
				default:
					done = true;
					break;
			}
		}

		private static bool Visible(Vector2 a, Vector2 b) => VigilGround.Visible(a, b);

		private static bool Clear(Vector2 at)
		{
			Point cell = at.ToTileCoordinates();
			return WorldGen.InWorld(cell.X, cell.Y, 2) && !Collision.SolidCollision(at - new Vector2(3), 6, 6);
		}

		private Vector2 DropStart(Vector2 anvil)
		{
			Vector2 step = Vector2.UnitY * (-8 * gravity), top = anvil;
			for (int i = 0; i < 20 && Clear(top + step); i++)
				top += step;
			return top;
		}

		private NPC Nearest(Vector2 at, float radius, bool cone)
		{
			NPC best = null;
			float distance = radius * radius;
			foreach (NPC n in Main.ActiveNPCs) {
				Vector2 offset = n.Center - at;
				float d = offset.LengthSquared();
				if (d > distance || !n.CanBeChasedBy(swing.Projectile) || !Visible(at, n.Center))
					continue;
				if (cone && (Vector2.Dot(velocity, offset) < 0 || swing.HasHit(n)))
					continue;
				best = n;
				distance = d;
			}
			return best;
		}

		internal void Tick()
		{
			if (follow > 0)
				FollowUp();
			if (splitLife > 0)
				Fragments();
			if (!done) {
				switch (form) {
					case Bolt: Throw(); break;
					case Strike: Fall(); break;
					case Foot: Brand(); break;
					case Orbit: Orbiting(); break;
					case None: Wave(); break;
				}
			}
			// Resolve the player-aimed hit first. If the field picked that same body, pulse next tick
			// so a coincident strike cannot swallow the main attack or its bell charge.
			if (pulsePending && age >= 3) {
				NPC enemy = Nearest(owner.Center, 42 * 16, false);
				if (enemy == null)
					pulsePending = false;
				else if (swing.Project(enemy.Center, 44 * swing.Spread, 0.26f, repeat: true) is NPC hit) {
					VigilFx.Impact(hit.Center, facing, false, false, owner.whoAmI, swing.Face, swing.Spread);
					pulsePending = false;
				}
				else if (age >= 4)
					pulsePending = false;
			}
			age++;
		}

		private void Throw()
		{
			if (trail != null) {
				for (int i = trail.Length - 1; i > 0; i--)
					trail[i] = trail[i - 1];
				trail[0] = point;
			}
			if (returning) {
				// The recall is harmless and accelerates toward a moving hand.
				Vector2 toHand = owner.MountedCenter - point;
				float speed = VigilRules.ThrowSpeed(tier) * 1.55f;
				velocity = Vector2.Lerp(velocity, toHand.SafeNormalize(Vector2.Zero) * speed, 0.57f);
				if (toHand.Length() <= speed || age > 68)
					done = true;
				else
					point += velocity;
				return;
			}
			if (mod == Seek && Nearest(point, 25 * 16, true) is NPC n) {
				Vector2 desired = (n.Center + n.velocity * 3 - point).SafeNormalize(Vector2.UnitX * facing);
				velocity = Vector2.Lerp(velocity, desired * velocity.Length(), 0.19f)
					.SafeNormalize(desired) * VigilRules.ThrowSpeed(tier);
			}
			int steps = (int)MathF.Ceiling(velocity.Length() / 6);
			Vector2 step = velocity / steps;
			for (int i = 0; i < steps; i++) {
				bool blocked = !Clear(point + step);
				NPC stoppedBy = null;
				if (!blocked) {
					point += step;
					traveled += step.Length();
					bool judgment = mod == Trigger;
					stoppedBy = swing.Project(point, 22 * size, judgment ? 0.78f : 0.88f, out NPC firstContact);
					NPC targetHit = judgment ? firstContact : tier >= 6 ? stoppedBy : null;
					if (followTarget == null && targetHit != null) {
						followTarget = targetHit;
						impact = point;
						follow = 10;
						from = DropStart(impact);
					}
				}
				if (!blocked && stoppedBy == null && traveled < VigilRules.ThrowRange(tier))
					continue;
				returning = true;
				if (mod == Split)
					SplitHead();
				if (blocked)
					VigilFx.Impact(point, facing, false, true, owner.whoAmI, swing.Face, swing.Spread);
				break;
			}
		}

		private void SplitHead()
		{
			shards = new[] { point, point, point };
			speeds = new Vector2[3];
			for (int i = 0; i < 3; i++)
				speeds[i] = velocity.RotatedBy((i - 1) * 0.62f) * 0.68f;
			splitLife = 13;
		}

		private void Fragments()
		{
			for (int i = 0; i < 3; i++) {
				if (speeds[i] == Vector2.Zero)
					continue;
				Vector2 step = speeds[i] / 4;
				for (int k = 0; k < 4; k++) {
					if (!Clear(shards[i] + step)) {
						speeds[i] = Vector2.Zero;
						break;
					}
					shards[i] += step;
					if (swing.Project(shards[i], 13 * size, 0.48f) != null) {
						speeds[i] = Vector2.Zero;
						break;
					}
				}
			}
			splitLife--;
		}

		private void FollowUp()
		{
			// Short tracking window so ordinary flight does not outrun the second strike.
			if (followTarget.active && Vector2.DistanceSquared(impact, followTarget.Center) < 160 * 160 && Visible(impact, followTarget.Center))
				impact = Vector2.Lerp(impact, followTarget.Center, 0.55f);
			if (--follow != 0)
				return;
			bool judgment = mod == Trigger;
			swing.Project(impact, (judgment ? 64 : 44) * size, judgment ? 0.40f : 0.24f, repeat: true);
			VigilFx.Impact(impact, facing, judgment, false, owner.whoAmI, swing.Face, swing.Spread);
		}

		private void Fall()
		{
			point = Vector2.Lerp(from, target, VigilMotion.Ease(age / 9f));
			if (age < 9)
				return;
			swing.Project(target, 76 * size, 0.94f);
			VigilFx.Impact(target, facing, true, false, owner.whoAmI, swing.Face, swing.Spread);
			done = true;
		}

		private void Brand()
		{
			if (age < (mod == Delay ? 30 : 12))
				return;
			float radius = (mod == Delay ? 104 : 84) * size;
			swing.Project(point - Vector2.UnitY * (gravity * 12), radius, mod == Delay ? 1.09f : 0.86f);
			VigilPulse.Erupt(point, radius, gravity, swing.Face, owner.whoAmI);
			VigilFx.Impact(point, facing, true, true, owner.whoAmI, swing.Face, swing.Spread);
			done = true;
		}

		private Vector2 Satellite(int i, float tick)
		{
			float theta = tick * facing * 0.17f + i * MathHelper.TwoPi / 3;
			float radius = (52 + 65 * MathF.Sin(MathF.PI * tick / 37)) * size;
			return owner.MountedCenter + theta.ToRotationVector2() * radius;
		}

		private void Orbiting()
		{
			for (int i = 0; i < 3; i++) {
				for (int j = 1; j <= 3; j++) {
					point = Satellite(i, age + j / 3f);
					if (Visible(owner.MountedCenter, point))
						swing.Project(point, 22 * size, 0.76f);
				}
			}
			done = age >= 36;
		}

		private void Wave()
		{
			// Keep an actual travel budget. Each crest starts at the previous exposed surface,
			// so a half block, slope or short crack never accumulates a vertical rounding error.
			float range = 16 * (18 + 3 * swing.Charge + tier);
			for (int step = 0; step < 2; step++) {
				if (!VigilGround.Advance(point, facing, gravity, out var next)) {
					done = true;
					break;
				}
				waveDistance += MathF.Abs(next.X - point.X);
				point = next;
				Vector2 crest = point - Vector2.UnitY * (gravity * 22);
				swing.Project(crest, 34 * size, 0.68f);
				if (step == 0)
					VigilPulse.Crest(point, facing, gravity, size, swing.Face, owner.whoAmI);
				if (waveDistance >= range) {
					done = true;
					break;
				}
			}
		}

		internal void Draw(GlyphId face)
		{
			void Head(Vector2 at, float rotation, float scale) =>
				VigilFx.Projection(swing.Projectile, at, rotation, scale, face);
			if (!done) {
				switch (form) {
					case Bolt:
						VigilFx.FlightTrail(point, trail, returning, owner.whoAmI, face);
						Head(point, age * facing * 0.49f, 1.25f * size);
						break;
					case Strike:
						VigilFx.Sigil(target, 76 * size, age / 9f, face, owner.whoAmI);
						Head(point, gravity * MathHelper.PiOver2, size * 2.3f);
						break;
					case Foot:
						float fill = age / (mod == Delay ? 30f : 12f);
						VigilFx.Sigil(point, (mod == Delay ? 104 : 84) * size, fill, face, owner.whoAmI);
						Head(point - Vector2.UnitY * gravity * (52 - 42 * MathF.Pow(fill, 4)), gravity * MathHelper.PiOver2, size);
						break;
					case Orbit:
						for (int i = 0; i < 3; i++) {
							Vector2 head = Satellite(i, age);
							VigilFx.OrbitTrail(owner.MountedCenter, head, facing, owner.whoAmI, face);
							Head(head, age * 0.36f * facing, 0.85f * size);
						}
						break;
				}
			}
			if (follow > 0) {
				if (mod == Trigger)
					Head(Vector2.Lerp(from, impact, VigilMotion.Ease(1 - follow / 10f)), gravity * MathHelper.PiOver2, 1.65f);
				VigilFx.Sigil(impact, (mod == Trigger ? 64 : 44) * size, 1 - follow / 10f, face, owner.whoAmI);
			}
			if (splitLife > 0)
				for (int i = 0; i < 3; i++)
					if (speeds[i] != Vector2.Zero)
						Head(shards[i], age * 0.6f, 0.6f * size);
		}
	}
}
