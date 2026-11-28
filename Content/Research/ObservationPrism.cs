using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Common.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Research
{
	/// <summary>
	/// 观测棱镜: point at a scannable tile (slice: a placed torch) within 15 tiles and use it.
	/// The first scan of a kind adds its aspect points. Personal data, local client only.
	/// </summary>
	public sealed class ObservationPrism : ModItem
	{
		private const float Range = 15 * 16f;

		public static LocalizedText ScanGain { get; private set; }
		public static LocalizedText ScanKnown { get; private set; }
		public static LocalizedText ScanNothing { get; private set; }

		public override void SetStaticDefaults()
		{
			ScanGain = this.GetLocalization("ScanGain");
			ScanKnown = this.GetLocalization("ScanKnown");
			ScanNothing = this.GetLocalization("ScanNothing");
		}

		public override void SetDefaults()
		{
			Item.width = 32;
			Item.height = 32;
			Item.useStyle = ItemUseStyleID.HoldUp;
			Item.useTime = 40;
			Item.useAnimation = 40;
			Item.rare = ItemRarityID.Blue;
			Item.UseSound = SoundID.Item4;
			Item.value = Item.sellPrice(silver: 20);
		}

		public override bool? UseItem(Player player)
		{
			if (player.whoAmI != Main.myPlayer || !player.ItemAnimationJustStarted)
				return null;

			Vector2 target = Main.MouseWorld;
			if (Vector2.Distance(player.Center, target) > Range) {
				Main.NewText(ScanNothing.Value, Color.Gray);
				return true;
			}
			int i = (int)(target.X / 16f), j = (int)(target.Y / 16f);
			if (!WorldGen.InWorld(i, j) || !Main.tile[i, j].HasTile || !ResearchData.TileTargets.TryGetValue(Main.tile[i, j].TileType, out ScanTarget scan)) {
				Main.NewText(ScanNothing.Value, Color.Gray);
				return true;
			}

			Vector2 tileCenter = new(i * 16 + 8, j * 16 + 8);
			ArcanePlayer ap = player.Arcane();
			if (!ap.Scanned.Add(scan.Key)) {
				Main.NewText(ScanKnown.Value, Color.Gray);
				ScanFx(player.Center, tileCenter, 0.4f);
				return true;
			}
			string text = "";
			foreach ((int aspect, int amount) in scan.Points) {
				ap.AspectPoints.Add(aspect, amount);
				text += $" {AspectRegistry.Get(aspect).DisplayName.Value}+{amount}";
			}
			Main.NewText(ScanGain.Format(text.Trim()), AspectRegistry.Get(AspectRegistry.Order).Color);
			CombatText.NewText(new Rectangle(i * 16, j * 16, 16, 16), AspectRegistry.Get(AspectRegistry.Order).Color, text.Trim());
			ScanFx(player.Center, tileCenter, 1f);
			return true;
		}

		/// <summary>A line of motes from the prism to the target and a small burst there. Client only.</summary>
		private static void ScanFx(Vector2 from, Vector2 to, float strength)
		{
			if (Main.dedServ)
				return;
			Color c = AspectRegistry.Get(AspectRegistry.Order).Color;
			int n = FxQuality.Particles((int)(16 * strength));
			for (int k = 0; k < n; k++) {
				Vector2 p = Vector2.Lerp(from, to, k / (float)n);
				FxParticles.Spawn(new FxParticle {
					Position = p,
					Velocity = Main.rand.NextVector2Circular(0.4f, 0.4f),
					Drag = 0.95f,
					Scale = 0.12f,
					ScaleEnd = 0f,
					Color = c,
					Glow = true,
					MaxLife = 20 + k,
					Sprite = FxSprite.Glow,
					Layer = FxLayer.BehindProjectiles,
				});
			}
			FxParticles.Burst(to, (int)(20 * strength), 2.5f, c, 0.3f, 24, layer: FxLayer.BehindProjectiles);
			Lighting.AddLight(to, c.ToVector3() * 0.8f);
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ItemID.Glass, 5)
				.AddRecipeGroup(RecipeGroupID.IronBar, 2)
				.AddTile(TileID.WorkBenches)
				.Register();
		}
	}
}
