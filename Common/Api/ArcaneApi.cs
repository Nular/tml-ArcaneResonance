using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Common.Api
{
	/// <summary>What one call came to: the value <c>Mod.Call</c> hands back, and why a refusal happened (logged, never thrown).</summary>
	internal readonly record struct ApiResult(object Value, string Error)
	{
		public bool Ok => Error == null;
	}

	/// <summary>
	/// M5 F: the <c>Mod.Call</c> interface (plan 2.6 F, section 7 P4; docs/dev/m5/modcall.md). Four commands:
	/// <c>Version</c>, <c>RegisterAspects</c>, <c>RegisterSignature</c>, <c>RegisterBossClue</c>.
	/// Rules: registrations are accepted only while the window is open (from this mod's Load until the SetupContent stage, so the caller's own Load / OnModLoad is inside it);
	/// aspects go by name, never by id; any bad input gives <c>false</c> and a log line, never an exception; nothing here reads or writes Calamity.
	/// The decision logic runs against an <see cref="ApiTarget"/>, so the debugger self-test can drive the same code against a recording target without touching the live tables.
	/// </summary>
	public static class ArcaneApi
	{
		/// <summary>Interface version. Bump when a command changes shape; <c>Call("Version")</c> answers it at any time.</summary>
		public const int Version = 1;

		public const int MaxNames = 8;
		public const int MaxNameLength = 32;
		public const int MaxAmountPerAspect = 4;
		public const int MinTicks = 5 * 60;
		public const int MaxTicks = 60 * 60;

		private static bool windowOpen;
		private static readonly object gate = new();

		/// <summary>Called from <c>ArcaneResonance.Load</c>: every mod that lists this one as a reference loads after it.</summary>
		internal static void OpenWindow() => windowOpen = true;

		/// <summary>Called when this mod's SetupContent stage starts: every mod's Load / OnModLoad has finished by then.</summary>
		internal static void CloseWindow() => windowOpen = false;

		internal static bool WindowOpen => windowOpen;

		/// <summary>Entry point of <c>ArcaneResonance.Call</c>. Never throws.</summary>
		public static object Call(params object[] args)
		{
			lock (gate) {
				ApiResult r = Run(args, LiveTarget.Instance);
				Log(r, args);
				return r.Value;
			}
		}

		private static void Log(ApiResult r, object[] args)
		{
			try {
				ArcaneResonance mod = ModContent.GetInstance<ArcaneResonance>();
				if (mod == null)
					return;
				string cmd = args != null && args.Length > 0 ? args[0] as string ?? "?" : "?";
				if (r.Error != null)
					mod.Logger.Warn($"Mod.Call {cmd}: refused: {r.Error}");
				else if (!string.Equals(cmd, "Version", StringComparison.OrdinalIgnoreCase))
					mod.Logger.Info($"Mod.Call {cmd}: accepted");
			}
			catch {
				// logging must never break a call
			}
		}

		private static ApiResult Ok(object value) => new(value, null);

		private static ApiResult Fail(string why) => new(false, why);

		/// <summary>The whole decision. Any exception (a hostile argument, a bad enumerator) becomes a refusal.</summary>
		internal static ApiResult Run(object[] args, ApiTarget t)
		{
			try {
				return RunInner(args, t);
			}
			catch (Exception e) {
				return Fail($"exception while reading the call: {e.GetType().Name}");
			}
		}

		private static ApiResult RunInner(object[] args, ApiTarget t)
		{
			if (args == null || args.Length == 0)
				return Fail("no command");
			if (args[0] is not string cmd)
				return Fail("the first argument must be the command name (string)");
			switch (cmd.ToLowerInvariant()) {
				case "version":
					return args.Length == 1 ? Ok(Version) : Fail("Version takes no arguments");
				case "registeraspects":
					return RegisterAspects(args, t);
				case "registersignature":
					return RegisterSignature(args, t);
				case "registerbossclue":
					return RegisterBossClue(args, t);
				default:
					return Fail($"unknown command '{(cmd.Length > 40 ? cmd.Substring(0, 40) : cmd)}'");
			}
		}

		private const string ClosedWhy = "outside the registration window: call from your own Load or OnModLoad (this mod's SetupContent has started)";

		// ---------- RegisterAspects(kind, type, aspectNames[]) ----------

		private static ApiResult RegisterAspects(object[] args, ApiTarget t)
		{
			if (!t.WindowOpen)
				return Fail(ClosedWhy);
			if (args.Length != 4)
				return Fail("RegisterAspects(kind, type, aspectNames[]) takes 3 arguments");
			if (args[1] is not string kind)
				return Fail("kind must be a string: \"Item\", \"Tile\" or \"Npc\"");
			if (!TryInt(args[2], out int type))
				return Fail("type must be an int");
			if (!TryNames(args[3], out List<string> names, out string why) || !TryPoints(names, out (int aspect, int amount)[] points, out why))
				return Fail(why);

			switch (kind.ToLowerInvariant()) {
				case "item":
					if (!t.ValidItem(type))
						return Fail($"item type {type} does not exist");
					if (t.HasItemAspects(type))
						return Fail($"item {type} already has aspects");
					t.AddItemAspects(type, points);
					return Ok(true);
				case "tile":
					if (!t.ValidTile(type))
						return Fail($"tile type {type} does not exist");
					if (t.HasTileAspects(type))
						return Fail($"tile {type} already has scan points");
					t.AddTileAspects(type, points);
					return Ok(true);
				case "npc":
					if (!t.ValidNpc(type))
						return Fail($"npc type {type} does not exist");
					if (t.HasNpcAspects(type))
						return Fail($"npc {type} already has scan points");
					t.AddNpcAspects(type, points);
					return Ok(true);
				default:
					return Fail($"unknown kind '{(kind.Length > 20 ? kind.Substring(0, 20) : kind)}': use \"Item\", \"Tile\" or \"Npc\"");
			}
		}

		// ---------- RegisterSignature(npcType, aspectNames[], form, buffType, ticks) ----------

		private static ApiResult RegisterSignature(object[] args, ApiTarget t)
		{
			if (!t.WindowOpen)
				return Fail(ClosedWhy);
			if (args.Length != 6)
				return Fail("RegisterSignature(npcType, aspectNames[], form, buffType, ticks) takes 5 arguments");
			if (!TryInt(args[1], out int npc))
				return Fail("npcType must be an int");
			if (!TryNames(args[2], out List<string> names, out string why))
				return Fail(why);
			if (!TryForm(args[3], out RiteForm form, out why))
				return Fail(why);
			if (!TryInt(args[4], out int buff))
				return Fail("buffType must be an int");
			if (!TryInt(args[5], out int ticks))
				return Fail("ticks must be an int");

			if (!t.ValidNpc(npc))
				return Fail($"npc type {npc} does not exist");
			if (names.Count < 2 || names.Count > 3)
				return Fail("a signature has 2 or 3 aspects");
			var aspects = new List<int>(3);
			foreach (string name in names) {
				if (!AspectRegistry.TryGet(name, out AspectDef def))
					return Fail($"unknown aspect '{name}'");
				if (def.Id >= AspectRegistry.BaseCount)
					return Fail($"'{name}' is a composite; a signature takes the 8 base aspects (Fire, Water, Earth, Air, Life, Void, Order, Chaos)");
				if (aspects.Contains(def.Id))
					return Fail($"aspect '{name}' is listed twice");
				aspects.Add(def.Id);
			}
			if (!t.ValidBuff(buff))
				return Fail($"buff type {buff} does not exist");
			if (ticks < MinTicks || ticks > MaxTicks)
				return Fail($"ticks must be {MinTicks}..{MaxTicks} (5 to 60 seconds)");
			if (t.HasSignature(npc))
				return Fail($"npc {npc} already has a signature");
			if (t.BuffIsCounter(buff))
				return Fail($"buff {buff} is already the counter of another signature");

			t.AddSignature(npc, new Signature(aspects.ToArray(), form, buff, ticks, t.CounterLine));
			return Ok(true);
		}

		// ---------- RegisterBossClue(npcType, aspectName) ----------

		private static ApiResult RegisterBossClue(object[] args, ApiTarget t)
		{
			if (!t.WindowOpen)
				return Fail(ClosedWhy);
			if (args.Length != 3)
				return Fail("RegisterBossClue(npcType, aspectName) takes 2 arguments");
			if (!TryInt(args[1], out int npc))
				return Fail("npcType must be an int");
			if (args[2] is not string name || name.Length == 0 || name.Length > MaxNameLength)
				return Fail("aspectName must be a string");
			if (!t.ValidNpc(npc))
				return Fail($"npc type {npc} does not exist");
			if (!AspectRegistry.TryGet(name, out AspectDef def))
				return Fail($"unknown aspect '{name}'");
			if (def.Id >= AspectRegistry.BaseCount)
				return Fail($"'{name}' is a composite; a clue reveals one of the 8 base aspects");
			if (t.HasBossClue(npc))
				return Fail($"npc {npc} already has a boss clue");
			t.AddBossClue(npc, def.Id);
			return Ok(true);
		}

		// ---------- argument readers ----------

		private static bool TryInt(object o, out int v)
		{
			switch (o) {
				case int i: v = i; return true;
				case short s: v = s; return true;
				case ushort us: v = us; return true;
				case byte b: v = b; return true;
				case sbyte sb: v = sb; return true;
				case long l when l >= int.MinValue && l <= int.MaxValue: v = (int)l; return true;
				default: v = 0; return false;
			}
		}

		private static bool TryNames(object o, out List<string> names, out string why)
		{
			names = null;
			if (o is string || o is not IEnumerable<string> seq) {
				why = "aspectNames must be a string[]";
				return false;
			}
			var list = new List<string>();
			foreach (string s in seq) {
				if (list.Count >= MaxNames) {
					why = $"at most {MaxNames} aspect names";
					return false;
				}
				if (string.IsNullOrEmpty(s) || s.Length > MaxNameLength) {
					why = "an aspect name is empty or too long";
					return false;
				}
				list.Add(s);
			}
			if (list.Count == 0) {
				why = "aspectNames is empty";
				return false;
			}
			names = list;
			why = null;
			return true;
		}

		/// <summary>Names to (aspect, amount): a name listed more than once adds up, at most <see cref="MaxAmountPerAspect"/> per aspect.</summary>
		private static bool TryPoints(List<string> names, out (int aspect, int amount)[] points, out string why)
		{
			points = null;
			var amounts = new Dictionary<int, int>();
			var order = new List<int>();
			foreach (string name in names) {
				if (!AspectRegistry.TryGet(name, out AspectDef def)) {
					why = $"unknown aspect '{name}'";
					return false;
				}
				amounts.TryGetValue(def.Id, out int n);
				if (n == 0)
					order.Add(def.Id);
				if (++n > MaxAmountPerAspect) {
					why = $"aspect '{name}' listed more than {MaxAmountPerAspect} times";
					return false;
				}
				amounts[def.Id] = n;
			}
			points = new (int, int)[order.Count];
			for (int i = 0; i < points.Length; i++)
				points[i] = (order[i], amounts[order[i]]);
			why = null;
			return true;
		}

		private static bool TryForm(object o, out RiteForm form, out string why)
		{
			form = default;
			why = "form must be one of Burst, Domain, Seal, Mirror, Anchor, Summon (a name or 0..5)";
			if (o is string s) {
				if (s.Length == 0 || !char.IsLetter(s[0]) || !Enum.TryParse(s, ignoreCase: true, out RiteForm f) || !Enum.IsDefined(f) || f > RiteForm.Summon)
					return false;
				form = f;
				return true;
			}
			if (TryInt(o, out int i) && i >= 0 && i <= (int)RiteForm.Summon) {
				form = (RiteForm)i;
				return true;
			}
			return false;
		}
	}
}
