namespace LiveSplit.UI.Components.SplitSpammer
{
	/// <summary>
	/// Gray Imports (drugs3), the second C.R.A.S.H. mission: the drive to the docks, the cutscene of the warehouse, the keypad,
	/// the fight inside and the Russian arms dealer in the office. The ASL's region "Gray Imports", with "Padlock destroyed"
	/// fixed and renamed "Keypad destroyed" (the ASL split it on the next step, as the guards inside start, which comes in the
	/// same frame when CJ shoots the keypad from close by, and seconds later from farther away) and "Office entered" no longer
	/// waiting for the dealer to run, plus "Approaching the office". Read 2026-12-21 in the leak's crash3 block and the
	/// shipped DRUGS3, which agree: crash_c3flag is 141@ and tolotov_c3flag 173@, as the ASL's comments name them, and the
	/// script zeroes both after the intro cutscene. Seen on the running game 2026-12-21, with every split once and in order.
	/// </summary>
	public class GrayImports : IModule
	{
		static readonly StoryMission Mission = new StoryMission("drugs3", "Gray Imports", "drugs3", "LS_Crash");

		const string drugs3_introEnded = "drugs3_introEnded";
		const string drugs3_compoundMarkerEntered = "drugs3_compoundMarkerEntered";
		const string drugs3_compoundCutsceneEnded = "drugs3_compoundCutsceneEnded";
		const string drugs3_keypadDestroyed = "drugs3_keypadDestroyed";
		const string drugs3_approachingOffice = "drugs3_approachingOffice";
		const string drugs3_officeEntered = "drugs3_officeEntered";

		public void AddSettings(SettingsTree tree)
		{
			Mission.AddBasicSettings(tree);
			tree.Add(drugs3_introEnded, "Intro cinematic ended", false, null, Mission.Id);
			tree.Add(drugs3_compoundMarkerEntered, "Red marker at compound entered", false,
				"Once the screen has faded at the docks and the cutscene of the warehouse starts", Mission.Id);
			tree.Add(drugs3_compoundCutsceneEnded, "Cutscene showing the compound ended", false,
				"As control comes back, whether the cutscene was skipped or not", Mission.Id);
			// The ASL's "Padlock destroyed", which split on the next step
			tree.Add(drugs3_keypadDestroyed, "Keypad destroyed", false,
				"As CJ shoots the keypad beside the shutter and the shutter starts to open", Mission.Id);
			// Not the ASL
			tree.Add(drugs3_approachingOffice, "Approaching the office", false,
				"On the upper floor, as \"Take out the Russian arms dealer inside the office!\" shows", Mission.Id);
			tree.Add(drugs3_officeEntered, "Office entered", false, "As CJ steps into the office and the arms dealer runs", Mission.Id);
			Mission.AddPassedSetting(tree);
		}

		public void AddChecks(SplitEngine engine)
		{
			WatcherSet w = engine.Watchers;
			Mission.Register(engine);

			// The C.R.A.S.H. chain's counter: 2 once Gray Imports is passed, as the arms dealer dies
			w.AddScmGlobal("flag_crash_mission_counter", 456);
			// The mission's step: 0 for one frame after the intro cutscene, then 1 (go to the docks); 2 as the cutscene of the
			// warehouse fades in after the red marker at the docks, 3 a frame later, 4 to 7 its camera steps (skipping it goes
			// from 3 to 8); 8 as control comes back; 9 and 10 in the frame the keypad is damaged (the shutter opens); 11 as the
			// guards inside start, when CJ is in an area from inside the warehouse to about 3 m out past the shutter, which
			// takes in the keypad (seen 2026-12-21: 8 to 11 in one poll as the keypad was shot), or first hurts one of the three
			w.AddScmMissionLocal("crash_c3flag", 141);
			// The arms dealer's step: 1 as CJ reaches the upper floor near the office, 2 as he enters the office, 3 as the
			// dealer runs (once TIMERA passes 750 ms, which it usually has, or as CJ hurts or aims at him), 4 once the dealer
			// is at his car
			w.AddScmMissionLocal("tolotov_c3flag", 173);

			// The ASL's order of reads and early returns
			engine.AddCheck(() =>
			{
				if (!Mission.InProgress(engine, "flag_crash_mission_counter", 1, 2))
					return null;

				IntWatcher flag = w.Get("crash_c3flag");
				if (flag.Changed)
				{
					switch (flag.Current)
					{
						case 1: return drugs3_introEnded;
						case 3: return drugs3_compoundMarkerEntered;
						case 8: return drugs3_compoundCutsceneEnded;
						// Not the ASL, which split it on 11
						case 10: return drugs3_keypadDestroyed;
						// The ASL split "Padlock destroyed" here, and returned, so the reads are the same. From close by, the
						// keypad's 10 isn't seen.
						case 11:
							return flag.Old < 10 ? drugs3_keypadDestroyed : null;
					}
				}

				IntWatcher dealer = w.Get("tolotov_c3flag");
				if (dealer.Changed)
				{
					// Not the ASL, which waited for 3, up to 750 ms after CJ entered
					if (dealer.Current == 2 || (dealer.Current == 3 && dealer.Old != 2))
						return drugs3_officeEntered;
					// Not the ASL
					if (dealer.Current == 1)
						return drugs3_approachingOffice;
				}
				return null;
			});
		}
	}
}
