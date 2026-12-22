using System;

namespace LiveSplit.UI.Components.SplitSpammer
{
	/// <summary>
	/// Saving the game at any save icon, at points of the story a route saves: each row splits as a save icon is walked
	/// into and as the save menu closes after the save was made. Not in the ASL.
	/// Read 2026-12-20 in the shipped script: walking into a save icon makes PSAVE1, which tests one save icon a frame,
	/// take control and open the save menu, wait until the menu is done (a save or a cancel), fade, put CJ at the save spot
	/// and give control back. Seen with a probe 2026-12-20: the save icon went into the collected list a fifth of a second
	/// before the menu opened; the menu's page went to "save successful" once the save was written and stayed there as the
	/// menu closed, where a cancel closed it from the slot list. The pause menu never shows that page, and a save load
	/// can't happen with the save menu open.
	/// Seen splitting on the running game 2026-12-20, saving at Verdant Bluffs after Cesar Vialpando.
	/// A row can also ask for a condition on the save: after Burning Desire a route saves until the clock is in Home
	/// Invasion's window (RYDER's marker starts it only from 12:00 to 19:59), so that row's "Saved" splits only with the
	/// clock from 11:30 to 19:59. Seen with a probe 2026-12-21: a save moves the clock 6 hours on before "save successful"
	/// shows, so the clock read as the menu closes is the time after the save.
	/// Windows can overlap when missions are played out of the route's order (Los Sepulcros before Home Invasion puts
	/// its save inside Burning Desire's window), so a save goes to the first checked row in whose window it is and whose
	/// "Saved" isn't done yet, and a save that misses a row's clock condition goes on to the next row.
	/// </summary>
	public class Saving : IModule
	{
		const string OtherId = "Other";
		const string SavesId = "Saves";
		const string SweetCounterName = "flag_sweet_mission_counter";
		const string CesarCounterName = "flag_cesar_mission_counter";
		const string CrashCounterName = "flag_crash_mission_counter";
		const string RyderCounterName = "flag_ryder_mission_counter";
		const string FinalCounterName = "flag_la1fin1_mission_counter";
		const string ClockHoursName = "gameClockHours";
		const string ClockMinutesName = "gameClockMinutes";

		/// <summary>One save a route makes, by the part of the story it is made in.</summary>
		sealed class Save
		{
			public string Id { get; }
			public string Label { get; }
			public string Tooltip { get; }
			/// <summary>Whether the story is in the row's window.</summary>
			public Func<WatcherSet, bool> InWindow { get; }
			/// <summary>
			/// The game clock "Saved" needs as the menu closes, in minutes since midnight, from <see cref="ClockFrom"/> up to,
			/// not including, <see cref="ClockTo"/>; null for a row that splits at any time.
			/// </summary>
			public int? ClockFrom { get; }
			public int? ClockTo { get; }

			public string SavingId => Id + "Saving";
			public string SavedId => Id + "Saved";
			public string SavedLabel => ClockFrom == null ? "Saved" : $"Saved between {Time(ClockFrom.Value)} and {Time(ClockTo.Value)}";
			public string SavedTooltip => ClockFrom == null
				? "As the save menu closes after the save was made; a cancelled save doesn't split"
				: $"As the save menu closes after the save was made, with the clock left between {Time(ClockFrom.Value)} and {Time(ClockTo.Value)}; a cancelled save, or one leaving the clock outside those times, doesn't split";

			public Save(string id, string label, string tooltip, Func<WatcherSet, bool> inWindow, int? clockFrom = null, int? clockTo = null)
			{
				Id = id;
				Label = label;
				Tooltip = tooltip;
				InWindow = inWindow;
				ClockFrom = clockFrom;
				ClockTo = clockTo;
			}

			/// <summary>Why a save in the window doesn't split "Saved", for the log, or null when it does.</summary>
			public string SavedUnmet(WatcherSet w)
			{
				if (ClockFrom == null)
					return null;
				int time = w.Get(ClockHoursName).Current * 60 + w.Get(ClockMinutesName).Current;
				if (time >= ClockFrom.Value && time < ClockTo.Value)
					return null;
				return $"saved at {Time(time)}, outside {Time(ClockFrom.Value)} to {Time(ClockTo.Value)}";
			}

			static string Time(int minutes) => $"{minutes / 60:00}:{minutes % 60:00}";
		}

