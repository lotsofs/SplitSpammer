namespace LiveSplit.UI.Components.SplitSpammer
{
	/// <summary>
	/// Nines and AK's (sweet2), the fourth mission of the Sweet chain: the drive to Emmet's with Big Smoke, the three rounds of
	/// bottle shooting, the Tampa, the drive to Smoke's house, Sweet's call and the Binco clothing store. The ASL's region
	/// "Nines and AK's", plus getting in Smoke's car, the Tampa blowing up and arriving at the store, which the ASL lacks. The
	/// locals' meanings were read 2026-12-19 in the leak's SWEET2 block, and the shipped script's SWEET2 writes the same
	/// values in the same order; every split seen on the running game that day.
	/// </summary>
	public class NinesAndAKs : IModule
	{
		static readonly StoryMission Mission = new StoryMission("sweet2", "Nines and AK's", "sweet2", "LS_Sweet");

		const string sweet2_introCutsceneEnded = "sweet2_introCutsceneEnded";
		const string sweet2_smokesCarEntered = "sweet2_smokesCarEntered";
		const string sweet2_tampaBlownUp = "sweet2_tampaBlownUp";
		const string sweet2_tampaCutsceneStarted = "sweet2_tampaCutsceneStarted";
		const string sweet2_tampaCutsceneEnded = "sweet2_tampaCutsceneEnded";
		const string sweet2_phoneCallAnswered = "sweet2_phoneCallAnswered";
		const string sweet2_clothingStoreMarkerEntered = "sweet2_clothingStoreMarkerEntered";
		const string sweet2_clothingStoreEntered = "sweet2_clothingStoreEntered";
		const string sweet2_clothingStoreLeft = "sweet2_clothingStoreLeft";

		// The bottles in each round; the round's number is its index plus 1
		static readonly int[] BottlesInRound = { 1, 3, 5 };

		static string RoundStarted(int round) => "sweet2_round" + round + "Started";
		// Built from the counter, as the ASL does. A count above the round's bottles would name an id with no setting, which
		// counts as disabled here and in the ASL; the game's loop ends at the round's count, so it doesn't happen.
		static string BottleShot(int round, int bottles) => "sweet2_round" + round + "Bottle" + bottles + "Shot";

		// Binco's marker: the game's LOCATE_CHAR_ANY_MEANS_3D on CJ after the call, with nothing else tested
		static readonly Box ClothingStoreMarker = Box.Around(2246.972f, -1660.779f, 14.2856f, 3.5f, 4, 4);

		public void AddSettings(SettingsTree tree)
		{
			Mission.AddBasicSettings(tree);
			tree.Add(sweet2_introCutsceneEnded, "Intro cinematic end", false, null, Mission.Id);
			// Not in the ASL
			tree.Add(sweet2_smokesCarEntered, "Entered Smoke's car", false,
				"The first time, as CJ gets in for the drive to Emmet's", Mission.Id);
			for (int round = 1; round <= BottlesInRound.Length; round++)
			{
				// The ASL labels round 2's start "Bottleshooter round 1 started"
				tree.Add(RoundStarted(round), "Bottleshooter round " + round + " started", false, null, Mission.Id);
				for (int bottles = 1; bottles <= BottlesInRound[round - 1]; bottles++)
					tree.Add(BottleShot(round, bottles), "Round " + round + ": " + bottles + (bottles == 1 ? " bottle" : " bottles") + " shot",
						false, null, Mission.Id);
			}
			// Not in the ASL
			tree.Add(sweet2_tampaBlownUp, "Tampa blown up", false,
				"As it explodes, about 2.5 s before the cutscene. Counted by the game's stat of road vehicles CJ destroyed, so another vehicle he blows up after the last bottle would split it too.",
				Mission.Id);
			tree.Add(sweet2_tampaCutsceneStarted, "Start of cutscene after blowing up Tampa", false, null, Mission.Id);
			tree.Add(sweet2_tampaCutsceneEnded, "End of cutscene after blowing up Tampa", false, null, Mission.Id);
			tree.Add(sweet2_phoneCallAnswered, "Answering Sweet's phone call", false, null, Mission.Id);
			// Not in the ASL
			tree.Add(sweet2_clothingStoreMarkerEntered, "Arriving at the clothing store", false,
				"At Binco's marker, as the camera shows the shop", Mission.Id);
			// The ASL's "Clothing store enter" and "Clothing store exit": the interior number changes as CJ steps into the door
			tree.Add(sweet2_clothingStoreEntered, "Entering the clothing store", false, null, Mission.Id);
			tree.Add(sweet2_clothingStoreLeft, "Leaving the clothing store", false, null, Mission.Id);
			Mission.AddPassedSetting(tree);
		}

		public void AddChecks(SplitEngine engine)
		{
			WatcherSet w = engine.Watchers;
			Mission.Register(engine);

			// The Sweet chain's counter ($SWEET_TOTAL_PASSED_MISSIONS in the ASL): 4 once Nines and AK's is passed
			w.AddScmGlobal("flag_sweet_mission_counter", 452);
			// The conversation loaded (table in the check), each once, in the order 0, 1, 2, 3
			w.AddScmMissionLocal("sweet2_chat_switch", 39);
			// The last index of the conversation loaded: 8, 13, 6 and 9 for the four. 0 at the start (locals cleared, the
			// open question in docs/Live.md), so 0 to 8 is the first, loaded as control returns after the intro
			w.AddScmMissionLocal("sweet2_cell_index_end", 48);
			// 0 while Smoke shows how it's done in each round; 1 as CJ gets control to shoot, then until the next round's
			// demonstration. Also 0 and back to 1 a frame later as CJ gets control at the Tampa.
			w.AddScmMissionLocal("smoke_shots_off", 62);
			// Smoke's progress through his sequence of shots, read by the game only while smoke_shots_off is 0, so it stays
			// at the value that ended the demonstration: 0 in round 1, 3 in round 2, 6 in round 3 and at the Tampa
			w.AddScmMissionLocal("Return_Progress", 64);
			// Bottles shot in this round, one more for each (the game checks one bottle a frame); set to 0 as CJ gets
			// control for the round, and again after the round ends
			w.AddScmMissionLocal("tag_target_counter", 36);
			// The interior, written only in the store's loop after the call: 15 inside Binco, 0 outside
			w.AddScmMissionLocal("new_visible_area", 86);
			// Not read by the ASL. 1 while CJ is in Smoke's car on a drive (to Emmet's, then home), 0 again when he gets out;
			// set to 0 before the drive home
			w.AddScmMissionLocal("smoke_car_blip_removed", 45);
			// Not read by the ASL: the stat of road vehicles CJ destroyed (stat 122), which Firefighter reads too
			w.Add("roadVehiclesDestroyed", GameAddresses.RoadVehiclesDestroyed);
			w.AddPlayerPosition();

			// The ASL's order of reads and early returns
			engine.AddCheck(() =>
			{
				if (!Mission.InProgress(engine, "flag_sweet_mission_counter", 3, 4))
					return null;

				// Dialogue block (each conversation's first line as the game shows it):
				// 0 - What happened to the Families, where the love at? (as control returns after the intro)
				// 1 - Damn, you a killer baby, ice cold! (once the screen has faded after the Tampa blows up)
				// 2 - What's going on, man, shit seems pretty fucked up? (as control returns after that scene, "Drive Smoke home.")
				// 3 - Speak. (as CJ answers Sweet's call at Smoke's house)
				IntWatcher dialogueBlock = w.Get("sweet2_chat_switch");
				if (dialogueBlock.Changed)
				{
					if (dialogueBlock.Current == 1)
						return sweet2_tampaCutsceneStarted;
					if (dialogueBlock.Current == 2)
						return sweet2_tampaCutsceneEnded;
					if (dialogueBlock.Current == 3)
						return sweet2_phoneCallAnswered;
				}
				IntWatcher dialogueLength = w.Get("sweet2_cell_index_end");
				if (dialogueLength.Changed && dialogueLength.Current == 8 && dialogueLength.Old == 0)
					return sweet2_introCutsceneEnded;

				// Bottle shooting. Smoke's progress tells the round: 0 the first bottle, 3 the next three, 6 the last five.
				// At the Tampa smoke_shots_off rises again with the progress still 6, which tries round 3's start again,
				// already done.
				IntWatcher combatActive = w.Get("smoke_shots_off");
				if (combatActive.Current == 1)
				{
					IntWatcher smokeActions = w.Get("Return_Progress");
					IntWatcher bottlesShot = w.Get("tag_target_counter");
					int round = smokeActions.Current == 0 ? 1 : smokeActions.Current == 3 ? 2 : smokeActions.Current == 6 ? 3 : 0;
					if (combatActive.Changed && round != 0)
						return RoundStarted(round);
					if (bottlesShot.Changed && bottlesShot.Current > 0 && round != 0)
						return BottleShot(round, bottlesShot.Current);
				}

				IntWatcher interior = w.Get("new_visible_area");
				if (interior.Changed && dialogueBlock.Current == 3)
				{
					if (interior.Current == 15 && interior.Old == 0)
						return sweet2_clothingStoreEntered;
					// Not the ASL: only after entering, so a 15 left in the local by another mission (if the game doesn't clear
					// mission locals, docs/Live.md) can't split it as the store's loop first writes 0
					if (interior.Current == 0 && interior.Old == 15 && engine.IsDone(sweet2_clothingStoreEntered))
						return sweet2_clothingStoreLeft;
				}

				// Not the ASL, after its tests so they never take a tick from one of its splits.

				// CJ in Smoke's car on the drive to Emmet's; the drive home has dialogue block 2
				IntWatcher inCar = w.Get("smoke_car_blip_removed");
				if (!engine.IsDone(sweet2_smokesCarEntered) && inCar.Changed && inCar.Old == 0 && inCar.Current == 1
					&& dialogueBlock.Current == 0)
					return sweet2_smokesCarEntered;

				// The Tampa blowing up. The game's own test is IS_CAR_DEAD on it, and nothing in the mission is written as it
				// explodes. The Tampa is proof against everything until the script makes it vulnerable after round 3, so a
				// vehicle CJ destroys after the last bottle and before the cutscene is the Tampa. Read every tick that gets
				// here, so a car destroyed earlier is seen then; a read after a gap across a mission start counts as unchanged.
				IntWatcher destroyed = w.Get("roadVehiclesDestroyed");
				if (!engine.IsDone(sweet2_tampaBlownUp) && destroyed.Changed && destroyed.Current > destroyed.Old
					&& dialogueBlock.Current == 0 && engine.IsDone(BottleShot(3, 5)))
					return sweet2_tampaBlownUp;

				// Binco's marker, after the call
				if (!engine.IsDone(sweet2_clothingStoreMarkerEntered) && dialogueBlock.Current == 3
					&& w.GetPosition("playerPosition").IsIn(ClothingStoreMarker))
					return sweet2_clothingStoreMarkerEntered;

				return null;
			});
		}
	}
}
