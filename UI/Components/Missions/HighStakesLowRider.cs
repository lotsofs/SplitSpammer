namespace LiveSplit.UI.Components.SplitSpammer
{
	/// <summary>
	/// High Stakes, Low-Rider (cesar1), the first mission of the Cesar chain: the intro, the drive behind Cesar to the
	/// starting grid, then the lowrider race. The ASL's region "High Stakes, Low-Rider", with the marker text the game
	/// shows ("High Stakes, Low-rider", lower-case r: the ASL's "High Stakes, Low-Rider" never matched) and its "Race
	/// started" renamed for when it splits.
	/// Read 2026-12-20 in the leak's cesar1 and CESAR blocks and the shipped CESAR and CESAR1: the CESAR loop starts cesar1
	/// from Cesar's marker in a lowrider; cesar1 plays the cutscene, a scene of Cesar driving up, and the drive; with CJ's
	/// car on the starting grid it fades out, sets cs1_race_is_go to 1 and ends. The next frame CESAR launches the race
	/// script (racetour, thread cprace, race 0) and sets cs1_race_is_go to 2; the race finishing first raises the Cesar
	/// counter in cprace, after cesar1 has ended. A lost race leaves cs1_race_is_go at 2, and the retry goes through cesar1
	/// again, which sets it back to 0.
	/// </summary>
	public class HighStakesLowRider : IModule
	{
		static readonly StoryMission Mission = new StoryMission("cesar1", "High Stakes, Low-Rider", "cesar1", "LS_Cesar",
			markerText: "High Stakes, Low-rider",
			tooltip: "The race's start, checkpoints and win are under Side missions > Races > Los Santos > Lowrider Race.");

		const string cesar1_introCutscenesEnded = "cesar1_introCutscenesEnded";
		const string cesar1_startingGridArrived = "cesar1_startingGridArrived";
		// The race's won flag, which the Races module splits "Race won" on
		const string RaceWonFlagName = "got_race_made_progress[0]";
		// How long the pass waits for the race's won flag before it splits without it
		const int PassWaitMs = 1000;

		// When the counter rose, while the pass waits for the race's win to split first
		long? passPendingSinceMs;

		public void AddSettings(SettingsTree tree)
		{
			Mission.AddBasicSettings(tree);
			tree.Add(cesar1_introCutscenesEnded, "Intro cutscenes ended", false,
				"As control comes back after Cesar drives up, with \"Follow Cesar to the race start.\"", Mission.Id);
			// The ASL's "Race started"
			tree.Add(cesar1_startingGridArrived, "Arrived at the starting grid", false,
				"Once the screen has faded out on the starting grid, as the race loads. The race itself starts after the countdown.",
				Mission.Id);
			Mission.AddPassedSetting(tree);
		}

		public void AddChecks(SplitEngine engine)
		{
			WatcherSet w = engine.Watchers;
			Mission.Register(engine);

			// The Cesar chain's counter: 1 once the race is won, raised by the race script (cprace), not cesar1
			w.AddScmGlobal("flag_cesar_mission_counter", 457);
			// 0 as cesar1 starts, 1 as it passes on the starting grid, 2 once the CESAR loop has launched the race
			w.AddScmGlobal("cs1_race_is_go", 2336);
			// cesar1's stage: 0 through the cutscene and the scene of Cesar driving up, 1 once control comes back for the
			// drive, 666 on a fail
			w.AddScmMissionLocal("cs1_stage", 34);
			// 1 once the Lowrider race is won (race 0), set by the race script after the counter
			w.AddScmGlobal(RaceWonFlagName, 2300);
			engine.OnReset(() => passPendingSinceMs = null);

			// The ASL's order of reads and early returns. No setting test and no last-started-mission test before the
			// first two: the pass and the race launch come after cesar1 has ended, when the engine has cleared it. Both
			// globals are read every tick, so a loaded save that raises them is caught by the engine's hold after a save
			// load (the ASL's never ran).
			engine.AddCheck(() =>
			{
				IntWatcher counter = w.Get("flag_cesar_mission_counter");
				if (counter.Current >= 1)
				{
					if (counter.Changed && counter.Old == 0)
						passPendingSinceMs = engine.NowMs;
					// A counter raised by a loaded save: the engine holds back what splits now, and the wait below
					// mustn't outlast its hold
					if (engine.SaveLoadedRecently)
						passPendingSinceMs = null;
					// Not the ASL, which split the pass as the counter rose. The race script raises the counter the frame
					// after the finish checkpoint and sets the race's won flag a few commands later in that frame (read in
					// the shipped CPRACE), but a poll can see the counter first: on 2026-12-20 the flag came 139 ms later,
					// most likely as that frame stalled starting the mission-passed music in between. At the user's
					// request the pass waits for the tick after the flag, when "Race won" is already queued
					if (passPendingSinceMs.HasValue)
					{
						IntWatcher raceWon = w.Get(RaceWonFlagName);
						bool waited = engine.NowMs - passPendingSinceMs.Value > PassWaitMs;
						if ((raceWon.Current == 1 && !raceWon.Changed) || waited)
						{
							if (raceWon.Current != 1)
								TraceLog.Write($"{Mission.PassedId}: the race's won flag didn't come within {PassWaitMs} ms; splitting without it");
							passPendingSinceMs = null;
							return Mission.PassedId;
						}
					}
					return null;
				}

				IntWatcher raceIsGo = w.Get("cs1_race_is_go");
				if (raceIsGo.Changed && raceIsGo.Current == 2)
					return cesar1_startingGridArrived;

				if (engine.LastStartedMission != Mission.Thread)
					return null;

				IntWatcher stage = w.Get("cs1_stage");
				if (stage.Changed && stage.Current == 1)
					return cesar1_introCutscenesEnded;
				return null;
			});
		}
	}
}
