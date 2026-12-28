using System.Collections.Generic;
using System.Linq;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Players;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace ArcaneResonance.Content.Research
{
	/// <summary>
	/// Hosts <see cref="ResearchPanel"/>; client only. Opening asks the server for the table lock first;
	/// closing (walking away, Esc / inventory, dying) releases it.
	/// </summary>
	public sealed class ResearchUISystem : ModSystem
	{
		private static UserInterface ui;
		private static ResearchPanel panel;
		private static AspectSynthesisPanel synthPanel;
		private static Point16 pending = new(-1, -1);

		public static Point16 TablePos { get; private set; } = new(-1, -1);

		public static bool IsOpen => ui?.CurrentState != null;

		/// <summary>The open table's entity (re-read every time: TE sync replaces the instance).</summary>
		public static ResearchTableEntity Table => IsOpen ? ResearchTableEntity.Find(TablePos) : null;

		public override void Load()
		{
			if (Main.dedServ)
				return;
			ui = new UserInterface();
		}

		public override void Unload()
		{
			ui = null;
			panel = null;
			synthPanel = null;
			ResearchPanel.Unload();
		}

		/// <summary>Built on first open, after localization is loaded (labels are plain strings).</summary>
		private static ResearchPanel Panel
		{
			get {
				if (panel == null) {
					panel = new ResearchPanel();
					panel.Activate();
				}
				return panel;
			}
		}

		/// <summary>M3 S4: the research table's "合成" page (design 3.3), built on first open.</summary>
		private static AspectSynthesisPanel SynthPanel
		{
			get {
				if (synthPanel == null) {
					synthPanel = new AspectSynthesisPanel();
					synthPanel.Activate();
				}
				return synthPanel;
			}
		}

		/// <summary>True while the synthesis page (not the hex board) is the open state.</summary>
		public static bool IsSynthOpen => IsOpen && ui.CurrentState == synthPanel;

		public static void OpenSynth()
		{
			if (IsOpen)
				ui.SetState(SynthPanel);
		}

		public static void OpenBoard()
		{
			if (IsOpen)
				ui.SetState(Panel);
		}

		public static void RequestOpen(Point16 topLeft)
		{
			if (ui == null)
				return;
			if (IsOpen) {
				Close();
				return;
			}
			pending = topLeft;
			ResearchTableNet.SendOpen(topLeft);
		}

		/// <summary>Server answer to <see cref="RequestOpen"/>.</summary>
		internal static void OnLockResult(Point16 p, bool ok, byte holder)
		{
			if (ui == null || p != pending)
				return;
			pending = new Point16(-1, -1);
			if (!ok) {
				string name = holder < Main.maxPlayers && Main.player[holder].active ? Main.player[holder].name : "?";
				Main.NewText(ResearchText.Format("Table.InUse", name), Color.IndianRed);
				SoundEngine.PlaySound(SoundID.MenuClose);
				return;
			}
			TablePos = p;
			Main.LocalPlayer.GetModPlayer<Codex.CodexPlayer>().RecordTableUse(ResearchTableEntity.Find(p)?.Tier ?? 1);
			Panel.ResetFocus();
			ui.SetState(Panel);
			Main.playerInventory = false;
			SoundEngine.PlaySound(SoundID.MenuOpen);
		}

		public static void Close()
		{
			if (!IsOpen)
				return;
			ui.SetState(null);
			ResearchTableNet.SendClose(TablePos);
			SoundEngine.PlaySound(SoundID.MenuClose);
		}

		public override void UpdateUI(GameTime gameTime)
		{
			if (!IsOpen)
				return;
			ResearchTableEntity te = Table;
			Player player = Main.LocalPlayer;
			if (te == null || te.LockedBy != Main.myPlayer) {
				ui.SetState(null); // the server dropped our lock (idle, table broken)
				return;
			}
			if (player.dead || player.Distance(te.Center) > 10 * 16 || Main.playerInventory || player.chest != -1) {
				Close();
				return;
			}
			ui.Update(gameTime);
		}

		public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
		{
			int idx = layers.FindIndex(l => l.Name == "Vanilla: Mouse Text");
			if (idx < 0 || ui == null)
				return;
			layers.Insert(idx, new LegacyGameInterfaceLayer("ArcaneResonance: Research Table", () => {
				if (IsOpen)
					ui.Draw(Main.spriteBatch, new GameTime());
				return true;
			}, InterfaceScaleType.UI));
		}

		public override void OnWorldUnload()
		{
			ui?.SetState(null);
			pending = TablePos = new Point16(-1, -1);
		}
	}
}
