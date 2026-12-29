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
			int ticks = Math.Max(VigilMotion.MinDuration, player.itemAnimationMax);
			if (player.itemAnimationMax < ticks)
				player.itemAnimation = player.itemAnimationMax = ticks;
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
			if (Tier >= 3 && player.Arcane().Unlock(GlyphTable.Get(GlyphId.Bolt).ResearchId))
				Main.NewText(Text("LearnedThrow"), Color.Gold);
			bool fire = player.Arcane().Unlock(GlyphTable.Get(GlyphId.Ignite).ResearchId);
			bool push = player.Arcane().Unlock(GlyphTable.Get(GlyphId.Push).ResearchId);
			if (fire || push)
				Main.NewText(Text("Learned"), Color.Gold);
		}

		public override void ModifyTooltips(List<TooltipLine> tooltips)
		{
			Player p = Main.LocalPlayer;
			string Slot(int slot) => Read(slot, p) != Marks.At(slot) ? Text("Inactive", NameOf(Marks.At(slot))) : NameOf(Marks.At(slot));
			string Pattern(int side)
			{
				int form = Carving.Form(side), mod = Carving.Mod(side);
				string value = Marks.At(form) == GlyphId.None ? Text(side == 0 ? "Sweep" : "Slam") : Slot(form);
				if (Marks.At(side) != GlyphId.None)
					value += " + " + Slot(side);
				if (Marks.At(mod) != GlyphId.None)
					value += " + " + (Marks.At(mod) == GlyphId.Trigger && Read(mod, p) == GlyphId.Trigger ? Text("OnStrike") : Slot(mod));
				return value;
			}
			tooltips.Add(new TooltipLine(Mod, "Carving", Text("Loadout", Tier, Pattern(0), Pattern(1), Slot(2))) {
				OverrideColor = new Color(255, 217, 148)
			});
			if (Tier >= 2)
				tooltips.Add(new TooltipLine(Mod, "Forms", Text("Tier" + Tier)));
			int baseDamage = p.GetWeaponDamage(Item);
			GlyphId grip = Read(2, p);
			int Contact(bool slam) => VigilRules.ContactDamage(baseDamage, Tier, slam, grip);
			tooltips.Add(new TooltipLine(Mod, "Blows", Text("Blows",
				Contact(false), Ticks(p, false) / 60f, Contact(true), Ticks(p, true) / 60f)));
			tooltips.Add(new TooltipLine(Mod, "Hold", Text("Hold", VigilRules.MaxCharge(Tier))));
			GlyphId front = Read(0, p), back = Read(1, p);
			string echo = front == GlyphId.None || back == GlyphId.None || front == back
				? Text("EchoPower") : Text("Carry", NameOf(front), NameOf(back));
			tooltips.Add(new TooltipLine(Mod, "Echo", echo) { OverrideColor = new Color(255, 220, 145) });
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
			for (int i = 0; i < Carving.Slots; i++)
				w.Write((byte)marks.At(i));
		}

		internal static Carving ReadMarks(BinaryReader r)
		{
			var marks = Carving.Starter;
			for (int i = 0; i < Carving.Slots; i++)
				marks = marks.Replace(i, (GlyphId)r.ReadByte());
			return marks;
		}

		internal static byte ValidTier(byte tier) => (byte)Math.Clamp((int)tier, 1, VigilRules.Damage.Length);

		public override void SaveData(TagCompound tag) => ArcaneSave.Write(tag, "data", 2, t => {
			var bytes = new byte[Carving.Slots];
			for (int i = 0; i < bytes.Length; i++)
				bytes[i] = (byte)Marks.At(i);
			t["marks"] = bytes;
			t["tier"] = Tier;
			t["rev"] = Revision;
			t["serial"] = Serial;
		});

		public override void LoadData(TagCompound tag) => ArcaneSave.Read(tag, "data", 2, t => {
			byte[] bytes = t.GetByteArray("marks");
			Marks = Carving.Starter;
			for (int i = 0; i < Math.Min(bytes.Length, Carving.Slots); i++)
				Marks = Marks.Replace(i, (GlyphId)bytes[i]);
			Tier = ValidTier(t.GetByte("tier"));
			Revision = t.GetInt("rev");
			if (t.ContainsKey("serial"))
				Serial = t.GetLong("serial");
		}, migrate: (_, from) => from == 1);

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
