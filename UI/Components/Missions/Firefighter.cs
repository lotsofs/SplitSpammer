namespace LiveSplit.UI.Components.SplitSpammer
{
	/// <summary>
	/// Firefighter (firetru), the fire truck side mission: the first start, every fire extinguished, every level and the
	/// pass (level 12 finished). The ASL's region "Firefighter" under "Vehicle submissions".
	/// </summary>
	public class Firefighter : IModule
	{
		const string Thread = "firetru";
		const string firetru = "firetru";
		const string firetru_started = "firetru_started";
		const string firetru_startedInNortheastLosSantos = "firetru_startedInNortheastLosSantos";
		const string firetru_fireTruckEntered = "firetru_fireTruckEntered";
		const string firetru_fireTruckEnteredOffMission = "firetru_fireTruckEnteredOffMission";
		const string firetru_fireTruckEnteredInNortheastLosSantos = "firetru_fireTruckEnteredInNortheastLosSantos";
		const string firetru_fireTruckEnteredBeforeRyderPassed = "firetru_fireTruckEnteredBeforeRyderPassed";
		const string firetru_fireTruckArrivedInChc4a = "firetru_fireTruckArrivedInChc4a";
		const string firetru_fireTruckArrivedInChc4aOffMission = "firetru_fireTruckArrivedInChc4aOffMission";
		const string firetru_fireTruckArrivedInChc4aBeforeRyderPassed = "firetru_fireTruckArrivedInChc4aBeforeRyderPassed";
		const string firetru_carDestroyedInChc4a = "firetru_carDestroyedInChc4a";
		const string firetru_carDestroyedInChc4aOffMission = "firetru_carDestroyedInChc4aOffMission";
		const string firetru_carDestroyedInChc4aBeforeRyderPassed = "firetru_carDestroyedInChc4aBeforeRyderPassed";
		const string firetru_levels = "firetru_levels";
		const string firetru_enforceSplitOrder = "firetru_enforceSplitOrder";
		const string firetru_fires = "firetru_fires";
		const string firetru_passed = "firetru_passed";
		const int Levels = 12;
		// Level n has n fires: 1 + 2 + ... + 12
		const int Fires = 78;
		// FIRETRUK, the only fire truck that starts the mission (the game's script, R3_1138); not the ladder truck (544)
		const int FireTruckModel = 407;
		// Ryder is passed when the intro chain's counter reaches this
		const int RyderPassed = 2;

		// Zone CHC4A and north of it, at any height. The zone, from the game's zone array (2026-11-19), is x 2747..2959,
		// y -1120..-945; its neighbours, from the zones crossed on the runs: East Beach (EBE1) south, CHC4B west, and north
		// the strip no district covers (zone LA) up to Red County (zone RED) at y -768. The box goes on north to y -600:
		// the user started the mission in a Firetruck at (2859, -717), in Red County, read from the game 2026-12-12.
		static readonly Box Chc4aArea = Box.Between(2747, -1120, 2959, -600);
		const string Chc4aDescription = "the CHC4A area: Las Colinas zone CHC4A, the eastern end of Las Colinas, and north of it into Red County (x 2747 to 2959, y -1120 to -600)";
		// For "Car destroyed in the CHC4A area" only, the area goes as far past the zone south as north (345 units), into
		// East Beach, to y -1465, as the user asked: on 2026-12-19 a car blown up from just south of the zone didn't split,
		// with CJ read at (2887, -1123) soon after. The arrival and the other options keep the zone's southern edge.
		static readonly Box CarDestroyedArea = Box.Between(2747, -1465, 2959, -600);
		const string CarDestroyedDescription = "the CHC4A area, which for this split also takes in part of East Beach south of it (x 2747 to 2959, y -1465 to -600)";
		const string Chc4aTooltip = "Only in " + Chc4aDescription + ".";
		const string Chc4aLabel = "...in the CHC4A area";
		const string HeldBackTooltip = " Otherwise it doesn't split, and a later one still can.";
		const string OffMissionLabel = "...while not on a mission";
		const string OffMissionTooltip = "Only while no mission is running." + HeldBackTooltip;
		const string BeforeRyderLabel = "...before passing Ryder";
		const string BeforeRyderTooltip = "Only until Ryder is passed.";

		// Whether CJ is in the CHC4A area; when he isn't, logs where he was as the event happened, so a held-back split
		// shows how far out he was
		static bool InChc4aArea(WatcherSet w, string when) => InChc4aArea(w, when, Chc4aArea);

		static bool InChc4aArea(WatcherSet w, string when, Box area)
		{
			PositionWatcher position = w.GetPosition("playerPosition");
			if (position.IsIn(area))
				return true;
			TraceLog.Write($"unmet condition: outside the CHC4A area when {when}: CJ at " + (position.HasValue ? position.Current.ToString() : "no position"));
			return false;
		}

		static string HeldBack(string id, string reason)
		{
			TraceLog.Write($"split held back ({reason}): {id}");
			return null;
		}

		// The options the Firetruck splits share, tested in the tick the event happens: each watcher is read only then, and
		// only with its option on, so the shared intro chain counter is read as Ryder's and Big Smoke's checks read it at any
		// other time. The reason it is held back, or null; an unmet condition is logged with the value behind it, as the CHC4A
		// area's is.
		/// <param name="log">False for an event too common to log when an option holds it back (a car destroyed)</param>
		static string HeldBackByOptions(SettingsSnapshot settings, WatcherSet w, string offMissionId, string beforeRyderId, bool log = true)
		{
			if (settings.IsEnabled(offMissionId))
			{
				int onMission = w.Get("flag_player_on_mission").Current;
				if (onMission != 0)
				{
					if (log)
						TraceLog.Write($"unmet condition: on a mission ($ONMISSION is {onMission})");
					return "on a mission";
				}
			}
			if (settings.IsEnabled(beforeRyderId))
			{
				int introChain = w.Get("flag_intro_mission_counter").Current;
				if (introChain >= RyderPassed)
				{
					if (log)
						TraceLog.Write($"unmet condition: Ryder passed (the intro chain counter is {introChain}, {RyderPassed} once Ryder is passed)");
					return "Ryder passed";
				}
			}
			return null;
		}

		static string LevelHeaderId(int level) => "firetru_level" + level;
		static string LevelId(int level) => "firetru_level" + level + "Completed";
		static string FireId(int fire) => "firetru_fire" + fire + "Extinguished";
		// The nth car (or car with its occupants) put out in a level, in the order they go out
		static string CarId(int level, int n) => "firetru_level" + level + "Car" + n + "Extinguished";
		static string CarOccupantsId(int level, int n) => "firetru_level" + level + "Car" + n + "OccupantsExtinguished";

		// The fires of a level, read 2026-11-19 in the leak (firetruck.sc) and the decompiled FIRETRU, not yet seen live.
		// Level L uses the first L fires of a fixed order: car 1, its driver and two passengers, then car 2 and its three,
		// then car 3 and its three. Each car has a flag that is 0 while it burns and 10 once it is out, each person one that
		// is 0 while in the car, 1 burning and 2 once out; the people only get out, and catch fire, once their car is out.
		// When a level's last fire goes out, the script raises the level and sets every flag to 0 in the same frame, so the
		// last car never shows as done: the level rising stands for it. At a mission start the flags keep what the previous
		// mission left there for a frame, before the script sets them to 0.
		const int CarFlagOut = 10;
		const int PersonFlagOut = 2;
		const int CarsPerLevelMax = 3;
		const int PeoplePerCar = 3;
		static string CarFlag(int car) => "onfire_car_" + car + "_flag";
		static string PersonFlag(int person) => "onfire_ped_" + person + "_flag";

		static int CarsInLevel(int level) => (level + 3) / 4;

		// Per attempt and level: whether counting is armed (every flag seen at 0), and how many cars and cars with their
		// occupants have been split
		bool attemptSeen;
		int countedLevel;
		bool armed;
		int carsSplit;
		int carOccupantsSplit;
		// With the order enforced: the highest place in the level's settings order split or skipped so far (car N is
		// 2N - 1, its occupants 2N)
		int orderPosition;

		public void AddSettings(SettingsTree tree)
		{
			// The group for every vehicle submission; whichever of them comes first in Modules.All adds it
			tree.Add("VehicleSubmissions", "Vehicle submissions", true, null, "SideMissions");
			tree.Add(firetru, "Firefighter", true, null, "VehicleSubmissions");
			// In the order they come in a run: a car blown up for the fire, getting in, driving to the area, the start
			tree.Add(firetru_carDestroyedInChc4a, "Car destroyed in the CHC4A area", false,
				"When a vehicle CJ destroys blows up while he is in " + CarDestroyedDescription + ". Any car, bike or other road vehicle, counted by the game's stat of road vehicles destroyed.",
				firetru);
			tree.Add(firetru_carDestroyedInChc4aOffMission, OffMissionLabel, false, OffMissionTooltip, firetru_carDestroyedInChc4a);
			tree.Add(firetru_carDestroyedInChc4aBeforeRyderPassed, BeforeRyderLabel, false, BeforeRyderTooltip, firetru_carDestroyedInChc4a);
			tree.Add(firetru_fireTruckEntered, "Firetruck entered", false, "When CJ gets into a Firetruck, the truck that starts the mission", firetru);
			tree.Add(firetru_fireTruckEnteredOffMission, OffMissionLabel, false, OffMissionTooltip, firetru_fireTruckEntered);
			// The id still says Northeast Los Santos, from when the area was wider, so saved layouts keep the choice
			tree.Add(firetru_fireTruckEnteredInNortheastLosSantos, Chc4aLabel, false, Chc4aTooltip + HeldBackTooltip, firetru_fireTruckEntered);
			tree.Add(firetru_fireTruckEnteredBeforeRyderPassed, BeforeRyderLabel, false, BeforeRyderTooltip, firetru_fireTruckEntered);
			tree.Add(firetru_fireTruckArrivedInChc4a, "Arriving in the CHC4A area in a Firetruck", false,
				"When CJ, in a Firetruck, enters " + Chc4aDescription + ". Getting into one inside the area counts too, in the same moment as \"Firetruck entered\".",
				firetru);
			tree.Add(firetru_fireTruckArrivedInChc4aOffMission, OffMissionLabel, false, OffMissionTooltip, firetru_fireTruckArrivedInChc4a);
			tree.Add(firetru_fireTruckArrivedInChc4aBeforeRyderPassed, BeforeRyderLabel, false, BeforeRyderTooltip, firetru_fireTruckArrivedInChc4a);
			tree.Add(firetru_started, "Mission started for the first time", false, null, firetru);
			tree.Add(firetru_startedInNortheastLosSantos, Chc4aLabel, false,
				Chc4aTooltip + " A start elsewhere doesn't split, and a later start there still can.", firetru_started);
			tree.Add(firetru_levels, "Levels", false, null, firetru);
			const string orderTooltip = "Counted in the order they are put out. A car with nobody in it has its occupants extinguished as soon as it is.";
			for (int level = 1; level <= Levels; level++)
			{
				string header = LevelHeaderId(level);
				tree.Add(header, "Level " + level, false, null, firetru_levels);
				int cars = CarsInLevel(level);
				for (int n = 1; n <= cars; n++)
				{
					tree.Add(CarId(level, n), n == 1 ? "1 car extinguished" : n + " cars extinguished", false, orderTooltip, header);
					tree.Add(CarOccupantsId(level, n), n == 1 ? "1 car's occupants extinguished" : n + " cars' occupants extinguished", false, orderTooltip, header);
				}
				tree.Add(LevelId(level), "Level completed", true, null, header);
			}
			tree.Add(firetru_enforceSplitOrder, "Enforce splitting order", false,
				"Within a level, keep the splits in the order above: when one comes before an earlier one that hasn't split yet " +
				"(the second car put out before the first car's occupants), the earlier one is skipped (LiveSplit's skip split, " +
				"the segment left without a time) and doesn't split later. Not the fires or the pass.",
				firetru_levels);
			tree.Add(firetru_fires, "Fires extinguished", false, null, firetru);
			// The ASL's labels: the total so far, and which fire of which level it is
			tree.Add(FireId(1), "1 fire extinguished (level 1 fire 1)", false, null, firetru_fires);
			int levelFire = 0;
			int fireLevel = 2;
			for (int fire = 2; fire <= Fires; fire++)
			{
				levelFire++;
				tree.Add(FireId(fire), fire + " fires extinguished (level " + fireLevel + " fire " + levelFire + ")", false, null, firetru_fires);
				if (levelFire >= fireLevel)
				{
					fireLevel++;
					levelFire = 0;
				}
			}
			tree.Add(firetru_passed, "Mission passed", false, null, firetru);
		}

		public void AddChecks(SplitEngine engine)
		{
			WatcherSet w = engine.Watchers;
			// Set to 0 as the mission starts (a frame after its script name appears), 1 more for every fire put out, over
			// all levels of the attempt
			w.AddScmGlobal("db_fires_extinguished", 8214);
			// Set to 1 as the mission starts, 1 more when a level's fires are all out; 13 once level 12 is finished
			w.AddScmGlobal("db_firetruck_level", 8213);
			// 0 until the mission is passed. Finishing level 12 the first time sets it to 1, and the cleanup sets it to 2 and
			// ends the script, with no wait in between, so the script reads as if the level going to 13, this going to 2 and
			// the thread ending come in one tick (2026-11-18). On the running game (2026-11-19) this and the thread's end came
			// a tick after the level; the check below handles both.
			w.AddScmGlobal("done_firetruck_progress", 1489);
			// Not in the ASL: each car's and person's fire (see CarFlag)
			for (int car = 1; car <= CarsPerLevelMax; car++)
				w.AddScmMissionLocal(CarFlag(car), 91 + car);
			for (int person = 1; person <= CarsPerLevelMax * PeoplePerCar; person++)
				w.AddScmMissionLocal(PersonFlag(person), 94 + person);

			// Not in the ASL: where CJ is, what he drives, whether a mission runs ($ONMISSION, 0 off a mission, seen
			// 2026-11-19) and the intro chain (2 once Ryder is passed)
			w.AddPlayerPosition();
			w.AddVehicleModel();
			w.AddScmGlobal("flag_player_on_mission", 409);
			w.AddScmGlobal("flag_intro_mission_counter", 448);
			// Not in the ASL: the stat of road vehicles the player destroyed (stat 122). Seen 2026-12-11: 1 more for each car CJ
			// blew up, by shooting it or ramming it, and for none he didn't
			w.Add("roadVehiclesDestroyed", GameAddresses.RoadVehiclesDestroyed);

			// The ASL's "Mission Started for the first time": once per reset, like every split. Not the ASL: optionally only
			// in the CHC4A area, the position read only then; where CJ was is logged before the engine's "held back" line
			engine.RegisterThread(Thread, firetru_started, () =>
				!engine.Settings.IsEnabled(firetru_startedInNortheastLosSantos)
				|| InChc4aArea(w, "the mission started"));

			// Not in the ASL: getting into a Firetruck, whatever mission runs. Nothing is read while the setting is off, and
			// each option's watcher only in the tick CJ gets in, with that option on (HeldBackByOptions).
			engine.AddCheck(() =>
			{
				SettingsSnapshot settings = engine.Settings;
				if (!settings.IsEnabled(firetru_fireTruckEntered))
					return null;
				IntWatcher vehicle = w.Get("vehicleModel");
				if (!vehicle.Changed || vehicle.Current != FireTruckModel)
					return null;
				string reason = HeldBackByOptions(settings, w, firetru_fireTruckEnteredOffMission, firetru_fireTruckEnteredBeforeRyderPassed);
				if (reason == null && settings.IsEnabled(firetru_fireTruckEnteredInNortheastLosSantos) && !InChc4aArea(w, "the Firetruck was entered"))
					reason = "not in the CHC4A area";
				return reason == null ? firetru_fireTruckEntered : HeldBack(firetru_fireTruckEntered, reason);
			});

			// Not in the ASL: CJ in a Firetruck coming into the CHC4A area, by driving in or by getting in there, after "Firetruck
			// entered" so both come in that order when he gets in inside. While the setting is on, both watchers are read every
			// tick, so the position's previous read is the last tick's.
			engine.AddCheck(() =>
			{
				SettingsSnapshot settings = engine.Settings;
				if (!settings.IsEnabled(firetru_fireTruckArrivedInChc4a))
					return null;
				IntWatcher vehicle = w.Get("vehicleModel");
				PositionWatcher position = w.GetPosition("playerPosition");
				if (vehicle.Current != FireTruckModel || !(position.Entered(Chc4aArea) || (vehicle.Changed && position.IsIn(Chc4aArea))))
					return null;
				string reason = HeldBackByOptions(settings, w, firetru_fireTruckArrivedInChc4aOffMission, firetru_fireTruckArrivedInChc4aBeforeRyderPassed);
				return reason == null ? firetru_fireTruckArrivedInChc4a : HeldBack(firetru_fireTruckArrivedInChc4a, reason);
			});

			// Not in the ASL: a vehicle CJ destroys blowing up while he is in the CHC4A area. Nothing is read while the setting is
			// off; the options' watchers and the position only in the tick the count rises. The options come first and hold it
			// back without a line, since cars blow up all the time on missions and after Ryder; one outside the area is logged.
			// It has an area of its own, reaching further south (CarDestroyedArea). A save loaded with a higher count
			// raises it too, so a save point in the area would split; none is known there.
			engine.AddCheck(() =>
			{
				SettingsSnapshot settings = engine.Settings;
				if (!settings.IsEnabled(firetru_carDestroyedInChc4a))
					return null;
				IntWatcher destroyed = w.Get("roadVehiclesDestroyed");
				if (!destroyed.Changed || destroyed.Current < destroyed.Old)
					return null;
				if (HeldBackByOptions(settings, w, firetru_carDestroyedInChc4aOffMission, firetru_carDestroyedInChc4aBeforeRyderPassed, log: false) != null)
					return null;
				return InChc4aArea(w, "a car was destroyed", CarDestroyedArea) ? firetru_carDestroyedInChc4a : null;
			});

			// The ASL's order of reads
			engine.AddCheck(() =>
			{
				if (engine.LastStartedMission != Thread)
				{
					attemptSeen = false;
					return null;
				}
				if (!attemptSeen)
				{
					// A new attempt: the flags may still hold another mission's values
					attemptSeen = true;
					countedLevel = 0;
				}
				// Fire, level, pass: the order the mission does them in
				IntWatcher fires = w.Get("db_fires_extinguished");
				if (fires.Changed)
				{
					// Every fire, in case two go out in one tick
					for (int fire = fires.Old + 1; fire <= fires.Current; fire++)
						engine.TrySplit(FireId(fire));
				}
				IntWatcher level = w.Get("db_firetruck_level");
				if (level.Changed && level.Old > 0 && level.Current > level.Old)
				{
					// Not the ASL: whatever cars of the finished level weren't seen done went out with its last fire
					if (armed && countedLevel == level.Old)
						SplitCars(engine, level.Old, CarsInLevel(level.Old), CarsInLevel(level.Old));
					// The ASL returns here and reads the pass on the next tick. As the script reads, finishing level 12 can end
					// the script in the same tick, and then the engine would have cleared the last started mission by the next and
					// the pass would never split. So the pass is read on in this tick too (on the running game it came a tick
					// later, with the thread's end, and split then); the timer gets it a tick after the level either way.
					engine.TrySplit(LevelId(level.Old));
				}
				CountCars(engine, w, level.Current);
				IntWatcher passed = w.Get("done_firetruck_progress");
				if (passed.Changed && passed.Current == 2)
					return firetru_passed;
				return null;
			});
		}

		// Not in the ASL: the cars of this level that are out, and those whose occupants are out too, in the order they go
		void CountCars(SplitEngine engine, WatcherSet w, int level)
		{
			if (level < 1 || level > Levels)
				return;
			if (level != countedLevel)
			{
				countedLevel = level;
				armed = false;
				carsSplit = 0;
				carOccupantsSplit = 0;
				orderPosition = 0;
			}
			int cars = CarsInLevel(level);
			int carsOut = 0;
			int carOccupantsOut = 0;
			bool allZero = true;
			for (int car = 1; car <= cars; car++)
			{
				int carFlag = w.Get(CarFlag(car)).Current;
				allZero &= carFlag == 0;
				bool occupantsOut = true;
				for (int seat = 1; seat <= PeoplePerCar; seat++)
				{
					// Fire number (car - 1) * 4 + 1 is the car, the next three its people; level L has fires 1 to L
					if ((car - 1) * 4 + 1 + seat > level)
						break;
					int personFlag = w.Get(PersonFlag((car - 1) * PeoplePerCar + seat)).Current;
					allZero &= personFlag == 0;
					occupantsOut &= personFlag == PersonFlagOut;
				}
				if (carFlag == CarFlagOut)
				{
					carsOut++;
					if (occupantsOut)
						carOccupantsOut++;
				}
			}
			if (!armed)
			{
				// The script sets every flag to 0 as a level starts and no fire goes out within a frame, so a level is only
				// counted once it has been seen at 0: this skips the values another mission left at a start
				armed = allZero;
				return;
			}
			SplitCars(engine, level, carsOut, carOccupantsOut);
		}

		void SplitCars(SplitEngine engine, int level, int carsOut, int carOccupantsOut)
		{
			if (!engine.Settings.IsEnabled(firetru_enforceSplitOrder))
			{
				for (int n = carsSplit + 1; n <= carsOut; n++)
					engine.TrySplit(CarId(level, n));
				carsSplit = System.Math.Max(carsSplit, carsOut);
				for (int n = carOccupantsSplit + 1; n <= carOccupantsOut; n++)
					engine.TrySplit(CarOccupantsId(level, n));
				carOccupantsSplit = System.Math.Max(carOccupantsSplit, carOccupantsOut);
				return;
			}

			// The settings' order: car N at 2N - 1, its occupants at 2N. This tick's new ones go in that order; each first
			// skips the places before it that haven't come, and one at or before the highest place so far was skipped then.
			// The level completed comes after all of them, with the level's rise, so it never skips anything.
			var places = new System.Collections.Generic.List<int>();
			for (int n = carsSplit + 1; n <= carsOut; n++)
				places.Add(2 * n - 1);
			for (int n = carOccupantsSplit + 1; n <= carOccupantsOut; n++)
				places.Add(2 * n);
			carsSplit = System.Math.Max(carsSplit, carsOut);
			carOccupantsSplit = System.Math.Max(carOccupantsSplit, carOccupantsOut);
			places.Sort();
			foreach (int place in places)
			{
				if (place <= orderPosition)
					continue;
				for (int skipped = orderPosition + 1; skipped < place; skipped++)
					engine.TrySkip(OrderId(level, skipped));
				engine.TrySplit(OrderId(level, place));
				orderPosition = place;
			}
		}

		static string OrderId(int level, int place) => place % 2 == 1 ? CarId(level, (place + 1) / 2) : CarOccupantsId(level, place / 2);
	}
}
