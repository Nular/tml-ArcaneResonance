using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Configs;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Glyphs;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Arcana.BasicAnchor;
using ArcaneResonance.Content.Ritual.Arcana.BasicBind;
using ArcaneResonance.Content.Ritual.Arcana.BasicMirror;
using ArcaneResonance.Content.Ritual.Arcana.BasicSummon;
using ArcaneResonance.Content.Ritual.Arcana.Burst;
using ArcaneResonance.Content.Ritual.Arcana.DomainBasic;
using ArcaneResonance.Content.Ritual.Arcana.GenericArcana;
using ArcaneResonance.Content.Ritual.Arcana.PillarResonance;
using ArcaneResonance.Content.Ritual.Arcana.Shared;
using ArcaneResonance.Content.Ritual.Arcana.VeinChain;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using A = ArcaneResonance.Common.Aspects.AspectRegistry;

internal static partial class FirstStepsRegression
{
	private static void DailySigils(Player p, Action<string, bool> check)
	{
		var state = (p.inventory, Main.projectile, p.noKnockback, p.noFallDmg, Main.hardMode);
		var mod = ModContent.GetInstance<global::ArcaneResonance.ArcaneResonance>();
		var notes = ResearchData.Notes.ToArray();
		var ap = p.Arcane();
		var save = new TagCompound();
		ap.SaveData(save);
		try {
			Main.hardMode = false;
			var basics = new BasicsNote();
			if (ResearchData.NoteIndex(BasicsNote.NoteId) < 0)
				basics.OnModLoad();
			basics.PostSetupContent();
			var primer = ResearchData.Notes[ResearchData.NoteIndex(BasicsNote.NoteId)];
			ap.Initialize();
			check("制印入门不等世界进度，读完有基座和实用秘印", primer.RequirementsMet(ap) &&
				new[] { BurstResearchIds.DiagramBurst, BurstResearchIds.ArcanumBurst, R4aResearchIds.DiagramSeal, BindRite.ArcanumId,
					SummonBellResearch.DiagramSummon, SummonRite.ArcanumId }.All(primer.Unlocks.Contains) &&
				!primer.Unlocks.Contains(PillarResonanceRite.ArcanumId));
			foreach (var (note, unlock) in new[] {
				(ResearchIds.NoteMirror, MirrorRite.ArcanumId), (ResearchIds.NoteMountain, DomainRite.ArcanumId),
				(ResearchIds.NoteAnchor, AnchorRite.ArcanumId), (A1ResearchIds.NoteCircles, BindRite.ArcanumId),
				(M4Ids.NoteStarCore, SummonRite.ArcanumId), (BasicsNote.NoteId, BurstResearchIds.ArcanumBurst) }) {
				ap.Initialize();
				ap.Unlock(note);
				var previous = new TagCompound();
				ap.SaveData(previous);
				ap.Initialize();
				ap.LoadData(previous);
				check("新笔记与旧角色都能学到 " + unlock, ResearchData.Notes[ResearchData.NoteIndex(note)].Unlocks.Contains(unlock) &&
					ap.IsUnlocked(unlock) && ap.IsUnlocked(note));
			}

			var dye = new CrystalData(A.Order, A.Fire, 90, 3);
			p.inventory = Enumerable.Range(0, p.inventory.Length).Select(i => new Item()).ToArray();
			foreach (var (kind, rite, item) in new (RiteKind, ModSystem, GenericSigilBase)[] {
				(RiteKind.BurstBasic, new BurstRite(), new BurstSigil()),
				(RiteKind.DomainBasic, new DomainRite(), new DomainSigil()),
				(RiteKind.MirrorBasic, new MirrorRite(), new GenericMirrorSigil()),
				(RiteKind.BindBasic, new BindRite(), new GenericBlockSigil()),
				(RiteKind.AnchorBasic, new AnchorRite(), new GenericAnchorSigil()),
				(RiteKind.SummonBasic, new SummonRite(), new GenericSummonSigil()) }) {
				if (!RiteRecipes.IsKnown(kind)) {
					typeof(ModType).GetProperty("Mod").SetValue(rite, mod);
					rite.OnModLoad();
				}
				var recipe = RiteRecipes.Get(kind);
				var bill = new RiteBill(recipe.Offerings());
				int slot = 0;
				foreach (var (type, count) in bill.Items)
					p.inventory[slot++] = new Item(type, count);
				bool OnlyThese(CrystalData core) => RiteDiagram.PickAmong(RiteRecipes.All.Where(r => r.Part == recipe.Part).ToList(),
					r => r.WorkFilter == null, core, _ => true, r => RiteDiagram.HasOfferings(p, r)).Kind == kind;
				check(kind + " 六秒制四枚，不放阵核或放入对得上签名的晶体都可选", recipe.Standalone &&
					!recipe.NeedsCore && recipe.CoreOk == null && recipe.Time() && recipe.Site(null) &&
					recipe.DurationTicks == 360 && GenericRite.BatchSize == 4 && OnlyThese(default) && OnlyThese(dye)
					&& bill.TryPay(p) && p.inventory.All(i => i.IsAir));

				GenericSigilBase Equip(GenericSigilBase x)
				{
					var i = new Item(ItemID.Book);
					typeof(ModType<Item>).GetProperty("Entity").SetValue(x, i);
					typeof(Item).GetProperty("ModItem").SetValue(i, x);
					x.SetDefaults();
					return x;
				}
				GenericSigilBase Copy() => Equip((GenericSigilBase)Activator.CreateInstance(item.GetType()));
				Equip(item);
				var other = Copy();
				check(kind + " 普通秘印不查签名，空色同种可叠", !item.CanResonate && !item.Data.Residual && item.Data.Core.IsEmpty &&
					item.Data.Form == recipe.Form && item.Item.maxStack == Item.CommonMaxStack && item.CanStack(other.Item));
				item.Tint(dye);
				bool noMix = !item.CanStack(other.Item) && !item.CanStackInWorld(other.Item);
				var legacy = new TagCompound { ["data"] = new SigilData(new CrystalData(A.Fire, A.Order, 30, 2),
					recipe.Form, true).Save() };
				other.LoadData(legacy);
				using var stream = new MemoryStream();
				item.NetSend(new BinaryWriter(stream));
				stream.Position = 0;
				var peer = Copy();
				peer.NetReceive(new BinaryReader(stream));
				check(kind + " 旧残印保留颜色，异色分开，同色不同品质可叠，收发不变", noMix && !other.Data.Residual &&
					other.Data.Core.Has(A.Fire) && other.Data.Core.Has(A.Order) && item.CanStack(other.Item) &&
					other.CanStackInWorld(peer.Item) && peer.Data.Form == recipe.Form && !peer.Data.Residual);
			}

			var anchor = new AnchorPlayer();
			typeof(ModType<Player>).GetProperty("Entity").SetValue(anchor, p);
			Main.projectile = Enumerable.Repeat(new Projectile(), Main.maxProjectiles + 1).ToArray();
			Main.projectile[0] = new Projectile { active = true, type = ModContent.ProjectileType<AnchorProj>(),
				Center = p.Center + new Vector2(AnchorProj.Radius, 0) };
			p.noKnockback = p.noFallDmg = false;
			anchor.PostUpdateEquips();
			bool edge = p.noKnockback && p.noFallDmg;
			p.noKnockback = p.noFallDmg = false;
			Main.projectile[0].position.X++;
			anchor.PostUpdateEquips();
			check("稳足锚在圈内免摔伤和击退，圈外不再提供", edge && !p.noKnockback && !p.noFallDmg);
			DailyEffects(p, check);
		}
		finally {
			ResearchData.Notes = notes;
			ap.Initialize();
			ap.LoadData(save);
			(p.inventory, Main.projectile, p.noKnockback, p.noFallDmg, Main.hardMode) = state;
		}
	}

