using System.Collections.Generic;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Data;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>
	/// 回响和逆时记住原来那一发的书芯、威力和后续法术。换页或换武器不打断已付费的重放。
	/// </summary>
	public sealed class EchoReplay
	{
		public readonly GlyphPage.Release Rel;
		public readonly uint Tag;
		public readonly GlyphBook Book;
		public readonly CrystalData Core;
		public readonly float Power, Knockback;
		/// <summary>M4 T2-B 逆时: true for the replay that waits 3 s and plays from where the release was cast. 回响 plays from where the caster stands then.</summary>
		public readonly bool IsRewind;
		/// <summary>逆时 only: the caster's hand centre, aim, strike point and feet when the release was cast ("在原位置、原方向").</summary>
		public readonly Vector2 Origin, Aim, Cursor, Foot;

		internal EchoReplay(GlyphPage.Release rel, uint tag, GlyphBook book, float power, float knockback,
			bool rewind = false, Vector2 origin = default, Vector2 aim = default, Vector2 cursor = default, Vector2 foot = default)
		{
			Rel = rel;
			Tag = tag;
			Book = book;
			Core = book.Core;
			Power = power * (rewind ? SpellBalance.RewindDamage : SpellBalance.EchoDamage);
			Knockback = knockback;
			IsRewind = rewind;
			Origin = origin;
			Aim = aim;
			Cursor = cursor;
			Foot = foot;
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
			queue.Add(new Pending { Replay = replay, Stage = stage, Ticks = replay.IsRewind ? SpellBalance.RewindDelayTicks : SpellBalance.EchoDelayTicks });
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
				if (Player.dead)
					continue;
				GlyphBook book = p.Replay.Book;
				Vector2 aim = p.Replay.IsRewind ? p.Replay.Aim : (Main.MouseWorld - Player.MountedCenter).SafeNormalize(Vector2.UnitX * Player.direction);
				if (SpellCaster.CastGroup(Player, book.Item, book, p.Stage, p.Replay.Core, aim, p.Replay) && p.Replay.IsRewind)
					Player.GetModPlayer<ForbiddenPlayer>().StartSlow(); // 逆时: the caster is slowed for a second at the moment of the replay
			}
		}

		public override void UpdateDead() => queue.Clear();

		public override void OnEnterWorld() => queue.Clear();
	}
}
