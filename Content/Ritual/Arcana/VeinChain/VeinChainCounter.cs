using System;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.VeinChain
{
	/// <summary>脉锁 counter on the Eater of Worlds. The server puts it on one head (SigilSystem.TryApplyCounter); <see cref="EowChainSync"/> spreads it.</summary>
	public sealed class VeinLockDebuff : ModBuff
	{
		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = true;
			Main.buffNoSave[Type] = true;
		}
	}

	/// <summary>
	/// Boss-specific part of the 脉锁链 counter that CounterKit cannot do, checked against the 1.4.4.9 Eater of Worlds AI
	/// (NPC.AI_006_Worms, decompiled):
	///   segments 13 / 14 / 15 are separate NPCs (realLife = -1, each its own life) and none has boss = true; only
	///   NPCID.Sets.ShouldBeCountedAsBoss[13] is set. When the segment ahead of a body dies, the body becomes a head
	///   (type = 13 then SetDefaultsKeepPlayerInteraction), which resets its buffs and its GlobalNPC state.
	/// So a counter landing on one head would only slow that one piece, and a split piece would lose it. Server / single player:
	///   - while the counter runs, every segment gets the debuff with the time left (checked every 10 ticks, only segments
	///     missing it are sent, AddBuff syncs);
	///   - when it ends, the worm has adapted (chosen-design 4.7): every head's CounterGlobalNPC.Adapted gets the debuff type,
	///     so a fresh head made by a split cannot take the same counter again this fight.
	/// ai[] is never written. The slow and the +8% damage taken are CounterKit rules registered in <see cref="VeinChainRite"/>.
	/// </summary>
	public sealed class EowChainSync : ModSystem
	{
		private const int SpreadEvery = 10;

		private static uint endTick;
		private static bool running;
		private static bool adapted;

		public override void ClearWorld()
		{
			endTick = 0;
			running = false;
			adapted = false;
		}

		public static bool IsSegment(int type) =>
			type == NPCID.EaterofWorldsHead || type == NPCID.EaterofWorldsBody || type == NPCID.EaterofWorldsTail;

		public override void PostUpdateNPCs()
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			int buff = ModContent.BuffType<VeinLockDebuff>();
			bool any = false;
			int maxLeft = 0;
			foreach (NPC npc in Main.ActiveNPCs) {
				if (!IsSegment(npc.type))
					continue;
				any = true;
				int idx = npc.FindBuffIndex(buff);
				if (idx >= 0)
					maxLeft = Math.Max(maxLeft, npc.buffTime[idx]);
			}
			if (!any) {
				ClearWorld(); // the worm is gone: the next one starts fresh
				return;
			}
			uint now = Main.GameUpdateCount;
			if (maxLeft > 0 && now + (uint)maxLeft > endTick)
				endTick = now + (uint)maxLeft;
			if (endTick > now) {
				running = true;
				if (now % SpreadEvery == 0) {
					int left = (int)(endTick - now);
					foreach (NPC npc in Main.ActiveNPCs)
						if (IsSegment(npc.type) && !npc.HasBuff(buff))
							npc.AddBuff(buff, left);
				}
			}
			else if (running) {
				running = false;
				adapted = true;
			}
			if (!adapted)
				return;
			foreach (NPC npc in Main.ActiveNPCs)
				if (npc.type == NPCID.EaterofWorldsHead && npc.TryGetGlobalNPC(out CounterGlobalNPC g))
					g.Adapted.Add(buff);
		}
	}

	/// <summary>
	/// Look of the counter: a void-violet chain threaded through the worm, segment to segment, plus a turning lock rune on
	/// every head. Drawn with each segment, before its body (so the worm itself is never covered), no world particles (M1-2).
	/// </summary>
	public sealed class EowChainLook : GlobalNPC
	{
		private static Asset<Texture2D> link;

		public override bool AppliesToEntity(NPC npc, bool lateInstantiation) => EowChainSync.IsSegment(npc.type);

		public override bool PreDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			if (!npc.HasBuff(ModContent.BuffType<VeinLockDebuff>()))
				return true;
			link ??= ModContent.Request<Texture2D>("ArcaneResonance/Content/Ritual/Arcana/VeinChain/VeinChainLink");
			float time = Main.GlobalTimeWrappedHourly;
			float k = FxSafety.MaxGlowOnEnemy * 0.5f;
			Color voidC = AspectRegistry.Get(AspectRegistry.Void).Color;
			Color earth = AspectRegistry.Get(AspectRegistry.Earth).Color;

			// Body and tail: ai[1] is the segment ahead (read only).
			int ahead = (int)npc.ai[1];
			if (npc.type != NPCID.EaterofWorldsHead && ahead >= 0 && ahead < Main.maxNPCs && Main.npc[ahead].active && link.IsLoaded) {
				Vector2 a = npc.Center, b = Main.npc[ahead].Center;
				Vector2 d = b - a;
				float len = d.Length();
				if (len > 1f && len < 200f) {
					float rot = d.ToRotation() + MathHelper.PiOver2;
					Texture2D tex = link.Value;
					int steps = FxQuality.Particles(Math.Max(1, (int)(len / 12f))); // M5 E: up to 16 sprites per segment, about 70 segments: follows the effect tier
					for (int s = 0; s < steps; s++) {
						float t = (s + 0.5f) / steps;
						float pulse = 0.55f + 0.45f * MathF.Sin(time * 7f - (npc.whoAmI + t) * 1.7f);
						Color c = FxColor.Glow(Color.Lerp(voidC, earth, 0.25f * pulse), k * pulse);
						spriteBatch.Draw(tex, Vector2.Lerp(a, b, t) - screenPos, null, c, rot + (s % 2) * MathHelper.PiOver2 * 0.15f,
							tex.Size() / 2f, 1f, SpriteEffects.None, 0f);
					}
				}
			}
			if (npc.type == NPCID.EaterofWorldsHead && FxTextures.Runes != null) {
				Color rune = FxColor.Glow(voidC, k);
				int runeCount = FxQuality.Particles(3); // M5 E: the ring follows the effect tier (High = 3)
				for (int s = 0; s < runeCount; s++) {
					float ang = time * 2.2f + MathHelper.TwoPi * s / runeCount;
					Vector2 p = npc.Center + ang.ToRotationVector2() * npc.width * 0.75f - screenPos;
					spriteBatch.Draw(FxTextures.Runes, p, FxTextures.RuneFrame(4 + s), rune, 0f, new Vector2(FxTextures.RuneSize / 2f), 0.8f, SpriteEffects.None, 0f);
				}
			}
			return true;
		}
	}
}
