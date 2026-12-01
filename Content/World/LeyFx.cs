using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.World
{
	/// <summary>
	/// Client-only look of the ley tools (chosen-design 6.2 / 6.3). Everything is lines behind NPCs, glow through
	/// FxSafety.Intensity, counts through FxQuality, and only the part on screen is drawn.
	///   ley lines (灵视护符 equipped)  a thin two-colour line between the two nodes' aspect colours, a soft wide halo,
	///                                 bright pulses running from node to node, small diamond runes every 12 tiles,
	///                                 and a few motes drifting along the visible part;
	///   divining fork (held)          a small fork glyph 3 tiles from the player, pointing at the nearest node; it quivers
	///                                 faster the closer the node is; on use a ring pulse runs out from the node once;
	///   ley stake                     a thin light thread from the stake to its node with motes climbing it.
	/// </summary>
	public sealed class LeyFx : ModSystem
	{
		private const float PulseSpacing = 260f;
		private const float PulseSpeed = 110f;
		private const float PulseLength = 46f;
		private const float RuneSpacing = 12 * 16f;

		private static readonly MagicCircle PingRing = new MagicCircle()
			.Ring(40f, 2f)
			.Ticks(16, 30f, 38f, 1.5f, spin: 0.6f)
			.Star(4, 1, 30f, 1.5f, spin: -0.5f);

		private struct PingFx
		{
			public Vector2 Pos;
			public Color Color;
			public int Life;
		}

		private const int PingLife = 70;
		private static readonly List<PingFx> pings = new();
		private static readonly List<Point16> stakes = new();
		private static uint stakeScanTick;

		public override void Load()
		{
			if (!Main.dedServ)
				FxSystem.DrawWorldBehindNPCs += Draw;
		}

		public override void Unload()
		{
			if (!Main.dedServ)
				FxSystem.DrawWorldBehindNPCs -= Draw;
		}

		public override void OnWorldUnload()
		{
			pings.Clear();
			stakes.Clear();
		}

		/// <summary>Client: the fork found this node.</summary>
		internal static void Ping(Player player, AuraNode n)
		{
			if (Main.dedServ)
				return;
			pings.Add(new PingFx { Pos = n.World, Color = AspectRegistry.Get(n.Aspect).Color, Life = PingLife });
			// A short spray from the player toward the node, following the player (no world particles on a moving thing).
			Vector2 dir = Vector2.Normalize(n.World - player.Center);
			int count = FxQuality.Particles(14);
			for (int i = 0; i < count; i++)
				FxParticles.Spawn(new FxParticle {
					Position = player.Center + dir * 20f,
					Velocity = dir.RotatedByRandom(0.35f) * Main.rand.NextFloat(2f, 5f),
					Drag = 0.92f,
					Scale = 0.25f,
					ScaleEnd = 0f,
					Color = AspectRegistry.Get(n.Aspect).Color,
					Glow = true,
					MaxLife = 30,
					Motion = FxMotion.Drift,
					Sprite = FxSprite.Spark,
					Follow = FxParticles.FollowPlayer(player.whoAmI),
					Intensity = FxSafety.Intensity(player.whoAmI, player.Center, 80f),
				});
		}

		private static Rectangle View => new((int)Main.screenPosition.X - 64, (int)Main.screenPosition.Y - 64, Main.screenWidth + 128, Main.screenHeight + 128);

		/// <summary>Clips segment a-b to the rectangle (Liang-Barsky). Returns false when nothing is inside.</summary>
		private static bool Clip(Vector2 a, Vector2 b, Rectangle r, out float t0, out float t1)
		{
			t0 = 0f;
			t1 = 1f;
			Vector2 d = b - a;
			return ClipEdge(-d.X, a.X - r.Left, ref t0, ref t1)
				&& ClipEdge(d.X, r.Right - a.X, ref t0, ref t1)
				&& ClipEdge(-d.Y, a.Y - r.Top, ref t0, ref t1)
				&& ClipEdge(d.Y, r.Bottom - a.Y, ref t0, ref t1);
		}

		private static bool ClipEdge(float p, float q, ref float t0, ref float t1)
		{
			if (p == 0f)
				return q >= 0f;
			float t = q / p;
			if (p < 0f)
				t0 = Math.Max(t0, t);
			else
				t1 = Math.Min(t1, t);
			return t0 <= t1;
		}

		private static bool LocalSight => Main.LocalPlayer.active && Main.LocalPlayer.GetModPlayer<LeyPlayer>().Sight;

		private static List<Point16> StakesNearScreen()
		{
			// shortcut: rescans the tile entity table twice a second; fine for a few hundred tile entities. Upgrade to a
			// list kept by LeyStakeTE if worlds with thousands of tile entities show a cost.
			if (Main.GameUpdateCount - stakeScanTick >= 30 || stakeScanTick == 0) {
				stakeScanTick = Main.GameUpdateCount;
				stakes.Clear();
				Rectangle view = View;
				view.Inflate(400, 400);
				foreach (TileEntity te in TileEntity.ByID.Values)
					if (te is LeyStakeTE s && view.Contains((int)LeyStakeTE.TopWorld(s.Position).X, (int)LeyStakeTE.TopWorld(s.Position).Y))
						stakes.Add(s.Position);
			}
			return stakes;
		}

		public override void PostUpdateEverything()
		{
			if (Main.dedServ)
				return;
			for (int i = pings.Count - 1; i >= 0; i--) {
				PingFx p = pings[i];
				if (--p.Life <= 0)
					pings.RemoveAt(i);
				else
					pings[i] = p;
			}
			Rectangle view = View;
			IReadOnlyList<AuraNode> nodes = AuraNodes.All;

			if (LocalSight) {
				float chance = FxQuality.Particles(3) / 10f;
				foreach ((int a, int b) in LeyLines.Edges) {
					if (a >= nodes.Count || b >= nodes.Count)
						continue;
					Vector2 pa = nodes[a].World, pb = nodes[b].World;
					if (!Clip(pa, pb, view, out float t0, out float t1) || Main.rand.NextFloat() >= chance)
						continue;
					float t = Main.rand.NextFloat(t0, t1);
					Vector2 along = Vector2.Normalize(pb - pa);
					FxParticles.Spawn(new FxParticle {
						Position = Vector2.Lerp(pa, pb, t) + along.RotatedBy(MathHelper.PiOver2) * Main.rand.NextFloat(-6f, 6f),
						Velocity = along * Main.rand.NextFloat(0.4f, 1.2f),
						Drag = 0.99f,
						Scale = 0.16f,
						ScaleEnd = 0f,
						Color = Color.Lerp(AspectRegistry.Get(nodes[a].Aspect).Color, AspectRegistry.Get(nodes[b].Aspect).Color, t),
						Glow = true,
						MaxLife = 70,
						Motion = FxMotion.Drift,
						Intensity = 0.5f,
					});
				}
			}

			float stakeChance = FxQuality.Particles(4) / 10f;
			foreach (Point16 pos in StakesNearScreen()) {
				if (!LeyStakeTE.TryNode(pos, out AuraNode n) || Main.rand.NextFloat() >= stakeChance)
					continue;
				Vector2 from = LeyStakeTE.TopWorld(pos);
				FxParticles.Spawn(new FxParticle {
					Position = from,
					Anchor = n.World,
					Scale = 0.18f,
					ScaleEnd = 0.05f,
					Color = AspectRegistry.Get(n.Aspect).Color,
					Glow = true,
					MaxLife = 80,
					Motion = FxMotion.Converge,
					Intensity = 0.6f,
				});
			}
		}

		private static void Draw()
		{
			if (!FxPrim.Ready)
				return;
			float time = Main.GlobalTimeWrappedHourly;
			Rectangle view = View;
			IReadOnlyList<AuraNode> nodes = AuraNodes.All;
			Player me = Main.LocalPlayer;
			bool sight = LocalSight;
			bool rod = me.active && me.GetModPlayer<LeyPlayer>().HoldsRod;

			FxPrim.Begin();
			if (sight) {
				foreach ((int a, int b) in LeyLines.Edges) {
					if (a >= nodes.Count || b >= nodes.Count)
						continue;
					Vector2 pa = nodes[a].World, pb = nodes[b].World;
					if (!Clip(pa, pb, view, out float t0, out float t1))
						continue;
					Vector2 va = Vector2.Lerp(pa, pb, t0), vb = Vector2.Lerp(pa, pb, t1);
					Color ca = AspectRegistry.Get(nodes[a].Aspect).Color, cb = AspectRegistry.Get(nodes[b].Aspect).Color;
					Color cva = Color.Lerp(ca, cb, t0), cvb = Color.Lerp(ca, cb, t1);
					float k = FxSafety.Intensity(Main.myPlayer, (va + vb) / 2f, Vector2.Distance(va, vb) / 2f + 16f);
					// Halo, then the core thread.
					FxPrim.Line(va, vb, 7f, FxColor.Glow(cva, k * 0.12f), FxColor.Glow(cvb, k * 0.12f));
					FxPrim.Line(va, vb, 1.6f, FxColor.Glow(cva, k * 0.45f), FxColor.Glow(cvb, k * 0.45f));

					float len = Vector2.Distance(pa, pb);
					if (len < 1f)
						continue;
					Vector2 dir = (pb - pa) / len;
					Vector2 side = dir.RotatedBy(MathHelper.PiOver2);
					// Pulses run a -> b along the whole edge; only those inside the visible part are drawn.
					float offset = time * PulseSpeed % PulseSpacing;
					float s0 = t0 * len, s1 = t1 * len;
					for (float s = offset + MathF.Floor((s0 - offset) / PulseSpacing) * PulseSpacing; s < s1; s += PulseSpacing) {
						float ps = Math.Max(s, s0), pe = Math.Min(s + PulseLength, s1);
						if (pe <= ps)
							continue;
						Color pc = Color.Lerp(ca, cb, s / len);
						FxPrim.Line(pa + dir * ps, pa + dir * pe, 3f, FxColor.Glow(pc, 0f), FxColor.Glow(Color.Lerp(pc, Color.White, 0.5f), k * 0.6f));
					}
					// Diamond runes.
					for (float s = MathF.Ceiling(s0 / RuneSpacing) * RuneSpacing; s < s1; s += RuneSpacing) {
						Vector2 c = pa + dir * s;
						float r = 5f + MathF.Sin(time * 2f + s * 0.01f) * 1.5f;
						Color rc = FxColor.Glow(Color.Lerp(ca, cb, s / len), k * 0.4f);
						Vector2 p1 = c + dir * r, p2 = c + side * r * 0.6f, p3 = c - dir * r, p4 = c - side * r * 0.6f;
						FxPrim.Line(p1, p2, 1.2f, rc, rc);
						FxPrim.Line(p2, p3, 1.2f, rc, rc);
						FxPrim.Line(p3, p4, 1.2f, rc, rc);
						FxPrim.Line(p4, p1, 1.2f, rc, rc);
					}
				}
			}

			// Stake threads.
			foreach (Point16 pos in stakes) {
				if (!LeyStakeTE.TryNode(pos, out AuraNode n))
					continue;
				Vector2 from = LeyStakeTE.TopWorld(pos);
				Color col = AspectRegistry.Get(n.Aspect).Color;
				float k = FxSafety.Intensity(Main.myPlayer, (from + n.World) / 2f, Vector2.Distance(from, n.World) / 2f + 8f);
				float flicker = 0.75f + 0.25f * MathF.Sin(time * 5f + pos.X);
				FxPrim.Line(from, n.World, 1.5f, FxColor.Glow(col, k * 0.5f * flicker), FxColor.Glow(Color.White, k * 0.3f * flicker));
			}

			// Fork pointer.
			if (rod && AuraNodes.TryNearest(me.Center, DiviningRod.PointRange * 16f, out AuraNode near)) {
				Vector2 delta = near.World - me.Center;
				float dist = delta.Length();
				Vector2 dir = dist > 1f ? delta / dist : Vector2.UnitX;
				float closeness = 1f - Math.Clamp(dist / (DiviningRod.PointRange * 16f), 0f, 1f);
				float quiver = MathF.Sin(time * (6f + closeness * 30f)) * (0.05f + closeness * 0.12f);
				dir = dir.RotatedBy(quiver);
				Vector2 side = dir.RotatedBy(MathHelper.PiOver2);
				Vector2 root = me.MountedCenter + dir * 40f;
				Vector2 fork = root + dir * 14f;
				Color col = AspectRegistry.Get(near.Aspect).Color;
				float k = FxSafety.Intensity(Main.myPlayer, root, 30f) * (0.45f + 0.4f * closeness);
				Color c = FxColor.Glow(col, k);
				FxPrim.Line(root, fork, 2f, c, c);
				FxPrim.Line(fork, fork + dir * 12f + side * 7f, 1.6f, c, FxColor.Glow(Color.White, k * 0.6f));
				FxPrim.Line(fork, fork + dir * 12f - side * 7f, 1.6f, c, FxColor.Glow(Color.White, k * 0.6f));
				FxShapes.Arc(me.MountedCenter, 40f, dir.ToRotation() - 0.5f, dir.ToRotation() + 0.5f, 1.5f, FxColor.Glow(col, k * 0.4f));
			}

			foreach (PingFx p in pings) {
				if (!view.Contains(p.Pos.ToPoint()))
					continue;
				float age = 1f - p.Life / (float)PingLife;
				float k = FxSafety.Intensity(Main.myPlayer, p.Pos, 120f) * (1f - age);
				PingRing.DrawLines(p.Pos, time, 1f + age * 2.2f, 1f, FxColor.Glow(p.Color, k * 0.7f), Vector2.One);
			}
			FxPrim.Flush();
		}
	}
}
