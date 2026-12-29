using System;
using System.IO;
using System.Linq;
using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Arcana.CrystalGuard;
using ArcaneResonance.Content.Ritual.Arcana.Frost;
using ArcaneResonance.Content.Ritual.Arcana.Martian;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

internal static partial class FirstStepsRegression
{
	private static void TimedWards(Action<string, bool> check)
	{
		var old = (Main.netMode, Main.dedServ, Main.npc, Main.snowMoon, Main.invasionType);
		var system = new WardSystem();
		var anchor = new Point16(100, 100);
		try {
			Main.netMode = NetmodeID.SinglePlayer;
			Main.dedServ = true;
			Main.npc = Enumerable.Repeat(new NPC(), Main.maxNPCs + 1).ToArray();
			Main.npc[0] = new NPC { active = true, lifeMax = 100, type = NPCID.Zombie, Center = new Vector2(1616, 1616) };
			foreach (var (kind, rite, duration, opening, remaining) in new (RiteKind, ModSystem, int, int, Func<WardData, int>)[] {
				(RiteKind.CrystalGuard, new CrystalGuardRite(), CrystalGuardRite.EffectTicks, 0, null),
				(RiteKind.FrostHearth, new FrostHearthRite(), FrostHearthRite.EffectTicks, FrostHearthRite.WarmTicks, FrostHearthRite.WarmLeft),
				(RiteKind.MagnetChaosWard, new MagnetChaosRite(), MagnetChaosRite.EffectTicks, MagnetChaosRite.GeneralTicks, MagnetChaosRite.GeneralLeft),
			}) {
				if (!RiteRecipes.IsKnown(kind)) {
					typeof(ModType).GetProperty("Mod").SetValue(rite, ModContent.GetInstance<global::ArcaneResonance.ArcaneResonance>());
					rite.OnModLoad();
				}

				system.ClearWorld();
				Main.netMode = NetmodeID.SinglePlayer;
				Main.snowMoon = kind == RiteKind.FrostHearth;
				Main.invasionType = kind == RiteKind.MagnetChaosWard ? InvasionID.MartianMadness : 0;
				void Place()
				{
					var te = new RiteCoreTE { Position = anchor, Core = new(0, 1, 80, 3) };
					RiteRecipes.Get(kind).TryComplete(te, null, false);
				}

				Place();
				var tag = new TagCompound();
				system.SaveWorldData(tag);
				system.ClearWorld();
				system.LoadWorldData(tag);
				WardData Here() => WardSystem.All.Single();
				check(kind + " 提前布阵再进世界，仍保留完整 " + duration / 3600 + " 分钟", Here().EffectTicks == duration &&
					Here().ActiveTicks == 0 && !Here().CoreCrystal.IsEmpty && Here().Owner == -1 && (remaining == null || remaining(Here()) == 0));
				if (remaining == null)
					continue;

				system.PostUpdateWorld();
				check(kind + " 敌人唤醒时才开始计时", Here().ActiveTicks == duration && remaining(Here()) == opening);
				for (int i = 0; i < opening - 2; i++)
					system.PostUpdateWorld();

				void Join()
				{
					using var packet = new MemoryStream();
					system.NetSend(new BinaryWriter(packet));
					system.ClearWorld();
					Main.netMode = NetmodeID.MultiplayerClient;
					packet.Position = 0;
					system.NetReceive(new BinaryReader(packet));
				}

				Join();
				bool two = remaining(Here()) == 2;
				system.PostUpdateEverything();
				bool one = remaining(Here()) == 1;
				system.PostUpdateEverything();
				check(kind + " 中途加入只剩两刻，普通效果退去后仍能等待共鸣",
					two && one && remaining(Here()) == 0 && Here().ActiveTicks == duration - opening);

				Main.netMode = NetmodeID.SinglePlayer;
				Join();
				check(kind + " 重连不续时", remaining(Here()) == 0);
				Main.netMode = NetmodeID.SinglePlayer;
				Main.snowMoon = false;
				Main.invasionType = 0;
				system.PostUpdateWorld();
				bool ended = WardSystem.All.Count == 0;
				Place();
				Main.snowMoon = kind == RiteKind.FrostHearth;
				Main.invasionType = kind == RiteKind.MagnetChaosWard ? InvasionID.MartianMadness : 0;
				system.PostUpdateWorld();
				Join();
				check(kind + " 事件结束后在同一阵心重新布置，效果从头开始", ended && remaining(Here()) == opening);
			}
		}
		finally {
			system.ClearWorld();
			(Main.netMode, Main.dedServ, Main.npc, Main.snowMoon, Main.invasionType) = old;
		}
	}
}
