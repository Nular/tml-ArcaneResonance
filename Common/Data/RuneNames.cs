using System;
using Terraria.ModLoader;

namespace ArcaneResonance.Common.Data
{
	/// <summary>
	/// Internal names of the six rune shard items R1-R6 (符文片, M3 round 3, round3-plan 0-8). FROZEN. T2-F defines the items under
	/// these class names (Content/Inlay/Runes/); T2-E's casting rite (铸符, C6) finds them by name, so it needs no reference to T2-F's code.
	/// Art: docs/art/m3/Runes/ (20x16), R1 晶泪 (史莱姆皇后), R2 双瞳 (双子魔眼), R3 锈蚀 (毁灭者), R4 卡榫 (机械骷髅王), R5 荆刺 (世纪之花), R6 古砖 (石巨人).
	/// </summary>
	public static class RuneNames
	{
		public const int Count = 6;

		public static readonly string[] All = { "RuneCrystalTear", "RuneTwinEye", "RuneRust", "RuneTenon", "RuneThorn", "RuneBrick" };

		/// <summary>Item type of rune <paramref name="index"/> (0 = R1 ... 5 = R6), false until the item class exists in the loaded mod.</summary>
		public static bool TryItemType(int index, out int type)
		{
			type = 0;
			if (index < 0 || index >= Count)
				return false;
			if (!ModContent.TryFind("ArcaneResonance/" + All[index], out ModItem item))
				return false;
			type = item.Type;
			return true;
		}
	}
}