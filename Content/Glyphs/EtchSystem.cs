using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Content.Hammers;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>
	/// Marks left by this client's own hits. Hits resolve on the attacker's client, so the store, the burn and the burst do
	/// too; every resulting strike is sent like any other. Teammates each keep their own marks and cannot spend these.
	/// Worms and other shared-life bodies hold one store on the life owner.
	/// </summary>
	public sealed class EtchSystem : ModSystem
	{
		internal sealed class Marks
		{
			internal NPC Root, At;
			internal readonly float[] Share = new float[EtchRules.Tones];
			internal readonly long[] Next = new long[EtchRules.Tones];
			internal DamageClass Type;
			internal int Layers, Steps, Timer, Flash;

			internal float Stored => Share[0] + Share[1] + Share[2] + Share[3];

			internal EtchTone Tones
			{
				get {
					EtchTone t = EtchTone.None;
					for (int i = 0; i < Share.Length; i++)
						if (Share[i] > 0)
							t |= (EtchTone)(1 << i);
					return t;
				}
			}

			internal void Take(float amount)
			{
				float left = Stored;
				float keep = left <= 0 ? 0 : Math.Clamp(1 - amount / left, 0, 1);
				for (int i = 0; i < Share.Length; i++)
					Share[i] *= keep;
			}
		}

		private static readonly Marks[] marks = new Marks[Main.maxNPCs];
		private static readonly long[] guarded = new long[Main.maxNPCs];
		private static long clock;
		private static readonly Vector2 Flat = new(1, 0.34f);

		internal static readonly Color[] Hues = { new(255, 125, 54), new(130, 228, 255), new(160, 244, 92), new(196, 137, 255) };

		internal static Color Hue(EtchTone tones)
		{
			for (int i = 0; i < Hues.Length; i++)
				if (((int)tones & 1 << i) != 0)
					return Hues[i];
			return VigilFx.Gold;
		}

		public override void Load()
		{
			if (!Main.dedServ)
				FxSystem.DrawWorldBehindNPCs += Draw;
		}

		public override void Unload()
		{
			FxSystem.DrawWorldBehindNPCs -= Draw;
			Clear();
		}

		public override void OnWorldLoad() => Clear();
		public override void OnWorldUnload() => Clear();

		internal static void Clear()
		{
			Array.Clear(marks);
			Array.Clear(guarded);
			clock = 0;
		}

		/// <summary>The live store on this enemy, or null. A new spawn is a new object; clients reuse the object, but Step drops dead bodies every tick.</summary>
		internal static Marks On(NPC n)
		{
			int root = VigilRules.Body(n);
			return root >= 0 && root < marks.Length && marks[root] is Marks m && ReferenceEquals(m.Root, Main.npc[root]) ? m : null;
		}

		private static bool Alive(NPC n) => n.active && (n.life > 0 || n.immortal);

		internal static void Add(NPC target, float amount, EtchTone tones, DamageClass type)
		{
			if (amount <= 0 || tones == EtchTone.None || !Alive(target))
				return;
			int root = VigilRules.Body(target);
			Marks m = On(target);
			if (m == null)
				marks[root] = m = new Marks { Root = Main.npc[root], Timer = EtchRules.BurnTicks };
			m.At = target;
			m.Type = type;
			// New marks stretch the burn again, but never delay the next payment.
			m.Steps = EtchRules.BurnSteps;
			int before = m.Layers;
			float each = amount / EtchRules.Voices(tones);
			for (int i = 0; i < EtchRules.Tones; i++) {
				if (((int)tones & 1 << i) == 0)
					continue;
				m.Share[i] += each;
				if (clock >= m.Next[i] && m.Layers < EtchRules.MaxLayers) {
					m.Layers++;
					m.Next[i] = clock + EtchRules.LayerTicks;
				}
			}
			if (Main.dedServ || m.Layers == before)
				return;
			m.Flash = 8;
			if (m.Layers == EtchRules.MaxLayers) {
				m.Flash = 20;
				SoundEngine.PlaySound(SoundID.Item35 with { Pitch = 0.55f, Volume = 0.6f }, target.Center);
			}
		}

		public override void PostUpdateNPCs() => Step();

		internal static void Step()
		{
			clock++;
			for (int i = 0; i < marks.Length; i++) {
				Marks m = marks[i];
				if (m == null)
					continue;
				if (!ReferenceEquals(m.Root, Main.npc[i]) || !Alive(m.Root)) {
					marks[i] = null;
					continue;
				}
				if (!Alive(m.At) || VigilRules.Body(m.At) != i)
					m.At = m.Root;
				if (m.Flash > 0)
					m.Flash--;
				// A body that cannot be hurt right now keeps its marks waiting.
				if (m.At.dontTakeDamage || --m.Timer > 0)
					continue;
				m.Timer = EtchRules.BurnTicks;
				float pay = m.Stored / Math.Max(1, m.Steps);
				EtchTone tones = m.Tones;
				m.Take(pay);
				if (--m.Steps <= 0 || m.Stored < 0.5f)
					marks[i] = null;
				int dealt = Strike(m.At, Math.Max(1, (int)MathF.Round(pay)), m.Type);
				Burnt(m.At, dealt, tones);
			}
		}

		private static void Burnt(NPC n, int amount, EtchTone tones)
		{
			if (Main.dedServ)
				return;
			// Cycle through the voices so a mixed store reads as mixed.
			int skip = (int)(clock / EtchRules.BurnTicks) % EtchRules.Voices(tones);
			Color hue = VigilFx.Gold;
			for (int i = 0; i < Hues.Length; i++)
				if (((int)tones & 1 << i) != 0 && skip-- == 0)
					hue = Hues[i];
			CombatText.NewText(n.Hitbox, hue, amount, false, true);
			FxParticles.Burst(n.Center, 4, 1.8f, hue, 0.3f, 18, intensity: FxSafety.Intensity(Main.myPlayer, n.Center, 24));
		}

		/// <summary>Final damage, already past defense when it was stored. No on-hit effects, so nothing can loop.</summary>
		private static int Strike(NPC n, int damage, DamageClass type)
		{
			var hit = new NPC.HitInfo { Damage = damage, SourceDamage = damage, DamageType = type ?? DamageClass.Default,
				HitDirection = 1, HideCombatText = true };
			int dealt = n.StrikeNPC(hit);
			if (Main.netMode != NetmodeID.SinglePlayer)
				NetMessage.SendStrikeNPC(n, in hit);
			if (Main.LocalPlayer.accDreamCatcher)
				Main.LocalPlayer.addDPS(dealt);
			return dealt;
		}

		/// <summary>
		/// Spends the marks on <paramref name="target"/>. <paramref name="voice"/> joins the chord without needing marks of its own.
		/// <paramref name="room"/> and <paramref name="spend"/> are the strike's own boss budget: what does not fit stays and burns.
		/// A target the blow has just killed still bursts over its neighbours. Returns the burst damage, 0 without marks.
		/// </summary>
		internal static int Detonate(NPC target, EtchTone voice, float charge, DamageClass type, int owner,
			Func<NPC, int> room, Action<NPC, int> spend)
		{
			Marks m = On(target);
			if (m == null || m.Stored < 1)
				return 0;
			int root = VigilRules.Body(target), layers = m.Layers;
			float stored = m.Stored;
			EtchTone tones = m.Tones | voice;
			int want = Math.Max(1, (int)(stored * EtchRules.Power(layers, tones, charge)));
			int burst = Math.Min(want, room(target));
			if (burst <= 0)
				return 0;

			Span<float> weight = stackalloc float[EtchRules.Tones];
			float total = 0;
			for (int i = 0; i < weight.Length; i++)
				total += weight[i] = m.Share[i] / stored + (((int)voice & 1 << i) != 0 ? 0.25f : 0);
			for (int i = 0; i < weight.Length; i++)
				weight[i] /= total;

			float fuel = stored * burst / want;
			if (burst == want)
				marks[root] = null;
			else {
				m.Take(fuel);
				m.Layers = 1;
			}
			// Mark the body first: a neighbour's burst must not hit it with side damage in the same moment.
			guarded[root] = clock + EtchRules.SideGuard;
			if (Alive(target)) {
				Strike(target, burst, type);
				spend(target, burst);
			}
			Spread(target, root, tones, weight, burst, fuel, type, room, spend);
			EtchBurst.Spawn(target, tones, layers, burst, owner);
			return burst;
		}

		private static void Spread(NPC target, int root, EtchTone tones, ReadOnlySpan<float> weight, int burst, float fuel,
			DamageClass type, Func<NPC, int> room, Action<NPC, int> spend)
		{
			bool frost = (tones & EtchTone.Frost) != 0;
			if (frost && Alive(target)) {
				if (target.boss || Main.npc[root].boss)
					target.AddBuff(ModContent.BuffType<GlyphReactionSlow>(), EtchRules.FrostTicks * 2);
				else
					target.AddBuff(BuffID.Frozen, EtchRules.FrostTicks);
			}
			var near = Near(target, root);
			int blighted = 0;
			foreach (var (d, _) in near)
				if (d <= EtchRules.BlightRadius * EtchRules.BlightRadius && blighted < EtchRules.BlightTargets)
					blighted++;
			float seed = blighted == 0 ? 0 : fuel * weight[2] * Math.Min(EtchRules.BlightEach, EtchRules.BlightShare / blighted);
			for (int i = 0; i < near.Count; i++) {
				var (d, n) = near[i];
				bool flame = weight[0] > 0 && i < EtchRules.FlameTargets && d <= EtchRules.FlameRadius * EtchRules.FlameRadius;
				float side = (flame ? EtchRules.FlameShare * weight[0] : 0)
					+ (i < EtchRules.StormTargets ? EtchRules.StormShare * weight[3] : 0);
				int body = VigilRules.Body(n);
				if (side > 0 && clock >= guarded[body]) {
					int amount = Math.Min((int)(burst * side), room(n));
					if (amount > 0) {
						guarded[body] = clock + EtchRules.SideGuard;
						Strike(n, amount, type);
						spend(n, amount);
						if (!Main.dedServ)
							CombatText.NewText(n.Hitbox, flame ? Hues[0] : Hues[3], amount);
					}
				}
				if (!Alive(n))
					continue;
				if (flame)
					n.AddBuff(BuffID.OnFire, 180);
				if (frost && d <= EtchRules.FrostRadius * EtchRules.FrostRadius)
					n.AddBuff(ModContent.BuffType<GlyphChill>(), EtchRules.FrostNearTicks);
				if (i < blighted)
					Add(n, seed, EtchTone.Blight, type);
			}
		}

		/// <summary>Other bodies in sight of a burst, nearest first, one entry per body. The burst's picture uses the same list.</summary>
		internal static List<(float Distance, NPC Npc)> Near(NPC target, int root)
		{
			var list = new List<(float Distance, NPC Npc)>();
			foreach (NPC n in Main.ActiveNPCs) {
				float d = Vector2.DistanceSquared(target.Center, n.Center);
				if (d <= EtchRules.StormRadius * EtchRules.StormRadius && VigilRules.Body(n) != root
					&& (n.type == NPCID.TargetDummy || n.CanBeChasedBy()) && VigilGround.Exposed(target.Center, n))
					list.Add((d, n));
			}
			list.Sort((a, b) => a.Distance != b.Distance ? a.Distance.CompareTo(b.Distance) : a.Npc.whoAmI.CompareTo(b.Npc.whoAmI));
			var seen = new HashSet<int>();
			list.RemoveAll(e => !seen.Add(VigilRules.Body(e.Npc)));
			return list;
		}

		// ---------- the ring under a marked enemy (own client only, like the marks) ----------

		private static Vector2 Rim(Vector2 c, float r, float turn) => c + (turn * MathHelper.TwoPi).ToRotationVector2() * Flat * r;

		private static bool Shown(Marks m, out Vector2 foot, out float r)
		{
			foot = default;
			r = 0;
			if (m == null || !m.At.active || m.At.IsABestiaryIconDummy)
				return false;
			foot = m.At.Bottom + new Vector2(0, m.At.gfxOffY - 2);
			r = MathHelper.Clamp(m.At.width * 0.5f + 14, 24, 130);
			return foot.X + r > Main.screenPosition.X && foot.X - r < Main.screenPosition.X + Main.screenWidth
				&& foot.Y + r > Main.screenPosition.Y && foot.Y - r < Main.screenPosition.Y + Main.screenHeight;
		}

		private static Color Layer(Marks m, int i)
		{
			float at = (i + 0.5f) / Math.Max(1, m.Layers) * m.Stored;
			for (int t = 0; t < EtchRules.Tones; t++) {
				at -= m.Share[t];
				if (at <= 0)
					return Hues[t];
			}
			return Hues[0];
		}

		private static void Draw()
		{
			if (!FxPrim.Ready)
				return;
			bool any = false;
			float time = (float)Main.timeForVisualEffects / 60;
			foreach (Marks m in marks) {
				if (!Shown(m, out Vector2 foot, out float r))
					continue;
				if (!any)
					FxPrim.Begin();
				any = true;
				bool full = m.Layers == EtchRules.MaxLayers;
				float k = FxSafety.Intensity(Main.myPlayer, foot, r), beat = full ? 0.75f + 0.25f * MathF.Sin(time * 9) : 0.8f;
				float grow = r * (1 + 0.012f * m.Flash);
				for (int i = 0; i < EtchRules.MaxLayers; i++) {
					bool lit = i < m.Layers;
					Color c = lit ? FxColor.Glow(Layer(m, i), k * beat) : FxColor.Glow(Color.White, k * 0.12f);
					float width = lit ? 4.5f + m.Flash * 0.25f : 2;
					Vector2 from = Rim(foot, grow, time * 0.05f + i / 10f);
					for (int j = 1; j <= 4; j++) {
						Vector2 to = Rim(foot, grow, time * 0.05f + (i + 0.8f * j / 4f) / 10f);
						FxPrim.Line(from, to, width, c, c);
						from = to;
					}
					if (full) {
						Vector2 root = Rim(foot, grow, time * 0.05f + (i + 0.4f) / 10f);
						FxPrim.Line(root, root - Vector2.UnitY * (14 + 7 * MathF.Sin(time * 6 + i)), 5, c, Color.Transparent);
					}
				}
				if (full)
					FxShapes.Ellipse(foot, grow * 1.18f, Flat, 1.6f, FxColor.Glow(VigilFx.Gold, k * beat * 0.7f));
			}
			if (any)
				FxPrim.Flush();
		}
	}
}
