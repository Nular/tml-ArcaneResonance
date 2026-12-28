using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Counters
{
	/// <summary>
	/// The acting side of <see cref="CounterKit"/> (plan.md 2.2 #13, done in M2-5b). A rule is active exactly while an NPC
	/// of its type has the rule's counter debuff. NPC buffs are synced by vanilla, so every side sees the same state and
	/// no message is needed. Nothing writes vanilla ai[].
	///   Slow         every side: movement x MoveScale (position pulled back, velocity untouched); AI held for ExtraPauseTicks.
	///   Mark         every side that computes a hit: damage taken x (1 + DamageTaken), defense − DefenseLoss.
	///   Reveal       each client: gold outline on the boss; the local player is immune to ImmuneDebuff.
	///   (projectile / summon blocks: <see cref="CounterKitProjectiles"/>, server / single player only.)
	/// </summary>
	public sealed class CounterKitNPC : GlobalNPC
	{
		/// <summary>Ticks between AI holds when a slow rule has no When (it then has no event to hold on).</summary>
		public const int PauseEvery = 180;

		public override bool InstancePerEntity => true;

		public override bool AppliesToEntity(NPC npc, bool lateInstantiation) => lateInstantiation && CounterKit.HasRules(npc.type);

		private int holdLeft;
		private bool[] wasWhen; // per slow rule: When on the last tick
		private int timer;

		/// <summary>True while the NPC has the rule's debuff and the rule's own condition holds.</summary>
		internal static bool Active(NPC npc, int npcType, int buff, Func<NPC, bool> when) =>
			npc.type == npcType && npc.HasBuff(buff) && (when == null || when(npc));

		public override bool PreAI(NPC npc)
		{
			timer++;
			if (holdLeft > 0) {
				holdLeft--;
				npc.velocity *= 0.9f; // drifts to a stop while the AI waits (as M1's Eye counter)
				return false;
			}
			wasWhen ??= new bool[CounterKit.Slows.Count];
			for (int i = 0; i < CounterKit.Slows.Count && i < wasWhen.Length; i++) {
				CounterKit.SlowRule r = CounterKit.Slows[i];
				if (r.ExtraPauseTicks <= 0 || npc.type != r.NpcType || !npc.HasBuff(r.Buff))
					continue;
				// With When: hold once each time it turns true (e.g. "a dash is armed"). Without: hold every PauseEvery ticks.
				bool now = r.When == null ? timer % PauseEvery == 0 : r.When(npc);
				bool start = r.When == null ? now : now && !wasWhen[i];
				wasWhen[i] = r.When != null && now;
				if (start) {
					holdLeft = r.ExtraPauseTicks;
					return true; // this tick still runs; the hold starts next tick
				}
			}
			return true;
		}

		public override void PostAI(NPC npc)
		{
			float scale = 1f;
			foreach (CounterKit.SlowRule r in CounterKit.Slows) {
				if (Active(npc, r.NpcType, r.Buff, r.When))
					scale = Math.Min(scale, r.MoveScale);
			}
			// Vanilla adds velocity to position after AI. Pulling position back by a part of it slows the movement
			// without compounding velocity tick after tick, and the AI still sees its own velocity values.
			if (scale < 1f)
				npc.position -= npc.velocity * (1f - scale);
		}

		public override void ModifyIncomingHit(NPC npc, ref NPC.HitModifiers modifiers)
		{
			float more = 0f;
			int defense = 0;
			foreach (CounterKit.MarkRule r in CounterKit.Marks) {
				if (Active(npc, r.NpcType, r.Buff, null)) {
					more += r.DamageTaken;
					defense += r.DefenseLoss;
				}
			}
			// Several marks on one boss still stay within the design caps (chosen-design 4.9).
			more = Math.Min(more, CounterKit.MaxDamageTaken);
			defense = Math.Min(defense, CounterKit.MaxDefenseLoss);
			if (more > 0f)
				modifiers.FinalDamage *= 1f + more;
			if (defense > 0)
				Common.ArmorBreak.Cut(ref modifiers, defense);
		}

		/// <summary>Reveal: a thin gold outline drawn with the boss, under its body, so nothing else is covered.</summary>
		public override bool PreDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			if (!Revealed(npc) || npc.IsABestiaryIconDummy)
				return true;
			Texture2D tex = TextureAssets.Npc[npc.type].Value;
			float k = FxSafety.MaxGlowOnEnemy * (0.45f + 0.15f * MathF.Sin(Main.GlobalTimeWrappedHourly * 4f));
			Color gold = FxColor.Glow(AspectRegistry.Get(AspectRegistry.Order).Color, k);
			Vector2 origin = npc.frame.Size() / 2f;
			Vector2 at = npc.Center - screenPos + new Vector2(0f, npc.gfxOffY);
			SpriteEffects fx = npc.spriteDirection == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
			for (int i = 0; i < 4; i++) {
				Vector2 off = (MathHelper.PiOver2 * i).ToRotationVector2() * 2f;
				spriteBatch.Draw(tex, at + off, npc.frame, gold, npc.rotation, origin, npc.scale, fx, 0f);
			}
			return true;
		}

		private static bool Revealed(NPC npc)
		{
			foreach (CounterKit.RevealRule r in CounterKit.Reveals) {
				if (Active(npc, r.NpcType, r.Buff, null))
					return true;
			}
			return false;
		}
	}

	/// <summary>Reveal's debuff immunity: while any revealed boss is alive, the local player cannot get that debuff.</summary>
	public sealed class CounterKitPlayer : ModPlayer
	{
		private static readonly HashSet<int> immune = new();
		private static uint scannedTick = uint.MaxValue;

		/// <summary>Debuffs blocked this tick by active reveal rules (scanned once per tick).</summary>
		private static HashSet<int> Immune()
		{
			if (scannedTick == Main.GameUpdateCount)
				return immune;
			scannedTick = Main.GameUpdateCount;
			immune.Clear();
			if (CounterKit.Reveals.Count == 0)
				return immune;
			foreach (NPC npc in Main.ActiveNPCs) {
				foreach (CounterKit.RevealRule r in CounterKit.Reveals) {
					if (r.ImmuneDebuff >= 0 && CounterKitNPC.Active(npc, r.NpcType, r.Buff, null))
						immune.Add(r.ImmuneDebuff);
				}
			}
			return immune;
		}

		public override void PostUpdateEquips()
		{
			foreach (int b in Immune()) {
				Player.buffImmune[b] = true;
				// A debuff landed before the reveal started is taken off too (buff state is the owner's to change).
				if (Player.whoAmI == Main.myPlayer && Player.HasBuff(b))
					Player.ClearBuff(b);
			}
		}
	}

	/// <summary>
	/// Projectile block (拦弹幕, and the K3 drop-or-tweak rule) and summon block (拦召唤): server / single player only (chosen-design 4.9). A blocked
	/// projectile or child is decided in OnSpawn. OnSpawn runs before vanilla sends the spawn but cannot stop the send:
	/// Projectile.NewProjectile sends message 27 for every projectile the server owns (NPC projectiles too, no active check),
	/// and a client receiving it sets the projectile up again. So (M2-8, review 2.1):
	///   blocked projectile   OnSpawn sets damage 0 and a mark; the next PreAI on the server / single player kills it and the
	///                        server sends KillProjectile, so clients that already got message 27 drop it too;
	///   weakened projectile  damage x Keep in OnSpawn; message 27 carries the damage;
	///   blocked summon       deactivated in OnSpawn (NewNPC itself sends nothing), then the server sends SyncNPC for the
	///                        slot, which goes out inactive and clears it on the clients.
	/// </summary>
	public sealed class CounterKitProjectiles : GlobalProjectile
	{
		public override bool InstancePerEntity => true;

		private bool blocked;

		public override bool PreAI(Projectile projectile)
		{
			if (!blocked || Main.netMode == NetmodeID.MultiplayerClient)
				return true;
			blocked = false;
			int identity = projectile.identity, owner = projectile.owner;
			projectile.Kill();
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.KillProjectile, -1, -1, null, identity, owner);
			return false;
		}

		public override void OnSpawn(Projectile projectile, IEntitySource source)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient || (CounterKit.Projectiles.Count == 0 && CounterKit.Tweaks.Count == 0)
				|| source is not EntitySource_Parent { Entity: NPC boss })
				return;
			foreach (CounterKit.ProjectileRule r in CounterKit.Projectiles) {
				if (projectile.type != r.ProjType || !CounterKitNPC.Active(boss, r.NpcType, r.Buff, r.When))
					continue;
				if (r.Keep <= 0f) {
					projectile.damage = 0; // harmless for the tick it may live on a client
					blocked = true;
					return;
				}
				projectile.damage = Math.Max(1, (int)(projectile.damage * r.Keep));
				return;
			}
			// K3: drop a share, change the rest. Same server-only decision as above, so every side gets the one outcome.
			foreach (CounterKit.TweakRule r in CounterKit.Tweaks) {
				if (projectile.type != r.ProjType || !CounterKitNPC.Active(boss, r.NpcType, r.Buff, null))
					continue;
				if (r.DropChance > 0f && Main.rand.NextFloat() < r.DropChance) {
					projectile.damage = 0;
					blocked = true;
				}
				else
					r.Tweak?.Invoke(projectile);
				return;
			}
		}
	}

	public sealed class CounterKitSummons : GlobalNPC
	{
		public override void OnSpawn(NPC npc, IEntitySource source)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient || CounterKit.Summons.Count == 0
				|| source is not EntitySource_Parent { Entity: NPC boss })
				return;
			foreach (CounterKit.SummonRule r in CounterKit.Summons) {
				if (npc.type != r.ChildType || !CounterKitNPC.Active(boss, r.NpcType, r.Buff, null))
					continue;
				if (Main.rand.NextFloat() < r.Chance) {
					npc.active = false;
					npc.life = 0;
					// Send the slot as inactive, so a client that already set it up clears it (review 2.1).
					if (Main.netMode == NetmodeID.Server) {
						npc.netSkip = -1;
						NetMessage.SendData(MessageID.SyncNPC, number: npc.whoAmI);
					}
				}
				return;
			}
		}
	}
}
