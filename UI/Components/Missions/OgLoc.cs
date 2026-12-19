namespace LiveSplit.UI.Components.SplitSpammer
{
	/// <summary>
	/// OG Loc (twar7), the first mission of the Big Smoke chain: picking up OG Loc at the police station, Freddy's house, the
	/// bike chase, and the drive to Burger Shot. The ASL's region "OG Loc", plus the start of the scene after killing Freddy,
	/// which the ASL lacks. The locals' meanings were read 2026-12-19 in the leak's SMOKE1 block, and the shipped script's
	/// TWAR7 writes the same values in the same order; not yet seen on the running game. The leak counts them two places
	/// later (69@ and 70@): it declares tw7_driver_temp and tw7_reenter_state, which a later fix ("3MASTER", keeping OG Loc
	/// on the bike) added and the shipped game lacks.
	/// </summary>
	public class OgLoc : IModule
	{
		static readonly StoryMission Mission = new StoryMission("twar7", "OG Loc", "twar7", "LS_Smoke");

		const string twar7_introCutscenesEnded = "twar7_introCutscenesEnded";
		const string twar7_policeStationMarkerEntered = "twar7_policeStationMarkerEntered";
		const string twar7_policeStationCutsceneEnded = "twar7_policeStationCutsceneEnded";
		const string twar7_freddysHouseCutsceneStarted = "twar7_freddysHouseCutsceneStarted";
		const string twar7_freddysHouseCutsceneEnded = "twar7_freddysHouseCutsceneEnded";
		const string twar7_knockingOnDoor = "twar7_knockingOnDoor";
		const string twar7_chaseStarted = "twar7_chaseStarted";
		const string twar7_extraChase = "twar7_extraChase";
		const string twar7_caughtUpWithFreddy = "twar7_caughtUpWithFreddy";
		const string twar7_freddyDead = "twar7_freddyDead";
		const string twar7_freddyCutsceneStarted = "twar7_freddyCutsceneStarted";
		const string twar7_freddyCutsceneEnded = "twar7_freddyCutsceneEnded";
		const string twar7_vehicleEnteredWithOgLoc = "twar7_vehicleEnteredWithOgLoc";
		const string twar7_burgerShotMarkerEntered = "twar7_burgerShotMarkerEntered";

		// Stages 5 to 13: each split once Freddy's route to the place has ended (the game then waits for CJ to come close
		// before the next). The ASL's labels said "arrives".
		const int FirstRouteStage = 5;
		static readonly string[] RouteEndIds =
		{
			"twar7_freddyAtLosFloresCorner",
			"twar7_freddyUpEastLosSantosHill",
			"twar7_freddyAtLasColinasSteepRoad",
			"twar7_freddyAtMulhollandIntersection",
			"twar7_freddyOffHighwayAtCommerce",
			"twar7_freddyNearSkatepark",
			"twar7_freddyOffHighwayAtEastLosSantos",
			"twar7_freddyAtWellStackedPizza",
			"twar7_freddyAtPigPen",
		};
		static readonly string[] RouteEndLabels =
		{
			"Freddy arrived at the corner in Los Flores",
			"Freddy arrived up the hill in East Los Santos",
			"Freddy arrived at the base of the steep road in Las Colinas",
			"Freddy arrived at Mulholland Intersection",
			"Freddy exited the highway at Commerce",
			"Freddy arrived near the skatepark",
			"Freddy exited the highway at East Los Santos",
			"Freddy arrived at a Well Stacked Pizza",
			"Freddy arrived at The Pig Pen",
		};

		public void AddSettings(SettingsTree tree)
		{
			Mission.AddBasicSettings(tree);
			tree.Add(twar7_introCutscenesEnded, "Intro cutscenes end", false,
				"When CJ, Smoke and Sweet are in Smoke's car", Mission.Id);
			// The ASL's "Cutscene at police station start" splits as the car enters the marker, before the 2 s fade to it
			tree.Add(twar7_policeStationMarkerEntered, "Arriving at the police station", false, null, Mission.Id);
			tree.Add(twar7_policeStationCutsceneEnded, "Cutscene at the police station end", false,
				"Also when a retry's trip skip takes CJ to Freddy's house", Mission.Id);
			tree.Add(twar7_freddysHouseCutsceneStarted, "Cutscene in front of Freddy's start", false,
				"As the car enters the marker at Freddy's house", Mission.Id);
			tree.Add(twar7_freddysHouseCutsceneEnded, "Cutscene in front of Freddy's end", false, null, Mission.Id);
			tree.Add(twar7_knockingOnDoor, "Knocking on Freddy's door", false,
				"As CJ stands still at the door", Mission.Id);
			tree.Add(twar7_chaseStarted, "Chase started", false, null, Mission.Id);
			tree.Add(RouteEndIds[0], RouteEndLabels[0], false, null, Mission.Id);
			tree.Add(twar7_extraChase, "Extra chase moments", false,
				"These are normally skipped in a regular speedrun as the chase is ended early.", Mission.Id);
			for (int i = 1; i < RouteEndIds.Length; i++)
				tree.Add(RouteEndIds[i], RouteEndLabels[i], false, null, twar7_extraChase);
			// The ASL's "Freddy gets off his bike at the park"
			tree.Add(twar7_caughtUpWithFreddy, "Caught up with Freddy at the basketball court", false,
				"After he got off his bike, as CJ comes within 30 m of him or hits him, and OG Loc gets off to fight", twar7_extraChase);
			tree.Add(twar7_freddyDead, "Freddy dead", false,
				"Also when his bike is wrecked, even after he got off it", Mission.Id);
			// Not in the ASL
			tree.Add(twar7_freddyCutsceneStarted, "Cutscene after killing Freddy start", false,
				"As the scene with OG Loc fades in", Mission.Id);
			tree.Add(twar7_freddyCutsceneEnded, "Cutscene after killing Freddy end", false, null, Mission.Id);
			// Not in the ASL
			tree.Add(twar7_vehicleEnteredWithOgLoc, "Entered a vehicle with OG Loc", false,
				"After the cutscene, once CJ and OG Loc are both in a vehicle, as the game tests it before going on with their conversation", Mission.Id);
			// The ASL's "Arrival at Burger Shot" splits as CJ and OG Loc enter the marker, as the ending scene starts
			tree.Add(twar7_burgerShotMarkerEntered, "Arriving at Burger Shot", false, null, Mission.Id);
			Mission.AddPassedSetting(tree);
		}

		public void AddChecks(SplitEngine engine)
		{
			WatcherSet w = engine.Watchers;
			Mission.Register(engine);

			// The Big Smoke chain's counter ($SMOKE_TOTAL_PASSED_MISSIONS in the ASL): 1 once OG Loc is passed
			w.AddScmGlobal("flag_smoke_mission_counter", 454);
			// The mission's stage (table in the check)
			w.AddScmMissionLocal("tw7_goals", 67);
			// The step within a stage, 0 as each stage begins. Stage 1: 1 as the car enters the police station marker, 2 once
			// control is back after the cutscene there (or as a retry's trip skip to Freddy's house fades in, from 0).
			// Stage 3: 1 as CJ stands still at the door, 2 to 10 through the door cutscene. Stage 15: 1 as the scene with
			// OG Loc fades in, 2 to 7 through it.
			w.AddScmMissionLocal("tw7_control_flag", 68);
			// Not in the ASL: whether CJ and OG Loc are in a vehicle, as the script tests it before going on with OG Loc's
			// conversation on the drive. OG Loc's handle is in mc_strap ($134, the decompile's $ACTOR_OG_LOC).
			w.AddPlayerInVehicle();
			w.AddScmPedInVehicle("ogLocInVehicle", 134);

			// The ASL's order of reads and early returns
			engine.AddCheck(() =>
			{
				if (!Mission.InProgress(engine, "flag_smoke_mission_counter", 0, 1))
					return null;

				// Stage:
				// 0 - Intro cutscenes
				// 1 - Drive to the police station and then to Freddy's house
				// 2 - Cutscene in front of the house (the car in its marker)
				// 3 - Walking up the stairs
				// 4 - Chase, from the end of the door cutscene
				// 5-13 - Chase, each once Freddy's route to the next place has ended
				// 14 - Combat at the basketball court
				// 15 - Freddy dead, or his bike wrecked
				// 16 - Drive to Burger Shot
				// 17 - At Burger Shot (CJ and OG Loc in the marker)
				// 20 - Freddy got away (the mission fails)
				IntWatcher stage = w.Get("tw7_goals");
				if (stage.Changed)
				{
					switch (stage.Current)
					{
						case 0:
							break;
						case 1:
							return twar7_introCutscenesEnded;
						case 2:
							return twar7_freddysHouseCutsceneStarted;
						case 3:
							return twar7_freddysHouseCutsceneEnded;
						case 4:
							return twar7_chaseStarted;
						case 14:
							return twar7_caughtUpWithFreddy;
						case 15:
							return twar7_freddyDead;
						case 16:
							return twar7_freddyCutsceneEnded;
						case 17:
							return twar7_burgerShotMarkerEntered;
						default:
							int route = stage.Current - FirstRouteStage;
							if (route >= 0 && route < RouteEndIds.Length)
								return RouteEndIds[route];
							// The ASL builds an id with no setting (ogl_stage20), which splits nothing, and returns
							return null;
					}
				}

				IntWatcher subStage = w.Get("tw7_control_flag");
				if (subStage.Changed)
				{
					if (subStage.Current == 1)
					{
						if (stage.Current == 1)
							return twar7_policeStationMarkerEntered;
						if (stage.Current == 3)
							return twar7_knockingOnDoor;
					}
					if (subStage.Current == 2 && stage.Current == 1)
						return twar7_policeStationCutsceneEnded;

					// Not the ASL, after its tests, where it returns nothing
					if (subStage.Current == 1 && stage.Current == 15)
						return twar7_freddyCutsceneStarted;
				}

				// Not the ASL, after its tests: CJ and OG Loc both in a vehicle on the drive to Burger Shot (stage 16 holds no
				// test of the ASL's after its first tick), the game's own test for going on with OG Loc's conversation then
				// (both IS_CHAR_IN_ANY_CAR; it doesn't ask for the same vehicle). A state, held back until it holds, then done.
				// Read only with its setting on, and every change logged until the ped reads have been seen on the running game.
				if (stage.Current == 16 && engine.Settings.IsEnabled(twar7_vehicleEnteredWithOgLoc) && !engine.IsDone(twar7_vehicleEnteredWithOgLoc))
				{
					PedInVehicleWatcher cj = w.GetPedInVehicle("playerInVehicle");
					PedInVehicleWatcher ogLoc = w.GetPedInVehicle("ogLocInVehicle");
					if (cj.Changed)
						TraceLog.Write($"playerInVehicle: {cj.Current} <- {cj.Old}");
					if (ogLoc.Changed)
						TraceLog.Write($"ogLocInVehicle: {ogLoc.Current} <- {ogLoc.Old}");
					if (cj.Current == 1 && ogLoc.Current == 1)
						return twar7_vehicleEnteredWithOgLoc;
				}

				return null;
			});
		}
	}
}
