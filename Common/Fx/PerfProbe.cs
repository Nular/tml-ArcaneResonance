using System;
using System.Collections.Generic;
using System.Diagnostics;
using ArcaneResonance.Content.Debug;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Common.Fx
{
	/// <summary>What <see cref="PerfProbe"/> measures. Tick ids are summed over a game tick, frame ids over a drawn frame.</summary>
	public enum PerfId
	{
		AuraFlow,
		DiscordSpread,
		TuningNet,
		SigilScan,
		CounterLink,
		InsightGhosts,
		FxParticleTick,
		DrawGlyphProj,
		DrawCircleUltProj,
		DrawRitualProj,
		DrawOtherProj,
		FxParticleDraw,
		FxWorldDraw,
		Count,
	}

	/// <summary>
	/// M5 E (plan 2.6 E-1): per-system cost counter. Off by default; while off, every call site costs one static bool read.
	/// Wrap a per-tick or per-frame piece of work with <c>using var probe = PerfProbe.Measure(PerfId.X);</c>.
	/// The debugger actions "性能：开始 / 打印前 10 / 停止清零" turn it on and read it (P10 target: one system under 0.3 ms per tick at the Medium tier; the number is an estimate).
	/// shortcut: the counter lives in the process that runs the action. In single player and on the host that is the game itself, so tick and draw numbers are both real;
	/// a client on a dedicated server arms the server's counter (draw numbers stay 0). Upgrade to a client-side command if a hand test needs the client's draw cost on a dedicated server.
	/// </summary>
	public static class PerfProbe
	{
		/// <summary>The P10 target in milliseconds per tick (estimate, plan section 7).</summary>
		public const double TargetMs = 0.3;

		public static bool Enabled;

		private static readonly long[] total = new long[(int)PerfId.Count];
		private static readonly long[] peak = new long[(int)PerfId.Count];
		private static readonly long[] calls = new long[(int)PerfId.Count];
		private static long ticks, frames;

		private static readonly string[] names = {
			"灵气流动（AuraFlow.Step）",
			"不谐扩散（DiscordLand 转化与扩散）",
			"调律塔网重建（TuningNetwork）",
			"秘印扫描（SigilSystem 首领与范围）",
			"联动同步（CounterLinkSync）",
			"洞见幻觉（每刻）",
			"特效粒子更新（FxParticles.Update）",
			"字形弹幕绘制",
			"法阵与终极弹幕绘制",
			"秘仪弹幕绘制",
			"其他本 mod 弹幕绘制（镶嵌等）",
			"特效粒子绘制（FxParticles.Draw）",
			"世界特效绘制（挂在 NPC 后面的）",
		};

		private static bool IsFrameId(PerfId id) => id >= PerfId.DrawGlyphProj;

		public static PerfScope Measure(PerfId id) => new(id);

		internal static void Add(PerfId id, long elapsed)
		{
			int i = (int)id;
			total[i] += elapsed;
			calls[i]++;
			if (elapsed > peak[i])
				peak[i] = elapsed;
		}

		internal static void CountTick()
		{
			if (Enabled)
				ticks++;
		}

		internal static void CountFrame()
		{
			if (Enabled)
				frames++;
		}

		public static void Reset()
		{
			Array.Clear(total);
			Array.Clear(peak);
			Array.Clear(calls);
			ticks = frames = 0;
		}

		private static double Ms(long stopwatchTicks) => stopwatchTicks * 1000.0 / Stopwatch.Frequency;

		/// <summary>Debugger: starts counting from zero.</summary>
		public static void Start(Player player)
		{
			Reset();
			Enabled = true;
			ArcaneDebugger.Reply(player, "性能计数：已开始。玩一会儿（放字形、开仪式、站在调律塔旁），再用“性能：打印前 10”。");
		}

		/// <summary>Debugger: stops counting and clears.</summary>
		public static void Stop(Player player)
		{
			Enabled = false;
			Reset();
			ArcaneDebugger.Reply(player, "性能计数：已停止并清零。");
		}

		/// <summary>Debugger: the ten most expensive entries, average milliseconds per tick (or per frame for draw entries).</summary>
		public static void PrintTop(Player player)
		{
			if (ticks == 0 && frames == 0) {
				ArcaneDebugger.Reply(player, Enabled ? "性能计数：还没有数据，过几秒再打印。" : "性能计数：没有开。先用“性能：开始”。");
				return;
			}
			var rows = new List<(PerfId id, double avg, double peakMs, long n)>();
			for (int i = 0; i < (int)PerfId.Count; i++) {
				var id = (PerfId)i;
				long span = IsFrameId(id) ? frames : ticks;
				if (calls[i] == 0 || span == 0)
					continue;
				rows.Add((id, Ms(total[i]) / span, Ms(peak[i]), calls[i]));
			}
			rows.Sort((a, b) => b.avg.CompareTo(a.avg));
			ArcaneDebugger.Reply(player, $"性能计数：{ticks} 刻、{frames} 帧，特效档位 {FxQuality.Effective}，目标每系统 ≤ {TargetMs:0.0} ms（估算）。");
			int shown = Math.Min(10, rows.Count);
			for (int i = 0; i < shown; i++) {
				var r = rows[i];
				string unit = IsFrameId(r.id) ? "帧" : "刻";
				string mark = r.avg > TargetMs ? "✗ 超目标，先降档位层数" : "✓";
				ArcaneDebugger.Reply(player, $"{i + 1}. {names[(int)r.id]}：均值 {r.avg:0.000} ms/{unit}，单次峰值 {r.peakMs:0.000} ms，调用 {r.n} 次 {mark}");
			}
			if (rows.Count == 0)
				ArcaneDebugger.Reply(player, "性能计数：没有任何被测系统跑过。");
		}

		internal static string NameOf(PerfId id) => names[(int)id];
	}

	/// <summary>Disposable timer for <see cref="PerfProbe.Measure"/>: a struct, no allocation, nothing recorded when the probe was off at the start.</summary>
	public readonly struct PerfScope : IDisposable
	{
		private readonly PerfId id;
		private readonly long start;

		internal PerfScope(PerfId id)
		{
			this.id = id;
			start = PerfProbe.Enabled ? Stopwatch.GetTimestamp() : 0L;
		}

		public void Dispose()
		{
			if (start != 0L)
				PerfProbe.Add(id, Stopwatch.GetTimestamp() - start);
		}
	}

	/// <summary>Counts ticks and frames while the probe is on, and registers its debugger actions.</summary>
	public sealed class PerfProbeSystem : ModSystem
	{
		public override void OnModLoad()
		{
			ArcaneDebugger.RegisterAction("性能：开始", PerfProbe.Start);
			ArcaneDebugger.RegisterAction("性能：打印前 10", PerfProbe.PrintTop);
			ArcaneDebugger.RegisterAction("性能：停止并清零", PerfProbe.Stop);
		}

		public override void PostUpdateEverything() => PerfProbe.CountTick();

		/// <summary>Once per drawn frame in a world (client only; the hook is not called on a dedicated server).</summary>
		public override void PostDrawTiles() => PerfProbe.CountFrame();

		public override void OnWorldUnload()
		{
			PerfProbe.Enabled = false;
			PerfProbe.Reset();
		}
	}

	/// <summary>
	/// Times this mod's projectile drawing in four groups (PreDraw of the global runs before the projectile's own PreDraw, PostDraw after it: checked in the decompiled ProjectileLoader).
	/// The check is one static bool; the global applies to this mod's projectiles only.
	/// </summary>
	public sealed class PerfProjectileDraw : GlobalProjectile
	{
		private static readonly Dictionary<int, int> groups = new();
		private static long drawStart;
		private static int drawGroup;

		public override bool AppliesToEntity(Projectile entity, bool lateInstantiation) => GroupOf(entity.type) >= 0;

		public override void Unload() => groups.Clear();

		private int GroupOf(int type)
		{
			if (groups.TryGetValue(type, out int g))
				return g;
			ModProjectile mp = type >= ProjectileID.Count ? ProjectileLoader.GetProjectile(type) : null;
			if (mp == null || mp.Mod != Mod)
				g = -1;
			else {
				string ns = mp.GetType().Namespace ?? "";
				string name = mp.GetType().Name;
				if (ns.Contains(".Glyphs"))
					g = name.StartsWith("Circle") || name.StartsWith("Ultimate") ? 1 : 0;
				else if (ns.Contains(".Ritual"))
					g = 2;
				else
					g = 3;
			}
			groups[type] = g;
			return g;
		}

		public override bool PreDraw(Projectile projectile, ref Color lightColor)
		{
			if (PerfProbe.Enabled) {
				drawGroup = GroupOf(projectile.type);
				drawStart = Stopwatch.GetTimestamp();
			}
			return true;
		}

		public override void PostDraw(Projectile projectile, Color lightColor)
		{
			if (drawStart != 0L) {
				PerfProbe.Add(PerfId.DrawGlyphProj + drawGroup, Stopwatch.GetTimestamp() - drawStart);
				drawStart = 0L;
			}
		}
	}
}
