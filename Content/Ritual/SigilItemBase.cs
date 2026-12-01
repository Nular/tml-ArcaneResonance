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
	/// <summary>
	/// Shared sigil item (chosen-design 4.5 / 4.7): single use, never stacks (F1: no per-fight limit for a player).
	/// Use = spawn the base effect locally (<see cref="SpawnBase"/>), then ask the server for the counter (<see cref="SigilSystem"/>)
	/// and record the try in the codex. Subclasses only set the look and the base effect.
	/// Tooltip lines: Items.{Name}.CoreLine and Items.{Name}.ResidualLine.
	/// </summary>
	public abstract class SigilItemBase : ModItem
	{
		public SigilData Data { get; private set; }

		public void SetData(SigilData data) => Data = data;

		/// <summary>Research id of the arcanum, for the codex "tries" page.</summary>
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

		private static uint lastRefusalTick;

		/// <summary>Chosen-design 4.7: at most 3 sigils on a player.</summary>
		public const int MaxCarried = 3;

		/// <summary>Sigils in the player's inventory (main slots and the mouse).</summary>
		public static int CountCarried(Player player)
		{
			int n = 0;
			for (int i = 0; i < 59; i++)
				if (player.inventory[i].ModItem is SigilItemBase)
					n++;
			if (player.whoAmI == Main.myPlayer && Main.mouseItem?.ModItem is SigilItemBase)
				n++;
			return n;
		}

		/// <summary>True for the 4th and later sigil in inventory order (from chests, crafting or the debugger): it is shown red and cannot be used.</summary>
		public bool OverLimit(Player player)
		{
			int n = 0;
			for (int i = 0; i < 59; i++) {
				Item it = player.inventory[i];
				if (it.ModItem is not SigilItemBase)
					continue;
				n++;
				if (it == Item)
					return n > MaxCarried;
			}
			return false;
		}

		public override bool CanPickup(Player player) => CountCarried(player) < MaxCarried;

		public override bool CanUseItem(Player player)
		{
			if (player.whoAmI == Main.myPlayer && OverLimit(player)) {
				// Vanilla asks CanUseItem every tick while the button is held and the use is refused, so one click asked ~4 times (M1-2):
				// say it once per press, only when the previous refusal was not on the tick before.
				if (Main.GameUpdateCount > lastRefusalTick + 1)
					Main.NewText(Mod.GetLocalization("Ritual.Sigil.TooMany", () => "You can carry at most 3 sigils; this one is dormant.").Value, Color.IndianRed);
				lastRefusalTick = Main.GameUpdateCount;
				return false;
			}
			return true;
		}

		public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
		{
			SpawnBase(player, source, type, damage, knockback);
			SigilSystem.RequestCast(Data);
			// Codex "tries" page (A1 report 3.3): how well this sigil matched each boss in range.
			foreach (NPC npc in Main.ActiveNPCs) {
				if (!Common.BossFight.Counts(npc) || npc.Distance(player.Center) > SigilSystem.CounterRange || Signatures.Get(npc.type) is not Signature sig)
					continue;
				Research.CodexSystem.RecordAttempt(npc.type, ArcanumId, Signatures.Match(sig, Data));
			}
			return false;
		}

		public override void ModifyTooltips(List<TooltipLine> tooltips)
		{
			// F1: the "one per boss fight" limit is gone. Four sigil tooltips in the main localization file still end with that line;
			// drop it here so those files need no edit (once the line is removed from them this does nothing).
			string legacyLimit = F1Text.Get("Sigil.LegacyLimitLine", "One per boss fight").Value;
			tooltips.RemoveAll(t => t.Mod == "Terraria" && t.Name.StartsWith("Tooltip", System.StringComparison.Ordinal) && t.Text.Trim() == legacyLimit);
			if (OverLimit(Main.LocalPlayer))
				tooltips.Add(new TooltipLine(Mod, "SigilTooMany", Mod.GetLocalization("Ritual.Sigil.TooMany", () => "You can carry at most 3 sigils; this one is dormant.").Value) { OverrideColor = Color.IndianRed });
			if (Data.Core.IsEmpty)
				return;
			tooltips.Add(new TooltipLine(Mod, "SigilCore", Mod.GetLocalization($"Items.{Name}.CoreLine").Format(Data.Core.AspectText)) { OverrideColor = Data.Core.Color });
			if (Data.Residual)
				tooltips.Add(new TooltipLine(Mod, "SigilResidual", Mod.GetLocalization($"Items.{Name}.ResidualLine").Value) { OverrideColor = Color.Gray });
		}

		public override void SaveData(TagCompound tag) => tag["data"] = Data.Save();

		public override void LoadData(TagCompound tag) => Data = SigilData.Load(tag.GetCompound("data"));

		public override void NetSend(BinaryWriter writer) => Data.Write(writer);

		public override void NetReceive(BinaryReader reader) => Data = SigilData.Read(reader);
	}
}
