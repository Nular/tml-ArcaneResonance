using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual.Counters;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.SeaVeil
{
	/// <summary>Texts of this arcanum: Mods.ArcaneResonance.M3ArcanaSeaVeil.* from Localization/*_Mods.ArcaneResonance.M3ArcanaSeaVeil.hjson (F1Text style).</summary>
	public static class SeaText
	{
		public static LocalizedText Get(string key, string fallback) =>
			ModContent.GetInstance<ArcaneResonance>().GetLocalization("M3ArcanaSeaVeil." + key, () => fallback);
	}

	/// <summary>
	/// 海雾帷 counter mark on the Flying Dutchman's cannons. Put on by the server (K4, <see cref="SigilSystem.TryApplyArea"/>); vanilla syncs NPC buffs.
	/// The cannon (492) is immune to every buff but "tag" buffs (NPCID.Sets.ImmuneToRegularBuffs, decompiled NPCID), so the buff is flagged as one.
	/// </summary>
	public sealed class SeaFogDebuff : ModBuff
	{
		public override string LocalizationCategory => "M3ArcanaSeaVeil.Buffs";

		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = true;
			Main.buffNoSave[Type] = true;
			BuffID.Sets.IsATagBuff[Type] = true; // the only kind a pirate cannon takes
		}
	}

	/// <summary>
	/// 海雾帷 (chosen-design 5.2 / 5.4, pirate invasion ward; round3-plan 3.1 T5-b). Everything registers here:
	///   diagram   M1 重岩基座 (read only), 2 per side, 6 chalk marks (round = domain form);
	///   core      <see cref="CoreOk"/>: matches the Flying Dutchman's signature in 2 aspects (水·风 by default); any other core makes a residual ward;
	///   offerings 2 water buckets, 1 雾气药剂 (T2-D's MistDraught), 5 soul of flight;
	///   time/site rain / the surface (above the surface layer); 40 s build;
	///   output    a ward (镇印): waits until the Flying Dutchman (491) shows up within <see cref="RangeTiles"/> tiles in a pirate invasion, then is
	///             active <see cref="EffectTicks"/> ticks;
	///   general   while active, pirate gunners inside the range that stand 15 or more tiles from the nearest player spread their shots
	///             by up to +-4.6 degrees (<see cref="SeaFogProjectiles"/>); cannonballs are left to the counter;
	///   counter   K4 <see cref="SigilSystem.TryApplyArea"/>: the signature is on the Dutchman (491), the cannons (492) in <see cref="AreaTiles"/> tiles get the
	///             debuff, new ones every 10 ticks, for 120 s from the moment the Dutchman is there; K3 <see cref="CounterKit.ProjectileTweak"/> turns every
	///             cannonball (240) that a marked cannon fires by an angle that moves the landing point 3 to 6 tiles to one side at the target's range.
	///
	/// Basis (decompiled tML 1.4.4.9, docs/dev/m3/t5-b.md section 1):
	///   Terraria.NPC.SpawnNPC, invasionType == 3: the Dutchman (491) is only made when invasionSize &lt; invasionSizeStart / 2 (half of the invasion is
	///   done), 1 in 20 per spawn pass, none alive, no solid block in a 40 x 30 tile box above the spot; checked before the pirates. Its first AI tick (aiStyle 93) makes 4 cannons (492) with
	///   NewNPC(GetSpawnSourceForNPCFromNPCAI(), ...). A cannon counts ai[3] to 240, then NewProjectile(GetSpawnSource_ForProjectile(), ..., 240, 30)
	///   aimed at its target player at speed 14 (+ 5 up): the source is the cannon, not the ship.
	/// </summary>
	public sealed class SeaVeilRite : ModSystem
	{
		public const string ArcanumId = "C.M3r.SeaVeil";
		public const int RangeTiles = 80;
		public const int AreaTiles = 100;
		public const int BuildTicks = 40 * 60;
		public const int EffectTicks = 180 * 60;
		public const int CounterTicks = 120 * 60;
		/// <summary>The Flying Dutchman (the signature is on it) and its cannon (the counter is on it).</summary>
		public const int SignatureNpc = NPCID.PirateShip;
		public const int CannonNpc = NPCID.PirateShipCannon;
		public const float MinShiftTiles = 3f, MaxShiftTiles = 6f;
		/// <summary>General effect: spread (radians) of a gunner's shot and the distance to the nearest player from which it applies.</summary>
		public const float FogSpread = 0.08f;
		public const float FogFarTiles = 15f;

		public static readonly Color Mist = new(170, 215, 235);
		public static readonly Color Foam = new(235, 250, 255);

		/// <summary>Random part of the signature (chosen-design 4.6): the second aspect is 风 or 火 in this world.</summary>
		private static readonly int[] Pool = { AspectRegistry.Air, AspectRegistry.Fire };

		private sealed class WindowState
		{
			public bool Asked;
		}

		private static readonly Dictionary<Point, WindowState> windows = new();

		public static int Buff => ModContent.BuffType<SeaFogDebuff>();

		public static Vector2 CoreWorld(WardData w) => new(w.Core.X * 16 + 16f, w.Core.Y * 16 + 16f);

		/// <summary>Floor line under the 2x2 core: where the circle is drawn.</summary>
		public static Vector2 Floor(WardData w) => new(w.Core.X * 16 + 16f, w.Core.Y * 16 + 32f);

		public static bool InRange(WardData w, Vector2 world) => Vector2.DistanceSquared(CoreWorld(w), world) <= RangeTiles * 16f * RangeTiles * 16f;

		public override void OnModLoad()
		{
			ResearchIds.RegisterM2(ArcanumId);
			RiteRecipes.Register(new RiteRecipe {
				Kind = RiteKind.SeaVeil,
				Key = "SeaVeil",
				Research = new[] { ResearchIds.DiagramDomain, ArcanumId },
				Form = RiteForm.Domain,
				PedestalTile = ModContent.TileType<StonePedestalTile>,
				Part = RitePartKind.StonePedestal,
				PedestalItem = ModContent.ItemType<StonePedestalItem>,
				MinPerSide = 2,
				MinChalk = 6,
				NeedsCore = true,
				CoreOk = CoreOk,
				ResidualAllowed = true,
				Output = RiteOutput.Ward,
				Offerings = () => new (int, int)[] { (ItemID.WaterBucket, 2), (ModContent.ItemType<Potions2.MistDraught>(), 1), (ItemID.SoulofFlight, 5) },
				Time = () => Main.raining,
				Site = te => te.Position.Y < (int)Main.worldSurface,
				DurationTicks = BuildTicks,
				Aspect = AspectRegistry.Water,
				Complete = Complete,
			});

			int buff = ModContent.BuffType<SeaFogDebuff>();
			Signatures.Register(SignatureNpc, new Signature(
				new[] { AspectRegistry.Water, AspectRegistry.Air }, RiteForm.Domain, buff, CounterTicks,
				Mod.GetLocalization("M3ArcanaSeaVeil.Ritual.CounterLine", () => "Fog on the water - the guns shoot blind!"), Pool));

			// K3: a marked cannon's ball is turned aside (the rule is keyed by the cannon, which is the projectile's source).
			CounterKit.ProjectileTweak(CannonNpc, buff, ProjectileID.CannonballHostile, 0f, ShiftShot);
			WardSystem.RegisterKind(RiteKind.SeaVeil, OnTrigger, WhileActive, Triggers);

			// Discovery (chosen-design 5.4): scanning the ship or the pirate map reads the fixed aspect (水).
			if (!ResearchData.BossClues.ContainsKey(SignatureNpc))
				ResearchData.AddBossClue(SignatureNpc, AspectRegistry.Water);
			if (!ResearchData.ItemClues.ContainsKey(ItemID.PirateMap))
				ResearchData.AddItemClue(ItemID.PirateMap, SignatureNpc, -1);
			if (!ResearchData.Npcs.ContainsKey(SignatureNpc))
				ResearchData.AddNpcPoints(SignatureNpc, (AspectRegistry.Water, 3), (AspectRegistry.Air, 1));
			if (!ResearchData.Npcs.ContainsKey(CannonNpc))
				ResearchData.AddNpcPoints(CannonNpc, (AspectRegistry.Fire, 2), (AspectRegistry.Earth, 1));
			// The research: hangs on A1's "Ley" note (wind and weather rites).
			ResearchData.RegisterUnlock(A1ResearchIds.NoteLey, ArcanumId);

			Mod.GetLocalization("Ritual.Recipes.SeaVeil.Name", () => "Sea Veil");
			Mod.GetLocalization("Ritual.Recipes.SeaVeil.Success", () => "The fog is drawn. It waits for the Flying Dutchman.");
			Mod.GetLocalization("Research.Names." + ArcanumId.Replace('.', '_'), () => "Arcanum: Sea Veil");
			SeaText.Get("Ritual.Triggered", "The sea veil lifts: fog rolls over the water!");
		}

		public override void ClearWorld() => windows.Clear();

		public override void Unload() => windows.Clear();

		public static bool CoreOk(CrystalData core) =>
			Signatures.Get(SignatureNpc) is Signature sig && Signatures.Match(sig, new SigilData(core, RiteForm.Domain, false)) >= 2;

		private static void Complete(RiteCoreTE te, Player starter, bool residual)
		{
			var ward = new WardData {
				Kind = RiteKind.SeaVeil,
				Core = new Point(te.Position.X, te.Position.Y),
				Band = new Rectangle(te.Position.X - RangeTiles, te.Position.Y - RangeTiles, RangeTiles * 2 + 2, RangeTiles * 2 + 2),
				CoreCrystal = te.Core,
				Form = RiteForm.Domain,
				Residual = residual,
				EffectTicks = EffectTicks,
				Owner = starter?.whoAmI ?? -1,
			};
			if (WardSystem.Add(ward))
				te.Core = default;
			else
				WardSystem.Refuse(starter, RiteKind.SeaVeil);
		}

		/// <summary>Server: the ward waits for the Flying Dutchman inside a pirate invasion (it only comes after half of the invasion is done).</summary>
		private static bool Triggers(WardData w, NPC npc) =>
			Main.invasionType == InvasionID.PirateInvasion && npc.type == SignatureNpc && InRange(w, npc.Center);

		private static void OnTrigger(WardData w, NPC npc)
		{
			windows[w.Core] = new WindowState();
			var text = NetworkText.FromKey("Mods.ArcaneResonance.M3ArcanaSeaVeil.Ritual.Triggered");
			if (Main.netMode == NetmodeID.Server)
				Terraria.Chat.ChatHelper.BroadcastChatMessage(text, Mist);
			else
				Main.NewText(text.ToString(), Mist);
		}

		/// <summary>
		/// Every side, each tick while active. Server only: once, ask for the counter. The window (120 s) starts here, at the Dutchman;
		/// <see cref="SigilSystem.TryApplyArea"/> keeps marking new cannons every 10 ticks until it ends.
		/// </summary>
		private static void WhileActive(WardData w)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			if (!windows.TryGetValue(w.Core, out WindowState st)) {
				st = new WindowState(); // loaded mid-effect, or the trigger ran before a reload
				windows[w.Core] = st;
			}
			if (st.Asked)
				return;
			foreach (NPC npc in Main.ActiveNPCs) {
				if (npc.type != SignatureNpc || !InRange(w, npc.Center))
					continue;
				st.Asked = true;
				SigilSystem.TryApplyArea(SignatureNpc, CoreWorld(w), AreaTiles * 16f, new[] { CannonNpc }, w.AsSigil, w.Owner, CounterSource.Ward);
				break;
			}
		}

		/// <summary>The active sea veil ward whose range holds this point, or false.</summary>
		public static bool InActiveFog(Vector2 world)
		{
			foreach (WardData w in WardSystem.All)
				if (w.Kind == RiteKind.SeaVeil && w.ActiveTicks > 0 && InRange(w, world))
					return true;
			return false;
		}

		/// <summary>
		/// K3 tweak. The cannon aims at the nearest player (TargetClosest) at speed 14: turning the velocity by atan(offset / range) moves the
		/// landing point by that offset at the target's range, to the left or right of the line.
		/// shortcut: ignores the arc (the ball falls 0.18 per tick after 16 ticks) and the 5 px/tick lift, so the real offset is about 3 to 6 tiles
		/// only for flat shots; upgrade if the hand test shows balls that still hit.
		/// </summary>
		private static void ShiftShot(Projectile p)
		{
			float best = float.MaxValue;
			foreach (Player pl in Main.ActivePlayers) {
				if (pl.dead)
					continue;
				float d = pl.Distance(p.Center);
				if (d < best)
					best = d;
			}
			float range = Math.Max(best == float.MaxValue ? 400f : best, 160f);
			float offset = Main.rand.NextFloat(MinShiftTiles, MaxShiftTiles) * 16f;
			float angle = MathF.Atan(offset / range) * (Main.rand.NextBool() ? 1f : -1f);
			p.velocity = p.velocity.RotatedBy(angle);
		}
	}

	/// <summary>
	/// The fog (general effect): server / single player, in OnSpawn before the spawn is sent. A hostile projectile fired by a pirate invader
	/// (NPCID.Sets.BelongsToInvasionPirate: deckhand, corsair, deadeye, crossbower, captain, the ship; the cannons are not in the set) that stands inside
	/// an active ward's range, 15 or more tiles from every player, is turned by a random angle within +-<see cref="SeaVeilRite.FogSpread"/>.
	/// Cannonballs of the cannons are the counter's business and are not touched here.
	/// </summary>
	public sealed class SeaFogProjectiles : GlobalProjectile
	{
		public override void OnSpawn(Projectile projectile, IEntitySource source)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient || !projectile.hostile || source is not EntitySource_Parent { Entity: NPC npc }
				|| !NPCID.Sets.BelongsToInvasionPirate[npc.type] || !SeaVeilRite.InActiveFog(npc.Center))
				return;
			float near = float.MaxValue;
			foreach (Player pl in Main.ActivePlayers)
				if (!pl.dead)
					near = Math.Min(near, pl.Distance(npc.Center));
			if (near < SeaVeilRite.FogFarTiles * 16f)
				return;
			projectile.velocity = projectile.velocity.RotatedBy(Main.rand.NextFloat(-SeaVeilRite.FogSpread, SeaVeilRite.FogSpread));
		}
	}
}
