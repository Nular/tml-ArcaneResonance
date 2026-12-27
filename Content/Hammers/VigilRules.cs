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
	// All three slots travel with the weapon. Unknown and unlearned values stay on the item.
	internal readonly record struct Carving(GlyphId Front, GlyphId Back, GlyphId Grip)
	{
		internal static readonly Carving Starter = new(Ignite, Push, None);
		internal GlyphId At(int slot) => slot switch { 0 => Front, 1 => Back, _ => Grip };
		internal Carving Replace(int slot, GlyphId id) => slot switch {
			0 => this with { Front = id }, 1 => this with { Back = id }, _ => this with { Grip = id }
		};
	}

	internal static class VigilRules
	{
		internal const int EchoTicks = 180, GuardTicks = 90, Recovery = 300, DelayTicks = 30;
		internal const float GuardReduction = 0.08f;
		internal static readonly GlyphId[] Faces = { Ignite, Push, Freeze, Soak, Pull, Corrode, Shatter, None };
		internal static readonly GlyphId[] Grips = { Touch, Haste, Heavy, Area, Pause, None };
		internal static readonly int[] Damage = { 20, 32, 52, 76, 112, 160, 220, 300 };

		internal static int Grade(GlyphId id) => id switch {
			Pause => 6, Area => 4, Touch or Haste or Heavy => 2, _ => 1
		};

		internal static bool Fits(GlyphId id, int slot, int tier) => slot is >= 0 and < 3
			&& Array.IndexOf(slot == 2 ? Grips : Faces, id) >= 0 && Grade(id) <= tier;

		internal static bool Knows(Player p, GlyphId id) => id is None or Ignite or Push ||
			(GlyphTable.Get(id) is GlyphDef def && p.Arcane().IsUnlocked(def.ResearchId));

		internal static GlyphId Read(Carving c, int slot, int tier, Player p)
		{
			GlyphId id = c.At(slot);
			return Fits(id, slot, tier) && Knows(p, id) ? id : None;
		}

		// A borrowed or future glyph may remain unchanged without giving its power to the new wielder.
		internal static bool CanWrite(Carving old, Carving next, int tier, Player p)
		{
			for (int i = 0; i < 3; i++) {
				GlyphId id = next.At(i);
				if (id != old.At(i) && (!Fits(id, i, tier) || !Knows(p, id)))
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

		internal static int Body(NPC n) => n.realLife >= 0 && n.realLife < Main.maxNPCs
			&& Main.npc[n.realLife].active ? n.realLife : n.whoAmI;

		internal static int BossCap(NPC n) => n.lifeMax >= SpellBalance.BossBurstMinLife
			? Math.Max(1, (int)(n.lifeMax * SpellBalance.BossBurstShare)) : int.MaxValue;

		internal static float Reach(int tier, GlyphId grip) => (45 + (tier - 1) * 4) * (grip == Area ? 1.15f : 1f);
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
