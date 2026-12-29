using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Net;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Common.Save;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Common.Players
{
	/// <summary>
	/// Per-player data shared by all lines (personal progress, chosen-design 10.2).
	/// Research ids are mirrored to the server (for server-side gating such as starting a rite); nothing else is synced.
	/// Group-specific data goes into the group's own ModPlayer, not here.
	/// </summary>
	public sealed class ArcanePlayer : ModPlayer
	{
		public const string SaveKey = "core.player";
		public const int SaveVersion = 1;
		private const int MaxIdLength = 64, MaxIds = 512;

		/// <summary>魔素点 (research currency), per aspect.</summary>
		public AspectList AspectPoints { get; } = new();

		/// <summary>Things already scanned with the prism, e.g. "Tile/Torches".</summary>
		public HashSet<string> Scanned { get; } = new();

		/// <summary>
		/// M3 S4 (design 3.3 "发现"): aspect names the player has synthesized or otherwise obtained, for the codex
		/// synthesis tree page. Personal save data, not synced (design 3.3: "不联机同步").
		/// </summary>
		public HashSet<string> DiscoveredAspects { get; } = new();

		/// <summary>Marks an aspect discovered by id. Returns false when it already was.</summary>
		public bool DiscoverAspect(int aspectId) => DiscoveredAspects.Add(AspectRegistry.Get(aspectId).Name);

		public bool HasDiscovered(int aspectId) => aspectId >= 0 && aspectId < AspectRegistry.Count && DiscoveredAspects.Contains(AspectRegistry.Get(aspectId).Name);

		private readonly HashSet<string> unlocked = new();
		private int researchRevision, sentRevision;

		/// <summary>Finished research ids (see <see cref="Research.ResearchIds"/>).</summary>
		public IReadOnlyCollection<string> Unlocked => unlocked;

		public bool IsUnlocked(string id) => unlocked.Contains(id);

		/// <summary>Local player only. Returns false when already unlocked. Mirrors the change to the server.</summary>
		public bool Unlock(string id)
		{
			if (string.IsNullOrEmpty(id) || id.Length > MaxIdLength || !unlocked.Add(id))
				return false;
			researchRevision++;
			return true;
		}

		public override void Initialize()
		{
			AspectPoints.Clear();
			Scanned.Clear();
			unlocked.Clear();
			DiscoveredAspects.Clear();
			researchRevision = sentRevision = 0;
		}

		public override void SaveData(TagCompound tag)
		{
			ArcaneSave.Write(tag, SaveKey, SaveVersion, t => {
				t["points"] = AspectPoints.Save();
				t["research"] = unlocked.ToList();
				t["scanned"] = Scanned.ToList();
				// M3 S4: new and optional, so SaveVersion does not need to change; GetList reads an older save as empty.
				t["discovered"] = DiscoveredAspects.ToList();
			});
		}

		public override void LoadData(TagCompound tag)
		{
			// legacyRoot: M1-0 wrote the fields straight into the player tag.
			ArcaneSave.Read(tag, SaveKey, SaveVersion, t => {
				AspectPoints.Load(t.GetList<TagCompound>("points"));
				unlocked.UnionWith(t.GetList<string>("research"));
				Content.Ritual.Arcana.GenericArcana.BasicsNote.RestoreKnown(this);
				// Touch moved from Forms to the first note. Already learned notes cannot be taken again.
				if (IsUnlocked(ResearchIds.NoteGlyphsFirst))
					Unlock(ResearchIds.GlyphTouch);
				// Etch and Detonate joined the deep note later, for the same reason.
				if (IsUnlocked(Content.Research.A1ResearchIds.NoteGlyphsDeep)) {
					Unlock(Casting.GlyphResearchIds.Etch);
					Unlock(Casting.GlyphResearchIds.Detonate);
				}
				Scanned.UnionWith(t.GetList<string>("scanned"));
				DiscoveredAspects.UnionWith(t.GetList<string>("discovered"));
			}, legacyRoot: true);
		}

		public override void OnEnterWorld()
		{
			// Ask the server for the aura cells around us (the grid is server authoritative).
			if (Main.netMode == NetmodeID.MultiplayerClient)
				AuraSystem.RequestRegionAround(Player.Center);
		}

		// ---------- research mirror to the server ----------

		public override void SyncPlayer(int toWho, int fromWho, bool newPlayer)
		{
			// Only the owning client sends; the server only needs its own copy.
			if (Main.netMode == NetmodeID.MultiplayerClient && Player.whoAmI == Main.myPlayer)
				SendResearch();
		}

		public override void CopyClientState(ModPlayer targetCopy) => ((ArcanePlayer)targetCopy).sentRevision = researchRevision;

		public override void SendClientChanges(ModPlayer clientPlayer)
		{
			if (((ArcanePlayer)clientPlayer).sentRevision != researchRevision)
				SendResearch();
		}

		private void SendResearch()
		{
			ModPacket p = ArcaneNet.Start(ArcaneMessageType.PlayerResearch);
			p.Write((byte)Player.whoAmI);
			string[] ids = unlocked.Take(MaxIds).ToArray();
			p.Write((ushort)ids.Length);
			foreach (string id in ids)
				p.Write(id);
			p.Send();
		}

		internal static void HandleResearch(BinaryReader r, int from)
		{
			int who = r.ReadByte();
			int n = Math.Min((int)r.ReadUInt16(), MaxIds);
			var ids = new List<string>(n);
			for (int i = 0; i < n; i++) {
				string id = r.ReadString();
				if (id.Length <= MaxIdLength)
					ids.Add(id);
			}
			if (who != from) // a client may only report itself
				return;
			ArcanePlayer ap = Main.player[who].Arcane();
			ap.unlocked.Clear();
			ap.unlocked.UnionWith(ids);
		}
	}

	public static class ArcanePlayerExtensions
	{
		public static ArcanePlayer Arcane(this Player player) => player.GetModPlayer<ArcanePlayer>();
	}

	internal sealed class ArcanePlayerNet : ModSystem
	{
		public override void OnModLoad() =>
			ArcaneNet.Register(ArcaneMessageType.PlayerResearch, NetReceiver.Server, ArcanePlayer.HandleResearch);
	}
}
