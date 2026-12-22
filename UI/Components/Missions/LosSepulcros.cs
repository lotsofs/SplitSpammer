namespace LiveSplit.UI.Components.SplitSpammer
{
	/// <summary>
	/// Los Sepulcros (sweet7), the ninth Sweet mission: recruiting two homies, the drive to the cemetery, the wall, the wait
	/// for Kane, Kane killed and the escape back to Grove Street. The ASL's region "Los Sepulcros", with two labels renamed
	/// for when they split ("Arrival at the cemetery" is "Arrived at the cemetery", "Return to Grove Street" is "Returned
	/// to Grove Street"), and a split added for Sweet getting into the escape vehicle, the Admiral. Read 2026-12-21 in the leak's SWEET7: the locals are as the ASL's comments name them, and each
	/// value the ASL tests marks what its label says. Not yet seen on the running game.
	/// </summary>
	public class LosSepulcros : IModule
	{
		static readonly StoryMission Mission = new StoryMission("sweet7", "Los Sepulcros", "sweet7", "LS_Sweet");

		const string sweet7_introEnded = "sweet7_introEnded";
		const string sweet7_homie1Recruited = "sweet7_homie1Recruited";
		const string sweet7_homie2Recruited = "sweet7_homie2Recruited";
		const string sweet7_homiesInCar = "sweet7_homiesInCar";
		const string sweet7_cemeteryArrived = "sweet7_cemeteryArrived";
		const string sweet7_wallClimbed = "sweet7_wallClimbed";
		const string sweet7_kaneCutsceneStarted = "sweet7_kaneCutsceneStarted";
		const string sweet7_kaneCutsceneEnded = "sweet7_kaneCutsceneEnded";
		const string sweet7_kaneKilled = "sweet7_kaneKilled";
		const string sweet7_sweetInAdmiral = "sweet7_sweetInAdmiral";
		const string sweet7_escapeCarEntered = "sweet7_escapeCarEntered";
		const string sweet7_groveStreetReturned = "sweet7_groveStreetReturned";

		public void AddSettings(SettingsTree tree)
		{
			Mission.AddBasicSettings(tree);
			tree.Add(sweet7_introEnded, "Intro cinematic ended", false,
				"In the black screen after the intro, about 2 s before it fades in", Mission.Id);
			tree.Add(sweet7_homie1Recruited, "One homie recruited", false, null, Mission.Id);
			tree.Add(sweet7_homie2Recruited, "Two homies recruited", false, null, Mission.Id);
			tree.Add(sweet7_homiesInCar, "All homies entered car", false,
				"Once CJ and both homies sit in the hearse", Mission.Id);
			// The ASL's "Arrival at the cemetery"
			tree.Add(sweet7_cemeteryArrived, "Arrived at the cemetery", false,
				"Once the screen has faded in at the cemetery and the cutscene there starts", Mission.Id);
			tree.Add(sweet7_wallClimbed, "Wall climbed", false,
				"Once CJ and Sweet are over the wall, as the screen starts to fade", Mission.Id);
			tree.Add(sweet7_kaneCutsceneStarted, "Start of waiting for Kane cutscene", false, null, Mission.Id);
			tree.Add(sweet7_kaneCutsceneEnded, "End of waiting for Kane cutscene", false,
				"As the fight starts, watched or skipped", Mission.Id);
			tree.Add(sweet7_kaneKilled, "Kane killed", false, null, Mission.Id);
			// Not the ASL
			tree.Add(sweet7_sweetInAdmiral, "Sweet entered escape vehicle", false,
				"As Sweet gets into the Admiral, after Kane is killed, or to chase Kane if he flees", Mission.Id);
			tree.Add(sweet7_escapeCarEntered, "Escape vehicle entered", false,
				"Once CJ and Sweet sit in the escape car, with its first line", Mission.Id);
			// The ASL's "Return to Grove Street"
			tree.Add(sweet7_groveStreetReturned, "Returned to Grove Street", false,
				"As the car stops at Grove Street and the end scene starts", Mission.Id);
			Mission.AddPassedSetting(tree);
		}

		public void AddChecks(SplitEngine engine)
		{
			WatcherSet w = engine.Watchers;
			Mission.Register(engine);

			// The Sweet chain's counter: 9 once Los Sepulcros is passed
			w.AddScmGlobal("flag_sweet_mission_counter", 452);
			// 1 once the cemetery cutscene has faded in; 4 and 5 in one frame once CJ and Sweet are over the wall; 6 once the
			// scene of waiting for Kane has faded in (skipping it sets 10); 7, 8, 10, 15, then 20 as the fight starts; 1352
			// when Kane dies; 999 at a fail
			w.AddScmMissionLocal("sw7_missionprogress", 53);
			// -13 at the start; 3 in the black screen after the intro (0 instead if CJ can't recruit two, which the script
			// says shouldn't happen); 4 and 10 while recruiting; 20 once CJ and both homies sit in the hearse
			w.AddScmMissionLocal("sw7_nextprompt", 55);
			// The number of CJ's followers: 1 and 2 as the homies are recruited, back to 0 as the script takes them out of
			// the group at the cemetery
			w.AddScmMissionLocal("sw7_groupsize", 261);
			// The line being played, 0 between lines: 69 is the first once CJ and Sweet sit in the escape car, 70 the first
			// as the car stops at Grove Street and the end scene starts
			w.AddScmMissionLocal("sw7_counter", 534);
			// Not the ASL: whether Sweet (his handle is in sweet, $131, the decompile's $ACTOR_SWEET) is in a vehicle. The
			// script tests it only together with CJ, so no variable changes as Sweet sits. The hearse is deleted once the
			// fight starts (progress 15), so from then on his vehicle is the Admiral: the one by the cemetery, or the one
			// he chases Kane in if Kane flees.
			w.AddScmPedInVehicle("sweetInVehicle", 131);

			// The ASL's order of reads and early returns
			engine.AddCheck(() =>
			{
				if (!Mission.InProgress(engine, "flag_sweet_mission_counter", 8, 9))
					return null;

				IntWatcher groupSize = w.Get("sw7_groupsize");
				if (groupSize.Changed)
				{
					if (groupSize.Current == 1 && groupSize.Old == 0)
						return sweet7_homie1Recruited;
					if (groupSize.Current == 2 && groupSize.Old == 1)
						return sweet7_homie2Recruited;
				}
				IntWatcher nextPrompt = w.Get("sw7_nextprompt");
				if (nextPrompt.Changed)
				{
					switch (nextPrompt.Current)
					{
						case 3: return sweet7_introEnded;
						case 20: return sweet7_homiesInCar;
					}
				}
				IntWatcher progress = w.Get("sw7_missionprogress");
				if (progress.Changed)
				{
					switch (progress.Current)
					{
						case 1: return sweet7_cemeteryArrived;
						case 5: return sweet7_wallClimbed;
						case 6: return sweet7_kaneCutsceneStarted;
						case 20: return sweet7_kaneCutsceneEnded;
						case 1352: return sweet7_kaneKilled;
					}
				}
				IntWatcher counter = w.Get("sw7_counter");
				if (counter.Changed)
				{
					switch (counter.Current)
					{
						case 69: return sweet7_escapeCarEntered;
						case 70: return sweet7_groveStreetReturned;
					}
				}
				// Not the ASL, after its tests: Sweet getting into the Admiral, once the fight has started (not at a fail)
				if (progress.Current >= 15 && progress.Current != 999)
				{
					PedInVehicleWatcher sweetInVehicle = w.GetPedInVehicle("sweetInVehicle");
					if (sweetInVehicle.Changed && sweetInVehicle.Current == 1)
						return sweet7_sweetInAdmiral;
				}
				return null;
			});
		}
	}
}
