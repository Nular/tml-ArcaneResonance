using Terraria.GameContent.ItemDropRules;

namespace ArcaneResonance.Common
{
	/// <summary>One extra material at each participant's feet. The underlying rule was made for
	/// treasure bags, so it normally moves the entire coin reward out of the NPC's loot.</summary>
	internal sealed class ParticipantMaterial : DropPerPlayerOnThePlayer
	{
		internal ParticipantMaterial(int type) : base(type, 1, 1, 1, null) { }

		public override ItemDropAttemptResult TryDroppingItem(DropAttemptInfo info)
		{
			float coins = info.npc.value;
			ItemDropAttemptResult result = base.TryDroppingItem(info);
			info.npc.value = coins; // Keep a previous bag rule's zero, too.
			return result;
		}
	}
}
