using System;
using System.IO;
using System.Linq;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Content.Hammers;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;

internal static partial class FirstStepsRegression
{
	private static void VigilBlock(VigilPlayer rear, VigilPlayer front, Action<string, bool> check)
	{
		static Player.HurtInfo Hit(VigilPlayer target, PlayerDeathReason reason, bool dodgeable = true, bool pvp = false)
		{
			var modifiers = new Player.HurtModifiers { DamageSource = reason, Dodgeable = dodgeable, PvP = pvp };
			target.ModifyHurt(ref modifiers);
			return modifiers.ToHurtInfo(90, 0, 0.5f, 4, true);
		}
		var contact = PlayerDeathReason.ByNPC(3);
		var shot = new PlayerDeathReason();
		shot.SourceProjectileType = ProjectileID.DeathLaser;
		foreach (var ignored in new[] { Hit(rear, PlayerDeathReason.ByOther(0)), Hit(rear, shot, false), Hit(rear, contact, pvp: true) })
			rear.OnHurt(ignored);
		check("摔伤、不可闪避攻击与 PvP 不消耗门盾，闪避后仍可格挡", Hit(rear, contact).Damage == 60 &&
			Hit(rear, contact, false).Damage == 90 && Hit(rear, shot, pvp: true).Damage == 90 && rear.Braced);
		using var wire = new MemoryStream();
		rear.WriteState(new BinaryWriter(wire));
		rear.OnHurt(Hit(rear, contact));
		check("第一击减去三分之一，第二击恢复，免击退的护佑保留", !rear.Braced && rear.BlockFlash > 0 &&
			Hit(rear, shot).Damage == 90 && rear.Guard == 180 && Hit(front, shot).Damage == 60 && front.Braced);
		wire.Position = 0;
		VigilPlayer.Read(new BinaryReader(wire), -1);
		check("联机迟到的余音状态不会让挡过的门盾复原", !rear.Braced && rear.Guard == 180 && wire.Position == wire.Length);
		front.OnHurt(Hit(front, shot));
		check("队友各自能挡一次，激光命中同样消耗盾", !front.Braced && front.Guard == 210 && Hit(front, contact).Damage == 90);
		front.Protect(VigilRules.GuardTime(3, 3));
		wire.SetLength(0);
		front.WriteState(new BinaryWriter(wire));
		front.OnEnterWorld();
		wire.Position = 0;
		VigilPlayer.Read(new BinaryReader(wire), -1);
		check("满余音和蓄力的护佑同步 255 刻，覆盖 18 格，范围握柄再增 3 格", front.Guard == 255 &&
			front.Cooldown == 300 && front.Braced && VigilRules.GuardRange(GlyphId.None, 3, 3) == 18 * 16 &&
			VigilRules.GuardRange(GlyphId.Area, 3, 3) == 21 * 16);
	}

