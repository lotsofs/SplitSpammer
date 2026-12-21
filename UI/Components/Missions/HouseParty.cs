namespace LiveSplit.UI.Components.SplitSpammer
{
	/// <summary>
	/// House Party (music5), the last two passes of the OG Loc chain, run by one script: with the counter at 3 it plays the
	/// cutscene at Burger Shot that sets up the party and passes (the ASL's "House Party (Cutscene)"); at 4, entered at OG
	/// Loc's house at night, it is the mission: the cutscenes at the party, the car blockade, the bridge and the big fight.
	/// The ASL's region "House Party", whose check is its own: the thread only sets the last started mission, and the
	/// counter picks which part's start and pass split. Read 2026-12-20 in the leak's block and the shipped MUSIC5, which
	/// agree: music5_goals is 80@; the counter rises in the frame the script ends, with no wait between.
	/// <para>Fixed: both parts' markers show the text "House Party" (STRAP_4, at Burger Shot and at OG Loc's house), and the
	/// ASL split the mission's marker on it, so it split at the cutscene's marker. It now splits only while the counter is 4.
	/// </para>
	/// <para>The cutscene part has no marker split, as in the ASL: its title never shows. Its marker walks CJ in and fades
	/// before showing "House Party" and starting MUSIC5, whose first frame clears all text before it waits (read 2026-12-20
	/// in the shipped script), so the marker is only seen from $ONMISSION as the script starts (SplitEngine.MarkerFallback),
	/// in the same tick as its start (two live runs 2026-12-20). The mission's marker shows the title before the walk-in.
	/// </para>
	/// </summary>
	public class HouseParty : IModule
	{
		const string Thread = "music5";
		const string MarkerText = "House Party";
		// The OG Loc chain's counter while each part is open
		const int CutsceneOpen = 3;
		const int MissionOpen = 4;

		static readonly StoryMission Cutscene = new StoryMission("music5Cutscene", "House Party (cutscene)", Thread, "LS_Ogloc",
			tooltip: "The cutscene at Burger Shot that sets up the party");
		static readonly StoryMission Mission = new StoryMission("music5", "House Party", Thread, "LS_Ogloc");

		const string music5_cutscenesEnded = "music5_cutscenesEnded";
		const string music5_firstCarsCleared = "music5_firstCarsCleared";
		const string music5_bridgeCleared = "music5_bridgeCleared";
		const string music5_lastFightCleared = "music5_lastFightCleared";

		public void AddSettings(SettingsTree tree)
		{
			// No marker split: its title never shows, and $ONMISSION only gives it with the start
			tree.Add(Cutscene.Id, Cutscene.Label, true, Cutscene.Tooltip, Cutscene.ParentId);
			tree.Add(Cutscene.StartedId, "Mission started", false, null, Cutscene.Id);
			Cutscene.AddPassedSetting(tree);

			Mission.AddBasicSettings(tree);
			tree.Add(music5_cutscenesEnded, "Cutscenes ended", false,
				"As control comes back after the cutscenes at the party, with the first cars arriving", Mission.Id);
			tree.Add(music5_firstCarsCleared, "First two cars cleared", false,
				"Once every enemy from the car blockade is dead", Mission.Id);
			tree.Add(music5_bridgeCleared, "Bridge cleared", false, "Once the enemies on the bridge are dead", Mission.Id);
			tree.Add(music5_lastFightCleared, "Last big fight cleared", false,
				"Once every enemy of the last wave is dead, before the fade to the closing scene", Mission.Id);
			Mission.AddPassedSetting(tree);
		}

		public void AddChecks(SplitEngine engine)
		{
			WatcherSet w = engine.Watchers;
			// Only remembered as the last started mission: the check splits the start of the part the counter picks
			engine.RegisterThread(Thread, null);
			// Splits nothing itself: the check splits the mission's marker when the counter says it is the mission's
			engine.RegisterMissionMarker(Thread, MarkerText, null);

			// The OG Loc chain's counter: 3 before the cutscene part, 4 before the mission, 5 once it is passed
			w.AddScmGlobal("flag_strap_mission_counter", 455);
			// The mission's stage: 0 through the cutscenes at the party, 1 once control comes back with the car blockade,
			// 2 once its enemies are dead and the bridge's come, 3 once those are dead and the big fight starts, 4 once that
			// wave is dead; the closing scene and the pass follow. The cutscene part leaves it 0.
			w.AddScmMissionLocal("music5_goals", 80);

			engine.AddCheck(() =>
			{
				IntWatcher counter = w.Get("flag_strap_mission_counter");
				// Not the ASL, which split it at the cutscene part's marker too; reads nothing more
				if (engine.MarkerEnteredThisTick == MarkerText && counter.Current == MissionOpen)
					engine.TrySplit(Mission.MarkerEnteredId);

				// The ASL's order of reads and early returns
				if (counter.Current >= CutsceneOpen && counter.Current <= MissionOpen)
				{
					StringWatcher thread = w.GetString("thread");
					if (thread.Changed && thread.Current == Thread)
						return counter.Current == CutsceneOpen ? Cutscene.StartedId : Mission.StartedId;
				}

				if (engine.LastStartedMission != Thread)
					return null;
				if (counter.Changed && counter.Current >= CutsceneOpen)
				{
					if (counter.Old == CutsceneOpen)
						engine.TrySplit(Cutscene.PassedId);
					else if (counter.Old == MissionOpen)
						engine.TrySplit(Mission.PassedId);
				}

				IntWatcher stage = w.Get("music5_goals");
				if (stage.Changed)
				{
					switch (stage.Current)
					{
						case 1: return music5_cutscenesEnded;
						case 2: return music5_firstCarsCleared;
						case 3: return music5_bridgeCleared;
						case 4: return music5_lastFightCleared;
					}
				}
				return null;
			});
		}
	}
}
