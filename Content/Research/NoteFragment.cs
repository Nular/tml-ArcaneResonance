using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Common.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Research
{
	/// <summary>
	/// 笔记残页 (plan.md 4.2 A1 "学者卖笔记残页"). Reading one uncovers the next hidden tier 2 note (its Fragment id is
	/// unlocked, which the server sees through ArcanePlayer's research sync). With every note uncovered it gives
	/// 3 points of a random base aspect instead, so a spare page is never wasted.
	/// </summary>
	public sealed class NoteFragment : ModItem
	{
		public const int SparePoints = 3;

		public override void SetDefaults()
		{
			Item.width = 24;
			Item.height = 24;
			Item.maxStack = 30;
			Item.useStyle = ItemUseStyleID.HoldUp;
			Item.useTime = 30;
			Item.useAnimation = 30;
			Item.consumable = true;
			Item.noMelee = true;
			Item.rare = ItemRarityID.Blue;
			Item.value = Item.buyPrice(silver: 75);
			Item.UseSound = SoundID.Item1;
		}

		public override bool? UseItem(Player player)
		{
			if (player.whoAmI != Main.myPlayer || !player.ItemAnimationJustStarted)
				return true;
			ArcanePlayer ap = player.Arcane();
			foreach (ResearchNote note in ResearchData.Notes) {
				if (note.Fragment == null || ap.IsUnlocked(note.Fragment))
					continue;
				ap.Unlock(note.Fragment);
				Main.NewText(ResearchText.Format("Fragment.Found", note.Name), AspectRegistry.Get(note.Theme?[0] ?? AspectRegistry.Order).Color);
				Fx(player, AspectRegistry.Get(note.Theme?[0] ?? AspectRegistry.Order).Color);
				return true;
			}
			int a = Main.rand.Next(AspectRegistry.BaseCount);
			ap.AspectPoints.Add(a, SparePoints);
			Main.NewText(ResearchText.Format("Fragment.Spare", AspectRegistry.Get(a).DisplayName.Value, SparePoints), Color.LightGray);
			Fx(player, AspectRegistry.Get(a).Color);
			return true;
		}

		/// <summary>The page burns away into motes that rise around the reader and follow them. Client only.</summary>
		private static void Fx(Player player, Color color)
		{
			if (Main.dedServ)
				return;
			SoundEngine.PlaySound(SoundID.Item8 with { Volume = 0.6f }, player.Center);
			float k = FxSafety.Intensity(player.whoAmI, player.Center, 40f);
			int n = FxQuality.Particles(30);
			for (int i = 0; i < n; i++) {
				FxParticles.Spawn(new FxParticle {
					Anchor = player.Center + new Vector2(0f, 16f),
					Angle = Main.rand.NextFloat(MathHelper.TwoPi),
					AngularSpeed = 0.1f,
					Radius = Main.rand.NextFloat(10f, 26f),
					Velocity = new Vector2(0f, -Main.rand.NextFloat(0.8f, 1.8f)),
					Squash = new Vector2(1f, 0.4f),
					Scale = 0.14f,
					ScaleEnd = 0f,
					Color = color,
					Glow = true,
					MaxLife = 40 + Main.rand.Next(20),
					Motion = FxMotion.Spiral,
					Sprite = i % 3 == 0 ? FxSprite.Spark : FxSprite.Glow,
					Follow = FxParticles.FollowPlayer(player.whoAmI),
					Intensity = k,
				});
			}
		}
	}
}
