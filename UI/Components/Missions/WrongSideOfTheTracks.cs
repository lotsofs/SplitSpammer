namespace LiveSplit.UI.Components.SplitSpammer
{
	/// <summary>
	/// Wrong Side of the Tracks (smoke3), the third mission of the Big Smoke chain: the drive to Unity Station, the chase of
	/// the train on the Sanchez, the four Vagos on it, and the ride back to Smoke's house. The ASL's region "Wrong Side of
	/// the Tracks", without its "Intro cinematic end", which split as the stage changed to 1 after the intro: the script
	/// zeroes the stage and sets it to 1 in one frame, so the split never came when the previous mission had left 80@ at 1
	/// (OG Loc and Firefighter do, and so does a Home Invasion failed inside the house). "Returned to Smoke's house" is
	/// renamed "Arrived at Big Smoke's house" for when it splits, and "All Vagos killed" now comes after the kill splits of
	/// its tick, not before them. Read 2026-12-21 in the leak's SMOKE3 block and the
	/// shipped SMOKE3, which agree: the locals are as the ASL's comments name them. Not yet seen on the running game.
	/// </summary>
	public class WrongSideOfTheTracks : IModule
	{
		static readonly StoryMission Mission = new StoryMission("smoke3", "Wrong Side of the Tracks", "smoke3", "LS_Smoke");

		const string smoke3_chaseStarted = "smoke3_chaseStarted";
		const string smoke3_bikeMounted = "smoke3_bikeMounted";
		const string smoke3_frontThreeKilled = "smoke3_frontThreeKilled";
		const string smoke3_allKilled = "smoke3_allKilled";
		const string smoke3_houseArrived = "smoke3_houseArrived";

		const int Vagos = 4;

		// n from 1, front most first
		static string KilledId(int n) => "smoke3_vagos" + n + "Killed";
		static string DeadFlag(int n) => "mex" + n + "dead_s3flag";

		public void AddSettings(SettingsTree tree)
		{
			Mission.AddBasicSettings(tree);
			tree.Add(smoke3_chaseStarted, "Start of the chase", false, "As the scene at Unity Station ends", Mission.Id);
			tree.Add(smoke3_bikeMounted, "Sanchez mounted", false,
				"As Big Smoke says \"Follow that train!\", once he and CJ are on a vehicle", Mission.Id);
			tree.Add(KilledId(1), "Vagos member #1 killed", false, "Front most", Mission.Id);
			tree.Add(KilledId(2), "Vagos member #2 killed", false, "Second from the front", Mission.Id);
			tree.Add(KilledId(3), "Vagos member #3 killed", false, "Third from the front", Mission.Id);
			tree.Add(smoke3_frontThreeKilled, "Three frontmost Vagos killed", false,
				"Splits when all except the rear most Vagos are killed, as the guy in the back dies by himself.", Mission.Id);
			tree.Add(KilledId(4), "Vagos member #4 killed", false,
				"Rear most, gets himself killed by an overhanging beam early on", Mission.Id);
			tree.Add(smoke3_allKilled, "All Vagos killed", false, null, Mission.Id);
			// The ASL's "Returned to Smoke's house"
			tree.Add(smoke3_houseArrived, "Arrived at Big Smoke's house", false,
				"Once the screen has faded at Big Smoke's house and the end cutscene starts", Mission.Id);
			Mission.AddPassedSetting(tree);
		}

		public void AddChecks(SplitEngine engine)
		{
			WatcherSet w = engine.Watchers;
			Mission.Register(engine);

			// The Big Smoke chain's counter: 3 once Wrong Side of the Tracks is passed
			w.AddScmGlobal("flag_smoke_mission_counter", 454);
			// The stage: zeroed and set to 1 in one frame after the intro, 10 while CJ is out of Smoke's car on the drive
			// (1 again once he is back in), 2 as the scene at Unity Station ends and the chase starts, 3 in the frame the
			// last Vagos is flagged dead, 4 at Smoke's house once the screen has faded and the end cutscene has loaded
			w.AddScmMissionLocal("smoke_s3flag", 80);
			// 1 once each Vagos is dead, front most first; the rear one's flag is also set as the beam knocks him off,
			// before he dies. Zeroed with the stage after the intro.
			for (int n = 1; n <= Vagos; n++)
				w.AddScmMissionLocal(DeadFlag(n), 86 + n);
			// The line being played; 35420 is Smoke's 'SMO3_CA' "Follow that train!", once he is in CJ's group and both
			// are in a vehicle
			w.AddScmMissionLocal("audio_label_s3", 128);

			// The ASL's order of reads and early returns
			engine.AddCheck(() =>
			{
				if (!Mission.InProgress(engine, "flag_smoke_mission_counter", 2, 3))
					return null;

				IntWatcher stage = w.Get("smoke_s3flag");
				// The last kill flag and stage 3 come in one frame. Not the ASL, which queued "All Vagos killed" here,
				// before the kill splits of the same tick: it is queued after them.
				bool allKilled = false;
				if (stage.Changed)
				{
					switch (stage.Current)
					{
						// The ASL split "Intro cinematic end" here, which was dropped (see the summary); the return stays so
						// that the reads below keep the ASL's ticks
						case 1: return null;
						case 2: return smoke3_chaseStarted;
						case 3:
							allKilled = true;
							break;
						case 4: return smoke3_houseArrived;
					}
				}

				IntWatcher audio = w.Get("audio_label_s3");
				if (audio.Changed && audio.Current == 35420)
				{
					if (allKilled)
						engine.TrySplit(smoke3_allKilled);
					return smoke3_bikeMounted;
				}

				// Several flags can rise in one tick, so each goes through TrySplit, front most first, as in the ASL.
				// The front three are counted before the rear one's flag is read.
				int kills = 0;
				bool freshKill = false;
				for (int n = 1; n <= Vagos; n++)
				{
					if (n == Vagos && freshKill && kills == Vagos - 1)
						engine.TrySplit(smoke3_frontThreeKilled);
					IntWatcher dead = w.Get(DeadFlag(n));
					if (dead.Changed && dead.Current == 1)
					{
						freshKill = true;
						engine.TrySplit(KilledId(n));
					}
					if (dead.Current == 1)
						kills++;
				}
				if (allKilled)
					engine.TrySplit(smoke3_allKilled);
				return null;
			});
		}
	}
}
