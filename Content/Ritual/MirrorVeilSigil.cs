using System.Collections.Generic;
using System.IO;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Content.Ritual
{
	/// <summary>
	/// 镜光帷幕 sigil: single use, does not stack. Base effect = a 12 s rotating mirror veil in front of the player
	/// (<see cref="MirrorVeilProj"/>). Then asks the server for the counter (<see cref="SigilSystem"/>).
	/// </summary>
	public sealed class MirrorVeilSigil : ModItem
	{
		public SigilData Data { get; private set; }

		public void SetData(SigilData data) => Data = data;

		/// <summary>The sigil the debugger hands out and a perfect rite makes: Fire·Order core, mirror form.</summary>
		public static SigilData Perfect => new(new CrystalData(AspectRegistry.Fire, AspectRegistry.Order, 80, 3), RiteForm.Mirror, false);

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
			Item.damage = 30;
			Item.DamageType = DamageClass.Magic;
			Item.knockBack = 4f;
			Item.shoot = ModContent.ProjectileType<MirrorVeilProj>();
			Item.shootSpeed = 1f;
			Item.rare = ItemRarityID.Orange;
			Item.UseSound = SoundID.Item29;
		}

		public override bool CanUseItem(Player player)
		{
			if (player.whoAmI == Main.myPlayer && SigilSystem.LocalUsedThisFight) {
				// Vanilla asks CanUseItem every tick while the button is held and the use is refused
				// (Player.ItemCheck: controlUseItem && releaseUseItem stays true), so one click asked ~4 times.
				// Say it once per press: only when the previous refusal was not on the tick before.
				if (Main.GameUpdateCount > lastRefusalTick + 1)
					Main.NewText(SigilSystem.AlreadyUsed.Value, Color.IndianRed);
				lastRefusalTick = Main.GameUpdateCount;
				return false;
			}
			return true;
		}

		private static uint lastRefusalTick;

		public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
		{
			Projectile.NewProjectile(source, player.Center, Vector2.Zero, type, damage, knockback, player.whoAmI, (Main.MouseWorld - player.Center).ToRotation());
			SigilSystem.RequestCast(Data);
			// Codex "tries" page (A1 report 3.3): how well this sigil matched each boss in range.
			foreach (NPC npc in Main.ActiveNPCs) {
				if (!npc.boss || npc.Distance(player.Center) > SigilSystem.CounterRange || Signatures.Get(npc.type) is not Signature sig)
					continue;
				Research.CodexSystem.RecordAttempt(npc.type, Common.Research.ResearchIds.ArcanumMirrorVeil, Signatures.Match(sig, Data));
			}
			return false;
		}

		public override void ModifyTooltips(List<TooltipLine> tooltips)
		{
			if (Data.Core.IsEmpty)
				return;
			tooltips.Add(new TooltipLine(Mod, "SigilCore", Mod.GetLocalization("Items.MirrorVeilSigil.CoreLine").Format(Data.Core.AspectText)) { OverrideColor = Data.Core.Color });
			if (Data.Residual)
				tooltips.Add(new TooltipLine(Mod, "SigilResidual", Mod.GetLocalization("Items.MirrorVeilSigil.ResidualLine").Value) { OverrideColor = Color.Gray });
		}

		public override void SaveData(TagCompound tag) => tag["data"] = Data.Save();

		public override void LoadData(TagCompound tag) => Data = SigilData.Load(tag.GetCompound("data"));

		public override void NetSend(BinaryWriter writer) => Data.Write(writer);

		public override void NetReceive(BinaryReader reader) => Data = SigilData.Read(reader);
	}
}