	private static void DailyEffects(Player p, Action<string, bool> check)
	{
		const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
		const int x = 145, y = 77;
		var slot = typeof(ModContent).Assembly.GetType("Terraria.ModLoader.ContentInstance`1")
			.MakeGenericType(typeof(BellPlayer)).GetProperty("Instance", flags);
		var parts = typeof(Player).GetField("modPlayers", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
		var original = (ModPlayer[])parts.GetValue(p);
		var tiles = (IList<ModTile>)typeof(TileLoader).GetField("tiles", flags).GetValue(null);
		var next = typeof(TileLoader).GetField("nextTile", flags);
		var cfg = ArcaneServerConfig.Instance;
		var cell = AuraGrid.CellOfTile(x, y);
		int index = AuraSystem.Grid.Index(cell.X, cell.Y);
		var before = (Main.dedServ, Main.netMode, cfg.AllowWorldChanges, aura: AuraSystem.Grid.Aura[index], mod: slot.GetValue(null),
			tiles.Count, tileId: next.GetValue(null), p.Center);
		try {
			Main.netMode = NetmodeID.SinglePlayer;
			Main.dedServ = true;
			p.Center = new Point(x, y).ToWorldCoordinates();
			var bell = new BellPlayer();
			typeof(ModType<Player>).GetProperty("Entity").SetValue(bell, p);
			typeof(ModPlayer).GetProperty("Index").SetValue(bell, (ushort)original.Length);
			parts.SetValue(p, original.Append(bell).ToArray());
			slot.SetValue(null, bell);
			var bellShot = new SummonProj();
			var proj = new Projectile { active = true, owner = p.whoAmI, Center = p.Center };
			typeof(ModType<Projectile>).GetProperty("Entity").SetValue(bellShot, proj);
			bellShot.SetDefaults();
			proj.timeLeft = SummonProj.AfterTicks;
			bellShot.AI();
			int Grab(int range)
			{
				int pixels = 40;
				var item = new Item(ItemID.Gel) { Center = p.Center + new Vector2(range * 16, 0) };
				new BellPickup().GrabRange(item, p, ref pixels);
				return pixels;
			}
			for (int tick = 0; tick < 239; tick++)
				bell.PostUpdate();
			bool collecting = Grab(40) == 40 * 16 && Grab(41) == 40;
			bell.PostUpdate();
			check("拾遗铃爆炸后，40 格内扩大拾取范围 4 秒", collecting && Grab(10) == 40);

			var herb = new RainlilyTile();
			ushort id = (ushort)(TileID.Count + tiles.Count);
			typeof(ModBlockType).GetProperty("Type").SetValue(herb, id);
			tiles.Add(herb);
			next.SetValue(null, TileID.Count + tiles.Count);
			foreach (int dx in new[] { 0, 8, 9 }) {
				Tile t = Main.tile[x + dx, y];
				t.ClearEverything();
				t.HasTile = true;
				t.TileType = id;
			}
			DomainFieldProj Plant()
			{
				var field = new DomainFieldProj();
				var bed = new Projectile { active = true, owner = p.whoAmI };
				typeof(ModType<Projectile>).GetProperty("Entity").SetValue(field, bed);
				field.SetDefaults();
				bed.Center = p.Center;
				return field;
			}
			int Stage(int dx) => HerbTileBase.Stage(Main.tile[x + dx, y]);
			AuraSystem.Grid.Aura[index] = 100;
			cfg.AllowWorldChanges = false;
			Plant().AI();
			bool closed = Stage(0) == 0;
			cfg.AllowWorldChanges = true;
			var garden = Plant();
			for (int tick = 0; tick < 600; tick++) garden.AI();
			bool first = Stage(0) == 1 && Stage(8) == 1 && Stage(9) == 0;
			garden.AI();
			check("苔庭在施放时和十秒后各催长一次，尊重服务器开关和范围", closed && first && Stage(0) == 2 && Stage(8) == 2 && Stage(9) == 0);

			var clients = (RemoteClient[])Netplay.Clients.Clone();
			var buffers = (MessageBuffer[])NetMessage.buffer.Clone();
			var world = (Main.myPlayer, p.dead, p.active, Main.tileFrameImportant);
			try {
				Array.Fill(Netplay.Clients, new RemoteClient());
				Array.Fill(NetMessage.buffer, new MessageBuffer());
				Main.tileFrameImportant = Main.tileFrameImportant.ToArray();
				Array.Resize(ref Main.tileFrameImportant, id + 1);
				Main.tileFrameImportant[id] = true;
				Main.tile[x, y].TileFrameX = 0;
				Main.netMode = NetmodeID.MultiplayerClient;
				Main.myPlayer = p.whoAmI;
				var client = Plant();
				client.AI();
				bool noClientGrowth = Stage(0) == 0;
				Main.netMode = NetmodeID.Server;
				Main.myPlayer = 255;
				p.active = true;
				var host = Plant();
				host.AI();
				p.Center += Vector2.UnitX * 90 * 16;
				using var stream = new MemoryStream();
				using var reader = new BinaryReader(stream);
				using var writer = new BinaryWriter(stream);
				writer.Write((byte)GlyphWorldUse.Grow);
				writer.Write((short)x);
				writer.Write((short)y);
				writer.Write((byte)8);
				writer.Write((byte)1);
				stream.Position = 0;
				GlyphWorldNet.Handle(reader, p.whoAmI);
				bool distantSpellDenied = Stage(0) == 1;
				for (int tick = 1; tick < 600; tick++) host.AI();
				stream.Position = 0;
				client.SendExtraAI(writer);
				stream.Position = 0;
				host.Projectile.ai[0] = 1;
				host.ReceiveExtraAI(reader);
				host.AI();
				check("远行时不能用字形隔空催长，已种下的苔庭仍由世界按时照料", noClientGrowth && distantSpellDenied && Stage(0) == 2);
				Main.tile[x, y].TileFrameX = 0;
				p.Center = host.Projectile.Center;
				p.dead = true;
				for (int tick = 601; tick < 1801; tick++) host.AI();
				check("原地续时不重置花期，施法者死亡后也能催长下一茬", Stage(0) == 2 && host.Projectile.timeLeft == 600);
				Main.netMode = NetmodeID.MultiplayerClient;
				Main.myPlayer = 1;
				var late = Plant();
				late.Projectile.ai[0] = host.Projectile.ai[0];
				stream.Position = 0;
				host.SendExtraAI(writer);
				stream.Position = 0;
				late.ReceiveExtraAI(reader);
				late.AI();
				check("后加入的玩家看到续时后的花园剩余时间", late.Projectile.timeLeft == host.Projectile.timeLeft - 1);
			}
			finally {
				clients.CopyTo(Netplay.Clients, 0);
				buffers.CopyTo(NetMessage.buffer, 0);
				(Main.myPlayer, p.dead, p.active, Main.tileFrameImportant) = world;
			}
		}
		finally {
			parts.SetValue(p, original);
			slot.SetValue(null, before.mod);
			for (int i = tiles.Count - 1; i >= before.Count; i--)
				tiles.RemoveAt(i);
			next.SetValue(null, before.tileId);
			foreach (int dx in new[] { 0, 8, 9 }) Main.tile[x + dx, y].ClearEverything();
			(Main.dedServ, Main.netMode, cfg.AllowWorldChanges, AuraSystem.Grid.Aura[index], p.Center) =
				(before.dedServ, before.netMode, before.AllowWorldChanges, before.aura, before.Center);
		}
	}
}
