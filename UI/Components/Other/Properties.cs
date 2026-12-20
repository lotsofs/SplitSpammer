using System;
using System.Linq;

namespace LiveSplit.UI.Components.SplitSpammer
{
	/// <summary>
	/// Buying a property: the safehouses, the hotel suites and the three assets (Wang Cars, Zero's RC shop and the
	/// Verdant Meadows airstrip), each with a split as ACTION is pressed in its pickup, as the purchase cutscene starts and
	/// as it ends. The ASL's region "Properties", which watches a flag per property, with the assets the old script had
	/// (Wang Cars and Verdant Meadows, split on their threads) and other signals. The ASL's flags miss Zero's RC shop
	/// (nothing sets its flag) and split on a save loaded with more properties.
	/// The press: the game adds the pickup to its collected list and takes the price in the same frame (seen with a probe
	/// 2026-12-20, buying Verdant Bluffs). The property script clears the entry as it sees it, which was 16 ms later then.
	/// The cutscene: read 2026-12-20 in the shipped script, every purchase does start_mission 134 ("Buy Properties
	/// Mission", script BUYPRO1) once its loop sees the pickup collected. The safehouses' loop (BUY_PRO) tests one property
	/// a frame, so it can see a press up to 29 frames late; the assets' loops (BUY1 to BUY3) test every 250 ms. BUYPRO1 takes
	/// control away and moves the camera a frame after it starts (31 ms after the press in that probe), shows
	/// "Property bought!" (or "Hotel suite purchased!") for 5 seconds, then gives control back and ends in the same frame
	/// (it ends without giving control back only if the player isn't defined). No save load starts BUYPRO1.
	/// The property is the one whose pickup lies at the collected pickup, or nearest to CJ as BUYPRO1 starts when no press
	/// was seen. Seen splitting on the running game 2026-12-20, buying Verdant Bluffs.
	/// </summary>
	public class Properties : IModule
	{
		const string Script = "buypro1";
		const string PropertiesId = "Properties";

		static readonly (string Id, string Label)[] Groups =
		{
			("Assets", "Assets"),
			("LS", "Los Santos"),
			("Badlands", "Badlands"),
			("SF", "San Fierro"),
			("Desert", "Desert"),
			("LV", "Las Venturas"),
		};

