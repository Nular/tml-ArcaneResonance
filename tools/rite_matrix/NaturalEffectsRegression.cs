using System;
using System.Linq;
using System.Reflection;
using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Arcana.BasicMirror;
using ArcaneResonance.Content.Ritual.Arcana.TwinPrism;
using ArcaneResonance.Content.World.DiscordTide;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Utilities;

internal static class NaturalEffectsRegression
{
	private const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;

	internal static void Run(Action<string, bool> check)
	{
		var state = (Main.player, Main.projectile, Main.myPlayer, Main.dedServ, Main.netMode, Main.rand, Main.dust);
		var fields = new RiteFields();
		var bolt = typeof(ModContent).Assembly.GetType("Terraria.ModLoader.ContentInstance`1")
			.MakeGenericType(typeof(PrismBoltProj)).GetProperty("Instance", Static);
		var original = bolt.GetValue(null);
		try {
			Main.netMode = NetmodeID.SinglePlayer;
			Main.dedServ = true;
			Main.myPlayer = 0;
			Main.rand = new UnifiedRandom(619);
			Main.dust = Enumerable.Range(0, Main.maxDust + 1).Select(_ => new Dust()).ToArray();
			Main.player = Enumerable.Repeat(new Player(), Main.maxPlayers + 1).ToArray();
			Main.player[0] = new Player { whoAmI = 0, active = true, Center = new Vector2(1024, 1024) };
			Main.projectile = Enumerable.Range(0, Main.maxProjectiles + 1).Select(i => new Projectile { whoAmI = i }).ToArray();
			// Use a vanilla projectile id for the reflected bolt. NewProjectile and its arguments are real.
			var reflection = new PrismBoltProj();
			typeof(ModType<Projectile>).GetProperty("Entity").SetValue(reflection, new Projectile { type = ProjectileID.WoodenArrowFriendly });
			bolt.SetValue(null, reflection);
			Mirrors(fields, check);
			FirstStepsRegression.MirrorPacket(check);
			Mountains(fields, check);
		}
		finally {
			fields.ClearWorld();
			bolt.SetValue(null, original);
			(Main.player, Main.projectile, Main.myPlayer, Main.dedServ, Main.netMode, Main.rand, Main.dust) = state;
		}
	}

	private static Projectile Place(ModProjectile spell, int index, int owner = 0)
	{
		var p = Main.projectile[index] = new Projectile { active = true, whoAmI = index, owner = owner };
		typeof(ModType<Projectile>).GetProperty("Entity").SetValue(spell, p);
		typeof(Projectile).GetProperty("ModProjectile").SetValue(p, spell);
		spell.SetDefaults();
		p.Center = Main.player[owner].Center;
		return p;
	}

	private static void Mirrors(RiteFields fields, Action<string, bool> check)
	{
		Vector2 center = Main.LocalPlayer.Center;
		var interceptor = new MirrorInterception();
		Projectile Shot(int type, float x = 70, float vx = -12)
		{
			var p = new Projectile();
			p.SetDefaults(type);
			p.active = true;
			p.owner = Main.maxPlayers;
			p.damage = 60;
			p.Center = center + new Vector2(x, 0);
			p.velocity = new Vector2(vx, 0);
			return p;
		}
		bool Caught(Projectile shot)
		{
			interceptor.PostAI(shot);
			return !shot.active;
		}
		var curtain = Place(new MirrorCurtainProj(), 1);
		fields.PreUpdateNPCs();
		check("基础镜幕挡住骷髅弓箭手的箭和蜂王的蜂刺，不生成回弹",
			Caught(Shot(ProjectileID.WoodenArrowHostile)) && Caught(Shot(ProjectileID.QueenBeeStinger))
			&& !Main.projectile.Any(p => p.active && p.type == ProjectileID.WoodenArrowFriendly));
		check("正面两段激光也能主动挡住", Caught(Shot(ProjectileID.EyeLaser)) && Caught(Shot(ProjectileID.DeathLaser)));
		check("背后、飞离、内侧和静止的箭不被镜面吞掉", !Caught(Shot(ProjectileID.WoodenArrowHostile, -70, 13))
			&& !Caught(Shot(ProjectileID.WoodenArrowHostile, 70, 13)) && !Caught(Shot(ProjectileID.WoodenArrowHostile, 32, -6))
			&& !Caught(Shot(ProjectileID.WoodenArrowHostile, 70, 0)));
		curtain.ai[0] = MathHelper.Pi;
		check("镜幕转向后，原本背后的箭也能拦下", Caught(Shot(ProjectileID.WoodenArrowHostile, -70, 9)));
		curtain.ai[0] = 0f;
		var trap = Shot(ProjectileID.WoodenArrowHostile);
		trap.trap = true;
		check("友方、陷阱、死亡射线不被当作普通来弹", !Caught(Shot(ProjectileID.WoodenArrowFriendly)) && !Caught(trap)
			&& !Caught(Shot(ProjectileID.PhantasmalDeathray)));
		Projectile note = Place(new OffKeyNote(), 12);
		note.velocity = -Vector2.UnitX * 5;
		note.damage = 50;
		note.Center = center + Vector2.UnitX * 73;
		check("不谐潮的走调音符按飞弹本身判断", MirrorInterception.IsShot(note));
		note.penetrate = -1;
		check("同样位置的持续区域不受影响", !MirrorInterception.IsShot(note));
		var tangent = Shot(ProjectileID.WoodenArrowHostile, 75, 0);
		tangent.velocity = Vector2.UnitY * 55;
		check("擦过弧外的飞弹不会被吸到镜面上", !Caught(tangent));
		var veil = Place(new MirrorVeilProj(), 2);
		fields.PreUpdateNPCs();
		Projectile fast = Shot(ProjectileID.QueenBeeStinger, 128, -90);
		check("高速来弹单步跨过镜面，反射与吸收重叠时只回敬一次", Caught(fast) && Caught(fast)
			&& Main.projectile.Count(p => p.active && p.type == ProjectileID.WoodenArrowFriendly) == 1);
		Projectile turned = Main.projectile.FirstOrDefault(p => p.active && p.type == ProjectileID.WoodenArrowFriendly);
		check("回弹从弧面沿来路返回，伤害取原弹的一半，归镜面施法者", turned != null && turned.owner == 0 &&
			turned.damage == 30 && turned.velocity.X > 0 && turned.velocity.Y == 0 && turned.Center.X - center.X is >= 60 and <= 84);
		curtain.active = false;
		Projectile slant = Shot(ProjectileID.EyeLaser);
		slant.damage = 2400;
		slant.velocity = new Vector2(-4, 3);
		check("斜射沿原路折返，大威力来弹仍按一半计伤", Caught(slant) &&
			Main.projectile.Any(p => p.active && p.damage == 1200 && p.velocity.X > 0 && p.velocity.Y < 0 &&
			Math.Abs(Vector2.Dot(p.velocity.SafeNormalize(default), new Vector2(0.8f, -0.6f)) - 1f) < 0.0001f));
		Main.netMode = NetmodeID.MultiplayerClient;
		int before = Main.projectile.Count(p => p.active);
		check("客户端不独自销毁敌弹或重复制造光弹", !Caught(Shot(ProjectileID.EyeLaser)) && Main.projectile.Count(p => p.active) == before);
		Main.netMode = NetmodeID.SinglePlayer;
		veil.active = false;
		check("法术结束后不残留隐形反射面", !Caught(Shot(ProjectileID.EyeLaser)));
	}

