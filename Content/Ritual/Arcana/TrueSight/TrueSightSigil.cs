using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.TrueSight
{
	/// <summary>
	/// 真视之眼 sigil. Base effect (chosen-design 5.3): for 20 s the caster sees hidden enemies and traps, is immune to
	/// Confused and crits +10% (<see cref="TrueSightBuff"/>); a sight wave rolls out to 30 tiles and hits every enemy once
	/// (bosses at most 6% of max life). The eye sigil and wave are <see cref="TrueSightProj"/>.
	/// Use rules, codex record and save live in <see cref="SigilItemBase"/>.
	/// </summary>
	public sealed class TrueSightSigil : SigilItemBase
	{
		/// <summary>
		/// The sigil a perfect rite makes in this world: a core of the Brain's current signature (random part included),
		/// mirror form. For the debugger (see report: needs integration).
		/// </summary>
		public static SigilData Perfect
		{
			get {
				int[] a = Signatures.Get(NPCID.BrainofCthulhu)?.Aspects ?? new[] { AspectRegistry.Void, AspectRegistry.Chaos };
				return new SigilData(new CrystalData(a[0], a.Length > 1 ? a[1] : AspectRegistry.Chaos, 80, 3), RiteForm.Mirror, false);
			}
		}

		protected override string ArcanumId => TrueSightRite.ArcanumId;

		public override void SetStaticDefaults()
		{
			this.GetLocalization("CoreLine", () => "Core: {0}");
			this.GetLocalization("ResidualLine", () => "Residual sigil: no counter effect");
		}

		public override void SetDefaults()
		{
			base.SetDefaults();
			Item.damage = 40;
			Item.knockBack = 3f;
			Item.shoot = ModContent.ProjectileType<TrueSightProj>();
			Item.UseSound = SoundID.Item29 with { Pitch = -0.3f };
		}

		protected override void SpawnBase(Player player, EntitySource_ItemUse_WithAmmo source, int type, int damage, float knockback)
		{
			player.AddBuff(ModContent.BuffType<TrueSightBuff>(), TrueSightProj.Duration);
			Projectile.NewProjectile(source, player.Center, Vector2.Zero, type, damage, knockback, player.whoAmI);
		}
	}

	/// <summary>真视 on the caster: Hunter + Dangersense sight, Confused immunity, +10% crit. Icon: vanilla Hunter.</summary>
	public sealed class TrueSightBuff : ModBuff
	{
		public const float CritBonus = 10f;

		public override string Texture => $"Terraria/Images/Buff_{BuffID.Hunter}";

		public override void SetStaticDefaults()
		{
			Main.buffNoSave[Type] = true;
			Main.debuff[Type] = false;
		}

		public override void Update(Player player, ref int buffIndex)
		{
			player.detectCreature = true;
			player.dangerSense = true;
			player.buffImmune[BuffID.Confused] = true;
			player.GetCritChance(DamageClass.Generic) += CritBonus;
		}
	}
}
