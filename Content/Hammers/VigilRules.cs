using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using static ArcaneResonance.Common.Casting.GlyphId;

namespace ArcaneResonance.Content.Hammers
{
	// Keep the first three bytes in their v1 order. Never interpret a missing slot as Bolt (id 0).
	internal readonly record struct Carving(GlyphId Front, GlyphId Back, GlyphId Grip,
		GlyphId FrontForm = None, GlyphId BackForm = None, GlyphId FrontMod = None, GlyphId BackMod = None)
	{
		internal const int Slots = 7;
		internal static readonly Carving Starter = new(Ignite, Push, None);
		internal static int Form(int side) => 3 + side;
		internal static int Mod(int side) => 5 + side;
		internal Carving Swap() => new(Back, Front, Grip, BackForm, FrontForm, BackMod, FrontMod);
		internal GlyphId At(int slot) => slot switch {
			0 => Front, 1 => Back, 2 => Grip, 3 => FrontForm, 4 => BackForm, 5 => FrontMod, 6 => BackMod,
			_ => throw new ArgumentOutOfRangeException(nameof(slot))
		};
		internal Carving Replace(int slot, GlyphId id) => slot switch {
			0 => this with { Front = id }, 1 => this with { Back = id }, 2 => this with { Grip = id },
			3 => this with { FrontForm = id }, 4 => this with { BackForm = id },
			5 => this with { FrontMod = id }, 6 => this with { BackMod = id },
			_ => throw new ArgumentOutOfRangeException(nameof(slot))
		};
	}

	internal static class VigilRules
	{
		internal const int EchoLimit = 3, ChargeTicks = 18;
		internal static int MaxCharge(int tier) => tier >= 6 ? 3 : tier >= 3 ? 2 : 1;
		internal static float Spread(int charge, int echoes) => 1 + 0.15f * charge + 0.05f * echoes;
		internal static float Force(int charge, int echoes) => 1 + 0.38f * charge + 0.12f * echoes;
		internal static int GuardTime(int charge, int echoes) => GuardTicks + charge * 18 + Math.Max(0, echoes - 1) * 12;
		internal static int GuardRange(GlyphId grip, int charge, int echoes) =>
			(grip == Area ? 144 : 96) + charge * 32 + Math.Max(0, echoes - 1) * 16;

		internal const int EchoTicks = 180, GuardTicks = 90, Recovery = 300, DelayTicks = 30, FieldTicks = 180;

		// A physical hit beats a delayed brand, or a throw plus its one follow-up.
		// Share of the form attack a body still takes after the head has struck it: the reward for standing close.
		internal const float Overlap = 0.6f;
		internal static float ContactPower(int tier) => tier >= 3 ? 1.25f : tier == 2 ? 1.12f : 1f;
		internal static float ThrowRange(int tier) => 16 * (32 + 5 * (tier - 3));
		internal static float ThrowSpeed(int tier) => 24 + 3 * (tier - 3);
		internal static float ShapeScale(GlyphId form, GlyphId mod) => (form == Touch ? 2.05f : 1f) * (mod == Area ? 1.25f : 1f);
		internal const float GuardReduction = 0.08f;
		internal static readonly GlyphId[] Faces = { Ignite, Push, Freeze, Soak, Pull, Corrode, Shatter, None };
		internal static readonly GlyphId[] Grips = { Touch, Haste, Heavy, Etch, Area, Pause, None };
		internal static readonly GlyphId[] Forms = { Bolt, Touch, Strike, Foot, Orbit, None };
		internal static readonly GlyphId[] Mods = { Seek, Split, Area, Delay, Trigger, None };
		internal static readonly int[] Damage = { 20, 32, 52, 76, 112, 160, 220, 300 };

		internal static GlyphId[] Choices(int slot) => slot switch {
			0 or 1 => Faces, 2 => Grips, 3 or 4 => Forms, 5 or 6 => Mods, _ => Array.Empty<GlyphId>()
		};

		internal static int Grade(GlyphId id, int slot = 2) => id switch {
			Touch when slot is 3 or 4 => 4,
			Bolt or Seek or Split => 3, Strike or Trigger => 5, Orbit => 7,
			Pause => 6, Area => 4, Touch or Haste or Heavy or Etch or Foot or Delay => 2, _ => 1
		};

		internal static bool Fits(GlyphId id, int slot, int tier) =>
			Array.IndexOf(Choices(slot), id) >= 0 && Grade(id, slot) <= tier;

		internal static bool Matches(GlyphId form, GlyphId mod) => mod switch {
			None => true,
			Area => form is Touch or Bolt or Strike or Foot or Orbit,
			Seek or Split or Trigger => form == Bolt,
			Delay => form == Foot,
			_ => false
		};

		internal static bool Knows(Player p, GlyphId id) => id is None or Ignite or Push or Bolt ||
			(GlyphTable.Get(id) is GlyphDef def && p.Arcane().IsUnlocked(def.ResearchId)
				&& (id != Trigger || Knows(p, Strike)));

