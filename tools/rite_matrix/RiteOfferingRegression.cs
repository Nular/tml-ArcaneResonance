using System;
using System.IO;
using System.Linq;
using System.Reflection;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Sky;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader.IO;

internal static partial class FirstStepsRegression
{
	private static void RiteOfferings(Player p, Action<string, bool> check)
	{
		var old = (Main.netMode, Main.snowMoon, Main.pumpkinMoon, p.inventory);
		const int id = 217;
		TileEntity.ByID.TryGetValue(id, out var previous);
		var core = new RiteCoreTE { ID = id, Position = new Point16(Left, Top) };
		var client = new RiteCoreTE { ID = id, Position = core.Position };
		int Sync(RiteCoreTE receiver)
		{
			using var stream = new MemoryStream();
			Main.netMode = NetmodeID.Server;
			core.NetSend(new BinaryWriter(stream));
			stream.Position = 0;
			Main.netMode = NetmodeID.MultiplayerClient;
			receiver.NetReceive(new BinaryReader(stream));
			Main.netMode = NetmodeID.SinglePlayer;
			return stream.Position == stream.Length ? (int)stream.Length : -1;
		}
		void Start(RiteKind kind, RiteBill bill) =>
			core.Begin(p.whoAmI, new RiteCheck { EffectiveKind = kind, Recipe = RiteRecipes.Get(kind) }, bill);

		try {
			Main.netMode = NetmodeID.SinglePlayer;
			p.inventory = Enumerable.Range(0, 59).Select(_ => new Item()).ToArray();
			Main.snowMoon = true;
			Main.pumpkinMoon = false;
			var winter = new RiteBill(SkyRites.MoonOfferings());
			int emptyBytes = Sync(client);
			check("预览和支付被拒不会让祭品浮起", !winter.TryPay(p) && core.Offerings.Count == 0 && client.Offerings.Count == 0);
			for (int i = 0; i < winter.Items.Count; i++)
				p.inventory[i] = new Item(winter.Items[i].type, winter.Items[i].stack);
			bool paid = winter.TryPay(p);
			Start(RiteKind.FinalMoon, winter);
			Main.snowMoon = false;
			Main.pumpkinMoon = true;
			check("实付霜月后即使已换成南瓜月，仍环绕雪块和三种魂", paid && core.Offerings.SequenceEqual(winter.Items) &&
				core.Offerings[0] == (ItemID.SnowBlock, 100) && !core.Offerings.SequenceEqual(SkyRites.MoonOfferings()));
			int fullBytes = Sync(client);
			check("联机起阵传出实付种类及数量，客户端只展示、不持有退款权", fullBytes > emptyBytes && fullBytes - emptyBytes <= 16 &&
				client.Offerings.SequenceEqual(winter.Items) && client.TakeBill() == null && !client.PendingRefund);

			var saved = new TagCompound();
			core.SaveData(saved);
			var reloaded = new RiteCoreTE();
			reloaded.LoadData(saved);
			check("跨存档的待退祭品不再环绕", reloaded.PendingRefund && reloaded.Offerings.Count == 0 && reloaded.TakeBill().Items.SequenceEqual(winter.Items));

			// A sharing packet replaces the entire instance without changing the dictionary count.
			TileEntity.ByID[id] = client;
			RiteCoreTE.ForgetAll();
			bool seen = RiteCoreTE.All.Contains(client);
			var late = new RiteCoreTE { ID = id, Position = core.Position };
			core.Progress = 150;
			Sync(late);
			TileEntity.ByID[id] = late;
			check("中途加入看见原祭品，同编号同步后下一帧就显示新阵心", seen && late.Progress == 150 &&
				late.Offerings.SequenceEqual(winter.Items) && RiteCoreTE.All.Contains(late) && !RiteCoreTE.All.Contains(client));
			Main.netMode = NetmodeID.MultiplayerClient;
			var time = typeof(RiteCoreTE).GetField("receivedAt", BindingFlags.NonPublic | BindingFlags.Instance);
			time.SetValue(late, unchecked(Main.GameUpdateCount - 17u));
			bool moving = late.VisibleProgress == 167;
			time.SetValue(late, unchecked(Main.GameUpdateCount - 200u));
			check("联机两包之间连续移动，暂停后最多多走半秒，实付进度不改", moving && late.VisibleProgress == 180 && late.Progress == 150);
			Main.netMode = NetmodeID.SinglePlayer;
			var rejected = core.Settle(core.RecipeDef, p, RiteResult.Success);
			check("终月拒绝时两端祭品同时清场，原账单仍能全退", rejected is { Result: RiteResult.Refused, Fraction: 1f } &&
				rejected.Value.Refund == winter && core.Offerings.Count == 0 && Sync(late) == emptyBytes && !late.Running && late.Offerings.Count == 0);

			var quint = new RiteBill(RiteRecipes.Get(RiteKind.Rebind8).Offerings());
			core.Core = new CrystalData(17, 255, 85, 3);
			core.Work = new Item(ItemID.Book);
			Start(RiteKind.Rebind8, quint);
			check("精粹阶八种祭品全部同步，工件和以太晶仍各自在原槽", Sync(client) > 0 && client.Offerings.Count == 8 &&
				client.Offerings.SequenceEqual(quint.Items) && client.Offerings.All(o => o.type != ItemID.Book) &&
				client.Work.type == ItemID.Book && client.Core == core.Core && client.Offerings[^1] == (ItemID.LunarBar, 20));
			core.Settle(core.RecipeDef, p, RiteResult.Cancelled);
			check("联机取消后立刻清场", Sync(client) > 0 && client.Offerings.Count == 0 && core.Offerings.Count == 0);

			core.Core = default;
			core.Work = new Item();
			var mixed = new RiteBill(new (int, int)[] { (ItemID.Glass, 4), (ItemID.Lens, 2), (ItemID.Glass, 6) });
			foreach (var result in new[] { RiteResult.Success, RiteResult.Failed, RiteResult.Residual }) {
				Start(RiteKind.MirrorVeil, mixed);
				Sync(client);
				bool grouped = client.Offerings.Count == 2 && client.Offerings[0] == (ItemID.Glass, 10);
				core.Settle(new RiteRecipe { Complete = (_, _, _) => { } }, p, result);
				check("同类祭品合成一组，结算后不留影 " + result, grouped && core.Offerings.Count == 0 && Sync(client) == emptyBytes && client.Offerings.Count == 0);
			}
			WithDrops(() => {
				Start(RiteKind.MirrorVeil, mixed);
				core.OnKill();
				check("拆阵后环绕消失，照旧退一半且只退一次", core.Offerings.Count == 0 && core.TakeBill() == null &&
					Drops(ItemID.Glass) == 5 && Drops(ItemID.Lens) == 1);
			});
			OrbitClearance(check);
		}
		finally {
			if (previous == null)
				TileEntity.ByID.Remove(id);
			else
				TileEntity.ByID[id] = previous;
			RiteCoreTE.ForgetAll();
			(Main.netMode, Main.snowMoon, Main.pumpkinMoon, p.inventory) = old;
		}
	}

	private static void OrbitClearance(Action<string, bool> check)
	{
		bool clear = true, spread = true, stars = true;
		for (int n = 1; n <= 8; n++) {
			int duration = n == 1 ? 360 : 7200;
			for (int age = 0; age < duration; age++) {
				var orbit = RiteOfferingFx.Layout(n, age, duration, true);
				for (int i = 0; i < n; i++) {
					float a = orbit.Phase + i * MathHelper.TwoPi / n;
					var here = orbit.Point(a);
					clear &= here.Y <= -56f;
					if (n > 1 && age < duration - 42)
						spread &= Vector2.Distance(here, orbit.Point(a + MathHelper.TwoPi / n)) > 22f;
					if (n == 1) {
						var constellation = new Vector2(0, -96f - 112f * age / duration);
						stars &= Vector2.Distance(here, constellation) > 79f;
					}
				}
			}
		}
		check("1 到 8 种材料逐帧保持在工件上方，收束前各有空间", clear && spread);
		check("唤灵六秒内单份祭品让开整幅星图和倒计时", stars);
	}
}