	private static void VigilInputs(Player p, VigilHammer hammer, Action<string, bool> check)
	{
		var state = p.GetModPlayer<VigilPlayer>();
		var old = (PlayerInput.Triggers, Main.mouseLeftRelease, Main.mouseRightRelease, Main.mouseRight, Main.playerInventory,
			p.controlUseItem, p.controlUseTile, p.releaseUseItem, p.altFunctionUse, p.mouseInterface, p.tileInteractionHappened,
			p.itemAnimation, p.itemTime, p.selectedItem, hammer.Item.autoReuse, Main.mouseX, Main.mouseY);
		try {
			PlayerInput.Triggers = new TriggersPack();
			PlayerInput.Triggers.Initialize();
			Main.playerInventory = p.mouseInterface = p.tileInteractionHappened = false;
			hammer.Item.autoReuse = true;
			Main.npc = Enumerable.Repeat(new NPC { active = false }, Main.maxNPCs + 1).ToArray();

			// Run vanilla right-click arbitration before the mod hook as in Player.Update. Then play just
			// the animation, reuse and alt-function part of ItemCheck_Inner, without spawning world items.
			bool Tick(bool left, bool right)
			{
				Main.mouseLeftRelease = !p.controlUseItem;
				Main.mouseRightRelease = !p.controlUseTile;
				p.controlUseItem = left;
				Main.mouseRight = p.controlUseTile = right;
				PlayerInput.Triggers.JustPressed.MouseRight = right && Main.mouseRightRelease;
				state.ProcessTriggers(PlayerInput.Triggers.Current);
				p.ItemCheck_ManageRightClickFeatures();
				state.PreItemCheck();
				if (p.itemAnimation > 0) p.itemAnimation--;
				if (p.itemTime > 0) p.itemTime--;
				if (hammer.CanAutoReuseItem(p) ?? hammer.Item.autoReuse) p.releaseUseItem = true;
				if (p.itemAnimation == 0 && p.altFunctionUse == 2) p.altFunctionUse = 0;
				bool start = p.itemAnimation == 0 && p.controlUseItem && p.releaseUseItem && p.selectedItem == 0;
				if (start && p.altFunctionUse == 1) p.altFunctionUse = 2;
				p.releaseUseItem = !p.controlUseItem;
				return start && hammer.CanUseItem(p);
			}

			void Reset(int remaining)
			{
				state.OnEnterWorld();
				p.selectedItem = p.altFunctionUse = 0;
				p.controlUseItem = p.controlUseTile = false;
				p.releaseUseItem = true;
				p.itemAnimation = p.itemTime = remaining;
				state.Recovery = Math.Max(0, remaining - 1);
			}

			bool Connect(int when, bool hold, bool keepLeft)
			{
				Reset(36);
				p.controlUseItem = true;
				p.releaseUseItem = false;
				for (int left = 36; left > 0; --left) {
					bool started = Tick(keepLeft, left == when || hold && left < when);
					if (started != (left == 1)) return false;
					state.PostUpdate();
				}
				return p.altFunctionUse == 2;
			}
			check("左键连挥第 1 至 36 刻任意时点按或按住右键，都在首个空档接重击",
				Enumerable.Range(1, 36).All(tick => Connect(tick, true, true) && Connect(tick, false, true)));
			check("放开左键后抢按右键，原版接受或跳过的点击都能接上", Enumerable.Range(1, 36).All(tick =>
				Connect(tick, true, false) && Connect(tick, false, false)));
			Reset(0);
			check("同刻按左右键时重击优先", Tick(true, true) && p.altFunctionUse == 2);
			Reset(0);
			check("正常右键仍能单独起手", Tick(false, true) && p.altFunctionUse == 2);

			// Walk a real charge through the pre-item, post-update, and projectile phases of each tick.
			VigilSwing Heavy()
			{
				var swing = new VigilSwing();
				var proj = new Projectile { active = true, owner = p.whoAmI };
				typeof(ModType<Projectile>).GetProperty("Entity").SetValue(swing, proj);
				swing.SetDefaults();
				proj.ai[1] = -54;
				proj.ai[2] = 1;
				p.itemAnimation = p.itemTime = state.Recovery = 54;
				state.PostUpdate();
				swing.AI();
				return swing;
			}

			bool held = Connect(28, true, true);
			var active = Heavy();
			for (int tick = 1; tick < 53 + 30; tick++) {
				held &= !Tick(true, tick < 47);
				state.PostUpdate();
				active.AI();
			}
			check("持续左键中蓄满，松右键后只砸一次，左键在收招后恢复", held && active.Charge == 1 &&
				p.itemAnimation == 1 && state.Recovery == 0 && Tick(true, false) && p.altFunctionUse == 0);

			Reset(0);
			Tick(false, true);
			var tap = Heavy();
			Main.mouseX = (int)p.Center.X - 80;
			Main.mouseY = (int)p.Center.Y;
			Tick(false, false);
			state.PostUpdate();
			tap.AI();
			float locked = tap.Projectile.ai[0];
			Main.mouseX += 160;
			for (int tick = 2; tick < 40; ++tick) {
				Tick(false, true);
				state.PostUpdate();
				tap.AI();
			}
			check("起手时松开右键就锁向，立刻再按也不会把点按变为蓄力", tap.Projectile.ai[0] == locked &&
				tap.Charge == 0 && p.itemAnimation == 15);
			bool clear = true;
			for (int scenario = 0; scenario < 4; ++scenario) {
				Reset(3);
				Tick(true, true);
				state.PostUpdate();
				p.selectedItem = scenario == 0 ? 1 : 0;
				Main.playerInventory = scenario == 1;
				p.mouseInterface = scenario == 2;
				p.tileInteractionHappened = scenario == 3;
				Tick(false, false);
				state.PostUpdate();
				p.selectedItem = 0;
				Main.playerInventory = p.mouseInterface = p.tileInteractionHappened = false;
				clear &= !Tick(false, false) && Tick(true, false) && p.altFunctionUse == 0;
			}
			check("换武器、打开背包、界面操作、交互方块均取消排队，不遗留假右键", clear);
			Reset(0);
			p.tileInteractionHappened = true;
			bool ignored = !Tick(false, true);
			p.tileInteractionHappened = false;
			check("右键已交互方块，继续按着也不补放重击", ignored && !Tick(false, true));
			Reset(0);
			var original = Main.projectile[0];
			try {
				Main.projectile[0] = new Projectile { active = true, width = 32, height = 32, Center = Main.MouseWorld };
				p.GetListOfProjectilesToInteractWithHack().Add(0);
				check("左右键同按仍让原版可交互弹幕优先", !Tick(true, true) && !Tick(false, false));
			}
			finally {
				Main.projectile[0] = original;
				p.GetListOfProjectilesToInteractWithHack().Remove(0);
			}
			Reset(0);
			Tick(false, true);
			var cancelled = Heavy();
			p.mouseInterface = true;
			cancelled.AI();
			check("蓄力中开始点界面，收锤且无伤害", !cancelled.Projectile.active && cancelled.CanDamage() == false);
			p.mouseInterface = false;
			Reset(0);
			Tick(false, true);
			var switched = Heavy();
			for (int tick = 1; tick <= 40; ++tick) {
				Tick(false, true);
				state.PostUpdate();
				switched.AI();
			}
			p.selectedItem = 1;
			switched.AI();
			for (int tick = 0; tick < 54; ++tick) {
				Tick(false, false);
				state.PostUpdate();
			}
			p.selectedItem = 0;
			check("蓄满时换武器不会误砸，收招后可再挥", !switched.Projectile.active && switched.Charge == 1 &&
				switched.CanDamage() == false && Tick(true, false) && p.altFunctionUse == 0);
		}
		finally {
			(PlayerInput.Triggers, Main.mouseLeftRelease, Main.mouseRightRelease, Main.mouseRight, Main.playerInventory,
				p.controlUseItem, p.controlUseTile, p.releaseUseItem, p.altFunctionUse, p.mouseInterface, p.tileInteractionHappened,
				p.itemAnimation, p.itemTime, p.selectedItem, hammer.Item.autoReuse, Main.mouseX, Main.mouseY) = old;
			state.OnEnterWorld();
		}
	}
}
