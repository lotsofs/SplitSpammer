namespace LiveSplit.UI.Components.SplitSpammer
{
	/// <summary>
	/// Burning Desire (crash1), the first C.R.A.S.H. mission: the molotovs, torching the Vagos house's five windows, going in
	/// for Denise, the escape and taking her home. The ASL's region "Burning Desire", with its fire extinguisher setting,
	/// which had no check, now split, and two labels renamed for when they split ("Arrival at the house" and "Arrival at
	/// Denise's place" are "Arrived at …"). Read 2026-12-21 in the leak's block and the shipped CRASH1, which agree:
	/// m_stage is 34@, m_goals 35@ and countTargetRoomsHit 209@, as the ASL's comments name them. Not yet seen on the running
	/// game.
	/// </summary>
	public class BurningDesire : IModule
	{
		static readonly StoryMission Mission = new StoryMission("crash1", "Burning Desire", "crash1", "LS_Crash");

		const string crash1_cutsceneEnded = "crash1_cutsceneEnded";
		const string crash1_molotovsPickedUp = "crash1_molotovsPickedUp";
		const string crash1_approachingHouse = "crash1_approachingHouse";
		const string crash1_houseArrived = "crash1_houseArrived";
		const string crash1_allWindowsTorched = "crash1_allWindowsTorched";
		const string crash1_houseEntered = "crash1_houseEntered";
		const string crash1_fireExtinguisherPickedUp = "crash1_fireExtinguisherPickedUp";
		const string crash1_deniseRoomArrived = "crash1_deniseRoomArrived";
		const string crash1_deniseRoomEntered = "crash1_deniseRoomEntered";
		const string crash1_escapeStarted = "crash1_escapeStarted";
		const string crash1_houseLeft = "crash1_houseLeft";
		const string crash1_deniseHomeArrived = "crash1_deniseHomeArrived";
		const string crash1_deniseWaved = "crash1_deniseWaved";

		const int Windows = 5;

		static string WindowId(int count) => "crash1_window" + count + "Torched";

		public void AddSettings(SettingsTree tree)
		{
			Mission.AddBasicSettings(tree);
			tree.Add(crash1_cutsceneEnded, "Initial cinematic ended", false, null, Mission.Id);
			tree.Add(crash1_molotovsPickedUp, "Molotovs picked up", false, "As CJ picks up the molotovs on the way", Mission.Id);
			tree.Add(crash1_approachingHouse, "Getting within 300 meters of the house", false, null, Mission.Id);
			// The ASL's "Arrival at the house"
			tree.Add(crash1_houseArrived, "Arrived at the house", false,
				"As CJ enters the area around the house and the torching starts", Mission.Id);
			for (int i = 1; i <= Windows; i++)
				tree.Add(WindowId(i), i == 1 ? "1 window torched" : i + " windows torched", false, null, Mission.Id);
			tree.Add(crash1_allWindowsTorched, "All windows torched", false,
				"As the cutscene of the man on fire starts, a moment after the fifth window", Mission.Id);
			tree.Add(crash1_houseEntered, "House entered", false, null, Mission.Id);
			// The ASL had the setting but never split it
			tree.Add(crash1_fireExtinguisherPickedUp, "Fire extinguisher picked up", false,
				"As CJ picks it up after the cutscene at Denise's door. If he picked it up before reaching her door, this splits as he gets there.",
				Mission.Id);
			tree.Add(crash1_deniseRoomArrived, "Arrived in front of Denise's room", false,
				"With the fire extinguisher, as CJ is at her door", Mission.Id);
			tree.Add(crash1_deniseRoomEntered, "Entered Denise's room", false,
				"As CJ reaches Denise and the cutscene of the collapsing wall starts", Mission.Id);
			tree.Add(crash1_escapeStarted, "Escape sequence started", false, "As control comes back after that cutscene", Mission.Id);
			tree.Add(crash1_houseLeft, "House left with Denise", false, null, Mission.Id);
			// The ASL's "Arrival at Denise's place"
			tree.Add(crash1_deniseHomeArrived, "Arrived at Denise's place", false,
				"As Denise reaches her door and says her name", Mission.Id);
			tree.Add(crash1_deniseWaved, "Denise waves the player goodbye", false, null, Mission.Id);
			Mission.AddPassedSetting(tree);
		}

		public void AddChecks(SplitEngine engine)
		{
			WatcherSet w = engine.Watchers;
			Mission.Register(engine);

			// The C.R.A.S.H. chain's counter: 1 once Burning Desire is passed
			w.AddScmGlobal("flag_crash_mission_counter", 456);
			// The stage: 1 once the intro cutscene ends (go to the house), 2 on arriving in the area around it (torch it),
			// 3 once the fifth window is torched (the cutscene of the man on fire), 4 once CJ is in the house, 5 within 6 m of
			// Denise (the cutscene of the collapsing wall), 6 once it ends (get her out), 7 once out of the house (take her
			// home), 8 passes; 50 is the walk out after a fail in the house
			w.AddScmMissionLocal("m_stage", 34);
			// The stage's step, from 0 at each stage's start. In stage 1: 1 to 4 in one frame as the molotovs on the way are
			// picked up, 5 within 300 m of the house. In stage 4: 10 after the cutscene at Denise's door (or at once if the
			// extinguisher was taken before), 11 in the frame CJ has the extinguisher, 12 outside her room with it as the
			// speech starts. In stage 7: 4 as Denise says her name at her door, 11 as she waves.
			w.AddScmMissionLocal("m_goals", 35);
			// The windows torched: 0 from stage 2's start, up by one a moment after each window is hit; the fifth comes a frame
			// before stage 3
			w.AddScmMissionLocal("countTargetRoomsHit", 209);

			// The ASL's order of reads and early returns
			engine.AddCheck(() =>
			{
				if (!Mission.InProgress(engine, "flag_crash_mission_counter", 0, 1))
					return null;

				IntWatcher stage = w.Get("m_stage");
				if (stage.Current == 2 || stage.Old == 2)
				{
					IntWatcher windows = w.Get("countTargetRoomsHit");
					// An id with no setting (0 windows) counts as disabled, as in the ASL
					if (windows.Changed)
						engine.TrySplit(WindowId(windows.Current));
				}

				if (stage.Changed)
				{
					switch (stage.Current)
					{
						case 1: return crash1_cutsceneEnded;
						case 2: return crash1_houseArrived;
						case 3: return crash1_allWindowsTorched;
						case 4: return crash1_houseEntered;
						case 5: return crash1_deniseRoomEntered;
						case 6: return crash1_escapeStarted;
						case 7: return crash1_houseLeft;
					}
				}

				IntWatcher goals = w.Get("m_goals");
				if (goals.Changed)
				{
					if (stage.Current == 1)
					{
						if (goals.Current == 4)
							return crash1_molotovsPickedUp;
						if (goals.Current == 5)
							return crash1_approachingHouse;
					}
					// Not the ASL, which never split it
					else if (stage.Current == 4 && goals.Current == 11)
						return crash1_fireExtinguisherPickedUp;
					else if (stage.Current == 4 && goals.Current == 12)
						return crash1_deniseRoomArrived;
					else if (stage.Current == 7)
					{
						if (goals.Current == 4)
							return crash1_deniseHomeArrived;
						if (goals.Current == 11)
							return crash1_deniseWaved;
					}
				}
				return null;
			});
		}
	}
}
