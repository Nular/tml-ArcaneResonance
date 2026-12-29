using System;
using System.Collections.Generic;
using System.IO;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Content.Ritual.Craft;
using ArcaneResonance.Content.World.DiscordTide;
using ArcaneResonance.Content.World.Tuning;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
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
	/// M3 T2-E: a tier 4 crystal and a 光 / 灵 crystal have art of their own (<see cref="CrystalArt"/>), and a crystal with a trait
	/// shows the trait's mark in the corner of its slot and its three lines (book, inlay, rite core) in the tooltip.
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

		// A second use for the shards besides calling the ward in another tide. It can go straight
		// into a book or the Nebula rite, or supply two of the three aspects of the Sky Seal.
		internal static CrystalData RiftCrystal => new(AspectRegistry.Chaos, AspectRegistry.Void, 70, CrystalData.MaxGrowTier);

		public override void AddRecipes()
		{
			Recipe recipe = CreateRecipe()
				.AddIngredient<CrystalSeed>()
				.AddIngredient<OffKeyShard>(4)
				.AddTile<TuningTowerTile>()
				.DisableDecraft(); // Shimmer uses item type alone. A garden crystal never cost four shards.
			((ArcaneCrystal)recipe.createItem.ModItem).SetData(RiftCrystal);
			recipe.Register();
		}

		public void SetData(CrystalData data)
		{
			Data = data;
			Item.color = data.IsEmpty ? default : data.Color;
			// A tier 4 crystal is rarer than a grown one (it costs a quench rite).
			if (!data.IsEmpty && data.Tier >= CrystalData.MaxTier)
				Item.rare = ItemRarityID.LightPurple;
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
			if (Data.IsStarCore) // M4 T0: three aspects, only for a rite core (m4-systems 4.2)
				tooltips.Add(new TooltipLine(Mod, "CrystalStarCore", Mod.GetLocalization("Items.ArcaneCrystal.StarCoreLine").Value) { OverrideColor = new Color(200, 190, 255) });
			if (BookCore.CanUse(Main.LocalPlayer) && BookCore.TryGet(Item, out CrystalData core)) {
				string pct = (BookCore.BodyBonus(core) * 100f).ToString("0.#");
				tooltips.Add(new TooltipLine(Mod, "CrystalBookCore",
					AlchemyText.Get("Crystal.BookCoreLine").Format(core.AspectText, pct)) { OverrideColor = Color.LightSkyBlue });
			}
			CrystalTrait trait = Data.TraitValue;
			if (trait == CrystalTrait.None)
				return;
			tooltips.Add(new TooltipLine(Mod, "CrystalTrait", CraftText.Get("Tooltip.Trait", "Trait: {0}").Format(CrystalTraits.Name(trait))) { OverrideColor = new Color(255, 225, 150) });
			AddTraitLine(tooltips, trait, "Book", "Tooltip.TraitBook", "  Book core: {0}", BookCore.CanUse(Main.LocalPlayer));
			AddTraitLine(tooltips, trait, "Inlay", "Tooltip.TraitInlay", "  Inlay: {0}", true);
			AddTraitLine(tooltips, trait, "Core", "Tooltip.TraitCore", "  Rite core: {0}", true);
		}

		private void AddTraitLine(List<TooltipLine> tooltips, CrystalTrait trait, string column, string key, string english, bool show)
		{
			string text = CrystalTraits.Line(trait, column);
			if (show && text.Length > 0)
				tooltips.Add(new TooltipLine(Mod, "CrystalTrait" + column, CraftText.Get(key, english).Format(text)) { OverrideColor = new Color(225, 215, 190) });
		}

		// ---------- art (M3 T2-E) ----------

		public override bool PreDrawInInventory(SpriteBatch spriteBatch, Vector2 position, Rectangle frame, Color drawColor, Color itemColor, Vector2 origin, float scale)
		{
			if (!CrystalArt.TryItemArt(Data, out Texture2D tex, out Rectangle src, out float pixelScale, out Color tint))
				return true;
			float fit = Math.Min(1f, 32f / (Math.Max(src.Width, src.Height) * pixelScale));
			Vector2 center = position + (frame.Size() / 2f - origin) * scale;
			spriteBatch.Draw(tex, center, src, tint == Color.White ? drawColor : drawColor.MultiplyRGB(tint), 0f, src.Size() / 2f, scale * pixelScale * fit, SpriteEffects.None, 0f);
			return false;
		}

		public override bool PreDrawInWorld(SpriteBatch spriteBatch, Color lightColor, Color alphaColor, ref float rotation, ref float scale, int whoAmI)
		{
			if (!CrystalArt.TryItemArt(Data, out Texture2D tex, out Rectangle src, out float pixelScale, out Color tint))
				return true;
			Vector2 center = Item.Center - Main.screenPosition + new Vector2(0f, 2f);
			spriteBatch.Draw(tex, center, src, tint == Color.White ? alphaColor : alphaColor.MultiplyRGB(tint), rotation, src.Size() / 2f, scale * pixelScale, SpriteEffects.None, 0f);
			return false;
		}

		public override void PostDrawInInventory(SpriteBatch spriteBatch, Vector2 position, Rectangle frame, Color drawColor, Color itemColor, Vector2 origin, float scale)
		{
			Texture2D mark = CrystalArt.TraitMark(Data.TraitValue);
			if (mark == null)
				return;
			float s = scale * 0.9f;
			Vector2 topLeft = position - origin * scale;
			Vector2 at = topLeft + new Vector2(frame.Width * scale - mark.Width * s, frame.Height * scale - mark.Height * s);
			spriteBatch.Draw(mark, at, null, Color.White, 0f, Vector2.Zero, s, SpriteEffects.None, 0f);
		}

		public override void SaveData(TagCompound tag) => tag["data"] = Data.Save();

		public override void LoadData(TagCompound tag) => SetData(CrystalData.Load(tag.GetCompound("data")));

		public override void NetSend(BinaryWriter writer) => Data.Write(writer);

		public override void NetReceive(BinaryReader reader) => SetData(CrystalData.Read(reader));
	}

	/// <summary>
	/// The extra art of crystals (M3 T2-E, art manifest docs/art/m3r3/manifest.md and docs/art/m3/manifest.md):
	///   tier 4          ArcaneCrystal_Tier4.png (54x54: two clusters, a taller tip, a halo), grey, tinted lightly with the aspect colour;
	///   光晶 and 灵晶   CrystalClusterTile_LightSpirit.png (36x18, two 16x16 frames at x = 0 and 18): already coloured, never tinted again
	///                    (a grey sheet times the aspect colour looks dull for these two). A single-aspect crystal of 光 or 灵 only.
	/// shortcut: the tier 4 sprite is not on the growing tile (the tile stops at tier 3; a debugger-planted tier 4 shows the tier 3 frame) and
	/// not in the rite core's floating display (RiteCoreFx is the integrator's file); the item art is.
	/// </summary>
	public static class CrystalArt
	{
		/// <summary>Distance in pixels between two frames of the 光 / 灵 sheet.</summary>
		public const int FrameStride = 18;

		private static Texture2D tier4, lightSpirit, aether;
		private static readonly Texture2D[] marks = new Texture2D[CrystalTraits.Count + 1];

		public static Texture2D Tier4Sheet => tier4 ??= ModContent.Request<Texture2D>("ArcaneResonance/Content/Alchemy/ArcaneCrystal_Tier4").Value;

		public static Texture2D LightSpiritSheet => lightSpirit ??= ModContent.Request<Texture2D>("ArcaneResonance/Content/Alchemy/CrystalClusterTile_LightSpirit").Value;

		/// <summary>The trait's 14x16 mark, or null for no trait.</summary>
		public static Texture2D TraitMark(CrystalTrait trait)
		{
			if (trait == CrystalTrait.None || Main.dedServ)
				return null;
			return marks[(int)trait] ??= ModContent.Request<Texture2D>(CrystalTraits.IconPath(trait)).Value;
		}

		/// <summary>Frame 0 = 光, 1 = 灵, 2 = 以太 (M4 T4: its own 18x18 sheet, <see cref="AetherFrame"/>) for a single-aspect crystal of that aspect.</summary>
		public static bool TryColoredFrame(in CrystalData data, out int frame)
		{
			frame = 0;
			if (data.IsEmpty || data.IsComposite || Main.dedServ)
				return false;
			if (AspectRegistry.TryGet("Light", out AspectDef light) && data.AspectA == light.Id)
				return true;
			if (AspectRegistry.TryGet("Spirit", out AspectDef spirit) && data.AspectA == spirit.Id) {
				frame = 1;
				return true;
			}
			if (AspectRegistry.TryGet("Aether", out AspectDef aether) && data.AspectA == aether.Id) {
				frame = AetherFrame;
				return true;
			}
			return false;
		}

		/// <summary>The frame index <see cref="TryColoredFrame"/> gives an aether crystal; it lives on <see cref="AetherSheet"/>, not on the 光 / 灵 sheet.</summary>
		public const int AetherFrame = 2;

		public static Texture2D AetherSheet => aether ??= ModContent.Request<Texture2D>("ArcaneResonance/Content/Alchemy/CrystalClusterTile_Aether").Value;

		/// <summary>The sheet a coloured frame (from <see cref="TryColoredFrame"/>) is on.</summary>
		public static Texture2D ColoredSheet(int frame) => frame == AetherFrame ? AetherSheet : LightSpiritSheet;

		/// <summary>The 16x16 source rectangle of a coloured frame on <see cref="ColoredSheet"/>.</summary>
		public static Rectangle ColoredSource(int frame) => new(frame == AetherFrame ? 0 : frame * FrameStride, 0, 16, 16);

		// ---------- star core (M4 T4, docs/art/m4/manifest.md: grey sprite + zones map) ----------

		private static readonly Dictionary<int, Texture2D> starCoreCache = new();

		/// <summary>
		/// The star core item sprite (32x38, final pixels) with its three faces tinted by the core's three aspects: the zones map says which pixel belongs to
		/// face A (red), B (green) or C (blue); white (outline) and the star glint outside the zones keep the grey sprite as it is. Built once per aspect trio.
		/// </summary>
		public static Texture2D StarCoreTexture(in CrystalData data)
		{
			int key = data.AspectA | data.AspectB << 8 | data.AspectC << 16;
			if (starCoreCache.TryGetValue(key, out Texture2D cached))
				return cached;
			Texture2D grey = ModContent.Request<Texture2D>("ArcaneResonance/Content/Alchemy/StarCoreCrystal").Value;
			Texture2D zones = ModContent.Request<Texture2D>("ArcaneResonance/Content/Alchemy/StarCoreCrystal_Zones").Value;
			if (grey.Width != zones.Width || grey.Height != zones.Height)
				return null;
			var pix = new Color[grey.Width * grey.Height];
			var map = new Color[pix.Length];
			grey.GetData(pix);
			zones.GetData(map);
			Color a = AspectColor(data.AspectA), b = AspectColor(data.AspectB), c = AspectColor(data.AspectC);
			for (int i = 0; i < pix.Length; i++) {
				if (pix[i].A == 0 || map[i].A == 0)
					continue;
				Color face = map[i].R > 200 && map[i].G < 60 && map[i].B < 60 ? a
					: map[i].G > 200 && map[i].R < 60 && map[i].B < 60 ? b
					: map[i].B > 200 && map[i].R < 60 && map[i].G < 60 ? c
					: Color.White;
				pix[i] = pix[i].MultiplyRGB(face);
			}
			var tex = new Texture2D(Main.graphics.GraphicsDevice, grey.Width, grey.Height);
			tex.SetData(pix);
			starCoreCache[key] = tex;
			return tex;
		}

		private static Color AspectColor(int id) => id == AspectRegistry.None ? Color.White : AspectRegistry.Get(id).Color;

		/// <summary>Frees the built star core textures on mod unload (<see cref="CrystalArtSystem"/>).</summary>
		internal static void Unload()
		{
			Texture2D[] built = new Texture2D[starCoreCache.Count];
			starCoreCache.Values.CopyTo(built, 0);
			starCoreCache.Clear();
			Main.QueueMainThreadAction(() => {
				foreach (Texture2D t in built)
					t.Dispose();
			});
		}

		/// <summary>The sheet, the source rectangle, how many screen pixels one art pixel is (2 = the vanilla scale) and the tint, for a crystal with its own art.</summary>
		public static bool TryItemArt(in CrystalData data, out Texture2D tex, out Rectangle src, out float pixelScale, out Color tint)
		{
			tex = null;
			src = default;
			pixelScale = 1f;
			tint = Color.White;
			if (data.IsEmpty || Main.dedServ)
				return false;
			if (data.IsStarCore && StarCoreTexture(data) is Texture2D star) {
				tex = star;
				src = new Rectangle(0, 0, star.Width, star.Height);
				return true;
			}
			if (TryColoredFrame(data, out int frame)) {
				tex = ColoredSheet(frame);
				src = ColoredSource(frame);
				pixelScale = 2f;
				return true;
			}
			if (data.Tier >= CrystalData.MaxTier) {
				tex = Tier4Sheet;
				src = new Rectangle(0, 0, tex.Width, tex.Height);
				tint = Color.Lerp(Color.White, data.Color, 0.65f);
				return true;
			}
			return false;
		}
	}

	/// <summary>Frees the textures <see cref="CrystalArt"/> builds at run time (star core item sprites) when the mod unloads.</summary>
	public sealed class CrystalArtSystem : ModSystem
	{
		public override void Unload() => CrystalArt.Unload();
	}
}