		/// <summary>
		/// Each property by the script's index ($PROPERTY_BUYING_NOW, the same as the leak's): its pickup, from
		/// $X_PROPERTY_TO_BUY and $Y_PROPERTY_TO_BUY in the shipped script (the leak's propertyX and propertyY are the same),
		/// its label and its area group. The index is the property's id in its split ids. Each pickup's zone in the game's info.zon matches the label (read 2026-12-20).
		/// The closest two pickups (Calton Heights and Chinatown) are 207 m apart.
		/// </summary>
		static readonly (float X, float Y, string Label, string Group)[] Property =
		{
			(-1969.27f, 282.47f, "Wang Cars (showroom)", "Assets"), // 0
			(-2243.62f, 133.2f, "Zero's RC shop", "Assets"), // 1
			(426.4972f, 2530.689f, "Verdant Meadows (airstrip)", "Assets"), // 2
			(316.0696f, -1772.569f, "Santa Maria Beach (safehouse)", "LS"), // 3
			(2441.002f, 695.1089f, "Rockshore West (safehouse)", "LV"), // 4
			(-366.1849f, 1166.031f, "Fort Carson (safehouse)", "Desert"), // 5
			(1283.844f, 2528.703f, "Prickle Pine (safehouse)", "LV"), // 6
			(922.3647f, 2011.898f, "Whitewood Estates (safehouse)", "LV"), // 7
			(2236.928f, 162.8057f, "Palomino Creek (safehouse)", "Badlands"), // 8
			(1402.317f, 1901.978f, "Redsands West (safehouse)", "LV"), // 9
			(1687.98f, -2100.643f, "Verdant Bluffs (safehouse)", "LS"), // 10
			(-2106.639f, 900.5537f, "Calton Heights (safehouse)", "SF"), // 11
			(1331.186f, -630.4962f, "Mulholland (safehouse)", "LS"), // 12
			(-2695.745f, 818.4718f, "Paradiso (safehouse)", "SF"), // 13
			(-2456.926f, -131.3292f, "Hashbury (safehouse)", "SF"), // 14
			(892.6662f, -1639.714f, "Verona Beach (safehouse)", "LS"), // 15
			(1969.932f, 1623.243f, "Pirates in Men's Pants (hotel suite)", "LV"), // 16
			(2234.909f, 1285.698f, "The Camel's Toe (hotel suite)", "LV"), // 17
			(-2213.864f, 723.5587f, "Chinatown (safehouse)", "SF"), // 18
			(-1439.014f, -1540.59f, "Whetstone (safehouse)", "Badlands"), // 19
			(-2027.83f, -44.0454f, "Doherty (safehouse)", "SF"), // 20
			(-2419.677f, 334.1621f, "Queens (hotel suite)", "SF"), // 21
			(-2079.097f, -2309.899f, "Angel Pine (safehouse)", "Badlands"), // 22
			(-1534.17f, 2650.3f, "El Quebrados (safehouse)", "Desert"), // 23
			(-1045.775f, 1552.976f, "Tierra Robada (safehouse)", "Desert"), // 24
			(793.5623f, -514.4116f, "Dillimore (safehouse)", "Badlands"), // 25
			(2103.346f, -1288.339f, "Jefferson (safehouse)", "LS"), // 26
			(2370.477f, 2165.474f, "Old Venturas Strip (hotel suite)", "LV"), // 27
			(2220.626f, 1837.348f, "The Clown's Pocket (hotel suite)", "LV"), // 28
			(2819.125f, 2149.372f, "Creek (safehouse)", "LV"), // 29
			(2483.024f, -2001.074f, "Willowfield (safehouse)", "LS"), // 30
			(206.8f, -112.1f, "Blueberry (safehouse)", "Badlands"), // 31
		};

		// The property being bought, from the press (or BUYPRO1's start, if the press wasn't seen) to BUYPRO1's end; -1 for none
		int pending = -1;
		// Whether BUYPRO1 has started for it, and when the press was seen
		bool scriptStarted;
		long pressedMs;

		// A press with no BUYPRO1 start within this time is dropped
		const int MaxPressToStartMs = 5000;
		// How near a collected pickup lies to a property's pickup, and CJ to it when the entry was already cleared, on the map
		const double MaxPickupDistance = 2;
		const double MaxPlayerDistance = 3;

		const string ActionPressedHeaderId = "Properties_ActionPressed";
		const string PurchasedHeaderId = "Properties_Purchased";
		const string CutsceneEndedHeaderId = "Properties_CutsceneEnded";

		static string ActionPressedId(int i) => "buypro1_" + i + "ActionPressed";
		static string PurchasedId(int i) => "buypro1_" + i + "Purchased";
		static string CutsceneEndedId(int i) => "buypro1_" + i + "CutsceneEnded";

		public void AddSettings(SettingsTree tree)
		{
			tree.Add(PropertiesId, "Properties", true, null, "SideMissions");
			// Not in the ASL
			tree.Add(ActionPressedHeaderId, "ACTION pressed", false,
				"As ACTION is pressed in the property's pickup and the price is taken", PropertiesId);
			AddProperties(tree, ActionPressedHeaderId, ActionPressedId);
			tree.Add(PurchasedHeaderId, "Purchased", true,
				"As the purchase cutscene starts, up to about a second after ACTION is pressed", PropertiesId);
			AddProperties(tree, PurchasedHeaderId, PurchasedId);
			// Not in the ASL
			tree.Add(CutsceneEndedHeaderId, "Cutscene end", false,
				"As control comes back, once the purchase text has shown for 5 seconds", PropertiesId);
			AddProperties(tree, CutsceneEndedHeaderId, CutsceneEndedId);
		}

