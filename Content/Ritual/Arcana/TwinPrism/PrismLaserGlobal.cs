using System;
using System.IO;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Content.Ritual.Arcana.TwinPrism
{
	/// <summary>
	/// A laser from Retinazer (EyeLaser 83 in phase 1, DeathLaser 100 in phase 2) that touches the counter arc or a prism
	/// is removed by the server and answered by a friendly copy from the caster, flying back at the laser eye with half the laser's damage.
	/// The fire eye's shots (96, 101) are not touched.
	///
	/// Why a copy and not a flipped laser (M1 shortcut, MirrorVeilProj, now answered here): vanilla does not sync a change of owner or team of a projectile, and the laser
	/// belongs to the server, so a flipped one would stay hostile on the clients. Why the owner's client makes the copy: a player's projectile is the player's client's (chosen-design
	/// 10.2), so the owner's client processes its hits.
	///
	/// Server / single player only (clients do nothing here but receive <see cref="EventRefract"/>):
	///   OnSpawn      notes which laser eye made the shot (EntitySource_Parent of the NPC, set by vanilla's GetSource_FromAI);
	///   PostAI       checks the arc, then the caster's two movable prisms, on each update including extra updates.
	/// Single player spawns the copy at once. A dedicated server removes the laser (KillProjectile) and tells the owner's client with one
	/// ArcanaMsg.Event (kind TwinPrism, subtype <see cref="EventRefract"/>; payload: owner u8, position, velocity, damage i32). The message goes to that client only.
	/// </summary>
	public sealed class PrismLaserGlobal : GlobalProjectile
	{
		public const byte EventRefract = 1;
		private const float MaxSpeed = 32f;

		/// <summary>Debugger switch (server / single player): turn every laser eye laser that touches a prism, with or without the counter.</summary>
		internal static bool DebugAlways;

		/// <summary>Server / single player, debugger: lasers turned so far (for the "report" action).</summary>
		internal static int Turned;

		public override bool InstancePerEntity => true;

		private int origin = -1;

		public override bool AppliesToEntity(Projectile entity, bool lateInstantiation) =>
			entity.type == ProjectileID.EyeLaser || entity.type == ProjectileID.DeathLaser;

		public override void OnSpawn(Projectile projectile, IEntitySource source)
		{
			if (Main.netMode != NetmodeID.MultiplayerClient && source is EntitySource_Parent { Entity: NPC npc } && npc.type == NPCID.Retinazer)
				origin = npc.whoAmI;
		}

		public override void PostAI(Projectile projectile)
		{
			if (origin < 0 || Main.netMode == NetmodeID.MultiplayerClient || !projectile.active || !projectile.hostile)
				return;
			NPC eye = Main.npc[origin];
			if (!eye.active || eye.type != NPCID.Retinazer)
				return;
			Player caster = RetinazerPrismFx.CasterFor(eye);
			if (caster != null && new PrismGuard(caster, eye).Intercepts(projectile)) {
				Turn(projectile, eye, caster.whoAmI);
				return;
			}
			if (caster == null && !DebugAlways)
				return;
			int director = ModContent.ProjectileType<TwinPrismProj>();
			foreach (Projectile cast in Main.ActiveProjectiles) {
				if (cast.type != director || (!DebugAlways && cast.owner != caster.whoAmI))
					continue;
				for (int i = 0; i < 2; i++) {
					if (Vector2.DistanceSquared(TwinPrismProj.PrismPos(cast, i), projectile.Center) <= TwinPrismProj.HitRadius * TwinPrismProj.HitRadius) {
						Turn(projectile, eye, cast.owner);
						return;
					}
				}
			}
		}

		private static void Turn(Projectile laser, NPC eye, int owner)
		{
			Turned++;
			Refract(laser, owner, laser.Center, eye.Center - laser.Center);
		}

		// Kill sends message 29 for the local owner's projectile (including the server's own,
		// owner 255). Only send it ourselves when the shot belonged to someone else.
		internal static void Stop(Projectile shot)
		{
			int identity = shot.identity, owner = shot.owner;
			shot.Kill();
			if (Main.netMode == NetmodeID.Server && owner != Main.myPlayer)
				NetMessage.SendData(MessageID.KillProjectile, -1, -1, null, identity, owner);
		}

		// A manual mirror returns a bolt along the incoming line. The automatic prism aims at the eye.
		internal static void Refract(Projectile shot, int owner, Vector2 at, Vector2 direction)
		{
			Vector2 back = direction.SafeNormalize(-shot.velocity.SafeNormalize(Vector2.UnitX));
			Vector2 vel = back * Math.Max(shot.velocity.Length(), 8f);
			int damage = Math.Max(1, shot.damage / 2);
			Stop(shot);
			if (Main.netMode == NetmodeID.Server) {
				if (owner < 0 || owner >= Main.maxPlayers || !Main.player[owner].active)
					return;
				ModPacket p = ArcanaNet.StartEvent(RiteKind.TwinPrism, EventRefract);
				p.Write((byte)owner);
				p.Write(at.X);
				p.Write(at.Y);
				p.Write(vel.X);
				p.Write(vel.Y);
				p.Write(damage);
				p.Send(toClient: owner);
			}
			else
				SpawnCopy(owner, at, vel, damage);
		}

		/// <summary>Client handler of the server's message.</summary>
		internal static void ReceiveRefract(BinaryReader r, int from)
		{
			int owner = r.ReadByte();
			var at = new Vector2(r.ReadSingle(), r.ReadSingle());
			var vel = new Vector2(r.ReadSingle(), r.ReadSingle());
			int damage = r.ReadInt32();
			if (Main.netMode == NetmodeID.MultiplayerClient && owner == Main.myPlayer)
				SpawnCopy(owner, at, vel, damage);
		}

		/// <summary>The owner's client (or single player): the turned laser as the owner's own projectile, and the flash where it was turned.</summary>
		private static void SpawnCopy(int owner, Vector2 at, Vector2 vel, int damage)
		{
			if (owner != Main.myPlayer || !float.IsFinite(at.X) || !float.IsFinite(at.Y) || !float.IsFinite(vel.X) || !float.IsFinite(vel.Y))
				return;
			if (vel.Length() > MaxSpeed)
				vel = vel.SafeNormalize(Vector2.UnitX) * MaxSpeed;
			Projectile.NewProjectile(Main.player[owner].GetSource_Misc("PrismRefract"), at, vel, ModContent.ProjectileType<PrismBoltProj>(),
				damage, 0f, owner, PrismBoltProj.ModeRefract);
			if (Main.dedServ)
				return;
			float k = FxSafety.Intensity(owner, at, 160f);
			FxParticles.Burst(at, 30, 5f, TwinPrismProj.Spectrum(Main.rand.NextFloat()), 0.4f, 26, glow: true, FxLayer.BehindProjectiles, k);
			SoundEngine.PlaySound(SoundID.Item101 with { Pitch = 0.4f, Volume = 0.7f }, at);
		}
	}

	/// <summary>Only the caster slot needs syncing. Both the server and the renderer can see the eye and the player.</summary>
	public sealed class RetinazerPrismFx : GlobalNPC
	{
		private const int Sparks = 6;
		private int caster = -1;

		public override bool InstancePerEntity => true;

		public override bool AppliesToEntity(NPC npc, bool lateInstantiation) => npc.type == NPCID.Retinazer;

		internal void Guard(NPC eye, int owner)
		{
			caster = owner;
			eye.netUpdate = true;
		}

		public override void SendExtraAI(NPC npc, BitWriter bits, BinaryWriter writer) => writer.Write((byte)(caster + 1));

		public override void ReceiveExtraAI(NPC npc, BitReader bits, BinaryReader reader) => caster = reader.ReadByte() - 1;

		internal static Player CasterFor(NPC eye) =>
			eye.TryGetGlobalNPC(out RetinazerPrismFx counter) && counter.caster >= 0
			&& Main.player[counter.caster] is { active: true, dead: false } player
			&& eye.HasBuff<PrismBeamDebuff>() ? player : null;

		// The eye can be off screen. Draw at the player even when PreDraw on the boss is culled.
		internal static void DrawGuards()
		{
			if (!FxPrim.Ready || !Main.CurrentFrameFlags.AnyActiveBossNPC)
				return;
			foreach (NPC eye in Main.ActiveNPCs)
				if (eye.type == NPCID.Retinazer && CasterFor(eye) is Player player)
					new PrismGuard(player, eye).Draw(player.whoAmI);
		}

		public override bool PreDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			if (!npc.HasBuff(ModContent.BuffType<PrismBeamDebuff>()) || FxTextures.Spark == null || npc.IsABestiaryIconDummy)
				return true;
			float time = Main.GlobalTimeWrappedHourly;
			float k = FxSafety.MaxGlowOnEnemy * 0.5f;
			float r = Math.Max(npc.width, npc.height) * 0.7f;
			int sparks = FxQuality.Particles(Sparks); // M5 E: the ring follows the effect tier (High = Sparks)
			for (int s = 0; s < sparks; s++) {
				float a = time * 1.6f + MathHelper.TwoPi * s / sparks;
				Vector2 p = npc.Center + new Vector2(MathF.Cos(a), MathF.Sin(a)) * r - screenPos;
				spriteBatch.Draw(FxTextures.Spark, p, null, FxColor.Glow(TwinPrismProj.Spectrum(s / (float)sparks + time * 0.2f), k), a + MathHelper.PiOver2,
					FxTextures.Spark.Size() / 2f, 0.6f, SpriteEffects.None, 0f);
			}
			if (FxTextures.Runes != null) {
				float blink = 0.55f + 0.45f * MathF.Sin(time * 4f);
				Vector2 above = new Vector2(npc.Center.X, npc.Top.Y - 22f) - screenPos;
				spriteBatch.Draw(FxTextures.Runes, above, FxTextures.RuneFrame(3), FxColor.Glow(TwinPrismProj.Spectrum(time * 0.3f), k * blink), 0f,
					new Vector2(FxTextures.RuneSize / 2f), 1.5f, SpriteEffects.None, 0f);
			}
			return true;
		}
	}
}
