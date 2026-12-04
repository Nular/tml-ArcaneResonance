using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Save;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Content.Ritual
{
	/// <summary>
	/// One ward (镇印, chosen-design 4.2 / 4.7): left in the world by a rite, triggers once when a boss (or an event) reaches it.
	/// It keeps the rite core's crystal, the form and the residual flag, so the trigger can ask for a counter through
	/// <see cref="SigilSystem.TryApplyCounter"/> like a sigil (plan.md 2.2 #14 / #15).
	/// </summary>
	public struct WardData
	{
		public RiteKind Kind;
		/// <summary>Rite core top-left tile.</summary>
		public Point Core;
		/// <summary>Area in tiles that triggers the ward.</summary>
		public Rectangle Band;
		public CrystalData CoreCrystal;
		public RiteForm Form;
		public bool Residual;
		/// <summary>How long the effect lasts once triggered.</summary>
		public int EffectTicks;
		/// <summary>Player slot of the builder at build time (may be offline later).</summary>
		public int Owner;
		/// <summary>0 = waiting; > 0 = triggered, ticks of effect left; the ward is removed when it reaches 0 again.</summary>
		public int ActiveTicks;

		public SigilData AsSigil => new(CoreCrystal, Form, Residual);

		public Rectangle BandWorld => new(Band.X * 16, Band.Y * 16, Band.Width * 16, Band.Height * 16);
	}

	/// <summary>
	/// Ward list, server authoritative; saved as c.wards v1 and sent with WorldData, so a player who joins later sees them.
	/// A recipe with Output = Ward calls <see cref="Add"/> from its Complete. Behaviour per kind is registered from OnModLoad:
	///   WardSystem.RegisterKind(RiteKind.AbyssNail, trigger: (ward, boss) => ..., whileActive: (ward, tick) => ...);
	/// The default trigger is "a boss NPC's centre inside the band".
	/// shortcut: R0a ships the list, save, sync and trigger loop. R1 (镇渊钉) writes the first kind, its effects and its art.
	/// </summary>
	public sealed class WardSystem : ModSystem
	{
		public const int SaveVersion = 1;
		public const int MaxWards = 32;

		public sealed class KindDef
		{
			/// <summary>Server: should this NPC trigger the ward? Default: any boss inside the band.</summary>
			public Func<WardData, NPC, bool> Triggers;
			/// <summary>Server: called once when triggered (apply the counter here).</summary>
			public Action<WardData, NPC> OnTrigger;
			/// <summary>Every side: each tick while active (band effects on NPCs and players).</summary>
			public Action<WardData> WhileActive;
			/// <summary>Server (M5): checked each tick while the ward is active; true = the event it belongs to is over, so the ward is taken away now, not when its effect time ends.</summary>
			public Func<WardData, bool> IsOver;
		}

		private static readonly List<WardData> wards = new();
		private static readonly Dictionary<RiteKind, KindDef> kinds = new();

		public static IReadOnlyList<WardData> All => wards;

		/// <param name="isOver">M5: optional "the event is over" test (server, each tick while active). Without it the ward lasts its EffectTicks, as before.</param>
		public static void RegisterKind(RiteKind kind, Action<WardData, NPC> onTrigger, Action<WardData> whileActive = null, Func<WardData, NPC, bool> triggers = null,
			Func<WardData, bool> isOver = null)
		{
			if (kinds.ContainsKey(kind))
				throw new InvalidOperationException($"Ward kind {kind} registered twice.");
			kinds[kind] = new KindDef { OnTrigger = onTrigger, WhileActive = whileActive, Triggers = triggers, IsOver = isOver };
		}

		/// <summary>Server / single player: a rite left a ward. False when the world already has the maximum.</summary>
		public static bool Add(WardData ward)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient || wards.Count >= MaxWards)
				return false;
			ward.ActiveTicks = 0;
			wards.Add(ward);
			Sync();
			return true;
		}

		public override void OnModLoad() =>
			Mod.GetLocalization("Ritual.Rite.WardFull", () => "The world already holds as many wards as it can bear. The offerings are given back and the core stays in the heart.");

		/// <summary>
		/// M5 T6 (t5a S2): <see cref="Add"/> said no (the world holds <see cref="MaxWards"/>). Give the starter the offerings back and say why; the core stays in the heart
		/// (each rite leaves <c>te.Core</c> alone when <see cref="Add"/> fails). Server / single player.
		/// </summary>
		public static void Refuse(Player starter, RiteKind kind)
		{
			if (starter == null || !starter.active)
				return;
			RiteDiagram.Refund(starter, RiteRecipes.Get(kind), 1f);
			var text = Terraria.Localization.NetworkText.FromKey("Mods.ArcaneResonance.Ritual.Rite.WardFull");
			var color = new Color(255, 190, 120);
			if (Main.netMode == NetmodeID.Server)
				Terraria.Chat.ChatHelper.SendChatMessageToClient(text, color, starter.whoAmI);
			else
				Main.NewText(text.ToString(), color);
		}

		public override void Unload()
		{
			wards.Clear();
			kinds.Clear();
		}

		public override void ClearWorld() => wards.Clear();

		public override void PostUpdateWorld()
		{
			// Server / single player.
			bool changed = false;
			for (int i = wards.Count - 1; i >= 0; i--) {
				WardData w = wards[i];
				kinds.TryGetValue(w.Kind, out KindDef def);
				if (w.ActiveTicks > 0) {
					if (--w.ActiveTicks <= 0 || def?.IsOver?.Invoke(w) == true) {
						wards.RemoveAt(i); // a ward triggers once, then fades (or goes with its event, M5)
						changed = true;
						continue;
					}
					wards[i] = w;
					continue;
				}
				Rectangle band = w.BandWorld;
				foreach (NPC npc in Main.ActiveNPCs) {
					bool hit = def?.Triggers != null ? def.Triggers(w, npc) : Common.BossFight.Counts(npc) && band.Contains(npc.Center.ToPoint());
					if (!hit)
						continue;
					w.ActiveTicks = Math.Max(1, w.EffectTicks);
					wards[i] = w;
					def?.OnTrigger?.Invoke(w, npc);
					changed = true;
					break;
				}
			}
			if (changed)
				Sync();
		}

		public override void PostUpdateEverything()
		{
			// Every side: band effects of active wards.
			foreach (WardData w in wards)
				if (w.ActiveTicks > 0 && kinds.TryGetValue(w.Kind, out KindDef def))
					def.WhileActive?.Invoke(w);
		}

		private static void Sync()
		{
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);
		}

		public override void SaveWorldData(TagCompound tag)
		{
			if (wards.Count == 0)
				return;
			ArcaneSave.Write(tag, "c.wards", SaveVersion, t => {
				t["list"] = wards.Where(w => w.ActiveTicks == 0).Select(w => new TagCompound {
					["kind"] = (byte)w.Kind,
					["cx"] = w.Core.X,
					["cy"] = w.Core.Y,
					["bx"] = w.Band.X,
					["by"] = w.Band.Y,
					["bw"] = w.Band.Width,
					["bh"] = w.Band.Height,
					["crystal"] = w.CoreCrystal.Save(),
					["form"] = (byte)w.Form,
					["residual"] = w.Residual,
					["effect"] = w.EffectTicks,
					["owner"] = w.Owner,
				}).ToList();
			});
		}

		public override void LoadWorldData(TagCompound tag)
		{
			ArcaneSave.Read(tag, "c.wards", SaveVersion, t => {
				foreach (TagCompound e in t.GetList<TagCompound>("list")) {
					if (wards.Count >= MaxWards)
						break;
					var kind = (RiteKind)e.GetByte("kind");
					if (!RiteRecipes.IsKnown(kind))
						continue; // a ward of a rite that no longer exists
					wards.Add(new WardData {
						Kind = kind,
						Core = new Point(e.GetInt("cx"), e.GetInt("cy")),
						Band = new Rectangle(e.GetInt("bx"), e.GetInt("by"), Math.Clamp(e.GetInt("bw"), 1, 1000), Math.Clamp(e.GetInt("bh"), 1, 200)),
						CoreCrystal = CrystalData.Load(e.GetCompound("crystal")),
						Form = (RiteForm)Math.Min(e.GetByte("form"), (byte)RiteForm.Summon),
						Residual = e.GetBool("residual"),
						EffectTicks = Math.Clamp(e.GetInt("effect"), 0, 60 * 60 * 5),
						Owner = e.GetInt("owner"),
					});
				}
			});
		}

		public override void NetSend(BinaryWriter writer)
		{
			writer.Write((byte)wards.Count);
			foreach (WardData w in wards) {
				writer.Write((byte)w.Kind);
				writer.Write((short)w.Core.X);
				writer.Write((short)w.Core.Y);
				writer.Write((short)w.Band.X);
				writer.Write((short)w.Band.Y);
				writer.Write((short)w.Band.Width);
				writer.Write((short)w.Band.Height);
				w.CoreCrystal.Write(writer);
				writer.Write((byte)w.Form);
				writer.Write(w.Residual);
				writer.Write(w.EffectTicks);
				writer.Write((short)w.Owner); // -1 = nobody; a byte turned it into 255 on the client (M2-9)
				writer.Write(w.ActiveTicks);
			}
		}

		public override void NetReceive(BinaryReader reader)
		{
			wards.Clear();
			int n = Math.Min((int)reader.ReadByte(), MaxWards);
			for (int i = 0; i < n; i++) {
				wards.Add(new WardData {
					Kind = (RiteKind)reader.ReadByte(),
					Core = new Point(reader.ReadInt16(), reader.ReadInt16()),
					Band = new Rectangle(reader.ReadInt16(), reader.ReadInt16(), reader.ReadInt16(), reader.ReadInt16()),
					CoreCrystal = CrystalData.Read(reader),
					Form = (RiteForm)Math.Min(reader.ReadByte(), (byte)RiteForm.Summon),
					Residual = reader.ReadBoolean(),
					EffectTicks = reader.ReadInt32(),
					Owner = reader.ReadInt16(),
					ActiveTicks = reader.ReadInt32(),
				});
			}
		}
	}
}
