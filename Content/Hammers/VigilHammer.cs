using System;
using System.Collections.Generic;
using System.IO;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Save;
using ArcaneResonance.Content.Glyphs.UI;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Content.Hammers
{
	public sealed class VigilHammer : ModItem
	{
		internal Carving Marks = Carving.Starter;
		internal byte Tier = 1;
		internal int Revision;
		internal long Serial = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 0);

		internal GlyphId Read(int slot, Player p) => VigilRules.Read(Marks, slot, Tier, p);
		internal static string Text(string key, params object[] args) =>
			Language.GetTextValue("Mods.ArcaneResonance.Vigil." + key, args);
		internal static string NameOf(GlyphId id) => id == GlyphId.None ? Text("Empty") :
			GlyphTable.Get(id)?.DisplayName.Value ?? Text("Unknown");

		public override void SetDefaults()
		{
			Item.width = Item.height = 46;
			Item.damage = VigilRules.Damage[0];
			Item.DamageType = DamageClass.Melee;
			Item.knockBack = 2f;
			Item.useTime = Item.useAnimation = 36;
			Item.useStyle = ItemUseStyleID.Shoot;
			Item.autoReuse = true;
			Item.useLimitPerAnimation = 1;
			Item.noMelee = Item.noUseGraphic = true;
			Item.shoot = ModContent.ProjectileType<VigilSwing>();
			Item.shootSpeed = 1f;
			Item.rare = ItemRarityID.Blue;
			Item.value = Item.sellPrice(silver: 10);
		}

		public override void OnCreated(ItemCreationContext context)
		{
			// A recipe can clone its result. Two fresh hammers must not share an edit receipt.
			if (context is RecipeItemCreationContext or JourneyDuplicationItemCreationContext)
				Serial = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 0);
		}

		public override bool MeleePrefix() => true;
		public override bool AltFunctionUse(Player player) => true;
		public override bool? CanAutoReuseItem(Player player) => player.altFunctionUse != 2;

		public override bool CanUseItem(Player player) => !VigilUI.IsOpen && !VigilNet.Busy
			&& player.GetModPlayer<VigilPlayer>().Recovery == 0;

		public override void ModifyWeaponDamage(Player player, ref StatModifier damage) =>
			damage *= (float)VigilRules.Damage[Tier - 1] / VigilRules.Damage[0] * player.Zones().Final(false);

		internal int Ticks(Player p, bool slam) => VigilRules.Duration(slam, Read(2, p),
			p.GetWeaponAttackSpeed(Item) * 36f / Item.useTime);

		public override float UseSpeedMultiplier(Player player)
		{
			// tML also divides by weapon speed and truncates. Cancel that factor exactly once.
			return Item.useTime / ((Ticks(player, player.altFunctionUse == 2) + 0.05f) * Math.Max(0.01f, player.GetWeaponAttackSpeed(Item)));
		}

		public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
			Vector2 velocity, int type, int damage, float knockback)
		{
			bool slam = player.altFunctionUse == 2;
			GlyphId grip = Read(2, player);
			int ticks = Math.Max(1, player.itemAnimationMax);
			float aim = velocity.SafeNormalize(Vector2.UnitX * player.direction).ToRotation();
			Projectile.NewProjectile(source, player.MountedCenter, Vector2.Zero, type,
				VigilRules.Power(damage, slam, grip), knockback * (slam ? 2.5f : 1f), player.whoAmI,
				aim, slam ? -ticks : ticks, player.direction);
			player.GetModPlayer<VigilPlayer>().Recovery = ticks;
			return false;
		}

		public override void UpdateInventory(Player player)
		{
			if (player.whoAmI != Main.myPlayer)
				return;
			bool fire = player.Arcane().Unlock(GlyphTable.Get(GlyphId.Ignite).ResearchId);
			bool push = player.Arcane().Unlock(GlyphTable.Get(GlyphId.Push).ResearchId);
			if (fire || push)
				Main.NewText(Text("Learned"), Color.Gold);
		}

		public override void ModifyTooltips(List<TooltipLine> tooltips)
		{
			Player p = Main.LocalPlayer;
			string Slot(int slot) => Read(slot, p) != Marks.At(slot) ? Text("Inactive", NameOf(Marks.At(slot))) : NameOf(Marks.At(slot));
			tooltips.Add(new TooltipLine(Mod, "Carving", Text("Loadout", Tier, Slot(0), Slot(1), Slot(2))) {
				OverrideColor = new Color(255, 217, 148)
			});
			int baseDamage = p.GetWeaponDamage(Item);
			GlyphId grip = Read(2, p);
			tooltips.Add(new TooltipLine(Mod, "Blows", Text("Blows",
				VigilRules.Power(baseDamage, false, grip), Ticks(p, false) / 60f,
				VigilRules.Power(baseDamage, true, grip), Ticks(p, true) / 60f)));
			var keys = GlyphAssemblySystem.Keybind?.GetAssignedKeys();
			tooltips.Add(new TooltipLine(Mod, "CarveKey", keys?.Count > 0 ? Text("Edit", keys[0]) : Text("Unbound")));
			tooltips.Add(new TooltipLine(Mod, "History", Text(Tier >= 5 ? "HistoryGold" : Tier >= 3 ? "HistoryIron" : "History")) {
				OverrideColor = new Color(170, 200, 218)
			});
		}

		public override void AddRecipes() => CreateRecipe().AddRecipeGroup(RecipeGroupID.Wood, 8)
			.AddRecipeGroup(RecipeGroupID.IronBar, 6).AddIngredient(ItemID.FallenStar).AddTile(TileID.Anvils).Register();

		internal static void Write(BinaryWriter w, Carving marks)
		{
			w.Write((byte)marks.Front);
			w.Write((byte)marks.Back);
			w.Write((byte)marks.Grip);
		}

		internal static Carving ReadMarks(BinaryReader r) => new((GlyphId)r.ReadByte(), (GlyphId)r.ReadByte(), (GlyphId)r.ReadByte());
		internal static byte ValidTier(byte tier) => (byte)Math.Clamp((int)tier, 1, VigilRules.Damage.Length);

		public override void SaveData(TagCompound tag) => ArcaneSave.Write(tag, "data", 1, t => {
			t["marks"] = new byte[] { (byte)Marks.Front, (byte)Marks.Back, (byte)Marks.Grip };
			t["tier"] = Tier;
			t["rev"] = Revision;
			t["serial"] = Serial;
		});

		public override void LoadData(TagCompound tag) => ArcaneSave.Read(tag, "data", 1, t => {
			if (t.GetByteArray("marks") is { Length: 3 } b)
				Marks = new((GlyphId)b[0], (GlyphId)b[1], (GlyphId)b[2]);
			Tier = ValidTier(t.GetByte("tier"));
			Revision = t.GetInt("rev");
			if (t.ContainsKey("serial"))
				Serial = t.GetLong("serial");
		});

		public override void NetSend(BinaryWriter writer)
		{
			Write(writer, Marks);
			writer.Write(Tier);
			writer.Write(Revision);
			writer.Write(Serial);
		}

		public override void NetReceive(BinaryReader reader)
		{
			Marks = ReadMarks(reader);
			Tier = ValidTier(reader.ReadByte());
			Revision = reader.ReadInt32();
			Serial = reader.ReadInt64();
		}
	}
}
