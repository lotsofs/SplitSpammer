using System.Collections.Generic;

namespace LiveSplit.UI.Components.SplitSpammer
{
	/// <summary>
	/// The races (cprace): for each of races 0 to 24, the countdown's end, every checkpoint and the first win. The ASL's
	/// region "Races", with Heli Hell (24) given its settings (the ASL's loop stopped at 23), Into the Country (6) reading
	/// the right counter, and each checkpoint labelled with the area it is in.
	/// Read 2026-12-20 in the leak's racetour block and the shipped CPRACE: every race runs in cprace, the story ones too
	/// (race 0 is High Stakes, Low-Rider's, started by the CESAR loop once cesar1 ends; 7 and 8 are Wu Zi Mu's and
	/// Farewell, my love's). The player is the last racer (playaz = total_racers - 1), and cpcounter[] (257@) counts each
	/// racer's checkpoints: 0 until GO, 1 at GO, as every racer starts on its own grid spot, then 1 more per checkpoint up
	/// to total_checkpoints (250@), whose values are the ASL's counts below. total_racers (256@) is 6 for races 0 to 5
	/// and 9 to 18, 4 for 6 to 8, 1 for the air races and 12 for the stadium races, so the player's counter is
	/// cpcounter[5], [3], [0] or [11]; the ASL read [5] for race 6, a counter no racer uses there.
	/// got_race_made_progress[race] is set in the frame after the last checkpoint, only when CJ finished first, and only
	/// the first time; for races 0, 7 and 8 the story mission's counter rises in the same frame.
	/// The checkpoint areas were generated from the shipped CPRACE's coordinates: the smallest zone in the game's info.zon
	/// whose box holds the checkpoint (as the game's own lookup picks), named from american.gxt; four checkpoints over the
	/// sea, outside every zone, are "near" the closest one.
	/// </summary>
	public class Races : IModule
	{
		const string RacesId = "Races";
		const string Thread = "cprace";
		// Races 0 to 24 have settings; 25 and 26 are the stadium races (item SRC), whose ids the check builds already
		const int RacesWithSettings = 25;
		const int AllRaces = 27;

		// The game's race names (RACE00 to RACE24 in its text), as the ASL has them
		static readonly string[] Names =
		{
			"Lowrider Race", "Little Loop", "Backroad Wanderer", "City Circuit", "Vinewood", "Freeway", "Into the Country",
			"Badlands A", "Badlands B",
			"Dirtbike Danger", "Bandito County", "Go-Go Karting", "San Fierro Fastlane", "San Fierro Hills", "Country Endurance",
			"SF to LV", "Dam Rider", "Desert Tricks", "LV Ringroad",
			"World War Ace", "Barnstorming", "Military Service", "Chopper Checkpoint", "Whirly Bird Waypoint", "Heli Hell",
		};

		// The ASL's checkpoint counts, the start included: the game's total_checkpoints for each race, 25 and 26 too
		static readonly int[] CheckpointCounts =
		{
			12, 11, 19, 19, 21, 23, 27, 31, 33,
			19, 20, 16, 16, 41, 42,
			27, 25, 27, 21,
			35, 62, 70, 27, 27, 28,
			8, 14,
		};

		// The ASL's groups, with the races in each
		static readonly (string Id, string Label, int First, int Last)[] Cities =
		{
			("raceLS", "Los Santos", 0, 8),
			("raceSF", "San Fierro", 9, 14),
			("raceLV", "Las Venturas", 15, 18),
			("raceA", "Air", 19, 24),
		};

		// Races that are part of a story mission, whose pass splits in the same frame as the win: off by default
		static readonly Dictionary<int, string> StoryMissions = new Dictionary<int, string>
		{
			{ 0, "High Stakes, Low-Rider" },
			{ 7, "Wu Zi Mu" },
			{ 8, "Farewell, my love" },
		};

