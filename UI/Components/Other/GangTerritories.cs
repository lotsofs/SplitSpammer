using System;
using System.Linq;

namespace LiveSplit.UI.Components.SplitSpammer
{
	/// <summary>
	/// Gang territories, in Los Santos (before The Green Sabre) and Return to Los Santos (after Vertical Bird): the count
	/// held, and for each territory the war's start and each wave cleared. The ASL's region "Gang Territories", with these
	/// changes: the territory table is the game's (the ASL counts the two MONINT zones as two records, so from ROBINT on,
	/// PLS and LIND3 among them, it read the next territory's record); Los Sepulcros is skipped while its script runs, not
	/// only while it is the first script (it takes Grove's share of GAN1 and GAN2 away and gives it back); a war's start is
	/// the radar mode turning to flashing, so a zone with the no-police bit counts too; wave 2 is Grove taking the largest
	/// share when it didn't have it before (the ASL compared Grove's old share with the enemies' new one); every territory
	/// is looked at each tick, where the ASL stopped at the first change; the count is read as an int, not a byte; the held
	/// counts end at 378, the territories' records plus SAN_AND; and the waves are labelled "Wave n cleared". Seen on the
	/// running game 2026-12-21 with a probe, through Doberman's war for Glen Park (see GameAddresses.ZoneInfo).
	/// </summary>
	public class GangTerritories : IModule
	{
		const string RootId = "territories";
		static readonly string[] Groups = { "territories_ls", "territories_rtls" };
		const int MaxHeld = 378;

		static string HeldGroupId(string group) => group + "_held";
		static string HeldId(string group, int count) => group + "_held" + count;
		static string SpecificId(string group) => group + "_specific";
		static string AreaId(string group, string key) => key == "Other" ? group + "_other" : group + "_zone_" + key;
		static string OtherAreaId(string group, string key) => group + "_other_" + key;
		static string TerritoryId(string group, string label) => group + "_" + label;
		static string FightStartedId(string group, string label) => group + "_" + label + "_fightStarted";
		static string WaveClearedId(string group, string label, int wave) => group + "_" + label + "_wave" + wave + "Cleared";

		// The ASL's notes on some counts, by count: (Los Santos, Return to Los Santos)
		static string HeldNote(int count, bool returnToLosSantos)
		{
			if (!returnToLosSantos)
			{
				switch (count)
				{
					case 11: return "starting count on a new game";
					case 12: return "Glen Park during Doberman";
				}
			}
			else
			{
				switch (count)
				{
					case 1: return "Grove Street during Home Coming";
					case 2: return "gained for free after Home Coming";
					case 3: return "Glen Park during Beat Down on B Dup";
					case 5: return "total number gained solely from story missions";
					case 7: return "\"Gang Territories Part 1\" in common any% NMG routes";
					case 9: return "after Grove 4 Life in common any% NMG routes";
					case 17: return "required territory count sans Grove 4 Life";
					case 19: return "requirement to unlock End of the Line";
					case 57: return "all + Varrios Los Aztecas territories";
				}
			}
			switch (count)
			{
				case 53: return "all";
				// The ASL's 378 and 379, which counted the two MONINT zones as two territories
				case 377: return "entire map glitch";
				case 378: return "entire map glitch + SAN_AND";
			}
			return null;
		}

		// The Los Santos areas, and "Other" for the rest: (text key, name), in the ASL's order
		static readonly (string Key, string Name)[] Areas =
		{
			("EBE", "East Beach"),
			("ELS", "East Los Santos"),
			("GAN", "Ganton"),
			("GLN", "Glen Park"),
			("IWD", "Idlewood"),
			("JEF", "Jefferson"),
			("CHC", "Las Colinas"),
			("LFL", "Los Flores"),
			("PLS", "Playa del Seville"),
			("SMB", "Santa Maria Beach"),
			("SUN", "Temple"),
			("VERO", "Verona Beach"),
			("VIN", "Vinewood"),
			("LIND", "Willowfield"),
			("Other", "Other territories (from glitch)"),
		};

