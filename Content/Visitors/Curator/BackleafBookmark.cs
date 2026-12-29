using System;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Content.Research;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Visitors.Curator
{
	public sealed class CarbonLeaf : VisitorMaterial
	{
		protected override GlyphId Lesson => GlyphId.Trigger;
		public override string LocalizationCategory => "Curator.Items";
		public override void SetStaticDefaults() => Item.ResearchUnlockCount = 1;

		public override void SetDefaults()
		{
			Item.width = 30;
			Item.height = 32;
			Item.maxStack = Item.CommonMaxStack;
			Item.rare = ItemRarityID.Pink;
			Item.value = Item.sellPrice(gold: 2);
		}

		// The scholar also sells fragments. Shimmer must not turn them into a boss drop.
		public override void AddRecipes() => Recipe.Create(ModContent.ItemType<NoteFragment>(), 3)
			.AddIngredient<CarbonLeaf>()
			.AddTile<ResearchDeskTile>()
			.DisableDecraft()
			.Register();
	}

	public sealed class BackleafBookmark : ModItem
	{
		public override string LocalizationCategory => "Curator.Items";

		public override void SetDefaults()
		{
			Item.width = 28;
			Item.height = 34;
			Item.accessory = true;
			Item.rare = ItemRarityID.Pink;
			Item.value = Item.sellPrice(gold: 3);
		}

		public override void AddRecipes() => CreateRecipe()
			.AddIngredient<CarbonLeaf>()
			.AddIngredient(ItemID.Silk, 3)
			.AddIngredient(ItemID.Chain)
			.AddTile(TileID.WorkBenches)
			.Register();

		public override void UpdateAccessory(Player player, bool hideVisual) =>
			player.GetModPlayer<BackleafPlayer>().Equipped = true;
	}

	/// <summary>Only the owner records hits. A completed page becomes three normal synced projectiles.</summary>
	public sealed class BackleafPlayer : ModPlayer
	{
		internal readonly record struct Note(Vector2 At, int Damage);
		internal readonly Note[] Positions = new Note[3];
		internal bool Equipped;
		internal int Count { get; private set; }
		private int dry;

		public override void ResetEffects() => Equipped = false;
		public override void UpdateDead() => Clear();
		public override void OnEnterWorld() => Clear();

		private void Clear() => Count = dry = 0;

		public override void PostUpdateEquips()
		{
			if (!Equipped)
				Clear();
			else if (dry > 0)
				dry--;
		}

		public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone) => Write(target, damageDone);

		public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
		{
			if (proj.ModProjectile is not IVisitorEcho && proj.owner == Player.whoAmI)
				Write(target, damageDone);
		}

		private void Write(NPC npc, int damage)
		{
			if (Player.whoAmI != Main.myPlayer || !Equipped || dry > 0 || damage <= 0 ||
				npc.friendly || npc.immortal || npc.lifeMax <= 5 || npc.type == NPCID.TargetDummy)
				return;
			Positions[Count++] = new(npc.Center, Math.Max(24, (int)(damage * 0.45f)));
			dry = 15;
			if (Count < Positions.Length)
				return;

			Count = 0;
			var src = Player.GetSource_Misc("ArcaneResonance:Backleaf");
			for (int i = 0; i < Positions.Length; i++) {
				Note note = Positions[i];
				Projectile.NewProjectile(src, note.At, Vector2.Zero, ModContent.ProjectileType<CarbonImprint>(),
					note.Damage, 0f, Player.whoAmI, (Positions.Length - i) * 8, i + 1);
			}
		}
	}

	public sealed class CarbonImprint : PageMark, IVisitorEcho
	{
		protected override int Radius => 4 * 16;
		public override void SetDefaults()
		{
			base.SetDefaults();
			Projectile.friendly = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = -1;
			Projectile.DamageType = DamageClass.Generic;
		}
	}

	/// <summary>Quiet cyan ink shows where the next attack will be replayed. Only the bearer needs to read it.</summary>
	public sealed class BackleafMarks : ModSystem
	{
		public override void PostDrawTiles()
		{
			if (Main.dedServ || Main.gameMenu)
				return;
			var marks = Main.LocalPlayer.GetModPlayer<BackleafPlayer>();
			if (marks.Count == 0)
				return;
			FxDraw.BeginWorld(Main.spriteBatch);
			for (int i = 0; i < marks.Count; i++) {
				Vector2 c = marks.Positions[i].At - Main.screenPosition;
				InkArt.Notches(Main.spriteBatch, c, i + 1, InkArt.Teal, 0.72f);
			}
			Main.spriteBatch.End();
		}
	}
}
