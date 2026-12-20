namespace LiveSplit.UI.Components.SplitSpammer
{
	/// <summary>
	/// Running Dog (smoke2), the second mission of the Big Smoke chain: the drive with Smoke to the meeting, the cutscene there,
	/// and the chase on foot after the gang member who runs off. The ASL's region "Running Dog". The locals' meanings were read
	/// 2026-12-19 in the leak's SMOKE2 block, whose count from 34@ matches the shipped script's SMOKE2 (it has no later
	/// "3MASTER" locals); not yet seen on the running game.
	/// </summary>
	public class RunningDog : IModule
	{
		static readonly StoryMission Mission = new StoryMission("smoke2", "Running Dog", "smoke2", "LS_Smoke");

		const string smoke2_smokesCarEntered = "smoke2_smokesCarEntered";
		const string smoke2_meetingMarkerEntered = "smoke2_meetingMarkerEntered";
		const string smoke2_meetingCutsceneEnded = "smoke2_meetingCutsceneEnded";

		public void AddSettings(SettingsTree tree)
		{
			Mission.AddBasicSettings(tree);
			tree.Add(smoke2_smokesCarEntered, "Entered Big Smoke's car", false, null, Mission.Id);
			// The ASL's "Start of mid mission cinematic" splits as the car enters the marker, before the 1 s fade to it
			tree.Add(smoke2_meetingMarkerEntered, "Arriving at the meeting", false, null, Mission.Id);
			// The ASL's "End of mid mission cinematic"
			tree.Add(smoke2_meetingCutsceneEnded, "Cutscene at the meeting end", false,
				"As the scene of the gang member running off fades in", Mission.Id);
			Mission.AddPassedSetting(tree);
		}

		public void AddChecks(SplitEngine engine)
		{
			WatcherSet w = engine.Watchers;
			Mission.Register(engine);

			// The Big Smoke chain's counter ($SMOKE_TOTAL_PASSED_MISSIONS in the ASL): 1 once OG Loc is passed
			w.AddScmGlobal("flag_smoke_mission_counter", 454);
			// 1 the first time CJ is in the car with Smoke in it; it stays 1 when he gets out and back in
			w.AddScmMissionLocal("s2_player_entered_first_car", 162);
			// 1 as the car enters the marker at the meeting, before the 1 s fade to cutscene SMOKE2B
			w.AddScmMissionLocal("s2_player_and_smoke_arrived", 166);
			// 1 through the two skippable scripted scenes, and left at 1 when one is skipped: the gang member running off,
			// which fades in once SMOKE2B has ended, and the fail scene of him reaching his destination
			w.AddScmMissionLocal("s2_cutscene_skipped", 181);

			// The ASL's order of reads and early returns
			engine.AddCheck(() =>
			{
				if (!Mission.InProgress(engine, "flag_smoke_mission_counter", 1, 2))
					return null;

				IntWatcher carEntered = w.Get("s2_player_entered_first_car");
				if (carEntered.Changed && carEntered.Current == 1)
					return smoke2_smokesCarEntered;
				IntWatcher arrived = w.Get("s2_player_and_smoke_arrived");
				if (arrived.Changed && arrived.Current == 1)
					return smoke2_meetingMarkerEntered;
				IntWatcher sceneSkippable = w.Get("s2_cutscene_skipped");
				if (sceneSkippable.Changed && sceneSkippable.Current == 1)
					return smoke2_meetingCutsceneEnded;
				return null;
			});
		}
	}
}
