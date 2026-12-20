namespace LiveSplit.UI.Components.SplitSpammer
{
	/// <summary>
	/// The 50 oysters: all collected (the rewards given), each total, and each oyster. The ASL's settings for oysters, with
	/// three changes: a total splits the id of that total (the ASL's first oyster splits "2 Oysters"); an oyster is found as
	/// the one nearest to CJ when the total rises by 1, where the ASL finds the pickup records by a signature scan and
	/// watches each; and a save loaded with more oysters splits nothing. The oysters are numbered in the order the script
	/// creates them, as the ASL numbers them; their places are the leak's comments. The total's address comes from the ASL.
	/// </summary>
	public class Oysters : IModule
	{
		const string OystersId = "Oysters";
		const string OysterEachId = "OysterEach";
		const string OysterSpecificId = "OysterSpecific";
		const string oysters_allCollected = "oysters_allCollected";
		const int OysterCount = 50;

		/// <summary>
		/// Each oyster: where the script creates it (CREATE_OYSTER_PICKUP in the leak, 095A create_oyster_at in the shipped
		/// script, the same 50 in the same order, read 2026-12-19) and the leak's comment on where it is. The closest two are
		/// 150 m apart, and a pickup is collected within a few metres, so the nearest one to CJ is the one collected.
		/// </summary>
		static readonly (float X, float Y, string Place)[] Oyster =
		{
			// Los Santos
			(979.0f, -2210.0f, "beside the entrance to the Verdant Bluffs tunnel"),
			(2750.0f, -2584.0f, "beside an Ocean Docks pier"),
			(1279.0f, -806.0f, "inside Madd Dogg's pool"),
			(2945.13f, -2051.93f, "end of the Playa del Seville beach pier"),
			(67.0f, -1018.0f, "under the rail bridge just outside the city"),
			(2327.0f, -2662.0f, "under a flat docks bridge"),
			(2621.0f, -2506.0f, "under another docks bridge"),
			(1249.0f, -2687.0f, "beach beside the airport"),
			(725.0f, -1849.0f, "under the Verona Beach pedestrian bridge"),
			(723.0f, -1586.0f, "under the flood control bridge in Marina"),
			(155.0f, -1975.0f, "south of the lighthouse at Santa Maria Beach"),
			(1968.0f, -1203.0f, "under the park bridge in the pond"),
			// San Fierro
			(-2657.0f, 1564.0f, "landing point of a unique stunt jump under the Gant Bridge"),
			(-1252.0f, 501.0f, "at the bow of the aircraft carrier in Easter Bay"),
			(-1625.0f, 4.0f, "under the stern of the large freighter in the dock"),
			(-1484.0f, 1489.0f, "at the bow of the freighter in the middle of the bay"),
			(-2505.406f, 1543.724f, "under the bow of the Da Nang Thang ship in the bay"),
			(-2727.0f, -469.0f, "in a pool on Missionary Hill behind the Avispa Country Club"),
			(-1266.0f, 966.0f, "under the water-bound support of the Garver Bridge"),
			(-1013.0f, 478.0f, "end of the Easter Bay Airport runway"),
			(-1364.0f, 390.0f, "in an Easter Bay dock"),
			// Las Venturas
			(2578.0f, 2382.0f, "under the diving board at the V-Rock Hotel pool"),
			(2090.0f, 1898.0f, "under a Visage waterfall"),
			(2130.0f, 1152.0f, "in the Come-A-Lot moat"),
			(2013.0f, 1670.0f, "Pirates in Men's Pants, in front of the skull sculpture"),
			(2531.0f, 1569.0f, "in the pool in front of the Pilgrim"),
			// Countryside and desert
			(2998.0f, 2998.0f, "northeast corner of the map"),
			(-832.0f, 925.0f, "Tierra Robada tributary overlooking the bay"),
			(486.0f, -253.0f, "under the two Red County bridges near Blueberry"),
			(-90.0f, -910.0f, "under the bridge connecting Flint County to Red County"),
			(26.43f, -1320.94f, "between the motorway bridges out of Los Santos towards San Fierro"),
			(-207.0f, -1682.0f, "Flint County, where the beach meets the cliffs"),
			(-1672.0f, -1641.0f, "under the large Whetstone bridge"),
			(-1175.0f, -2639.0f, "under the rickety wooden bridge in Flint County"),
			(-1097.0f, -2858.0f, "under a lofty Flint County bridge beside the open sea"),
			(-2889.0f, -1042.0f, "under the bridge from Mount Chiliad to San Fierro"),
			(-659.0f, 874.0f, "in the boat shed at Toreno's Tierra Robada mission point"),
			(-955.0f, 2628.0f, "Tierra Robada, where the Valle Ocultado stunt jump lands"),
			(-1066.0f, 2197.0f, "Tierra Robada, under the wooden bridge near the dam"),
			(40.0f, -531.0f, "under a Red County bridge near Blueberry"),
			(-765.0f, 247.0f, "the Panopticon, just off a beach"),
			(2098.0f, -108.0f, "Fisher's Lagoon, at the end of the pier"),
			(2767.0f, 470.0f, "under the middle of the Frederick Bridge"),
			(-783.0f, 2116.0f, "Sherman Dam, under the western control towers"),
			(-821.0f, 1374.0f, "Tierra Robada, under the metal bridge beside the Las Barrancas motel"),
			(-2110.5f, 2329.72f, "Tierra Robada, in the water beside the lighthouse"),
			(-1538.0f, 1708.0f, "Tierra Robada, hidden from the road by a small roadside wall"),
			(-2685.0f, 2153.0f, "between the Gant Bridge's northernmost support and the cliff"),
			(796.0f, 2939.0f, "Bone County beach near Las Venturas"),
			(2179.0f, 235.0f, "under the Red County bridge near Palomino Creek"),
		};

		static string TotalId(int total) => "oysters_total" + total;

		static string OysterId(int number) => "oysters_oyster" + number;

		static string Capitalised(string place) => char.ToUpperInvariant(place[0]) + place.Substring(1);

		public void AddSettings(SettingsTree tree)
		{
			tree.Add(OystersId, "Oysters", false, null, "Collectibles");
			tree.Add(oysters_allCollected, "All oysters (rewards given)", false,
				"Splits when the game registers all as collected. This check is only done by the game once every 3 seconds.", OystersId);
			tree.Add(OysterEachId, "Total collected", false,
				"Splits when the total collected reaches this number, as it is shown on screen upon collection or in the stats.", OystersId);
			tree.Add(OysterSpecificId, "Specific oysters", false,
				"Splits when a specific collectible of this kind is collected. For reference, see ehgames.com/gta/maplist", OystersId);
			for (int total = 1; total <= OysterCount; total++)
				tree.Add(TotalId(total), total == 1 ? "1 oyster" : total + " oysters", false, null, OysterEachId);
			for (int number = 1; number <= OysterCount; number++)
				tree.Add(OysterId(number), $"Oyster {number}: {Capitalised(Oyster[number - 1].Place)}", false, null, OysterSpecificId);
		}

		public void AddChecks(SplitEngine engine)
		{
			WatcherSet w = engine.Watchers;
			// 1 once all 50 are collected and the game has given the rewards, which it checks periodically
			w.AddScmGlobal("returned_oysters_flag", 1516);
			w.Add("oystersCollected", GameAddresses.OystersCollected, 1);
			// Not in the ASL: where CJ is, read only in the tick an oyster is collected
			w.AddPlayerPosition();

			engine.AddCheck(() =>
			{
				// Not the ASL, which reads them with oysters off: nothing else reads these, and TrySplit would drop the splits
				if (!engine.Settings.IsEnabled(OystersId))
					return null;

				IntWatcher total = w.Get("oystersCollected");
				IntWatcher rewards = w.Get("returned_oysters_flag");
				// Collecting an oyster adds 1; a save loaded with more oysters adds them all at once
				if (total.Changed && total.Current > total.Old + 1)
				{
					TraceLog.Write($"unmet condition: the oyster total rose by more than 1 ({total.Old} -> {total.Current}), as when a save loads");
					return null;
				}

				if (rewards.Changed && rewards.Old == 0 && rewards.Current == 1)
					engine.TrySplit(oysters_allCollected);

				if (total.Old >= OysterCount || !total.Changed || total.Current != total.Old + 1)
					return null;

				// The oyster, then its total, as the tags do
				if (engine.Settings.IsEnabled(OysterSpecificId))
				{
					PositionWatcher position = w.GetPosition("playerPosition");
					if (position.HasValue)
						engine.TrySplit(OysterId(Nearest(position.Current) + 1));
					else
						TraceLog.Write("unmet condition: an oyster was collected, but CJ's position couldn't be read");
				}
				engine.TrySplit(TotalId(total.Current));
				return null;
			});
		}

		/// <summary>The index of the oyster nearest to the position, on the map (the height left out).</summary>
		static int Nearest(Position position)
		{
			int nearest = 0;
			double best = double.MaxValue;
			for (int i = 0; i < Oyster.Length; i++)
			{
				double dx = Oyster[i].X - position.X, dy = Oyster[i].Y - position.Y;
				double distance = dx * dx + dy * dy;
				if (distance < best)
				{
					best = distance;
					nearest = i;
				}
			}
			return nearest;
		}
	}
}
