using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Research;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Common.Npcs
{
	/// <summary>
	/// Base of this mod's town NPCs (A1 学者, B2 女巫; plan.md 2.2 #12). Abstract, so tML does not load it.
	/// A subclass sets the look (texture, frame count) and fills <see cref="Lines"/>, <see cref="Rumor"/>, <see cref="CanMoveIn"/>
	/// and <see cref="AddShop"/>. Dialogue, rumors and shop all follow the local player's progress.
	/// shortcut: R0a keeps vanilla town AI (aiStyle 7) and a guide-like frame setup; groups adjust frames when the art exists.
	/// </summary>
	public abstract class ArcaneTownNPCBase : ModNPC
	{
		/// <summary>Frames of the walk sheet; the M2 art plan draws walk frames and a head only (plan.md 7).</summary>
		protected virtual int FrameCount => 25;

		/// <summary>Move-in check (world progress, research of the players, a house).</summary>
		protected abstract bool CanMoveIn(int numTownNPCs);

		/// <summary>Plain lines for this player's progress. At least one.</summary>
		protected abstract IReadOnlyList<string> Lines(Player player);

		/// <summary>
		/// A rumor that points at an unknown signature aspect (chosen-design 4.6 "学者 NPC 按进度说一句传闻"), or null.
		/// Use <see cref="SignatureClues.Known"/> to skip what the player already knows.
		/// </summary>
		protected virtual string Rumor(Player player) => null;

		/// <summary>Register shop(s) here: new NPCShop(Type).Add(...).Register().</summary>
		protected virtual void AddShop() { }

		public override void SetStaticDefaults()
		{
			Main.npcFrameCount[Type] = FrameCount;
			NPCID.Sets.ExtraFramesCount[Type] = 9;
			NPCID.Sets.AttackFrameCount[Type] = 4;
			NPCID.Sets.DangerDetectRange[Type] = 700;
			NPCID.Sets.AttackType[Type] = 0;
			NPCID.Sets.AttackTime[Type] = 90;
			NPCID.Sets.AttackAverageChance[Type] = 30;
		}

		public override void SetDefaults()
		{
			NPC.townNPC = true;
			NPC.friendly = true;
			NPC.width = 18;
			NPC.height = 40;
			NPC.aiStyle = NPCAIStyleID.Passive;
			NPC.damage = 10;
			NPC.defense = 15;
			NPC.lifeMax = 250;
			NPC.HitSound = SoundID.NPCHit1;
			NPC.DeathSound = SoundID.NPCDeath1;
			NPC.knockBackResist = 0.5f;
			AnimationType = NPCID.Guide;
		}

		public override bool CanTownNPCSpawn(int numTownNPCs) => CanMoveIn(numTownNPCs);

		public override string GetChat()
		{
			Player player = Main.LocalPlayer;
			string rumor = Rumor(player);
			if (rumor != null && Main.rand.NextBool(3))
				return rumor;
			IReadOnlyList<string> lines = Lines(player);
			return lines == null || lines.Count == 0 ? "..." : lines[Main.rand.Next(lines.Count)];
		}

		public override void AddShops() => AddShop();
	}
}