		// Where each checkpoint after the start is: the area and the zone, generated as the summary says
		static readonly string[][] Places =
		{
			new[] { "Verdant Bluffs, BLUF2", "Verdant Bluffs, BLUF1b", "Santa Maria Beach, SMB1", "Richman, RIH4", "Rodeo, ROD2b", "Rodeo, ROD2b", "Rodeo, ROD2a", "Rodeo, ROD1c", "Rodeo, ROD3a", "Rodeo, ROD3a", "Santa Maria Beach, SMB1" }, // 0
			new[] { "East Beach, EBE1", "East Beach, EBE1", "Los Flores, LFL1b", "East Los Santos, ELS1a", "East Los Santos, ELS1b", "Los Flores, LFL1a", "East Beach, EBE2a", "East Beach, EBE2a", "East Beach, EBE1", "East Beach, EBE1" }, // 1
			new[] { "Richman, RIH3b", "Richman, RIH4", "Richman, RIH4", "Richman, RIH5b", "Mulholland, MUL1a", "Mulholland, MUL5c", "Red County, RED", "Mulholland, MUL2b", "Mulholland, MUL2b", "Red County, RED", "Red County, RED", "Mulholland, MUL1a", "Richman, RIH2", "Richman, RIH2", "Richman, RIH3b", "Richman, RIH3a", "Richman, RIH3a", "Richman, RIH6b" }, // 2
			new[] { "Idlewood, IWD1", "Idlewood, IWD2", "East Los Santos, ELS3a", "East Los Santos, ELS4", "East Beach, EBE2b", "East Beach, EBE2b", "East Beach, EBE1", "East Beach, EBE1", "Los Flores, LFL1b", "East Los Santos, ELS1b", "Las Colinas, CHC2a", "Las Colinas, CHC1a", "Glen Park, GLN1b", "Mulholland Intersection, MULINT", "Downtown Los Santos, LDT4", "Downtown Los Santos, LDT5", "Commerce, COM3", "Idlewood, IWD1" }, // 3
			new[] { "Market, MKT1", "Temple, SUN3b", "Mulholland Intersection, MULINT", "Mulholland, MUL3", "Red County, RED", "Mulholland, MUL5c", "Mulholland, MUL1a", "Richman, RIH5a", "Richman, RIH4", "Richman, RIH4", "Richman, RIH6b", "Rodeo, ROD2b", "Rodeo, ROD2b", "Rodeo, ROD4c", "Rodeo, ROD3b", "Marina, MAR3", "Verona Beach, VERO1", "Market, MKT2", "Market, MKT2", "Market, MKT1" }, // 4
			new[] { "Market, MKT3", "Market, MKT1", "Commerce, COM1b", "Commerce, COM2", "Idlewood, IWD1", "Idlewood, IWD1", "Jefferson, JEF3b", "East Los Santos, ELS3b", "Idlewood, IWD2", "Idlewood, IWD1", "Commerce, COM3", "Commerce, COM2", "Downtown Los Santos, LDT4", "Mulholland Intersection, MULINT", "Mulholland Intersection, MULINT", "Temple, SUN3b", "Temple, SUN2", "Temple, SUN1", "Richman, RIH5a", "Vinewood, VIN1b", "Rodeo, ROD2b", "Market Station, MARKST" }, // 5
			new[] { "Los Santos, LA", "Los Santos International, LAIR2b", "Los Santos International, LAIR2b", "Los Santos International, LAIR2b", "Ocean Docks, LDOC3a", "Ocean Docks, LDOC3c", "East Beach, EBE3c", "East Beach, EBE1", "Las Colinas, CHC4a", "Red County, RED", "North Rock, NROCK", "Red County, RED", "Hankypanky Point, HANKY", "Red County, RED", "Red County, RED", "Montgomery Intersection, MONINT", "Montgomery Intersection, MONINT", "Montgomery Intersection, MONINT", "Red County, RED", "Red County, RED", "Red County, RED", "Mulholland Intersection, MULINT", "Commerce, COM2", "Verdant Bluffs, BLUF2", "Verdant Bluffs, BLUF2", "Los Santos International, LAIR1" }, // 6
			new[] { "Red County, RED", "Red County, RED", "Red County, RED", "Fern Ridge, FERN", "Fern Ridge, FERN", "Fern Ridge, FERN", "Red County, RED", "Red County, RED", "Blueberry, BLUEB", "Blueberry, BLUEB", "Blueberry, BLUEB1", "Blueberry Acres, BLUAC", "Blueberry Acres, BLUAC", "Blueberry Acres, BLUAC", "Blueberry Acres, BLUAC", "The Panopticon, PANOP", "The Panopticon, PANOP", "The Panopticon, PANOP", "The Panopticon, PANOP", "The Panopticon, PANOP", "The Panopticon, PANOP", "The Panopticon, PANOP", "The Panopticon, PANOP", "The Panopticon, PANOP", "The Panopticon, PANOP", "The Panopticon, PANOP", "The Panopticon, PANOP", "The Panopticon, PANOP", "The Panopticon, PANOP", "The Panopticon, PANOP" }, // 7
			new[] { "The Panopticon, PANOP", "The Panopticon, PANOP", "The Panopticon, PANOP", "The Panopticon, PANOP", "The Panopticon, PANOP", "The Panopticon, PANOP", "The Panopticon, PANOP", "The Panopticon, PANOP", "The Panopticon, PANOP", "The Panopticon, PANOP", "The Panopticon, PANOP", "The Panopticon, PANOP", "The Panopticon, PANOP", "The Panopticon, PANOP", "The Panopticon, PANOP", "Blueberry Acres, BLUAC", "Blueberry Acres, BLUAC", "Blueberry Acres, BLUAC", "Blueberry Acres, BLUAC", "Blueberry, BLUEB1", "Blueberry, BLUEB", "Blueberry, BLUEB", "Red County, RED", "Red County, RED", "Red County, RED", "Fern Ridge, FERN", "Fern Ridge, FERN", "Fern Ridge, FERN", "Red County, RED", "Red County, RED", "Red County, RED", "Red County, RED" }, // 8
			new[] { "Back o Beyond, BACKO", "Back o Beyond, BACKO", "Shady Creeks, CREEK", "Shady Creeks, CREEK", "Shady Creeks, CREEK", "Shady Creeks, CREEK", "Whetstone, WHET", "Whetstone, WHET", "Shady Creeks, CREEK", "Shady Creeks, CREEK", "Shady Creeks, CREEK", "Flint County, FLINTC", "Flint County, FLINTC", "Flint County, FLINTC", "Back o Beyond, BACKO", "Back o Beyond, BACKO", "Back o Beyond, BACKO", "Los Santos Inlet, LSINL" }, // 9
			new[] { "Whetstone, WHET", "Shady Creeks, CREEK", "Shady Creeks, CREEK", "Shady Creeks, CREEK1", "Shady Creeks, CREEK1", "Shady Creeks, CREEK", "Shady Creeks, CREEK", "Shady Creeks, CREEK", "Shady Creeks, CREEK", "Shady Creeks, CREEK", "Shady Creeks, CREEK", "Back o Beyond, BACKO", "Back o Beyond, BACKO", "Back o Beyond, BACKO", "Back o Beyond, BACKO", "Back o Beyond, BACKO", "Back o Beyond, BACKO", "Back o Beyond, BACKO", "Back o Beyond, BACKO" }, // 10
			new[] { "Avispa Country Club, CUNTC2", "Ocean Flats, OCEAF2", "Hashbury, HASH", "Queens, WESTP2", "Queens, WESTP2", "Ocean Flats, OCEAF2", "Queens, WESTP2", "Queens, WESTP2", "City Hall, CITYS", "Ocean Flats, OCEAF2", "Ocean Flats, OCEAF2", "Ocean Flats, OCEAF2", "Ocean Flats, OCEAF2", "Avispa Country Club, CUNTC2", "Avispa Country Club, CUNTC2" }, // 11
			new[] { "Paradiso, PARA", "Juniper Hollow, JUNIHO", "Calton Heights, CALT", "Esplanade North, ESPN3", "Esplanade North, ESPN3", "Downtown, SFDWT2", "Downtown, SFDWT1", "Downtown, SFDWT1", "Calton Heights, CALT", "Calton Heights, CALT", "Juniper Hill, JUNIHI", "Paradiso, PARA", "Paradiso, PARA", "Palisades, BAYV", "Paradiso, PARA" }, // 12
			new[] { "Downtown, SFDWT3", "Esplanade North, ESPN3", "Esplanade North, ESPN3", "Calton Heights, CALT", "Calton Heights, CALT", "Calton Heights, CALT", "Calton Heights, CALT", "Chinatown, CHINA", "King's, THEA1", "King's, THEA1", "Downtown, SFDWT5", "Downtown, SFDWT6", "Downtown, SFDWT6", "Doherty, DOH2", "Doherty, DOH2", "Foster Valley, SILLY4", "Foster Valley, SILLY1", "Foster Valley, SILLY2", "Whetstone, WHET", "Mount Chiliad, MTCHI2", "Foster Valley, SILLY1", "San Fierro, SF", "Missionary Hill, HILLP", "Missionary Hill, HILLP", "Missionary Hill, HILLP", "Missionary Hill, HILLP", "Missionary Hill, HILLP", "San Fierro, SF", "Missionary Hill, HILLP", "Avispa Country Club, CUNTC2", "Foster Valley, SILLY3", "Doherty, DOH1", "Doherty, DOH2", "Doherty, DOH2", "Doherty, DOH2", "Easter Basin, EASB1", "Easter Basin, EASB1", "Easter Basin, EASB1", "Downtown, SFDWT4", "Downtown, SFDWT3" }, // 13
			new[] { "Easter Bay Airport, SFAIR1", "Easter Tunnel, ETUNN", "San Fierro, SF", "Red County, RED", "Red County, RED", "Fallen Tree, HAUL", "Red County, RED", "Flint County, FLINTC", "Flint County, FLINTC", "Flint County, FLINTC", "Flint County, FLINTC", "Flint County, FLINTC", "Flint County, FLINTC", "Flint County, FLINTC", "Back o Beyond, BACKO", "Back o Beyond, BACKO", "Flint County, FLINTC", "Back o Beyond, BACKO", "Back o Beyond, BACKO", "Back o Beyond, BACKO", "Los Santos Inlet, LSINL", "Los Santos Inlet, LSINL", "Flint County, FLINTC", "Flint Intersection, FLINTI", "Flint County, FLINTC", "Flint County, FLINTC", "Flint County, FLINTC", "Flint County, FLINTC", "Flint County, FLINTC", "Flint County, FLINTC", "Whetstone, WHET", "Whetstone, WHET", "Whetstone, WHET", "San Fierro, SF", "San Fierro, SF", "Whetstone, WHET", "Whetstone, WHET", "Whetstone, WHET", "Whetstone, WHET", "Foster Valley, SILLY1", "Foster Valley, SILLY1" }, // 14
			new[] { "Juniper Hollow, JUNIHO", "Paradiso, PARA", "Battery Point, BATTP", "Gant Bridge, GANTB", "Gant Bridge, GANTB", "Bayside, SUNNN", "Bayside, SUNNN", "Tierra Robada, ROBAD", "Bayside Tunnel, BYTUN", "Tierra Robada, ROBAD", "Tierra Robada, ROBAD", "Tierra Robada, ROBAD", "Tierra Robada, ROBAD", "Tierra Robada, ROBAD1", "Robada Intersection, ROBINT", "Tierra Robada, ROBAD1", "Tierra Robada, ROBAD1", "Red County, RED", "Red County, RED", "Bone County, BONE", "Hunter Quarry, QUARY", "Bone County, BONE", "Las Venturas, VE", "Blackfield Intersection, BINT1", "Julius Thruway West, JTW1", "Julius Thruway West, JTW1" }, // 15
			new[] { "Tierra Robada, ROBAD", "Tierra Robada, ROBAD", "Tierra Robada, ROBAD", "Tierra Robada, ROBAD", "Las Barrancas, BARRA", "Tierra Robada, ROBAD1", "Tierra Robada, ROBAD1", "Bone County, BONE", "Fort Carson, CARSO", "Bone County, BONE", "Fort Carson, CARSO", "Fort Carson, CARSO", "Bone County, BONE", "Bone County, BONE", "Bone County, BONE", "Bone County, BONE", "Regular Tom, TOM", "Bone County, BONE", "Bone County, BONE", "Bone County, BONE", "Bone County, BONE", "The Sherman Dam, DAM", "The Sherman Dam, DAM", "The Sherman Dam, DAM" }, // 16
			new[] { "El Castillo del Diablo, ELCA", "El Castillo del Diablo, ELCA", "Arco del Oeste, ARCO", "Arco del Oeste, ARCO", "Tierra Robada, ROBAD", "Valle Ocultado, VALLE", "Tierra Robada, ROBAD", "Tierra Robada, ROBAD", "Tierra Robada, ROBAD", "El Quebrados, ELQUE", "Tierra Robada, ROBAD", "Tierra Robada, ROBAD", "Tierra Robada, ROBAD", "Tierra Robada, ROBAD", "Tierra Robada, ROBAD", "Tierra Robada, ROBAD", "Tierra Robada, ROBAD", "Tierra Robada, ROBAD", "Tierra Robada, ROBAD", "Tierra Robada, ROBAD", "Tierra Robada, ROBAD", "The Sherman Dam, DAM", "The Sherman Dam, DAM", "Bone County, BONE", "Bone County, BONE", "Bone County, BONE" }, // 17
			new[] { "Julius Thruway South, JTS1", "Julius Thruway South, JTS1", "Julius Thruway South, JTS1", "Rockshore East, RSE", "Julius Thruway East, JTE1", "Julius Thruway East, JTE1", "Julius Thruway East, JTE1", "Julius Thruway East, JTE1", "Julius Thruway East, JTE1", "Julius Thruway North, JTN2", "Julius Thruway North, JTN3", "Julius Thruway North, JTN6", "Julius Thruway North, JTN5", "Pilson Intersection, PINT", "Julius Thruway West, JTW1", "Julius Thruway West, JTW1", "Julius Thruway West, JTW1", "Julius Thruway West, JTW1", "Blackfield Intersection, BINT1", "Blackfield Intersection, BINT4" }, // 18
			new[] { "Los Santos International, LAIR2b", "Los Santos International, LAIR2b", "Los Santos, LA", "Los Santos International, LAIR1", "Verdant Bluffs, BLUF2", "Commerce, THALL1", "Pershing Square, PER1", "Commerce, COM2", "Downtown Los Santos, LDT4", "Mulholland Intersection, MULINT", "Mulholland Intersection, MULINT", "Red County, RED", "Red County, RED", "Red County, RED", "Red County, RED", "Red County, RED", "Red County, RED", "Red County, RED", "Red County, RED", "Red County, RED", "Red County, RED", "Los Santos, LA", "Los Santos, LA", "Jefferson, JEF1a", "East Los Santos, ELS3b", "East Los Santos, ELS3a", "Ganton, GAN2", "Willowfield, LIND3", "Ocean Docks, LDOC2", "Los Santos, LA", "Ocean Docks, LDOC4", "Ocean Docks, LDOC3b", "Los Santos International, LBAG3", "Los Santos International, LAIR2b" }, // 19
			new[] { "Easter Bay Airport, SFAIR3", "Easter Bay Airport, SFAIR3", "Easter Bay Airport, SFAIR5", "Red County, RED", "Red County, RED", "Red County, RED", "Easter Bay Airport, SFAIR1", "Easter Bay Airport, SFAIR1", "Easter Bay Airport, SFAIR1", "Foster Valley, SILLY1", "Foster Valley, SILLY1", "Missionary Hill, HILLP", "Mount Chiliad, MTCHI3", "Foster Valley, SILLY2", "Mount Chiliad, MTCHI2", "Whetstone, WHET", "Whetstone, WHET", "Whetstone, WHET", "Whetstone, WHET", "Shady Creeks, CREEK", "Shady Creeks, CREEK", "Shady Creeks, CREEK", "Shady Creeks, CREEK", "Shady Creeks, CREEK", "Whetstone, WHET", "near Whetstone, WHET", "near Whetstone, WHET", "near Flint County, FLINTC", "Flint County, FLINTC", "Whetstone, WHET", "Shady Creeks, CREEK", "Flint County, FLINTC", "Back o Beyond, BACKO", "Leafy Hollow, LEAFY", "Leafy Hollow, LEAFY", "Flint County, FLINTC", "Flint County, FLINTC", "Flint County, FLINTC", "The Farm, FARM", "Easter Bay Chemicals, EBAY", "Red County, RED", "Red County, RED", "Red County, RED", "Red County, RED", "Red County, RED", "Flint Water, FLINW", "Flint County, FLINTC", "Los Santos, LA", "Los Santos, LA", "Red County, RED", "Blueberry, BLUEB", "Blueberry, BLUEB1", "Blueberry, BLUEB1", "Red County, RED", "Blueberry Acres, BLUAC", "Red County, RED", "Red County, RED", "Red County, RED", "Red County, RED", "Easter Bay Airport, SFAIR5", "Easter Bay Airport, SFAIR5" }, // 20
			new[] { "Verdant Meadows, MEAD", "Bone County, BONE", "Bone County, BONE", "Tierra Robada, ROBAD", "Valle Ocultado, VALLE", "Tierra Robada, ROBAD", "Tierra Robada, ROBAD", "Tierra Robada, ROBAD", "The Sherman Dam, DAM", "Sherman Reservoir, SHERR", "Tierra Robada, ROBAD1", "Tierra Robada, ROBAD1", "Bone County, BONE", "Tierra Robada, ROBAD1", "Red County, RED", "Red County, RED", "Tierra Robada, ROBAD1", "Garver Bridge, GARV", "San Fierro, SF", "Esplanade East, ESPE1", "Esplanade North, ESPN2", "Esplanade North, ESPN1", "Esplanade North, ESPN1", "San Fierro Bay, SANB1", "Gant Bridge, GANTB", "Tierra Robada, ROBAD", "Bayside, SUNNN", "Bayside, SUNNN", "Bayside Marina, SUNMA", "Tierra Robada, ROBAD", "Tierra Robada, ROBAD", "Tierra Robada, ROBAD", "Tierra Robada, ROBAD", "Tierra Robada, ROBAD", "Tierra Robada, ROBAD", "Tierra Robada, ROBAD", "El Castillo del Diablo, ELCA", "El Castillo del Diablo, ELCA1", "Bone County, BONE", "Verdant Meadows, MEAD", "Bone County, BONE", "Bone County, BONE", "Las Venturas, VE", "Bone County, BONE", "Bone County, BONE", "Bone County, BONE", "Verdant Meadows, MEAD", "Bone County, BONE", "El Castillo del Diablo, ELCA1", "Bone County, BONE", "Regular Tom, TOM", "Tierra Robada, ROBAD1", "Tierra Robada, ROBAD1", "Tierra Robada, ROBAD1", "Tierra Robada, ROBAD1", "Garver Bridge, GARV", "San Fierro, SF", "Easter Basin, EASB1", "Downtown, SFDWT6", "Doherty, DOH2", "Garcia, GARC", "Queens, WESTP2", "Ocean Flats, OCEAF2", "Ocean Flats, OCEAF3", "Missionary Hill, HILLP", "Missionary Hill, HILLP", "Mount Chiliad, MTCHI3", "Mount Chiliad, MTCHI1", "near Whetstone, WHET" }, // 21
			new[] { "Verdant Meadows, MEAD", "Bone County, BONE", "Bone County, BONE", "Las Payasadas, PAYAS", "Bone County, BONE", "El Castillo del Diablo, ELCA", "El Castillo del Diablo, ELCA", "El Castillo del Diablo, ELCA", "Bone County, BONE", "Tierra Robada, ROBAD", "The Sherman Dam, DAM", "Tierra Robada, ROBAD", "Tierra Robada, ROBAD", "Tierra Robada, ROBAD", "Tierra Robada, ROBAD", "Tierra Robada, ROBAD", "Tierra Robada, ROBAD", "Tierra Robada, ROBAD", "Tierra Robada, ROBAD", "Tierra Robada, ROBAD", "Tierra Robada, ROBAD", "El Quebrados, ELQUE", "Tierra Robada, ROBAD", "Tierra Robada, ROBAD", "Valle Ocultado, VALLE", "Tierra Robada, ROBAD" }, // 22
			new[] { "Downtown, SFDWT6", "Downtown, SFDWT6", "Easter Basin, EASB1", "Easter Basin, EASB1", "Easter Basin, EASB1", "Downtown, SFDWT5", "Downtown, SFDWT5", "Financial, FINA", "Financial, FINA", "Downtown, SFDWT2", "Downtown, SFDWT1", "Calton Heights, CALT", "Calton Heights, CALT", "Downtown, SFDWT5", "Downtown, SFDWT5", "Downtown, SFDWT5", "Downtown, SFDWT4", "Esplanade East, ESPE3", "Esplanade North, ESPN3", "Esplanade North, ESPN2", "Calton Heights, CALT", "Calton Heights, CALT", "Esplanade North, ESPN1", "Battery Point, BATTP", "Battery Point, BATTP", "Palisades, BAYV" }, // 23
			new[] { "El Corona, ELCO1", "Verdant Bluffs, BLUF2", "Commerce, THALL1", "Commerce, COM1a", "Commerce, COM1b", "Commerce, COM2", "Downtown Los Santos, LDT5", "Downtown Los Santos, LDT7", "Glen Park, GLN1", "Glen Park, GLN1b", "Mulholland Intersection, MULINT", "Mulholland Intersection, MULINT", "Temple, SUN3a", "Market, MKT1", "Market, MKT1", "Downtown Los Santos, LDT3", "Downtown Los Santos, LDT5", "Downtown Los Santos, LDT7", "Idlewood, IWD1", "Commerce, COM4", "Pershing Square, PER1", "Verdant Bluffs, BLUF2", "Verdant Bluffs, BLUF1b", "Verdant Bluffs, BLUF1a", "Verdant Bluffs, BLUF1a", "Verdant Bluffs, BLUF1a", "Los Santos International, LAIR1" }, // 24
		};

