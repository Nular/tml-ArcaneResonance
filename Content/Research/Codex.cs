using System.Collections.Generic;
using System.Linq;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Ritual;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace ArcaneResonance.Content.Research
{
	/// <summary>图录 (simple M1 version, chosen-design 3.1): a book item that opens the codex panel.</summary>
	public sealed class ArcaneCodex : ModItem
	{
		public override void SetDefaults()
		{
			Item.width = 28;
			Item.height = 30;
			Item.useStyle = ItemUseStyleID.HoldUp;
			Item.useTime = 20;
			Item.useAnimation = 20;
			Item.noMelee = true;
			Item.rare = ItemRarityID.Blue;
			Item.value = Item.sellPrice(silver: 5);
		}

		public override bool? UseItem(Player player)
		{
			if (player.whoAmI == Main.myPlayer && player.ItemAnimationJustStarted)
				Codex.CodexUISystem.Toggle();
			return true;
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddRecipeGroup(RecipeGroupID.Wood, 5)
				.AddIngredient(ItemID.Torch, 1)
				.AddTile(TileID.WorkBenches)
				.Register();
		}
	}

	/// <summary>
	/// Codex records that need no other line's code: on each client, a counter debuff seen on a boss within range
	/// is recorded as "this worked on whom" (chosen-design 4.2 step "record"). NPC buffs are synced by vanilla, so this
	/// also works for teammates' sigils. <see cref="RecordAttempt"/> is the hook for the sigil items (see report).
	/// </summary>
	public sealed class CodexSystem : ModSystem
	{
		private const float SeeRange = 150 * 16f;
		private static readonly HashSet<(int npc, int buff)> seenActive = new();

		/// <summary>
		/// Owner's client, after a sigil is released next to a boss: matches = aspects in common with the boss signature
		/// when the form matches (0 = no resonance, 1 = faint, 2+ = aspects matched). Keeps the best result per boss and arcanum.
		/// </summary>
		public static void RecordAttempt(int npcType, string arcanumId, int matches)
		{
			if (Main.dedServ || string.IsNullOrEmpty(arcanumId))
				return;
			ResearchPlayer rp = Main.LocalPlayer.Research();
			var key = (ScanTargets.NpcKey(npcType), arcanumId);
			if (!rp.Attempts.TryGetValue(key, out int best) || matches > best)
				rp.Attempts[key] = matches;
		}

		private static int SeenId(NPC npc, int type) => Common.BossFight.Counts(npc) ? npc.whoAmI : -1 - type;

		// The server sends the actual signature owner (which may differ from a hit part) and the caster.
		// A vanilla buff update can arrive first. Merge it with this confirmation instead of counting twice.
		internal static void Confirmed(NPC target, int type, Signature sig, int caster)
		{
			Player me = Main.LocalPlayer;
			bool own = caster == me.whoAmI;
			if (!own && target.Distance(me.Center) > SeeRange)
				return;
			bool first = seenActive.Add((SeenId(target, type), sig.CounterBuff));
			Observe(me, type, sig, own, first);
		}

		private static void Observe(Player me, int type, Signature sig, bool own, bool first)
		{
			var key = (ScanTargets.NpcKey(type), BuffLoader.GetBuff(sig.CounterBuff)?.FullName ?? sig.CounterBuff.ToString());
			me.Research().Observe(key, own, first);
			if (first)
				foreach (int a in sig.Aspects)
					SignatureClues.Reveal(me, type, a, ClueSource.Attempt);
		}

		public override void PostUpdateNPCs()
		{
			if (Main.dedServ || Main.gameMenu || Main.GameUpdateCount % 15 != 0)
				return;
			Player me = Main.LocalPlayer;
			var now = new HashSet<(int, int)>();
			foreach (NPC npc in Main.ActiveNPCs) {
				// Every NPC with a signature (M2-6): bosses, and event monsters countered by wards (blood moon, goblins).
				if (npc.Distance(me.Center) > SeeRange)
					continue;
				Signature sig = Signatures.Get(npc.type);
				if (sig == null || !npc.HasBuff(sig.CounterBuff))
					continue;
				// A boss counts per NPC; event monsters count once per type while any of them has the counter (not once per zombie).
				int who = SeenId(npc, npc.type);
				if (!now.Add((who, sig.CounterBuff)) || seenActive.Contains((who, sig.CounterBuff)))
					continue;
				Observe(me, npc.type, sig, false, true);
			}
			seenActive.Clear();
			seenActive.UnionWith(now);
		}

		public override void OnWorldUnload() => seenActive.Clear();
	}
}
