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
		/// <summary>Server -> client: note u8, assisted bool, cost count u8, then count x (aspect u8, amount u16).</summary>
		TableCompleted = 38,
		/// <summary>Client -> server: x i16, y i16. Clears every placed hex.</summary>
		TableClear = 39,
	}
}
