using System;
using System.Collections.Generic;
using System.IO;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual.Arcana.BasicAnchor;
using ArcaneResonance.Content.Ritual.Arcana.BasicBind;
using ArcaneResonance.Content.Ritual.Arcana.BasicMirror;
using ArcaneResonance.Content.Ritual.Arcana.BasicSummon;
using ArcaneResonance.Content.Ritual.Arcana.Burst;
using ArcaneResonance.Content.Ritual.Arcana.DomainBasic;
using ArcaneResonance.Content.Ritual.Arcana.Shared;
using ArcaneResonance.Content.Ritual.Arcana.VeinChain;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Content.Ritual.Arcana.GenericArcana
{
	/// <summary>
	/// The core of a generic sigil only tints its effect. The two aspects travel with the projectile (ai[1] and ai[2] = aspect + 1, 0 = none), so every client colours it
	/// the same way (the same convention as the universal domain's field).
	/// </summary>
	public static class GenericTint
	{
		public static void Pack(CrystalData core, out float a, out float b)
		{
			a = core.IsEmpty ? 0f : core.AspectA + 1f;
			b = core.IsEmpty || !core.IsComposite ? 0f : core.AspectB + 1f;
		}

		private static Color Of(float stored, Color fallback)
		{
			int id = (int)stored - 1;
			return id >= 0 && id < AspectRegistry.Count ? AspectRegistry.Get(id).Color : fallback;
		}

		/// <summary>First colour: the core's first aspect, or the order gold without a core.</summary>
		public static Color A(Projectile p) => Of(p.ai[1], AspectRegistry.Get(AspectRegistry.Order).Color);

		/// <summary>Second colour: the core's second aspect, or the first lightened.</summary>
		public static Color B(Projectile p) => Of(p.ai[2], Color.Lerp(A(p), Color.White, 0.5f));
	}


	/// <summary>One set of offerings makes four copies. The crystal stays in the circle and only lends its colours.</summary>
	public static class GenericRite
	{
		public const int BatchSize = 4;
		public const int BuildTicks = 6 * 60;

		public static int IronBar => WorldGen.SavedOreTiers.Iron == TileID.Lead ? ItemID.LeadBar : ItemID.IronBar;

		internal static void RegisterResearch(Mod mod, string arcanumId, string key, string name)
		{
			ResearchIds.RegisterM2(arcanumId);
			mod.GetLocalization("Research.Names." + arcanumId.Replace('.', '_'), () => "Arcanum: " + name);
			mod.GetLocalization($"Ritual.Recipes.{key}.Name", () => name);
			mod.GetLocalization($"Ritual.Recipes.{key}.Success", () => $"The rite produced {BatchSize} copies of {name}.");
		}

		internal static RiteRecipe Recipe<T>(RiteKind kind, string key, string diagram, string arcanum, RiteForm form,
			RitePartKind part, Func<int> tile, Func<int> pedestalItem, int minPerSide, int minChalk, Func<(int, int)[]> offerings, int aspect)
			where T : GenericSigilBase => new() {
				Kind = kind,
				Key = key,
				Research = new[] { diagram, arcanum },
				Form = form,
				PedestalTile = tile,
				Part = part,
				PedestalItem = pedestalItem,
				MinPerSide = minPerSide,
				MinChalk = minChalk,
				Output = RiteOutput.Sigil,
				Standalone = true,
				Offerings = offerings,
				Time = () => true,
				Site = _ => true,
				DurationTicks = BuildTicks,
				Aspect = aspect,
				Complete = (te, player, _) => {
					if (player != null && player.active)
						player.QuickSpawnItem(player.GetSource_Misc("ArcaneRite"), Make<T>(te.Core), BatchSize);
				},
				Fallback = true,
			};

		internal static Item Make<T>(CrystalData core) where T : GenericSigilBase
		{
			var item = new Item(ModContent.ItemType<T>(), BatchSize);
			((T)item.ModItem).Tint(core);
			return item;
		}
	}

	/// <summary>Old saves marked these as residual. Keep the two visible colours, discard the obsolete flag.
	/// Two imprints made with crystals of the same colour stack even when their quality or traits differ.</summary>
	public abstract class GenericSigilBase : SigilItemBase
	{
		protected abstract RiteForm Form { get; }
		protected virtual string Group => null;
		public override string LocalizationCategory => Group == null ? "Items" : Group + ".Items";
		public override bool CanResonate => false;

		public override void SetDefaults()
		{
			base.SetDefaults();
			Item.maxStack = Item.CommonMaxStack;
			Item.rare = ItemRarityID.Blue;
			Tint(default);
		}

		internal void Tint(CrystalData core)
		{
			var dye = core.IsEmpty ? default : new CrystalData(core.AspectA, core.AspectB, 0, 1);
			SetData(new SigilData(dye, Form, false));
		}

		public override bool CanStack(Item source) => source.ModItem is GenericSigilBase other &&
			other.Type == Type && other.Data.Core == Data.Core;

		public override bool CanStackInWorld(Item source) => CanStack(source);

		public override void LoadData(TagCompound tag) => Tint(SigilData.Load(tag.GetCompound("data")).Core);

		public override void NetReceive(BinaryReader reader) => Tint(SigilData.Read(reader).Core);

		public override void ModifyTooltips(List<TooltipLine> tooltips)
		{
			if (!Data.Core.IsEmpty)
				tooltips.Add(new TooltipLine(Mod, "SigilDye", Language.GetTextValue("Mods.ArcaneResonance.M4ArcanaBasicBind.Items.CoreLine",
					Data.Core.AspectText)) { OverrideColor = Data.Core.Color });
		}
	}

	/// <summary>Keep the original note id and append each new lesson to its natural source.</summary>
	public sealed class BasicsNote : ModSystem
	{
		public const string NoteId = "C.M4r.Basics";

		private static readonly string[] FirstLesson = {
			BurstResearchIds.DiagramBurst, BurstResearchIds.ArcanumBurst, R4aResearchIds.DiagramSeal, BindRite.ArcanumId,
			SummonBellResearch.DiagramSummon, SummonRite.ArcanumId,
		};

		private static readonly (string note, string lesson)[] Lessons = {
			(ResearchIds.NoteMirror, MirrorRite.ArcanumId),
			(ResearchIds.NoteMountain, DomainRite.ArcanumId),
			(ResearchIds.NoteAnchor, AnchorRite.ArcanumId),
			(A1ResearchIds.NoteCircles, BindRite.ArcanumId),
			(M4Ids.NoteStarCore, SummonRite.ArcanumId),
		};

		private static int C(int q, int r) => HexBoard.Index(q, r);

		public override void OnModLoad()
		{
			ResearchIds.RegisterM2(NoteId);
			ResearchData.RegisterNote(new ResearchNote(
				NoteId, "Basics",
				new[] { (AspectRegistry.Order, 2), (AspectRegistry.Earth, 2) },
				FirstLesson, Array.Empty<string>(),
				new[] { (C(-3, 0), AspectRegistry.Earth), (C(3, 0), AspectRegistry.Order), (C(0, 3), AspectRegistry.Chaos) },
				new[] { C(0, -1), C(0, 0) }));
		}

		public override void PostSetupContent()
		{
			foreach (var (note, lesson) in Lessons)
				ResearchData.RegisterUnlock(note, lesson);
		}

		internal static void RestoreKnown(ArcanePlayer player)
		{
			if (player.IsUnlocked(NoteId))
				foreach (string id in FirstLesson)
					player.Unlock(id);
			foreach (var (note, lesson) in Lessons)
				if (player.IsUnlocked(note))
					player.Unlock(lesson);
		}

		public override void SetStaticDefaults()
		{
			Mod.GetLocalization("Research.Notes.Basics.Name", () => "Sigil Making");
			Mod.GetLocalization("Research.Notes.Basics.Body", () => "Set up Triple Flare and Snare Chain. In Hardmode, build bell stands for Gathering Bell.");
			Mod.GetLocalization("Research.Names." + NoteId.Replace('.', '_'), () => "Note: Sigil Making");
		}
	}
}
