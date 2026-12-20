namespace LiveSplit.UI.Components.SplitSpammer
{
	/// <summary>
	/// Cesar Vialpando (sweet6), the seventh mission of the Sweet chain: the lowrider from the mod shop, the lowrider
	/// meeting, the wager and the dance. The ASL's region "Cesar Vialpando", plus having arrived at the meeting, which it
	/// lacks, and less its "Cutscene at mod shop start" (2.4), which a skip as the scene fades in jumps past; a "Dance end"
	/// as the minigame ends (5.8) was dropped too, as that step can last no frame. The locals' meanings were read
	/// 2026-12-20 in the leak's SWEET6 block (m_stage and m_goals are its first two locals, 34@ and 35@) and checked against
	/// the shipped script, which writes the same values in the same order. Seen on the running game 2026-12-20: a full run
	/// split each split once and in order.
	/// </summary>
	public class CesarVialpando : IModule
	{
		static readonly StoryMission Mission = new StoryMission("sweet6", "Cesar Vialpando", "sweet6", "LS_Sweet");

		const string sweet6_introCutsceneEnded = "sweet6_introCutsceneEnded";
		const string sweet6_modShopMarkerEntered = "sweet6_modShopMarkerEntered";
		const string sweet6_modShopCutsceneEnded = "sweet6_modShopCutsceneEnded";
		const string sweet6_modShopEntered = "sweet6_modShopEntered";
		const string sweet6_modShopLeft = "sweet6_modShopLeft";
		const string sweet6_meetingMarkerEntered = "sweet6_meetingMarkerEntered";
		const string sweet6_meetingArrived = "sweet6_meetingArrived";
		const string sweet6_wagerScreenShown = "sweet6_wagerScreenShown";
		const string sweet6_wagerPlaced = "sweet6_wagerPlaced";
		const string sweet6_danceStarted = "sweet6_danceStarted";
		const string sweet6_resultCutsceneStarted = "sweet6_resultCutsceneStarted";
		const string sweet6_finalCutsceneStarted = "sweet6_finalCutsceneStarted";

		const string NoModShopOnRetry = "Not on a retry after a fail: the game then skips the mod shop.";

		public void AddSettings(SettingsTree tree)
		{
			Mission.AddBasicSettings(tree);
			tree.Add(sweet6_introCutsceneEnded, "Intro cinematic end", false, null, Mission.Id);
			// The ASL's "Arriving at the mod shop"
			tree.Add(sweet6_modShopMarkerEntered, "Arriving at the mod shop", false,
				"As CJ stops in the marker at the mod shop and the screen starts fading out", Mission.Id);
			tree.Add(sweet6_modShopCutsceneEnded, "Cutscene at the mod shop end", false,
				"As control comes back in the lowrider, also when the scene is skipped. " + NoModShopOnRetry, Mission.Id);
			// The ASL's "Mod shop entered"
			tree.Add(sweet6_modShopEntered, "Entered the mod shop", false, NoModShopOnRetry, Mission.Id);
			// The ASL's "Mod shop exited"
			tree.Add(sweet6_modShopLeft, "Left the mod shop", false,
				"Once the lowrider is out of the mod shop and the meeting is marked. On a retry after a fail, which skips the mod shop, as control comes back after the scene there.",
				Mission.Id);
			// The ASL's "Arrival at the car meeting"
			tree.Add(sweet6_meetingMarkerEntered, "Arriving at the lowrider meeting", false,
				"As CJ stops in the marker at the meeting with enough cash for the smallest wager, and the screen starts fading out", Mission.Id);
			// Not in the ASL
			tree.Add(sweet6_meetingArrived, "Arrived at the lowrider meeting", false,
				"Once the screen has faded in again, as the scene of the opponent walking over starts", Mission.Id);
			// The ASL's "Start of the wager placement screen"
			tree.Add(sweet6_wagerScreenShown, "Wager screen start", false, null, Mission.Id);
			tree.Add(sweet6_wagerPlaced, "Wager placed", false, null, Mission.Id);
			tree.Add(sweet6_danceStarted, "Dance start", false, "As the hydraulics minigame starts", Mission.Id);
			// The ASL's "Dance end": set once the screen has faded out after the dance
			tree.Add(sweet6_resultCutsceneStarted, "Cutscene after the dance start", false,
				"As the scene of the opponent walking over to CJ fades in", Mission.Id);
			// The ASL's "Start of final cinematic"
			tree.Add(sweet6_finalCutsceneStarted, "Final cutscene start", false,
				"After winning the dance, as the screen starts fading out to the cutscene with Cesar and Kendl. Losing it fails the mission.",
				Mission.Id);
			Mission.AddPassedSetting(tree);
		}

		public void AddChecks(SplitEngine engine)
		{
			WatcherSet w = engine.Watchers;
			Mission.Register(engine);

			// The Sweet chain's counter ($SWEET_TOTAL_PASSED_MISSIONS in the ASL): 7 once Cesar Vialpando is passed
			w.AddScmGlobal("flag_sweet_mission_counter", 452);
			// The mission's stage and the step within it, 0 as each stage begins (table in the check)
			w.AddScmMissionLocal("m_stage", 34);
			w.AddScmMissionLocal("m_goals", 35);

			// The ASL's order of reads and early returns
			engine.AddCheck(() =>
			{
				if (!Mission.InProgress(engine, "flag_sweet_mission_counter", 6, 7))
					return null;

				// Stage.step, from the leak's SWEET6 (a step that lasts no frame is left out):
				// 1.0 - intro cutscene
				// 1.1 - the intro has ended and faded out; then 2.0
				// 2.0 - the drive to the mod shop
				// 2.2 - CJ stopped in its marker, as the screen fades out
				// 2.4 - once it has faded in, the scene of the mechanic bringing out the lowrider (2.4 to 2.16); a skip
				//       sets 2.17, in the same frame as 2.4 when pressed as the scene fades in
				// 2.19 - control back in the lowrider, also after a skip; drive it into the mod shop. On a retry after a
				//        fail the script goes from 2.17 to 2.99 instead, so 2.19 and 2.20 never come.
				// 2.20 - in the mod shop
				// 3.1 - out of it, the drive to the meeting
				// 4.0 - CJ stopped in the meeting's marker with enough cash, as the screen fades out
				// 4.2 - once it has faded in, the opponent walks over (4.3, 4.4 talking); skip pressed in the frame the fade-in
				//       ends goes from 4.0 to 4.3 in that frame (seen in LiveSplit, 2026-12-20: no 4.2)
				// 4.6 - the wager screen
				// 4.10 - the wager placed (4.7 to 4.10 in one frame)
				// 5.0 to 5.6 - the girl getting into the car, the minigame's help
				// 5.7 - the hydraulics minigame
				// 5.8 - the minigame has ended, as the screen fades out; no frame when the screen is already dark
				// 6.1 - the scene after the dance fades in (6.2 to 6.7)
				// 6.9 - after a win, the fade to the closing cutscene; a loss fails the mission
				IntWatcher stage = w.Get("m_stage");
				IntWatcher step = w.Get("m_goals");
				if (step.Changed)
				{

					switch (stage.Current)
					{
						case 1:
							if (step.Current == 1)
								return sweet6_introCutsceneEnded;
							break;
						case 2:
							if (step.Current == 2)
								return sweet6_modShopMarkerEntered;
							// The ASL also splits "Cutscene at mod shop start" at 4, left out: a skip pressed as the scene
							// fades in goes from 2.2 to 2.19 in one frame (seen in LiveSplit, 2026-12-20)
							if (step.Current == 19)
								return sweet6_modShopCutsceneEnded;
							if (step.Current == 20)
								return sweet6_modShopEntered;
							break;
						case 3:
							if (step.Current == 1)
								return sweet6_modShopLeft;
							break;
						case 4:
							if (step.Current == 0)
								return sweet6_meetingMarkerEntered;
							if (step.Current == 6)
								return sweet6_wagerScreenShown;
							if (step.Current == 10)
								return sweet6_wagerPlaced;
							// Not the ASL, after its tests: the step leaving 0 as the fade-in ends, to 2, or to 3 when skip is
							// pressed in that frame
							if (step.Old == 0 && stage.Old == 4 && step.Current >= 1 && step.Current <= 3)
								return sweet6_meetingArrived;
							break;
						case 5:
							if (step.Current == 7)
								return sweet6_danceStarted;
							break;
						case 6:
							if (step.Current == 1)
								return sweet6_resultCutsceneStarted;
							if (step.Current == 9)
								return sweet6_finalCutsceneStarted;
							break;
					}
				}
				return null;
			});
		}
	}
}
