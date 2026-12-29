using System;
using ArcaneResonance.Common.Casting;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Common.Save;
using ArcaneResonance.Common.Net;
using ArcaneResonance.Content.Glyphs;
using ArcaneResonance.Content.Mana;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Content.Visitors.Ray
{
	public sealed class TideBladder : VisitorMaterial
	{
		protected override GlyphId Lesson => GlyphId.Drain;
		public override string LocalizationCategory => "Starwell.Items";

		// Once the player has a flask, extra bladders can be fused into Mist in one step.
		public override void SetStaticDefaults() =>
			AspectSystem.SetItemAspects(Type, (AspectRegistry.Water, 2), (AspectRegistry.Air, 2));

		public override void SetDefaults()
		{
			Item.width = 32;
			Item.height = 34;
			Item.maxStack = Item.CommonMaxStack;
			Item.rare = ItemRarityID.Orange;
			Item.value = Item.sellPrice(silver: 65);
		}
	}

	public sealed class TideFlask : ModItem
	{
		internal const int Capacity = 24, Power = 38, Cooldown = 45, Sip = 4, SipTicks = 30;
		public override string LocalizationCategory => "Starwell.Items";

		public override void SetDefaults()
		{
			Item.width = 32;
			Item.height = 34;
			Item.accessory = true;
			Item.rare = ItemRarityID.Orange;
			Item.value = Item.sellPrice(gold: 2);
		}

		public override void AddRecipes() =>
			CreateRecipe().AddIngredient<TideBladder>().AddIngredient(ItemID.Bottle)
				.AddIngredient(ItemID.FallenStar).AddTile(TileID.WorkBenches).Register();

		public override void UpdateAccessory(Player player, bool hideVisual) =>
			player.GetModPlayer<TideKeeper>().Worn = true;

		public override void ModifyTooltips(List<TooltipLine> tooltips)
		{
			if (Main.gameMenu || Main.dedServ)
				return;
			var keeper = Main.LocalPlayer.GetModPlayer<TideKeeper>();
			tooltips.Add(new TooltipLine(Mod, "Dew", keeper.Caption) { OverrideColor = StarwellRay.Sea });
		}
	}

	// The bottle draws from the owner's personal reserve, exactly like a mana pool supplies a caster.
	// Dropping the accessory neither duplicates the reserve nor loses it on a world change.
	public sealed class TideKeeper : ModPlayer
	{
		internal bool Worn;
		internal int Drops { get; private set; }
		internal string Caption => Language.GetTextValue("Mods.ArcaneResonance.Starwell.Charge", Drops, TideFlask.Capacity);
		private int held, cooldown;
		private uint? lastSip;
		private bool pending;

		public override void SaveData(TagCompound tag)
		{
			if (Drops != 0)
				ArcaneSave.Write(tag, "b.tideFlask", 1, data => data["drops"] = Drops);
		}

		public override void LoadData(TagCompound tag) =>
			ArcaneSave.Read(tag, "b.tideFlask", 1, data => Drops = Math.Clamp(data.GetInt("drops"), 0, TideFlask.Capacity));

		public override void OnEnterWorld()
		{
			held = cooldown = 0;
			lastSip = null;
			pending = Worn = false;
		}

		public override void ResetEffects() => Worn = false;

		public override void PostUpdate()
		{
			if (Player.whoAmI != Main.myPlayer)
				return;
			if (cooldown > 0)
				cooldown--;
			if (!Worn || !Player.controlDown || Player.dead || pending || Drops == TideFlask.Capacity || ManaPoolSystem.Closest(Player.Center) == null) {
				held = 0;
				return;
			}
			if (++held < TideFlask.SipTicks)
				return;
			held = 0;
			pending = true;
			TideExchange.Fill(Player, TideFlask.Capacity - Drops);
		}

		// A delayed or repeated request may arrive after the player moved or took off the flask.
		internal int Draw(int room, uint now)
		{
			if (!Player.active || Player.dead || !Worn || !Player.controlDown)
				return 0;
			uint period = now / TideFlask.SipTicks;
			if (Main.netMode == NetmodeID.Server && lastSip == period)
				return 0;
			var pool = ManaPoolSystem.Closest(Player.Center);
			if (pool == null)
				return 0;
			int n = Math.Min(Math.Min(room, TideFlask.Sip), pool.Available);
			if (n <= 0 || !pool.TryDraw(n))
				return 0;
			lastSip = period;
			return n;
		}

		internal void Receive(int amount)
		{
			pending = false;
			if (amount == 0)
				return;
			Drops = Math.Min(TideFlask.Capacity, Drops + amount);
			if (Main.dedServ)
				return;
			CombatText.NewText(Player.Hitbox, StarwellRay.Sea, $"{Drops}/{TideFlask.Capacity}");
			SoundEngine.PlaySound(SoundID.Item4 with { Volume = 0.39f, Pitch = -0.5f + Drops / 24f }, Player.Center);
			FxParticles.Burst(Player.Center, 7, 1.6f, StarwellRay.Sea, 0.2f, 20, intensity: 0.65f);
		}

		public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone) => Fire(target, damageDone);

		public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
		{
			if (proj.ModProjectile is not IVisitorEcho)
				Fire(target, damageDone);
		}

		private void Fire(NPC target, int damage)
		{
			if (!Worn || Player.whoAmI != Main.myPlayer || Player.dead || Drops == 0 || cooldown > 0 ||
				damage <= 0 || target.friendly || target.immortal || target.lifeMax <= 5 || target.type == NPCID.TargetDummy)
				return;
			// A killing blow passes the drop on to another enemy instead of wasting it.
			if (!target.active || target.life <= 0)
				target = TidePulse.Closest(target.Center);
			if (target == null || !TidePulse.Launch(Player, target, stolen: false))
				return;
			cooldown = TideFlask.Cooldown;
			Drops--;
			if (!Main.dedServ && Drops == 0)
				CombatText.NewText(Player.Hitbox, StarwellRay.Sky, Language.GetTextValue("Mods.ArcaneResonance.Starwell.Empty"));
		}
	}

	/// <summary>Players own their mana and friendly projectiles; the server owns contested dew and pool balances.
	/// One server-to-player response carries either a charge count or the NPC slot for the intercepted droplet.</summary>
	public sealed class TideExchange : ModSystem
	{
		private enum Msg : byte { Receive = ArcaneNet.TideFlaskFirst, Request = ArcaneNet.TideFlaskLast }

		public override void OnModLoad()
		{
			ArcaneNet.Register(Msg.Receive, NetReceiver.Client, (r, _) => Accept(Main.LocalPlayer, r.ReadBoolean(), r.ReadByte()));
			ArcaneNet.Register(Msg.Request, NetReceiver.Server, (r, from) => {
				if ((uint)from < Main.maxPlayers)
					Fill(Main.player[from], r.ReadByte());
			});
		}

		internal static void Fill(Player player, int room)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient) {
				ModPacket request = ArcaneNet.Start(Msg.Request);
				request.Write((byte)room);
				request.Send();
				return;
			}
			Deliver(player, false, player.GetModPlayer<TideKeeper>().Draw(room, Main.GameUpdateCount));
		}

		internal static void Catch(Player player, int npc) => Deliver(player, true, npc);

		private static void Deliver(Player player, bool caught, int value)
		{
			if (Main.netMode == NetmodeID.Server) {
				ModPacket packet = ArcaneNet.Start(Msg.Receive);
				packet.Write(caught);
				packet.Write((byte)value);
				packet.Send(player.whoAmI);
			}
			else
				Accept(player, caught, value);
		}

		internal static void Accept(Player player, bool caught, int value)
		{
			if (!caught) {
				player.GetModPlayer<TideKeeper>().Receive(value);
				return;
			}
			if (player.dead)
				return;
			player.Glyphs().RestoreMana(StarwellRay.ManaPerDrop);
			if ((uint)value < Main.maxNPCs && Main.npc[value] is { active: true, ModNPC: StarwellRay } ray)
				TidePulse.Launch(player, ray, stolen: true);
			if (!Main.dedServ)
				SoundEngine.PlaySound(SoundID.Item4 with { Volume = 0.62f, Pitch = 0.6f }, player.Center);
		}
	}
}
