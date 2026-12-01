using System.Collections.Generic;
using System.IO;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Common.Net;
using ArcaneResonance.Common.Research;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Content.Alchemy
{
	/// <summary>Soul kinds of the soul jar (plan.md 6.2 #1). Index into <see cref="EmptySoulJar.Counts"/>; saved by position, append only.</summary>
	public enum SoulKind : byte { Undead, Corrupt, Crimson, Common }

	/// <summary>
	/// 空魂瓶 (plan.md 6.2 #1, default the user can change): kept anywhere in the inventory, it takes the soul of every monster
	/// killed within <see cref="Range"/> tiles. Souls are kept per kind; the first kind to reach <see cref="Fill"/> turns the jar into
	/// that kind's soul seal. Kind: undead by monster type (zombies, skeletons, dungeon spirits...), else corrupt / crimson when the
	/// jar's owner stands in that biome, else common. Only the first jar in the inventory fills.
	/// Kills are seen on the server (GlobalNPC.OnKill) and sent to the clients in range; the jar itself is the client's item.
	/// </summary>
	public sealed class EmptySoulJar : ModItem
	{
		public const int Fill = 20;
		public const float Range = 20 * 16;

		public byte[] Counts = new byte[4];

		public override void SetStaticDefaults() => Item.ResearchUnlockCount = 3;

		public override void SetDefaults()
		{
			Item.width = 20;
			Item.height = 26;
			Item.maxStack = 1;
			Item.rare = ItemRarityID.Green;
			Item.value = Item.sellPrice(silver: 10);
		}

		public override ModItem Clone(Item newEntity)
		{
			var c = (EmptySoulJar)base.Clone(newEntity);
			c.Counts = (byte[])Counts.Clone();
			return c;
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ItemID.Bottle)
				.AddIngredient(ItemID.FallenStar)
				.AddIngredient(ItemID.Bone, 3)
				.AddTile(TileID.Bottles)
				.AddCondition(ResearchConditions.Unlocked(B1ResearchIds.SoulJar))
				.Register();
		}

		public override void ModifyTooltips(List<TooltipLine> tooltips) =>
			tooltips.Add(new TooltipLine(Mod, "Souls", AlchemyText.Get("SoulJar.Counts").Format(Counts[0], Counts[1], Counts[2], Counts[3], Fill)) { OverrideColor = new Color(190, 170, 255) });

		public override void SaveData(TagCompound tag) => tag["data"] = new TagCompound { ["ver"] = 1, ["counts"] = Counts };

		public override void LoadData(TagCompound tag)
		{
			Counts = new byte[4];
			if (tag.ContainsKey("data") && tag.GetCompound("data").Get<byte[]>("counts") is byte[] saved)
				for (int k = 0; k < Counts.Length && k < saved.Length; k++)
					Counts[k] = (byte)System.Math.Min(saved[k], (byte)Fill);
		}

		public override void NetSend(BinaryWriter writer) => writer.Write(Counts);

		public override void NetReceive(BinaryReader reader) => Counts = reader.ReadBytes(4);

		public override void PostUpdate() => Lighting.AddLight(Item.Center, 0.12f, 0.08f, 0.2f);

		public static int SealType(SoulKind kind) => kind switch {
			SoulKind.Undead => ModContent.ItemType<SoulSealUndead>(),
			SoulKind.Corrupt => ModContent.ItemType<SoulSealShatter>(),
			SoulKind.Crimson => ModContent.ItemType<SoulSealBlood>(),
			_ => ModContent.ItemType<SoulSealCommon>(),
		};
	}

	/// <summary>A soul seal: material for rites (亡灵魂印 for 镇渊钉 in R4, 魂印·碎魂 for the Eater of Worlds, 魂印 for the Blood Moon).</summary>
	public abstract class SoulSealBase : ModItem
	{
		protected abstract Vector3 Glow { get; }

		public override void SetStaticDefaults() => Item.ResearchUnlockCount = 3;

		public override void SetDefaults()
		{
			Item.width = 22;
			Item.height = 22;
			Item.maxStack = 30;
			Item.rare = ItemRarityID.Orange;
			Item.value = Item.sellPrice(silver: 30);
		}

		public override void PostUpdate() => Lighting.AddLight(Item.Center, Glow); // void / soul glow (6.3)
	}

	/// <summary>亡灵魂印.</summary>
	public sealed class SoulSealUndead : SoulSealBase { protected override Vector3 Glow => new(0.15f, 0.25f, 0.3f); }

	/// <summary>魂印·碎魂 (corruption).</summary>
	public sealed class SoulSealShatter : SoulSealBase { protected override Vector3 Glow => new(0.2f, 0.1f, 0.3f); }

	/// <summary>魂印·血蚀 (crimson).</summary>
	public sealed class SoulSealBlood : SoulSealBase { protected override Vector3 Glow => new(0.3f, 0.06f, 0.08f); }

	/// <summary>魂印 (common monsters).</summary>
	public sealed class SoulSealCommon : SoulSealBase { protected override Vector3 Glow => new(0.2f, 0.2f, 0.25f); }

	/// <summary>Server side of the soul jar: sees kills and tells the clients in range. Clients fill their own jar.</summary>
	public sealed class SoulJarGlobalNPC : GlobalNPC
	{
		public override void OnKill(NPC npc)
		{
			// OnKill runs on the server / single player only.
			if (npc.friendly || npc.townNPC || npc.CountsAsACritter || npc.SpawnedFromStatue || npc.lifeMax <= 5 || npc.immortal)
				return;
			for (int p = 0; p < Main.maxPlayers; p++) {
				Player pl = Main.player[p];
				if (!pl.active || pl.dead || pl.Distance(npc.Center) > EmptySoulJar.Range)
					continue;
				if (Main.netMode == NetmodeID.SinglePlayer)
					SoulJarSystem.ClientKill(npc.type, npc.Center);
				else {
					ModPacket packet = ArcaneNet.Start(AlchemyMsg.SoulKill);
					packet.Write(npc.type);
					packet.WriteVector2(npc.Center);
					packet.Send(toClient: p);
				}
			}
		}
	}

	public sealed class SoulJarSystem : ModSystem
	{
		public override void OnModLoad() =>
			ArcaneNet.Register(AlchemyMsg.SoulKill, NetReceiver.Client, (r, from) => {
				int type = r.ReadInt32();
				Vector2 at = r.ReadVector2();
				if (type > 0 && type < NPCLoader.NPCCount)
					ClientKill(type, at);
			});

		/// <summary>Undead by monster type. shortcut: vanilla sets plus a short list; other mods' undead count as common.</summary>
		public static bool IsUndead(int type) =>
			NPCID.Sets.Zombies[type] || NPCID.Sets.Skeletons[type] || type == NPCID.Ghost || type == NPCID.DungeonSpirit
			|| type == NPCID.CursedSkull || type == NPCID.DarkCaster || type == NPCID.Mummy || type == NPCID.Wraith
			|| type == NPCID.SkeletronHead || type == NPCID.SkeletronHand || type == NPCID.DoctorBones || type == NPCID.Tim;

		/// <summary>Local client (or single player): a monster died within range of the local player.</summary>
		internal static void ClientKill(int npcType, Vector2 at)
		{
			Player me = Main.LocalPlayer;
			if (!me.active || me.dead || me.Distance(at) > EmptySoulJar.Range + 64f)
				return;
			SoulKind kind = IsUndead(npcType) ? SoulKind.Undead : me.ZoneCorrupt ? SoulKind.Corrupt : me.ZoneCrimson ? SoulKind.Crimson : SoulKind.Common;
			int jarType = ModContent.ItemType<EmptySoulJar>();
			for (int s = 0; s < Main.InventorySlotsTotal; s++) {
				Item item = me.inventory[s];
				if (item.type != jarType || item.ModItem is not EmptySoulJar jar)
					continue;
				jar.Counts[(int)kind]++;
				SoulFx(me, at, false);
				if (jar.Counts[(int)kind] >= EmptySoulJar.Fill) {
					item.SetDefaults(EmptySoulJar.SealType(kind));
					item.stack = 1;
					SoulFx(me, at, true);
					Main.NewText(AlchemyText.Get("SoulJar.Filled").Format(item.Name), new Color(190, 170, 255));
				}
				return;
			}
		}

		/// <summary>A wisp flies from the kill to the player (follows the player, never a world particle on a moving thing); a ring when full.</summary>
		private static void SoulFx(Player me, Vector2 from, bool full)
		{
			if (Main.dedServ)
				return;
			byte follow = FxParticles.FollowPlayer(me.whoAmI);
			int n = FxQuality.Particles(full ? 24 : 4);
			for (int k = 0; k < n; k++)
				FxParticles.Spawn(new FxParticle {
					Position = full ? me.Center : from + Main.rand.NextVector2Circular(8f, 8f),
					Anchor = me.Center,
					Velocity = full ? Vector2.Zero : Main.rand.NextVector2Circular(2f, 2f),
					Angle = MathHelper.TwoPi * k / n,
					AngularSpeed = 0.12f,
					Radius = 34f,
					RadiusSpeed = 0.6f,
					Squash = full ? new Vector2(1f, 0.4f) : Vector2.One,
					Scale = 0.4f,
					ScaleEnd = 0.1f,
					Color = new Color(170, 150, 255),
					Glow = true,
					MaxLife = full ? 50 : 60,
					Motion = full ? FxMotion.Orbit : FxMotion.Converge,
					Sprite = FxSprite.Glow,
					Follow = follow,
				});
			if (full)
				SoundEngine.PlaySound(SoundID.Item119 with { Volume = 0.5f }, me.Center);
		}
	}
}
