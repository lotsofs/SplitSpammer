namespace LiveSplit.UI.Components.SplitSpammer
{
	/// <summary>
	/// Drive-Thru (sweet3), the third mission of the Sweet chain: the drive to the Cluckin' Bell drive-thru, the chase of the
	/// Ballas car, the stop at Sweet's house and the drive to Big Smoke's. The ASL's region "Drive-Thru", plus getting in
	/// Sweet's car at Grove Street and the first of the two Ballas killed, which the ASL lacks. The locals' meanings were read 2026-12-19 in the leak's SWEET3
	/// block, and the shipped script's SWEET3 writes the same values in the same order; not yet seen on the running game.
	/// </summary>
	public class DriveThru : IModule
	{
		// The mission's title as the game shows it (GXT SWEET_3) has a small t
		static readonly StoryMission Mission = new StoryMission("sweet3", "Drive-Thru", "sweet3", "LS_Sweet", markerText: "Drive-thru");

		const string sweet3_introCutsceneEnded = "sweet3_introCutsceneEnded";
		const string sweet3_carEnteredAtGroveStreet = "sweet3_carEnteredAtGroveStreet";
		const string sweet3_chaseStarted = "sweet3_chaseStarted";
		const string sweet3_firstBallaKilled = "sweet3_firstBallaKilled";
		const string sweet3_ballasKilled = "sweet3_ballasKilled";
		const string sweet3_groveStreetCutsceneStarted = "sweet3_groveStreetCutsceneStarted";
		const string sweet3_groveStreetCutsceneEnded = "sweet3_groveStreetCutsceneEnded";
		const string sweet3_smokesHouseMarkerEntered = "sweet3_smokesHouseMarkerEntered";

		public void AddSettings(SettingsTree tree)
		{
			Mission.AddBasicSettings(tree);
			tree.Add(sweet3_introCutsceneEnded, "Intro cinematic end", false,
				"Splits after the \"Carl, you drive. Smoke looks like he's gonna pass out.\" line", Mission.Id);
			// Not in the ASL
			tree.Add(sweet3_carEnteredAtGroveStreet, "Entered Sweet's car at Grove Street", false,
				"As \"Drive to the Cluckin' Bell drive-thru.\" shows", Mission.Id);
			tree.Add(sweet3_chaseStarted, "Start of the chase", false, null, Mission.Id);
			// Not in the ASL
			tree.Add(sweet3_firstBallaKilled, "First Ballas gang member killed", false,
				"When one of the two dies; when both die at once, just before \"Ballas killed\"", Mission.Id);
			tree.Add(sweet3_ballasKilled, "Ballas killed", false, null, Mission.Id);
			tree.Add(sweet3_groveStreetCutsceneStarted, "Start of cutscene back at Grove Street", false, null, Mission.Id);
			tree.Add(sweet3_groveStreetCutsceneEnded, "End of cutscene back at Grove Street", false, null, Mission.Id);
			// The ASL's "Arrival at Big Smoke's House" splits as the car stops in the marker, before the ending camera move
			tree.Add(sweet3_smokesHouseMarkerEntered, "Arriving at Big Smoke's house", false, null, Mission.Id);
			Mission.AddPassedSetting(tree);
		}

		public void AddChecks(SplitEngine engine)
		{
			WatcherSet w = engine.Watchers;
			Mission.Register(engine);

			// The Sweet chain's counter ($SWEET_TOTAL_PASSED_MISSIONS in the ASL): 3 once Drive-Thru is passed
			w.AddScmGlobal("flag_sweet_mission_counter", 452);
			// The conversation loaded (table in the check), each once, in the order 1, 2, 7, 8, 3, 4, 5, 6
			w.AddScmMissionLocal("sweet3_chat_switch", 79);
			// 0 at the mission start and as each drive begins; 1 each time CJ is in Sweet's car on a drive (to the drive-thru,
			// the chase, back to Sweet's house, to Smoke's), 0 again when he gets out
			w.AddScmMissionLocal("chicken_shop_blip_removed", 59);
			// 0 as the chase starts; 1 in the frame one of the two Ballas is dead while the other lives (who then gets a
			// marker and goes for CJ). Stays 0 when both die in the same frame, as when their car blows up with both inside.
			w.AddScmMissionLocal("baller_bloke_dead_in_car", 64);

			// The ASL's order of reads and early returns
			engine.AddCheck(() =>
			{
				if (!Mission.InProgress(engine, "flag_sweet_mission_counter", 2, 3))
					return null;

				// Dialogue block (each conversation's first line as the game shows it):
				// 1 - How'd Mom get killed? We gotta talk about it. (right after the intro's "Carl, you drive" line)
				// 2 - Hit it! Go, go, go! (as the drive-thru cutscene fades back in)
				// 3 - Damn! That was some serious shit! (the Ballas dead, as "Go back to Sweet's house." shows)
				// 4 - That's one up for the Grove! (the car stopping at Sweet's house, as the scene there starts)
				// 5 - What was with you back there, Smoke? (as control returns after that scene)
				// 6 - Hey thanks, Carl. (the car stopping in the marker at Smoke's house)
				// 7 - My Special! (during the chase)
				// 8 - CJ, watch the damn road! (during the chase)
				IntWatcher dialogueBlock = w.Get("sweet3_chat_switch");
				if (dialogueBlock.Changed)
				{
					if (dialogueBlock.Current == 1)
						return sweet3_introCutsceneEnded;
					if (dialogueBlock.Current == 2)
						return sweet3_chaseStarted;
					if (dialogueBlock.Current == 3)
					{
						// Not the ASL: when both Ballas died at once, the first one killed comes just before, one tick apart
						if (!engine.IsDone(sweet3_firstBallaKilled))
							engine.TrySplit(sweet3_firstBallaKilled);
						return sweet3_ballasKilled;
					}
					if (dialogueBlock.Current == 4)
						return sweet3_groveStreetCutsceneStarted;
					if (dialogueBlock.Current == 5)
						return sweet3_groveStreetCutsceneEnded;
					if (dialogueBlock.Current == 6)
						return sweet3_smokesHouseMarkerEntered;
				}

				// Not the ASL, after its test: CJ in Sweet's car on the first drive. A state, not a change: the game can set
				// 59@ in the tick the intro split returns above, before the read here. Waiting for the intro split keeps the
				// order, and keeps another mission's leftover values from splitting at the start.
				if (!engine.IsDone(sweet3_carEnteredAtGroveStreet) && engine.IsDone(sweet3_introCutsceneEnded)
					&& dialogueBlock.Current == 1 && w.Get("chicken_shop_blip_removed").Current == 1)
					return sweet3_carEnteredAtGroveStreet;

				// Not the ASL, after its test: one of the two Ballas killed during the chase (its dialogue blocks 2, 7 and 8).
				// A tick the ASL's return skips can't hide it: that return is the chase's end, which splits it itself.
				IntWatcher oneBallaDead = w.Get("baller_bloke_dead_in_car");
				if (oneBallaDead.Changed && oneBallaDead.Old == 0 && oneBallaDead.Current == 1
					&& (dialogueBlock.Current == 2 || dialogueBlock.Current == 7 || dialogueBlock.Current == 8))
					return sweet3_firstBallaKilled;

				return null;
			});
		}
	}
}
