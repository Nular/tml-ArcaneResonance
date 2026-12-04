using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.CrystalFork
{
	/// <summary>
	/// The summon half of the 碎晶音叉 counter: while the Queen Slime has <see cref="ShardChimeDebuff"/>, every crystal slime she spawns is shattered the moment it is born
	/// (chosen-design 5.4 "立即碎裂", so the chance is 1).
	///
	/// Why this is not CounterKit.SummonBlock (verified by decompiling Terraria.NPC, docs/dev/m3/t4-b.md section 1): her AI does
	///   int n = NewNPC(GetSpawnSourceForNPCFromNPCAI(), x, y, 658 / 659 / 660);   // NPCLoader.OnSpawn runs inside this call
	///   Main.npc[n].SetDefaults(type);                                              // NPC.SetDefaults: active = Type != 0, life = lifeMax, buffs cleared
	///   if (netMode == 2) NetMessage.SendData(23, n);                               // the slot goes out as it is NOW
	/// so an OnSpawn that only sets active = false (what CounterKitSummons does) is undone one line later and the slime lives. Here OnSpawn marks the slot and
	/// <see cref="SetDefaults"/> (which runs inside that second call, after NPC.SetDefaults has set active) turns it off again. The message 23 that follows
	/// then carries active = false (NetMessage writes life 0 for an inactive NPC, and the client switches it off), so no client keeps the slime either.
	///
	/// A second line of defence for the same mark: if the slot were still alive on its first AI tick (a hook order this code did not foresee), <see cref="PreAI"/>
	/// switches it off and syncs the slot, so the worst case is one tick of a crystal slime on the clients, never a living one.
	///
	/// Who counts: server / single player decide (OnSpawn, SetDefaults and PreAI run there only, the mark is a static of that side); clients only play the shatter effect
	/// from an ArcanaMsg.Event (kind CrystalFork, subtype <see cref="EventShatter"/>).
	/// </summary>
	public sealed class CrystalShatter : GlobalNPC
	{
		public const byte EventShatter = 1;
		public const byte EventCount = 2;

		/// <summary>Debugger switch (server / single player): shatter every crystal slime the Queen Slime spawns, whether or not the counter is on.</summary>
		internal static bool DebugAlways;

		// Marks of the slots just spawned (server / single player): slot -> NPC type and tick. A mark counts for 2 ticks and only for the same type, so a slot
		// that is used again later is never caught by an old mark. (NewNPC sets active = true right after its own first SetDefaults, so a mark that meets that
		// call by chance does no harm.)
		private static readonly Dictionary<int, (int type, uint tick)> pending = new();
		private const uint MarkTicks = 2;

		internal static void Reset() => pending.Clear();

		private static bool Marked(NPC npc) =>
			pending.TryGetValue(npc.whoAmI, out (int type, uint tick) m) && m.type == npc.type && Main.GameUpdateCount - m.tick <= MarkTicks;

		public static bool IsCrystalSlime(int type) =>
			type == NPCID.QueenSlimeMinionBlue || type == NPCID.QueenSlimeMinionPink || type == NPCID.QueenSlimeMinionPurple;

		public override bool AppliesToEntity(NPC npc, bool lateInstantiation) => IsCrystalSlime(npc.type);

		public override void OnSpawn(NPC npc, IEntitySource source)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			pending.Remove(npc.whoAmI); // a spawn of its own in a slot an earlier mark still names
			if (source is not EntitySource_Parent { Entity: NPC boss } || boss.type != NPCID.QueenSlimeBoss)
				return;
			if (!DebugAlways && !boss.HasBuff(ModContent.BuffType<ShardChimeDebuff>()))
				return;
			pending[npc.whoAmI] = (npc.type, Main.GameUpdateCount);
			npc.active = false; // enough when nothing calls SetDefaults after NewNPC; the Queen Slime does, see SetDefaults below
			npc.life = 0;
			Announce(npc.Center, npc.type);
		}

		/// <summary>Runs inside NPC.SetDefaults, after it has set active = true. Only the slot marked by OnSpawn in this tick is switched off again.</summary>
		public override void SetDefaults(NPC npc)
		{
			if (pending.Count > 0 && Marked(npc))
				npc.active = false;
		}

		/// <summary>Second line of defence: a marked slot that is somehow alive on its first AI tick is switched off and synced here.</summary>
		public override bool PreAI(NPC npc)
		{
			if (pending.Count == 0 || !Marked(npc))
				return true;
			pending.Remove(npc.whoAmI);
			npc.active = false;
			npc.life = 0;
			if (Main.netMode == NetmodeID.Server) {
				npc.netSkip = -1;
				NetMessage.SendData(MessageID.SyncNPC, number: npc.whoAmI);
			}
			return false;
		}

		private static void Announce(Vector2 at, int type)
		{
			if (Main.netMode == NetmodeID.Server) {
				ModPacket p = ArcanaNet.StartEvent(RiteKind.CrystalFork, EventShatter);
				p.Write((short)type);
				p.Write(at.X);
				p.Write(at.Y);
				p.Send();
			}
			else
				ShatterFx(at, type);
		}

		/// <summary>Client / single player: the crystal breaks in a burst of shards in its own colour.</summary>
		internal static void ShatterFx(Vector2 at, int type)
		{
			if (Main.dedServ)
				return;
			Color c = type == NPCID.QueenSlimeMinionBlue ? new Color(120, 170, 255) : type == NPCID.QueenSlimeMinionPink ? new Color(255, 150, 215) : new Color(190, 140, 255);
			float k = FxSafety.Intensity(Main.myPlayer, at, 200f);
			FxParticles.Burst(at, 26, 5f, c, 0.35f, 26, glow: true, FxLayer.BehindProjectiles, k);
			int shards = FxQuality.Particles(10);
			for (int i = 0; i < shards; i++) {
				float a = MathHelper.TwoPi * i / Math.Max(1, shards) + Main.rand.NextFloat(-0.2f, 0.2f);
				FxParticles.Spawn(new FxParticle {
					Position = at,
					Velocity = a.ToRotationVector2() * Main.rand.NextFloat(3f, 7f),
					Drag = 0.9f,
					Scale = 0.4f,
					ScaleEnd = 0f,
					Rotation = a,
					Color = Color.Lerp(c, Color.White, 0.4f),
					Glow = true,
					MaxLife = 24,
					Motion = FxMotion.Drift,
					Sprite = FxSprite.Spark,
					Layer = FxLayer.BehindProjectiles,
					Intensity = k,
				});
			}
			SoundEngine.PlaySound(SoundID.Item27 with { Volume = 0.7f, Pitch = 0.3f }, at);
		}

		/// <summary>Active crystal slimes in this side's NPC array (the debugger compares the server's and the client's count).</summary>
		internal static int CountAlive()
		{
			int n = 0;
			foreach (NPC npc in Main.ActiveNPCs)
				if (IsCrystalSlime(npc.type))
					n++;
			return n;
		}
	}

	/// <summary>Registers the two client handlers of this arcanum on the shared arcanum message (round3-plan 0-7: no new network id).</summary>
	public sealed class CrystalForkNet : ModSystem
	{
		public override void Unload() => CrystalShatter.Reset();

		public override void OnModLoad()
		{
			ArcanaNet.RegisterEvent(RiteKind.CrystalFork, CrystalShatter.EventShatter, (r, from) => {
				int type = r.ReadInt16();
				var at = new Vector2(r.ReadSingle(), r.ReadSingle());
				if (Main.netMode == NetmodeID.MultiplayerClient && CrystalShatter.IsCrystalSlime(type) && float.IsFinite(at.X) && float.IsFinite(at.Y))
					CrystalShatter.ShatterFx(at, type);
			});
			// Debugger only: the server asks this client how many crystal slimes it sees, so a leftover on a client shows in the chat.
			ArcanaNet.RegisterEvent(RiteKind.CrystalFork, CrystalShatter.EventCount, (r, from) => {
				int serverCount = r.ReadByte();
				if (Main.netMode == NetmodeID.MultiplayerClient)
					Main.NewText($"碎晶：这个客户端看到 {CrystalShatter.CountAlive()} 只水晶史莱姆（服务器 {serverCount} 只）。两边应该一样。", Color.LightSkyBlue);
			});
		}
	}

	/// <summary>
	/// Counter look on the Queen Slime: shards circling the body in the two colours of her signature (乱 pink, 律 gold) and a rune over her head,
	/// drawn with the NPC (no world particles on a moving boss, no trail; M1-2). Drawing only: the counter itself is CounterKit's and CrystalShatter's.
	/// </summary>
	public sealed class QueenSlimeChimeFx : GlobalNPC
	{
		private const int Shards = 6;

		public override bool AppliesToEntity(NPC npc, bool lateInstantiation) => npc.type == NPCID.QueenSlimeBoss;

		public override bool PreDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			if (!npc.HasBuff(ModContent.BuffType<ShardChimeDebuff>()) || FxTextures.Spark == null || npc.IsABestiaryIconDummy)
				return true;
			float time = Main.GlobalTimeWrappedHourly;
			float k = FxSafety.MaxGlowOnEnemy * 0.5f;
			Color chaos = AspectRegistry.Get(AspectRegistry.Chaos).Color;
			Color order = AspectRegistry.Get(AspectRegistry.Order).Color;
			var squash = new Vector2(Math.Max(npc.width, 24) * 0.7f, Math.Max(npc.height, 24) * 0.45f);
			int shards = FxQuality.Particles(Shards); // M5 E: the ring follows the effect tier (High = Shards)
			for (int s = 0; s < shards; s++) {
				float a = -time * 1.1f + MathHelper.TwoPi * s / shards;
				Vector2 p = npc.Center + new Vector2(MathF.Cos(a) * squash.X, MathF.Sin(a) * squash.Y) - screenPos;
				Color c = FxColor.Glow(Color.Lerp(chaos, order, 0.5f + 0.5f * MathF.Sin(time * 2f + s)), k * (0.6f + 0.4f * MathF.Sin(time * 3f + s * 1.7f)));
				spriteBatch.Draw(FxTextures.Spark, p, null, c, a + MathHelper.PiOver2, FxTextures.Spark.Size() / 2f, 0.6f, SpriteEffects.None, 0f);
			}
			if (FxTextures.Runes != null) {
				Vector2 head = new Vector2(npc.Center.X, npc.Top.Y - 18f + 3f * MathF.Sin(time * 3f)) - screenPos;
				spriteBatch.Draw(FxTextures.Runes, head, FxTextures.RuneFrame(0), FxColor.Glow(Color.Lerp(chaos, order, 0.5f + 0.5f * MathF.Sin(time)), k), 0f,
					new Vector2(FxTextures.RuneSize / 2f), 1.6f, SpriteEffects.None, 0f);
			}
			return true;
		}
	}
}
