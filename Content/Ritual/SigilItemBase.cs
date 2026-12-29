using System.Collections.Generic;
using System.IO;
using ArcaneResonance.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Content.Ritual
{
	/// <summary>The spell is always cast. Only crystal-powered sigils have a second effect.</summary>
	public abstract class SigilItemBase : ModItem
	{
		public SigilData Data { get; private set; }
		public virtual bool CanResonate => true;

		public void SetData(SigilData data) => Data = data;

		/// <summary>Research id of the arcanum.</summary>
		protected abstract string ArcanumId { get; }

		/// <summary>Owner's client: spawn the base effect projectile(s).</summary>
		protected abstract void SpawnBase(Player player, EntitySource_ItemUse_WithAmmo source, int type, int damage, float knockback);

		public override void SetDefaults()
		{
			Item.width = 30;
			Item.height = 30;
			Item.maxStack = 1;
			Item.consumable = true;
			Item.useStyle = ItemUseStyleID.HoldUp;
			Item.useTime = 30;
			Item.useAnimation = 30;
			Item.noMelee = true;
			Item.DamageType = DamageClass.Magic;
			Item.shootSpeed = 1f;
			Item.rare = ItemRarityID.Orange;
			Item.UseSound = SoundID.Item29;
		}

		public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
		{
			if (player.whoAmI != Main.myPlayer || Main.dedServ)
				return false;
			SpawnBase(player, source, type, damage, knockback);
			player.GetModPlayer<global::ArcaneResonance.Content.Codex.CodexPlayer>().RecordSigil(Item);
			if (!CanResonate || Data.Core.IsEmpty)
				return false;
			if (!Data.Residual)
				SigilWave.Release(player, source, Data.Core);
			// A matching Summon core can still collect an ember from a pillar with a residual sigil.
			if (!Data.Residual || Data.Form == RiteForm.Summon)
				SigilSystem.RequestCast(Data, Main.MouseWorld);
			return false;
		}

		public override void ModifyTooltips(List<TooltipLine> tooltips)
		{
			if (Data.Core.IsEmpty)
				return;
			tooltips.Add(new TooltipLine(Mod, "SigilCore", Mod.GetLocalization($"Items.{Name}.CoreLine").Format(Data.Core.AspectText)) { OverrideColor = Data.Core.Color });
			if (Data.Residual) {
				tooltips.Add(new TooltipLine(Mod, "SigilResidual", Mod.GetLocalization($"Items.{Name}.ResidualLine").Value) { OverrideColor = Color.Gray });
			}
		}

		public override void SaveData(TagCompound tag) => tag["data"] = Data.Save();

		public override void LoadData(TagCompound tag) => Data = SigilData.Load(tag.GetCompound("data"));

		public override void NetSend(BinaryWriter writer) => Data.Write(writer);

		public override void NetReceive(BinaryReader reader) => Data = SigilData.Read(reader);
	}
}
