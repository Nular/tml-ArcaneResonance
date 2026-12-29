using System;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Content.Glyphs;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Audio;
using static ArcaneResonance.Content.Visitors.Moth.TwinbloomMoth;

namespace ArcaneResonance.Content.Visitors.Moth
{
	public sealed class TwinBud : VisitorMaterial
	{
		protected override GlyphId Lesson => GlyphId.Chain;
		public override string LocalizationCategory => "Twinbloom.Items";

		public override void SetStaticDefaults() =>
			AspectSystem.SetItemAspects(Type, (AspectRegistry.Life, 4), (AspectRegistry.Water, 4));

		public override void SetDefaults()
		{
			Item.width = 26;
			Item.height = 26;
			Item.maxStack = Item.CommonMaxStack;
			Item.rare = ItemRarityID.Green;
			Item.value = Item.sellPrice(silver: 30);
		}
	}

	public sealed class PollenPendant : ModItem
	{
		public override string LocalizationCategory => "Twinbloom.Items";

		public override void SetDefaults()
		{
			Item.width = 32;
			Item.height = 32;
			Item.accessory = true;
			Item.rare = ItemRarityID.Green;
			Item.value = Item.sellPrice(silver: 60);
		}

		public override void UpdateAccessory(Player player, bool hideVisual) =>
			player.GetModPlayer<PollenPlayer>().Pendant = Item;

		public override void AddRecipes() =>
			CreateRecipe().AddIngredient<TwinBud>().AddIngredient(ItemID.Chain).AddIngredient(ItemID.BottledWater)
				.AddTile(TileID.WorkBenches).Register();
	}

	/// <summary>Carry pollen from the first impact, even if it killed its target.
	/// The second hit can be on the very same enemy. Each player owns their own pair.</summary>
	public sealed class PollenPlayer : ModPlayer
	{
		internal Item Pendant;
		private int left, stored;
		private Vector2 bud;

		public override void ResetEffects() => Pendant = null;
		public override void UpdateDead() => left = 0;
		public override void OnEnterWorld() => left = 0;

		public override void PostUpdate()
		{
			if (left <= 0)
				return;
			if (Pendant == null) {
				left = 0;
				return;
			}
			left--;
			if (left > 0 && left % 4 == 0)
				FxParticles.Burst(bud, 1, 0.6f, Gold, 0.16f, 15, intensity: 0.52f);
		}

		public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone) => Hit(target, damageDone);

		public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
		{
			if (proj.owner == Player.whoAmI && proj.ModProjectile is not IVisitorEcho)
				Hit(target, damageDone);
		}

		private void Hit(NPC target, int damage)
		{
			if (Pendant == null || Player.whoAmI != Main.myPlayer || Main.dedServ || target.friendly || target.lifeMax <= 5 || damage <= 0)
				return;
			if (left == 0) {
				bud = target.Center - Vector2.UnitY * 16;
				stored = damage;
				left = 180;
				FxParticles.Burst(bud, 7, 1.6f, Fire, 0.19f, 15);
				return;
			}

			left = 0;
			Vector2 end = target.Center;
			int power = Math.Max(1, (int)MathF.Round((stored + damage) * 0.2f));
			Projectile.NewProjectile(Player.GetSource_Accessory(Pendant), bud, Vector2.Zero, ModContent.ProjectileType<PollenBloom>(),
				power, 1f, Player.whoAmI, target.whoAmI, end.X, end.Y);
		}
	}

	/// <summary>A short arc, then one blossom. Its flight is harmless; only the 4-tile bloom hits.</summary>
	public sealed class PollenBloom : ModProjectile, IVisitorEcho
	{
		internal const int Flight = 16, Radius = 4 * 16;
		private Vector2 from, destination;
		private int age;

		public override string LocalizationCategory => "Twinbloom.Projectiles";
		public override string Texture => "ArcaneResonance/Content/Visitors/Moth/TwinBud";
		public override bool ShouldUpdatePosition() => false;

		public override void SetDefaults()
		{
			Projectile.width = Projectile.height = 18;
			Projectile.aiStyle = -1;
			Projectile.timeLeft = Flight + 15;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Generic;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.penetrate = -1;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = -1;
		}

		public override bool? CanDamage() => age == Flight ? null : false;

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			Vector2 point = Vector2.Clamp(Projectile.Center, targetHitbox.TopLeft(), targetHitbox.BottomRight());
			return Vector2.DistanceSquared(point, Projectile.Center) <= Radius * Radius;
		}

		public override void AI()
		{
			if (age++ == 0) {
				from = Projectile.Center;
				destination = new Vector2(Projectile.ai[1], Projectile.ai[2]);
			}
			if (age > Flight)
				return;
			NPC target = Main.npc[(int)Projectile.ai[0]];
			if (target.active && !target.friendly && target.life > 0 && target.WithinRange(destination, 128))
				destination = target.Center;
			Projectile.Center = MothArt.Arc(from, destination, age / (float)Flight, 44);
			if (age < Flight) {
				if (!Main.dedServ)
					FxParticles.Burst(Projectile.Center, 1, 0.5f, Gold, 0.18f, 11);
				return;
			}
			Projectile.Resize(Radius * 2, Radius * 2);
			if (Projectile.owner == Main.myPlayer)
				GlyphWorldNet.Request(Main.player[Projectile.owner], GlyphWorldUse.GrowAndPollinate, destination, Radius / 16, 1);
			if (!Main.dedServ) {
				float k = FxSafety.Intensity(Projectile.owner, destination, Radius);
				FxParticles.Burst(destination, 8, 4f, Dew, 0.26f, 18, intensity: k);
				FxParticles.Burst(destination, 8, 4f, Gold, 0.26f, 18, intensity: k);
				SoundEngine.PlaySound(SoundID.Grass with { Volume = 0.4f, Pitch = 0.35f }, destination);
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Vector2 p = Projectile.Center - Main.screenPosition;
			float k = FxSafety.Intensity(Projectile.owner, Projectile.Center, Radius);
			if (age < Flight) {
				MothArt.Halo(Main.spriteBatch, p, Gold, 0.68f, k * 0.63f);
				Texture2D texture = TextureAssets.Projectile[Type].Value;
				Main.EntitySpriteDraw(texture, p, null, Color.White * k, age * 0.3f, texture.Size() / 2f, 0.75f, SpriteEffects.None);
			}
			else {
				float progress = (age - Flight) / 15f;
				for (int i = 0; i < 10; i++) {
					float a = i * MathHelper.TwoPi / 10 + progress * 0.42f;
					Vector2 petal = a.ToRotationVector2() * (Radius * (0.66f + progress * 0.34f));
					MothArt.Halo(Main.spriteBatch, p + petal, i % 2 == 0 ? Dew : Fire, 0.82f, (1 - progress) * k * 0.64f);
				}
			}
			return false;
		}
	}
}
