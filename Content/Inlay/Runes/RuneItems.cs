using System.Collections.Generic;
using ArcaneResonance.Common.Data;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Inlay.Runes
{
	/// <summary>
	/// 符文片 (m3-systems 4.3 class 2, 4.4 R1-R6): a shard that gives one fixed effect and ignores aspects. It goes into a socket like a crystal
	/// (hold it on the cursor, right-click the weapon) and comes back out with Shift + right-click. The item type is the whole data
	/// (a socket stores the rune number and tier 3), so it needs no save field of its own.
	/// Internal names are the frozen <see cref="RuneNames.All"/>; T2-E's casting rite (C6) finds them by those names.
	/// How a player gets one: the casting rite (T2-E) turns a boss shard into it. In this branch the debugger action 镶嵌全套 hands out all six.
	/// </summary>
	public abstract class RuneShardBase : ModItem
	{
		/// <summary>1-6 = R1-R6, the index in <see cref="RuneNames.All"/> plus one.</summary>
		public abstract int RuneIndex { get; }

		protected abstract int RarityId { get; }

		public override string LocalizationCategory => "M3F.Items";

		public override void SetDefaults()
		{
			Item.width = 20;
			Item.height = 16;
			Item.maxStack = Item.CommonMaxStack;
			Item.rare = RarityId;
			Item.value = Item.sellPrice(gold: 1);
		}

		public override void ModifyTooltips(List<TooltipLine> tooltips)
		{
			InlayEffect e = InlayEffects.ForRune(RuneIndex);
			bool awake = InlayEffects.Awake(e);
			string line = InlayEffects.Name(e) + ": " + InlayEffects.Desc(e);
			if (!awake)
				line += Terraria.Localization.Language.GetTextValue("Mods.ArcaneResonance.M3F.Tooltip.Asleep",
					Terraria.Localization.Language.GetTextValue(InlayEffects.StageKey(e)));
			tooltips.Add(new TooltipLine(Mod, "RuneEffect", line) { OverrideColor = awake ? new Color(220, 230, 255) : Color.Gray });
		}
	}

	/// <summary>R1 晶泪 (Queen Slime).</summary>
	public sealed class RuneCrystalTear : RuneShardBase
	{
		public override int RuneIndex => 1;
		protected override int RarityId => ItemRarityID.LightRed;
	}

	/// <summary>R2 双瞳 (the Twins).</summary>
	public sealed class RuneTwinEye : RuneShardBase
	{
		public override int RuneIndex => 2;
		protected override int RarityId => ItemRarityID.LightRed;
	}

	/// <summary>R3 锈蚀 (the Destroyer).</summary>
	public sealed class RuneRust : RuneShardBase
	{
		public override int RuneIndex => 3;
		protected override int RarityId => ItemRarityID.LightRed;
	}

	/// <summary>R4 卡榫 (Skeletron Prime).</summary>
	public sealed class RuneTenon : RuneShardBase
	{
		public override int RuneIndex => 4;
		protected override int RarityId => ItemRarityID.LightRed;
	}

	/// <summary>R5 荆刺 (Plantera).</summary>
	public sealed class RuneThorn : RuneShardBase
	{
		public override int RuneIndex => 5;
		protected override int RarityId => ItemRarityID.Lime;
	}

	/// <summary>R6 古砖 (the Golem).</summary>
	public sealed class RuneBrick : RuneShardBase
	{
		public override int RuneIndex => 6;
		protected override int RarityId => ItemRarityID.Yellow;
	}
}
