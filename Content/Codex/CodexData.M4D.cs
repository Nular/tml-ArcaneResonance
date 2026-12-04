using ArcaneResonance.Content.Ritual.Sky;
using ArcaneResonance.Content.World.NodeMove;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		/// <summary>
		/// M4 group D (T2-D, node transplant, raising a node, sky rites), text in Localization/*_Mods.ArcaneResonance.Codex.M4D.hjson (TextPrefix "M4D").
		/// New pages and the page whose See leads out to each (three states):
		///   world.transplant  led out of world.node (older page), rite.nodecreate and rite.skyrites; shown as locked until the note 「移脉」 is done or the pliers or an orb are in the bag;
		///   rite.nodecreate   led out of world.transplant and rite.diagram (older page); locked until the note 「立枢」;
		///   rite.skyrites     led out of rite.weather_wind and rite.diagram (older pages) and world.transplant; locked until the note 「天穹盘」 or a sky disc is in the bag.
		/// The See links of the older pages are added here, because their data files are shared; the integrator may move them (docs/dev/m4/t2-d.md, 需集成).
		/// </summary>
		private static void M4D()
		{
			E("world.transplant", "world").TextPrefix("M4D")
				.Locked(Any(R(NodeIds.NoteTransplant), Owned<LeyPliersItem>(), Owned<NodeOrbItem>()))
				.Item<LeyPliersItem>().Item<NodeOrbItem>()
				.See("world.node", "world.ley", "rite.nodecreate", "rite.skyrites");
			E("rite.nodecreate", "rite").TextPrefix("M4D")
				.Locked(Any(R(NodeIds.NoteCreate), R(NodeIds.RiteCreate)))
				.See("world.node", "world.transplant", "rite.diagram", "rite.skyrites");
			E("rite.skyrites", "rite").TextPrefix("M4D")
				.Locked(Any(R(SkyIds.NoteSky), Owned<SkyDiscItem>()))
				.Item<SkyDiscItem>().Tile<SkyDiscTile>()
				.See("rite.weather_wind", "rite.diagram", "rite.pedestal", "world.transplant");

			CodexIndex.RegisterAlias("world.transplant", "节点移植", "移脉钳", "节点晶球", "移脉");
			CodexIndex.RegisterAlias("rite.nodecreate", "立枢");
			CodexIndex.RegisterAlias("rite.skyrites", "天穹仪式", "天穹盘", "唤陨", "星雨", "终月");

			// Leads in from the older pages.
			CodexRegistry.Get("world.node")?.See("world.transplant");
			CodexRegistry.Get("rite.weather_wind")?.See("rite.skyrites");
			CodexRegistry.Get("rite.diagram")?.See("rite.nodecreate", "rite.skyrites");
		}
	}
}
