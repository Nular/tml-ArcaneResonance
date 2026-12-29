using ArcaneResonance.Common.Data;
using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Ritual.Arcana.VeinChain;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.CrimsonTide
{
	/// <summary>朱月潮汐 counter mark on blood moon monsters. Put on by the server; vanilla syncs NPC buffs.</summary>
	public sealed class CrimsonTideDebuff : ModBuff
	{
		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = true;
			Main.buffNoSave[Type] = true;
		}
	}

	/// <summary>
	/// 朱月潮汐 (chosen-design 5.2 / 5.4, blood moon ward; plan.md 5 batch 2). Everything registers here (plan.md 2.1):
	///   diagram   重岩基座 (M1 domain pedestal) at least 2 per side, 6 chalk marks (round diagram);
	///   core      must match the blood moon signature (2+ aspects, rolled per world); any other core makes a residual ward;
	///   offerings blood water x2, zombie arm x1, common soul seal x1 (B1);
	///   time/site night / surface; 40 s build;
	///   output    a ward: waits at the core until a blood moon monster comes within 80 tiles, then is active 180 s;
	///   general   players within 20 tiles of the core: blood moon spawn rate +50% (only during a blood moon);
	///   counter   the first Blood Zombie within 80 tiles asks SigilSystem.TryApplyCounter (Ward); when it lands, every
	///             blood moon monster within 80 tiles is marked for the rest of the counter and walks / flies to the ring
	///             12 tiles around the core instead of to the houses (<see cref="CrimsonTideGlobalNPC"/>).
	/// Signature: registered on the Blood Zombie only (one type, so the per-world roll is one roll for the whole event).
	/// </summary>
	public sealed class CrimsonTideRite : ModSystem
	{
		public const string ArcanumId = "C.M2r.CrimsonTide";
		public const int RangeTiles = 80;
		public const int RingTiles = 12;
		public const int AreaTiles = 20;
		public const int EffectTicks = 180 * 60;
		public const int CounterTicks = 25 * 60;
		public const float SpawnRateBonus = 0.5f;
		/// <summary>The NPC the signature lives on and the counter is asked for.</summary>
		public const int SignatureNpc = NPCID.BloodZombie;
		private const int SpreadEvery = 20;
		private const int MaxMarked = 40;

		public static readonly Color Blood = new(220, 40, 60);
		public static readonly Color Pale = new(255, 170, 160);

		/// <summary>Server: per ward (by core), whether the counter was asked for, and when its window ends.</summary>
		private sealed class WindowState
		{
			public bool Asked;
			public uint End;
		}

		private static readonly Dictionary<Point, WindowState> windows = new();

		public static int Buff => ModContent.BuffType<CrimsonTideDebuff>();

		public static Vector2 CoreWorld(WardData w) => new(w.Core.X * 16 + 16f, w.Core.Y * 16 + 16f);

		/// <summary>Floor line under the 2x2 core: where the circle is drawn and the ring is measured from.</summary>
		public static Vector2 Floor(WardData w) => new(w.Core.X * 16 + 16f, w.Core.Y * 16 + 32f);

		public static bool CoreOk(CrystalData core) => ArcanaAspects.HasBase(core, AspectRegistry.Life);

		public override void OnModLoad()
		{
			ResearchIds.RegisterM2(ArcanumId);
			RiteRecipes.Register(new RiteRecipe {
				Kind = RiteKind.CrimsonTide,
				Key = "CrimsonTide",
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
				Offerings = () => new (int, int)[] { (ModContent.ItemType<BloodWater>(), 2), (ItemID.ZombieArm, 1), (ModContent.ItemType<SoulSealCommon>(), 1) },
				Time = () => !Main.dayTime,
				Site = te => te.Position.Y < Main.worldSurface,
				DurationTicks = 40 * 60,
				Aspect = AspectRegistry.Life,
				TryComplete = Complete,
			});
			Signatures.Register(SignatureNpc, new Signature(
				new[] { AspectRegistry.Life, AspectRegistry.Chaos }, RiteForm.Domain, ModContent.BuffType<CrimsonTideDebuff>(), CounterTicks,
				Mod.GetLocalization("Ritual.CrimsonTide.CounterLine", () => "The tide of blood turns - to the circle!"),
				new[] { AspectRegistry.Chaos, AspectRegistry.Void, AspectRegistry.Water, AspectRegistry.Fire }));
			WardSystem.RegisterKind(RiteKind.CrimsonTide, OnTrigger, WhileActive, Triggers);
			Mod.GetLocalization("Ritual.Recipes.CrimsonTide.Name", () => "Crimson Tide");
			Mod.GetLocalization("Ritual.Recipes.CrimsonTide.Success", () => "The crimson circle is drawn. It waits for the blood moon.");
			Mod.GetLocalization("Ritual.CrimsonTide.Triggered", () => "The crimson circle wakes: the blood moon's tide gathers here!");
		}

		public override void ClearWorld() => windows.Clear();

		public override void Unload() => windows.Clear();

		private static RiteResult Complete(RiteCoreTE te, Player starter, bool residual)
		{
			var ward = new WardData {
				Kind = RiteKind.CrimsonTide,
				Core = new Point(te.Position.X, te.Position.Y),
				Band = new Rectangle(te.Position.X - RangeTiles, te.Position.Y - RangeTiles, RangeTiles * 2 + 2, RangeTiles * 2 + 2),
				CoreCrystal = te.Core,
				Form = RiteForm.Domain,
				Residual = residual,
				EffectTicks = EffectTicks,
				Owner = starter?.whoAmI ?? -1,
			};
			return WardSystem.TryPlace(te, ward);
		}

		/// <summary>Blood moon monsters the tide pulls: hostile, not a boss, not a critter, not a worm segment.</summary>
		public static bool IsTideMonster(NPC npc) =>
			npc.active && !npc.friendly && !npc.townNPC && !npc.boss && !npc.CountsAsACritter && npc.lifeMax > 5
			&& npc.realLife < 0 && !npc.dontTakeDamage && npc.aiStyle != NPCAIStyleID.Worm;

		public static bool InRange(WardData w, Vector2 world) => Vector2.DistanceSquared(CoreWorld(w), world) <= RangeTiles * 16f * RangeTiles * 16f;

		/// <summary>Server: the ward waits for the blood moon and a monster within range.</summary>
		private static bool Triggers(WardData w, NPC npc) => Main.bloodMoon && IsTideMonster(npc) && InRange(w, npc.Center);

		private static void OnTrigger(WardData w, NPC npc)
		{
			windows[w.Core] = new WindowState();
			var text = NetworkText.FromKey("Mods.ArcaneResonance.Ritual.CrimsonTide.Triggered");
			if (Main.netMode == NetmodeID.Server)
				Terraria.Chat.ChatHelper.BroadcastChatMessage(text, Pale);
			else
				Main.NewText(text.ToString(), Pale);
		}

		/// <summary>
		/// Every side, each tick while active. Server only: ask for the counter once (first Blood Zombie in range),
		/// then mark the other monsters in range every 20 ticks for what is left of the counter.
		/// </summary>
		private static void WhileActive(WardData w)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			if (!windows.TryGetValue(w.Core, out WindowState st)) {
				st = new WindowState(); // loaded mid-effect or the trigger ran before a reload
				windows[w.Core] = st;
			}
			uint now = Main.GameUpdateCount;
			if (!st.Asked) {
				foreach (NPC npc in Main.ActiveNPCs) {
					if (npc.type != SignatureNpc || !InRange(w, npc.Center))
						continue;
					st.Asked = true;
					if (SigilSystem.TryApplyCounter(npc, w.AsSigil, w.Owner, CounterSource.Ward)) {
						int idx = npc.FindBuffIndex(Buff);
						st.End = now + (uint)(idx >= 0 ? npc.buffTime[idx] : 0);
					}
					break;
				}
			}
			if (st.End <= now || now % SpreadEvery != 0 || !Main.bloodMoon)
				return;
			int left = (int)(st.End - now);
			int marked = 0;
			foreach (NPC npc in Main.ActiveNPCs) {
				if (!IsTideMonster(npc) || !InRange(w, npc.Center))
					continue;
				if (npc.HasBuff(Buff)) {
					marked++;
					continue;
				}
				if (marked >= MaxMarked)
					break;
				npc.AddBuff(Buff, left); // the server's AddBuff syncs the NPC's buffs
				marked++;
			}
		}

		/// <summary>The nearest active 朱月潮汐 ward whose range holds this point, or false.</summary>
		public static bool TryActiveWard(Vector2 world, out WardData ward)
		{
			float best = float.MaxValue;
			ward = default;
			bool found = false;
			foreach (WardData w in WardSystem.All) {
				if (w.Kind != RiteKind.CrimsonTide || w.ActiveTicks <= 0)
					continue;
				float d = Vector2.DistanceSquared(CoreWorld(w), world);
				if (d < best && d <= RangeTiles * 16f * RangeTiles * 16f) {
					best = d;
					ward = w;
					found = true;
				}
			}
			return found;
		}
	}

	/// <summary>
	/// The tide (counter) and the faster spawns (general effect). Checked against the 1.4.4.9 NPC AI (decompiled):
	///   blood moon monsters are ordinary fighters (aiStyle 3, Blood Zombie), floaters (Drippler) and others; each tick they
	///   call TargetClosest and steer to the closest player, and a fighter that is blocked by a closed door tries to open it.
	///   Vanilla has no "go to this point" state to set, so nothing in ai[] is written: after vanilla's AI (PostAI, every
	///   side, from synced positions and buffs) a marked monster farther than the ring from the core gets its velocity
	///   pulled toward the core (walkers only horizontally, at most their own speed or 3 px/tick), so it walks to the circle
	///   and away from the doors. Inside the ring nothing changes: it fights whoever stands there (the farm).
	///   Spawn rate: GlobalNPC.EditSpawnRate runs per player on the server; a lower spawnRate is more spawns.
	/// </summary>
	public sealed class CrimsonTideGlobalNPC : GlobalNPC
	{
		public override void PostAI(NPC npc)
		{
			if (!npc.HasBuff(CrimsonTideRite.Buff) || !CrimsonTideRite.IsTideMonster(npc))
				return;
			if (!CrimsonTideRite.TryActiveWard(npc.Center, out WardData w))
				return;
			Vector2 to = CrimsonTideRite.Floor(w) - npc.Center;
			float ring = CrimsonTideRite.RingTiles * 16f;
			if (to.LengthSquared() <= ring * ring)
				return;
			if (npc.noGravity) {
				float speed = Math.Clamp(npc.velocity.Length(), 2f, 5f);
				npc.velocity = Vector2.Lerp(npc.velocity, to.SafeNormalize(Vector2.Zero) * speed, 0.08f);
			}
			else {
				int dir = Math.Sign(to.X);
				if (dir == 0 || Math.Abs(to.X) < ring * 0.5f)
					return;
				float speed = Math.Clamp(Math.Abs(npc.velocity.X), 1.2f, 3f);
				npc.velocity.X = MathHelper.Lerp(npc.velocity.X, dir * speed, 0.25f);
				npc.direction = dir; // vanilla turns the sprite from direction on its next tick
			}
		}

		public override void EditSpawnRate(Player player, ref int spawnRate, ref int maxSpawns)
		{
			if (!Main.bloodMoon)
				return;
			float area = CrimsonTideRite.AreaTiles * 16f;
			foreach (WardData w in WardSystem.All) {
				if (w.Kind != RiteKind.CrimsonTide || w.ActiveTicks <= 0)
					continue;
				if (Vector2.DistanceSquared(CrimsonTideRite.CoreWorld(w), player.Center) <= area * area) {
					spawnRate = Math.Max(1, (int)(spawnRate / (1f + CrimsonTideRite.SpawnRateBonus)));
					return;
				}
			}
		}
	}
}
