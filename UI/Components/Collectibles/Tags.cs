namespace LiveSplit.UI.Components.SplitSpammer
{
	/// <summary>
	/// The 100 gang tags: all sprayed (the rewards given), each total, and each tag by its number on the ehgames.com map. The
	/// ASL's regions "Collectibles info &amp; settings" and "Tags", with four changes: a total splits the id of that total
	/// (the ASL's first tag splits "2 Tags"); a tag splits its own map number, where the ASL reads its map table the wrong
	/// way round; a tag splits before its total, where the ASL splits the total first; and a save loaded with more tags splits nothing, where the ASL splits the new total and then each of the
	/// save's tags, one per tick. The addresses come from the ASL, and were seen on the running game 2026-12-19 (a save with Tagging up Turf's first three tags sprayed).
	/// </summary>
	public class Tags : IModule
	{
		const string TagsId = "Tags";
		const string TagEachId = "TagEach";
		const string TagSpecificId = "TagSpecific";
		const string tags_allSprayed = "tags_allSprayed";

		// 229 or more counts as sprayed; the paint goes on to 255, when the sound plays (the ASL's notes)
		const int Sprayed = 229;

		/// <summary>
		/// The number on the ehgames.com map of the tag in each memory slot. The ASL's tag_ehgames_index holds these less 1,
		/// and reads them the wrong way round, as the slot of the tag numbered i + 1, so its labels are wrong: the user found
		/// the map's tags 1 to 10 in Idlewood, in zone groups of 3, 2, 2, 1 and 2 (2026-12-19), which are slots 37 to 46 in
		/// the probe below, and this table gives them 1 to 10.
		/// </summary>
		static readonly byte[] MapNumberBySlot =
		{
			 51,  52,  53,  54,  55,  56,  57,  58,  59,  60,
			 61,  62,  63,  64,  65,  66,  67,  68,  69,  70,
			 71,  72,  73,  74,  75,  76,  77,  78,  79,  80,
			 81,  82,  83,  84,  85,  86,  87,   1,   2,   3,
			  4,   5,   6,   7,   8,   9,  10,  11,  12,  13,
			 14,  15,  16,  17,  18,  19,  20,  21,  22,  23,
			 24,  25,  26,  27,  28,  29,  30,  31,  32,  33,
			 34,  35,  36,  37,  38,  39,  40,  41,  42,  43,
			 44,  45,  46,  47,  48,  49,  50,  88,  89,  90,
			 91,  92,  97,  98,  99, 100,  93,  94,  95,  96,
		};

		/// <summary>
		/// Where the tag numbered i + 1 on the map is: the name of its zone, as the game shows it, and the zone's label. Read
		/// from the running game 2026-12-19: each tag record starts with a pointer to the tag's building, whose position gives
		/// the smallest zone containing it in the game's zone table, and the zone's name is its text key in american.gxt.
		/// </summary>
		static readonly string[] PlaceByMapIndex =
		{
			"Idlewood (IWD4)", "Idlewood (IWD4)", "Idlewood (IWD4)", "Idlewood (IWD5)", "Idlewood (IWD5)",
			"Idlewood (IWD3A)", "Idlewood (IWD3A)", "Idlewood (IWD3B)", "Idlewood (IWD1)", "Idlewood (IWD1)",
			"Jefferson (JEF3C)", "Jefferson (JEF2)", "Jefferson (JEF2)", "Jefferson (JEF1A)", "Jefferson (JEF1B)",
			"Glen Park (GLN2A)", "Jefferson (JEF3B)", "Glen Park (GLN1)", "Glen Park (GLN1)", "Glen Park (GLN1B)",
			"Las Colinas (CHC3)", "Las Colinas (CHC2B)", "Las Colinas (CHC1B)", "Las Colinas (CHC1B)", "Las Colinas (CHC1B)",
			"East Los Santos (ELS3A)", "East Los Santos (ELS3A)", "East Los Santos (ELS3C)", "East Beach (EBE1)", "East Beach (EBE1)",
			"East Beach (EBE1)", "East Beach (EBE1)", "East Beach (EBE1)", "East Beach (EBE2B)", "East Beach (EBE3C)",
			"East Beach (EBE2A)", "Los Flores (LFL1B)", "East Los Santos (ELS2)", "East Los Santos (ELS2)", "Los Flores (LFL1B)",
			"East Los Santos (ELS2)", "East Los Santos (ELS4)", "East Los Santos (ELS4)", "East Los Santos (ELS1A)", "East Los Santos (ELS1A)",
			"Ganton (GAN1)", "Ganton (GAN1)", "East Los Santos (ELS2)", "Las Colinas (CHC3)", "Las Colinas (CHC4A)",
			"Pershing Square (PER1)", "Commerce (THALL1)", "Commerce (THALL1)", "Little Mexico (LMEX1A)", "Little Mexico (LMEX1B)",
			"Little Mexico (LMEX1B)", "Downtown Los Santos (LDT4)", "Mulholland Intersection (MULINT)", "Downtown Los Santos (LDT7)", "Mulholland Intersection (MULINT)",
			"Downtown Los Santos (LDT4)", "El Corona (ELCO1)", "Los Santos International (LAIR2B)", "Verdant Bluffs (BLUF1A)", "El Corona (ELCO2)",
			"El Corona (ELCO2)", "El Corona (ELCO2)", "El Corona (ELCO2)", "El Corona (ELCO1)", "Los Santos International (LAIR1)",
			"Verona Beach (VERO4B)", "Willowfield (LIND1A)", "Playa del Seville (PLS)", "Ocean Docks (LDOC3A)", "Willowfield (LIND1B)",
			"Willowfield (LIND3)", "Willowfield (LIND3)", "Ocean Docks (LDOC2)", "Playa del Seville (PLS)", "Willowfield (LIND3)",
			"Ocean Docks (LDOC1B)", "Willowfield (LIND1B)", "Ocean Docks (LDOC3B)", "Ocean Docks (LDOC3C)", "Playa del Seville (PLS)",
			"Playa del Seville (PLS)", "Playa del Seville (PLS)", "Market (MKT2)", "Verona Beach (VERO3)", "Marina (MAR3)",
			"Marina (MAR1)", "Market (MKT2)", "Santa Maria Beach (SMB1)", "Santa Maria Beach (SMB1)", "Rodeo (ROD2B)",
			"Rodeo (ROD4A)", "Vinewood (VIN2)", "Temple (SUN1)", "Market (MKT1)", "Market (MKT1)",
		};


		static string TotalId(int total) => "tags_total" + total;

		static string TagId(int mapNumber) => "tags_tag" + mapNumber;

		public void AddSettings(SettingsTree tree)
		{
			tree.Add(TagsId, "Tags", false, null, "Collectibles");
			tree.Add(tags_allSprayed, "All tags (rewards given)", false,
				"Splits when the game registers all as collected. This check is only done by the game once every 3 seconds.", TagsId);
			tree.Add(TagEachId, "Total collected", false,
				"Splits when the total collected reaches this number, as it is shown on screen upon collection or in the stats.", TagsId);
			tree.Add(TagSpecificId, "Specific tags", false,
				"Splits when a specific collectible of this kind is collected. For reference, see ehgames.com/gta/maplist", TagsId);
			for (int total = 1; total <= GameAddresses.TagCount; total++)
				tree.Add(TotalId(total), total == 1 ? "1 tag" : total + " tags", false, null, TagEachId);
			for (int number = 1; number <= GameAddresses.TagCount; number++)
				tree.Add(TagId(number), $"Tag {number}: {PlaceByMapIndex[number - 1]}", false, null, TagSpecificId);
		}

		public void AddChecks(SplitEngine engine)
		{
			WatcherSet w = engine.Watchers;
			// 1 once all 100 are sprayed and the game has given the rewards, which it checks every 3 seconds
			w.AddScmGlobal("flag_returned_tags", 1519);
			w.Add("tagsSprayed", GameAddresses.TagsSprayed, 1);
			// Every tag record in one read, where the ASL watches each tag's byte on its own
			w.AddBlock("tagRecords", GameAddresses.TagRecords, GameAddresses.TagRecordSize * GameAddresses.TagCount);

			// The ASL's checks, with the guard against a loaded save first. It splits through TrySplit and returns nothing.
			engine.AddCheck(() =>
			{
				// Not the ASL, which reads the tags with them off: nothing else reads these, and TrySplit would drop the splits
				if (!engine.Settings.IsEnabled(TagsId))
					return null;

				IntWatcher total = w.Get("tagsSprayed");
				IntWatcher rewards = w.Get("flag_returned_tags");
				// Spraying a tag adds 1; a save loaded with more tags adds them all at once, and may bring the rewards. The
				// rewards were read above and the tags are read here, so the next tick compares with the save's values, not
				// those from before it.
				if (total.Changed && total.Current > total.Old + 1)
				{
					if (engine.Settings.IsEnabled(TagSpecificId))
						w.GetBlock("tagRecords");
					TraceLog.Write($"unmet condition: the tag total rose by more than 1 ({total.Old} -> {total.Current}), as when a save loads");
					return null;
				}

				if (rewards.Changed && rewards.Old == 0 && rewards.Current == 1)
					engine.TrySplit(tags_allSprayed);

				// Every tag was already sprayed: there are no more to find. After the rewards, which come 3 s after the last tag.
				if (total.Old >= GameAddresses.TagCount)
					return null;

				// Not the ASL, which splits the total first: the tag, then its total, which rises in the same tick
				// (seen 2026-12-19), as a splits file lists them
				if (engine.Settings.IsEnabled(TagSpecificId))
				{
					BlockWatcher records = w.GetBlock("tagRecords");
					if (records.Changed)
					{
						// The ASL splits the first tag it finds and the next on the next tick, so a loaded save split each of its tags
						int sprayedSlot = -1;
						int count = 0;
						for (int slot = 0; slot < GameAddresses.TagCount; slot++)
						{
							int paint = slot * GameAddresses.TagRecordSize + GameAddresses.TagAlpha;
							if (records.Old(paint) < Sprayed && records.Current(paint) >= Sprayed)
							{
								sprayedSlot = slot;
								count++;
							}
						}
						if (count == 1)
							engine.TrySplit(TagId(MapNumberBySlot[sprayedSlot]));
						else if (count > 1)
							TraceLog.Write($"unmet condition: {count} tags sprayed in one tick, as when a save loads");
					}
				}

				if (total.Changed && total.Current > total.Old)
					engine.TrySplit(TotalId(total.Current));
				return null;
			});
		}
	}
}