		// The area groups under a header, each with its properties alphabetical, as the ASL lists them
		static void AddProperties(SettingsTree tree, string headerId, Func<int, string> splitId)
		{
			int[] byLabel = Enumerable.Range(0, Property.Length).OrderBy(i => Property[i].Label, StringComparer.Ordinal).ToArray();
			foreach ((string group, string label) in Groups)
			{
				string groupId = headerId + "_" + group;
				tree.Add(groupId, label, true, null, headerId);
				foreach (int i in byLabel)
					if (Property[i].Group == group)
						tree.Add(splitId(i), Property[i].Label, true, null, groupId);
			}
		}

		public void AddChecks(SplitEngine engine)
		{
			WatcherSet w = engine.Watchers;
			engine.OnReset(() => pending = -1);
			engine.UseCollectedPickups();
			// Where CJ is, read only as BUYPRO1 starts, or at a press whose entry was already cleared
			w.AddPlayerPosition();

			engine.AddCheck(() =>
			{
				if (!engine.Settings.IsEnabled(PropertiesId))
				{
					pending = -1;
					return null;
				}

				// The end: BUYPRO1 gone from the script list. A save loaded during the purchase ends it too, and then the
				// engine's hold after a load lets no split through.
				if (pending >= 0 && scriptStarted && !engine.IsRunning(Script))
				{
					int property = pending;
					pending = -1;
					return CutsceneEndedId(property);
				}

				if (pending >= 0 && !scriptStarted && engine.NowMs - pressedMs > MaxPressToStartMs)
				{
					TraceLog.Write($"unmet condition: ACTION was pressed at {Property[pending].Label}, but {Script} didn't start");
					pending = -1;
				}

				// The press, in the tick the game adds the pickup to its collected list. Queued, so the start can follow in
				// the same tick.
				if (pending < 0)
				{
					int pressed = Pressed(engine.CollectedPickups, w);
					if (pressed >= 0)
					{
						pending = pressed;
						scriptStarted = false;
						pressedMs = engine.NowMs;
						engine.TrySplit(ActionPressedId(pressed));
					}
				}

				if (!engine.HasStarted(Script))
					return null;
				if (pending < 0 || scriptStarted)
				{
					// No press seen: the property nearest to CJ, who stands on its pickup
					PositionWatcher position = w.GetPosition("playerPosition");
					if (!position.HasValue)
					{
						TraceLog.Write($"unmet condition: {Script} started, but CJ's position couldn't be read");
						pending = -1;
						return null;
					}
					pending = Nearest(position.Current, out _);
				}
				scriptStarted = true;
				return PurchasedId(pending);
			});
		}

		/// <summary>
		/// The property whose pickup was collected in this tick, or -1: a collected pickup lying at a property's pickup, or,
		/// when the game added one whose entry its script already cleared, the property CJ stands at.
		/// </summary>
		static int Pressed(CollectedPickups pickups, WatcherSet w)
		{
			if (pickups.Count == 0)
				return -1;
			foreach (CollectedPickup pickup in pickups.New)
			{
				if (!pickup.HasPosition)
					continue;
				int i = Nearest(pickup.Position, out double distance);
				if (distance <= MaxPickupDistance)
					return i;
			}
			if (pickups.New.Count >= pickups.Count)
				return -1;
			PositionWatcher position = w.GetPosition("playerPosition");
			if (!position.HasValue)
				return -1;
			int nearest = Nearest(position.Current, out double playerDistance);
			return playerDistance <= MaxPlayerDistance ? nearest : -1;
		}

		/// <summary>The index of the property whose pickup is nearest to the position, on the map (the height left out).</summary>
		static int Nearest(Position position, out double distance)
		{
			int nearest = 0;
			double best = double.MaxValue;
			for (int i = 0; i < Property.Length; i++)
			{
				double dx = Property[i].X - position.X, dy = Property[i].Y - position.Y;
				double d = dx * dx + dy * dy;
				if (d < best)
				{
					best = d;
					nearest = i;
				}
			}
			distance = Math.Sqrt(best);
			return nearest;
		}
	}
}
