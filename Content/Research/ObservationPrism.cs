using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Research
{
	/// <summary>
	/// 观测棱镜 (chosen-design 3.1): hold the use button on a tile, liquid, dropped item, NPC or the open sky within
	/// 15 tiles for 1 second. First scan of a pool gives the full aspect points, then 50%, 25%, then nothing.
	/// Boss bodies and summon items also reveal one aspect of the boss signature into the codex.
	/// Personal data, local client only; nothing is synced.
	/// </summary>
	public sealed class ObservationPrism : ModItem
	{
		public const int ReadTicks = 60;

		private int progress, idle;
		private long anchor = -1;

		public override void SetDefaults()
		{
			Item.width = 32;
			Item.height = 32;
			Item.useStyle = ItemUseStyleID.HoldUp;
			Item.useTime = 12;
			Item.useAnimation = 12;
			Item.autoReuse = true;
			Item.channel = true;
			Item.noMelee = true;
			Item.useTurn = true;
			Item.rare = ItemRarityID.Blue;
			Item.value = Item.sellPrice(silver: 20);
		}

		public override bool? UseItem(Player player) => true;

		public override void HoldItem(Player player)
		{
			if (player.whoAmI != Main.myPlayer || Main.dedServ)
				return;
			bool using_ = player.itemAnimation > 0 && (player.channel || player.controlUseItem) && !player.mouseInterface;
			if (!using_) {
				if (++idle > 3)
					Reset();
				return;
			}
			idle = 0;
			if (!ScanTargets.Find(player, Main.MouseWorld, out ScanTarget t)) {
				if (progress > 0 || anchor != -2)
					Main.NewText(ResearchText.Get("Scan.Nothing").Value, Color.Gray);
				progress = 0;
				anchor = -2; // say "nothing" once per press
				return;
			}
			if (t.Anchor != anchor) {
				anchor = t.Anchor;
				progress = 0;
			}
			if (progress < 0)
				return; // this target is done; release or move to another one
			progress++;
			ReadFx(player.Center, t.Where, progress / (float)ReadTicks);
			if (progress < ReadTicks)
				return;
			progress = -1;
			Complete(player, t);
		}

		private void Reset()
		{
			progress = 0;
			anchor = -1;
		}

		private static void Complete(Player player, in ScanTarget t)
		{
			ResearchPlayer rp = player.Research();
			string name = ScanTargets.DisplayName(t.Key);
			(int aspect, int amount)[] given = rp.RecordScan(t, out int before);
			if (before == 0 && t.Type >= 0)
				ResearchData.RaiseFirstScan(player, t.Type, (t.Anchor >> 40) == 1); // M4 T0 0-16 (anchor kind 1 = NPC, 2 = dropped item)
			Color gold = AspectRegistry.Get(AspectRegistry.Order).Color;
			if (given.Length == 0)
				Main.NewText(ResearchText.Format("Scan.Exhausted", name), Color.Gray);
			else {
				string text = ScanTargets.PointsText(given);
				Main.NewText(ResearchText.Format(before == 0 ? "Scan.Gain" : "Scan.Diminished", name, text), before == 0 ? gold : Color.LightGray);
				CombatText.NewText(new Rectangle((int)t.Where.X - 8, (int)t.Where.Y - 8, 16, 16), gold, text);
			}
			// M2 A1: through SignatureClues, so the source is kept and the team share works; the store prints the line.
			if (t.ClueBoss >= 0 && t.ClueAspect >= 0)
				Common.Research.SignatureClues.Reveal(player, t.ClueBoss, t.ClueAspect, Common.Research.ClueSource.Scan);
			SoundEngine.PlaySound(given.Length > 0 ? SoundID.Item4 : SoundID.MenuTick, t.Where);
			DoneFx(player.Center, t.Where, given.Length > 0 ? (before == 0 ? 1f : 0.6f) : 0.3f);
		}

		/// <summary>While reading: a ring of motes closes around the target; a thin line of light from the prism. Client only.</summary>
		private static void ReadFx(Vector2 from, Vector2 to, float k)
		{
			Color c = AspectRegistry.Get(AspectRegistry.Order).Color;
			float angle = k * MathHelper.TwoPi - MathHelper.PiOver2;
			for (int s = 0; s < 2; s++) {
				FxParticles.Spawn(new FxParticle {
					Position = to + angle.ToRotationVector2() * 18f,
					Velocity = Vector2.Zero,
					Scale = 0.14f,
					ScaleEnd = 0.04f,
					Color = c,
					Glow = true,
					MaxLife = 18,
					Sprite = FxSprite.Glow,
					Layer = FxLayer.BehindProjectiles,
				});
				angle += MathHelper.Pi; // two arms
			}
			if (Main.GameUpdateCount % 4 == 0) {
				FxParticles.Spawn(new FxParticle {
					Position = Vector2.Lerp(from, to, Main.rand.NextFloat()),
					Velocity = (to - from).SafeNormalize(Vector2.Zero) * 2f,
					Drag = 0.92f,
					Scale = 0.1f,
					ScaleEnd = 0f,
					Color = c,
					Glow = true,
					MaxLife = 14,
					Sprite = FxSprite.Glow,
					Layer = FxLayer.BehindProjectiles,
				});
			}
			Lighting.AddLight(to, c.ToVector3() * 0.3f * k);
		}

		/// <summary>A line of motes from the prism to the target and a small burst there. Client only.</summary>
		private static void DoneFx(Vector2 from, Vector2 to, float strength)
		{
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
