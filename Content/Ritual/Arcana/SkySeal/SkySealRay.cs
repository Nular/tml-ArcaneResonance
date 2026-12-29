using System.IO;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Content.Ritual.Arcana.SkySeal
{
	/// <summary>Server / single player. A partial match has the same buff but no shatter effect.</summary>
	public sealed class SkySealCharge : GlobalNPC
	{
		internal int ShatterOwner = -1;

		public override bool InstancePerEntity => true;
		public override bool AppliesToEntity(NPC npc, bool lateInstantiation) => npc.type == NPCID.MoonLordCore;
	}

	/// <summary>tML sends SyncProjectile after OnSpawn even for an inactive projectile. Its extra AI is read at the end
	/// of the same packet, before the first AI, collision or draw. Both sides therefore discard the beam together.
	/// No KillProjectile packet races the spawn and no later hitbox is needed for the light.</summary>
	public sealed class SkySealRay : GlobalProjectile
	{
		private int shatteredBy = -1;

		public override bool InstancePerEntity => true;
		public override bool AppliesToEntity(Projectile projectile, bool lateInstantiation) => projectile.type == SkySealRite.DeathRay;

		public override void OnSpawn(Projectile projectile, IEntitySource source)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient || source is not EntitySource_Parent { Entity: NPC shooter }
				|| !SkySealRite.TrySpend(shooter, out int caster))
				return;
			if (caster < 0)
				projectile.ai[0] *= SkySealRite.RaySlow;
			else
				Shatter(projectile, caster);
		}

		public override void SendExtraAI(Projectile projectile, BitWriter bits, BinaryWriter writer) => writer.Write((byte)(shatteredBy + 1));

		public override void ReceiveExtraAI(Projectile projectile, BitReader bits, BinaryReader reader)
		{
			int caster = reader.ReadByte() - 1;
			if (caster >= 0)
				Shatter(projectile, caster);
		}

		private void Shatter(Projectile ray, int caster)
		{
			shatteredBy = caster;
			ray.damage = ray.originalDamage = 0;
			ray.hostile = ray.active = false;
			if (!Main.dedServ)
				SkySealFracture.Break(ray, caster);
		}
	}
}
