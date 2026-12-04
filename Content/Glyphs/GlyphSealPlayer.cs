using System.Collections.Generic;
using ArcaneResonance.Common.Casting;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>
	/// 回响 (M3-g5 / T2-G, m3-systems 5.2, m3-glyph-combo 6.1): one release remembered for a replay. <see cref="Rel"/> has its sub-clauses
	/// removed (必改 3: a replayed projectile never fires a 触发/定时), and <see cref="Tag"/> is the original release's tag, so the
	/// replay keeps counting against the same 12-projectile room, the same Boss 10% ledger and the same world-use totals.
	/// </summary>
	public sealed class EchoReplay
	{
		public readonly GlyphPage.Release Rel;
		public readonly uint Tag;

		public EchoReplay(GlyphPage.Release rel, uint tag)
		{
			Rel = rel;
			Tag = tag;
		}
	}

	/// <summary>
	/// Owner-local queue of pending 回响 replays and the pact body bonus. Nothing here is saved or synced: the replayed
	/// projectiles are ordinary spell projectiles spawned by the owner's client, so vanilla syncs them (客户端权威).
	/// </summary>
	public sealed class GlyphSealPlayer : ModPlayer
	{
		private struct Pending
		{
			public EchoReplay Replay;
			public int Stage;
			public int Ticks;
		}

		private readonly List<Pending> queue = new();

		public void QueueEcho(EchoReplay replay, int stage)
		{
			if (queue.Count < 4) // a 0.6 s delay and a 22-tick cast time can never stack this many; the cap only guards a stuck queue
				queue.Add(new Pending { Replay = replay, Stage = stage, Ticks = SpellBalance.EchoDelayTicks });
		}

		public override void PostUpdate()
		{
			if (Player.whoAmI != Main.myPlayer || queue.Count == 0)
				return;
			for (int i = queue.Count - 1; i >= 0; i--) {
				Pending p = queue[i];
				if (--p.Ticks > 0) {
					queue[i] = p;
					continue;
				}
				queue.RemoveAt(i);
				// Only while the same kind of book is still held: a replay out of nowhere after switching items would surprise.
				if (Player.dead || Player.HeldItem?.ModItem is not GlyphBook book)
					continue;
				Vector2 aim = (Main.MouseWorld - Player.MountedCenter).SafeNormalize(Vector2.UnitX * Player.direction);
				SpellCaster.CastGroup(Player, book.Item, book, p.Stage, book.Core, aim, p.Replay);
			}
		}

		public override void OnEnterWorld() => queue.Clear();
	}
}
