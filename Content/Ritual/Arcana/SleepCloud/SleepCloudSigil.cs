using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.SleepCloud
{
	/// <summary>
	/// 安眠香云 sigil. Base effect (chosen-design 5.3): a 20 s cloud of sleep smoke where it is cast (<see cref="SleepCloudProj"/>):
	/// players inside regenerate (<see cref="SleepCloudRegenBuff"/>), enemies inside (not bosses) move and act 25% slower.
	/// Use rules, codex record and save live in <see cref="SigilItemBase"/>.
	/// </summary>
	public sealed class SleepCloudSigil : SigilItemBase
	{
		/// <summary>
		/// The sigil a perfect rite makes in this world: a core of the Queen Bee's current signature (random part included),
		/// domain form. For the debugger (see report: needs integration).
		/// </summary>
		public static SigilData Perfect
		{
			get {
				int[] a = Signatures.Get(NPCID.QueenBee)?.Aspects ?? new[] { AspectRegistry.Life, AspectRegistry.Air };
				return new SigilData(new CrystalData(a[0], a.Length > 1 ? a[1] : AspectRegistry.Air, 80, 3), RiteForm.Domain, false);
			}
		}

		protected override string ArcanumId => SleepCloudRite.ArcanumId;

		public override void SetStaticDefaults()
		{
			this.GetLocalization("CoreLine", () => "Core: {0}");
			this.GetLocalization("ResidualLine", () => "Residual sigil: no counter effect");
		}

		public override void SetDefaults()
		{
			base.SetDefaults();
			Item.damage = 0;
			Item.shoot = ModContent.ProjectileType<SleepCloudProj>();
			Item.UseSound = SoundID.Item45 with { Pitch = -0.4f, Volume = 0.7f };
		}

		protected override void SpawnBase(Player player, EntitySource_ItemUse_WithAmmo source, int type, int damage, float knockback) =>
			Projectile.NewProjectile(source, player.Center, Vector2.Zero, type, 0, 0f, player.whoAmI);
	}

	/// <summary>Inside the sleep cloud: +3 life per second (under ArcaneLimits' +4/s). Icon: vanilla Honey.</summary>
	public sealed class SleepCloudRegenBuff : ModBuff
	{
		public const int LifeRegen = 6; // lifeRegen counts half points per second

		public override string Texture => $"Terraria/Images/Buff_{BuffID.Honey}";

		public override void SetStaticDefaults()
		{
			Main.buffNoSave[Type] = true;
			Main.debuff[Type] = false;
		}

		public override void Update(Player player, ref int buffIndex) => player.lifeRegen += LifeRegen;
	}

	/// <summary>安眠 counter on the Queen Bee. Applied by the server (SigilSystem.TryApplyCounter); vanilla syncs NPC buffs.</summary>
	public sealed class SleepCloudDebuff : ModBuff
	{
		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = true;
			Main.buffNoSave[Type] = true;
		}
	}
}
