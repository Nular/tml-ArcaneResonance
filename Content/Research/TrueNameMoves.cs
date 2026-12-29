using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Research
{
	// Numbers are saved per boss. The two Bee variants are the same move. A stinger or a
	// laser counts only when the boss actually fires it, not just for entering an AI state.
	public sealed class TrueNameSummon : GlobalNPC
	{
		internal const int QueenDash = 1, QueenSwarm = 2;

		public override bool AppliesToEntity(NPC npc, bool lateInstantiation) => npc.type is NPCID.Bee or NPCID.BeeSmall;

		public override void OnSpawn(NPC npc, IEntitySource source)
		{
			if (source is EntitySource_Parent { Entity: NPC { type: NPCID.QueenBee } queen })
				TrueNameNet.ReportMove(queen, QueenSwarm);
		}
	}

	public sealed class TrueNameShot : GlobalProjectile
	{
		public override bool AppliesToEntity(Projectile projectile, bool lateInstantiation) =>
			projectile.type is ProjectileID.QueenBeeStinger or ProjectileID.EyeLaser or ProjectileID.DeathLaser;

		public override void OnSpawn(Projectile projectile, IEntitySource source)
		{
			if (source is EntitySource_Parent { Entity: NPC boss } &&
				(boss.type == NPCID.QueenBee && projectile.type == ProjectileID.QueenBeeStinger ||
				 boss.type == NPCID.Retinazer && projectile.type is ProjectileID.EyeLaser or ProjectileID.DeathLaser))
				TrueNameNet.ReportMove(boss, projectile.type);
		}
	}
}