		internal static GlyphId Read(Carving c, int slot, int tier, Player p)
		{
			GlyphId id = c.At(slot);
			if (!Fits(id, slot, tier) || !Knows(p, id))
				return None;
			if (slot is 5 or 6 && !Matches(Read(c, slot - 2, tier, p), id))
				return None;
			return id;
		}

		// A borrowed or future glyph may remain unchanged without giving its power to the new wielder.
		internal static bool CanWrite(Carving old, Carving next, int tier, Player p)
		{
			for (int i = 0; i < Carving.Slots; i++) {
				GlyphId id = next.At(i);
				if (id != old.At(i) && (!Fits(id, i, tier) || !Knows(p, id)))
					return false;
			}
			for (int side = 0; side < 2; side++) {
				int form = Carving.Form(side), mod = Carving.Mod(side);
				if (old.At(form) == next.At(form) && old.At(mod) == next.At(mod))
					continue;
				if (next.At(mod) != None && Read(next, mod, tier, p) == None)
					return false;
			}
			return true;
		}

		internal static int Round(float n) => (int)MathF.Floor(n + 0.5f);
		internal static float Weight(GlyphId grip) => grip == Haste ? 0.9f : grip == Heavy ? 1.25f : 1f;

		internal static int Duration(bool slam, GlyphId grip, float speed) =>
			Round((slam ? 54 : 36) * Weight(grip) / Math.Clamp(speed, 0.25f, 1.5f));

		internal static int Power(int damage, bool slam, GlyphId grip) =>
			Math.Max(1, Round(damage * Weight(grip) * (slam ? 1.4f : 1f)));

		internal static int ContactDamage(int damage, int tier, bool slam, GlyphId grip) =>
			Round(Power(damage, slam, grip) * ContactPower(tier));

		internal static int Body(NPC n) => n.realLife >= 0 && n.realLife < Main.maxNPCs
			&& Main.npc[n.realLife].active ? n.realLife : n.whoAmI;

		internal static int BossCap(NPC n) => n.lifeMax >= SpellBalance.BossBurstMinLife
			? Math.Max(1, (int)(n.lifeMax * SpellBalance.BossBurstShare)) : int.MaxValue;

		internal static float Reach(int tier, GlyphId grip) => (65 + (tier - 1) * 5) * (grip == Area ? 1.15f : 1f);
		internal static bool Behind(Vector2 origin, int facing, Vector2 other, int radius) =>
			(other.X - origin.X) * facing <= 0 && Vector2.DistanceSquared(origin, other) <= radius * radius;

		internal static int OpenTier()
		{
			if (NPC.downedMoonlord) return 8;
			if (NPC.downedGolemBoss) return 7;
			if (NPC.downedPlantBoss) return 6;
			if (NPC.downedMechBossAny) return 5;
			if (Main.hardMode) return 4;
			if (NPC.downedBoss3) return 3;
			return SpellBalance.PreHardmodeTier ? 2 : 1;
		}

		internal readonly record struct Cost(int Type, int Count, int Alternative = 0)
		{
			internal bool Matches(int type) => type == Type || (Alternative != 0 && type == Alternative);
		}

		// Bills always have disjoint materials. One row is the entire price, including when skipping tiers.
		internal static readonly Cost[][] Prices = {
			Array.Empty<Cost>(),
			new Cost[] { new(ItemID.GoldBar, 4, ItemID.PlatinumBar), new(ItemID.FallenStar, 1) },
			new Cost[] { new(ItemID.Bone, 20), new(ItemID.IronBar, 4, ItemID.LeadBar) },
			new Cost[] { new(ItemID.CobaltBar, 8, ItemID.PalladiumBar) },
			new Cost[] { new(ItemID.HallowedBar, 6) },
			new Cost[] { new(ItemID.Bone, 12), new(ItemID.HallowedBar, 4) },
			new Cost[] { new(ItemID.BeetleHusk, 2), new(ItemID.HallowedBar, 4) },
			new Cost[] { new(ItemID.LunarBar, 4) }
		};

		internal static int Held(Item[] bag, Cost cost)
		{
			int n = 0;
			for (int i = 0; i < Math.Min(50, bag.Length); i++)
				if (bag[i] is { IsAir: false } item && cost.Matches(item.type))
					n += item.stack;
			return n;
		}

		internal static bool Pay(Item[] bag, int current, int target, int open, List<int> changed)
		{
			if (target <= current || target > open || target > Prices.Length || current < 1)
				return false;
			var price = Prices[target - 1];
			foreach (Cost c in price)
				if (Held(bag, c) < c.Count)
					return false;
			foreach (Cost c in price) {
				int left = c.Count;
				for (int i = 0; i < Math.Min(50, bag.Length) && left > 0; i++) {
					if (bag[i] is not { IsAir: false } item || !c.Matches(item.type))
						continue;
					int take = Math.Min(item.stack, left);
					item.stack -= take;
					if (item.stack <= 0)
						item.TurnToAir();
					changed.Add(i);
					left -= take;
				}
			}
			return true;
		}
	}
}
