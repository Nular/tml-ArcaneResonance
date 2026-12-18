namespace ArcaneResonance.Content.Ritual
{
	/// <summary>Ritual line messages, ids 128-191 (ArcaneNet.RitualFirst..RitualLast). Registered in RitualNet.OnModLoad.</summary>
	public enum RitualMsg : byte
	{
		/// <summary>Client -> server: x i16, y i16, crystal (5 B since M3 T0: a, b, quality, tier, trait). The client already took the crystal from its hand.</summary>
		InsertCore = 128,
		/// <summary>Client -> server: x i16, y i16.</summary>
		TakeCore = 129,
		/// <summary>Client -> server: x i16, y i16, refund ticket u8, selected recipe u8, preview digest (32 bytes).</summary>
		StartRequest = 130,
		/// <summary>Server -> client: reason u8, effective recipe u8. Refund uses the original ticket.</summary>
		StartRejected = 131,
		/// <summary>Server -> clients: x i16, y i16, result u8 (RiteResult), recipe u8 (RiteKind).</summary>
		RiteResult = 132,
		/// <summary>Client -> server: form u8, crystal (5 B since M3 T0: a, b, quality, tier, trait), residual bool, cursor x f32, y f32 (K2, M3 round 3; the server sorts targets by it and treats it as untrusted).</summary>
		SigilCast = 133,
		/// <summary>Server -> clients: npc u8, duration u16, signature owner (NPC type, i32; a part or area target shows its boss's line), sigil caster i16 (-1 for wards).</summary>
		SigilCounter = 134,
		/// <summary>Server -> clients: fight active bool, team counters u8 (F1: the per-player used mask is gone).</summary>
		SigilFightState = 135,
		/// <summary>Client -> server: pedestal top x i16, y i16. The client already paid the mana.</summary>
		TendPedestal = 136,
	}
}