		static string RaceId(int race) => "cprace_" + race;
		static string CountdownEndedId(int race) => RaceId(race) + "CountdownEnded";
		static string CheckpointId(int race, int checkpoint) => RaceId(race) + "Checkpoint" + checkpoint;
		static string WonId(int race) => RaceId(race) + "Won";
		// For the lapped stadium races: the lap counter's own value, 0 in the first lap
		static string LapId(int race, int lap) => RaceId(race) + "Lap" + lap;
		static string WonFlagName(int race) => "got_race_made_progress[" + race + "]";

		public void AddSettings(SettingsTree tree)
		{
			tree.Add(RacesId, "Races", true, null, "SideMissions");
			foreach (var city in Cities)
			{
				tree.Add(city.Id, city.Label, true, null, RacesId);
				for (int race = city.First; race <= city.Last; race++)
					AddRace(tree, race, city.Id);
			}
		}

		static void AddRace(SettingsTree tree, int race, string parentId)
		{
			string id = RaceId(race);
			// A story mission's race is off by default, so its win doesn't split beside the mission's pass
			bool story = StoryMissions.TryGetValue(race, out string mission);
			string raceTooltip = story ? $"Part of {mission}, whose \"Mission passed\" comes just after \"Race won\"." : null;
			tree.Add(id, Names[race], !story, raceTooltip, parentId);
			tree.Add(CountdownEndedId(race), "Race start (countdown end)", false, "At GO!, as CJ gets control", id);
			int last = CheckpointCounts[race] - 1;
			for (int checkpoint = 1; checkpoint <= last; checkpoint++)
			{
				string place = Places[race][checkpoint - 1];
				if (checkpoint < last)
					tree.Add(CheckpointId(race, checkpoint), $"Checkpoint {checkpoint} ({place})", false, null, id);
				else
					tree.Add(CheckpointId(race, checkpoint), $"Checkpoint {checkpoint}, finish ({place})", false,
						"As CJ crosses the finish line, also when he doesn't finish first", id);
			}
			tree.Add(WonId(race), "Race won", true,
				"As CJ finishes first, only the first time this race is won in the save. Comes just after the finish checkpoint.", id);
		}

