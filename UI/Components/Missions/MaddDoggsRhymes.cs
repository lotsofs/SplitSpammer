namespace LiveSplit.UI.Components.SplitSpammer
{
	/// <summary>
	/// Madd Dogg's Rhymes (music2), the second mission of the OG Loc chain: the drive to Madd Dogg's mansion, sneaking
	/// through it to the rhyme book and taking it back to OG Loc at Burger Shot. The ASL's region "Madd Dogg's Rhymes", with
	/// two labels renamed for when they split, plus a split it lacks: entering the mansion.
	/// Read 2026-12-20 in the leak's block (its script is strap2) and the shipped MUSIC2, which agree: the stage
	/// (rhymebook_s2flag) is 1 once CJ is in an area in front of the mansion, 2 once control comes back after the scene that
	/// plays as he is inside, 3 with the book, 4 and 5 in the same frame once he is outside after the exit fade, 6 as the
	/// closing scene at Burger Shot fades in and 7 during it. Seen splitting on the running game 2026-12-20.
	/// </summary>
	public class MaddDoggsRhymes : IModule
	{
		static readonly StoryMission Mission = new StoryMission("music2", "Madd Dogg's Rhymes", "music2", "LS_Ogloc");

		const string music2_approachingMansion = "music2_approachingMansion";
		const string music2_mansionEntered = "music2_mansionEntered";
		const string music2_entryCutsceneEnded = "music2_entryCutsceneEnded";
		const string music2_poolCutsceneEnded = "music2_poolCutsceneEnded";
		const string music2_hallwayCutsceneEnded = "music2_hallwayCutsceneEnded";
		const string music2_loungeCutsceneEnded = "music2_loungeCutsceneEnded";
		const string music2_rhymeBookPickedUp = "music2_rhymeBookPickedUp";
		const string music2_mansionLeft = "music2_mansionLeft";
		const string music2_burgerShotArrived = "music2_burgerShotArrived";

		// Madd Dogg's mansion, as the script reads CJ's interior
		const int MansionInterior = 5;

		public void AddSettings(SettingsTree tree)
		{
			Mission.AddBasicSettings(tree);
			tree.Add(music2_approachingMansion, "Approaching the mansion", false,
				"Triggers when the message about the entrance being around the back shows up", Mission.Id);
			// Not in the ASL
			tree.Add(music2_mansionEntered, "Entered the mansion", false,
				"As CJ is inside and the scene there starts", Mission.Id);
			// The ASL's "Mansion entered"
			tree.Add(music2_entryCutsceneEnded, "Cutscene inside the mansion end", false,
				"As control comes back after the scene that plays once CJ is inside", Mission.Id);
			tree.Add(music2_poolCutsceneEnded, "Cutscene before the swimming pool end", false, null, Mission.Id);
			tree.Add(music2_hallwayCutsceneEnded, "Cutscene before the plant hallway end", false, null, Mission.Id);
			tree.Add(music2_loungeCutsceneEnded, "Cutscene before the lounge end", false, null, Mission.Id);
			tree.Add(music2_rhymeBookPickedUp, "Rhyme book picked up", false, null, Mission.Id);
			tree.Add(music2_mansionLeft, "Mansion exited", false, "Once CJ is outside, after the fade", Mission.Id);
			// The ASL's "Return to Burger Shot"
			tree.Add(music2_burgerShotArrived, "Arrived at Burger Shot", false,
				"Once it has faded, as the closing scene with OG Loc fades in", Mission.Id);
			Mission.AddPassedSetting(tree);
		}

		public void AddChecks(SplitEngine engine)
		{
			WatcherSet w = engine.Watchers;
			Mission.Register(engine);

			// The OG Loc chain's counter: 2 once Madd Dogg's Rhymes is passed
			w.AddScmGlobal("flag_strap_mission_counter", 455);
			// The stage: 0 on the drive, 1 in front of the mansion, 2 inside after its scene, 3 with the book, 4 and 5 outside
			// again (the same frame), 6 as the closing scene at Burger Shot fades in, 7 during it
			w.AddScmMissionLocal("rhymebook_s2flag", 70);
			// The help text's step, which the scenes inside also set: 6 as control comes back after the swimming pool's, 9
			// after the lounge's
			w.AddScmMissionLocal("helptext_s2flag", 71);
			// 1 as control comes back after the scene in the changing room area (the ASL's plant hallway)
			w.AddScmMissionLocal("guard3_s2flag", 73);
			// Not in the ASL: the interior CJ is in, which the script reads every frame in stage 1, 5 once he is inside
			w.AddScmMissionLocal("mansioninterior_s2", 34);

			// The ASL's order of reads and early returns
			engine.AddCheck(() =>
			{
				if (!Mission.InProgress(engine, "flag_strap_mission_counter", 1, 2))
					return null;

				IntWatcher stage = w.Get("rhymebook_s2flag");
				if (stage.Changed)
				{
					switch (stage.Current)
					{
						case 1: return music2_approachingMansion;
						case 2: return music2_entryCutsceneEnded;
						case 3: return music2_rhymeBookPickedUp;
						case 5: return music2_mansionLeft;
						case 6: return music2_burgerShotArrived;
					}
				}

				// Not the ASL, before its return: reads no watcher the ASL reads
				if (stage.Current == 1)
				{
					IntWatcher interior = w.Get("mansioninterior_s2");
					if (interior.Changed && interior.Current == MansionInterior)
						return music2_mansionEntered;
				}

				if (stage.Current != 2)
					return null;
				IntWatcher room = w.Get("helptext_s2flag");
				if (room.Changed)
				{
					if (room.Current == 6)
						return music2_poolCutsceneEnded;
					if (room.Current == 9)
						return music2_loungeCutsceneEnded;
				}
				IntWatcher hallway = w.Get("guard3_s2flag");
				if (hallway.Changed && hallway.Current == 1)
					return music2_hallwayCutsceneEnded;
				return null;
			});
		}
	}
}