		// The areas under "Other territories (from glitch)": (text key, name), in the ASL's order
		static readonly (string Key, string Name)[] OtherAreas =
		{
			("SUN", "Temple"),
			("VIN", "Vinewood"),
			("ELS", "East Los Santos"),
			("JEF", "Jefferson"),
			("LIND", "Willowfield"),
			("GLN", "Glen Park"),
			("ALDEA", "Aldea Malvada"),
			("ANGPI", "Angel Pine"),
			("ARCO", "Arco del Oeste"),
			("CUNTC", "Avispa Country Club"),
			("BACKO", "Back o Beyond"),
			("BATTP", "Battery Point"),
			("SUNMA", "Bayside Marina"),
			("BYTUN", "Bayside Tunnel"),
			("SUNNN", "Bayside"),
			("BEACO", "Beacon Hill"),
			("BFC", "Blackfield Chapel"),
			("BFLD", "Blackfield"),
			("BLUAC", "Blueberry Acres"),
			("BLUEB", "Blueberry"),
			("BONE", "Bone County"),
			("CALI", "Caligula's Palace"),
			("CALT", "Calton Heights"),
			("CHINA", "Chinatown"),
			("CITYS", "City Hall"),
			("LOT", "Come-A-Lot"),
			("COM", "Commerce"),
			("CONF", "Conference Center"),
			("CRANB", "Cranberry Station"),
			("CREE", "Creek"),
			("DILLI", "Dillimore"),
			("DOH", "Doherty"),
			("LDT", "Downtown Los Santos"),
			("SFDWT", "Downtown"),
			("EASB", "Easter Basin"),
			("SFAIR", "Easter Bay Airport"),
			("EBAY", "Easter Bay Chemicals"),
			("ETUNN", "Easter Tunnel"),
			("ELCA", "El Castillo del Diablo"),
			("ELCO", "El Corona"),
			("ELQUE", "El Quebrados"),
			("ESPE", "Esplanade East"),
			("ESPN", "Esplanade North"),
			("HAUL", "Fallen Tree"),
			("FALLO", "Fallow Bridge"),
			("FERN", "Fern Ridge"),
			("FINA", "Financial"),
			("FISH", "Fisher's Lagoon"),
			("FLINTC", "Flint County"),
			("FLINTI", "Flint Intersection"),
			("FLINTR", "Flint Range"),
			("FLINW", "Flint Water"),
			("CARSO", "Fort Carson"),
			("SILLY", "Foster Valley"),
			("FRED", "Frederick Bridge"),
			("GANTB", "Gant Bridge"),
			("GARC", "Garcia"),
			("GARV", "Garver Bridge"),
			("PALMS", "Green Palms"),
			("GGC", "Greenglass College"),
			("HBARNS", "Hampton Barns"),
			("HANKY", "Hankypanky Point"),
			("HGP", "Harry Gold Parkway"),
			("HASH", "Hashbury"),
			("TOPFA", "Hilltop Farm"),
			("QUARY", "Hunter Quarry"),
			("JTE", "Julius Thruway East"),
			("JTN", "Julius Thruway North"),
			("JTS", "Julius Thruway South"),
			("JTW", "Julius Thruway West"),
			("JUNIHI", "Juniper Hill"),
			("JUNIHO", "Juniper Holow"),
			("KACC", "K.A.C.C. Military Fuels"),
			("KINC", "Kincaid Bridge"),
			("THEA", "King's"),
			("BARRA", "Las Barrancas"),
			("BRUJA", "Las Brujas"),
			("PAYAS", "Las Payasadas"),
			("VAIR", "Las Venturas Airport"),
			("VE", "Las Venturas"),
			("LDM", "Last Dime Motel"),
			("LEAFY", "Leafy Hollow"),
			("PROBE", "Lil' Probe Inn"),
			("LDS", "Linden Side"),
			("LINDEN", "Linden Station"),
			("LST", "Linden Station"),
			("LMEX", "Little Mexico"),
			("LSINL", "Los Santos Inlet"),
			("LAIR", "Los Santos International"),
			("LA", "Los Santos"),
			("LVA", "LVA Freight Depot"),
			("MAR", "Marina"),
			("MARKST", "Market Station"),
			("MKT", "Market"),
			("MART", "Martin Bridge"),
			("HILLP", "Missionary Hill"),
			("MONINT", "Montgomery Intersection"),
			("MONT", "Montgomery"),
			("MTCHI", "Mount Chiliad"),
			("MULINT", "Mulholland Intersection"),
			("MUL", "Mulholland"),
			("NROCK", "North Rock"),
			("LDOC", "Ocean Docks"),
			("OCEAF", "Ocean Flats"),
			("OCTAN", "Octane Springs"),
			("OVS", "Old Venturas Split"),
			("BAYV", "Palisad"),
			("PALO", "Palomino Creek"),
			("PARA", "Paradiso"),
			("PER1", "Pershing Square"),
			("PILL", "Pilgrim"),
			("PINT", "Pilson Intersection"),
			("PIRA", "Pirates in Men's Pants"),
			("PRP", "Prickle Pine"),
			("WESTP", "Queens"),
			("RIE", "Randolph Industrial Estate"),
			("RED", "Red County"),
			("REDE", "Redsands East"),
			("REDW", "Redsands West"),
			("TOM", "Regular Tom"),
			("REST", "Restricted Area"),
			("RIH", "Richman"),
			("BINT", "Robada Intersection"),
			("ROBINT", "Robada Intersection"),
			("ROCE", "Roca Escalante"),
			("RSE", "Rockshore East"),
			("RSW", "Rockshore West"),
			("ROD", "Rodeo"),
			("ROY", "Royal Casino"),
			("SASO", "San Andreas Sound"),
			("SANB", "San Fierro Bay"),
			("SF", "San Fierro"),
			("CIVI", "Santa Flora"),
			("SHACA", "Shady Cabin"),
			("CREEK", "Shady Creeks"),
			("SHERR", "Sherman Reservoir"),
			("SRY", "Sobell Rail Yards"),
			("SPIN", "Spinybed"),
			("STAR", "Starfish Casino"),
			("BIGE", "The Big Ear'"),
			("CAM", "The Camel's Toe"),
			("RING", "The Clown's Pocket"),
			("ISLE", "The Emerald Isle"),
			("FARM", "The Farm"),
			("DRAG", "The Four Dragons Casino"),
			("HIGH", "The High Roller"),
			("MAKO", "The Mako Span"),
			("PANOP", "The Panopticon"),
			("PINK", "The Pink Swan"),
			("DAM", "The Sherman Dam"),
			("STRIP", "The Strip"),
			("VISA", "The Visage"),
			("ROBAD", "Tierra Robada"),
			("UNITY", "Unity Station"),
			("VALLE", "Valle Ocultado"),
			("BLUF", "Verdant Bluffs"),
			("MEAD", "Verdant Meadows"),
			("WHET", "Whetstone"),
			("WWE", "Whitewood Estates"),
			("YBELL", "Yellow Bell Golf Course"),
			("YELLOW", "Yellow Bell Station"),
		};

