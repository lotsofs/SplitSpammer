namespace LiveSplit.UI.Components.SplitSpammer
{
	/// <summary>
	/// Robbing Uncle Sam (ryder2), the third Ryder mission: the van to the docks, the compound's gate and warehouse door,
	/// six boxes loaded with the forklift, and the drive to Emmett's. The ASL's region "Robbing Uncle Sam", with "Van
	/// entered after loading boxes" splitting as CJ gets in, not once the game moves on to the drive (up to about 5 s later
	/// while the text to get in shows), a split added for control coming back before it, and two labels renamed for when
	/// they split ("Arrival at the compound" is "Arriving at the compound", "Arrival at Emmett's" is "Arriving at
	/// Emmett's"). Read 2026-12-21 in the leak's RYDER2: the locals are as the ASL's comments name them. Not yet seen on
	/// the running game.
	/// </summary>
	public class RobbingUncleSam : IModule
	{
		static readonly StoryMission Mission = new StoryMission("ryder2", "Robbing Uncle Sam", "ryder2", "LS_Ryder");

		const string ryder2_introEnded = "ryder2_introEnded";
		const string ryder2_vanEntered = "ryder2_vanEntered";
		const string ryder2_compoundArriving = "ryder2_compoundArriving";
		const string ryder2_infiltrationStarted = "ryder2_infiltrationStarted";
		const string ryder2_gateOpened = "ryder2_gateOpened";
		const string ryder2_garageDoorOpened = "ryder2_garageDoorOpened";
		const string ryder2_lastBoxEntered = "ryder2_lastBoxEntered";
		const string ryder2_ryderCutsceneEnded = "ryder2_ryderCutsceneEnded";
		const string ryder2_vanReentered = "ryder2_vanReentered";
		const string ryder2_emmettsArriving = "ryder2_emmettsArriving";

		const int Boxes = 6;

		static string LoadedId(int n) => "ryder2_box" + n + "Loaded";

		public void AddSettings(SettingsTree tree)
		{
			Mission.AddBasicSettings(tree);
			tree.Add(ryder2_introEnded, "Intro cinematic ended", false, null, Mission.Id);
			tree.Add(ryder2_vanEntered, "Van entered at Grove Street", false, null, Mission.Id);
			// The ASL's "Arrival at the compound"
			tree.Add(ryder2_compoundArriving, "Arriving at the compound", false,
				"As the van enters the marker at the docks, before the screen fades", Mission.Id);
			tree.Add(ryder2_infiltrationStarted, "Start of infiltration", false,
				"As control comes back after the cutscene at the compound", Mission.Id);
			tree.Add(ryder2_gateOpened, "Gate opened", false, null, Mission.Id);
			tree.Add(ryder2_garageDoorOpened, "Garage door opened", false, null, Mission.Id);
			for (int n = 1; n <= Boxes; n++)
				tree.Add(LoadedId(n), "Box " + n + " loaded", false,
					n == 1 ? "As the box's loading cutscene starts" : null, Mission.Id);
			tree.Add(ryder2_lastBoxEntered, "Last box entered", false,
				"As the last box's loading cutscene ends and the one of Ryder getting into the van starts", Mission.Id);
			// Not the ASL
			tree.Add(ryder2_ryderCutsceneEnded, "Ryder cutscene over", false,
				"As control comes back after the cutscene of Ryder getting into the van, with the text to get in", Mission.Id);
			tree.Add(ryder2_vanReentered, "Van entered after loading boxes", false, "As CJ gets in", Mission.Id);
			// The ASL's "Arrival at Emmett's"
			tree.Add(ryder2_emmettsArriving, "Arriving at Emmett's", false,
				"As the van enters the marker at Emmett's, before it stops", Mission.Id);
			Mission.AddPassedSetting(tree);
		}

		public void AddChecks(SplitEngine engine)
		{
			WatcherSet w = engine.Watchers;
			Mission.Register(engine);

			// The Ryder chain's counter: 3 once Robbing Uncle Sam is passed
			w.AddScmGlobal("flag_ryder_mission_counter", 453);
			// The stage: 0 while loading; 1 the intro and the drive to the docks; 2 the cutscene at the compound; 3 the gate;
			// 4 the warehouse door; 5 the boxes; 6 the drive to Emmett's; 7 the end
			w.AddScmMissionLocal("m_stage", 34);
			// The step in the stage, 0 as each stage starts. Stage 1: 1 in the black screen after the intro, 3 as CJ gets in
			// the van. Stage 2: 1 the frame after the van enters the marker at the docks. Stage 3: 1 as control comes back.
			// Stage 4: 0 as it starts, once the gate is open; 4 once the warehouse door is open (as soon as no line plays).
			// Stage 6: 2 as the cutscene of Ryder getting into the van starts, 5 as control comes back with the text to get
			// in, 6 as CJ gets in, 7 and 8 once no text or line shows ("Head to Willowfield"), 99 as the van enters the
			// marker at Emmett's
			w.AddScmMissionLocal("m_goals", 35);
			// The boxes in the van: up by one as each box's loading cutscene starts, down by one when Ryder throws one out
			w.AddScmMissionLocal("loaded_boxes", 127);

			// The ASL's order of reads and early returns
			engine.AddCheck(() =>
			{
				if (!Mission.InProgress(engine, "flag_ryder_mission_counter", 2, 3))
					return null;

				IntWatcher stage = w.Get("m_stage");
				IntWatcher goals = w.Get("m_goals");
				if (goals.Changed)
				{
					switch (stage.Current)
					{
						case 1:
							if (goals.Current == 1)
								return ryder2_introEnded;
							if (goals.Current == 3)
								return ryder2_vanEntered;
							break;
						case 2:
							if (goals.Current == 1)
								return ryder2_compoundArriving;
							break;
						case 3:
							if (goals.Current == 1)
								return ryder2_infiltrationStarted;
							break;
						case 4:
							if (goals.Current == 0)
								return ryder2_gateOpened;
							if (goals.Current == 4)
								return ryder2_garageDoorOpened;
							break;
						case 6:
							if (goals.Current == 2)
								return ryder2_lastBoxEntered;
							// Not the ASL, and no return, so the boxes are read as in the ASL's tick
							if (goals.Current == 5)
								engine.TrySplit(ryder2_ryderCutsceneEnded);
							// The ASL's test was 8, once the text and Ryder's line are gone
							if (goals.Current == 6)
								return ryder2_vanReentered;
							if (goals.Current == 99)
								return ryder2_emmettsArriving;
							break;
					}
				}

				IntWatcher boxes = w.Get("loaded_boxes");
				// An id with no setting counts as disabled, as in the ASL
				if (boxes.Changed && boxes.Current > boxes.Old)
					return LoadedId(boxes.Current);
				return null;
			});
		}
	}
}
