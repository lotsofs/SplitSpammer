namespace LiveSplit.UI.Components.SplitSpammer
{
	/// <summary>
	/// Just Business (drugs1), the last mission of the Big Smoke chain: the drive downtown, the shootouts inside and outside
	/// the atrium with Smoke, and the chase on the back of his bike through the storm drains. The ASL's region "Just Business",
	/// with "Arrival at the atrium building" renamed "Arrived at the atrium building" for when it splits. Read 2026-12-21 in the leak's
	/// SMOKE4 block (the game's thread is drugs1) and the shipped DRUGS1, which agree: the locals are as the ASL's comments
	/// name them, and the script zeroes them, and $6898, after the intro cutscene, not as it starts. Not the ASL, at the
	/// user's request for their route: after the pass, an NRG-500 and the grenades in EBE1 (East Beach), and leaving EBE1
	/// and EBE2B. Not yet seen on the running game.
	/// </summary>
	public class JustBusiness : IModule
	{
		static readonly StoryMission Mission = new StoryMission("drugs1", "Just Business", "drugs1", "LS_Smoke");

		const string drugs1_introEnded = "drugs1_introEnded";
		const string drugs1_atriumArrived = "drugs1_atriumArrived";
		const string drugs1_insideShootoutStarted = "drugs1_insideShootoutStarted";
		const string drugs1_smokeMovedToStairs = "drugs1_smokeMovedToStairs";
		const string drugs1_smokeMovedPastStairs = "drugs1_smokeMovedPastStairs";
		const string drugs1_smokeMovedToExit = "drugs1_smokeMovedToExit";
		const string drugs1_insideShootoutEnded = "drugs1_insideShootoutEnded";
		const string drugs1_outsideShootoutStarted = "drugs1_outsideShootoutStarted";
		const string drugs1_outsideShootoutEnded = "drugs1_outsideShootoutEnded";
		const string drugs1_bikeCutsceneStarted = "drugs1_bikeCutsceneStarted";
		const string drugs1_chaseStarted = "drugs1_chaseStarted";
		const string drugs1_sewerEntering = "drugs1_sewerEntering";
		const string drugs1_nrgMounted = "drugs1_nrgMounted";
		const string drugs1_grenadesPickedUp = "drugs1_grenadesPickedUp";
		const string drugs1_eastBeachZonesLeft = "drugs1_eastBeachZonesLeft";

		// The NRG-500's model, from data\vehicles.ide
		const int NrgModel = 522;
		// The grenade's model, from data\default.ide and weapon.dat; a weapon pickup has its weapon's model
		const int GrenadeModel = 342;
		// The East Beach zones the route leaves after the pass; the NRG-500 and the grenades count only in the first
		const string Ebe1 = "EBE1";
		const string Ebe2b = "EBE2B";

		public void AddSettings(SettingsTree tree)
		{
			Mission.AddBasicSettings(tree);
			tree.Add(drugs1_introEnded, "Intro cinematic ended", false, "As the screen fades in with CJ in Smoke's car", Mission.Id);
			// The ASL's "Arrival at the atrium building"
			tree.Add(drugs1_atriumArrived, "Arrived at the atrium building", false,
				"Once the screen has faded at the atrium, before the scene inside fades in", Mission.Id);
			tree.Add(drugs1_insideShootoutStarted, "Shootout inside atrium start", false, "As control comes back", Mission.Id);
			tree.Add(drugs1_smokeMovedToStairs, "Smoke moved towards the stairs", false, null, Mission.Id);
			tree.Add(drugs1_smokeMovedPastStairs, "Smoke moved past the stairs", false, null, Mission.Id);
			tree.Add(drugs1_smokeMovedToExit, "Smoke moved towards the exit", false, null, Mission.Id);
			tree.Add(drugs1_insideShootoutEnded, "Shootout inside atrium over", false, "As Smoke runs for the exit", Mission.Id);
			tree.Add(drugs1_outsideShootoutStarted, "Shootout outside atrium start", false, "As the screen fades in outside", Mission.Id);
			tree.Add(drugs1_outsideShootoutEnded, "Shootout outside atrium over", false, null, Mission.Id);
			tree.Add(drugs1_bikeCutsceneStarted, "Start of cutscene before chase sequence", false, null, Mission.Id);
			tree.Add(drugs1_chaseStarted, "End of cutscene before chase sequence", false, "As control comes back on the bike", Mission.Id);
			tree.Add(drugs1_sewerEntering, "Smoke starts driving into the sewer", false, null, Mission.Id);
			Mission.AddPassedSetting(tree);
			// Not the ASL: after the pass, for the user's route
			tree.Add(drugs1_nrgMounted, "Got on an NRG-500 after passing", false,
				"In EBE1 (East Beach), until Reuniting the Families is passed", Mission.Id);
			tree.Add(drugs1_grenadesPickedUp, "Grenades picked up after passing", false,
				"In EBE1 (East Beach), until Reuniting the Families is passed", Mission.Id);
			tree.Add(drugs1_eastBeachZonesLeft, "Left EBE1 and EBE2B after passing", false,
				"As CJ goes from either zone (East Beach) into any other; moving between the two doesn't split. Until Reuniting the Families is passed.",
				Mission.Id);
		}

		public void AddChecks(SplitEngine engine)
		{
			WatcherSet w = engine.Watchers;
			Mission.Register(engine);

			// The Big Smoke chain's counter: 3 once Wrong Side of the Tracks is passed, 4 once Just Business is
			w.AddScmGlobal("flag_smoke_mission_counter", 454);
			// The stage: 1 in the first frame after the intro, with CJ in Smoke's car and the screen fading in (100 while CJ is
			// out of the car, 1 again as he gets back in), 2 and 8 once the 2 s fade at the atrium has finished, a second
			// before the scene inside fades in, 10 and 11 as control comes back for the shootout, 12 once the gunmen outside
			// are dealt with, 13 and 14 in one frame as the scene of getting on the bike starts, 15 to 19 through that scene,
			// 20 as control comes back on the bike
			w.AddScmMissionLocal("smoke_s4flag", 90);
			// A global: Smoke's moves through the shootout. 1 with stage 11, then 2 to 5 as each of his scripted sequences ends
			// and the next starts, 6 as he runs for the exit, 7 in the frame the screen fades in outside after the warp
			// (setting 6 again first), 8 and 9 as he moves on outside
			w.AddScmGlobal("smokeshoot_s4flag", 6898);
			// 1 at a fixed point in the chase recordings, where the storm drain section starts; 2 and 3 later on
			w.AddScmMissionLocal("firstchase_s4flag", 243);

			// The ASL's order of reads and early returns
			engine.AddCheck(() =>
			{
				if (!Mission.InProgress(engine, "flag_smoke_mission_counter", 3, 4))
					return null;

				IntWatcher stage = w.Get("smoke_s4flag");
				if (stage.Changed)
				{
					switch (stage.Current)
					{
						case 1: return drugs1_introEnded;
						case 8: return drugs1_atriumArrived;
						case 11: return drugs1_insideShootoutStarted;
						case 12: return drugs1_outsideShootoutEnded;
						case 14: return drugs1_bikeCutsceneStarted;
						case 20: return drugs1_chaseStarted;
					}
				}

				IntWatcher atrium = w.Get("smokeshoot_s4flag");
				if (atrium.Changed)
				{
					switch (atrium.Current)
					{
						case 3: return drugs1_smokeMovedToStairs;
						case 4: return drugs1_smokeMovedPastStairs;
						case 5: return drugs1_smokeMovedToExit;
						case 6: return drugs1_insideShootoutEnded;
						case 7: return drugs1_outsideShootoutStarted;
					}
				}

				IntWatcher chase = w.Get("firstchase_s4flag");
				if (chase.Changed && chase.Current == 1)
					return drugs1_sewerEntering;
				return null;
			});

			// Not the ASL: after the pass, while Just Business is passed and Reuniting the Families is not, whatever happened
			// in this run. The finale counter is 1 once Reuniting the Families is passed.
			w.AddScmGlobal("flag_la1fin1_mission_counter", 458);
			w.AddVehicleModel();
			w.AddZone();
			engine.UseCollectedPickups();
			engine.AddCheck(() =>
			{
				if (!engine.Settings.IsEnabled(Mission.Id))
					return null;
				if (w.Get("flag_smoke_mission_counter").Current < 4 || w.Get("flag_la1fin1_mission_counter").Current != 0)
					return null;

				ZoneWatcher zone = w.GetZone("zone");
				bool inEbe1 = zone.Current == Ebe1;
				IntWatcher vehicle = w.Get("vehicleModel");
				if (vehicle.Changed && vehicle.Current == NrgModel && inEbe1)
					engine.TrySplit(drugs1_nrgMounted);
				if (inEbe1)
					foreach (CollectedPickup pickup in engine.CollectedPickups.New)
						if (pickup.Model == GrenadeModel)
						{
							engine.TrySplit(drugs1_grenadesPickedUp);
							break;
						}
				if (zone.Changed && (zone.Old == Ebe1 || zone.Old == Ebe2b) && zone.Current != Ebe1 && zone.Current != Ebe2b)
					engine.TrySplit(drugs1_eastBeachZonesLeft);
				return null;
			});
		}
	}
}
