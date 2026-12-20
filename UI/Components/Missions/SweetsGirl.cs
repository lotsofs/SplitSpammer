namespace LiveSplit.UI.Components.SplitSpammer
{
	/// <summary>
	/// Sweet's Girl (hoods5), the sixth mission of the Sweet chain: the fight at Sweet's girl's house, Sweet's call, the
	/// four-door car, and the chase back to Grove Street. The ASL's region "Sweet's Girl", plus the enemies killed by
	/// count, which it lacks. The locals' meanings were read 2026-12-20 in the leak's block (its script is sweet5), whose
	/// count from 34@ matches the shipped script's HOODS5 (it has no later "3MASTER" locals; the shipped script writes the
	/// same values in the same order); every split seen on the running game that day.
	/// </summary>
	public class SweetsGirl : IModule
	{
		static readonly StoryMission Mission = new StoryMission("hoods5", "Sweet's Girl", "hoods5", "LS_Sweet");

		const string hoods5_introCutsceneEnded = "hoods5_introCutsceneEnded";
		const string hoods5_allEnemiesKilled = "hoods5_allEnemiesKilled";
		const string hoods5_phoneCallEnded = "hoods5_phoneCallEnded";
		const string hoods5_fourDoorCarArrived = "hoods5_fourDoorCarArrived";
		const string hoods5_chaseStarted = "hoods5_chaseStarted";
		const string hoods5_sweetsHouseMarkerEntered = "hoods5_sweetsHouseMarkerEntered";

		const int Enemies = 5;

		static string EnemiesKilledCount(int count) => "hoods5_enemiesKilledCount" + count;

		public void AddSettings(SettingsTree tree)
		{
			Mission.AddBasicSettings(tree);
			tree.Add(hoods5_introCutsceneEnded, "Intro cinematic end", false, null, Mission.Id);
			// Not in the ASL
			for (int count = 1; count < Enemies; count++)
				tree.Add(EnemiesKilledCount(count), "Any " + count + (count == 1 ? " enemy killed" : " enemies killed"), false,
					"Counted in the order they die, whoever it is; the 5th is \"All enemies killed\"", Mission.Id);
			tree.Add(hoods5_allEnemiesKilled, "All enemies killed", false, null, Mission.Id);
			// The ASL's "Phonecall end"
			tree.Add(hoods5_phoneCallEnded, "Phone call end", false, "As Sweet's call ends and the game asks for a four door car", Mission.Id);
			// The ASL's "Marker entered with valid 4-door car": the stage is set once the screen has faded to black
			tree.Add(hoods5_fourDoorCarArrived, "Arrived with a four-door car", false,
				"Once the screen has faded after CJ stops in the marker at Sweet's girl's house, before the cutscene of Sweet getting in. The game takes a car with at least two passenger seats that is a normal, family or executive car, a police car or a taxi.",
				Mission.Id);
			tree.Add(hoods5_chaseStarted, "Chase start", false, "As control comes back after the cutscene of Sweet getting in", Mission.Id);
			// The ASL's "Arrival at Sweet's house": the stage is set as the marker is entered, before the closing scene
			tree.Add(hoods5_sweetsHouseMarkerEntered, "Arriving at Sweet's house", false, null, Mission.Id);
			Mission.AddPassedSetting(tree);
		}

		public void AddChecks(SplitEngine engine)
		{
			WatcherSet w = engine.Watchers;
			Mission.Register(engine);

			// The Sweet chain's counter ($SWEET_TOTAL_PASSED_MISSIONS in the ASL): 6 once Sweet's Girl is passed
			w.AddScmGlobal("flag_sweet_mission_counter", 452);
			// The mission's stage (table in the check)
			w.AddScmMissionLocal("sw5_flag", 127);
			// Not in the ASL: how many of the five gang members are dead, counted again from 0 every frame while the stage
			// is 2, so a read in the middle of the count can be too low, never too high
			w.AddScmMissionLocal("sw5_dead_reds", 57);

			// Not the ASL: each count up to the dead count that isn't done yet, in order. A count that is off is only marked
			// done, so it never holds back a split of the ASL's.
			void TryKillCounts(int dead)
			{
				for (int count = 1; count <= dead && count < Enemies; count++)
					if (!engine.IsDone(EnemiesKilledCount(count)))
						engine.TrySplit(EnemiesKilledCount(count));
			}

			// The ASL's order of reads and early returns
			engine.AddCheck(() =>
			{
				if (!Mission.InProgress(engine, "flag_sweet_mission_counter", 5, 6))
					return null;

				// Stage:
				// 1 - intro cutscene
				// 2 - the drive to Sweet and the fight, as the screen fades in after the intro
				// 3 - all five gang members dead, then Sweet's call
				// 4 - find a four door car, as the call ends
				// 5 - Sweet getting in, once the screen has faded in the marker with the car
				// 6 - the chase back, as control comes back after that cutscene
				// 7 - the closing scene, as the marker at Sweet's house is entered
				// 8 - passed
				IntWatcher stage = w.Get("sw5_flag");
				if (stage.Changed)
				{
					switch (stage.Current)
					{
						case 2: return hoods5_introCutsceneEnded;
						case 3:
							// Not the ASL: the counts first, when the last kills came in this tick
							TryKillCounts(Enemies - 1);
							return hoods5_allEnemiesKilled;
						case 4: return hoods5_phoneCallEnded;
						case 5: return hoods5_fourDoorCarArrived;
						case 6: return hoods5_chaseStarted;
						case 7: return hoods5_sweetsHouseMarkerEntered;
					}
				}

				// Not the ASL, after its tests, where it returns nothing
				if (stage.Current == 2)
					TryKillCounts(w.Get("sw5_dead_reds").Current);
				return null;
			});
		}
	}
}
