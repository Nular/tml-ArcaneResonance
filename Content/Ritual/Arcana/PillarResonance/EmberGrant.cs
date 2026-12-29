using System;
using System.Collections.Generic;
using System.IO;
using ArcaneResonance.Common.Data;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.PillarResonance
{
	/// <summary>One matching summon cast earns one ember, even from a residual sigil or an already-countered pillar.
	/// The server chooses the pillar. The caster receives the item. Players may give their embers to each other.</summary>
	public sealed class EmberGrant : ModSystem
	{
		public const byte SubGrant = 1;
		private const byte SubPillars = 2;

		// WorldData syncs historical downedTower* flags, not which pillars stand in this event.
		// Mirror four bits for the spread and item hints. Server decisions always read the live vanilla flags.
		private static byte mirrored;
		internal static byte LiveMask => Main.netMode == NetmodeID.MultiplayerClient ? mirrored :
			!NPC.LunarApocalypseIsUp ? (byte)0 : (byte)(
				(NPC.TowerActiveSolar ? 1 : 0) | (NPC.TowerActiveVortex ? 2 : 0) |
				(NPC.TowerActiveNebula ? 4 : 0) | (NPC.TowerActiveStardust ? 8 : 0));

		internal static bool Standing(int row) => (LiveMask & (1 << row)) != 0;

		public override void OnModLoad()
		{
			ArcanaNet.RegisterEvent(RiteKind.PillarSolar, SubGrant, (r, _) => Apply(Main.LocalPlayer, r.ReadByte(), r.ReadBoolean()));
			ArcanaNet.RegisterEvent(RiteKind.PillarSolar, SubPillars, (r, _) => NetReceive(r));
			SigilSystem.PillarCastSeen += Consider;
		}

		public override void Unload() => SigilSystem.PillarCastSeen -= Consider;
		public override void ClearWorld() => mirrored = 0;
		public override void NetSend(BinaryWriter writer) => writer.Write(LiveMask);
		public override void NetReceive(BinaryReader reader) => mirrored = reader.ReadByte();

		public override void PostUpdateWorld()
		{
			if (Main.netMode != NetmodeID.Server || mirrored == LiveMask)
				return;
			mirrored = LiveMask;
			ModPacket packet = ArcanaNet.StartEvent(RiteKind.PillarSolar, SubPillars);
			NetSend(packet);
			packet.Send();
		}

		internal static string Report(Player player)
		{
			var parts = new List<string>();
			for (int i = 0; i < PillarResonanceRite.Rows.Length; i++) {
				PillarRow row = PillarResonanceRite.Rows[i];
				string state = LiveMask == 0 ? "不在场" : Standing(i) ? "仍在场" : "已倒下";
				parts.Add($"{Lang.GetNPCNameValue(row.Tower)}{state}，余烬 ×{player.CountItem(row.Ember(), int.MaxValue)}");
			}
			return string.Join("；", parts);
		}

		// Runs on the server or in single player, once per use, before SigilSystem tries to reduce the shield.
		private static void Consider(Player caster, SigilData sigil)
		{
			if (sigil.Form != RiteForm.Summon || LiveMask == 0)
				return;
			NPC tower = SigilSystem.NearestPillar(caster, SigilSystem.CastAim);
			var fallen = new List<int>(3);
			for (int i = 0; i < PillarResonanceRite.Rows.Length; i++)
				if (!Standing(i))
					fallen.Add(PillarResonanceRite.Rows[i].Tower);
			int row = RowFor(tower?.type ?? -1, fallen, sigil.Core, caster: caster);
			if (row < 0 && !Array.Exists(PillarResonanceRite.Rows, r => PillarResonanceRite.CoreOk(r, sigil.Core)))
				return; // A non-matching general summon cast was not meant for a pillar.
			if (Main.netMode == NetmodeID.Server) {
				ModPacket packet = ArcanaNet.StartEvent(RiteKind.PillarSolar, SubGrant);
				packet.Write((byte)Math.Max(0, row));
				packet.Write(row < 0);
				packet.Send(toClient: caster.whoAmI);
			}
			else
				Apply(caster, row, row < 0);
		}

		/// <summary>Prefer a matching live target. For a core covering multiple fallen pillars,
		/// fill a missing colour first. A full set still earns a spare for another player.</summary>
		public static int RowFor(int aimedTower, ICollection<int> fallenTowers, CrystalData core,
			Func<PillarRow, CrystalData, bool> coreOk = null, Player caster = null)
		{
			coreOk ??= PillarResonanceRite.CoreOk;
			PillarRow aimed = aimedTower < 0 ? null : PillarResonanceRite.RowOfTower(aimedTower);
			if (aimed != null && coreOk(aimed, core))
				return Array.IndexOf(PillarResonanceRite.Rows, aimed);
			int spare = -1;
			for (int i = 0; i < PillarResonanceRite.Rows.Length; i++) {
				PillarRow row = PillarResonanceRite.Rows[i];
				if (!fallenTowers.Contains(row.Tower) || !coreOk(row, core))
					continue;
				if (caster == null || caster.CountItem(row.Ember(), 1) == 0)
					return i;
				if (spare < 0)
					spare = i;
			}
			return spare;
		}

		private static void Apply(Player player, int row, bool missed)
		{
			if (missed) {
				if (!Main.dedServ)
					Main.NewText(PillarText.Get("Ember.NotAimed", "No matching pillar in range. No ember.").Value, Color.Gray);
				return;
			}
			if ((uint)row < PillarResonanceRite.Rows.Length)
				player.QuickSpawnItem(player.GetSource_Misc("PillarEmber"), PillarResonanceRite.Rows[row].Ember());
		}
	}
}