		static readonly Save[] Saves =
		{
			new Save("psave1_afterCesar", "Between Cesar Vialpando and High Stakes, Low-Rider",
				"At any save icon, once Cesar Vialpando is passed, until High Stakes, Low-Rider is.",
				w =>
				{
					// Sweet's counter is 7 from Cesar Vialpando's pass; Cesar's is 1 from High Stakes, Low-Rider's
					return w.Get(SweetCounterName).Current >= 7 && w.Get(CesarCounterName).Current == 0;
				}),
			new Save("psave1_afterBurningDesire", "Between Burning Desire and Home Invasion",
				"At any save icon, once Burning Desire is passed, until Home Invasion is. Saved splits only with the clock left between 11:30 and 20:00, close to when the game lets Home Invasion start (12:00 to 20:00).",
				w =>
				{
					// The C.R.A.S.H. counter is 1 from Burning Desire's pass; Ryder's is 1 from Home Invasion's
					return w.Get(CrashCounterName).Current >= 1 && w.Get(RyderCounterName).Current == 0;
				},
				clockFrom: 11 * 60 + 30, clockTo: 20 * 60),
			new Save("psave1_afterLosSepulcros", "Between Los Sepulcros and Reuniting the Families",
				"At any save icon, once Los Sepulcros is passed, until Reuniting the Families is.",
				w =>
				{
					// Sweet's counter is 9 from Los Sepulcros' pass; the finale's is 1 from Reuniting the Families'
					return w.Get(SweetCounterName).Current >= 9 && w.Get(FinalCounterName).Current == 0;
				}),
		};

		// The menu page showing in the previous tick: -1 for no menu, null when not watched then
		int? shownPage;

		public void AddSettings(SettingsTree tree)
		{
			tree.Add(SavesId, "Saves", true, "Saving the game at a save icon, at points of the story a route saves.", OtherId);
			foreach (Save save in Saves)
			{
				tree.Add(save.Id, save.Label, false, save.Tooltip, SavesId);
				tree.Add(save.SavingId, "Saving", false, "As CJ walks into a save icon, just before the save menu opens", save.Id);
				tree.Add(save.SavedId, save.SavedLabel, true, save.SavedTooltip, save.Id);
			}
		}

		public void AddChecks(SplitEngine engine)
		{
			WatcherSet w = engine.Watchers;
			engine.UseCollectedPickups();
			w.Add("menuActive", GameAddresses.MenuActive, 1);
			w.Add("menuPage", GameAddresses.MenuPage, 1);
			w.AddScmGlobal(SweetCounterName, 452);
			w.AddScmGlobal(CesarCounterName, 457);
			w.AddScmGlobal(CrashCounterName, 456);
			w.AddScmGlobal(RyderCounterName, 453);
			w.AddScmGlobal(FinalCounterName, 458);
			w.Add(ClockHoursName, GameAddresses.GameClockHours, 1);
			w.Add(ClockMinutesName, GameAddresses.GameClockMinutes, 1);

			engine.AddCheck(() =>
			{
				if (!engine.Settings.IsEnabled(SavesId))
				{
					shownPage = null;
					return null;
				}

				// Both read every tick while watched. The page keeps its value once the menu closes, so it counts only
				// while the menu shows.
				int page = w.Get("menuActive").Current != 0 ? w.Get("menuPage").Current : -1;
				int? before = shownPage;
				shownPage = page;

				// Saving: a save icon collected. Saved: the menu closing from "save successful".
				bool saving = false;
				foreach (CollectedPickup pickup in engine.CollectedPickups.New)
					if (pickup.Model == GameAddresses.SavePickupModel)
						saving = true;
				bool saved = before == GameAddresses.MenuPageSaveDone && page == -1;
				if (!saving && !saved)
					return null;

				foreach (Save save in Saves)
				{
					if (!engine.Settings.IsEnabled(save.Id))
						continue;
					// Outside its window nothing is logged: every save in the rest of the game would log a line
					if (!save.InWindow(w))
						continue;
					// This row's save is made: the save belongs to a later row, if any
					if (engine.IsDone(save.SavedId))
						continue;
					if (saving)
						return save.SavingId;
					string unmet = save.SavedUnmet(w);
					if (unmet != null)
					{
						TraceLog.Write($"unmet condition: {unmet}: {save.SavedId}");
						continue;
					}
					return save.SavedId;
				}
				return null;
			});
		}
	}
}
