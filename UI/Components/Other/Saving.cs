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
	/// </summary>
	public class Saving : IModule
	{
		const string OtherId = "Other";
		const string SavesId = "Saves";
		const string SweetCounterName = "flag_sweet_mission_counter";
		const string CesarCounterName = "flag_cesar_mission_counter";

		/// <summary>One save a route makes, by the part of the story it is made in.</summary>
		sealed class Save
		{
			public string Id { get; }
			public string Label { get; }
			public string Tooltip { get; }
			/// <summary>Null when the story is in the row's window, or what is wrong.</summary>
			public Func<WatcherSet, string> OutOfWindow { get; }

			public string SavingId => Id + "Saving";
			public string SavedId => Id + "Saved";

			public Save(string id, string label, string tooltip, Func<WatcherSet, string> outOfWindow)
			{
				Id = id;
				Label = label;
				Tooltip = tooltip;
				OutOfWindow = outOfWindow;
			}
		}

		static readonly Save[] Saves =
		{
			new Save("psave1_afterCesar", "Between Cesar Vialpando and High Stakes, Low-Rider",
				"At any save icon, once Cesar Vialpando is passed, until High Stakes, Low-Rider is.",
				w =>
				{
					// Sweet's counter is 7 from Cesar Vialpando's pass; Cesar's is 1 from High Stakes, Low-Rider's
					int sweet = w.Get(SweetCounterName).Current;
					if (sweet < 7)
						return $"Cesar Vialpando isn't passed ({SweetCounterName} {sweet})";
					int cesar = w.Get(CesarCounterName).Current;
					if (cesar != 0)
						return $"High Stakes, Low-Rider is passed ({CesarCounterName} {cesar})";
					return null;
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
				tree.Add(save.SavedId, "Saved", true, "As the save menu closes after the save was made; a cancelled save doesn't split", save.Id);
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
					string id = saving ? save.SavingId : save.SavedId;
					string outOfWindow = save.OutOfWindow(w);
					if (outOfWindow != null)
					{
						TraceLog.Write($"unmet condition: {id}: {outOfWindow}");
						continue;
					}
					return id;
				}
				return null;
			});
		}
	}
}
