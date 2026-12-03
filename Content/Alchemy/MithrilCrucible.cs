using System;
using ArcaneResonance.Common;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Common.Net;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Alchemy
{
	/// <summary>
	/// 秘银坩埚 (design m3-systems.md 3.3, E2 per the v3 review's 必改 B2). A second crucible, not a replacement for
	/// the clay / brass ones: besides their usual "water + raw material -> aspect points -> brew" flow (free through
	/// <see cref="CrucibleTileBase"/> / <see cref="CrucibleNet"/>, which already work with any <see cref="CrucibleTE"/>
	/// subtype), it adds the "融合" (fuse) button design 3.3's table calls out as its own channel: any pair of aspect
	/// amounts with a tree recipe (design 3.2.1, including an opposite pair such as 火+水=乱 or 土+风=虚, design 3.3
	/// "包括对立对") turns 2+2 points into 3 of the product, once its layer is open (<see cref="AspectTree.IsLayerOpen"/>).
	/// shortcut: no selection UI for which pair to fuse (that is the UI branch's, per the design's repeated "UI 分支做").
	/// Fusing picks the first fusable pair by ascending aspect id, server authoritative, no player item is spent.
	/// </summary>
	public sealed class MithrilCrucibleTE : CrucibleTE
	{
		public override int MaxAspects => 4;
		public override int Capacity => 60;
		protected override int TileType => ModContent.TileType<MithrilCrucibleTile>();

		/// <summary>Review 2 suggestion 5: how many aspect kinds the pot would hold after fusing a + b (2 + 2 points spent, 3 of the product added); a fuse that would pass <see cref="MaxAspects"/> is not offered.</summary>
		private int KindsAfterFuse(int a, int b, int product)
		{
			int kinds = 0;
			for (int i = 0; i < AspectRegistry.Count; i++) {
				int left = Contents[i] - (i == a || i == b ? 2 : 0) + (i == product ? 3 : 0);
				if (left > 0)
					kinds++;
			}
			return kinds;
		}

		/// <summary>The first (by ascending id) pair this pot can fuse right now, or null.</summary>
		public (int a, int b, AspectRecipe recipe)? FindFusable()
		{
			for (int a = 0; a < AspectRegistry.Count; a++) {
				if (Contents[a] < 2)
					continue;
				for (int b = a + 1; b < AspectRegistry.Count; b++) {
					if (Contents[b] < 2)
						continue;
					AspectRecipe r = AspectTree.RecipeFor(a, b);
					if (r != null && AspectTree.IsLayerOpen(r.Layer) && AspectRegistry.TryGet(r.Product, out AspectDef product) && KindsAfterFuse(a, b, product.Id) <= MaxAspects)
						return (a, b, r);
				}
			}
			return null;
		}
	}

	/// <summary>秘银坩埚 (2x2): same clay-pot rules as the other crucibles, plus 融合 (design 3.3, 6.2 "秘银坩埚的归属...归 E2").</summary>
	public sealed class MithrilCrucibleTile : CrucibleTileBase
	{
		protected override CrucibleTE Entity => ModContent.GetInstance<MithrilCrucibleTE>();
		protected override int ItemType => ModContent.ItemType<MithrilCrucibleItem>();
		protected override Color MapColor => new(150, 170, 190);

		public override void SetStaticDefaults()
		{
			base.SetStaticDefaults();
			DustType = DustID.PlatinumCoin;
		}

		/// <summary>Empty hand, not shift: fuse the first fusable pair instead of falling through to the base "show contents" case.</summary>
		public override bool RightClick(int i, int j)
		{
			MithrilCrucibleTE te = Find(i, j) as MithrilCrucibleTE;
			if (te != null && !Main.keyState.PressingShift() && HeldItems.Real(Main.LocalPlayer).IsAir && te.FindFusable() != null) {
				MithrilCrucibleNet.ClientFuse(te, Main.LocalPlayer);
				return true;
			}
			return base.RightClick(i, j);
		}

		public override void MouseOver(int i, int j)
		{
			base.MouseOver(i, j);
			MithrilCrucibleTE te = Find(i, j) as MithrilCrucibleTE;
			var fusable = te?.FindFusable();
			if (fusable != null) {
				(int a, int b, AspectRecipe r) = fusable.Value;
				string product = AspectRegistry.TryGet(r.Product, out AspectDef def) ? def.DisplayName.Value : r.Product;
				Main.LocalPlayer.cursorItemIconText += "\n" + AlchemyText.Get("Crucible.CanFuse").Format(
					AspectRegistry.Get(a).DisplayName.Value, AspectRegistry.Get(b).DisplayName.Value, product);
			}
		}
	}

	public sealed class MithrilCrucibleItem : ModItem
	{
		public override void SetDefaults()
		{
			Item.DefaultToPlaceableTile(ModContent.TileType<MithrilCrucibleTile>());
			Item.width = 28;
			Item.height = 24;
			Item.rare = ItemRarityID.Pink;
			Item.value = Item.sellPrice(gold: 1);
		}

		public override void AddRecipes()
		{
			// A world has either mythril or orichalcum ore, so either bar works; both use the same anvil tile id.
			foreach (int bar in new[] { ItemID.MythrilBar, ItemID.OrichalcumBar })
				CreateRecipe()
					.AddIngredient(ModContent.ItemType<BrassCrucibleItem>())
					.AddIngredient(bar, 6)
					.AddTile(TileID.MythrilAnvil)
					.AddCondition(Common.Research.ResearchConditions.Unlocked(B1ResearchIds.BrassCrucible))
					.Register();
		}
	}

	/// <summary>秘银坩埚的"融合"请求 (design 3.3). New messages so <see cref="CrucibleNet"/> (E1's, fill/add/brew/pour) is untouched.</summary>
	public sealed class MithrilCrucibleNet : ModSystem
	{
		/// <summary>80-89 are taken by <see cref="AlchemyMsg"/> (<see cref="ArcaneNet.AlchemyFirst"/>..<see cref="ArcaneNet.B1Last"/>=105); 90-91 were free.</summary>
		private enum MithrilMsg : byte { CrucibleFuse = 90, CrucibleFuseFx = 91 }

		public const float Reach = 20 * 16;

		public override void OnModLoad()
		{
			ArcaneNet.Register(MithrilMsg.CrucibleFuse, NetReceiver.Server, (r, from) => ServerFuse(from, r.ReadInt16(), r.ReadInt16()));
			ArcaneNet.Register(MithrilMsg.CrucibleFuseFx, NetReceiver.Client, (r, from) => {
				int x = r.ReadInt16(), y = r.ReadInt16();
				PlayFuseFx(new Vector2(x * 16 + 16, y * 16 + 8), new Color(r.ReadByte(), r.ReadByte(), r.ReadByte()));
			});
		}

		public static void ClientFuse(MithrilCrucibleTE te, Player player)
		{
			if (Main.netMode == NetmodeID.SinglePlayer) {
				ServerFuse(player.whoAmI, (short)te.Position.X, (short)te.Position.Y);
				return;
			}
			ModPacket p = ArcaneNet.Start(MithrilMsg.CrucibleFuse);
			p.Write((short)te.Position.X);
			p.Write((short)te.Position.Y);
			p.Send();
		}

		private static void ServerFuse(int from, int x, int y)
		{
			if (from < 0 || from >= Main.maxPlayers || !Main.player[from].active)
				return;
			if (!WorldGen.InWorld(x, y) || !TileEntity.ByPosition.TryGetValue(new Point16((short)x, (short)y), out TileEntity e) || e is not MithrilCrucibleTE te)
				return;
			if (Main.player[from].Distance(te.Center) > Reach)
				return;
			var pair = te.FindFusable();
			if (pair == null || !AspectRegistry.TryGet(pair.Value.recipe.Product, out AspectDef product))
				return;
			(int a, int b, AspectRecipe r) = pair.Value;
			te.Contents.TrySpend(a, 2);
			te.Contents.TrySpend(b, 2);
			te.Contents.Add(product.Id, 3);
			te.Sync();
			if (Main.netMode == NetmodeID.Server) {
				ModPacket fx = ArcaneNet.Start(MithrilMsg.CrucibleFuseFx);
				fx.Write((short)x);
				fx.Write((short)y);
				fx.Write(product.Color.R);
				fx.Write(product.Color.G);
				fx.Write(product.Color.B);
				fx.Send();
			}
			else
				PlayFuseFx(te.Center + new Vector2(0, -8), product.Color);
		}

		private static void PlayFuseFx(Vector2 at, Color color)
		{
			if (Main.dedServ)
				return;
			SoundEngine.PlaySound(SoundID.Item29 with { Volume = 0.6f, Pitch = -0.1f }, at);
			FxParticles.Burst(at, 20, 2.5f, color, 0.8f, 40, glow: true);
		}
	}
}
