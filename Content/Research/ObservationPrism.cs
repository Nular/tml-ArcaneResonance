using System;
using System.Collections.Generic;
using ArcaneResonance.Common;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Content.Glyphs;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace ArcaneResonance.Content.Research
{
	/// <summary>
	/// 观测棱镜 (chosen-design 3.1): hold the use button on a tile, liquid, dropped item, NPC or the open sky within
	/// 15 tiles for 1 second. First scan of a pool gives the full aspect points, then 50%, 25%, then nothing.
	/// Boss bodies and summon items also reveal one aspect of the boss signature into the codex.
	/// Observing certain subjects teaches a glyph or arcanum, mirrored like any other unlock.
	/// </summary>
	public sealed class ObservationPrism : ModItem
	{
		public const int ReadTicks = 60;

		private int progress, idle;
		private long anchor = -1;
		internal FieldStudy Preview { get; private set; }
		internal float ReadFraction => idle == 0 ? Math.Max(0, progress) / (float)ReadTicks : 0f;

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
			bool reading = player.itemAnimation > 0 && (player.channel || player.controlUseItem) && !player.mouseInterface;
			if (!reading) {
				if (++idle > 3)
					Reset();
				// Idle hover samples the same target as an active read, at most ten times per second.
				if (idle % 6 != 1 || player.mouseInterface || Main.playerInventory || ArcaneUi.AnyOpen)
					return;
			}
			else
				idle = 0;
			if (!ScanTargets.Find(player, Main.MouseWorld, out ScanTarget t)) {
				Preview = default;
				if (!reading)
					return;
				if (progress > 0 || anchor != -2)
					Main.NewText(ResearchText.Get("Scan.Nothing").Value, Color.Gray);
				progress = 0;
				anchor = -2; // say "nothing" once per press
				return;
			}
			Preview = t.Study.NewTo(player.Arcane());
			if (!reading)
				return;
			// A sprout can flower under the pointer while the button is still down.
			if (t.Anchor != anchor || (progress < 0 && Preview.Any)) {
				anchor = t.Anchor;
				progress = 0;
			}
			if (progress < 0)
				return; // this target is done; release or move to another one
			progress++;
			ReadFx(player.Center, t.Where, ReadFraction, Preview.Color);
			if (progress < ReadTicks)
				return;
			progress = -1;
			Complete(player, t);
			Preview = default;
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
			(int aspect, int amount)[] given = rp.RecordScan(t, out int before, out FieldStudy learned);
			if (before == 0 && t.Type >= 0)
				ResearchData.RaiseFirstScan(player, t.Type, (t.Anchor >> 40) == 1); // M4 T0 0-16 (anchor kind 1 = NPC, 2 = dropped item)
			Color gold = AspectRegistry.Get(AspectRegistry.Order).Color;
			if (given.Length > 0) {
				string text = ScanTargets.PointsText(given);
				Main.NewText(ResearchText.Format(before == 0 ? "Scan.Gain" : "Scan.Diminished", name, text), before == 0 ? gold : Color.LightGray);
				CombatText.NewText(new Rectangle((int)t.Where.X - 8, (int)t.Where.Y - 8, 16, 16), gold, text);
			}
			else if (!learned.Any)
				Main.NewText(ResearchText.Format("Scan.Exhausted", name), Color.Gray);
			var sound = given.Length > 0 ? SoundID.Item4 : SoundID.MenuTick;
			float strength = given.Length == 0 ? 0.3f : before == 0 ? 1f : 0.6f;
			if (learned.Any) {
				Color ink = Color.Lerp(learned.Color, Color.White, 0.4f);
				CombatText.NewText(player.Hitbox, ink, learned.Name);
				if (learned.Glyph != null)
					Main.NewText(FieldStudy.Learned(learned.Glyph.Id.ToString()), ink);
				if (learned.Slumber)
					Main.NewText(FieldStudy.Learned("Slumber"), gold);
				sound = SoundID.Item4 with { Pitch = 0.45f };
				strength = 1f;
			}
			// M2 A1: through SignatureClues, so the source is kept and the team share works; the store prints the line.
			if (t.ClueBoss >= 0 && t.ClueAspect >= 0)
				Common.Research.SignatureClues.Reveal(player, t.ClueBoss, t.ClueAspect, Common.Research.ClueSource.Scan);
			SoundEngine.PlaySound(sound, t.Where);
			DoneFx(player.Center, t.Where, strength, learned.Color);
		}

		/// <summary>While reading: a ring of motes closes around the target; a thin line of light from the prism. Client only.</summary>
		private static void ReadFx(Vector2 from, Vector2 to, float k, Color c)
		{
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
		private static void DoneFx(Vector2 from, Vector2 to, float strength, Color c)
		{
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

	// Above the pointer, leaving plant growth, pollen and NPC health text intact below it.
	public sealed class PrismHint : ModSystem
	{
		public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
		{
			int index = layers.FindIndex(l => l.Name == "Vanilla: Mouse Text");
			if (index >= 0)
				layers.Insert(index, new LegacyGameInterfaceLayer("ArcaneResonance: Prism", Draw, InterfaceScaleType.UI));
		}

		private static bool Draw()
		{
			Player player = Main.LocalPlayer;
			if (player.dead || player.mouseInterface || Main.playerInventory || Main.mapFullscreen || Main.hideUI || ArcaneUi.AnyOpen ||
				player.HeldItem.ModItem is not ObservationPrism prism || !prism.Preview.Any)
				return true;
			FieldStudy study = prism.Preview;
			string text = study.Hint;
			int icon = study.Glyph == null ? 0 : 24;
			float width = icon + UiDraw.Width(text, 1f);
			float x = Math.Clamp(Main.MouseScreen.X - width / 2f, 8, Math.Max(8, UiDraw.ScreenSize.X - width - 8));
			float y = Main.MouseScreen.Y - UiDraw.LineHeight(1f) - 22;
			if (y < 4)
				y = Main.MouseScreen.Y + 64;
			Color ink = Color.Lerp(study.Color, Color.White, 0.55f);
			UiDraw.Border(Main.spriteBatch, text, new Vector2(x + icon, y), ink);
			if (study.Glyph != null) {
				var center = new Vector2(x + 10, y + UiDraw.LineHeight(1f) * 0.5f);
				GlyphRunes.Draw(Main.spriteBatch, study.Glyph.Id, center + Vector2.One, Color.Black, 0f, 1.25f);
				GlyphRunes.Draw(Main.spriteBatch, study.Glyph.Id, center, ink, 0f, 1.25f);
			}
			if (prism.ReadFraction > 0)
				UiDraw.Rect(Main.spriteBatch, new Rectangle((int)x, (int)(y + UiDraw.LineHeight(1f)), (int)(width * prism.ReadFraction), 2), ink);
			return true;
		}
	}
}
