using System;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Mana;
using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Visitors.Curator;
using ArcaneResonance.Content.Visitors.Moth;
using ArcaneResonance.Content.Visitors.Ray;
using ArcaneResonance.Content.World.DiscordTide;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Visitors
{
	/// <summary>One reusable pair of lamps. The offering names the guest, independently of any crystal in the core.</summary>
	public sealed class CallingRites : ModSystem
	{
		internal const int Seconds = 6, PoolRange = 12;

		public override void OnModLoad()
		{
			RiteParts.RegisterPart(ModContent.TileType<CallingLampTile>, RitePartKind.CallingLamp, topRowOnly: true);
			Register<TwinbloomMoth>(RiteKind.CallMoth, () => BiomeHerbs.Get("Smokedew").Herb.Type, AspectRegistry.Life);
			Register<StarwellRay>(RiteKind.CallRay, ModContent.ItemType<ManaBloomSeeds>, AspectRegistry.Water);
			Register<MisboundCurator>(RiteKind.CallCurator, ModContent.ItemType<OffKeyShard>, AspectRegistry.Order);
		}

		private static void Register<T>(RiteKind kind, Func<int> offering, int aspect) where T : ModNPC
		{
			RiteRecipes.Register(new RiteRecipe {
				Kind = kind,
				Key = kind.ToString(),
				Research = Array.Empty<string>(),
				Form = RiteForm.Summon,
				Part = RitePartKind.CallingLamp,
				PedestalTile = ModContent.TileType<CallingLampTile>,
				PedestalItem = ModContent.ItemType<CallingLampItem>,
				MinPerSide = 1,
				MinChalk = 4,
				Output = RiteOutput.Effect,
				Offerings = () => new[] { (offering(), 1) },
				Time = () => true,
				Site = te => AtSite(kind, te),
				ExtraBlock = _ => Available(kind, ModContent.NPCType<T>()),
				DurationTicks = Seconds * 60,
				Aspect = aspect,
				TryComplete = (te, p, _) => Call(te, p, kind, ModContent.NPCType<T>()),
			});
		}

		internal static RiteKind? Offering(Item item) => item?.ModItem switch {
			BiomeHerbItem { Name: "Smokedew" } => RiteKind.CallMoth,
			ManaBloomSeeds => RiteKind.CallRay,
			OffKeyShard => RiteKind.CallCurator,
			_ => null,
		};

		internal static bool AfterMachine => NPC.downedMechBoss1 || NPC.downedMechBoss2 || NPC.downedMechBoss3;

		// At preview and on the last tick, look at live tile entities. An empty pool still reflects the sky.
		internal static bool AtSite(RiteKind kind, RiteCoreTE te)
		{
			if (kind != RiteKind.CallRay)
				return true;
			foreach (TileEntity entity in TileEntity.ByID.Values)
				if (entity is ManaPoolTE pool && Vector2.DistanceSquared(te.Center, pool.Center) <= PoolRange * 16 * PoolRange * 16)
					return true;
			return false;
		}

		internal static RiteBlock Available(RiteKind kind, int npcType)
		{
			if (kind == RiteKind.CallCurator && !AfterMachine)
				return RiteBlock.StageLocked;
			return NPC.AnyNPCs(npcType) ? RiteBlock.VisitorPresent : RiteBlock.None;
		}

		internal static RiteResult Call(RiteCoreTE te, Player starter, RiteKind kind, int type)
		{
			// A second altar can finish first. Refusal leaves the offering with the paid-rite refund path.
			if (Main.netMode == NetmodeID.MultiplayerClient || starter == null || !starter.active || starter.dead ||
				Available(kind, type) != RiteBlock.None || !AtSite(kind, te) || RiteDiagram.BossOrEventNear(te.Center))
				return RiteResult.Refused;

			Vector2 door = te.Center - Vector2.UnitY * 14 * 16;
			int slot = NPC.NewNPC(new EntitySource_Misc("ArcaneResonance:CallingLamp"),
				(int)door.X, Math.Max(160, (int)door.Y), type, Target: starter.whoAmI);
			return (uint)slot < Main.maxNPCs ? RiteResult.Success : RiteResult.Refused;
		}
	}
}