		// Every territory: its zone label as the game has it, its area's text key, its record in the zone-info array, and
		// whether it is one of the 53 Los Santos territories; in the ASL's order (the Los Santos ones, then the rest)
		static readonly (string Label, string Area, int Record, bool InLosSantos)[] All =
		{
			("SMB1", "SMB", 202, true),
			("SMB2", "SMB", 203, true),
			("VERO1", "VERO", 117, true),
			("VERO2", "VERO", 121, true),
			("VERO3", "VERO", 120, true),
			("VERO4A", "VERO", 112, true),
			("VERO4B", "VERO", 113, true),
			("VIN2", "VIN", 191, true),
			("SUN1", "SUN", 192, true),
			("SUN3A", "SUN", 185, true),
			("SUN3B", "SUN", 186, true),
			("SUN3C", "SUN", 187, true),
			("SUN4", "SUN", 193, true),
			("CHC1A", "CHC", 145, true),
			("CHC1B", "CHC", 146, true),
			("CHC2A", "CHC", 148, true),
			("CHC2B", "CHC", 147, true),
			("CHC3", "CHC", 169, true),
			("CHC4A", "CHC", 167, true),
			("CHC4B", "CHC", 168, true),
			("GLN1", "GLN", 324, true),
			("GLN2A", "GLN", 138, true),
			("JEF1A", "JEF", 144, true),
			("JEF1B", "JEF", 143, true),
			("JEF2", "JEF", 142, true),
			("JEF3B", "JEF", 158, true),
			("JEF3C", "JEF", 141, true),
			("ELS1A", "ELS", 161, true),
			("ELS1B", "ELS", 162, true),
			("ELS2", "ELS", 163, true),
			("ELS3A", "ELS", 157, true),
			("ELS3B", "ELS", 159, true),
			("ELS4", "ELS", 156, true),
			("LFL1A", "LFL", 164, true),
			("LFL1B", "LFL", 165, true),
			("EBE1", "EBE", 166, true),
			("EBE2A", "EBE", 154, true),
			("EBE2B", "EBE", 155, true),
			("EBE3C", "EBE", 153, true),
			("IWD1", "IWD", 136, true),
			("IWD2", "IWD", 137, true),
			("IWD3A", "IWD", 133, true),
			("IWD3B", "IWD", 134, true),
			("IWD4", "IWD", 135, true),
			("IWD5", "IWD", 149, true),
			("GAN1", "GAN", 151, true),
			("GAN2", "GAN", 150, true),
			("LIND1A", "LIND", 105, true),
			("LIND1B", "LIND", 106, true),
			("LIND2A", "LIND", 107, true),
			("LIND2B", "LIND", 108, true),
			("LIND3", "LIND", 374, true),
			("PLS", "PLS", 369, true),
			("ALDEA", "ALDEA", 48, false),
			("ANGPI", "ANGPI", 40, false),
			("ARCO", "ARCO", 59, false),
			("BACKO", "BACKO", 42, false),
			("BARRA", "BARRA", 50, false),
			("BATTP", "BATTP", 3, false),
			("BAYV", "BAYV", 6, false),
			("BEACO", "BEACO", 363, false),
			("BFC1", "BFC", 297, false),
			("BFC2", "BFC", 298, false),
			("BFLD1", "BFLD", 289, false),
			("BFLD2", "BFLD", 290, false),
			("BIGE", "BIGE", 321, false),
			("BINT1", "BINT", 280, false),
			("BINT2", "BINT", 279, false),
			("BINT3", "BINT", 281, false),
			("BINT4", "BINT", 282, false),
			("BLUAC", "BLUAC", 75, false),
			("BLUEB", "BLUEB", 71, false),
			("BLUEB1", "BLUEB", 70, false),
			("BLUF1A", "BLUF", 103, false),
			("BLUF1B", "BLUF", 114, false),
			("BLUF2", "BLUF", 115, false),
			("BONE", "BONE", 85, false),
			("BRUJA", "BRUJA", 56, false),
			("BYTUN", "BYTUN", 320, false),
			("CALI1", "CALI", 242, false),
			("CALI2", "CALI", 243, false),
			("CALT", "CALT", 19, false),
			("CAM", "CAM", 240, false),
			("CARSO", "CARSO", 51, false),
			("CHINA", "CHINA", 25, false),
			("CITYS", "CITYS", 7, false),
			("CIVI", "CIVI", 5, false),
			("COM1A", "COM", 125, false),
			("COM1B", "COM", 126, false),
			("COM2", "COM", 127, false),
			("COM3", "COM", 132, false),
			("COM4", "COM", 129, false),
			("CONF1A", "CONF", 123, false),
			("CONF1B", "CONF", 122, false),
			("CONST1", "STAR", 362, false),
			("CRANB", "CRANB", 330, false),
			("CREE", "CREE", 251, false),
			("CREEK", "CREEK", 78, false),
			("CREEK1", "CREEK", 79, false),
			("CUNTC1", "CUNTC", 367, false),
			("CUNTC2", "CUNTC", 347, false),
			("CUNTC3", "CUNTC", 368, false),
			("DAM", "DAM", 49, false),
			("DILLI", "DILLI", 68, false),
			("DOH1", "DOH", 31, false),
			("DOH2", "DOH", 32, false),
			("DRAG", "DRAG", 229, false),
			("EASB1", "EASB", 35, false),
			("EASB2", "EASB", 36, false),
			("EBAY", "EBAY", 93, false),
			("EBAY2", "EBAY", 94, false),
			("ELCA", "ELCA", 334, false),
			("ELCA1", "ELCA", 335, false),
			("ELCA2", "ELCA", 336, false),
			("ELCO1", "ELCO", 116, false),
			("ELCO2", "ELCO", 104, false),
			("ELQUE", "ELQUE", 47, false),
			("ELS3C", "ELS", 160, false),
			("ESPE1", "ESPE", 37, false),
			("ESPE2", "ESPE", 38, false),
			("ESPE3", "ESPE", 39, false),
			("ESPN1", "ESPN", 15, false),
			("ESPN2", "ESPN", 16, false),
			("ESPN3", "ESPN", 17, false),
			("ETUNN", "ETUNN", 319, false),
			("FALLO", "FALLO", 77, false),
			("FARM", "FARM", 46, false),
			("FERN", "FERN", 67, false),
			("FINA", "FINA", 18, false),
			("FISH", "FISH", 309, false),
			("FLINTC", "FLINTC", 92, false),
			("FLINTI", "FLINTI", 340, false),
			("FLINTR", "FLINTR", 44, false),
			("FLINW", "FLINW", 318, false),
			("FRED", "FRED", 73, false),
			("GANTB", "GANTB", 87, false),
			("GANTB1", "GANTB", 88, false),
			("GARC", "GARC", 30, false),
			("GARV", "GARV", 310, false),
			("GARV1", "GARV", 311, false),
			("GARV2", "GARV", 312, false),
			("GGC1", "GGC", 287, false),
			("GGC2", "GGC", 288, false),
			("GLN1B", "GLN", 139, false),
			("HANKY", "HANKY", 61, false),
			("HASH", "HASH", 13, false),
			("HAUL", "HAUL", 45, false),
			("HBARNS", "HBARNS", 66, false),
			("HGP", "HGP", 266, false),
			("HIGH", "HIGH", 231, false),
			("HILLP", "HILLP", 348, false),
			("ISLE", "ISLE", 248, false),
			("JEF3A", "JEF", 140, false),
			("JTE1", "JTE", 256, false),
			("JTE2", "JTE", 254, false),
			("JTE3", "JTE", 259, false),
			("JTE4", "JTE", 258, false),
			("JTN1", "JTN", 257, false),
			("JTN2", "JTN", 260, false),
			("JTN3", "JTN", 261, false),
			("JTN4", "JTN", 262, false),
			("JTN5", "JTN", 263, false),
			("JTN6", "JTN", 265, false),
			("JTN7", "JTN", 299, false),
			("JTN8", "JTN", 270, false),
			("JTS1", "JTS", 235, false),
			("JTS2", "JTS", 237, false),
			("JTW1", "JTW", 236, false),
			("JTW2", "JTW", 264, false),
			("JUNIHI", "JUNIHI", 24, false),
			("JUNIHO", "JUNIHO", 14, false),
			("KACC", "KACC", 250, false),
			("KINC", "KINC", 313, false),
			("KINC1", "KINC", 314, false),
			("KINC2", "KINC", 315, false),
			("LA", "LA", 83, false),
			("LAIR1", "LAIR", 101, false),
			("LAIR2A", "LAIR", 102, false),
			("LAIR2B", "LAIR", 357, false),
			("LBAG1", "LAIR", 359, false),
			("LBAG2", "LAIR", 360, false),
			("LBAG3", "LAIR", 361, false),
			("LDM", "LDM", 293, false),
			("LDOC1A", "LDOC", 356, false),
			("LDOC1B", "LDOC", 110, false),
			("LDOC2", "LDOC", 373, false),
			("LDOC3A", "LDOC", 325, false),
			("LDOC3B", "LDOC", 358, false),
			("LDOC3C", "LDOC", 370, false),
			("LDOC4", "LDOC", 109, false),
			("LDS", "LDS", 255, false),
			("LDT1A", "LDT", 182, false),
			("LDT1B", "LDT", 183, false),
			("LDT1C", "LDT", 184, false),
			("LDT3", "LDT", 173, false),
			("LDT4", "LDT", 172, false),
			("LDT5", "LDT", 170, false),
			("LDT6", "LDT", 174, false),
			("LDT7", "LDT", 171, false),
			("LDT8", "LDT", 377, false),
			("LEAFY", "LEAFY", 43, false),
			("LIND4A", "LIND", 375, false),
			("LIND4C", "LIND", 152, false),
			("LINDEN", "LINDEN", 326, false),
			("LMEX1A", "LMEX", 130, false),
			("LMEX1B", "LMEX", 131, false),
			("LOT", "LOT", 239, false),
			("LSINL", "LSINL", 316, false),
			("LST", "LST", 253, false),
			("LVA1", "LVA", 278, false),
			("LVA2", "LVA", 283, false),
			("LVA3", "LVA", 284, false),
			("LVA4", "LVA", 285, false),
			("LVA5", "LVA", 286, false),
			("LVBAG", "VAIR", 355, false),
			("MAKO", "MAKO", 74, false),
			("MAR1", "MAR", 118, false),
			("MAR2", "MAR", 119, false),
			("MAR3", "MAR", 111, false),
			("MARKST", "MARKST", 329, false),
			("MART", "MART", 76, false),
			("MEAD", "MEAD", 57, false),
			("MKT1", "MKT", 344, false),
			("MKT2", "MKT", 345, false),
			("MKT3", "MKT", 179, false),
			("MKT4", "MKT", 181, false),
			("MONINT", "MONINT", 338, false),
			("MONT", "MONT", 64, false),
			("MONT1", "MONT", 65, false),
			("MTCHI1", "MTCHI", 351, false),
			("MTCHI2", "MTCHI", 349, false),
			("MTCHI3", "MTCHI", 350, false),
			("MTCHI4", "MTCHI", 352, false),
			("MUL1A", "MUL", 196, false),
			("MUL1B", "MUL", 197, false),
			("MUL1C", "MUL", 201, false),
			("MUL2A", "MUL", 177, false),
			("MUL2B", "MUL", 178, false),
			("MUL3", "MUL", 176, false),
			("MUL4", "MUL", 195, false),
			("MUL5A", "MUL", 198, false),
			("MUL5B", "MUL", 199, false),
			("MUL5C", "MUL", 200, false),
			("MUL6", "MUL", 190, false),
			("MUL7A", "MUL", 188, false),
			("MUL7B", "MUL", 189, false),
			("MULINT", "MULINT", 175, false),
			("NROCK", "NROCK", 63, false),
			("OCEAF1", "OCEAF", 8, false),
			("OCEAF2", "OCEAF", 9, false),
			("OCEAF3", "OCEAF", 10, false),
			("OCTAN", "OCTAN", 53, false),
			("OVS", "OVS", 249, false),
			("PALMS", "PALMS", 54, false),
			("PALO", "PALO", 62, false),
			("PANOP", "PANOP", 72, false),
			("PARA", "PARA", 4, false),
			("PAYAS", "PAYAS", 58, false),
			("PER1", "PER1", 128, false),
			("PILL1", "PILL", 244, false),
			("PILL2", "PILL", 307, false),
			("PINK", "PINK", 230, false),
			("PINT", "PINT", 300, false),
			("PIRA", "PIRA", 232, false),
			("PROBE", "PROBE", 322, false),
			("PRP1", "PRP", 302, false),
			("PRP2", "PRP", 303, false),
			("PRP3", "PRP", 304, false),
			("PRP4", "PRP", 306, false),
			("QUARY", "QUARY", 52, false),
			("RED", "RED", 91, false),
			("REDE1", "REDE", 267, false),
			("REDE2", "REDE", 268, false),
			("REDE3", "REDE", 269, false),
			("REDW1", "REDW", 272, false),
			("REDW2", "REDW", 271, false),
			("REDW3", "REDW", 273, false),
			("REDW4", "REDW", 274, false),
			("REST", "REST", 337, false),
			("RIE", "RIE", 296, false),
			("RIH1A", "RIH", 225, false),
			("RIH1B", "RIH", 226, false),
			("RIH2", "RIH", 224, false),
			("RIH3A", "RIH", 221, false),
			("RIH3B", "RIH", 222, false),
			("RIH4", "RIH", 223, false),
			("RIH5A", "RIH", 215, false),
			("RIH5B", "RIH", 216, false),
			("RIH6A", "RIH", 219, false),
			("RIH6B", "RIH", 220, false),
			("RING", "RING", 372, false),
			("ROBAD", "ROBAD", 86, false),
			("ROBAD1", "ROBAD", 90, false),
			("ROBINT", "ROBINT", 339, false),
			("ROCE1", "ROCE", 291, false),
			("ROCE2", "ROCE", 292, false),
			("ROD1A", "ROD", 206, false),
			("ROD1B", "ROD", 207, false),
			("ROD1C", "ROD", 208, false),
			("ROD2A", "ROD", 218, false),
			("ROD2B", "ROD", 217, false),
			("ROD3A", "ROD", 209, false),
			("ROD3B", "ROD", 210, false),
			("ROD4A", "ROD", 211, false),
			("ROD4B", "ROD", 212, false),
			("ROD4C", "ROD", 213, false),
			("ROD5A", "ROD", 205, false),
			("ROD5B", "ROD", 204, false),
			("ROY", "ROY", 241, false),
			("RSE", "RSE", 238, false),
			("RSW1", "RSW", 294, false),
			("RSW2", "RSW", 295, false),
			("SANB1", "SANB", 332, false),
			("SANB2", "SANB", 333, false),
			("SASO", "SASO", 308, false),
			("SF", "SF", 89, false),
			("SFAIR1", "SFAIR", 60, false),
			("SFAIR2", "SFAIR", 98, false),
			("SFAIR3", "SFAIR", 34, false),
			("SFAIR4", "SFAIR", 95, false),
			("SFAIR5", "SFAIR", 99, false),
			("SFBAG1", "SFAIR", 343, false),
			("SFBAG2", "SFAIR", 341, false),
			("SFBAG3", "SFAIR", 342, false),
			("SFDWT1", "SFDWT", 20, false),
			("SFDWT2", "SFDWT", 21, false),
			("SFDWT3", "SFDWT", 22, false),
			("SFDWT4", "SFDWT", 23, false),
			("SFDWT5", "SFDWT", 26, false),
			("SFDWT6", "SFDWT", 33, false),
			("SFGLF1", "CUNTC", 364, false),
			("SFGLF2", "CUNTC", 365, false),
			("SFGLF3", "GARC", 366, false),
			("SFGLF4", "CUNTC", 346, false),
			("SHACA", "SHACA", 41, false),
			("SHERR", "SHERR", 317, false),
			("SILLY1", "SILLY", 96, false),
			("SILLY2", "SILLY", 97, false),
			("SILLY3", "SILLY", 11, false),
			("SILLY4", "SILLY", 12, false),
			("SPIN", "SPIN", 305, false),
			("SRY", "SRY", 252, false),
			("STAR1", "STAR", 371, false),
			("STAR2", "STAR", 245, false),
			("STRIP1", "STRIP", 227, false),
			("STRIP2", "STRIP", 228, false),
			("STRIP3", "STRIP", 246, false),
			("STRIP4", "STRIP", 247, false),
			("SUN2", "SUN", 194, false),
			("SUNMA", "SUNMA", 1, false),
			("SUNNN", "SUNNN", 2, false),
			("THALL1", "COM", 124, false),
			("THEA1", "THEA", 27, false),
			("THEA2", "THEA", 28, false),
			("THEA3", "THEA", 29, false),
			("TOM", "TOM", 55, false),
			("TOPFA", "TOPFA", 69, false),
			("UNITY", "UNITY", 327, false),
			("VAIR1", "VAIR", 275, false),
			("VAIR2", "VAIR", 276, false),
			("VAIR3", "VAIR", 277, false),
			("VALLE", "VALLE", 323, false),
			("VE", "VE", 84, false),
			("VIN1A", "VIN", 328, false),
			("VIN1B", "VIN", 214, false),
			("VIN3", "VIN", 180, false),
			("VISA1", "VISA", 233, false),
			("VISA2", "VISA", 234, false),
			("WESTP1", "WESTP", 80, false),
			("WESTP2", "WESTP", 81, false),
			("WESTP3", "WESTP", 82, false),
			("WHET", "WHET", 100, false),
			("WWE", "WWE", 301, false),
			("WWE1", "WWE", 376, false),
			("YBELL1", "YBELL", 353, false),
			("YBELL2", "YBELL", 354, false),
			("YELLOW", "YELLOW", 331, false),
		};

