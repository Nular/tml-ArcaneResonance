namespace ArcaneResonance.Common.Net
{
	/// <summary>
	/// Every ModPacket type of the mod. Integration-only file (docs/dev/conventions.md).
	/// Ranges are reserved per group so parallel branches do not collide:
	///   0-31 core, 32-79 A (research), 80-127 B (alchemy), 128-191 C (ritual), 192-254 later.
	/// Never renumber a shipped value; add new ones at the end of the group's range.
	/// </summary>
	public enum ArcaneMessageType : byte
	{
		// ---- core 0-31 ----
		/// <summary>Client -> server: x0 i16, y0 i16, w u8, h u8 (cells).</summary>
		AuraRegionRequest = 0,
		/// <summary>Server -> client: x0 i16, y0 i16, w u8, h u8, then w*h cells.</summary>
		AuraRegionSync = 1,
		/// <summary>Server -> clients: n u16, then n * (index i32 + cell).</summary>
		AuraCellDelta = 2,

		// ---- A research 32-79 ----

		// ---- B alchemy 80-127 ----

		// ---- C ritual 128-191 ----
	}
}
