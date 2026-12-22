namespace LiveSplit.UI.Components.SplitSpammer
{
	/// <summary>
	/// Route split skipping, the ASL's "Split Skipping" with its route GI > LS > HP > C > RUS > RTF: when House Party or
	/// Catalyst is started after Gray Imports and before Los Sepulcros (Los Sepulcros missed its time of day), every split
	/// up to Reuniting the Families' marker skips its segment instead (<see cref="SplitEngine.SkipMode"/>), so the timer
	/// reaches that marker's segment in step with a splits file in the route's order. Every split of the stretch fires in
	/// the backup route too (the user, 2026-12-22: parking the Admiral and saving after Los Sepulcros is done either way),
	/// so the skips add up without catching anything up.
	/// Read 2026-12-22 in the ASL: its skip mode is live, but its settings come after startup's early return and its
	/// trigger sits in the dead tail of split, so it never ran. It started on the thread (ryder3, or music5 with House
	/// Party's cutscene part passed) and ended on drugs4's thread. Not the ASL: it also starts on the marker, so the
	/// deviating mission's marker split is skipped too, and it ends on Reuniting the Families' marker, so that split is made.
	/// </summary>
	public class SplitSkipping : IModule
	{
		const string RootId = "splitSkipping";
		const string RouteId = "splitSkipping_giLsHpCRusRtf";
		const string SweetCounterName = "flag_sweet_mission_counter";
		const string OgLocCounterName = "flag_strap_mission_counter";
		const string CrashCounterName = "flag_crash_mission_counter";
		// The marker texts and threads; Reuniting the Families' text is the ASL's (RTF isn't ported yet), read, not seen
		const string CatalystText = "Catalyst";
		const string HousePartyText = "House Party";
		const string ReunitingText = "Reuniting the Families";
		const string CatalystThread = "ryder3";
		const string HousePartyThread = "music5";
		const string ReunitingThread = "drugs4";

		public void AddSettings(SettingsTree tree)
		{
			tree.Add(RootId, "Split skipping", false,
				"Skip splits for sections that may deviate from the most optimal order. Eg. due to bad luck in a non-linear segment.");
			tree.Add(RouteId, "Route: GI > LS > HP > C > RUS > RTF", false,
				"Gray Imports -> Los Sepulcros -> House Party -> Catalyst -> Robbing Uncle Sam -> Reuniting the Families.\n" +
				"Skip splits until Reuniting the Families if Los Sepulcros is not done immediately after Gray Imports.\n" +
				"Skipping starts upon entering House Party's or Catalyst's marker instead of Los Sepulcros'.\n" +
				"Regular splitting continues upon entering Reuniting the Families' marker.", RootId);
		}

		public void AddChecks(SplitEngine engine)
		{
			WatcherSet w = engine.Watchers;
			// 9 once Los Sepulcros is passed; 4 once House Party's cutscene part is passed, 5 once the mission is; 2 once
			// Gray Imports is passed
			w.AddScmGlobal(SweetCounterName, 452);
			w.AddScmGlobal(OgLocCounterName, 455);
			w.AddScmGlobal(CrashCounterName, 456);

			engine.AddCheck(() =>
			{
				if (!engine.Settings.IsEnabled(RouteId) || engine.SaveLoadedRecently)
					return null;
				// The engine's own watchers, read every tick by its thread and marker steps
				StringWatcher thread = w.GetString("thread");
				StringWatcher text = w.GetString("missionStartText");
				if (!engine.SkipMode)
				{
					bool catalyst = engine.MarkerEnteredThisTick == CatalystText || (thread.Changed && thread.Current == CatalystThread);
					bool houseParty = engine.MarkerEnteredThisTick == HousePartyText || (thread.Changed && thread.Current == HousePartyThread);
					if (!catalyst && !houseParty)
						return null;
					// The counters only on such a tick, so the other checks' reads keep their Old
					if (w.Get(CrashCounterName).Current < 2 || w.Get(SweetCounterName).Current >= 9)
						return null;
					if (!catalyst && w.Get(OgLocCounterName).Current != 4)
						return null;
					engine.SetSkipMode(true, (catalyst ? "Catalyst" : "House Party") +
						" started before Los Sepulcros: deviation from the route GI > LS > HP > C > RUS > RTF");
				}
				else if ((text.Changed && text.Current == ReunitingText) || (thread.Changed && thread.Current == ReunitingThread))
					engine.SetSkipMode(false, "Reuniting the Families' marker entered: back on the route");
				return null;
			});
		}
	}
}
