using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Data;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.PillarResonance
{
	/// <summary>
	/// M5 S4 (plan 3.1): where a 共振余烬 comes from. The server decides, the caster's client takes it (the mod is not SSC, so the server cannot fill a bag; the same
	/// "server judges, client does" model as the refunds). The row is the pillar the cast aimed at (<see cref="SigilSystem.NearestPillar"/>), not the row of the sigil item:
	/// the cast packet carries no item. Counted in the same pass as the pillar counter (<see cref="SigilSystem.PillarCastSeen"/>), but independent of it: a residual
	/// sigil gets one too, and a pillar that already took its counter does not matter.
	/// Rules, server / single player:
	///   moon event up (the caller), summon form, the core matches the aimed pillar in 2 aspects, the pillar is alive, one ember per (player name, row) per event.
	///   Relaxed version, chosen in c.md section 1 (the moon event CAN reopen, but only through a new Lunatic Cultist fight, so a pillar that fell early would lock its ember
	///   for a long time): a row whose pillar already fell in this event is given once, aimed or not, to a sigil whose core matches that pillar.
	/// Keys are player names, not slots (a slot changes after a reconnect). Cleared when the event is over.
	/// Client: result message from the server (row u8, result u8) -> spawn the ember (not when one is already in the bag), set <see cref="Claimed"/>, print a grey line.
	/// shortcut: the aim test is "the pillar nearest the cursor within 150 tiles of the caster", the same as the counter's, with no maximum distance from the cursor to the pillar; upgrade when
	/// pillars are ever closer than that. Two players with the same name share one quota.
	/// </summary>
	public sealed class EmberGrant : ModSystem
	{
		public const byte SubGrant = 1;

		private enum Result : byte
		{
			Given = 0,
			NotAimed = 1,
			Already = 2,
		}

		// Server / single player.
		private static readonly HashSet<(string name, int row)> granted = new();
		private static readonly HashSet<int> fallen = new(); // tower NPC types that died in this event

		// Client / single player: "got it in this event", only for the spread page (plan 3.3). Not saved, lost on a rejoin.
		private static readonly bool[] claimed = new bool[4];

		/// <summary>This client got the ember of this row in the running moon event (local flag, not saved; a rejoin shows it as not yet).</summary>
		public static bool Claimed(int row) => row >= 0 && row < claimed.Length && claimed[row];

		public override void OnModLoad()
		{
			ArcanaNet.RegisterEvent(PillarResonanceRite.Rows[0].Kind, SubGrant, (r, from) => Apply(r.ReadByte(), r.ReadByte()));
			SigilSystem.PillarCastSeen += Consider;
		}

		public override void Unload()
		{
			granted.Clear();
			fallen.Clear();
		}

		public override void ClearWorld() => Reset();

		public override void PostUpdateEverything()
		{
			if (!NPC.LunarApocalypseIsUp)
				Reset();
		}

		private static void Reset()
		{
			if (granted.Count > 0)
				granted.Clear();
			if (fallen.Count > 0)
				fallen.Clear();
			Array.Clear(claimed);
		}

		/// <summary>Server / single player: a tower died while the moon event was up (<see cref="PillarFallenGlobal"/>).</summary>
		internal static void MarkFallen(int towerType)
		{
			if (NPC.LunarApocalypseIsUp)
				fallen.Add(towerType);
		}

		internal static string Report()
		{
			var parts = new List<string>();
			foreach ((string name, int row) in granted)
				parts.Add($"{name}:{row}");
			return $"已记账 {granted.Count} 条 [{string.Join(", ", parts)}]；本事件已倒的柱类型 [{string.Join(", ", fallen)}]；本机已领 [{claimed[0]},{claimed[1]},{claimed[2]},{claimed[3]}]";
		}

		/// <summary>Server / single player. Called by <see cref="SigilSystem"/> for every sigil cast in the moon event, before the pillar handlers.</summary>
		private static void Consider(Player caster, SigilData sigil)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient || sigil.Form != RiteForm.Summon)
				return;
			NPC tower = SigilSystem.NearestPillar(caster, SigilSystem.CastAim);
			int row = RowFor(tower?.type ?? -1, fallen, sigil.Core);
			if (row < 0) {
				// M5 T6 (t5b advice 2): this hook sees every summon-form sigil cast in the moon event. Only a sigil whose core matches some pillar (a pillar sigil that missed)
				// gets the grey "not aimed" line; a general summon sigil used on a crowd stays quiet.
				foreach (PillarRow r in PillarResonanceRite.Rows) {
					if (PillarResonanceRite.CoreOk(r, sigil.Core)) {
						Send(caster, 0, Result.NotAimed);
						break;
					}
				}
			}
			else if (!granted.Add((caster.name, row)))
				Send(caster, row, Result.Already);
			else
				Send(caster, row, Result.Given);
		}

		/// <summary>
		/// The row (index into <see cref="PillarResonanceRite.Rows"/>) a cast earns an ember of, or -1. <paramref name="aimedTower"/> = the NPC type of the live pillar the cast aimed at
		/// (-1 = none). Strict rule: the core matches that pillar. Relaxed rule: otherwise a pillar of <paramref name="fallenTowers"/> whose signature the core matches. No world needed
		/// (tools/rite_matrix runs it).
		/// </summary>
		public static int RowFor(int aimedTower, ICollection<int> fallenTowers, CrystalData core, Func<PillarRow, CrystalData, bool> coreOk = null)
		{
			// coreOk: only tools/rite_matrix passes one, because Signatures.Get reads the server config, which exists in the game only.
			coreOk ??= PillarResonanceRite.CoreOk;
			PillarRow aimed = aimedTower < 0 ? null : PillarResonanceRite.RowOfTower(aimedTower);
			if (aimed != null && coreOk(aimed, core))
				return Array.IndexOf(PillarResonanceRite.Rows, aimed);
			for (int i = 0; i < PillarResonanceRite.Rows.Length; i++) {
				PillarRow r = PillarResonanceRite.Rows[i];
				if (fallenTowers.Contains(r.Tower) && coreOk(r, core))
					return i;
			}
			return -1;
		}

		private static void Send(Player caster, int row, Result result)
		{
			if (Main.netMode == NetmodeID.Server) {
				ModPacket p = ArcanaNet.StartEvent(PillarResonanceRite.Rows[0].Kind, SubGrant);
				p.Write((byte)row);
				p.Write((byte)result);
				p.Send(toClient: caster.whoAmI);
			}
			else
				Apply((byte)row, (byte)result); // single player: the caster is this client
		}

		/// <summary>Client / single player. Both fields come from the server, but a bad one is dropped, not trusted.</summary>
		private static void Apply(byte row, byte result)
		{
			if (Main.dedServ || row >= PillarResonanceRite.Rows.Length || result > (byte)Result.Already)
				return;
			Player me = Main.LocalPlayer;
			switch ((Result)result) {
				case Result.Given:
					int type = PillarResonanceRite.Rows[row].Ember();
					if (!me.HasItem(type))
						me.QuickSpawnItem(me.GetSource_Misc("PillarEmber"), type);
					claimed[row] = true;
					global::ArcaneResonance.Content.Codex.PillarSpreadState.Mark(row); // M5 T2: the four-pillar spread reads this
					break;
				case Result.Already:
					claimed[row] = true;
					global::ArcaneResonance.Content.Codex.PillarSpreadState.Mark(row);
					Main.NewText(PillarText.Get("Ember.Already", "This pillar's ember is already in your hands.").Value, Color.Gray);
					break;
				default:
					Main.NewText(PillarText.Get("Ember.NotAimed", "That cast was not aimed at a matching pillar. No ember.").Value, Color.Gray);
					break;
			}
		}
	}

	/// <summary>Server / single player: remembers which pillars died in the running moon event (for the relaxed rule of <see cref="EmberGrant"/>).</summary>
	public sealed class PillarFallenGlobal : GlobalNPC
	{
		public override bool AppliesToEntity(NPC npc, bool lateInstantiation) =>
			npc.type == NPCID.LunarTowerSolar || npc.type == NPCID.LunarTowerVortex || npc.type == NPCID.LunarTowerNebula || npc.type == NPCID.LunarTowerStardust;

		public override void OnKill(NPC npc)
		{
			if (Main.netMode != NetmodeID.MultiplayerClient)
				EmberGrant.MarkFallen(npc.type);
		}
	}
}
