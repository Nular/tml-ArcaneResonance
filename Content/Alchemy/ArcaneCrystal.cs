using System.Collections.Generic;
using System.IO;
using ArcaneResonance.Common.Data;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Content.Alchemy
{
	/// <summary>
	/// 晶体: one item type for every grown crystal; what it is lives in <see cref="CrystalData"/>.
	/// Stacks only with an identical crystal. Saved by aspect name, synced by id.
	/// The white placeholder sprite is tinted with the crystal's colour through Item.color.
	/// Also the book core (书芯) of A's glyph book: A reads it through <see cref="ICrystalCarrier"/> and <see cref="BookCore"/>.
	/// </summary>
	public sealed class ArcaneCrystal : ModItem, ICrystalCarrier
	{
		public CrystalData Data { get; private set; }

		public override void SetDefaults()
		{
			Item.width = 26;
			Item.height = 30;
			Item.maxStack = Item.CommonMaxStack;
			Item.rare = ItemRarityID.Green;
			Item.value = Item.sellPrice(silver: 10);
		}

		public void SetData(CrystalData data)
		{
			Data = data;
			Item.color = data.IsEmpty ? default : data.Color;
		}

		/// <summary>New crystal item with the given data.</summary>
		public static Item Make(CrystalData data, int stack = 1)
		{
			var item = new Item(ModContent.ItemType<ArcaneCrystal>(), stack);
			((ArcaneCrystal)item.ModItem).SetData(data);
			return item;
		}

		public override bool CanStack(Item source) => source.ModItem is ArcaneCrystal o && o.Data == Data;

		public override bool CanStackInWorld(Item source) => CanStack(source);

		public override void ModifyTooltips(List<TooltipLine> tooltips)
		{
			if (Data.IsEmpty)
				return;
			tooltips.Add(new TooltipLine(Mod, "CrystalAspects", Mod.GetLocalization("Items.ArcaneCrystal.AspectLine").Format(Data.AspectText)) { OverrideColor = Data.Color });
			tooltips.Add(new TooltipLine(Mod, "CrystalGrade", Mod.GetLocalization("Items.ArcaneCrystal.GradeLine").Format(Data.Tier, Data.Quality)));
			if (BookCore.CanUse(Main.LocalPlayer) && BookCore.TryGet(Item, out CrystalData core)) {
				string pct = (BookCore.BodyBonus(core) * 100f).ToString("0.#");
				tooltips.Add(new TooltipLine(Mod, "CrystalBookCore",
					AlchemyText.Get("Crystal.BookCoreLine").Format(core.AspectText, pct)) { OverrideColor = Color.LightSkyBlue });
			}
		}

		public override void SaveData(TagCompound tag) => tag["data"] = Data.Save();

		public override void LoadData(TagCompound tag) => SetData(CrystalData.Load(tag.GetCompound("data")));

		public override void NetSend(BinaryWriter writer) => Data.Write(writer);

		public override void NetReceive(BinaryReader reader) => SetData(CrystalData.Read(reader));
	}
}