		// The territories in record order, the order the ASL's check goes through them
		static readonly (string Label, string Area, int Record, bool InLosSantos)[] ByRecord = All.OrderBy(t => t.Record).ToArray();

		public void AddSettings(SettingsTree tree)
		{
			tree.Add(RootId, "Gang territories", false, null, "Other");
			tree.Add(Groups[0], "Los Santos", false, "Splits for territories before The Green Sabre.", RootId);
			tree.Add(Groups[1], "Return to Los Santos", false, "Splits for territories after Vertical Bird.", RootId);
			foreach (string group in Groups)
			{
				bool returnToLosSantos = group == Groups[1];
				tree.Add(HeldGroupId(group), "Territories held", false, "Splits when the territories held stat rises to this number.",
					group).StartsCollapsed = true;
				for (int count = 1; count <= MaxHeld; count++)
				{
					string label = count == 1 ? "1 territory held" : count + " territories held";
					string note = HeldNote(count, returnToLosSantos);
					tree.Add(HeldId(group, count), note == null ? label : label + " (" + note + ")", false, null, HeldGroupId(group));
				}
				tree.Add(SpecificId(group), "Specific territories", false,
					"For reference: https://static.wikia.nocookie.net/gtawiki/images/4/40/TerritoriesNamesGTASA-map.png", group)
					.StartsCollapsed = true;
				foreach ((string key, string name) in Areas)
					tree.Add(AreaId(group, key), name, false, null, SpecificId(group));
				foreach ((string key, string name) in OtherAreas)
					tree.Add(OtherAreaId(group, key), name, false, null, AreaId(group, "Other"));
				foreach ((string label, string area, int _, bool inLosSantos) in All)
				{
					string territory = TerritoryId(group, label);
					tree.Add(territory, label, false, null, inLosSantos ? AreaId(group, area) : OtherAreaId(group, area));
					tree.Add(FightStartedId(group, label), "Fight started", false, "As the territory starts flashing on the map", territory);
					tree.Add(WaveClearedId(group, label, 1), "Wave 1 cleared", false, "As Grove first gets a share of the territory", territory);
					tree.Add(WaveClearedId(group, label, 2), "Wave 2 cleared", false, "As Grove gets the largest share of the territory", territory);
					tree.Add(WaveClearedId(group, label, 3), "Wave 3 cleared (territory taken)", false, "As the enemy gangs' share goes to 0", territory);
				}
			}
		}

