using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Configs;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual.Arcana.DomainBasic;
using ArcaneResonance.Content.Visitors;
using ArcaneResonance.Content.Visitors.Moth;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.Utilities;
using Act = ArcaneResonance.Content.Visitors.Moth.TwinbloomMoth.Move;

internal static partial class TwinbloomRegression
{
	private const BindingFlags Flags = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;

	private static void Attach(NPC npc, ModNPC mod)
	{
		typeof(ModType<NPC>).GetProperty("Entity").SetValue(mod, npc);
		typeof(NPC).GetProperty("ModNPC").SetValue(npc, mod);
	}

	private static void Attach(Projectile shot, ModProjectile mod)
	{
		typeof(ModType<Projectile>).GetProperty("Entity").SetValue(mod, shot);
		typeof(Projectile).GetProperty("ModProjectile").SetValue(shot, mod);
	}

	internal static void Run(Action<string, bool> check)
	{
		var old = (Main.player, Main.npc, Main.projectile, Main.item, Main.netMode, Main.myPlayer, Main.dedServ, Main.gameMenu, Main.rand);
		var slots = new Dictionary<PropertyInfo, object>();
		var ingredients = (Dictionary<int, AspectList>)typeof(AspectSystem).GetField("itemAspects", Flags).GetValue(null);
		var acorn = AspectSystem.GetItemAspects(ItemID.Acorn);
		void Register(object mod, int type)
		{
			var slot = typeof(ModContent).Assembly.GetType("Terraria.ModLoader.ContentInstance`1")
				.MakeGenericType(mod.GetType()).GetProperty("Instance", Flags);
			slots.Add(slot, slot.GetValue(null));
			switch (mod) {
				case ModNPC n: Attach(new NPC { type = type }, n); break;
				case ModProjectile a: Attach(new Projectile { type = type }, a); break;
				case ModItem i: typeof(ModType<Item>).GetProperty("Entity").SetValue(i, new Item { type = type, stack = 1 }); break;
			}
			slot.SetValue(null, mod);
		}

		// In this harness a real NewNPC / NewProjectile allocates a vanilla slot. The mod hooks
		// are attached immediately afterwards, as the external matrix has no active mod loader.
		try {
			Register(new FlowerPod(), NPCID.BlueSlime);
			Register(new DomainFieldProj(), ProjectileID.WoodenArrowFriendly);
			var slow = new DomainDebuff();
			typeof(ModBuff).GetProperty("Type").SetValue(slow, (int)BuffID.Slow);
			Register(slow, BuffID.Slow);
			Register(new CinderSeed(), ProjectileID.WoodenArrowHostile);
			Register(new PollenBloom(), ProjectileID.MagicMissile);
			Register(new TwinBud(), ItemID.Acorn);
			Register(new RainlilySeeds(), ItemID.WaterleafSeeds);
			Register(new RainDraught(), ItemID.HealingPotion);
			Register(new EmberbloomSeeds(), ItemID.FireblossomSeeds);
			Main.gameMenu = false;
			Main.dedServ = true;
			Main.netMode = NetmodeID.SinglePlayer;
			Main.myPlayer = 0;
			Main.rand = new UnifiedRandom(7206);
			Main.player = Enumerable.Repeat(new Player(), Main.maxPlayers + 1).ToArray();
			Player p = Main.player[0] = new Player { active = true, whoAmI = 0, Center = new Vector2(1920, 1440) };
			Main.item = Enumerable.Range(0, Main.maxItems + 1).Select(i => new Item { whoAmI = i }).ToArray();
			Battle(p, check);
			Gardens(p, check);
			var bud = ModContent.GetInstance<TwinBud>();
			bud.SetStaticDefaults();
			var clay = new ClayCrucibleTE();
			clay.TryFill();
			clay.AddIngredient(AspectSystem.GetItemAspects(bud.Type));
			var brew = CrucibleRecipes.All[CrucibleRecipes.Find(clay.Contents)];
			brew.Spend(clay.Contents);
			check("复战得到的孪芽单独入陶锅可熬一瓶雨露药剂", brew.Result() == ItemID.HealingPotion && clay.Total == 0);
			Pendant(p, check);
		}
		finally {
			new TrueNameNet().OnWorldUnload();
			if (acorn == null)
				ingredients.Remove(ItemID.Acorn);
			else
				ingredients[ItemID.Acorn] = acorn;
			foreach (var pair in slots)
				pair.Key.SetValue(null, pair.Value);
			(Main.player, Main.npc, Main.projectile, Main.item, Main.netMode, Main.myPlayer, Main.dedServ, Main.gameMenu, Main.rand) = old;
		}
	}

