using System;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Npcs;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.Cultist
{
	/// <summary>
	/// K6 (plan 3.4, "两轮分身计数"), and the look of the counter. On the real Lunatic Cultist (server / single player for the count, every side for the look):
	///   count    when the counter lands the number of clone phases so far is taken from the real one's localAI[1] (vanilla adds 1 at ai[1] == 30 of each clone phase, on the server only);
	///            when <see cref="CultistRules.Rounds"/> more have started and the clone phase that is running ends (ai[0] leaves 5), the counter is taken off the real one, and
	///            CounterGlobalNPC then makes it adapt. A phase that was already running when the counter landed does not count. The 60 s of the signature are the cap;
	///   look     while the counter is on: a ring of runes round the real one, drawn with the NPC (no world particles on a moving boss, M1-2). The gold outline is the counter kit's Reveal.
	/// Nothing here writes ai[]: localAI[1] is only read.
	/// </summary>
	public sealed class CultistRoundGlobal : GlobalNPC
	{
		/// <summary>NPC.AI_084 phase number of the clone phase (ai[0]).</summary>
		public const float ClonePhase = 5f;
		private const int Runes = 4;

		public override bool InstancePerEntity => true;

		private int baseRounds = -1;

		public override bool AppliesToEntity(NPC npc, bool lateInstantiation) => npc.type == NPCID.CultistBoss;

		/// <summary>Clone phases that have started since the counter landed (server / single player), or -1 when none is counting.</summary>
		public int RoundsSince(NPC npc) => baseRounds < 0 ? -1 : (int)npc.localAI[1] - baseRounds;

		public override void PostAI(NPC npc)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			int buff = ModContent.BuffType<TrueNameCarolDebuff>();
			int slot = npc.FindBuffIndex(buff);
			if (slot < 0) {
				baseRounds = -1;
				return;
			}
			if (baseRounds < 0)
				baseRounds = (int)npc.localAI[1];
			if ((int)npc.localAI[1] - baseRounds >= CultistRules.Rounds && npc.ai[0] != ClonePhase) {
				npc.DelBuff(slot);
				baseRounds = -1;
				npc.netUpdate = true;
				if (Main.netMode == NetmodeID.Server)
					NetMessage.SendData(MessageID.NPCBuffs, -1, -1, null, npc.whoAmI);
			}
		}

		public override bool PreDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			if (npc.IsABestiaryIconDummy || FxTextures.Runes == null || FxTextures.Spark == null || !npc.HasBuff(ModContent.BuffType<TrueNameCarolDebuff>()))
				return true;
			float time = Main.GlobalTimeWrappedHourly;
			float k = FxSafety.MaxGlowOnEnemy * 0.5f;
			Color gold = AspectRegistry.Get(AspectRegistry.Order).Color, violet = AspectRegistry.Get(AspectRegistry.Void).Color;
			float r = Math.Max(npc.width, npc.height) * 0.8f;
			int runes = FxQuality.Particles(Runes); // M5 E: the ring follows the effect tier (High = Runes)
			for (int i = 0; i < runes; i++) {
				float a = time * 1.1f + MathHelper.TwoPi * i / runes;
				Vector2 p = npc.Center + new Vector2(MathF.Cos(a) * r, MathF.Sin(a) * r * 0.7f) - screenPos;
				float pulse = 0.65f + 0.35f * MathF.Sin(time * 4f + i * 1.7f);
				spriteBatch.Draw(FxTextures.Runes, p, FxTextures.RuneFrame(i + 1), FxColor.Glow(Color.Lerp(violet, gold, 0.5f), k * pulse), 0f, new Vector2(FxTextures.RuneSize / 2f), 1.3f, SpriteEffects.None, 0f);
			}
			return true;
		}
	}

	/// <summary>
	/// The starter's lit count of the Lunatic Cultist's page, for the server. The true-name book is personal and lives on the player's own client (TrueNamePlayer, nothing is synced),
	/// but the rite's start check runs on the server too, so the client tells it the one number that matters (m4-systems 10.4: "起阵请求里带一个真名已满位，服务器信它", the same trust as a research unlock).
	/// The client sends when it changes and when it enters the world; the server clamps it and keeps the last one per slot. Single player and the client's own preview read the book directly.
	/// </summary>
	public sealed class TrueNameCarolPlayer : ModPlayer
	{
		/// <summary>Server: what that player's client last sent (0 until it does).</summary>
		public int SyncedLit;

		private int lastSent = -1;

		public override void OnEnterWorld() => lastSent = -1;

		public override void PostUpdate()
		{
			if (Player.whoAmI != Main.myPlayer || Main.netMode != NetmodeID.MultiplayerClient || Main.GameUpdateCount % 20 != 0)
				return;
			int lit = TrueNames.Lit(Player, NPCID.CultistBoss);
			if (lit == lastSent)
				return;
			lastSent = lit;
			ModPacket p = ArcanaNet.StartRequest(RiteKind.TrueNameSong, TrueNameSongRite.SubLit);
			p.Write((byte)lit);
			p.Send();
		}
	}

	/// <summary>
	/// The Scholar's one line that lights a rune: when the chat text the Scholar says is the rumor of this rite (<c>Rumor.Names</c>), the player's page gets its fourth rune
	/// (m4-systems 10.4: "听到学者那句传闻再点亮 1 枚"). ScholarRumors has no "was heard" callback and ScholarNPC is a shared file, so this reads the finished chat in the GlobalNPC hook.
	/// Client only (the book is on the client); a repeat adds nothing, because the move id is the same.
	/// </summary>
	public sealed class CultistScholarHearing : GlobalNPC
	{
		public override bool AppliesToEntity(NPC npc, bool lateInstantiation) => lateInstantiation && npc.ModNPC is ScholarNPC;

		public override void GetChat(NPC npc, ref string chat)
		{
			if (Main.dedServ || string.IsNullOrEmpty(chat))
				return;
			if (chat == Language.GetTextValue("Mods.ArcaneResonance.M4ArcanaCultist.Rumor.Names"))
				TrueNameSongRite.Light(TrueNameSongRite.MoveScholar);
		}
	}
}
