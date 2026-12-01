namespace ArcaneResonance.Content.Research
{
	/// <summary>Research line messages, ids 32-79 (ArcaneNet.ResearchFirst..ResearchLast). Registered in ResearchTableNet.OnModLoad.</summary>
	public enum ResearchMsg : byte
	{
		/// <summary>Client -> server: x i16, y i16 (any tile of the table). Asks for the table lock.</summary>
		TableOpen = 32,
		/// <summary>Server -> client: x i16, y i16 (top-left), granted bool, holder u8.</summary>
		TableLockResult = 33,
		/// <summary>Client -> server: x i16, y i16. Releases the lock.</summary>
		TableClose = 34,
		/// <summary>Client -> server: x i16, y i16, note u8. Switches the note on the board and clears it.</summary>
		TableSelectNote = 35,
		/// <summary>Client -> server: x i16, y i16, cell u8, aspect u8 (255 = clear).</summary>
		TablePlace = 36,
		/// <summary>Client -> server: x i16, y i16, assisted bool. Completes the note on the board.</summary>
		TableComplete = 37,
		/// <summary>
		/// Server -> client: x i16, y i16 (top-left), note u8, assisted bool, table tier u8, cost count u8,
		/// then count x (aspect u8, amount u16), then the board as it was (HexBoard.Count bytes; M1 review 1.10 restore).
		/// Changed in M2-A1 (was note, assisted, cost); client and server ship together.
		/// </summary>
		TableCompleted = 38,
		/// <summary>Client -> server: x i16, y i16. Clears every placed hex.</summary>
		TableClear = 39,

		// ---- M2 A1 (40-55) ----
		/// <summary>Server -> client: npc whoAmI u8, move id u16. A boss used a move near this player (true name book).</summary>
		TrueNameMove = 40,
		/// <summary>Client -> server: npc type i32, aspect u8, source u8. Share a new signature clue with the team (config).</summary>
		ClueShare = 41,
		/// <summary>Server -> client: from player u8, npc type i32, aspect u8, source u8. A teammate found a clue.</summary>
		ClueShared = 42,
	}
}
