using System;
using System.Collections;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Content.Debug;
using ArcaneResonance.Content.Ritual;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Common.Api
{
	/// <summary>
	/// Debugger action "Mod.Call 自测" (M5 F): drives <see cref="ArcaneApi.Run"/> with sample data, bad arguments and a closed window against a <see cref="RecordingTarget"/>,
	/// so nothing is written into the live tables and the test can run any number of times. It checks the same code a real <c>Mod.Call</c> runs.
	/// What it cannot check: that the game's own tables take the write (the live target is a few one-line calls, read in the code review) and a call made during another mod's Load.
	/// </summary>
	internal static class ApiSelfTest
	{
		private static int total, failed;
		private static readonly List<string> failures = new();

		private static readonly string[] Fire2 = { "Fire", "Order" };

		/// <summary>An aspect name list whose enumerator throws: a hostile argument must not leave the call.</summary>
		private sealed class ThrowingNames : IEnumerable<string>
		{
			public IEnumerator<string> GetEnumerator() => throw new InvalidOperationException("hostile");

			IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
		}

		public static void Run(Player player)
		{
			string head = Execute();
			ArcaneDebugger.Reply(player, head);
			foreach (string line in failures)
				ArcaneDebugger.Reply(player, "✗ " + line);
		}

		/// <summary>Runs every check and returns the one-line summary; <see cref="Failures"/> holds the failed ones (the offline harness reads it too).</summary>
		internal static string Execute()
		{
			total = failed = 0;
			failures.Clear();

			int item = ItemID.Cobweb, tile = TileID.Cobweb, npc = NPCID.Skeleton, buff = BuffID.OnFire;

			// ---- good calls (window open) ----
			var open = new RecordingTarget(true);
			Check("Version", true, new object[] { "Version" }, 1, null);
			Check("Version in lower case", true, new object[] { "version" }, 1, null);
			Check("RegisterAspects Item", true, new object[] { "RegisterAspects", "Item", item, new[] { "Earth", "Earth", "Life" } }, true, null, open);
			Check("RegisterAspects Tile (a list is fine)", true, new object[] { "RegisterAspects", "tile", tile, new List<string> { "Earth" } }, true, null, open);
			Check("RegisterAspects Npc (composite names are fine here)", true, new object[] { "RegisterAspects", "Npc", npc, new[] { "Magma", "Chaos" } }, true, null, open);
			Check("RegisterSignature", true, new object[] { "RegisterSignature", npc, Fire2, "Mirror", buff, 900 }, true, null, open);
			Check("RegisterBossClue", true, new object[] { "RegisterBossClue", npc, "Order" }, true, null, open);

			// The recorded signature is the one the mod's own matching uses.
			total++;
			if (open.SignatureOf.TryGetValue(npc, out Signature sig)) {
				int a = AspectRegistry.TryGet("Fire", out AspectDef fire) ? fire.Id : -1, b = AspectRegistry.TryGet("Order", out AspectDef order) ? order.Id : -1;
				int hit = Signatures.Match(sig, new SigilData(new CrystalData(a, b, 80, 2), RiteForm.Mirror, false));
				int wrongForm = Signatures.Match(sig, new SigilData(new CrystalData(a, b, 80, 2), RiteForm.Domain, false));
				int residual = Signatures.Match(sig, new SigilData(new CrystalData(a, b, 80, 2), RiteForm.Mirror, true));
				if (hit != 2 || wrongForm != 0 || residual != 0)
					Fail($"Signatures.Match on the registered signature: matched {hit} (want 2), wrong form {wrongForm} (want 0), residual {residual} (want 0)");
			}
			else
				Fail("RegisterSignature recorded nothing");

			// Items: points are (aspect, amount); a repeated name adds up.
			total++;
			if (!open.Items.TryGetValue(item, out (int aspect, int amount)[] pts) || pts.Length != 2 || pts[0].amount != 2 || pts[1].amount != 1)
				Fail("RegisterAspects Item: Earth, Earth, Life should give Earth x2 and Life x1");

			// ---- duplicates ----
			Check("duplicate item aspects", true, new object[] { "RegisterAspects", "Item", item, new[] { "Fire" } }, false, "already", open);
			Check("duplicate signature", true, new object[] { "RegisterSignature", npc, new[] { "Water", "Air" }, "Seal", BuffID.Poisoned, 900 }, false, "already has a signature", open);
			Check("the same counter buff for a second signature", true, new object[] { "RegisterSignature", NPCID.Zombie, new[] { "Water", "Air" }, "Seal", buff, 900 }, false, "another signature", open);
			Check("duplicate boss clue", true, new object[] { "RegisterBossClue", npc, "Fire" }, false, "already", open);

			// ---- twelve kinds of bad argument (and a few more), each refused with a false ----
			Bad("no arguments", new object[0], "no command");
			Bad("null array", null, "no command");
			Bad("first argument is not a string", new object[] { 7 }, "command name");
			Bad("unknown command", new object[] { "Frobnicate" }, "unknown command");
			Bad("wrong count", new object[] { "RegisterBossClue", npc }, "takes 2 arguments");
			Bad("npc type as a string", new object[] { "RegisterBossClue", "Skeleton", "Fire" }, "npcType must be an int");
			Bad("npc type out of range", new object[] { "RegisterBossClue", int.MaxValue, "Fire" }, "does not exist");
			Bad("negative npc type", new object[] { "RegisterBossClue", -3, "Fire" }, "does not exist");
			Bad("unknown aspect name", new object[] { "RegisterBossClue", npc, "Nope" }, "unknown aspect");
			Bad("composite aspect as a clue", new object[] { "RegisterBossClue", npc, "Magma" }, "composite");
			Bad("aspect names is not a list", new object[] { "RegisterAspects", "Item", item, "Fire" }, "string[]");
			Bad("aspect names is empty", new object[] { "RegisterAspects", "Item", item, new string[0] }, "empty");
			Bad("an aspect name is null", new object[] { "RegisterAspects", "Item", item, new string[] { null } }, "empty or too long");
			Bad("too many aspect names", new object[] { "RegisterAspects", "Item", item, new[] { "Fire", "Water", "Earth", "Air", "Life", "Void", "Order", "Chaos", "Fire" } }, "at most");
			Bad("one aspect listed five times", new object[] { "RegisterAspects", "Item", item, new[] { "Fire", "Fire", "Fire", "Fire", "Fire" } }, "more than");
			Bad("item kind unknown", new object[] { "RegisterAspects", "Projectile", item, new[] { "Fire" } }, "unknown kind");
			Bad("item type out of range", new object[] { "RegisterAspects", "Item", 99999999, new[] { "Fire" } }, "does not exist");
			Bad("signature with one aspect", new object[] { "RegisterSignature", npc, new[] { "Fire" }, "Mirror", buff, 900 }, "2 or 3");
			Bad("signature with a composite aspect", new object[] { "RegisterSignature", npc, new[] { "Fire", "Magma" }, "Mirror", buff, 900 }, "composite");
			Bad("signature with a repeated aspect", new object[] { "RegisterSignature", npc, new[] { "Fire", "Fire" }, "Mirror", buff, 900 }, "twice");
			Bad("signature form unknown", new object[] { "RegisterSignature", npc, Fire2, "Cube", buff, 900 }, "form must be");
			Bad("signature form is the craft form", new object[] { "RegisterSignature", npc, Fire2, "Qiyao", buff, 900 }, "form must be");
			Bad("signature form as a number string", new object[] { "RegisterSignature", npc, Fire2, "3", buff, 900 }, "form must be");
			Bad("signature buff out of range", new object[] { "RegisterSignature", npc, Fire2, "Mirror", 0, 900 }, "does not exist");
			Bad("signature ticks too small", new object[] { "RegisterSignature", npc, Fire2, "Mirror", buff, 10 }, "ticks must be");
			Bad("signature ticks too large", new object[] { "RegisterSignature", npc, Fire2, "Mirror", buff, int.MaxValue }, "ticks must be");
			Bad("signature ticks as a float", new object[] { "RegisterSignature", npc, Fire2, "Mirror", buff, 900.5f }, "ticks must be an int");
			Bad("an enumerator that throws", new object[] { "RegisterAspects", "Item", item, new ThrowingNames() }, "exception");

			// ---- the real entry and the real window (a refused call writes nothing) ----
			total++;
			if (ArcaneApi.WindowOpen)
				Fail("the registration window is still open in a running world: SetupContent did not close it");
			else {
				ApiResult live = ArcaneApi.Run(new object[] { "RegisterBossClue", npc, "Order" }, LiveTarget.Instance);
				if (!Equals(live.Value, false) || live.Error == null || !live.Error.Contains("window"))
					Fail($"RegisterBossClue through the live target with the window closed: gave {live.Value}, reason '{live.Error ?? "none"}'");
			}
			total++;
			object viaMod = ModContent.GetInstance<ArcaneResonance>()?.Call("Version"); // null only outside a running game (the offline harness)
			if (viaMod != null && !Equals(viaMod, ArcaneApi.Version))
				Fail($"Mod.Call(\"Version\") gave {viaMod}, wanted {ArcaneApi.Version}");

			// ---- timing ----
			Check("RegisterAspects with the window closed", false, new object[] { "RegisterAspects", "Item", item, new[] { "Fire" } }, false, "window");
			Check("RegisterSignature with the window closed", false, new object[] { "RegisterSignature", npc, Fire2, "Mirror", buff, 900 }, false, "window");
			Check("RegisterBossClue with the window closed", false, new object[] { "RegisterBossClue", npc, "Order" }, false, "window");
			Check("Version with the window closed", false, new object[] { "Version" }, 1, null);

			string head = failed == 0 ? $"Mod.Call 自测：{total} 项，全部通过（接口版本 {ArcaneApi.Version}）。" : $"Mod.Call 自测：{total} 项，{failed} 项失败。";
			return head + "只测了判断逻辑，没有写入真实表；别的 mod 在自己 Load 里的真实调用要手测时另配。";
		}

		internal static IReadOnlyList<string> Failures => failures;

		private static void Bad(string name, object[] args, string reasonPart) => Check(name, true, args, false, reasonPart);

		private static void Check(string name, bool window, object[] args, object want, string reasonPart, RecordingTarget shared = null)
		{
			total++;
			ApiResult r;
			try {
				r = ArcaneApi.Run(args, shared ?? new RecordingTarget(window));
			}
			catch (Exception e) {
				Fail($"{name}: the call threw {e.GetType().Name}");
				return;
			}
			if (!Equals(r.Value, want)) {
				Fail($"{name}: gave {r.Value ?? "null"}, wanted {want}");
				return;
			}
			if (reasonPart == null ? r.Error != null : r.Error == null || !r.Error.Contains(reasonPart))
				Fail($"{name}: reason was '{r.Error ?? "none"}', wanted '{reasonPart ?? "none"}'");
		}

		private static void Fail(string text)
		{
			failed++;
			failures.Add(text);
		}
	}
}
