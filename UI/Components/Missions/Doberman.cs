namespace LiveSplit.UI.Components.SplitSpammer
{
	/// <summary>
	/// Doberman (crash4), the eighth Sweet mission: taking over the Glen Park territory, the scene about holding
	/// territory, and the Ballas member who set Sweet up. The ASL's region "Doberman", with "Glen park" capitalised as the
	/// place's name. Read 2026-12-21 in the shipped CRASH4: $2577 (the leak's flag_gang_war_active) is set to 1 as the intro
	/// scenes have faded back in, with the text to go to Glen Park, so the ASL's "Intro cutscenes over" is right; $2414 is
	/// the game's flag for the territory scene having been seen, set to 1 once it has faded out, watched or skipped. It is
	/// never cleared, so in a save made after failing Doberman past that scene "Glen Park cutscene over" never splits (the
	/// user chose to keep the ASL's test). Not yet seen on the running game.
	/// </summary>
	public class Doberman : IModule
	{
		static readonly StoryMission Mission = new StoryMission("crash4", "Doberman", "crash4", "LS_Sweet",
			tooltip: "See also: Other > Gang territories > Los Santos > Specific territories > Glen Park > GLN1");

		const string crash4_introEnded = "crash4_introEnded";
		const string crash4_glenParkCutsceneEnded = "crash4_glenParkCutsceneEnded";

		public void AddSettings(SettingsTree tree)
		{
			Mission.AddBasicSettings(tree);
			tree.Add(crash4_introEnded, "Intro cutscenes over", false,
				"As control comes back and the text to go to Glen Park shows", Mission.Id);
			tree.Add(crash4_glenParkCutsceneEnded, "Glen Park cutscene over", false,
				"Once the screen has faded after the scene about holding territory, before the scene with the Ballas member. " +
				"Not in a save where Doberman was failed after this scene, since the game remembers it was seen.", Mission.Id);
			Mission.AddPassedSetting(tree);
		}

		public void AddChecks(SplitEngine engine)
		{
			WatcherSet w = engine.Watchers;
			Mission.Register(engine);

			// The Sweet chain's counter: 8 once Doberman is passed
			w.AddScmGlobal("flag_sweet_mission_counter", 452);
			// 1 as the intro scenes have faded back in and the gang war for Glen Park is enabled; 0 at a fail, left at 1
			// after the pass. Only Doberman writes it.
			w.AddScmGlobal("flag_gang_war_active", 2577);
			// 1 once the scene about holding territory has faded out, watched or skipped; never cleared (it makes the scene
			// skippable next time)
			w.AddScmGlobal("played_cut2_before_crash4", 2414);

			// The ASL's order of reads and early returns
			engine.AddCheck(() =>
			{
				if (!Mission.InProgress(engine, "flag_sweet_mission_counter", 7, 8))
					return null;

				IntWatcher gangWar = w.Get("flag_gang_war_active");
				if (gangWar.Changed && gangWar.Current == 1)
					return crash4_introEnded;
				IntWatcher sceneSeen = w.Get("played_cut2_before_crash4");
				if (sceneSeen.Changed && sceneSeen.Current == 1)
					return crash4_glenParkCutsceneEnded;
				return null;
			});
		}
	}
}
