using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Configs;
using ArcaneResonance.Common.Net;
using ArcaneResonance.Common.Research;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Research
{
	/// <summary>
	/// The signature clue store (plan.md 2.2 #9) over <see cref="ResearchPlayer.Clues"/>: strings in the save, ints in the API.
	/// Every route ends here: scan (prism), true name (half the runes), attempt (a counter seen working), scholar rumor.
	///  - Local client: records the clue and its first source, prints one line, and with ShareResearchWithTeam on
	///    sends it to the server, which passes it to the same team (team 0 = no team, nothing shared).
	///  - Server: personal data lives on the clients, so a reveal for a player is sent to that player.
	/// </summary>
	public sealed class SignatureClueStore : ModSystem, ISignatureClueStore
	{
		public override void OnModLoad()
		{
			SignatureClues.SetStore(this);
			ArcaneNet.Register(ResearchMsg.ClueShare, NetReceiver.Server, ServerShare);
			ArcaneNet.Register(ResearchMsg.ClueShared, NetReceiver.Client, (r, _) => {
				int who = r.ReadByte();
				int npc = r.ReadInt32();
				int aspect = r.ReadByte();
				byte src = r.ReadByte();
				if (Valid(npc, aspect) && src <= (byte)ClueSource.Scholar)
					AddLocal(npc, aspect, (ClueSource)src, who);
			});
		}

		private static bool Valid(int npcType, int aspect) =>
			npcType > 0 && npcType < NPCLoader.NPCCount && aspect >= 0 && aspect < AspectRegistry.BaseCount;

		public bool Reveal(Player player, int npcType, int aspect, ClueSource src)
		{
			if (!Valid(npcType, aspect))
				return false;
			if (Main.netMode == NetmodeID.Server) {
				Send(player.whoAmI, byte.MaxValue, npcType, aspect, src);
				return true;
			}
			if (player.whoAmI != Main.myPlayer)
				return false;
			if (!AddLocal(npcType, aspect, src, -1))
				return false;
			if (Main.netMode == NetmodeID.MultiplayerClient && ArcaneServerConfig.Instance.ShareResearchWithTeam && player.team != 0) {
				ModPacket p = ArcaneNet.Start(ResearchMsg.ClueShare);
				p.Write(npcType);
				p.Write((byte)aspect);
				p.Write((byte)src);
				p.Send();
			}
			return true;
		}

		/// <summary>Local player: record, say it once, flash a small ring. from = teammate whoAmI, 255 = server, -1 = self.</summary>
		private static bool AddLocal(int npcType, int aspect, ClueSource src, int from)
		{
			Player me = Main.LocalPlayer;
			if (!me.Research().AddClue(npcType, aspect, src))
				return false;
			AspectDef def = AspectRegistry.Get(aspect);
			string boss = Lang.GetNPCNameValue(npcType);
			string text = from >= 0 && from < Main.maxPlayers && from != Main.myPlayer && Main.player[from].active
				? ResearchText.Format("Clue.FromTeam", Main.player[from].name, boss, def.DisplayName.Value)
				: ResearchText.Format("Clue." + src, boss, def.DisplayName.Value);
			Main.NewText(text, def.Color);
			ClueFx.Reveal(me, def.Color);
			return true;
		}

		private static void ServerShare(System.IO.BinaryReader r, int from)
		{
			int npc = r.ReadInt32();
			int aspect = r.ReadByte();
			byte src = r.ReadByte();
			if (!Valid(npc, aspect) || src > (byte)ClueSource.Scholar || from < 0 || from >= Main.maxPlayers)
				return;
			Player sender = Main.player[from];
			if (!sender.active || sender.team == 0 || !ArcaneServerConfig.Instance.ShareResearchWithTeam)
				return;
			for (int i = 0; i < Main.maxPlayers; i++) {
				Player p = Main.player[i];
				if (i != from && p.active && p.team == sender.team)
					Send(i, (byte)from, npc, aspect, (ClueSource)src);
			}
		}

		private static void Send(int to, byte from, int npcType, int aspect, ClueSource src)
		{
			ModPacket p = ArcaneNet.Start(ResearchMsg.ClueShared);
			p.Write(from);
			p.Write(npcType);
			p.Write((byte)aspect);
			p.Write((byte)src);
			p.Send(to);
		}

		public IReadOnlyCollection<int> Known(Player player, int npcType)
		{
			var result = new List<int>();
			if (!player.Research().Clues.TryGetValue(ScanTargets.NpcKey(npcType), out HashSet<string> set))
				return result;
			foreach (string name in set)
				if (AspectRegistry.TryGet(name, out AspectDef def))
					result.Add(def.Id);
			return result;
		}
	}

	/// <summary>A clue lands: a small rune ring closes in on the player and follows them (FxParticle.Follow). Client only.</summary>
	internal static class ClueFx
	{
		public static void Reveal(Player player, Color color)
		{
			if (Main.dedServ)
				return;
			float k = Common.Fx.FxSafety.Intensity(player.whoAmI, player.Center, 48f);
			int n = Common.Fx.FxQuality.Particles(36);
			for (int i = 0; i < n; i++) {
				Common.Fx.FxParticles.Spawn(new Common.Fx.FxParticle {
					Anchor = player.Center,
					Angle = MathHelper.TwoPi * i / n,
					AngularSpeed = 0.09f,
					Radius = 56f,
					RadiusSpeed = 1.1f,
					Scale = 0.16f,
					ScaleEnd = 0.04f,
					Color = color,
					Glow = true,
					MaxLife = 44,
					Motion = Common.Fx.FxMotion.Orbit,
					Sprite = i % 3 == 0 ? Common.Fx.FxSprite.Spark : Common.Fx.FxSprite.Glow,
					Follow = Common.Fx.FxParticles.FollowPlayer(player.whoAmI),
					Intensity = k,
				});
			}
			Lighting.AddLight(player.Center, color.ToVector3() * 0.6f * k);
			Terraria.Audio.SoundEngine.PlaySound(SoundID.Item29 with { Volume = 0.5f, Pitch = 0.3f }, player.Center);
		}
	}
}
