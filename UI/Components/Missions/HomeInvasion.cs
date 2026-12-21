namespace LiveSplit.UI.Components.SplitSpammer
{
	/// <summary>
	/// Home Invasion (guns1), the first Ryder mission: the drive to the house, the burglary (three boxes, and up to three more),
	/// the drive away and the lockup. The ASL's region "Home Invasion", with four of its splits fixed: "Entered van early"
	/// no longer splits as the owner wakes, a box "taken outside" needs CJ to carry one, "Driving away with the van" waits
	/// for CJ to be in a vehicle, and the lockup no longer splits as the intro ends when 88@ was left at 1; and two labels
	/// renamed for when they split ("Arrival at the house" is "Arrived at the house", "Locker box entered" is "Arrived at
	/// the lockup"). Read 2026-12-21 in the leak's block and the shipped GUNS1, which agree: the locals are as the ASL's
	/// comments name them, and the script zeroes them in one frame after the intro cutscene, not as it starts. Seen on the
	/// running game 2026-12-21 with three boxes and the van; the other routes are not yet seen.
	/// </summary>
	public class HomeInvasion : IModule
	{
		static readonly StoryMission Mission = new StoryMission("guns1", "Home Invasion", "guns1", "LS_Ryder");

		const string guns1_introEnded = "guns1_introEnded";
		const string guns1_vanCutsceneEnded = "guns1_vanCutsceneEnded";
		const string guns1_houseArrived = "guns1_houseArrived";
		const string guns1_houseCutsceneEnded = "guns1_houseCutsceneEnded";
		const string guns1_tutorialEnded = "guns1_tutorialEnded";
		const string guns1_optionalBoxes = "guns1_optionalBoxes";
		const string guns1_vanEnteredEarly = "guns1_vanEnteredEarly";
		const string guns1_drivingAway = "guns1_drivingAway";
		const string guns1_lockupArrived = "guns1_lockupArrived";

		const int Boxes = 6;
		const int RequiredBoxes = 3;

		static readonly string[] Ordinals = { null, "First", "Second", "Third", "Fourth", "Fifth", "Final" };

		// n is the box CJ goes in for, picks up, takes out or loads: the box count in the van plus 1
		static string HouseEnteredId(int n) => "guns1_box" + n + "HouseEntered";
		static string PickedUpId(int n) => "guns1_box" + n + "PickedUp";
		static string TakenOutsideId(int n) => "guns1_box" + n + "TakenOutside";
		static string LoadedId(int n) => "guns1_box" + n + "Loaded";

		public void AddSettings(SettingsTree tree)
		{
			Mission.AddBasicSettings(tree);
			tree.Add(guns1_introEnded, "Intro cinematic ended", false, null, Mission.Id);
			tree.Add(guns1_vanCutsceneEnded, "Post-cinematic intro cutscene ended", false, null, Mission.Id);
			// The ASL's "Arrival at the house"
			tree.Add(guns1_houseArrived, "Arrived at the house", false,
				"As the van stops at the house and the cutscene there starts", Mission.Id);
			tree.Add(guns1_houseCutsceneEnded, "End of cutscene in front of the house", false, null, Mission.Id);
			tree.Add(HouseEnteredId(1), "Entered the house", false, null, Mission.Id);
			tree.Add(guns1_tutorialEnded, "End of burglary tutorial cutscene", false, null, Mission.Id);
			for (int n = 1; n <= Boxes; n++)
			{
				if (n == RequiredBoxes + 1)
					tree.Add(guns1_optionalBoxes, "Optional boxes", false, null, Mission.Id);
				string parent = n > RequiredBoxes ? guns1_optionalBoxes : Mission.Id;
				string box = Ordinals[n] + " box";
				if (n > 1)
					tree.Add(HouseEnteredId(n), "House reentered after " + Ordinals[n - 1].ToLowerInvariant() + " box", false, null, parent);
				tree.Add(PickedUpId(n), box + " picked up", false, null, parent);
				// The ASL split it whenever CJ left the house
				tree.Add(TakenOutsideId(n), box + " taken outside", false, "As CJ carries it out of the house", parent);
				tree.Add(LoadedId(n), box + " placed in the van", false, null, parent);
			}
			tree.Add(guns1_vanEnteredEarly, "Entered van early", false,
				"As CJ gets in the van with three to five boxes loaded. Not when all six are loaded, or when the owner wakes up.",
				Mission.Id);
			tree.Add(guns1_drivingAway, "Driving away with the van", false,
				"As control comes back in the van after entering it early. After all six boxes, or once the owner woke up, as CJ gets in a vehicle outside the house.",
				Mission.Id);
			// The ASL's "Locker box entered"
			tree.Add(guns1_lockupArrived, "Arrived at the lockup", false,
				"Once the screen has faded at the lockup and the end cutscene starts", Mission.Id);
			Mission.AddPassedSetting(tree);
		}

		public void AddChecks(SplitEngine engine)
		{
			WatcherSet w = engine.Watchers;
			Mission.Register(engine);

			// The Ryder chain's counter: 1 once Home Invasion is passed
			w.AddScmGlobal("flag_ryder_mission_counter", 453);
			// The boxes in the van plus 1: 0 to 1 at the break-in, in the frame CJ is inside, then up by one as each box is
			// loaded (7 after all six)
			w.AddScmMissionLocal("ryd1_number_gunbox_truck", 35);
			// The stage: 1 as the walk to the van starts after the intro, 2 as control comes back in the van, 3 as the van
			// stops at the house and the cutscene there starts, 4 once it ends, 5 after the fade in once CJ is in the house,
			// 6 once the help to stay silent shows, 7 once all six boxes are loaded or the owner wakes with three or more,
			// 8 for the drive: at the end of the cutscene after getting in the van early, or from 7 after the fade as CJ
			// leaves the house
			w.AddScmMissionLocal("ryd1_mission_progression_flag", 51);
			// 1 while CJ holds a box, through the door too; 0 once he drops it or it is loaded
			w.AddScmMissionLocal("ryd1_player_holding_box_flag", 60);
			// 1 from the balaclava after the intro, 0 once the screen has faded at the lockup (never at a fail, so a retry
			// starts with 1 until the script zeroes its locals)
			w.AddScmMissionLocal("ryd1_clothes_changed", 88);
			// 1 inside the house, 0 outside; only updated while the stage is from 3 to 6
			w.AddScmMissionLocal("ryd1_inside_house_flag", 95);
			// The line being played; 38 is CJ's "Oh shit!", in the cutscene after getting in the van early, but also as the
			// owner wakes (Ryder flees with fewer than three boxes loaded; in stage 7 with more)
			w.AddScmMissionLocal("ryd1_audio_counter", 254);
			// Not the ASL: for "Driving away with the van" after the stage-7 escape
			w.AddPlayerInVehicle();

			// The ASL's order of reads and early returns
			engine.AddCheck(() =>
			{
				if (!Mission.InProgress(engine, "flag_ryder_mission_counter", 0, 1))
					return null;

				IntWatcher stage = w.Get("ryd1_mission_progression_flag");
				if (stage.Changed)
				{
					switch (stage.Current)
					{
						case 1: return guns1_introEnded;
						case 2: return guns1_vanCutsceneEnded;
						case 3: return guns1_houseArrived;
						case 4: return guns1_houseCutsceneEnded;
						case 6: return guns1_tutorialEnded;
						case 8:
							// The ASL split here even with CJ on foot after the stage-7 escape; then the test at the end waits
							// for him to get in a vehicle
							if (w.GetPedInVehicle("playerInVehicle").Current == 1)
								return guns1_drivingAway;
							return null;
					}
				}

				IntWatcher boxes = w.Get("ryd1_number_gunbox_truck");
				// An id with no setting counts as disabled, as in the ASL
				if (boxes.Changed && boxes.Current > 1)
					return LoadedId(boxes.Old);

				IntWatcher clothes = w.Get("ryd1_clothes_changed");
				// Not the ASL, which also split as the script zeroes its locals after the intro, when 88@ was left at 1 by
				// another mission or a failed attempt: the lockup is in stage 8, and the stage is zeroed in the same frame
				if (clothes.Changed && clothes.Old == 1 && clothes.Current == 0 && stage.Current == 8)
					return guns1_lockupArrived;

				IntWatcher inHouse = w.Get("ryd1_inside_house_flag");
				IntWatcher holdingBox = w.Get("ryd1_player_holding_box_flag");
				if (boxes.Current > 0)
				{
					if (inHouse.Changed)
					{
						if (inHouse.Current == 1 && inHouse.Old == 0)
							return HouseEnteredId(boxes.Current);
						// Not the ASL, which also split as CJ left without a box
						if (inHouse.Current == 0 && inHouse.Old == 1 && holdingBox.Current == 1)
							return TakenOutsideId(boxes.Current);
					}
					if (inHouse.Current == 1 && holdingBox.Changed && holdingBox.Current == 1)
						return PickedUpId(boxes.Current);
				}

				IntWatcher audio = w.Get("ryd1_audio_counter");
				// Not the ASL, which also split as the owner woke: only in stage 6 with three boxes or more loaded
				if (audio.Changed && audio.Current == 38 && stage.Current == 6 && boxes.Current > RequiredBoxes)
					return guns1_vanEnteredEarly;

				// Not the ASL: after the stage-7 escape, CJ getting in a vehicle
				if (stage.Current == 8 && !engine.IsDone(guns1_drivingAway))
				{
					PedInVehicleWatcher inVehicle = w.GetPedInVehicle("playerInVehicle");
					if (inVehicle.Changed && inVehicle.Current == 1)
						return guns1_drivingAway;
				}
				return null;
			});
		}
	}
}
