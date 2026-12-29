using System.Collections.Generic;
using System.IO;
using System.Linq;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Common.Net;
using ArcaneResonance.Common.Save;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Content.Alchemy
{
	/// <summary>
	/// Herb species ids carried in <see cref="SeedData.Species"/> (saved as is: append only, never renumber).
	/// 0 = not a hybridising herb (lingering plants).
	/// </summary>
	public static class HerbSpecies
	{
		public const byte None = 0;
		public const byte Emberbloom = 1, Mossbell = 2, Rainlily = 3;
		public const byte Smokedew = 4, Windbell = 5, Snowpuff = 6, Sandthorn = 7, Vineheart = 8;
		/// <summary>M3 T1: 蚀心苔 (wild on corrupt / crimson grass) and 枯荣花 (bred only, 藤心 x 蚀心苔).</summary>
		public const byte Gloommoss = 9, Witherbloom = 10;
		/// <summary>M3 T2-D: 圣辉兰 (wild on hallowed grass), 赤脉藤 (wild on crimson grass), 晨星花 (bred only, 圣辉兰 x 风铃草).</summary>
		public const byte Haloorchid = 11, Redvein = 12, Dawnstar = 13;

		/// <summary>Species of a cross. Fixed crosses first; otherwise one of the parents at random.</summary>
		public static byte Cross(byte a, byte b)
		{
			byte hybrid = Hybrid(a, b);
			return hybrid != None ? hybrid : Main.rand.NextBool() ? a : b;
		}

		internal static byte Hybrid(byte a, byte b)
		{
			if ((a == Emberbloom && b == Rainlily) || (a == Rainlily && b == Emberbloom))
				return Smokedew; // fire over water = smoke dew (plan.md 4.3: 蜂王 offering)
			if ((a == Vineheart && b == Gloommoss) || (a == Gloommoss && b == Vineheart))
				return Witherbloom; // life over void = the withering herb (M3 T1, the 枯荣轮转 offering)
			// M3 T2-D: the crimson dark parent crosses to the withering herb too (a crimson-only world has no other dark parent in reach).
			if ((a == Vineheart && b == Redvein) || (a == Redvein && b == Vineheart))
				return Witherbloom;
			// M3 T2-D: light over air = the morning star flower (the one light-side cross).
			if ((a == Haloorchid && b == Windbell) || (a == Windbell && b == Haloorchid))
				return Dawnstar;
			return None;
		}

		private static readonly Dictionary<byte, int> seedOf = new();

		/// <summary>Seed item type of a species, or 0. Filled from the herb tiles in PostSetupContent.</summary>
		public static int SeedType(byte species) => seedOf.TryGetValue(species, out int t) ? t : 0;

		internal static void Build()
		{
			seedOf.Clear();
			foreach (ModTile t in ModContent.GetContent<ModTile>())
				if (t is HerbTileBase h && h.Species != None)
					seedOf[h.Species] = h.Seed;
		}

		internal static void Clear() => seedOf.Clear();
	}

	/// <summary>
	/// Trait bits of <see cref="SeedData.TraitMask"/> (chosen-design 3.2: 产量 / 喜月相 / 耐光; plus vigour).
	///   Bountiful  +1 herb when picked
	///   Moonlit    growth x2 at night
	///   Shade      growth x1.5 below the surface layer
	///   Vigor      growth x1.5 always
	/// Inheritance: a bit both parents have is kept; a bit one parent has passes at 50%; 1 in 6 crosses gains one random new bit.
	/// shortcut: the "aspect bias" trait of the design is not done (it needs data on the picked herb item too); add it with M3 herb items.
	/// </summary>
	public static class HerbTraits
	{
		public const int Bountiful = 0, Moonlit = 1, Shade = 2, Vigor = 3, Count = 4;
		public const byte Mask = (1 << Count) - 1;
		private static readonly string[] keys = { "Bountiful", "Moonlit", "Shade", "Vigor" };

		public static float Growth(in SeedData d, int j)
		{
			float k = 1f;
			if (d.HasTrait(Moonlit) && !Main.dayTime)
				k *= 2f;
			if (d.HasTrait(Shade) && j > Main.worldSurface)
				k *= 1.5f;
			if (d.HasTrait(Vigor))
				k *= 1.5f;
			return k;
		}

		public static SeedData Cross(in SeedData a, in SeedData b)
		{
			int mask = 0;
			for (int bit = 0; bit < Count; bit++) {
				bool ha = a.HasTrait(bit), hb = b.HasTrait(bit);
				if ((ha && hb) || ((ha || hb) && Main.rand.NextBool()))
					mask |= 1 << bit;
			}
			if (Main.rand.NextBool(6))
				mask |= 1 << Main.rand.Next(Count);
			int gen = System.Math.Min(255, System.Math.Max(a.Generation, b.Generation) + 1);
			return new SeedData(HerbSpecies.Cross(a.Species, b.Species), (byte)(mask & Mask), (byte)gen);
		}

		public static string Describe(byte mask)
		{
			var names = new List<string>();
			for (int bit = 0; bit < Count; bit++)
				if ((mask & (1 << bit)) != 0)
					names.Add(AlchemyText.Get("Herb.Trait." + keys[bit]).Value);
			return names.Count == 0 ? AlchemyText.Get("Herb.Trait.None").Value : string.Join(", ", names);
		}

		/// <summary>True when the data is worth storing (anything but a wild generation-0 seed with no traits).</summary>
		public static bool Special(in SeedData d) => d.TraitMask != 0 || d.Generation != 0;
	}

	/// <summary>Per-plant data: the seed it grew from, and (once pollinated) the cross seed it will drop.</summary>
	public readonly record struct PlantData(SeedData Seed, SeedData Pollen)
	{
		public bool Pollinated => Pollen.Species != HerbSpecies.None;
	}

	/// <summary>
	/// Data of planted herbs that is not just "wild seed" (traits, generation, pollen), keyed by tile.
	/// Server / single player owns it. World save "b.garden" v1; full list in the world data packet for joining clients,
	/// single changes through <see cref="AlchemyMsg.PlantData"/>. Plants without an entry are wild generation-0 plants.
	/// Entries whose tile is no longer a herb are pruned every 10 seconds.
	/// </summary>
	public sealed class HerbGardenSystem : ModSystem
	{
		public const int SaveVersion = 1;
		public const string SaveKey = "b.garden";
		/// <summary>shortcut: a hard cap so the world-data packet stays small; past it new special plants grow as wild. Raise with a per-region sync if gardens get huge.</summary>
		public const int MaxEntries = 4000;

		private static readonly Dictionary<Point16, PlantData> plants = new();

		public static bool TryGet(int i, int j, out PlantData data) => plants.TryGetValue(new Point16(i, j), out data);

		/// <summary>Seed data of the plant at (i, j); a wild seed of that species when there is no entry.</summary>
		public static SeedData SeedAt(int i, int j, byte species) =>
			plants.TryGetValue(new Point16(i, j), out PlantData d) ? d.Seed : new SeedData(species, 0, 0);

		public override void OnModLoad()
		{
			ArcaneNet.Register(AlchemyMsg.PlantSeed, NetReceiver.Server, (r, from) => {
				int x = r.ReadInt16(), y = r.ReadInt16();
				ServerPlant(from, x, y, SeedData.Read(r));
			});
			ArcaneNet.Register(AlchemyMsg.PlantData, NetReceiver.Client, (r, from) => ReadChange(r));
		}

		public override void PostSetupContent() => HerbSpecies.Build();

		public override void Unload()
		{
			plants.Clear();
			HerbSpecies.Clear();
		}

		public override void ClearWorld() => plants.Clear();

		// ---------- server / single player ----------

		private static bool FlowerAt(int x, int y, out SeedData seed)
		{
			seed = default;
			if (!WorldGen.InWorld(x, y, 1))
				return false;
			Tile t = Main.tile[x, y];
			if (!t.HasTile || t.IsActuated || TileLoader.GetTile(t.TileType) is not HerbTileBase herb ||
				herb.Species == HerbSpecies.None || HerbTileBase.Stage(t) < HerbTileBase.MatureStage)
				return false;
			seed = SeedAt(x, y, herb.Species);
			return true;
		}

		private static IEnumerable<(Point16 at, SeedData seed)> Neighbours(Point16 at)
		{
			for (int dy = -1; dy <= 1; dy++)
				for (int dx = -2; dx <= 2; dx++)
					if ((dx != 0 || dy != 0) && FlowerAt(at.X + dx, at.Y + dy, out SeedData seed))
						yield return (new Point16(at.X + dx, at.Y + dy), seed);
		}

		// Natural pollination takes one neighbour. Gust reverses this: aim at one donor to reach all neighbours.
		internal static void NaturalPollination(int i, int j, byte species)
		{
			if (TryGet(i, j, out PlantData mine) && mine.Pollinated)
				return;
			SeedData self = SeedAt(i, j, species);
			foreach (var donor in Neighbours(new Point16(i, j))) {
				Set(i, j, new PlantData(self, HerbTraits.Cross(self, donor.seed)), donor.at);
				return;
			}
		}

		internal static void ScatterPollen(int cx, int cy, int radius)
		{
			Point16 donor = default;
			SeedData seed = default;
			int nearest = int.MaxValue;
			for (int dx = -radius; dx <= radius; dx++) {
				for (int dy = -radius; dy <= radius; dy++) {
					int d = dx * dx + dy * dy;
					if (d >= nearest || !FlowerAt(cx + dx, cy + dy, out SeedData candidate))
						continue;
					nearest = d;
					donor = new Point16(cx + dx, cy + dy);
					seed = candidate;
				}
			}
			if (nearest == int.MaxValue)
				return;
			foreach (var (at, other) in Neighbours(donor)) {
				// A stray natural cross shouldn't block the player from breeding a new species.
				// Repeated casts over an established pairing keep the same inherited traits.
				if (plants.TryGetValue(at, out PlantData plant) && plant.Pollinated) {
					byte hybrid = HerbSpecies.Hybrid(seed.Species, other.Species);
					if (hybrid == HerbSpecies.None || hybrid == plant.Pollen.Species)
						continue;
				}
				Set(at.X, at.Y, new PlantData(other, HerbTraits.Cross(other, seed)), donor);
			}
		}

		public static void Set(int i, int j, PlantData data) => Set(i, j, data, null);

		private static void Set(int i, int j, PlantData data, Point16? donor)
		{
			var at = new Point16(i, j);
			if (!plants.ContainsKey(at) && plants.Count >= MaxEntries)
				return;
			plants[at] = data;
			Broadcast(at, data, donor);
		}

		public static void Remove(int i, int j)
		{
			var at = new Point16(i, j);
			if (plants.Remove(at))
				Broadcast(at, null);
		}

		private static void Broadcast(Point16 at, PlantData? data, Point16? donor = null)
		{
			if (Main.netMode != NetmodeID.Server) {
				if (donor.HasValue)
					PollenFx(donor.Value, at);
				return;
			}
			ModPacket p = ArcaneNet.Start(AlchemyMsg.PlantData);
			WriteChange(p, at, data, donor ?? at);
			p.Send();
		}

		// Only live changes carry the short flight from the donor. Loading or joining never replays it.
		internal static void WriteChange(BinaryWriter p, Point16 at, PlantData? data, Point16 donor)
		{
			p.Write(at.X);
			p.Write(at.Y);
			p.Write(data.HasValue);
			if (data.HasValue) {
				data.Value.Seed.Write(p);
				data.Value.Pollen.Write(p);
				if (data.Value.Pollinated) {
					p.Write((sbyte)(donor.X - at.X));
					p.Write((sbyte)(donor.Y - at.Y));
				}
			}
		}

		internal static void ReadChange(BinaryReader r)
		{
			var at = new Point16(r.ReadInt16(), r.ReadInt16());
			if (!r.ReadBoolean()) {
				plants.Remove(at);
				return;
			}
			var data = new PlantData(SeedData.Read(r), SeedData.Read(r));
			plants[at] = data;
			if (data.Pollinated)
				PollenFx(new Point16(at.X + r.ReadSByte(), at.Y + r.ReadSByte()), at);
		}

		private static void PollenFx(Point16 from, Point16 to)
		{
			if (Main.dedServ)
				return;
			Vector2 a = new(from.X * 16 + 8, from.Y * 16 + 3);
			Vector2 b = new(to.X * 16 + 8, to.Y * 16 + 3);
			Vector2 screen = a - Main.screenPosition;
			if (screen.X < -64 || screen.X > Main.screenWidth + 64 || screen.Y < -64 || screen.Y > Main.screenHeight + 64)
				return;
			Vector2 middle = (a + b) * 0.5f;
			float radius = (a - middle).Length();
			float intensity = FxSafety.Intensity(Main.myPlayer, middle, radius + 8f);
			int n = FxQuality.Particles(5);
			for (int k = 0; k < n; k++) {
				int life = 18 + k * 3;
				FxParticles.Spawn(new FxParticle {
					Position = a, Anchor = middle, Radius = radius, Angle = (a - middle).ToRotation(),
					AngularSpeed = (a.X < b.X ? MathHelper.Pi : -MathHelper.Pi) / life,
					Motion = FxMotion.Orbit, MaxLife = life, Scale = 0.16f, ScaleEnd = 0.24f,
					Color = k % 2 == 0 ? new Color(255, 222, 90) : new Color(190, 255, 148),
					Sprite = k % 2 == 0 ? FxSprite.Spark : FxSprite.Glow, Glow = true, Intensity = intensity,
				});
			}
		}

		/// <summary>Client side of planting a special seed: tells the server what the new plant grew from.</summary>
		public static void RequestPlant(int i, int j, SeedData seed)
		{
			if (Main.netMode == NetmodeID.SinglePlayer) {
				ServerPlant(Main.myPlayer, i, j, seed);
				return;
			}
			ModPacket p = ArcaneNet.Start(AlchemyMsg.PlantSeed);
			p.Write((short)i);
			p.Write((short)j);
			seed.Write(p);
			p.Send();
		}

		/// <summary>
		/// Checks: the tile is a stage-0 herb of the claimed species, it has no entry yet, the sender is within 30 tiles.
		/// shortcut: the server cannot see the client's seed item, so a modified client could claim traits it does not own.
		/// Traits only change growth speed and yield, so this is accepted for M2.
		/// </summary>
		private static void ServerPlant(int from, int x, int y, SeedData seed)
		{
			if (!WorldGen.InWorld(x, y, 2) || from < 0 || from >= Main.maxPlayers)
				return;
			Player p = Main.player[from];
			Tile t = Main.tile[x, y];
			if (!p.active || p.Distance(new Microsoft.Xna.Framework.Vector2(x * 16 + 8, y * 16 + 8)) > 30 * 16 || !t.HasTile)
				return;
			if (TileLoader.GetTile(t.TileType) is not HerbTileBase herb || herb.Species == HerbSpecies.None || herb.Species != seed.Species)
				return;
			if (HerbTileBase.Stage(t) != 0 || plants.ContainsKey(new Point16(x, y)))
				return;
			Set(x, y, new PlantData(new SeedData(seed.Species, (byte)(seed.TraitMask & HerbTraits.Mask), seed.Generation), default));
		}

		public override void PostUpdateWorld()
		{
			if (Main.GameUpdateCount % 600 != 0 || plants.Count == 0)
				return;
			List<Point16> gone = null;
			foreach (Point16 at in plants.Keys) {
				Tile t = Main.tile[at.X, at.Y];
				if (!t.HasTile || TileLoader.GetTile(t.TileType) is not HerbTileBase)
					(gone ??= new List<Point16>()).Add(at);
			}
			if (gone != null)
				foreach (Point16 at in gone)
					Remove(at.X, at.Y);
		}

		// ---------- save / sync ----------

		public override void SaveWorldData(TagCompound tag)
		{
			ArcaneSave.Write(tag, SaveKey, SaveVersion, t => t["plants"] = plants.Select(kv => new TagCompound {
				["x"] = kv.Key.X,
				["y"] = kv.Key.Y,
				["seed"] = kv.Value.Seed.Save(),
				["pollen"] = kv.Value.Pollen.Save(),
			}).ToList());
		}

		public override void LoadWorldData(TagCompound tag)
		{
			plants.Clear();
			ArcaneSave.Read(tag, SaveKey, SaveVersion, t => {
				foreach (TagCompound e in t.GetList<TagCompound>("plants")) {
					if (plants.Count >= MaxEntries)
						break;
					plants[new Point16(e.GetShort("x"), e.GetShort("y"))] =
						new PlantData(SeedData.Load(e.GetCompound("seed")), SeedData.Load(e.GetCompound("pollen")));
				}
			});
		}

		public override void NetSend(BinaryWriter writer)
		{
			writer.Write((ushort)plants.Count);
			foreach (var kv in plants) {
				writer.Write(kv.Key.X);
				writer.Write(kv.Key.Y);
				kv.Value.Seed.Write(writer);
				kv.Value.Pollen.Write(writer);
			}
		}

		public override void NetReceive(BinaryReader reader)
		{
			plants.Clear();
			int n = System.Math.Min((int)reader.ReadUInt16(), MaxEntries);
			for (int k = 0; k < n; k++) {
				var at = new Point16(reader.ReadInt16(), reader.ReadInt16());
				plants[at] = new PlantData(SeedData.Read(reader), SeedData.Read(reader));
			}
		}
	}
}
