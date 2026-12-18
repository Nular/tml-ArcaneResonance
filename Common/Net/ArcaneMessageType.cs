namespace ArcaneResonance.Common.Net
{
	/// <summary>
	/// Core messages (ids 0-31). Each group has its own enum in its own folder, in its own range
	/// (see <see cref="ArcaneNet"/>). Never renumber a shipped value.
	/// </summary>
	public enum ArcaneMessageType : byte
	{
		/// <summary>Client -> server: x0 i16, y0 i16, w u8, h u8 (cells).</summary>
		AuraRegionRequest = 0,
		/// <summary>Server -> client: x0 i16, y0 i16, w u8, h u8, then w*h cells.</summary>
		AuraRegionSync = 1,
		/// <summary>Server -> clients: n u16, then n * (index i32 + cell).</summary>
		AuraCellDelta = 2,
		/// <summary>Client -> server: debugger action u8 (+ args). Only honoured when the server's DebugTools is on.</summary>
		DebugAction = 3,
		/// <summary>Client -> server: player u8, count u16, ids. The server keeps a copy for gating checks.</summary>
		PlayerResearch = 4,
		/// <summary>Client -> server: n u8, then n * (cell x i16, cell y i16, amount u8). Common.Aura.Dissonance, once a second.</summary>
		DissonanceReport = 5,
		/// <summary>Server -> one client: ticket u8, refund percent u8. Common.Net.ClientRefunds (M1 review 1.5 / 1.6).</summary>
		RefundSettle = 6,
		/// <summary>Client -> server: x i16, y i16 (written by ArcaneNet caller), item (ItemIO, with stack), ticket u8. M3 S3: a craft rite's work slot.</summary>
		RiteWorkInsert = 7,
		/// <summary>Client -> server: x i16, y i16. M3 S3: takes the work item back out of a craft rite's work slot.</summary>
		RiteWorkTake = 8,
		/// <summary>Client -> server: current missing mana u8. The server selects and debits one pool.</summary>
		PoolRegenRequest = 9,
		/// <summary>Server -> client: grant id u8, amount u8.</summary>
		PoolRegenGrant = 10,
		/// <summary>Client -> server: grant id u8, unused amount u8 (e.g. natural regen during transit).</summary>
		PoolRegenReturn = 11,
	}
}
