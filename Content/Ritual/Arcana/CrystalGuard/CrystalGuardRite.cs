using System;
using System.Collections.Generic;
using System.IO;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual.Arcana.VeinChain;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent.Events;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.CrystalGuard
{
	/// <summary>Texts of this arcanum: Mods.ArcaneResonance.M3ArcanaCrystalGuard.* from Localization/*_Mods.ArcaneResonance.M3ArcanaCrystalGuard.hjson (F1Text style).</summary>
	public static class GuardText
	{
		public static LocalizedText Get(string key, string fallback) =>
			ModContent.GetInstance<ArcaneResonance>().GetLocalization("M3ArcanaCrystalGuard." + key, () => fallback);
	}

	/// <summary>守晶叠阵 counter mark on the Eternia Crystal. Put on by the server (K4, <see cref="SigilSystem.TryApplyArea"/>); vanilla syncs NPC buffs.</summary>
	public sealed class CrystalGuardDebuff : ModBuff
	{
		public override string LocalizationCategory => "M3ArcanaCrystalGuard.Buffs";

		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = false; // a boon for the crystal: no red frame, and no debuff clearing
			Main.buffNoSave[Type] = true;
			BuffID.Sets.IsATagBuff[Type] = true;
		}
	}

	/// <summary>
	/// 守晶叠阵 (chosen-design 5.2 / 5.4, Old One's Army ward; round3-plan 3.1 T5-b). Everything registers here:
	///   diagram   锁链桩 (<see cref="ChainStakeTile"/>, the seal form's pedestal, read only), 2 per side, 8 chalk marks (double ring);
	///   core      <see cref="CoreOk"/>: matches the Eternia Crystal's signature in 2 aspects (律·土 by default); any other core makes a residual ward;
	///   offerings 1 护卫药剂 (T2-D's GuardDraught), 100 stone blocks;
	///   time/site any time / an Eternia Crystal stand (TileID.ElderCrystalStand, vanilla, no event needed) within <see cref="StandTiles"/> tiles of the core
	///             (<see cref="StandNear"/>); no stand, a residual ward; 50 s build;
	///   output    a ward: waits until the Old One's Army starts with the crystal (548) inside <see cref="RangeTiles"/> tiles, then is active <see cref="EffectTicks"/>;
	///   general   a crystal wall on the Eternia Crystal: it takes the first <see cref="WallShare"/> of the crystal's maximum life in damage for the ward;
	///   counter   K4 <see cref="SigilSystem.TryApplyArea"/> puts the debuff on the crystal (the signature is on 548); while it is on and the first wave
	///             (NPC.waveNumber == 1) runs, every hit on the crystal does half damage (<see cref="CrystalGuardNpc"/>).
	///
	/// Basis (decompiled tML 1.4.4.9, docs/dev/m3/t5-b.md section 1):
	///   The crystal (548) is friendly = true and is hurt in two places only: NPC.GetHurtByOtherNPCs / BeHurtByOtherNPC (a hostile NPC's body touches it,
	///   including the kobold that blows itself up) and Projectile.Damage (a hostile projectile, branch "hostile &amp;&amp; friendly NPC &amp;&amp; !dontTakeDamageFromHostiles").
	///   Both call NPC.GetIncomingStrikeModifiers, which ends with NPCLoader.ModifyIncomingHit, and then HitModifiers.ToHitInfo, which runs the
	///   ModifyHitInfo event. So a GlobalNPC.ModifyIncomingHit on 548 sees every hit. Both run on the server / single player (netMode != 1).
	///   DD2Event.StartInvasion sets NPC.waveNumber = 1; the wave counts up in DD2Event.CheckProgress. SummonCrystalDirect starts the invasion and then makes the crystal.
	/// </summary>
	public sealed class CrystalGuardRite : ModSystem
	{
		public const string ArcanumId = "C.M3r.CrystalGuard";
		public const int RangeTiles = 80;
		public const int StandTiles = 30;
		public const int AreaTiles = 60;
		public const int BuildTicks = 50 * 60;
		public const int EffectTicks = 600 * 60;
		/// <summary>Counter window. The first wave ends it too; 5 minutes is far more than the first wave takes.</summary>
		public const int CounterTicks = 300 * 60;
		public const float WallShare = 0.15f;
		/// <summary>The counter's damage factor on the crystal during the first wave.</summary>
		public const float FirstWaveFactor = 0.5f;
		public const int SignatureNpc = NPCID.DD2EterniaCrystal;
		/// <summary>ArcanaNet.Event subtype: the wall took a hit (payload: core x, core y, percent left).</summary>
		public const byte EventWall = 1;

		public static readonly Color Crystal = new(190, 140, 255);
		public static readonly Color Stone = new(215, 205, 175);

		/// <summary>Random part of the signature (chosen-design 4.6): the second aspect is 土 or 水 in this world.</summary>
		private static readonly int[] Pool = { AspectRegistry.Earth, AspectRegistry.Water };

		private sealed class WardState
		{
			public bool Asked;
			public int Wall;
			public int WallMax;
		}

		private static readonly Dictionary<Point, WardState> states = new();

		public static int Buff => ModContent.BuffType<CrystalGuardDebuff>();

		public static Vector2 CoreWorld(WardData w) => new(w.Core.X * 16 + 16f, w.Core.Y * 16 + 16f);

		public static Vector2 Floor(WardData w) => new(w.Core.X * 16 + 16f, w.Core.Y * 16 + 32f);

		public static bool InRange(WardData w, Vector2 world) => Vector2.DistanceSquared(CoreWorld(w), world) <= RangeTiles * 16f * RangeTiles * 16f;

		public override void OnModLoad()
		{
			ResearchIds.RegisterM2(ArcanumId);
			RiteRecipes.Register(new RiteRecipe {
				Kind = RiteKind.CrystalGuard,
				Key = "CrystalGuard",
				Research = new[] { R4aResearchIds.DiagramSeal, ArcanumId },
				Form = RiteForm.Seal,
				PedestalTile = ModContent.TileType<ChainStakeTile>,
				Part = RitePartKind.ChainStake,
				PedestalItem = ModContent.ItemType<ChainStakeItem>,
				MinPerSide = 2,
				MinChalk = 8,
				NeedsCore = true,
				CoreOk = CoreOk,
				ResidualAllowed = true,
				Output = RiteOutput.Ward,
				Offerings = () => new (int, int)[] { (ModContent.ItemType<Potions2.GuardDraught>(), 1), (ItemID.StoneBlock, 100) },
				Time = () => true,
				Site = te => StandNear(te.Position.X, te.Position.Y, StandTiles),
				DurationTicks = BuildTicks,
				Aspect = AspectRegistry.Order,
				Complete = Complete,
			});

			Signatures.Register(SignatureNpc, new Signature(
				new[] { AspectRegistry.Order, AspectRegistry.Earth }, RiteForm.Seal, ModContent.BuffType<CrystalGuardDebuff>(), CounterTicks,
				GuardText.Get("Ritual.CounterLine", "Stone upon stone - the crystal stands!"), Pool));
			WardSystem.RegisterKind(RiteKind.CrystalGuard, OnTrigger, WhileActive, Triggers);
			ArcanaNet.RegisterEvent(RiteKind.CrystalGuard, EventWall, (r, from) => {
				var core = new Point(r.ReadInt16(), r.ReadInt16());
				CrystalGuardFx.OnWallEvent(core, r.ReadByte());
			});

			// Discovery (chosen-design 5.4): scanning the crystal, or its item, reads the fixed aspect (律).
			if (!ResearchData.BossClues.ContainsKey(SignatureNpc))
				ResearchData.AddBossClue(SignatureNpc, AspectRegistry.Order);
			if (!ResearchData.ItemClues.ContainsKey(ItemID.DD2ElderCrystal))
				ResearchData.AddItemClue(ItemID.DD2ElderCrystal, SignatureNpc, -1);
			if (!ResearchData.Npcs.ContainsKey(SignatureNpc))
				ResearchData.AddNpcPoints(SignatureNpc, (AspectRegistry.Order, 3), (AspectRegistry.Earth, 1));
			// The research: hangs on A1's "Second Circles" note, which also opens the seal diagram this rite is drawn with.
			ResearchData.RegisterUnlock(A1ResearchIds.NoteCircles, ArcanumId);

			Mod.GetLocalization("Ritual.Recipes.CrystalGuard.Name", () => "Crystal Guard");
			Mod.GetLocalization("Ritual.Recipes.CrystalGuard.Success", () => "The rings close. The ward waits beside the crystal stand.");
			Mod.GetLocalization("Research.Names." + ArcanumId.Replace('.', '_'), () => "Arcanum: Crystal Guard");
			GuardText.Get("Ritual.Triggered", "The wards stack round the crystal: it will not fall in the first wave!");
		}

		public override void ClearWorld() => states.Clear();

		public override void Unload() => states.Clear();

		public static bool CoreOk(CrystalData core) =>
			Signatures.Get(SignatureNpc) is Signature sig && Signatures.Match(sig, new SigilData(core, RiteForm.Seal, false)) >= 2;

		/// <summary>
		/// True when a tile of the Eternia Crystal stand (vanilla ElderCrystalStand, 466) lies within range tiles of the core's tile (a circle).
		/// The stand is an ordinary tile, so this needs no event running and works the same on every side.
		/// </summary>
		public static bool StandNear(int cx, int cy, int range, out Point stand)
		{
			stand = default;
			long best = long.MaxValue;
			for (int x = cx - range; x <= cx + range; x++) {
				for (int y = cy - range; y <= cy + range; y++) {
					long d = (long)(x - cx) * (x - cx) + (long)(y - cy) * (y - cy);
					if (d > (long)range * range || d >= best || !WorldGen.InWorld(x, y, 1))
						continue;
					Tile t = Main.tile[x, y];
					if (t.HasTile && t.TileType == TileID.ElderCrystalStand) {
						best = d;
						stand = new Point(x, y);
					}
				}
			}
			return best != long.MaxValue;
		}

		public static bool StandNear(int cx, int cy, int range) => StandNear(cx, cy, range, out _);

		private static void Complete(RiteCoreTE te, Player starter, bool residual)
		{
			var ward = new WardData {
				Kind = RiteKind.CrystalGuard,
				Core = new Point(te.Position.X, te.Position.Y),
				Band = new Rectangle(te.Position.X - RangeTiles, te.Position.Y - RangeTiles, RangeTiles * 2 + 2, RangeTiles * 2 + 2),
				CoreCrystal = te.Core,
				Form = RiteForm.Seal,
				Residual = residual,
				EffectTicks = EffectTicks,
				Owner = starter?.whoAmI ?? -1,
			};
			if (WardSystem.Add(ward))
				te.Core = default;
			else
				WardSystem.Refuse(starter, RiteKind.CrystalGuard);
		}

		/// <summary>Server: the ward waits for the Old One's Army to start with the crystal inside the band. The crystal exists only while the event runs.</summary>
		private static bool Triggers(WardData w, NPC npc) =>
			DD2Event.Ongoing && npc.type == SignatureNpc && InRange(w, npc.Center);

		private static void OnTrigger(WardData w, NPC npc)
		{
			int wall = Math.Max(1, (int)(npc.lifeMax * WallShare));
			states[w.Core] = new WardState { Wall = wall, WallMax = wall };
			SendWall(w.Core, 100);
			var text = NetworkText.FromKey("Mods.ArcaneResonance.M3ArcanaCrystalGuard.Ritual.Triggered");
			if (Main.netMode == NetmodeID.Server)
				Terraria.Chat.ChatHelper.BroadcastChatMessage(text, Crystal);
			else
				Main.NewText(text.ToString(), Crystal);
		}

		/// <summary>Server: once, ask for the counter (the crystal is the one NPC of the area).</summary>
		private static void WhileActive(WardData w)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			if (!states.TryGetValue(w.Core, out WardState st))
				return; // woken before a reload: the wall is gone, and so is the event
			if (st.Asked)
				return;
			foreach (NPC npc in Main.ActiveNPCs) {
				if (npc.type != SignatureNpc || !InRange(w, npc.Center))
					continue;
				st.Asked = true;
				SigilSystem.TryApplyArea(SignatureNpc, npc.Center, AreaTiles * 16f, new[] { SignatureNpc }, w.AsSigil, w.Owner, CounterSource.Ward);
				break;
			}
		}

		/// <summary>
		/// Server / single player: takes up to the wall's rest from this hit (the hit still deals at least 1) and tells the clients how much is left.
		/// Returns the damage that was taken off.
		/// </summary>
		internal static int Absorb(NPC crystal, ref NPC.HitInfo info)
		{
			foreach (WardData w in WardSystem.All) {
				if (w.Kind != RiteKind.CrystalGuard || w.ActiveTicks <= 0 || !InRange(w, crystal.Center) || !states.TryGetValue(w.Core, out WardState st) || st.Wall <= 0)
					continue;
				int taken = Math.Min(st.Wall, Math.Max(0, info.Damage - 1));
				if (taken <= 0)
					return 0;
				info.Damage -= taken;
				st.Wall -= taken;
				SendWall(w.Core, (int)Math.Round(100f * st.Wall / st.WallMax));
				return taken;
			}
			return 0;
		}

		/// <summary>Server: the wall's percent left, to every client (single player calls the same handler).</summary>
		private static void SendWall(Point core, int percent)
		{
			if (Main.netMode == NetmodeID.Server) {
				ModPacket p = ArcanaNet.StartEvent(RiteKind.CrystalGuard, EventWall);
				p.Write((short)core.X);
				p.Write((short)core.Y);
				p.Write((byte)Math.Clamp(percent, 0, 100));
				p.Send();
			}
			else if (Main.netMode == NetmodeID.SinglePlayer)
				CrystalGuardFx.OnWallEvent(core, (byte)Math.Clamp(percent, 0, 100));
		}

		/// <summary>The wall's rest in whole percent for the server's own state (debugger status), -1 when this ward has none.</summary>
		public static int WallPercent(Point core) =>
			states.TryGetValue(core, out WardState st) && st.WallMax > 0 ? (int)Math.Round(100f * st.Wall / st.WallMax) : -1;
	}

	/// <summary>
	/// The Eternia Crystal's side of 守晶叠阵. Runs where a hit is worked out (the server / single player; a client only applies the result it is sent):
	///   counter  the debuff is on and the first wave runs: FinalDamage x <see cref="CrystalGuardRite.FirstWaveFactor"/>;
	///   wall     the active ward's wall takes what is left of the hit (HitModifiers.ModifyHitInfo, after defence and the counter).
	/// Nothing is written to ai[] or to the crystal's life.
	/// </summary>
	public sealed class CrystalGuardNpc : GlobalNPC
	{
		public override bool AppliesToEntity(NPC entity, bool lateInstantiation) => entity.type == CrystalGuardRite.SignatureNpc;

		public override void ModifyIncomingHit(NPC npc, ref NPC.HitModifiers modifiers)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			if (npc.HasBuff(CrystalGuardRite.Buff) && NPC.waveNumber == 1)
				modifiers.FinalDamage *= CrystalGuardRite.FirstWaveFactor;
			NPC crystal = npc;
			modifiers.ModifyHitInfo += (ref NPC.HitInfo info) => CrystalGuardRite.Absorb(crystal, ref info);
		}
	}
}
