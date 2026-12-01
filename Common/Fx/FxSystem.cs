using System;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneResonance.Common.Fx
{
	/// <summary>
	/// Client-side FX plumbing: creates textures and the primitive effect, ticks particles,
	/// and draws the two particle layers. Nothing here runs on a dedicated server.
	///
	/// Draw layers (checked against the decompiled 1.4.4.9 Main.DoDraw):
	///   BehindNPCs        = detour before Main.DoDraw_DrawNPCsOverTiles (spriteBatch is ended there).
	///   BehindProjectiles = ModSystem.PostDrawTiles (after NPCs, before all projectiles and players).
	/// Projectile-owned shapes (circles, beams) are drawn by the projectile itself; see FxDraw.
	/// </summary>
	public sealed class FxSystem : ModSystem
	{
		public override void Load()
		{
			if (Main.dedServ)
				return;
			Main.QueueMainThreadAction(() => {
				GraphicsDevice gd = Main.instance.GraphicsDevice;
				FxTextures.Create(gd);
				FxPrim.Init(gd);
			});
			On_Main.DoDraw_DrawNPCsOverTiles += DrawBehindNPCs;
		}

		public override void Unload()
		{
			if (Main.dedServ)
				return;
			On_Main.DoDraw_DrawNPCsOverTiles -= DrawBehindNPCs;
			Main.QueueMainThreadAction(() => {
				FxTextures.Dispose();
				FxPrim.Dispose();
			});
			FxParticles.Clear();
			FxQuality.Reset();
		}

		public override void OnWorldUnload()
		{
			FxParticles.Clear();
			FxQuality.Reset();
		}

		public override void PostUpdateDusts()
		{
			if (Main.dedServ)
				return;
			FxParticles.Update();
			FxQuality.UpdateAutoDowngrade();
		}

		public override void PostDrawTiles()
		{
			if (FxParticles.Count == 0)
				return;
			FxDraw.BeginWorld(Main.spriteBatch);
			FxParticles.Draw(Main.spriteBatch, FxLayer.BehindProjectiles);
			Main.spriteBatch.End();
		}

		/// <summary>
		/// World-anchored effects with no projectile (e.g. a running rite) draw here, behind NPCs.
		/// Called on clients only, with Main.spriteBatch ended: use FxPrim directly, or FxDraw.BeginWorld for sprites.
		/// Subscribe in a ModSystem.Load (if !Main.dedServ), unsubscribe in Unload.
		/// </summary>
		public static event Action DrawWorldBehindNPCs;

		private static void DrawBehindNPCs(On_Main.orig_DoDraw_DrawNPCsOverTiles orig, Main self)
		{
			try {
				DrawWorldBehindNPCs?.Invoke();
			}
			catch (Exception e) {
				ModContent.GetInstance<ArcaneResonance>().Logger.Warn($"FX draw failed: {e.Message}");
			}
			if (FxParticles.Count > 0) {
				FxDraw.BeginWorld(Main.spriteBatch);
				FxParticles.Draw(Main.spriteBatch, FxLayer.BehindNPCs);
				Main.spriteBatch.End();
			}
			orig(self);
		}
	}

	/// <summary>SpriteBatch state helpers matching vanilla world drawing.</summary>
	public static class FxDraw
	{
		/// <summary>Begins with the same state vanilla uses for projectiles (Deferred, AlphaBlend, Main.Transform).</summary>
		public static void BeginWorld(SpriteBatch sb) =>
			sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.Transform);

		/// <summary>
		/// For ModProjectile.PreDraw: ends the vanilla batch, queues primitives through FxPrim (prims callback),
		/// flushes them, then restarts the batch so sprites can follow in the same PreDraw.
		/// </summary>
		public static void PrimsInsideProjectileDraw(System.Action prims)
		{
			BeginPrimsInProjectileDraw();
			prims();
			EndPrimsInProjectileDraw();
		}

		/// <summary>
		/// Same as <see cref="PrimsInsideProjectileDraw"/> without a callback, so a per-frame draw that needs local values
		/// does not allocate a closure (M1 review 5.4). Always pair with <see cref="EndPrimsInProjectileDraw"/>.
		/// </summary>
		public static void BeginPrimsInProjectileDraw()
		{
			Main.spriteBatch.End();
			FxPrim.Begin();
		}

		public static void EndPrimsInProjectileDraw()
		{
			FxPrim.Flush();
			BeginWorld(Main.spriteBatch);
		}
	}
}