	private static void Battle(Player player, Action<string, bool> check)
	{
		Main.npc = Enumerable.Range(0, Main.maxNPCs + 1).Select(i => new NPC { whoAmI = i }).ToArray();
		Main.projectile = Enumerable.Range(0, Main.maxProjectiles + 1).Select(i => new Projectile { whoAmI = i }).ToArray();
		NPC boss = Main.npc[0];
		var moth = new TwinbloomMoth();
		Attach(boss, moth);
		moth.SetDefaults();
		boss.life = boss.lifeMax;
		boss.active = true;
		boss.Center = player.Center - Vector2.UnitY * 224;
		int cd = 0;
		bool Contact() => moth.CanHitPlayer(player, ref cd);
		NPC[] Flowers() => Main.npc.Where(n => n.active && n.ModNPC is FlowerPod).ToArray();
		Projectile[] Seeds() => Main.projectile.Where(p => p.active && p.type == ProjectileID.WoodenArrowHostile).ToArray();
		void Tick(int count = 1)
		{
			for (int k = 0; k < count; k++) {
				moth.AI();
				boss.position += boss.velocity;
				foreach (var n in Main.npc) {
					if (!n.active || n == boss)
						continue;
					if (n.ModNPC == null)
						Attach(n, new FlowerPod());
				}
				foreach (NPC n in Flowers())
					n.ModNPC.AI();
			}
		}
		void Cut(NPC n)
		{
			n.life = 0;
			n.playerInteraction[0] = true;
			n.ModNPC.OnKill();
			n.active = false;
		}

		check("灯蛾入场不会碰伤玩家", !Contact() && boss.boss && boss.lifeMax == 2200);
		Tick(TwinbloomMoth.Opening);
		check("两侧实际各开一对花苞，灯蛾自身仍可受击", Flowers().Length == 4 && moth.State == Act.Pollinate && !boss.dontTakeDamage);
		var donor = (FlowerPod)Flowers().First(n => n.ai[2] == -2).ModNPC;
		check("常态外侧红花送粉，半血后内侧蓝花送粉", donor.Donor(false) && !donor.Donor(true));
		Tick(FlowerPod.FirstRelease(false) - 1);
		check("第一侧开花之前没有偷偷发射种子", Seeds().Length == 0);
		Cut(donor.NPC);
		check("打破供粉端，同侧两朵一起散开，打花也记参战", Flowers().Length == 2 && boss.playerInteraction[0]);
		Tick(FlowerPod.LastRelease(false) - moth.Age);
		check("漏掉一侧只射一扇，另一边已留出缺口", Seeds().Length == 4 && !Contact() && moth.State == Act.Aim);
		foreach (Projectile projectile in Seeds()) {
			Attach(projectile, new CinderSeed());
			projectile.ModProjectile.SetDefaults();
		}
		Vector2 mark = player.Center;
		player.Center += new Vector2(120, 45);
		Tick(TwinbloomMoth.AimTime - 1);
		bool followsMark = Vector2.Dot(moth.DiveVelocity.SafeNormalize(Vector2.Zero), boss.DirectionTo(mark)) > 0.999f;
		Tick();
		check("抬翅时锁定预告方向，玩家走开后也只沿这条线俯冲", followsMark && Contact() && moth.State == Act.Dive);
		Tick(TwinbloomMoth.DiveTime);
		check("俯冲结束收起接触伤害", !Contact() && moth.State == Act.Rain);
		boss.life = boss.lifeMax / 2;
		Tick(150);
		check("半血后播种方向反转，飞越时撒一排可挡的种子", moth.State == Act.Reverse && Flowers().Length == 4 &&
			Seeds().Length > 4 && Seeds().Where(a => a.ModProjectile is CinderSeed).All(a => a.aiStyle < 0 && a.hostile && a.penetrate == 1));
		Cut(Flowers().First(n => n.ai[2] == -2));
		Tick(FlowerPod.FirstRelease(true) + 1);
		check("左侧打断后，仍可利用右侧延后开火的半秒空档", Flowers().Length == 2 && moth.State == Act.Reverse);
		Cut(Flowers().First(n => n.ai[2] == 1));
		var hit = new NPC.HitModifiers();
		moth.ModifyIncomingHit(ref hit);
		check("两边分别打破供粉和收粉端，能跳过俯冲，灯囊露出后承伤多三成",
			moth.State == Act.Open && Flowers().Length == 0 && !Contact() && hit.ToHitInfo(100, false, 0).Damage == 130);
		Tick(TwinbloomMoth.Stagger - 1);
		bool exposed = moth.State == Act.Open && player.Distance(boss.Center) < 112f;
		Tick();
		check("灯蛾低飞两秒，近战能追到，之后跳过俯冲", exposed && moth.State == Act.Rain);
		var loot = new NPCLoot(NPCID.Moth, new ItemDropDatabase());
		moth.ModifyNPCLoot(loot);
		var drop = loot.Get(false).OfType<DropPerPlayerOnThePlayer>().Single();
		drop.TryDroppingItem(new DropAttemptInfo { npc = boss, player = player, rng = Main.rand });
		check("双萼灯蛾的额外材料不吞掉金币", boss.value == Item.buyPrice(gold: 1, silver: 20));
		check("每位参战者都能拿到孪芽，首胜就够合成饰品", drop.chanceDenominator == 1 && drop.itemId == ItemID.Acorn &&
			Main.item.Where(i => i.active && i.type == ItemID.Acorn).Sum(i => i.stack) == 1);
		Tick(150);
		foreach (Projectile a in Seeds())
			if (a.ModProjectile == null)
				Attach(a, new CinderSeed());
		player.dead = true;
		Tick(64);
		check("无人存活时撤退，花苞和残留敌弹都清掉", !boss.active && Flowers().Length == 0 && Seeds().Length == 0);
		player.dead = false;
	}

