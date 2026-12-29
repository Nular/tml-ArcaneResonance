using System.Collections.Generic;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Common.Research;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Alchemy
{
	/// <summary>黄铜坩埚 state: three aspects, 30 points; brews and transmutations cost mana (CrucibleNet).</summary>
	public sealed class BrassCrucibleTE : CrucibleTE
	{
		public override int MaxAspects => 3;
		public override int Capacity => 30;
		public override bool Brass => true;
		protected override int TileType => ModContent.TileType<BrassCrucibleTile>();
	}

	/// <summary>黄铜坩埚 (2x2): clay pot rules with 3 aspects, three-aspect brews and same-tier transmutation (chosen-design 3.2).</summary>
	public sealed class BrassCrucibleTile : CrucibleTileBase
	{
		protected override CrucibleTE Entity => ModContent.GetInstance<BrassCrucibleTE>();
		protected override int ItemType => ModContent.ItemType<BrassCrucibleItem>();
		protected override Color MapColor => new(210, 160, 70);

		public override void SetStaticDefaults()
		{
			base.SetStaticDefaults();
			DustType = DustID.Copper;
		}
	}

	public sealed class BrassCrucibleItem : ModItem
	{
		public override void SetDefaults()
		{
			Item.DefaultToPlaceableTile(ModContent.TileType<BrassCrucibleTile>());
			Item.width = 28;
			Item.height = 24;
			Item.rare = ItemRarityID.Green;
			Item.value = Item.sellPrice(silver: 60);
		}

		public override void AddRecipes()
		{
			// Brass = copper + zinc. A world has either copper or tin, so either bar works.
			foreach (int bar in new[] { ItemID.CopperBar, ItemID.TinBar })
				CreateRecipe()
					.AddIngredient(ModContent.ItemType<ClayCrucibleItem>())
					.AddIngredient(bar, 10)
					.AddRecipeGroup(RecipeGroupID.IronBar, 3)
					.AddTile(TileID.Anvils)
					.AddCondition(ResearchConditions.Unlocked(B1ResearchIds.BrassCrucible))
					.Register();
		}
	}

	/// <summary>
	/// Same-tier transmutation pairs (3 in, 1 out; never across a boss tier). Each entry turns into its partner.
	/// shortcut: a fixed list of vanilla ore / bar pairs; other mods' ores are not included.
	/// </summary>
	public static class TransmuteTable
	{
		private static readonly Dictionary<int, int> pairs = new();

		private static void Pair(int a, int b)
		{
			pairs[a] = b;
			pairs[b] = a;
		}

		private static void Ensure()
		{
			if (pairs.Count > 0)
				return;
			Pair(ItemID.CopperOre, ItemID.TinOre);
			Pair(ItemID.IronOre, ItemID.LeadOre);
			Pair(ItemID.SilverOre, ItemID.TungstenOre);
			Pair(ItemID.GoldOre, ItemID.PlatinumOre);
			Pair(ItemID.DemoniteOre, ItemID.CrimtaneOre);
			Pair(ItemID.CopperBar, ItemID.TinBar);
			Pair(ItemID.IronBar, ItemID.LeadBar);
			Pair(ItemID.SilverBar, ItemID.TungstenBar);
			Pair(ItemID.GoldBar, ItemID.PlatinumBar);
			Pair(ItemID.DemoniteBar, ItemID.CrimtaneBar);
			Pair(ItemID.ShadowScale, ItemID.TissueSample);
		}

		internal static IEnumerable<int> Inputs { get { Ensure(); return pairs.Keys; } }

		public static bool TryGet(int type, out int result)
		{
			Ensure();
			return pairs.TryGetValue(type, out result);
		}
	}

	/// <summary>
	/// Client-only brew / transmute visuals of the brass crucible: a flat three-ring circle opens over the rim, a standing hexagram
	/// rises out of the pot and fades, sparks spiral up. Lines only, no fill; drawn behind NPCs; brightness through FxSafety.Intensity,
	/// segments and particle counts through FxQuality. Transmutation draws in order-gold with a square instead of the hexagram.
	/// </summary>
	public sealed class BrassFx : ModSystem
	{
		private const int Life = 70;
		private static readonly Vector2 Flat = new(1f, 0.32f);

		private static readonly MagicCircle RimCircle = new MagicCircle()
			.Ring(46f, 2f)
			.Ticks(18, 38f, 44f, 1.5f, spin: 0.8f)
			.Ring(32f, 1.5f, alpha: 0.7f)
			.Star(6, 2, 30f, 1.5f, spin: -0.6f)
			.Runes(6, 22f, 0.7f, spin: 1f);

		private static readonly MagicCircle Rising = new MagicCircle()
			.Ring(22f, 1.5f)
			.Star(6, 2, 20f, 1.5f, spin: 1.2f);

		private static readonly MagicCircle RisingSquare = new MagicCircle()
			.Ring(22f, 1.5f)
			.Polygon(4, 20f, 1.5f, spin: 1.2f)
			.Polygon(4, 14f, 1f, spin: -1.6f, phase: MathHelper.PiOver4);

		private struct Flash
		{
			public Vector2 Pos;
			public Color Color;
			public bool Transmute;
			public int Age;
		}

		private static readonly List<Flash> flashes = new();

		public override void Load()
		{
			if (!Main.dedServ)
				FxSystem.DrawWorldBehindNPCs += Draw;
		}

		public override void Unload()
		{
			if (!Main.dedServ)
				FxSystem.DrawWorldBehindNPCs -= Draw;
			flashes.Clear();
		}

		public override void OnWorldUnload() => flashes.Clear();

		/// <summary>Client: start one flash over a pot (at = rim position).</summary>
		public static void Play(Vector2 at, Color color, bool transmute)
		{
			if (Main.dedServ)
				return;
			if (flashes.Count < 16)
				flashes.Add(new Flash { Pos = at, Color = color, Transmute = transmute });
			SoundEngine.PlaySound((transmute ? SoundID.Item29 : SoundID.Item4) with { Volume = 0.6f, Pitch = transmute ? -0.2f : 0.1f }, at);
			float k = FxSafety.Intensity(Main.myPlayer, at, 48f);
			int n = FxQuality.Particles(28);
			for (int i = 0; i < n; i++)
				FxParticles.Spawn(new FxParticle {
					Anchor = at,
					Squash = Flat,
					Velocity = new Vector2(0f, -Main.rand.NextFloat(0.8f, 1.8f)),
					Angle = MathHelper.TwoPi * i / n,
					AngularSpeed = 0.09f,
					Radius = Main.rand.NextFloat(10f, 40f),
					Scale = 0.35f,
					ScaleEnd = 0f,
					Color = i % 3 == 0 ? Color.White : color,
					Glow = true,
					MaxLife = 45 + Main.rand.Next(20),
					Motion = FxMotion.Spiral,
					Sprite = i % 2 == 0 ? FxSprite.Spark : FxSprite.Glow,
					Intensity = k,
				});
		}

		public override void PostUpdateEverything()
		{
			if (Main.dedServ)
				return;
			for (int i = flashes.Count - 1; i >= 0; i--) {
				Flash f = flashes[i];
				if (++f.Age >= Life) {
					flashes.RemoveAt(i);
					continue;
				}
				flashes[i] = f;
				Lighting.AddLight(f.Pos, f.Color.ToVector3() * 0.5f * (1f - f.Age / (float)Life));
			}
		}

		private static void Draw()
		{
			if (flashes.Count == 0 || !FxPrim.Ready)
				return;
			float time = Main.GlobalTimeWrappedHourly;
			FxPrim.Begin();
			foreach (Flash f in flashes) {
				float t = f.Age / (float)Life;
				float fade = t < 0.2f ? 1f : 1f - (t - 0.2f) / 0.8f;
				float k = FxSafety.Intensity(Main.myPlayer, f.Pos, 48f) * fade;
				Color c = FxColor.Glow(f.Color, k * 0.8f);
				RimCircle.DrawLines(f.Pos, time, 1f, MathHelper.Clamp(t * 3f, 0f, 1f), c, Flat);
				Vector2 up = f.Pos - new Vector2(0f, 10f + 50f * t);
				(f.Transmute ? RisingSquare : Rising).DrawLines(up, time, 1f + 0.4f * t, 1f, FxColor.Glow(Color.Lerp(f.Color, Color.White, 0.4f), k * 0.6f), Vector2.One);
			}
			FxPrim.Flush();
			SpriteBatch sb = Main.spriteBatch;
			FxDraw.BeginWorld(sb);
			foreach (Flash f in flashes) {
				float t = f.Age / (float)Life;
				float k = FxSafety.Intensity(Main.myPlayer, f.Pos, 48f) * (1f - t);
				RimCircle.DrawRunes(sb, f.Pos, time, 1f, MathHelper.Clamp(t * 3f, 0f, 1f), FxColor.Glow(f.Color, k * 0.7f), Flat);
			}
			sb.End();
		}
	}
}
