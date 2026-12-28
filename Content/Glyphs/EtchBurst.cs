using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Content.Hammers;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.Graphics.CameraModifiers;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>
	/// The picture of a detonation, synced by vanilla so everyone sees it. Deals no damage: <see cref="EtchSystem"/> has already
	/// done that. ai[0] = voices | layers &lt;&lt; 4, ai[1] = body radius, ai[2] = damage. Links to neighbours are found locally.
	/// </summary>
	public sealed class EtchBurst : ModProjectile
	{
		private const int Life = 36, MaxLive = 14;
		private static readonly Vector2 Flat = new(1, 0.36f);
		private static readonly MagicCircle Wheel = new MagicCircle()
			.Ring(80, 5).Ring(72, 2).Runes(10, 62, 0.85f, spin: 0.9f).Star(10, 3, 54, 3, spin: -0.7f).Ring(22, 2.5f);
		private readonly List<Vector2> arcs = new(), threads = new();

		private EtchTone Tones => (EtchTone)((int)Projectile.ai[0] & 15);
		private int Layers => Math.Clamp((int)Projectile.ai[0] >> 4, 1, EtchRules.MaxLayers);
		private int Age => Life - Projectile.timeLeft;
		private float Radius => (54 + Layers * 5) + Math.Clamp(Projectile.ai[1], 8, 120) * 0.6f;

		public override string Texture => "ArcaneResonance/Content/Glyphs/GlyphBoltProj";

		public override void SetDefaults()
		{
			Projectile.width = Projectile.height = 16;
			Projectile.friendly = Projectile.hostile = false;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.penetrate = -1;
			Projectile.timeLeft = Life;
			Projectile.hide = true;
		}

		public override bool? CanDamage() => false;
		public override bool ShouldUpdatePosition() => false;

		public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI) =>
			behindProjectiles.Add(index);

		internal static void Spawn(NPC target, EtchTone tones, int layers, int damage, int owner)
		{
			int type = ModContent.ProjectileType<EtchBurst>();
			if (type <= 0 || owner != Main.myPlayer)
				return;
			// A slam into a marked crowd: the first bursts carry the show, the rest keep their numbers.
			if (Main.player[owner].ownedProjectileCounts[type] >= MaxLive) {
				Number(target.Hitbox, tones, damage);
				return;
			}
			Main.player[owner].ownedProjectileCounts[type]++;
			Projectile.NewProjectile(Main.player[owner].GetSource_Misc("Etch"), target.Center, Vector2.Zero, type, 0, 0, owner,
				(int)tones | layers << 4, Math.Max(target.width, target.height) * 0.5f, damage);
		}

		private static void Number(Rectangle box, EtchTone tones, int damage)
		{
			if (!Main.dedServ)
				CombatText.NewText(box, Color.Lerp(EtchSystem.Hue(tones), Color.White, 0.35f), damage, true);
		}

		public override void AI()
		{
			if (Projectile.localAI[0]++ == 0 && !Main.dedServ)
				Open();
			float left = Projectile.timeLeft / (float)Life;
			Lighting.AddLight(Projectile.Center, EtchSystem.Hue(Tones).ToVector3() * left * 1.1f);
		}

		private bool Sings(EtchTone t) => (Tones & t) != 0;

		private void Open()
		{
			Vector2 at = Projectile.Center;
			int owner = Projectile.owner;
			int size = (int)Math.Clamp(Projectile.ai[1], 8, 120);
			var box = new Rectangle((int)at.X - size, (int)at.Y - size, size * 2, size * 2);
			Number(box, Tones, (int)Projectile.ai[2]);
			if (EtchRules.ChordKey(Tones) is string key) {
				box.Y -= 34;
				CombatText.NewText(box, VigilFx.Gold, Language.GetTextValue("Mods.ArcaneResonance.Etch." + key), EtchRules.Voices(Tones) > 2);
			}

			float full = Layers / (float)EtchRules.MaxLayers;
			SoundEngine.PlaySound(SoundID.Item14 with { Pitch = 0.25f - 0.45f * full, Volume = 0.35f + 0.3f * full, MaxInstances = 3 }, at);
			if (Sings(EtchTone.Frost))
				SoundEngine.PlaySound(SoundID.Item27 with { Pitch = -0.2f, Volume = 0.7f, MaxInstances = 3 }, at);
			if (Sings(EtchTone.Storm))
				SoundEngine.PlaySound(SoundID.Item94 with { Pitch = 0.1f, Volume = 0.45f, MaxInstances = 3 }, at);
			if (Sings(EtchTone.Flame))
				SoundEngine.PlaySound(SoundID.Item74 with { Pitch = 0.1f, Volume = 0.45f, MaxInstances = 3 }, at);
			if (Sings(EtchTone.Blight))
				SoundEngine.PlaySound(SoundID.Item103 with { Pitch = -0.3f, Volume = 0.45f, MaxInstances = 3 }, at);

			if (owner == Main.myPlayer && Layers >= 5 && FxSafety.ShakeScale > 0)
				Main.instance.CameraModifiers.Add(new PunchCameraModifier(at, -Vector2.UnitY,
					(2 + 4 * full) * FxSafety.ShakeScale, 9, 12, 900, "EtchBurst"));

			Links(at);
			Sparks(at, owner, full);
		}

		// The marked body may be dead already, so look for the neighbours from the burst itself.
		private void Links(Vector2 at)
		{
			if (!Sings(EtchTone.Storm) && !Sings(EtchTone.Blight))
				return;
			var near = new List<(float Distance, Vector2 At, int Body)>();
			foreach (NPC n in Main.ActiveNPCs) {
				float d = Vector2.DistanceSquared(at, n.Center);
				if (d > 20 * 20 && d <= EtchRules.StormRadius * EtchRules.StormRadius && !n.Hitbox.Contains(at.ToPoint())
					&& (n.type == NPCID.TargetDummy || n.CanBeChasedBy()) && VigilGround.Exposed(at, n))
					near.Add((d, n.Center, VigilRules.Body(n)));
			}
			near.Sort((a, b) => a.Distance.CompareTo(b.Distance));
			var seen = new HashSet<int>();
			foreach (var (d, to, body) in near) {
				if (!seen.Add(body))
					continue;
				if (Sings(EtchTone.Storm) && arcs.Count < EtchRules.StormTargets)
					arcs.Add(to);
				if (Sings(EtchTone.Blight) && threads.Count < EtchRules.BlightTargets && d <= EtchRules.BlightRadius * EtchRules.BlightRadius)
					threads.Add(to);
			}
		}

		private void Sparks(Vector2 at, int owner, float full)
		{
			float k = FxSafety.Intensity(owner, at, Radius);
			int live = Math.Max(1, Main.player[owner].ownedProjectileCounts[Type]);
			float budget = FxSafety.ParticleScale(owner) * (0.5f + 0.5f * full) / EtchRules.Voices(Tones) / MathF.Sqrt(live);
			int count = FxQuality.Particles((int)(46 * budget));
			for (int t = 0; t < EtchRules.Tones; t++) {
				var tone = (EtchTone)(1 << t);
				if (!Sings(tone))
					continue;
				for (int i = 0; i < count; i++) {
					Vector2 dir = Main.rand.NextVector2Unit();
					var p = new FxParticle {
						Position = at + dir * Main.rand.NextFloat(4, 16), Color = EtchSystem.Hues[t], Glow = true, Intensity = k,
						Drag = 0.92f, Scale = Main.rand.NextFloat(0.25f, 0.55f), MaxLife = Main.rand.Next(22, 40),
						Sprite = i % 2 == 0 ? FxSprite.Spark : FxSprite.Glow, Layer = FxLayer.BehindProjectiles
					};
					switch (tone) {
						case EtchTone.Flame: // embers thrown out, then rising
							p.Velocity = dir * Main.rand.NextFloat(2, 7) - Vector2.UnitY * Main.rand.NextFloat(1, 4);
							break;
						case EtchTone.Frost: // six clean spokes of ice
							dir = (MathHelper.Pi / 3 * Main.rand.Next(6) + Main.rand.NextFloat(-0.09f, 0.09f)).ToRotationVector2();
							p.Velocity = dir * Main.rand.NextFloat(3, 10);
							p.Drag = 0.88f;
							p.Spin = 0.1f;
							p.Sprite = FxSprite.Spark;
							break;
						case EtchTone.Blight: // spores that hang and circle
							p.Anchor = at;
							p.Motion = FxMotion.Orbit;
							p.Squash = Vector2.One;
							p.Angle = dir.ToRotation();
							p.Radius = Main.rand.NextFloat(18, Radius);
							p.AngularSpeed = Main.rand.NextFloat(0.03f, 0.08f);
							p.RadiusSpeed = -0.5f;
							p.MaxLife += 14;
							break;
						default: // fast, short needles
							p.Velocity = dir * Main.rand.NextFloat(8, 16);
							p.Drag = 0.82f;
							p.Sprite = FxSprite.Spark;
							p.MaxLife = Main.rand.Next(10, 20);
							break;
					}
					FxParticles.Spawn(p);
				}
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			if (!FxPrim.Ready)
				return false;
			Vector2 at = Projectile.Center;
			float t = Math.Clamp((Age + 1) / (float)Life, 0, 1), fade = 1 - t, open = 1 - fade * fade * fade;
			float k = FxSafety.Intensity(Projectile.owner, at, Radius) * MathF.Sqrt(fade), r = Radius * open;
			float time = (float)Main.timeForVisualEffects / 60;
			Vector2 foot = at + Vector2.UnitY * Math.Clamp(Projectile.ai[1], 8, 120);
			Color main = EtchSystem.Hue(Tones);
			Color gold = FxColor.Glow(VigilFx.Gold, k), core = FxColor.Glow(Color.Lerp(main, Color.White, 0.65f), k);

			FxDraw.BeginPrimsInProjectileDraw();
			Wheel.DrawLines(foot, time * 2, r / 80, Math.Min(1, t * 5), FxColor.Glow(main, k * 0.8f), Flat);
			FxPrim.Line(foot, foot - Vector2.UnitY * (90 + 16 * Layers) * open, 46 * fade, FxColor.Glow(main, k * 0.6f), Color.Transparent);
			FxPrim.Line(foot, foot - Vector2.UnitY * (110 + 18 * Layers) * open, 12 * fade, core, Color.Transparent);

			// One expanding ring per voice, slightly out of step, so a chord looks like a chord.
			int ring = 0;
			for (int i = 0; i < EtchRules.Tones; i++) {
				if (((int)Tones & 1 << i) == 0)
					continue;
				Color hue = FxColor.Glow(EtchSystem.Hues[i], k);
				float rr = r * (1 + 0.17f * ring), spin = time * (ring % 2 == 0 ? 3 : -3) + ring;
				FxShapes.Ellipse(at, rr, Vector2.One, 7 * fade + 1, hue * 0.8f);
				FxShapes.Arc(at, rr * 0.9f, spin, spin + 4.4f, 11 * fade, hue);
				ring++;
			}
			// One ray per spent layer: the size of the burst can be counted.
			for (int i = 0; i < Layers; i++) {
				Vector2 ray = (MathHelper.TwoPi * i / Layers - MathHelper.PiOver2).ToRotationVector2();
				Vector2 end = at + ray * r * (i % 2 == 0 ? 1.5f : 1.15f);
				FxPrim.Line(Vector2.Lerp(at, end, t * 0.9f), end, 6 * fade + 1, i % 2 == 0 ? gold : core, Color.Transparent);
			}
			if (Sings(EtchTone.Frost))
				Crystal(at, r, fade, k);
			Bolts(at, fade, k);
			Vines(at, open, fade, k);
			FxDraw.EndPrimsInProjectileDraw();

			float flash = Math.Clamp(1 - Age / (float)FxSafety.MaxFlashTicks, 0, 1) * FxSafety.FlashScale;
			VigilFx.Bloom(at, r * 3, r * 3, main, k * 0.55f);
			VigilFx.Bloom(foot, r * 3.2f, r * 1.1f, VigilFx.Gold, k * 0.5f);
			VigilFx.Bloom(at, r * 2 + 60, r * 2 + 60, Color.White, FxSafety.Intensity(Projectile.owner, at, Radius) * flash * 0.8f);
			VigilFx.Glint(at, Color.White, r / 16 * fade, k * FxSafety.FlashScale);
			foreach (Vector2 to in arcs)
				VigilFx.Glint(to, EtchSystem.Hues[3], 2.4f * fade, k);
			foreach (Vector2 to in threads)
				VigilFx.Bloom(to, 60 * open, 60 * open, EtchSystem.Hues[2], k * 0.7f);
			Wheel.DrawRunes(Main.spriteBatch, foot, time * 2, r / 80, 1, gold, Flat);
			return false;
		}

		private static void Crystal(Vector2 at, float r, float fade, float k)
		{
			Color ice = FxColor.Glow(EtchSystem.Hues[1], k), tip = FxColor.Glow(Color.White, k * 0.8f);
			for (int i = 0; i < 6; i++) {
				Vector2 v = (MathHelper.Pi / 3 * i + 0.26f).ToRotationVector2(), side = v.RotatedBy(MathHelper.PiOver2);
				Vector2 end = at + v * r * 1.1f;
				FxPrim.Line(at + v * r * 0.25f, end, 5 * fade + 1, ice, tip);
				for (int s = -1; s <= 1; s += 2)
					FxPrim.Line(at + v * r * 0.66f, at + v * r * 0.9f + side * s * r * 0.22f, 3 * fade + 1, ice, tip);
			}
		}

		private void Bolts(Vector2 at, float fade, float k)
		{
			if (arcs.Count == 0 || fade < 0.35f)
				return;
			Span<Vector2> pts = stackalloc Vector2[13];
			Color hue = FxColor.Glow(EtchSystem.Hues[3], k), core = FxColor.Glow(Color.White, k);
			for (int i = 0; i < arcs.Count; i++) {
				var line = FxShapes.Lightning(pts, at, arcs[i], 26, Projectile.identity * 31 + i * 7 + Age / 4);
				FxPrim.Polyline(line, false, _ => 17 * fade, _ => hue * 0.7f);
				FxPrim.Polyline(line, false, _ => 5 * fade, _ => core);
			}
		}

		private void Vines(Vector2 at, float open, float fade, float k)
		{
			Span<Vector2> pts = stackalloc Vector2[15];
			Color hue = FxColor.Glow(EtchSystem.Hues[2], k);
			for (int i = 0; i < threads.Count; i++) {
				Vector2 d = threads[i] - at, bend = d.RotatedBy(MathHelper.PiOver2) * (i % 2 == 0 ? 0.24f : -0.24f);
				for (int j = 0; j < pts.Length; j++) {
					float s = j / (float)(pts.Length - 1) * open;
					pts[j] = at + d * s + bend * MathF.Sin(s * MathHelper.Pi);
				}
				FxPrim.Polyline(pts, false, s => (10 - 6 * s) * fade + 1, _ => hue);
			}
		}
	}
}