		public void AddChecks(SplitEngine engine)
		{
			WatcherSet w = engine.Watchers;
			engine.RegisterThread(Thread, null);

			w.AddScmGlobal("race_selection", 352);
			for (int race = 0; race < AllRaces; race++)
				w.AddScmGlobal(WonFlagName(race), 2300 + race);
			// The player's checkpoint counter, cpcounter[total_racers - 1], and for the stadium races the lap counter
			w.AddScmMissionLocal("cpcounter[0]", 257);
			w.AddScmMissionLocal("cpcounter[3]", 260);
			w.AddScmMissionLocal("cpcounter[5]", 262);
			w.AddScmMissionLocal("cpcounter[11]", 268);
			w.AddScmMissionLocal("lap_cpcounter[11]", 284);

			// The ASL's order of reads and returns
			engine.AddCheck(() =>
			{
				if (engine.LastStartedMission != Thread)
					return null;
				int race = w.Get("race_selection").Current;
				// Not the ASL: a value with no won flag would throw every tick
				if (race < 0 || race >= AllRaces)
					return null;

				bool lapped = false;
				string counterName = "cpcounter[5]";
				if (race >= 6 && race <= 8)
					counterName = "cpcounter[3]";   // the ASL: only 7 and 8
				else if (race >= 25)
				{
					lapped = true;
					counterName = "cpcounter[11]";
				}
				else if (race >= 19)
					counterName = "cpcounter[0]";
				IntWatcher checkpoint = w.Get(counterName);

				IntWatcher won = w.Get(WonFlagName(race));
				if (won.Changed && won.Current == 1)
					engine.TrySplit(WonId(race));

				string lapId = null;
				if (lapped)
				{
					IntWatcher lap = w.Get("lap_cpcounter[11]");
					lapId = LapId(race, lap.Old);
					if (lap.Changed && lap.Current > lap.Old)
						engine.TrySplit(lapId);
				}

				// The checkpoint just reached: the counter's old value, 0 being the start at GO
				if (checkpoint.Changed && checkpoint.Current > checkpoint.Old)
				{
					if (lapped)
						return lapId + "Checkpoint" + checkpoint.Old;
					return checkpoint.Old == 0 ? CountdownEndedId(race) : CheckpointId(race, checkpoint.Old);
				}
				return null;
			});
		}
	}
}
