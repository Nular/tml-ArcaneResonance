using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Anchor
{
	/// <summary>
	/// The abyss band's general effect (chosen-design 5.3), while a 镇渊钉 ward is active (25 s after a boss entered it):
	///   enemies inside move 15% slower; players inside move 10% faster (a ward's short effect: not counted in the 7.4 cap).
	/// Runs on every side from the synced ward list. Only the movement is scaled, not the velocity: PostAI takes back 15% of
	/// this tick's step, so AIs that keep their velocity do not slow down a little more every tick.
	/// </summary>
	public sealed class AbyssBandGlobalNPC : GlobalNPC
	{
		public const float EnemySlow = 0.15f;

		public override void PostAI(NPC npc)
		{
			if (npc.friendly || npc.townNPC || npc.CountsAsACritter || npc.type == NPCID.WallofFleshEye || npc.lifeMax <= 5)
				return;
			if (!AbyssBand.InActiveBand(npc.Center))
				return;
			npc.position -= npc.velocity * EnemySlow;
		}
	}

	public sealed class AbyssBandPlayer : ModPlayer
	{
		public const float PlayerBoost = 0.10f;

		public override void PostUpdateEquips()
		{
			if (AbyssBand.InActiveBand(Player.Center))
				Player.moveSpeed += PlayerBoost;
		}
	}

	public static class AbyssBand
	{
		public static bool InActiveBand(Vector2 world)
		{
			foreach (WardData w in WardSystem.All)
				if (w.Kind == RiteKind.AbyssNail && w.ActiveTicks > 0 && w.BandWorld.Contains(world.ToPoint()))
					return true;
			return false;
		}
	}
}
