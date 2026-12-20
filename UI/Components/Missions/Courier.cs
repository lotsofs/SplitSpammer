namespace LiveSplit.UI.Components.SplitSpammer
{
	/// <summary>
	/// Courier (bcour), the bike courier side mission in each city: four levels of throwing packages into markers (level n
	/// has n + 2), each ended by stopping at the shop, and the city passed after the fourth. The ASL's region "Courier",
	/// with one change: a city's start also splits once after the mission's thread has started and the city is set, where
	/// the ASL waits for the city local to change, which here can't be seen (the script writes it in its first frame, and
	/// the first read of a mission local after a mission starts counts as unchanged). Plus a split the ASL lacks: the
	/// mission's thread ending after the city's pass (seen 13 s after it on 2026-12-19). The locals were read 2026-12-19 in the
	/// leak's BCOUR block and the shipped script: 757@ to 762@ match the leak's count, but the shipped game keeps the city
	/// in 872@, one place after the leak's bcou_city (871@ by its count), as the ASL has it; not yet seen on the running game.
	/// </summary>
	public class Courier : IModule
	{
		const string Thread = "bcour";
		const string bcour = "bcour";

		// The script's city (town number): 1 Los Santos, 2 San Fierro, 3 Las Venturas, as the ASL numbers its settings
		static readonly string[] CityIds = { null, "bcour_ls", "bcour_sf", "bcour_lv" };
		static readonly string[] CityNames = { null, "Los Santos", "San Fierro", "Las Venturas" };
		// Each city's passed flag and levels completed, by the leak's names
		static readonly string[] PassedFlags = { null, "courierLA_passed_once", "courierSF_passed_once", "courierLV_passed_once" };
		static readonly int[] PassedGlobals = { 0, 1992, 1994, 1993 };
		static readonly string[] LevelCounts = { null, "bcou_LArunscompleted", "bcou_SFrunscompleted", "bcou_LVrunscompleted" };
		static readonly int[] LevelLocals = { 0, 761, 760, 762 };
		const int LevelCount = 4;

		// Set in the tick the thread becomes the last started mission, cleared once a city's start has been tried
		bool wasRunning;
		bool startPending;
		// The thread running in the last tick, and the city passed since it started (0 for none)
		bool threadWasRunning;
		int passedCity;

		static bool IsCity(int city) => city >= 1 && city <= 3;
		static string StartedId(int city) => CityIds[city] + "_started";
		static string LevelsId(int city) => CityIds[city] + "_levels";
		static string LevelId(int city, int level) => CityIds[city] + "_level" + level;
		static string DeliveryId(int city, int level, int delivery) => LevelId(city, level) + "_delivery" + delivery;
		static string LevelPassedId(int city, int level) => LevelId(city, level) + "_passed";
		static string PassedId(int city) => CityIds[city] + "_passed";
		static string EndedId(int city) => CityIds[city] + "_ended";

		public void AddSettings(SettingsTree tree)
		{
			tree.Add(bcour, "Courier", true, null, "SideMissions");
			for (int city = 1; city <= 3; city++)
				tree.Add(CityIds[city], "Courier " + CityNames[city], true, null, bcour);
			for (int city = 1; city <= 3; city++)
			{
				tree.Add(StartedId(city), "Courier " + CityNames[city] + " started", false, null, CityIds[city]);
				tree.Add(LevelsId(city), "Levels", false, null, CityIds[city]);
				for (int level = 1; level <= LevelCount; level++)
				{
					tree.Add(LevelId(city, level), "Level " + level, false, null, LevelsId(city));
					for (int delivery = 1; delivery <= level + 2; delivery++)
						tree.Add(DeliveryId(city, level, delivery), "Delivery " + delivery, false, null, LevelId(city, level));
					tree.Add(LevelPassedId(city, level), "Level " + level + " passed", false,
						"As CJ stops at the shop after the level's last delivery", LevelId(city, level));
				}
				tree.Add(PassedId(city), "Courier " + CityNames[city] + " passed", true, null, CityIds[city]);
				// Not in the ASL
				tree.Add(EndedId(city), "Courier " + CityNames[city] + " ended", false,
					"As the mission ends after the pass, about 13 s later", CityIds[city]);
			}
		}

		public void AddChecks(SplitEngine engine)
		{
			WatcherSet w = engine.Watchers;
			// Registered without a split, for the last started mission
			engine.RegisterThread(Thread, null);
			engine.OnReset(() => { startPending = false; passedCity = 0; });

			// 1 once the city's Courier is passed
			for (int city = 1; city <= 3; city++)
				w.AddScmGlobal(PassedFlags[city], PassedGlobals[city]);
			// $ONMISSION_COURIER in the ASL: set to 1 as the mission launches (and while CJ rides a courier bike away from
			// the shop), and 1 through the mission
			w.AddScmGlobal("flag_courier_trigger", 189);
			// The city, written in the script's first frame
			w.AddScmMissionLocal("bcou_city", 872);
			// The deliveries made in this level: 0 as each level starts, 1 more for each package in its marker
			w.AddScmMissionLocal("bcou_packagesthistrip", 757);
			// The levels completed in each city: 1 more as CJ stops at the shop after a level's last delivery
			for (int city = 1; city <= 3; city++)
				w.AddScmMissionLocal(LevelCounts[city], LevelLocals[city]);

			// The ASL's order of reads and early returns
			engine.AddCheck(() =>
			{
				// Not the ASL, and no watcher read: the thread ending after a city's pass
				bool threadRunning = engine.IsRunning(Thread);
				bool threadEnded = threadWasRunning && !threadRunning;
				if (threadRunning && !threadWasRunning)
					passedCity = 0;
				threadWasRunning = threadRunning;
				if (threadEnded && passedCity != 0)
				{
					int city = passedCity;
					passedCity = 0;
					return EndedId(city);
				}

				bool running = engine.LastStartedMission == Thread;
				if (running && !wasRunning)
					startPending = true;
				wasRunning = running;
				if (!running)
					return null;

				// Each city's pass in the tick its flag goes from 0 to 1, queued so the check goes on
				for (int city = 1; city <= 3; city++)
				{
					IntWatcher passed = w.Get(PassedFlags[city]);
					if (passed.Changed && passed.Current == 1)
					{
						passedCity = city;
						engine.TrySplit(PassedId(city));
					}
				}
				if (w.Get("flag_courier_trigger").Current == 0)
					return null;

				IntWatcher cityWatcher = w.Get("bcou_city");
				int currentCity = cityWatcher.Current;
				// Not the ASL, which splits only on a change: also once after the thread starts (see the summary)
				if ((startPending || cityWatcher.Changed) && currentCity != 0)
				{
					startPending = false;
					return IsCity(currentCity) ? StartedId(currentCity) : null;
				}

				// The ASL reads Las Venturas' count for any city but 1 and 2
				IntWatcher levels = w.Get(currentCity == 1 ? LevelCounts[1] : currentCity == 2 ? LevelCounts[2] : LevelCounts[3]);
				int level = levels.Current + 1;
				IntWatcher deliveries = w.Get("bcou_packagesthistrip");
				// An id the ASL builds for a city, level or delivery out of range has no setting, and splits nothing
				if (deliveries.Changed && deliveries.Current > 0
					&& IsCity(currentCity) && level <= LevelCount && deliveries.Current <= level + 2)
					engine.TrySplit(DeliveryId(currentCity, level, deliveries.Current));
				if (levels.Changed && IsCity(currentCity) && levels.Current >= 1 && levels.Current <= LevelCount)
					engine.TrySplit(LevelPassedId(currentCity, levels.Current));
				return null;
			});
		}
	}
}
