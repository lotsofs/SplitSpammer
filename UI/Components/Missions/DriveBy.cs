namespace LiveSplit.UI.Components.SplitSpammer
{
	/// <summary>
	/// Drive-By (sweet4), the fifth mission of the Sweet chain: the drive with Sweet, Smoke and Ryder, the four groups of
	/// Ballas, the spray shop and the drive back to Grove Street. The ASL's region "Drive-By", plus each group's kill counts,
	/// and a wanted level gained after the pass, which the ASL lacks. The globals' meanings were read 2026-12-19 in the leak's SWEET4 block, and the shipped script's
	/// SWEET4 writes the same values in the same order; every split but the skip seen on the running game
	/// that day.
	/// </summary>
	public class DriveBy : IModule
	{
		static readonly StoryMission Mission = new StoryMission("sweet4", "Drive-By", "sweet4", "LS_Sweet");

		const string sweet4_everybodyInCar = "sweet4_everybodyInCar";
		const string sweet4_markerArrived = "sweet4_markerArrived";
		const string sweet4_shootoutStarted = "sweet4_shootoutStarted";
		const string sweet4_wantedLevelAfterShootout = "sweet4_wantedLevelAfterShootout";
		const string sweet4_carResprayed = "sweet4_carResprayed";
		const string sweet4_groveStreetMarkerEntered = "sweet4_groveStreetMarkerEntered";
		const string sweet4_wantedLevelGained = "sweet4_wantedLevelGained";
		const string sweet4_wantedLevelGainedSkippedIfMissed = "sweet4_wantedLevelGainedSkippedIfMissed";

		// Sweet's Girl, the next mission of the chain, whose start closes the wanted level's window
		const string SweetsGirlThread = "hoods5";

		// Set once Sweet's Girl has run since the timer was reset: the counter stays 5 after a fail, so it can't tell
		bool wantedLevelWindowClosed;

		const int Groups = 4;
		const int BallasInGroup = 4;

		// Where each group stands, from the leak's sw4_flat_hood_create1 to 4
		static readonly string[] GroupPlaces =
		{
			"Near (2077, -1362)",
			"Near (2101, -1288)",
			"Near (2161, -1264)",
			"Near (1984, -1236)",
		};

		// Each Balla by slot (his number minus 1): what marks him in the label, or null, and his tooltip. Read from the leak's
		// sw4_flat_hood_create1 to 4 and checked against the shipped script's models, weapons and the bottle (kb_beer) that
		// slot 3 picks up as the screen fades at the marker.
		static readonly string[] BallaMarks =
		{
			"in the Voodoo, Tec-9", null, null, "beer bottle",
			"in the Voodoo, Tec-9", null, null, null,
			"Tec-9", null, null, null,
			"Tec-9", null, "spray can", null,
		};
		static readonly string[] BallaTooltips =
		{
			"ballas1, with a Tec-9, in the Voodoo with its driver's door open",
			"ballas2, with a pistol",
			"ballas1, with a pistol",
			"ballas1, with a pistol, holding a beer bottle",
			"ballas1, with a Tec-9, in the Voodoo with its boot open",
			"ballas2, with a pistol",
			"ballas1, with a pistol",
			"ballas2, with a pistol",
			"ballas1, with a Tec-9",
			"ballas1, with a pistol",
			"ballas2, with a pistol",
			"ballas2, with a pistol",
			"ballas1, with a Tec-9",
			"ballas2, with a pistol",
			"ballas1, with a spray can, standing still",
			"ballas2, with a pistol",
		};

		static string GroupId(int group) => "sweet4_group" + group;
		static string BallaKilled(int slot) => "sweet4_balla" + (slot + 1) + "Killed";
		static string GroupKilledCount(int group, int count) => "sweet4_group" + group + "KilledCount" + count;
		static string GroupAllKilled(int group) => "sweet4_group" + group + "AllKilled";
		static string HoodDead(int slot) => "sw4_hood_dead[" + slot + "]";

		public void AddSettings(SettingsTree tree)
		{
			Mission.AddBasicSettings(tree);
			tree.Add(sweet4_everybodyInCar, "Everybody entered Sweet's car", false, null, Mission.Id);
			// The ASL's "Arrival at the marker": the stage is set once the screen has faded, before the cutscene
			tree.Add(sweet4_markerArrived, "Arrived at the marker", false, null, Mission.Id);
			tree.Add(sweet4_shootoutStarted, "Shootout section begin", false, null, Mission.Id);
			for (int group = 1; group <= Groups; group++)
			{
				tree.Add(GroupId(group), "Group " + group, false, GroupPlaces[group - 1], Mission.Id);
				for (int slot = (group - 1) * BallasInGroup; slot < group * BallasInGroup; slot++)
				{
					string mark = BallaMarks[slot];
					tree.Add(BallaKilled(slot), "Ballas #" + (slot + 1) + " killed" + (mark == null ? "" : " (" + mark + ")"), false,
						BallaTooltips[slot], GroupId(group));
				}
				// Not in the ASL
				for (int count = 1; count < BallasInGroup; count++)
					tree.Add(GroupKilledCount(group, count), "Any " + count + (count == 1 ? " Balla killed" : " Ballas killed"), false,
						"Counted in the order they die, whoever it is; the 4th is \"Entire group killed\"", GroupId(group));
				tree.Add(GroupAllKilled(group), "Entire group killed", false, null, GroupId(group));
			}
			// The ASL's "All Ballas killed"
			tree.Add(sweet4_wantedLevelAfterShootout, "Wanted level after the shootout", false,
				"About 3 s after the last Balla dies, as the two-star wanted level and the spray shop's blip appear", Mission.Id);
			tree.Add(sweet4_carResprayed, "Car resprayed", false, "Once the wanted level is gone near the spray shop", Mission.Id);
			// The ASL's "Arrival at Grove Street": the stage is set as the marker is entered and the fade starts
			tree.Add(sweet4_groveStreetMarkerEntered, "Arriving at Grove Street", false, null, Mission.Id);
			Mission.AddPassedSetting(tree);
			// Not in the ASL
			tree.Add(sweet4_wantedLevelGained, "Wanted level gained before starting next mission", false,
				"After Drive-By is passed, the first time CJ gets a wanted level of two stars or more before Sweet's Girl starts. Other missions in between don't count.",
				Mission.Id);
			tree.Add(sweet4_wantedLevelGainedSkippedIfMissed, "...skip if the next mission starts first", false,
				"When Sweet's Girl starts with no two-star wanted level gained since Drive-By, the split is skipped in LiveSplit (left without a time), so the splits after it stay in step.",
				sweet4_wantedLevelGained);
		}

		public void AddChecks(SplitEngine engine)
		{
			WatcherSet w = engine.Watchers;
			Mission.Register(engine);

			// The Sweet chain's counter ($SWEET_TOTAL_PASSED_MISSIONS in the ASL): 5 once Drive-By is passed
			w.AddScmGlobal("flag_sweet_mission_counter", 452);
			// The mission's stage (table in the check); 0 at the start
			w.AddScmGlobal("sw4_stage", 6637);
			// 1 once Balla n is dead, set to 0 at the start. The game checks only the group being fought, so a group killed
			// before its turn is flagged all at once when it comes.
			for (int slot = 0; slot < Groups * BallasInGroup; slot++)
				w.AddScmGlobal(HoodDead(slot), 6640 + slot);
			// Not read by the ASL here (its Against All Odds reads it): the number of stars
			w.Add("wantedLevel", GameAddresses.WantedLevel);

			// The ASL's order of reads and early returns
			engine.AddCheck(() =>
			{
				if (!Mission.InProgress(engine, "flag_sweet_mission_counter", 4, 5))
					return null;

				// Stage:
				// 3 - everybody is in Sweet's car (0 to 3 in one frame)
				// 4 - at the Ballas' marker, once the screen has faded to the cutscene
				// 5 - the shootout, as control returns after the cutscene
				// 6 - the drive to the spray shop, about 3 s after the last kill, with the wanted level
				// 7 - the drive back, once the wanted level is gone near the spray shop
				// 8 - at Grove Street, as the fade starts
				// 666 and 667 - a homie left behind, then the fail
				IntWatcher stage = w.Get("sw4_stage");
				if (stage.Changed)
				{
					switch (stage.Current)
					{
						case 3: return sweet4_everybodyInCar;
						case 4: return sweet4_markerArrived;
						case 5: return sweet4_shootoutStarted;
						case 6: return sweet4_wantedLevelAfterShootout;
						case 7: return sweet4_carResprayed;
						case 8: return sweet4_groveStreetMarkerEntered;
					}
				}

				// Kills. Several flags can rise in one tick, so each goes through TrySplit, in slot order, as in the ASL.
				for (int group = 1; group <= Groups; group++)
				{
					int killed = 0;
					// Not the ASL, which doesn't reset this per group and so tries each finished group's "all" again on
					// every later kill; already done, so the splits are the same
					bool killHappened = false;
					for (int slot = (group - 1) * BallasInGroup; slot < group * BallasInGroup; slot++)
					{
						IntWatcher dead = w.Get(HoodDead(slot));
						if (dead.Current == 1)
						{
							killed++;
							if (dead.Changed)
							{
								killHappened = true;
								engine.TrySplit(BallaKilled(slot));
							}
						}
					}
					if (!killHappened)
						continue;
					// Not the ASL: the counts, before the group's "all" so they keep their order. A count that is off is
					// only marked done, so it never holds back a split of the ASL's.
					for (int count = 1; count <= killed && count < BallasInGroup; count++)
						if (!engine.IsDone(GroupKilledCount(group, count)))
							engine.TrySplit(GroupKilledCount(group, count));
					if (killed == BallasInGroup)
						engine.TrySplit(GroupAllKilled(group));
				}
				return null;
			});

			// Not the ASL: after the pass, the first wanted level of two stars or more before Sweet's Girl starts
			engine.OnReset(() => wantedLevelWindowClosed = false);
			engine.AddCheck(() =>
			{
				IntWatcher counter = w.Get("flag_sweet_mission_counter");
				IntWatcher wanted = w.Get("wantedLevel");
				if (wantedLevelWindowClosed || counter.Current != 5)
					return null;
				if (engine.IsRunning(SweetsGirlThread))
				{
					wantedLevelWindowClosed = true;
					if (!engine.IsDone(sweet4_wantedLevelGained) && engine.Settings.IsEnabled(sweet4_wantedLevelGainedSkippedIfMissed))
						engine.TrySkip(sweet4_wantedLevelGained);
					return null;
				}
				// Drive-By's thread runs on for a moment after the pass sets the counter
				// Two stars at least: one alone doesn't count
				if (!engine.IsRunning(Mission.Thread) && wanted.Changed && wanted.Old < 2 && wanted.Current >= 2)
				{
					TraceLog.Write("wanted level: " + wanted.Current + " <- " + wanted.Old);
					return sweet4_wantedLevelGained;
				}
				return null;
			});
		}
	}
}
