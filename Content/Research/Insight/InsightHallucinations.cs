using System;
using System.Collections.Generic;
using ArcaneResonance.Common;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Configs;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Common.Players;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace ArcaneResonance.Content.Research.Insight
{
	/// <summary>
	/// The local hallucinations (m4-systems 1.4): four kinds, drawn on this machine only. No NPC, no projectile and no network packet is made; the server never runs this.
	/// Rules, all kept here:
	///  - only at the seeing tier or above (light: one every 40-80 s; overflow: one every 15-30 s), at most 3 on screen;
	///  - never within 8 tiles of a hostile NPC or hostile projectile, checked before it is made and every 10 ticks after it (it fades out fast when one comes near);
	///  - never within 4 tiles of the player; a silhouette also fades out when the player walks up to it (within 12 tiles);
	///  - brightness at most 40% white, scaled by the client setting; none during a boss fight unless the client setting says so;
	///  - everything advances in game ticks (PostUpdateEverything); the draw layer only reads state (FrameClock rules, docs/dev/m3/r4-frametime.md).
	/// Art (M4 T4): the silhouette is HallucinationFigureA / B, the runes are FlowRunes.png (4 frames); the far light is still the generated glow of the effect system.
	/// </summary>
	public sealed class InsightHallucinations : ModSystem
	{
		private enum Kind : byte { Figure, Rune, Light, Sound }

		private sealed class Ghost
		{
			public Kind Kind;
			public Vector2 Pos;            // Figure: feet. Light: centre. Rune: centre of the first block.
			public Point[] Tiles;          // Rune only
			public int[] RuneIndex;        // Rune only: which of the 8 runes of the sheet
			public int Age, Life, FadeIn, FadeOut;
			public float Kill = 1f;        // 1 = alive, falls to 0 when it has to go
			public bool Dying;
			public int Side;               // Figure: -1 left of the player, 1 right
			public int Variant;            // Figure: 0 = HallucinationFigureA, 1 = B
			public float Seed;
			public Color Tint;
		}

		/// <summary>Most hallucinations on screen at once (m4-systems 1.4).</summary>
		public const int MaxGhosts = 3;
		/// <summary>The enemy rule: 8 tiles.</summary>
		private const int EnemyMargin = 8 * 16;
		private const int PlayerMargin = 4 * 16;
		private const int WalkUpMargin = 12 * 16;
		/// <summary>Brightness cap of every hallucination, as a share of white (m4-systems 1.4).</summary>
		public const float MaxBrightness = 0.4f;

		private static readonly List<Ghost> ghosts = new();
		private static int spawnTimer;
		private static int lastTier;
		private static uint checkTick;

		public override void OnWorldLoad() => Clear();

		public override void OnWorldUnload() => Clear();

		private static void Clear()
		{
			ghosts.Clear();
			spawnTimer = 0;
			lastTier = 0;
		}

		/// <summary>Number of live hallucinations (debugger and report).</summary>
		public static int Count => ghosts.Count;

		private static int Roll(int tier)
		{
			int ticks = tier >= InsightApi.TierOverflow ? Main.rand.Next(15 * 60, 30 * 60 + 1) : Main.rand.Next(40 * 60, 80 * 60 + 1);
			// M4 T3 (t2-e 6.2): Stillness Amulet, hallucinations come half as often (twice the wait).
			return global::ArcaneResonance.Content.Accessories.StillnessAmulet.Worn(Main.LocalPlayer)
				? (int)(ticks * global::ArcaneResonance.Content.Accessories.StillnessAmulet.HallucinationIntervalMult)
				: ticks;
		}

		private static float Strength => (ArcaneClientConfig.Instance?.HallucinationStrength ?? 100) / 100f;

		private static bool BossActive()
		{
			foreach (NPC npc in Main.ActiveNPCs)
				if (BossFight.Counts(npc))
					return true;
			return false;
		}

		/// <summary>A hostile NPC or hostile projectile whose box, grown by <paramref name="margin"/> pixels each way, holds the point.</summary>
		private static bool HostileNear(Vector2 at, int margin)
		{
			Point pt = at.ToPoint();
			foreach (NPC npc in Main.ActiveNPCs) {
				if (npc.friendly || npc.townNPC || npc.lifeMax <= 5)
					continue;
				Rectangle box = npc.Hitbox;
				box.Inflate(margin, margin);
				if (box.Contains(pt))
					return true;
			}
			foreach (Projectile proj in Main.ActiveProjectiles) {
				if (!proj.hostile)
					continue;
				Rectangle box = proj.Hitbox;
				box.Inflate(margin, margin);
				if (box.Contains(pt))
					return true;
			}
			return false;
		}

		// ---------- tick ----------

		public override void PostUpdateEverything()
		{
			if (Main.dedServ || Main.gameMenu || Main.LocalPlayer == null || !Main.LocalPlayer.active) {
				ghosts.Clear();
				return;
			}
			using var perfScope = PerfProbe.Measure(PerfId.InsightGhosts);
			Player me = Main.LocalPlayer;
			ArcaneClientConfig cfg = ArcaneClientConfig.Instance;
			int tier = InsightApi.Tier(me);
			bool allowed = tier >= InsightApi.TierSeeing && Strength > 0f && !me.dead && (cfg?.HallucinationInBossFights == true || !BossActive());

			checkTick++;
			bool recheck = checkTick % 10 == 0;
			for (int i = ghosts.Count - 1; i >= 0; i--) {
				Ghost g = ghosts[i];
				g.Age++;
				if (!allowed)
					g.Dying = true;
				else if (recheck && (HostileNear(g.Pos, EnemyMargin) || (g.Kind == Kind.Figure && Vector2.DistanceSquared(g.Pos, me.Center) < WalkUpMargin * WalkUpMargin)))
					g.Dying = true;
				if (g.Dying)
					g.Kill -= 0.1f;
				if (g.Age >= g.Life || g.Kill <= 0f)
					ghosts.RemoveAt(i);
			}

			if (!allowed) {
				lastTier = tier;
				return;
			}
			if (tier != lastTier) {
				// a new tier: the first one comes at the new tier's pace at the latest
				spawnTimer = spawnTimer <= 0 || lastTier < InsightApi.TierSeeing ? Roll(tier) : Math.Min(spawnTimer, Roll(tier));
				lastTier = tier;
			}
			if (--spawnTimer > 0)
				return;
			if (ghosts.Count < MaxGhosts && TrySpawn(me, cfg))
				spawnTimer = Roll(tier);
			else
				spawnTimer = 5 * 60; // nothing fit (enemies near, or the screen is full): look again in 5 s
		}

		private static bool TrySpawn(Player me, ArcaneClientConfig cfg)
		{
			var kinds = new List<Kind> { Kind.Figure, Kind.Rune, Kind.Light };
			if (cfg == null || cfg.WhisperSound)
				kinds.Add(Kind.Sound);
			Kind kind = kinds[Main.rand.Next(kinds.Count)];
			float zoom = Math.Max(0.5f, Main.GameViewMatrix.Zoom.X);
			float halfW = Main.screenWidth / 2f / zoom, halfH = Main.screenHeight / 2f / zoom;
			for (int attempt = 0; attempt < 8; attempt++) {
				Ghost g = kind switch {
					Kind.Figure => MakeFigure(me, halfW),
					Kind.Rune => MakeRune(me, halfW, halfH),
					Kind.Light => MakeLight(me, halfW, halfH),
					_ => null,
				};
				if (kind == Kind.Sound) {
					PlayWhisper(me);
					return true;
				}
				if (g == null)
					continue;
				if (Vector2.DistanceSquared(g.Pos, me.Center) < PlayerMargin * PlayerMargin || HostileNear(g.Pos, EnemyMargin))
					continue;
				ghosts.Add(g);
				return true;
			}
			return false;
		}

		/// <summary>The fourth kind: a lowered vanilla sound from a spot 14-24 tiles away. No entity at all.</summary>
		private static void PlayWhisper(Player me)
		{
			Vector2 at = me.Center + Main.rand.NextVector2CircularEdge(1f, 1f) * Main.rand.NextFloat(14f, 24f) * 16f;
			SoundEngine.PlaySound(SoundID.Item29 with { Pitch = -0.9f, Volume = 0.25f * Strength }, at);
		}

		private static Ghost MakeFigure(Player me, float halfW)
		{
			int side = Main.rand.NextBool() ? -1 : 1;
			float x = me.Center.X + side * halfW * Main.rand.NextFloat(0.72f, 0.9f);
			int tx = (int)(x / 16f);
			int ty0 = (int)(me.Center.Y / 16f);
			for (int k = 0; k < 50; k++) {
				int ty = ty0 + (k % 2 == 0 ? 1 : -1) * (k / 2);
				if (!WorldGen.InWorld(tx, ty, 8))
					continue;
				if (WorldGen.SolidTile(tx, ty + 1) && !WorldGen.SolidTile(tx, ty) && !WorldGen.SolidTile(tx, ty - 1) && !WorldGen.SolidTile(tx, ty - 2) && !WorldGen.SolidTile(tx, ty - 3)) {
					return new Ghost {
						Kind = Kind.Figure,
						Pos = new Vector2(tx * 16 + 8, (ty + 1) * 16),
						Life = Main.rand.Next(420, 721),
						FadeIn = 60,
						FadeOut = 90,
						Side = side,
						Variant = Main.rand.Next(2),
						Seed = Main.rand.NextFloat(MathHelper.TwoPi),
					};
				}
			}
			return null;
		}

		private static bool Exposed(int x, int y) =>
			!WorldGen.SolidTile(x, y - 1) || !WorldGen.SolidTile(x, y + 1) || !WorldGen.SolidTile(x - 1, y) || !WorldGen.SolidTile(x + 1, y);

		private static Ghost MakeRune(Player me, float halfW, float halfH)
		{
			int tx = (int)((me.Center.X + Main.rand.NextFloat(-0.9f, 0.9f) * halfW) / 16f);
			int ty = (int)((me.Center.Y + Main.rand.NextFloat(-0.9f, 0.9f) * halfH) / 16f);
			if (!WorldGen.InWorld(tx, ty, 8) || !WorldGen.SolidTile(tx, ty) || !Exposed(tx, ty))
				return null;
			var tiles = new List<Point> { new(tx, ty) };
			for (int n = 1; n < 3 && WorldGen.SolidTile(tx + n, ty) && Exposed(tx + n, ty); n++)
				tiles.Add(new Point(tx + n, ty));
			var runes = new int[tiles.Count];
			for (int i = 0; i < runes.Length; i++)
				runes[i] = Main.rand.Next(FlowRuneCount);
			return new Ghost {
				Kind = Kind.Rune,
				Pos = new Vector2(tx * 16 + 8, ty * 16 + 8),
				Tiles = tiles.ToArray(),
				RuneIndex = runes,
				Life = 20 + 20 * tiles.Count + 180, // each rune comes in 20 ticks after the one before, and fades over 3 s
				FadeIn = 20,
				FadeOut = 180,
				Seed = Main.rand.NextFloat(MathHelper.TwoPi),
				Tint = new Color(190, 150, 255),
			};
		}

		private static Ghost MakeLight(Player me, float halfW, float halfH)
		{
			float ang = Main.rand.NextFloat(MathHelper.TwoPi);
			float dist = Main.rand.NextFloat(20f, 36f) * 16f;
			Vector2 off = new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * dist;
			off.X = Math.Clamp(off.X, -halfW * 0.85f, halfW * 0.85f);
			off.Y = Math.Clamp(off.Y, -halfH * 0.85f, halfH * 0.85f);
			Color tint = AspectRegistry.BaseCount > 0 ? AspectRegistry.Get(Main.rand.Next(AspectRegistry.BaseCount)).Color : new Color(190, 150, 255);
			return new Ghost {
				Kind = Kind.Light,
				Pos = me.Center + off,
				Life = Main.rand.Next(420, 661),
				FadeIn = 90,
				FadeOut = 120,
				Seed = Main.rand.NextFloat(MathHelper.TwoPi),
				Tint = tint,
			};
		}

		// ---------- draw (reads state only) ----------

		public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
		{
			int at = layers.FindIndex(l => l.Name == "Vanilla: Resource Bars");
			if (at < 0)
				return;
			layers.Insert(at, new LegacyGameInterfaceLayer("ArcaneResonance: Insight Hallucination", () => {
				if (ghosts.Count > 0 && !Main.gameMenu && !ArcaneUi.AnyOpen)
					Draw(Main.spriteBatch);
				return true;
			}, InterfaceScaleType.Game));
		}

		private static float FadeOf(Ghost g, int age) =>
			Math.Clamp(Math.Min(age / (float)g.FadeIn, (g.Life - g.Age) / (float)g.FadeOut), 0f, 1f) * g.Kill;

		private static void Draw(SpriteBatch sb)
		{
			float top = MaxBrightness * Strength;
			foreach (Ghost g in ghosts) {
				switch (g.Kind) {
					case Kind.Figure:
						DrawFigure(sb, g, FadeOf(g, g.Age) * top);
						break;
					case Kind.Rune:
						DrawRunes(sb, g, top);
						break;
					case Kind.Light:
						DrawLight(sb, g, FadeOf(g, g.Age) * top);
						break;
				}
			}
		}

		/// <summary>A person-shaped shadow, out of filled rectangles. Its eyes look at the player.</summary>
		private static void DrawFigure(SpriteBatch sb, Ghost g, float a)
		{
			if (a <= 0.004f)
				return;
			// M4 T4: the art session's two opaque grey figures (20x44, feet at the bottom middle); a is at most 0.4, so they stay a faint white.
			Texture2D tex = g.Variant == 0 ? FigureA : FigureB;
			int sway = (int)MathF.Round(MathF.Sin(Main.GlobalTimeWrappedHourly * 1.3f + g.Seed) * 1.5f);
			Vector2 o = new((int)(g.Pos.X - Main.screenPosition.X) + sway, (int)(g.Pos.Y - Main.screenPosition.Y));
			sb.Draw(tex, o, null, Color.White * a, 0f, new Vector2(tex.Width / 2f, tex.Height), 1f, g.Side > 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0f);
		}

		private static Texture2D figureA, figureB, flowRunes;

		private static Texture2D FigureA => figureA ??= ModContent.Request<Texture2D>("ArcaneResonance/Content/Research/Insight/HallucinationFigureA").Value;

		private static Texture2D FigureB => figureB ??= ModContent.Request<Texture2D>("ArcaneResonance/Content/Research/Insight/HallucinationFigureB").Value;

		/// <summary>FlowRunes.png: 4 frames of 16x16, white 1 px lines (like the generated sheet); drawn tinted.</summary>
		private static Texture2D FlowRunes => flowRunes ??= ModContent.Request<Texture2D>("ArcaneResonance/Content/Research/Insight/FlowRunes").Value;

		private const int FlowRuneCount = 4;

		/// <summary>Runes of the generated sheet laid over the blocks one after the other. A tint with alpha 0 draws additive.</summary>
		private static void DrawRunes(SpriteBatch sb, Ghost g, float top)
		{
			Texture2D tex = FlowRunes;
			for (int i = 0; i < g.Tiles.Length; i++) {
				float a = FadeOf(g, g.Age - 20 * i) * top;
				if (a <= 0.004f)
					continue;
				Vector2 c = new Vector2(g.Tiles[i].X * 16 + 8, g.Tiles[i].Y * 16 + 8) - Main.screenPosition;
				var src = new Rectangle(g.RuneIndex[i] * FxTextures.RuneSize, 0, FxTextures.RuneSize, FxTextures.RuneSize);
				sb.Draw(tex, c, src, new Color(g.Tint.R, g.Tint.G, g.Tint.B, 0) * a, 0f, new Vector2(FxTextures.RuneSize / 2f), 1f, SpriteEffects.None, 0f);
			}
		}

		/// <summary>A node that is not there: a soft glow that breathes.</summary>
		private static void DrawLight(SpriteBatch sb, Ghost g, float a)
		{
			Texture2D glow = FxTextures.Glow;
			if (glow == null || a <= 0.004f)
				return;
			float pulse = 0.85f + 0.15f * MathF.Sin(Main.GlobalTimeWrappedHourly * 2.6f + g.Seed);
			Vector2 c = g.Pos - Main.screenPosition;
			Color tint = new Color(g.Tint.R, g.Tint.G, g.Tint.B, 0) * (a * pulse);
			sb.Draw(glow, c, null, tint, 0f, new Vector2(glow.Width / 2f, glow.Height / 2f), 0.9f * pulse, SpriteEffects.None, 0f);
			if (FxTextures.Spark != null)
				sb.Draw(FxTextures.Spark, c, null, tint, 0f, new Vector2(FxTextures.Spark.Width / 2f), 0.7f, SpriteEffects.None, 0f);
		}
	}
}
