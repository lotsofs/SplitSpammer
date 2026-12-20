namespace LiveSplit.UI.Components.SplitSpammer
{
	/// <summary>
	/// Life's a Beach (music1), the first mission of the OG Loc chain: the beach party, dancing for the DJ, taking his sound van
	/// and driving it to the garage. The ASL's region "Life's a Beach", less its split 2 s into the scene near the party
	/// (removed at the user's request), plus three splits it lacks: approaching the party, the end of the scene near it and
	/// arriving at the garage. The locals' meanings were read
	/// 2026-12-19 in the leak's block (its script is strap1), whose count from 34@ matches the shipped script's MUSIC1 (it has
	/// no later "3MASTER" locals); not yet seen on the running game.
	/// </summary>
	public class LifesABeach : IModule
	{
		static readonly StoryMission Mission = new StoryMission("music1", "Life's a Beach", "music1", "LS_Ogloc");

		const string music1_approachingParty = "music1_approachingParty";
		const string music1_partyCutsceneEnded = "music1_partyCutsceneEnded";
		const string music1_vanEntered = "music1_vanEntered";
		const string music1_garageMarkerEntered = "music1_garageMarkerEntered";

		// The script's LOCATE_CAR_3D on the van at m1_destination, outside the garage door, with its marker
		static readonly Box GarageMarker = Box.Around(1643.42f, -1524.69f, 12.61f, 4, 4, 2);

		public void AddSettings(SettingsTree tree)
		{
			Mission.AddBasicSettings(tree);
			// Not in the ASL
			tree.Add(music1_approachingParty, "Approaching the beach party", false,
				"As CJ comes within 200 m of the party and it appears", Mission.Id);
			// Not in the ASL
			tree.Add(music1_partyCutsceneEnded, "Cutscene near the party end", false, null, Mission.Id);
			tree.Add(music1_vanEntered, "Van entered", false, null, Mission.Id);
			// Not in the ASL
			tree.Add(music1_garageMarkerEntered, "Arriving at the garage", false,
				"As CJ drives into the marker outside the garage door, before the fade to the closing scene", Mission.Id);
			Mission.AddPassedSetting(tree);
		}

		public void AddChecks(SplitEngine engine)
		{
			WatcherSet w = engine.Watchers;
			Mission.Register(engine);

			// The OG Loc chain's counter ($OG_LOC_TOTAL_PASSED_MISSIONS in the ASL): 1 once Life's a Beach is passed
			w.AddScmGlobal("flag_strap_mission_counter", 455);
			// 1 the first time CJ is in the sound van
			w.AddScmMissionLocal("m1_player_entered_sound_van", 207);
			// Not in the ASL: 1 as CJ comes within 200 m of the party and the script creates it
			w.AddScmMissionLocal("m1_beach_party_created", 193);
			// Not in the ASL: 1 once control is back after the scene near the party
			w.AddScmMissionLocal("m1_first_scripted_cutscene_played", 194);
			// Not in the ASL: CJ in a vehicle in the garage's marker, the script's test for the end (it asks for the van). Not
			// m1_cutscene_skipped (279@), 1 as the closing scene fades in: skipping the scene near the party leaves it at 1
			w.AddPlayerInVehicle();
			w.AddPlayerPosition();

			// The ASL's order of reads and early returns
			engine.AddCheck(() =>
			{
				if (!Mission.InProgress(engine, "flag_strap_mission_counter", 0, 1))
					return null;

				IntWatcher vanEntered = w.Get("m1_player_entered_sound_van");
				if (vanEntered.Changed && vanEntered.Current == 1)
					return music1_vanEntered;

				// Not the ASL, after its tests, where it returns nothing
				IntWatcher partyCreated = w.Get("m1_beach_party_created");
				if (partyCreated.Changed && partyCreated.Current == 1)
					return music1_approachingParty;
				IntWatcher partyScenePlayed = w.Get("m1_first_scripted_cutscene_played");
				if (partyScenePlayed.Changed && partyScenePlayed.Current == 1)
					return music1_partyCutsceneEnded;
				// A state, held back until it holds, then done; read only with its setting on, once CJ has been in the van
				if (vanEntered.Current == 1 && engine.Settings.IsEnabled(music1_garageMarkerEntered) && !engine.IsDone(music1_garageMarkerEntered)
					&& w.GetPedInVehicle("playerInVehicle").Current == 1 && w.GetPosition("playerPosition").IsIn(GarageMarker))
					return music1_garageMarkerEntered;
				return null;
			});
		}
	}
}