	private static void Pendant(Player player, Action<string, bool> check)
	{
		const int x = 119, y = 124;
		var mod = new PollenPlayer();
		typeof(ModType<Player>).GetProperty("Entity").SetValue(mod, player);
		mod.Pendant = new Item(ItemID.Shackle);
		Main.dedServ = false;
		Main.projectile = Enumerable.Range(0, Main.maxProjectiles + 1).Select(i => new Projectile { whoAmI = i }).ToArray();
		Vector2 site = new Point(x, y).ToWorldCoordinates();
		player.Center = site + Vector2.UnitY * 48f;
		var first = Main.npc[10] = new NPC { active = true, whoAmI = 10, life = 100, lifeMax = 100, Center = site - Vector2.UnitX * 100 };
		var other = Main.npc[11] = new NPC { active = true, whoAmI = 11, life = 100, lifeMax = 100, Center = site };
		void Hit(NPC n) => mod.OnHitNPCWithItem(new Item(ItemID.WoodenSword), n, default, 30);
		var weapon = new Projectile { owner = 0 };
		void Shoot(NPC n) => mod.OnHitNPCWithProj(weapon, n, default, 50);
		Projectile[] Blooms() => Main.projectile.Where(p => p.active && p.type == ProjectileID.MagicMissile).ToArray();
		Hit(first);
		first.active = false;
		Shoot(other);
		Projectile shot = Blooms().Single();
		check("授粉佩的第一击即使打死目标也能留花，第二击从花苞出发", shot.damage == 16 && shot.Center.Distance(first.Center) < 20f && shot.ai[0] == 11);
		var bloom = new PollenBloom();
		Attach(shot, bloom);
		bloom.SetDefaults();
		mod.OnHitNPCWithProj(shot, other, default, 16);
		Hit(other);
		check("花粉命中不触发下一次授粉", bloom is IVisitorEcho && Blooms().Length == 1);
		Hit(other);
		check("同一目标连打两次也能开花", Blooms().Length == 2);
		Hit(other);
		for (int i = 0; i < 180; i++) mod.PostUpdate();
		Hit(other);
		check("3 秒后过期，不会从上次战斗带出一枚花粉弹", Blooms().Length == 2);
		mod.ResetEffects();
		mod.PostUpdate();
		mod.Pendant = new Item(ItemID.Shackle);
		Hit(other);
		check("取下再戴回授粉佩，原来的花苞已消失", Blooms().Length == 2);
		Main.dedServ = true;
		PlantTest(check, bloom, x, y);
	}

