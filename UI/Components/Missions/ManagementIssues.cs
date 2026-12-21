namespace LiveSplit.UI.Components.SplitSpammer
{
	/// <summary>
	/// Management Issues (music3), the third mission of the OG Loc chain: OG Loc's call, taking the chauffeur's car at
	/// Burger Shot, joining the convoy, driving Doc G's manager away from the ceremony and dunking him off the pier. The
	/// ASL's region "Management Issues", with two of its splits fixed and one label renamed for when it splits. Read
	/// 2026-12-20 in the leak's block (its script is strap3) and the shipped MUSIC3, which agree line for line:
	/// <list type="bullet">
	/// <item>"Approaching convoy" read 160@ (m3_paynspray_text_flag), which shows "Go and meet up with the other drivers"
	/// again 4 s after a respray. Its timer grows every frame from the mission's start, so it turned 1 in the frame the car
	/// was taken and the ASL split one tick after "Car taken". It now reads 161@ (m3_initial_direction_text_flag), which
	/// turns 1 the first time "Park the car facing the same way as the other cars." shows near them, as the ASL's comment
	/// says it meant.</item>
	/// <item>"Convoy passes road block" split on dialogue block 8, which is first set in the cutscene as CJ joins the convoy,
	/// for "Hey, what kept you?", unless that cutscene is skipped within about a second. "Keep frosty, guys." is the same
	/// block set in stage 3, as the lead car nears the ceremony, so the split now waits for stage 3.</item>
	/// <item>"Convoy arrives at the ceremony" is "Arriving at the ceremony": it splits as CJ stops in his place behind the
	/// lead car and the fade starts.</item>
	/// </list>
	/// Seen on the running game 2026-12-20: a full run split every split once and in order, "Approaching convoy" 47 s after
	/// "Car taken" and 2 s before "Joined convoy".
	/// </summary>
	public class ManagementIssues : IModule
	{
		static readonly StoryMission Mission = new StoryMission("music3", "Management Issues", "music3", "LS_Ogloc");

		const string music3_ogLocCalling = "music3_ogLocCalling";
		const string music3_carTaken = "music3_carTaken";
		const string music3_approachingConvoy = "music3_approachingConvoy";
		const string music3_convoyJoined = "music3_convoyJoined";
		const string music3_convoyMoving = "music3_convoyMoving";
		const string music3_roadBlockPassed = "music3_roadBlockPassed";
		const string music3_ceremonyArriving = "music3_ceremonyArriving";
		const string music3_chaseStarted = "music3_chaseStarted";
		const string music3_carDunked = "music3_carDunked";

		public void AddSettings(SettingsTree tree)
		{
			Mission.AddBasicSettings(tree);
			tree.Add(music3_ogLocCalling, "OG Loc calling", false, "As the phone rings", Mission.Id);
			tree.Add(music3_carTaken, "Car taken", false, "As CJ gets into the chauffeur's car", Mission.Id);
			tree.Add(music3_approachingConvoy, "Approaching convoy", false,
				"As \"Park the car facing the same way as the other cars.\" first shows near them", Mission.Id);
			tree.Add(music3_convoyJoined, "Joined convoy", false,
				"As CJ has parked beside the other cars and the cutscene starts", Mission.Id);
			tree.Add(music3_convoyMoving, "Convoy starts moving", false,
				"As control comes back after the cutscene, with the convoy setting off", Mission.Id);
			tree.Add(music3_roadBlockPassed, "Convoy passes road block", false,
				"As a driver says \"Keep frosty, guys.\" near the ceremony", Mission.Id);
			// The ASL's "Convoy arrives at the ceremony"
			tree.Add(music3_ceremonyArriving, "Arriving at the ceremony", false,
				"As CJ stops in his place behind the lead car and the fade starts", Mission.Id);
			tree.Add(music3_chaseStarted, "Chase start", false,
				"As control comes back after the scene with Doc G's manager", Mission.Id);
			tree.Add(music3_carDunked, "Car dunked", false,
				"Once the car is in the water and Doc G's manager has stopped screaming", Mission.Id);
			Mission.AddPassedSetting(tree);
		}

		public void AddChecks(SplitEngine engine)
		{
			WatcherSet w = engine.Watchers;
			Mission.Register(engine);

			// The OG Loc chain's counter: 3 once Management Issues is passed
			w.AddScmGlobal("flag_strap_mission_counter", 455);
			// The stage: 0 until CJ is in the chauffeur's car, 1 once he is, 2 once he has parked straight beside the other
			// cars (control off, the cutscene starts), 3 as control comes back with the convoy moving, 4 as he stops in his
			// place at the ceremony (the fade to the scene with Doc G's manager starts), 5 as control comes back for the
			// chase, 7 once the car is in the water and the screaming has stopped, or 6 when another driver saw it, then 7
			// once those drivers are dead; the pass 3 s after 7. 9 and 10: the fail cutscene for being too late.
			w.AddScmMissionLocal("m3_goals", 122);
			// The dialogue block being played: 7 for the phone call (the ring, then OG Loc's lines, set again for each part),
			// 8 for "Hey, what kept you?" in the cutscene of stage 2, for "Hold position in the middle of the motorcade…"
			// at its end, and for "Keep frosty, guys." in stage 3; 0 between blocks
			w.AddScmMissionLocal("m3_speech_goals", 174);
			// 1 from the first time "Park the car facing the same way as the other cars." shows near the other cars
			w.AddScmMissionLocal("m3_initial_direction_text_flag", 161);

			// The ASL's order of reads and early returns
			engine.AddCheck(() =>
			{
				if (!Mission.InProgress(engine, "flag_strap_mission_counter", 2, 3))
					return null;

				IntWatcher stage = w.Get("m3_goals");
				if (stage.Changed)
				{
					switch (stage.Current)
					{
						case 1: return music3_carTaken;
						case 2: return music3_convoyJoined;
						case 3: return music3_convoyMoving;
						case 4: return music3_ceremonyArriving;
						case 5: return music3_chaseStarted;
						case 6:
						case 7: return music3_carDunked;
					}
				}

				IntWatcher dialogue = w.Get("m3_speech_goals");
				if (dialogue.Changed)
				{
					if (dialogue.Current == 7)
						return music3_ogLocCalling;
					// Not the ASL, which also took the block in the cutscene of stage 2
					if (dialogue.Current == 8 && stage.Current == 3)
						return music3_roadBlockPassed;
				}

				// The ASL read 160@ here
				IntWatcher parkText = w.Get("m3_initial_direction_text_flag");
				if (parkText.Changed && parkText.Current == 1)
					return music3_approachingConvoy;
				return null;
			});
		}
	}
}
