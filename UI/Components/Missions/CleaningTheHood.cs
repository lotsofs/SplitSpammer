namespace LiveSplit.UI.Components.SplitSpammer
{
	/// <summary>
	/// Cleaning the Hood (sweet1b), the second mission of the Sweet chain, given by Ryder: B Dup's, the dealer on the street,
	/// the crack den and the drive back to Sweet's house. The ASL's region "Cleaning the Hood", plus entering and leaving the
	/// crack den, which the ASL lacks. The locals' meanings were read 2026-12-19 in the leak's SWEET1B block, and
	/// the shipped script's SWEET1B sets the same values in the same order; the ASL's splits seen on the running game that day.
	/// </summary>
	public class CleaningTheHood : IModule
	{
		static readonly StoryMission Mission = new StoryMission("sweet1b", "Cleaning the Hood", "sweet1b", "LS_Sweet");

		const string sweet1b_introCutsceneEnded = "sweet1b_introCutsceneEnded";
		const string sweet1b_bDupCutsceneEnded = "sweet1b_bDupCutsceneEnded";
		const string sweet1b_dealerStartedTalking = "sweet1b_dealerStartedTalking";
		const string sweet1b_dealerCutsceneStarted = "sweet1b_dealerCutsceneStarted";
		const string sweet1b_crackDenSceneEnded = "sweet1b_crackDenSceneEnded";
		const string sweet1b_crackDenEntered = "sweet1b_crackDenEntered";
		const string sweet1b_crackDenCleared = "sweet1b_crackDenCleared";
		const string sweet1b_crackDenLeft = "sweet1b_crackDenLeft";
		const string sweet1b_groveStreetMarkerEntered = "sweet1b_groveStreetMarkerEntered";

		public void AddSettings(SettingsTree tree)
		{
			Mission.AddBasicSettings(tree);
			tree.Add(sweet1b_introCutsceneEnded, "Intro cinematic end", false, null, Mission.Id);
			tree.Add(sweet1b_bDupCutsceneEnded, "After visiting B Dup", false, "When the cutscene at B Dup's ends", Mission.Id);
			tree.Add(sweet1b_dealerStartedTalking, "Approaching and talking to the dealer", false,
				"This is skipped in common speedruns.", Mission.Id);
			tree.Add(sweet1b_dealerCutsceneStarted, "Cutscene start after killing the dealer", false, null, Mission.Id);
			// The ASL's "Arrival in front of the crack Den" splits once the short scene there has ended
			tree.Add(sweet1b_crackDenSceneEnded, "Arrived at the crack den", false, "When the short scene in front of it ends", Mission.Id);
			// Not in the ASL
			tree.Add(sweet1b_crackDenEntered, "Entering the crack den", false, null, Mission.Id);
			tree.Add(sweet1b_crackDenCleared, "Crack den occupants killed", false, null, Mission.Id);
			// Not in the ASL
			tree.Add(sweet1b_crackDenLeft, "Leaving the crack den", false, null, Mission.Id);
			// The ASL's "Arrival back at Grove Street" splits as the marker at Sweet's house is entered and the fade starts
			tree.Add(sweet1b_groveStreetMarkerEntered, "Arriving back at Grove Street", false, null, Mission.Id);
			Mission.AddPassedSetting(tree);
		}

		public void AddChecks(SplitEngine engine)
		{
			WatcherSet w = engine.Watchers;
			Mission.Register(engine);

			// The Sweet chain's counter ($SWEET_TOTAL_PASSED_MISSIONS in the ASL): 2 once Cleaning the Hood is passed
			w.AddScmGlobal("flag_sweet_mission_counter", 452);
			// The act: 0 at the start; 1 just before the fade-in after B Dup's cutscene; 2 after the cutscene at the dead
			// dealer; 3 once the short scene in front of the crack den has played its first line ("Oo-ee!"); 4 after the den is
			// cleared, as "Go back to Sweet's house." shows
			w.AddScmMissionLocal("flag_sweet1b", 102);
			// The conversation loaded (table in the check): set right after the intro, as CJ gets near the living dealer, on
			// the black screen before the cutscene at the dead dealer, after it, at the crack den's marker, after the den is
			// cleared and at the marker back at Sweet's house
			w.AddScmMissionLocal("sweet1b_chat_switch", 87);
			// The last index of the conversation loaded: 7 only for the first, loaded right after the intro
			w.AddScmMissionLocal("sweet1b_cell_index_end", 91);
			// 1 once the three Ballas in the crack den (the boss and two others) are dead
			w.AddScmMissionLocal("killed_all_crack_fucks", 43);
			// $ACTIVE_INTERIOR in the decompile, written every frame: 0 outside, 5 in the crack den (and in other interiors).
			// The den's door is shut until the short scene in front of it, and CJ can't leave until the den is cleared.
			w.AddScmGlobal("main_visible_area", 43);

			// The ASL's order of reads and early returns
			engine.AddCheck(() =>
			{
				if (!Mission.InProgress(engine, "flag_sweet_mission_counter", 1, 2))
					return null;

				IntWatcher act = w.Get("flag_sweet1b");
				if (act.Changed)
				{
					if (act.Current == 1)
						return sweet1b_bDupCutsceneEnded;
					if (act.Current == 3)
						return sweet1b_crackDenSceneEnded;
				}

				// Dialogue block (the conversation's number, its first line as the game shows it, and its last line's index in brackets):
				// 0 - Hey, B Dup is only a couple of blocks away. (7)
				// 1 - Man, I know this cat! (6)
				// 2 - Good afternoon, Balla dope pushers! (1), never loaded
				// 3 - Now Ballas know Grove Street Families on their way back up. (5)
				// 4 - Hey partner I'm working man, what you need? What you need, dog? (1)
				// 5 - Man, we on a serious mission now. (1)
				// 6 - Oo-ee! Man, you can smell a crack den a mile away! (1)
				// 7 - Now that the base ain't getting pushed up in their faces... (3)
				IntWatcher dialogueBlock = w.Get("sweet1b_chat_switch");
				if (dialogueBlock.Changed)
				{
					if (dialogueBlock.Current == 4)
						return sweet1b_dealerStartedTalking;
					if (dialogueBlock.Current == 1)
						return sweet1b_dealerCutsceneStarted;
					if (dialogueBlock.Current == 7)
						return sweet1b_groveStreetMarkerEntered;
				}

				// Set with the dialogue block: its last line's index
				IntWatcher dialogueLength = w.Get("sweet1b_cell_index_end");
				if (dialogueLength.Changed && dialogueLength.Current == 7)
					return sweet1b_introCutsceneEnded;

				IntWatcher crackDenCleared = w.Get("killed_all_crack_fucks");
				if (crackDenCleared.Changed && crackDenCleared.Old == 0 && crackDenCleared.Current == 1)
					return sweet1b_crackDenCleared;

				// Not the ASL, after its tests, so they never take a tick from one of its splits. A tick an earlier return
				// skips only delays them: the next read still sees the change.
				IntWatcher interior = w.Get("main_visible_area");
				if (interior.Changed)
				{
					if (interior.Old == 0 && interior.Current == 5)
						return sweet1b_crackDenEntered;
					if (interior.Old == 5 && interior.Current == 0)
						return sweet1b_crackDenLeft;
				}

				return null;
			});
		}
	}
}
