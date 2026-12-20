namespace LiveSplit.UI.Components.SplitSpammer
{
	/// <summary>
	/// Starts and resets the timer when a new game starts. The rule: timing starts as soon as the game has started, before
	/// the intro cutscene, which is when the loading screen has ended and the game's playing time starts counting.
	/// </summary>
	public class TimerControl : IModule
	{
		// A new game is only recognised this early into it, so nothing later in a run can look like one
		const int MaxPlayingTime = 60000;

		public void AddSettings(SettingsTree tree)
		{
			tree.Add("timer", "Timer", true);
			tree.Add("timer_reset", "Reset timer on new game", true,
				"Reset a running timer when the initial loading screen ends after starting a new game, also from the pause menu.", "timer");
			tree.Add("timer_start", "Start timer on new game", true,
				"Start timer when the initial loading screen ends after starting a new game, before the intro cutscene begins.", "timer");
			tree.Add(SplitEngine.DoubleSplitSetting, "Double split prevention (2.5 seconds)", false,
				"Ignore splits that come within 2.5 seconds of the previous. It will still count as done, to prevent later misfires.", "timer");
		}

		public void AddChecks(SplitEngine engine)
		{
			WatcherSet w = engine.Watchers;
			// Shared with the engine's guards
			w.Add("playingTime", 0x77CB84);
			w.AddScmGlobal("game_starts_from_scratch", 24);
			w.Add("gameLoading", GameAddresses.GameLoading, 1);
			engine.AddStartCheck(() => engine.Settings.IsEnabled("timer_start") && NewGameStarted(w));
			engine.AddResetCheck(() => engine.Settings.IsEnabled("timer_reset") && NewGameStarted(w));
		}

		/// <summary>
		/// A new game: playing time starts counting from a fresh start, with the intro not passed and no save loading. Seen
		/// on the running game with a probe, 2026-12-20. From the pause menu it goes from the old game's value to 0, then 11,
		/// 20 and on. From the main menu it goes 301, 0, then 300 for about a second, then 609 and on. The main menu itself
		/// and Load Game there also go 0 then 300. A save load, from either menu, shows 0 for a frame (often with `$24` 0
		/// too and <see cref="GameAddresses.GameLoading"/> set) before the save's values land. So 0 and the menu's 300 to 302
		/// never count; a rise from them, or a drop to a small value, does. Changed is false on a watcher's first read, which
		/// keeps attaching to a game already in its first minute from starting the timer.
		/// </summary>
		static bool NewGameStarted(WatcherSet w)
		{
			IntWatcher playingTime = w.Get("playingTime");
			IntWatcher introPassed = w.Get("game_starts_from_scratch");
			IntWatcher loading = w.Get("gameLoading");
			if (introPassed.Current != 0 || loading.Current != 0 || !playingTime.Changed)
				return false;
			int now = playingTime.Current, old = playingTime.Old;
			if (now <= 0 || now >= MaxPlayingTime || IsMenuValue(now))
				return false;
			return old == 0 || IsMenuValue(old) || now < old;
		}

		// Playing time while a menu shows: 300 in the main menu, 301 or 302 while a game loads from it
		static bool IsMenuValue(int playingTime) => playingTime >= 300 && playingTime <= 302;
	}
}
