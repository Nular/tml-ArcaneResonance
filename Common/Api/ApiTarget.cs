using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Common.Api
{
	/// <summary>
	/// Where <see cref="ArcaneApi"/> asks "does this exist / is it free" and puts a validated registration. <see cref="LiveTarget"/> is the mod's real tables;
	/// <see cref="RecordingTarget"/> (debugger self-test) only remembers what it was given.
	/// </summary>
	internal abstract class ApiTarget
	{
		public abstract bool WindowOpen { get; }

		/// <summary>The line shown over a boss when a registered counter lands: one generic line, a caller cannot bring its own (no localization key to pass).</summary>
		public abstract LocalizedText CounterLine { get; }

		public virtual bool ValidItem(int type) => type > 0 && type < ItemLoader.ItemCount;

		public virtual bool ValidTile(int type) => type >= 0 && type < TileLoader.TileCount;

		public virtual bool ValidNpc(int type) => type > 0 && type < NPCLoader.NPCCount;

		public virtual bool ValidBuff(int type) => type > 0 && type < BuffLoader.BuffCount;

		public abstract bool HasItemAspects(int type);

		public abstract bool HasTileAspects(int type);

		public abstract bool HasNpcAspects(int type);

		public abstract bool HasSignature(int npc);

		public abstract bool BuffIsCounter(int buff);

		public abstract bool HasBossClue(int npc);

		public abstract void AddItemAspects(int type, (int aspect, int amount)[] points);

		public abstract void AddTileAspects(int type, (int aspect, int amount)[] points);

		public abstract void AddNpcAspects(int type, (int aspect, int amount)[] points);

		public abstract void AddSignature(int npc, Signature sig);

		public abstract void AddBossClue(int npc, int aspect);
	}

	/// <summary>The real thing: writes the tables the rest of the mod reads.</summary>
	internal sealed class LiveTarget : ApiTarget
	{
		public static readonly LiveTarget Instance = new();

		public override bool WindowOpen => ArcaneApi.WindowOpen;

		public override LocalizedText CounterLine => ModContent.GetInstance<ArcaneResonance>().GetLocalization("Api.CounterLine", () => "The counter takes hold.");

		public override bool HasItemAspects(int type) => AspectSystem.GetItemAspects(type) != null;

		public override bool HasTileAspects(int type) => ResearchData.Tiles.ContainsKey(type);

		public override bool HasNpcAspects(int type) => ResearchData.Npcs.ContainsKey(type);

		public override bool HasSignature(int npc) => Signatures.Has(npc);

		public override bool BuffIsCounter(int buff)
		{
			foreach (KeyValuePair<int, Signature> kv in Signatures.Registered)
				if (kv.Value.CounterBuff == buff)
					return true;
			return false;
		}

		public override bool HasBossClue(int npc) => ResearchData.BossClues.ContainsKey(npc);

		public override void AddItemAspects(int type, (int aspect, int amount)[] points) => AspectSystem.SetItemAspects(type, points);

		public override void AddTileAspects(int type, (int aspect, int amount)[] points) => ResearchData.Tiles[type] = points;

		public override void AddNpcAspects(int type, (int aspect, int amount)[] points) => ResearchData.AddNpcPoints(type, points);

		public override void AddSignature(int npc, Signature sig) => Signatures.Register(npc, sig);

		public override void AddBossClue(int npc, int aspect) => ResearchData.AddBossClue(npc, aspect);
	}

	/// <summary>Remembers registrations instead of writing them (debugger self-test). Reads the real id ranges of the running game.</summary>
	internal sealed class RecordingTarget : ApiTarget
	{
		private readonly bool open;

		public readonly Dictionary<int, (int aspect, int amount)[]> Items = new(), Tiles = new(), Npcs = new();
		public readonly Dictionary<int, Signature> SignatureOf = new();
		public readonly Dictionary<int, int> Clues = new();

		public RecordingTarget(bool windowOpen) => open = windowOpen;

		public override bool WindowOpen => open;

		public override LocalizedText CounterLine => null;

		public override bool HasItemAspects(int type) => Items.ContainsKey(type);

		public override bool HasTileAspects(int type) => Tiles.ContainsKey(type);

		public override bool HasNpcAspects(int type) => Npcs.ContainsKey(type);

		public override bool HasSignature(int npc) => SignatureOf.ContainsKey(npc);

		public override bool BuffIsCounter(int buff)
		{
			foreach (Signature s in SignatureOf.Values)
				if (s.CounterBuff == buff)
					return true;
			return false;
		}

		public override bool HasBossClue(int npc) => Clues.ContainsKey(npc);

		public override void AddItemAspects(int type, (int aspect, int amount)[] points) => Items[type] = points;

		public override void AddTileAspects(int type, (int aspect, int amount)[] points) => Tiles[type] = points;

		public override void AddNpcAspects(int type, (int aspect, int amount)[] points) => Npcs[type] = points;

		public override void AddSignature(int npc, Signature sig) => SignatureOf[npc] = sig;

		public override void AddBossClue(int npc, int aspect) => Clues[npc] = aspect;
	}
}