		public void AddChecks(SplitEngine engine)
		{
			WatcherSet w = engine.Watchers;
			w.AddScmGlobal("flag_sweet_mission_counter", 452);
			w.AddScmGlobal("flag_crash_mission_counter", 456);
			w.AddScmGlobal("flag_la1fin1_mission_counter", 458);
			w.AddScmGlobal("flag_mansion_mission_counter", 626);
			w.Add("territoriesHeld", GameAddresses.TerritoriesHeld);
			// Every territory's record in one read, where the ASL watches each territory's bytes on their own
			w.AddBlock("zoneInfo", GameAddresses.ZoneInfo, GameAddresses.ZoneInfoRecordSize * GameAddresses.ZoneInfoCount);

			// The ASL's order of reads and early returns, up to the territories
			engine.AddCheck(() =>
			{
				IntWatcher sweet = w.Get("flag_sweet_mission_counter");
				IntWatcher crash = w.Get("flag_crash_mission_counter");
				// Cesar Vialpando or Burning Desire not passed
				if (sweet.Current < 7 && crash.Current < 1)
					return null;
				// Los Sepulcros takes Grove's share of GAN1 and GAN2 away at its start and gives it back before its end. Not
				// the ASL, which only skipped while it was the first script. The territories are read again after a gap
				// across its end, which counts as unchanged.
				if (engine.IsRunning("sweet7"))
					return null;
				IntWatcher final = w.Get("flag_la1fin1_mission_counter");
				IntWatcher mansion = w.Get("flag_mansion_mission_counter");
				// Past Los Santos, before Return to Los Santos
				if (mansion.Current < 2 && final.Current >= 2)
					return null;
				string group = mansion.Current >= 2 ? Groups[1] : Groups[0];
				// Not the ASL, which reads on with the territories off: nothing else reads the count or the records
				if (!engine.Settings.IsEnabled(group))
					return null;

				IntWatcher held = w.Get("territoriesHeld");
				if (held.Changed && held.Current > held.Old)
					engine.TrySplit(HeldId(group, held.Current));

				if (!engine.Settings.IsEnabled(SpecificId(Groups[1])) && !engine.Settings.IsEnabled(SpecificId(Groups[0])))
					return null;
				BlockWatcher records = w.GetBlock("zoneInfo");
				if (!records.Changed)
					return null;
				// Every territory, in record order. Not the ASL, which stopped at the first change, so a second territory
				// waited a tick; with one read of all records it would be lost.
				foreach ((string label, string _, int record, bool _) in ByRecord)
				{
					if (!engine.Settings.IsEnabled(TerritoryId(group, label)))
						continue;
					int at = record * GameAddresses.ZoneInfoRecordSize;
					bool gangsChanged = false;
					for (int i = 0; i < 4; i++)
						gangsChanged |= records.Old(at + i) != records.Current(at + i);
					int radar = at + GameAddresses.ZoneInfoRadar;
					bool radarChanged = records.Old(radar) != records.Current(radar);
					if (!gangsChanged && !radarChanged)
						continue;

					int groveOld = records.Old(at + GameAddresses.ZoneInfoGrove);
					int groveCurrent = records.Current(at + GameAddresses.ZoneInfoGrove);
					int enemyOld = records.Old(at + GameAddresses.ZoneInfoBallas) + records.Old(at + GameAddresses.ZoneInfoVagos);
					int enemyCurrent = records.Current(at + GameAddresses.ZoneInfoBallas) + records.Current(at + GameAddresses.ZoneInfoVagos);
					if (gangsChanged)
					{
						if (groveOld == 0 && groveCurrent > 0)
						{
							engine.TrySplit(WaveClearedId(group, label, 1));
							continue;
						}
						if (enemyCurrent == 0 && enemyOld > 0)
						{
							engine.TrySplit(WaveClearedId(group, label, 3));
							continue;
						}
						// Not the ASL, which compared Grove's old share with the enemies' new one
						if (groveCurrent > enemyCurrent && groveOld <= enemyOld)
						{
							engine.TrySplit(WaveClearedId(group, label, 2));
							continue;
						}
					}
					if (radarChanged)
					{
						// Not the ASL, which took 0x40 to 0x5F, so a zone with the no-police bit never counted
						bool flashing = (records.Current(radar) & GameAddresses.ZoneInfoRadarMode) == GameAddresses.ZoneInfoRadarFlashing;
						bool wasFlashing = (records.Old(radar) & GameAddresses.ZoneInfoRadarMode) == GameAddresses.ZoneInfoRadarFlashing;
						// Flashing stopped, or another bit changed while it flashes
						if (!flashing || wasFlashing)
							continue;
						// An attack on a territory Grove already holds
						if (groveCurrent > enemyCurrent && groveOld > enemyOld)
							continue;
						engine.TrySplit(FightStartedId(group, label));
					}
				}
				return null;
			});
		}
	}
}