	private static void Mountains(RiteFields fields, Action<string, bool> check)
	{
		var field = new MountainSealProj();
		var projectile = Place(field, 3);
		Place(new MountainSealProj(), 4);
		fields.PreUpdateNPCs();
		var g = new DomainGlobalNPC();
		var slime = new NPC();
		slime.SetDefaults(NPCID.KingSlime);
		slime.Center = projectile.Center;
		slime.velocity.Y = -8;
		var normal = slime.GravityMultiplier.Value;
		g.PostAI(slime);
		check("重山按重力和地面作用，史莱姆王起跳也受影响，叠两座阵仍是两倍重力",
			!slime.noGravity && normal > 0 && slime.GravityMultiplier.Value == 2 * normal && slime.velocity.Y == -8);
		slime.oldVelocity.Y = 10;
		slime.velocity.Y = 0;
		slime.collideY = false;
		g.PreAI(slime);
		check("只在空中刹停不会受落地撞击", g.LandedTick != Main.GameUpdateCount);
		slime.collideY = true;
		slime.oldVelocity.Y = 1;
		g.PreAI(slime);
		check("轻轻落地不会触发撞击", g.LandedTick != Main.GameUpdateCount);
		slime.oldVelocity.Y = 9;
		g.PreAI(slime);
		check("真实撞地才重砸，原始坠速取引擎碰撞前的速度", g.LandedTick == Main.GameUpdateCount);
		bool Exempt(NPC n)
		{
			var pass = new DomainGlobalNPC();
			n.oldVelocity.Y = 8;
			n.collideY = true;
			float gravity = n.GravityMultiplier.Value;
			pass.PreAI(n);
			pass.PostAI(n);
			return n.GravityMultiplier.Value == gravity && pass.LandedTick != Main.GameUpdateCount;
		}
		slime.noTileCollide = true;
		bool exempt = Exempt(slime);
		slime.noTileCollide = false;
		slime.noGravity = true;
		exempt &= Exempt(slime);
		slime.noGravity = false;
		slime.Center += Vector2.UnitX * 1000;
		check("穿墙、悬浮和阵外时不被压住", exempt && Exempt(slime));
	}
}

internal static partial class FirstStepsRegression
{
	// A server-owned shot already emits KillProjectile inside Projectile.Kill.
	internal static void MirrorPacket(Action<string, bool> check)
	{
		var old = (Main.netMode, Main.myPlayer);
		var clients = (RemoteClient[])Netplay.Clients.Clone();
		var buffers = (MessageBuffer[])NetMessage.buffer.Clone();
		var wire = new Wire();
		try {
			Main.netMode = NetmodeID.Server;
			Main.myPlayer = Main.maxPlayers;
			Array.Fill(NetMessage.buffer, new MessageBuffer());
			Array.Fill(Netplay.Clients, new RemoteClient());
			NetMessage.buffer[0] = new MessageBuffer { broadcast = true };
			Netplay.Clients[0] = new RemoteClient { Socket = wire, State = 10 };
			foreach (int owner in new[] { Main.maxPlayers, 1 }) {
				var shot = new Projectile { active = true, type = ProjectileID.EyeLaser, identity = 27, owner = owner };
				wire.Sent.Clear();
				PrismLaserGlobal.Stop(shot);
				var kills = wire.Sent.Where(b => b[2] == MessageID.KillProjectile).ToArray();
				check($"专服挡住归属 {owner} 的来弹只广播一次消失", !shot.active && kills.Length == 1 &&
					BitConverter.ToInt16(kills[0], 3) == 27 && kills[0][5] == owner);
			}
		}
		finally {
			(Main.netMode, Main.myPlayer) = old;
			clients.CopyTo(Netplay.Clients, 0);
			buffers.CopyTo(NetMessage.buffer, 0);
		}
	}
}