	private static void PlantTest(Action<string, bool> check, PollenBloom bloom, int x, int y)
	{
		var cfg = ArcaneServerConfig.Instance;
		var tiles = (IList<ModTile>)typeof(TileLoader).GetField("tiles", Flags).GetValue(null);
		var nextSlot = typeof(TileLoader).GetField("nextTile", Flags);
		int first = tiles.Count;
		var cell = AuraGrid.CellOfTile(x, y);
		var grid = AuraSystem.Grid;
		int idx = grid.Index(cell.X, cell.Y);
		var old = (grid.Aura[idx], cfg.AllowWorldChanges);
		var garden = new HerbGardenSystem();
		var tag = new TagCompound();
		garden.SaveWorldData(tag);
		void Plant(int i, ModTile herb)
		{
			ushort id = (ushort)(TileID.Count + tiles.Count);
			typeof(ModBlockType).GetProperty("Type").SetValue(herb, id);
			tiles.Add(herb);
			nextSlot.SetValue(null, TileID.Count + tiles.Count);
			Tile tile = Main.tile[i, y];
			tile.HasTile = true;
			tile.TileType = id;
			tile.TileFrameX = HerbTileBase.StageWidth;
		}
		try {
			garden.ClearWorld();
			grid.Aura[idx] = 400;
			cfg.AllowWorldChanges = true;
			Plant(x, new EmberbloomTile());
			Plant(x + 2, new RainlilyTile());
			for (int t = 0; t < PollenBloom.Flight - 1; t++) bloom.AI();
			check("花粉飞行时不伤人，药草还没开花", bloom.CanDamage() == false && HerbTileBase.Stage(Main.tile[x, y]) == 1);
			bloom.AI();
			Rectangle At(int xOffset) => new(x * 16 + 8 + xOffset, y * 16 + 8, 3, 3);
			check("花粉抵达只打半径 4 格以内，碰到边缘也算", bloom.CanDamage() == null &&
				bloom.Colliding(default, At(64)) == true && bloom.Colliding(default, At(65)) == false);
			check("花粉炸开先催长，再让旁边的雨百合结出烟露草种子", HerbTileBase.Stage(Main.tile[x, y]) == 2 &&
				HerbGardenSystem.TryGet(x + 2, y, out var plant) && plant.Pollen.Species == HerbSpecies.Smokedew);
			bloom.AI();
			check("爆开后留下的花瓣不再造成伤害", bloom.CanDamage() == false);
		}
		finally {
			while (tiles.Count > first) tiles.RemoveAt(tiles.Count - 1);
			nextSlot.SetValue(null, TileID.Count + tiles.Count);
			Main.tile[x, y].ClearEverything();
			Main.tile[x + 2, y].ClearEverything();
			grid.Aura[idx] = old.Item1;
			cfg.AllowWorldChanges = old.AllowWorldChanges;
			garden.ClearWorld();
			garden.LoadWorldData(tag);
		}
	}
}
