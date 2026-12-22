namespace LiveSplit.UI.Components.SplitSpammer
{
	/// <summary>
	/// Catalyst (ryder3), the second Ryder mission: the drive to the train, the Vagos and the Ballas, ten crates thrown and
	/// caught, the drive off and the respray. The ASL's region "Catalyst", with "All crates caught" fixed: it no longer
	/// splits when the box timer runs out (a fail), and it comes after "10th crate caught", not before. Three labels
	/// renamed: "Intro cutscenes ended" is "Got into Ryder's truck" (the game marks nothing at the intro's end; the flag
	/// first moves as CJ gets in), "Arrival of the Ballas cutscene" is "Arrival of the Ballas cutscene end" (both the
	/// user's choice), and "Ryder gets out of the car" is "Ryder getting out of the car". Read 2026-12-21 in the leak's
	/// ryder3: the locals are as the ASL's comments name them. Not yet seen on the running game.
	/// </summary>
	public class Catalyst : IModule
	{
		static readonly StoryMission Mission = new StoryMission("ryder3", "Catalyst", "ryder3", "LS_Ryder");

		const string ryder3_truckEntered = "ryder3_truckEntered";
		const string ryder3_trainApproaching = "ryder3_trainApproaching";
		const string ryder3_ryderGettingOut = "ryder3_ryderGettingOut";
		const string ryder3_vagosKilled = "ryder3_vagosKilled";
		const string ryder3_ballasCutsceneEnded = "ryder3_ballasCutsceneEnded";
		const string ryder3_ballasKilled = "ryder3_ballasKilled";
		const string ryder3_crateThrowingStarted = "ryder3_crateThrowingStarted";
		const string ryder3_allCratesCaught = "ryder3_allCratesCaught";
		const string ryder3_trainLeft = "ryder3_trainLeft";
		const string ryder3_carResprayed = "ryder3_carResprayed";

		const int Crates = 10;

		static readonly string[] Ordinals = { null, "1st", "2nd", "3rd", "4th", "5th", "6th", "7th", "8th", "9th", "10th" };

		static string CaughtId(int n) => "ryder3_crate" + n + "Caught";

		public void AddSettings(SettingsTree tree)
		{
			Mission.AddBasicSettings(tree);
			// The ASL's "Intro cutscenes ended"
			tree.Add(ryder3_truckEntered, "Got into Ryder's truck", false, null, Mission.Id);
			tree.Add(ryder3_trainApproaching, "Approaching the train", false,
				"As CJ comes within 100 m of the train", Mission.Id);
			// The ASL's "Ryder gets out of the car"
			tree.Add(ryder3_ryderGettingOut, "Ryder getting out of the car", false,
				"As the truck stops near the train and Ryder starts getting out", Mission.Id);
			tree.Add(ryder3_vagosKilled, "Vagos enemies killed", false,
				"2 s after the last one dies, as the screen fades to the Ballas cutscene", Mission.Id);
			// The ASL's "Arrival of the Ballas cutscene"
			tree.Add(ryder3_ballasCutsceneEnded, "Arrival of the Ballas cutscene end", false, null, Mission.Id);
			tree.Add(ryder3_ballasKilled, "Ballas enemies killed", false, null, Mission.Id);
			tree.Add(ryder3_crateThrowingStarted, "Start of crate throwing", false, null, Mission.Id);
			for (int n = 1; n <= Crates; n++)
				tree.Add(CaughtId(n), Ordinals[n] + " crate caught", false,
					n == 1 ? "As Ryder finishes picking the crate up" : null, Mission.Id);
			tree.Add(ryder3_allCratesCaught, "All crates caught", false, null, Mission.Id);
			tree.Add(ryder3_trainLeft, "Train deboarded", false,
				"Once the cutscene off the train is over", Mission.Id);
			tree.Add(ryder3_carResprayed, "Car resprayed", false, null, Mission.Id);
			Mission.AddPassedSetting(tree);
		}

		public void AddChecks(SplitEngine engine)
		{
			WatcherSet w = engine.Watchers;
			Mission.Register(engine);

			// The Ryder chain's counter: 2 once Catalyst is passed
			w.AddScmGlobal("flag_ryder_mission_counter", 453);
			// The crates Ryder has caught: up by one as he finishes picking each up
			w.AddScmMissionLocal("r3_crate_cnt", 82);
			// The stage: 1 as CJ gets into Ryder's truck; 2 within 100 m of the train; 3 as the truck stops near it and Ryder
			// gets out; 4, then 5 and 6 two seconds after the last Vagos dies, as the screen fades to the Ballas cutscene; 7
			// as it ends; 8; 9 once the last Ballas dies; 10 as the crate throwing starts; 11 at the 10th crate, or when the
			// box timer runs out (a fail); 35 after the cutscene off the train, then 36 at once (not on the fail path)
			w.AddScmMissionLocal("r3_mission_flag", 89);
			// 1 once the truck is resprayed; 0 again if CJ is wanted after that
			w.AddScmMissionLocal("r3_car_been_sprayed", 103);

			// The ASL's order of reads and early returns
			engine.AddCheck(() =>
			{
				if (!Mission.InProgress(engine, "flag_ryder_mission_counter", 1, 2))
					return null;

				bool allCaught = false;
				IntWatcher flag = w.Get("r3_mission_flag");
				if (flag.Changed)
				{
					switch (flag.Current)
					{
						case 1: return ryder3_truckEntered;
						case 2: return ryder3_trainApproaching;
						case 3: return ryder3_ryderGettingOut;
						case 6: return ryder3_vagosKilled;
						case 7: return ryder3_ballasCutsceneEnded;
						case 9: return ryder3_ballasKilled;
						case 10: return ryder3_crateThrowingStarted;
						// The ASL queued it here, before the 10th crate of the same frame, and also when the timer ran out
						case 11: allCaught = true; break;
						case 36: return ryder3_trainLeft;
					}
				}
				IntWatcher crates = w.Get("r3_crate_cnt");
				if (crates.Changed)
				{
					// Every crate, in case two are caught in one tick
					for (int i = crates.Old; i < crates.Current; i++)
						engine.TrySplit(CaughtId(i + 1));
				}
				// Not the ASL: after the crates, and only with all ten caught
				if (allCaught && crates.Current >= Crates)
					engine.TrySplit(ryder3_allCratesCaught);
				IntWatcher sprayed = w.Get("r3_car_been_sprayed");
				if (sprayed.Changed && sprayed.Current == 1)
					return ryder3_carResprayed;
				return null;
			});
		}
	}
}
