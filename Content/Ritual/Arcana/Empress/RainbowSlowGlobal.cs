using System;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.Empress
{
	/// <summary>
	/// The counter of 暮帘: while the Empress of Light carries <see cref="DuskVeilDebuff"/> and is not enraged, her rainbow shots that fly on their own velocity
	/// (HallowBossRainbowStreak 873 and HallowBossLastingRainbow 872, both hostile) move at <see cref="EmpressRite.RainbowKeep"/> of their speed.
	/// Done every tick on every side (server, single player and clients each simulate these projectiles), from state all of them share: the NPC's synced buff,
	/// day or night, and her ai[3]. A per-projectile mark set on the server would not reach the clients (a spawn packet carries no such flag).
	///
	/// How: PostAI runs after vanilla's AI and before the movement step (decompiled Projectile.Update: AI() at 16011, HandleMovement at 16260), so pulling the position back
	/// by a fifth of the velocity makes the step 80% of the velocity, the same way CounterKitNPC.PostAI slows an NPC. Nothing writes ai[] or velocity: the streak (873) sets its
	/// own velocity from the player's direction every tick in its last phase, so scaling the velocity once at spawn would only have slowed its first second.
	/// shortcut: the rule holds for every 872 / 873 in the world while she has the counter, not only the ones she fired after it landed; the ones in the air slow down too.
	/// </summary>
	public sealed class RainbowSlowGlobal : GlobalProjectile
	{
		/// <summary>Debugger switch: slow the rainbow shots without the counter (still not while she is enraged).</summary>
		internal static bool DebugAlways;

		public override bool AppliesToEntity(Projectile entity, bool lateInstantiation) =>
			entity.type == ProjectileID.HallowBossRainbowStreak || entity.type == ProjectileID.HallowBossLastingRainbow;

		public override void PostAI(Projectile projectile)
		{
			if (!projectile.hostile || !EmpressSystem.SlowOn)
				return;
			projectile.position -= projectile.velocity * (1f - EmpressRite.RainbowKeep);
		}
	}

	/// <summary>Once per tick, after the NPCs: whether the counter works right now (an Empress with the veil, not enraged). The one input of <see cref="RainbowSlowGlobal"/>.</summary>
	public sealed class EmpressSystem : ModSystem
	{
		/// <summary>True while the rainbow shots are slowed. Read by projectile PostAI later in the same tick.</summary>
		public static bool SlowOn { get; private set; }

		public override void PostUpdateNPCs()
		{
			bool on = false;
			int buff = ModContent.BuffType<DuskVeilDebuff>();
			foreach (NPC npc in Main.ActiveNPCs) {
				if (npc.type != NPCID.HallowBoss)
					continue;
				if ((npc.HasBuff(buff) || RainbowSlowGlobal.DebugAlways) && !EmpressRite.Enraged(npc)) {
					on = true;
					break;
				}
			}
			SlowOn = on;
		}

		public override void ClearWorld() => SlowOn = false;

		public override void Unload()
		{
			SlowOn = false;
			RainbowSlowGlobal.DebugAlways = false;
		}
	}

	/// <summary>
	/// The Empress while she carries the veil. Client side only (nothing here changes the fight):
	///   a line, about a second after the shared counter line, that says whether the veil works: "the rainbow slows" or, when she is enraged, "too much sun, the veil is useless";
	///   a ring of dusk-coloured sparks and a rune over her head while it works, drawn with the NPC (no world particles on a moving boss, M1-2).
	/// Every client that sees the buff for the first time says the line, so a player who joins in the middle of the counter sees it too.
	/// </summary>
	public sealed class EmpressNpcFx : GlobalNPC
	{
		private const int Sparks = 7;
		private const uint LineDelay = 50;

		public override bool InstancePerEntity => true;

		private bool hadBuff;
		private uint sayAt;

		public override bool AppliesToEntity(NPC npc, bool lateInstantiation) => npc.type == NPCID.HallowBoss;

		public override void PostAI(NPC npc)
		{
			if (Main.dedServ)
				return;
			bool has = npc.HasBuff(ModContent.BuffType<DuskVeilDebuff>());
			if (has && !hadBuff)
				sayAt = Main.GameUpdateCount + LineDelay;
			hadBuff = has;
			if (sayAt == 0 || Main.GameUpdateCount < sayAt)
				return;
			sayAt = 0;
			if (!has)
				return;
			bool sun = EmpressRite.Enraged(npc);
			Color c = sun ? new Color(255, 214, 120) : new Color(190, 150, 240);
			CombatText.NewText(npc.Hitbox, c, EmpressText.Get(sun ? "Notice.Sun" : "Notice.Works", "").Value, dramatic: true);
		}

		public override bool PreDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			if (npc.IsABestiaryIconDummy || FxTextures.Spark == null || !npc.HasBuff(ModContent.BuffType<DuskVeilDebuff>()) || EmpressRite.Enraged(npc))
				return true;
			float time = Main.GlobalTimeWrappedHourly;
			float k = FxSafety.MaxGlowOnEnemy * 0.5f;
			Color dusk = new(150, 95, 210), gold = AspectRegistry.Get(AspectRegistry.Order).Color, sky = AspectRegistry.Get(AspectRegistry.Air).Color;
			float r = Math.Max(npc.width, npc.height) * 0.75f;
			int sparks = FxQuality.Particles(Sparks); // M5 E: the ring follows the effect tier (High = Sparks)
			for (int s = 0; s < sparks; s++) {
				float a = -time * 1.2f + MathHelper.TwoPi * s / sparks;
				Color c = (s % 3) switch { 0 => dusk, 1 => gold, _ => sky };
				Vector2 p = npc.Center + new Vector2(MathF.Cos(a) * r, MathF.Sin(a) * r * 0.55f) - screenPos;
				spriteBatch.Draw(FxTextures.Spark, p, null, FxColor.Glow(c, k), a + MathHelper.PiOver2, FxTextures.Spark.Size() / 2f, 0.6f, SpriteEffects.None, 0f);
			}
			if (FxTextures.Runes != null) {
				float blink = 0.55f + 0.45f * MathF.Sin(time * 3f);
				Vector2 above = new Vector2(npc.Center.X, npc.Top.Y - 24f) - screenPos;
				spriteBatch.Draw(FxTextures.Runes, above, FxTextures.RuneFrame(5), FxColor.Glow(dusk, k * blink), 0f, new Vector2(FxTextures.RuneSize / 2f), 1.5f, SpriteEffects.None, 0f);
			}
			return true;
		}
	}
}
