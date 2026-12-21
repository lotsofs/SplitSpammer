using System.Collections.Generic;

namespace LiveSplit.UI.Components.SplitSpammer
{
	/// <summary>
	/// The story phone calls, each splitting as it ends: the ASL's region "Phone Calls" (13 calls from Los Santos and
	/// Badlands) and, not in the ASL, every other call the game's phone scripts keep a flag for, to the end of the game.
	/// Read 2026-12-19 in the shipped script: MOB_LA1, MOB_CAT, MOB_SF, MOB_VEG, MOB_LA2 and MOB_RAN set a call's flag to
	/// 1 only once the call was answered and played, and the same frame ends the call, setting
	/// flag_player_answered_phone back to 0 (the gym call alone fades to its scene first, with it still 1). Nothing in
	/// the game sets a flag back to 0. Left out: the loan shark calls (their flags reset and they repeat), the
	/// girlfriends' calls, and calls inside missions, which have no flag.
	/// Unlike the ASL, a flag set while no call was answered splits nothing: a loaded save brings its flags at once, and
	/// a save can't be made during a call.
	/// </summary>
	public class PhoneCalls : IModule
	{
		const string OtherId = "Other";
		const string PhoneCallsId = "PhoneCalls";
		const string AnsweredName = "flag_player_answered_phone";
		const string FlagsName = "phoneCallFlags";

		// The flag arrays, back to back from $1342 (flag_mob_la1) to $1404 (flag_mob_sanfran[9]): read as one block
		const int FirstFlag = 1342;
		const int LastFlag = 1404;

		static readonly Dictionary<string, int> ArrayBase = new Dictionary<string, int>
		{
			{ "la1", 1342 }, { "LA2", 1352 }, { "cat", 1356 }, { "random", 1366 }, { "vegas", 1378 }, { "sanfran", 1395 },
		};

		/// <summary>One call: its setting and the flag the game sets once it was taken.</summary>
		public sealed class Call
		{
			public string Group { get; }
			public string Id { get; }
			public string Label { get; }
			public string Tooltip { get; }
			/// <summary>The flag's name as the leak writes it, such as flag_mob_la1[5].</summary>
			public string Flag { get; }
			/// <summary>The flag's SCM global, $n.</summary>
			public int Global { get; }

			internal Call(string group, string id, string label, string tooltip, string array, int index)
			{
				Group = group;
				Id = id;
				Label = label;
				Tooltip = tooltip;
				Flag = $"flag_mob_{array}[{index}]";
				Global = ArrayBase[array] + index;
			}
		}

		static Call C(string group, string id, string label, string tooltip, string array, int index) =>
			new Call(PhoneCallsId + "_" + group, id, label, tooltip, array, index);

		static readonly (string Id, string Label)[] Groups =
		{
			("LS", "Los Santos"), ("BL", "Badlands"), ("SF", "San Fierro"), ("Desert", "Desert"), ("LV", "Las Venturas"),
			("RTLS", "Return to Los Santos"),
		};

		// Each group's calls: the ASL's in its order, the others in story order. The quotes are the GXT text as the
		// decompiled script's comments give it. "Missable": the call's condition has an upper bound, so it stops coming
		// once a later mission is passed. "Unlocks mission": the call starts the strand's script, or the strand tests the
		// flag before it starts the mission.
		public static readonly Call[] Calls =
		{
			// Los Santos (call ids 19, 9, 20 or 21 in the ASL; 14, which a run that fails Running Dog gets about here; then 7, 11, 6, 12, 18 in the ASL)
			C("LS", "mob_la1_sweetHoodCallEnded", "Sweet; after Big Smoke; missable",
				"\"Thought I'd explain some shit.\"\nSweet explains how the Grove has fallen apart.\nMissable: the call stops coming once Cleaning the Hood is passed.", "la1", 5),
			C("LS", "mob_la1_hernandezCallEnded", "Officer Hernandez; after Tagging up Turf",
				"\"Carl, it's officer Hernandez\"\nOfficer Hernandez passes on Tenpenny's message: don't try and leave town.", "la1", 7),
			C("LS", "mob_la1_sweetGymCallEnded", "Sweet; after Drive-Thru; gym cutscene",
				"\"If you don't respect your body, ain't nobody going to respect you!\"\nSweet tells CJ to go to the gym, which the call opens.\nSplits as the call ends, before the short scene showing the gym.\nThe call is different if CJ is fat: \"Your fat to muscle ratio, that's what's up!\"", "la1", 6),
			C("LS", "mob_ran_smokeFatCallEnded", "Big Smoke; after failing Running Dog; if fat, missable",
				"\"The gym my friend. You're letting yourself go.\"\nBig Smoke tells CJ to go to the gym.\nOnly once OG Loc is passed, Running Dog has been failed and CJ is fat; stops coming once Running Dog is passed.", "random", 6),
			C("LS", "mob_la1_cesarRaceCallEnded", "Cesar; after Cesar Vialpando; unlocks mission",
				"\"What's up homie? It's Cesar Vialpando cabron, que honda?\"\nCesar tells CJ about a race.\nUnlocks High Stakes, Low-Rider.", "la1", 2),
			C("LS", "mob_ran_kendlLoserCallEnded", "Kendl; after High Stakes, Low-Rider; on fail, missable",
				"\"Loser!\"\nKendl mocks CJ for losing the race.\nOccurs after failing the mission, rather than passing it, and stops coming once it is passed.", "random", 5),
			C("LS", "mob_la1_ogLocPartyCallEnded", "OG Loc; after House Party (cutscene); timed, missable",
				"\"This party is jumping! We got a gang of crazy ass bitches in the house!\"\nOG Loc reminds CJ about his party.\nOnly occurs between 20:00 and 06:00, and stops coming once House Party is passed.", "la1", 0),
			C("LS", "mob_la1_tenpennyCallEnded", "Tenpenny; after Madd Dogg's Rhymes; unlocks mission",
				"\"Don't try and hit me up with that ghetto babble, boy!\"\nTenpenny invites CJ over for doughnuts.\nUnlocks Burning Desire.", "la1", 1),
			C("LS", "mob_la1_sweetGlenParkCallEnded", "Sweet; after Cesar Vialpando & Burning Desire; unlocks mission",
				"\"Some punk-ass, base-head fool has been slingin' to his Grove brothers.\"\nSweet informs CJ about someone in Glen Park.\nUnlocks Doberman.", "la1", 4),

			// Badlands (8, 24, 15, 10, 16 in the ASL; 0)
			C("BL", "mob_cat_cesarCatalinaCallEnded", "Cesar; after Badlands; unlocks mission",
				"\"Your sister's been worried. I heard some shit went down.\"\nCesar hooks CJ up with Catalina.\nUnlocks First Date.", "cat", 0),
			C("BL", "mob_cat_sweetPrisonCallEnded", "Sweet; after Badlands",
				"\"Man, what the fuck you think is going on?\"\nSweet calls from the prison hospital.", "cat", 3),
			C("BL", "mob_cat_truthIntroCallEnded", "The Truth; after First Date; unlocks mission, missable",
				"\"You know me. This is The Truth.\"\nThe Truth introduces himself.\nUnlocks Body Harvest.\nOnly comes until First Base is passed.", "cat", 1),
			C("BL", "mob_cat_cesarStreetRaceCallEnded", "Cesar; after First Base; unlocks mission",
				"\"I can smell nitrous oxide from a mile off.\"\nCesar tells CJ about a street race in Badlands.\nUnlocks Wu Zi Mu.", "cat", 6),
			C("BL", "mob_cat_catalinaCallEnded", "Catalina; after Gone Courting; missable",
				"\"Get your ass up here, now!\"\nCatalina wants CJ over.\nMissable: the call stops coming once Made In Heaven is passed.", "cat", 5),
			C("BL", "mob_cat_truthFarmCallEnded", "The Truth; after Farewell, my love...; unlocks mission (marker only)",
				"\"I got that little mwah mwah you were after.\"\nThe Truth invites CJ to his farm.\nShows the marker of Are you going to San Fierro?, which starts without the call; the call must still be taken eventually to progress the call log.", "cat", 7),

			// San Fierro
			C("SF", "mob_sf_zeroShopCallEnded", "Zero; after Wear Flowers In Your Hair; unlocks the shop",
				"\"Disaster! My landlord is selling the shop!\"\nZero asks CJ to buy his shop.\nUnlocks buying Zero's RC shop.", "sanfran", 0),
			C("SF", "mob_sf_woozieIntroCallEnded", "Woozie; after Jizzy; unlocks mission",
				"\"Hey Carl, it's Woozie.\"\nWoozie invites CJ to his betting shop in Chinatown.\nUnlocks Mountain Cloud Boys.", "sanfran", 6),
			C("SF", "mob_sf_jethroSchoolCallEnded", "Jethro; after Deconstruction; unlocks the schools",
				"\"Yo, man, it's Jethro, dude!\"\nJethro tells CJ about the driving school in Doherty.\nUnlocks the driving school, the boat school and the bike school.", "sanfran", 2),
			C("SF", "mob_sf_zeroAirRaidCallEnded", "Zero; after buying the shop; unlocks mission",
				"\"Carl! It's Zero!\"\nZero asks CJ to come and see the business.\nUnlocks Air Raid.", "sanfran", 1),
			C("SF", "mob_ran_catalinaPigCallEnded", "Catalina; after Ran Fa Li",
				"\"PIG!\"\nCatalina calls to insult CJ.", "random", 0),
			C("SF", "mob_sf_torenoFriendCallEnded", "Mike Toreno; after Yay Ka-Boom-Boom; unlocks mission",
				"\"This is a friend of yours.\"\nA stranger has information about Sweet.\nUnlocks Monster.", "sanfran", 9),

			// Desert
			C("Desert", "mob_sf_torenoRanchCallEnded", "Mike Toreno; after Monster; unlocks mission",
				"\"Son, get back to the ranch and I'll explain everything.\"\nUnlocks Highjack.", "sanfran", 5),
			C("Desert", "mob_sf_torenoNowCallEnded", "Mike Toreno; after Highjack; unlocks mission",
				"\"Here. Now. Don't screw around.\"\nUnlocks Interdiction.", "sanfran", 7),
			C("Desert", "mob_ran_torenoFlying1CallEnded", "Mike Toreno; flight school reminder 1; missable",
				"\"Hey, how's the flying coming along?\"\nToreno asks about the flight school.\nOnly after the flight school's briefing, until Learning to Fly is passed.", "random", 7),
			C("Desert", "mob_ran_torenoFlying2CallEnded", "Mike Toreno; flight school reminder 2; missable",
				"\"You want your brother out of jail?\"\nToreno pushes CJ to learn to fly.\nOnly after the first reminder, until Learning to Fly is passed.", "random", 8),
			C("Desert", "mob_ran_torenoFlying3CallEnded", "Mike Toreno; flight school reminder 3; missable",
				"\"Carl, learn to fly.\"\nToreno threatens Sweet.\nOnly after the second reminder, until Learning to Fly is passed.", "random", 9),
			C("Desert", "mob_sf_jethroRacingClubCallEnded", "Jethro; after Back to School & Verdant Meadows; unlocks mission",
				"\"There's an unofficial street racing club in San Fierro.\"\nJethro tells CJ about the races.\nUnlocks the Race Tournament.", "sanfran", 3),
			C("Desert", "mob_sf_jethroShowroomCallEnded", "Jethro; after Back to School & Toreno's call; unlocks the showroom",
				"\"Now there's a showroom round the block that's come up for sale\"\nJethro asks CJ to buy the showroom.\nOnly once the call after Yay Ka-Boom-Boom is taken; unlocks buying the Wang Cars showroom.", "sanfran", 4),
			C("Desert", "mob_sf_woozieCasinoCallEnded", "Woozie; after Learning to Fly; unlocks Las Venturas",
				"\"I got a little business proposition for you.\"\nWoozie invites CJ to his casino.\nUnlocks Fender Ketchup and Las Venturas.", "sanfran", 8),
			C("Desert", "mob_ran_catalinaIdiotaCallEnded", "Catalina; after N.O.E.",
				"\"Tiny-balled idiota!\"\nCatalina calls to insult CJ.", "random", 1),
			C("Desert", "mob_veg_truthDestinyCallEnded", "The Truth; after Black Project; unlocks mission",
				"\"Carl. It's me. The Truth. We got a date with destiny, man\"\nThe Truth calls CJ to the airplane graveyard.\nUnlocks Green Goo.", "vegas", 11),

			// Las Venturas
			C("LV", "mob_veg_paulCallEnded", "Kent Paul; after Don Peyote; unlocks mission",
				"\"Listen, Rosie's in a tangle\"\nKent Paul calls CJ to Caligula's.\nUnlocks Intensive Care.", "vegas", 2),
			C("LV", "mob_ran_catalinaPerroCallEnded", "Catalina; after The Meat Business",
				"\"I know it's you, you stinking perro!\"\nCatalina calls to insult CJ.", "random", 2),
			C("LV", "mob_veg_rosenbergLeoneCallEnded", "Ken Rosenberg; after Fish in a Barrel; unlocks mission",
				"\"The Leone family has made their move! Salvatore's here, now!\"\nUnlocks Freefall.", "vegas", 3),
			C("LV", "mob_veg_tenpennyDossierCallEnded", "Tenpenny; after Misappropriation & Freefall; unlocks mission",
				"\"Carl! You get that dossier?\"\nTenpenny wants to meet at Las Brujas.\nUnlocks High Noon.", "vegas", 0),
			C("LV", "mob_veg_rosenbergBistroCallEnded", "Ken Rosenberg; after Freefall, High Noon, Madd Dogg & Green Goo; unlocks mission",
				"\"You've hung us out to dry, I know it!\"\nUnlocks Saint Mark's Bistro.", "vegas", 4),
			C("LV", "mob_veg_keycardCallEnded", "Millie or Woozie; after Key To Her Heart; keycard",
				"\"Hey Carl, just called to say that last night was terrific.\"\nMillie calls if she likes CJ enough; if she has dumped him or is dead, Woozie calls instead: \"What's the hold up with that security pass, CJ?\"\nPuts the keycard at Millie's place.", "vegas", 1),
			C("LV", "mob_veg_woozieKeycardReminderCallEnded", "Woozie; after Up, Up and Away!; without the keycard, missable",
				"\"You get that pass key yet?\"\nWoozie asks about the keycard.\nOnly while CJ hasn't got the keycard.", "vegas", 5),
			C("LV", "mob_veg_salvatoreBistroCallEnded", "Salvatore; after Saint Mark's Bistro; missable",
				"\"Everybody's talking about the job you did on that St. Mark's Bistro!\"\nSalvatore congratulates CJ.\nDoesn't come once Breaking the Bank at Caligula's is passed.", "vegas", 7),
			C("LV", "mob_veg_woozieHeistReminderCallEnded", "Woozie; after Saint Mark's Bistro; heist reminder",
				"\"Are we doing this heist or are you going soft on me again.\"\nWoozie is ready for the heist.\nIf CJ already has the keycard, it also unlocks Breaking the Bank at Caligula's and the keycard call never comes.", "vegas", 12),
			C("LV", "mob_veg_woozieKeycardCallEnded", "Woozie; after Saint Mark's Bistro, with the keycard; unlocks mission",
				"\"Get back to the Four Dragons and we can get on with this thing!\"\nWoozie hears CJ has the keycard.\nUnlocks Breaking the Bank at Caligula's.", "vegas", 6),
			C("LV", "mob_la2_sweetCellCallEnded", "Sweet; after You've Had Your Chips; missable",
				"\"I'm stuck in a cell between two lunatics.\"\nSweet calls from prison.\nMissable: the call stops coming once Vertical Bird is passed.", "LA2", 1),
			C("LV", "mob_veg_salvatoreThreatCallEnded", "Salvatore; after Breaking the Bank at Caligula's",
				"\"You two-bit, backstabbing, piece of eggplant shit!\"\nSalvatore threatens CJ after the heist.", "vegas", 8),

			// Return to Los Santos
			C("RTLS", "mob_la2_rosenbergHarrierCallEnded", "Ken Rosenberg; after A Home In The Hills; unlocks mission (marker only)",
				"\"Yeah, well, I've got a need for an accountant and a sound engineer\"\nCJ offers Ken Rosenberg and Kent Paul work as accountant and sound engineer.\nShows the marker of Vertical Bird, which starts without the call.", "LA2", 0),
			C("RTLS", "mob_ran_catalinaClaudeCallEnded", "Catalina; after Home Coming",
				"\"Hello, Claude, baby.\"\nCatalina calls the wrong man.", "random", 3),
			C("RTLS", "mob_la2_sweetTerritoryCallEnded", "Sweet; after Los Desperados; needed for mission",
				"\"Some fools know where Smoke's hiding.\"\nSweet tells CJ to take over gang territories.\nEnd Of The Line needs this call and the next.", "LA2", 3),
			C("RTLS", "mob_la2_sweetSmokeFoundCallEnded", "Sweet; after Los Desperados & 35% of territories; unlocks mission",
				"\"We've got him now!\"\nSweet has found Big Smoke.\nOnly once the gang owns more than 34% of the territories; unlocks End Of The Line, with the call before.", "LA2", 2),
			C("RTLS", "mob_ran_catalinaBreathingCallEnded", "Catalina; after End Of The Line",
				"\"Yes, Claude, faster, harder, DEEPER!\"\nCatalina calls once more.", "random", 4),
		};

		// Woozie's heist reminder sets the keycard call's flag too when CJ has the keycard; that call then never plays
		const string HeistReminderFlag = "flag_mob_vegas[12]";
		const string KeycardCallFlag = "flag_mob_vegas[6]";

		// Not in the ASL: the end of the gym scene that follows Sweet's gym call. The game sets the call's flag as the call
		// ends, fades to the gym for about 11 s, fades back to CJ, gives control back and only then sets
		// flag_player_answered_phone to 0, as the fade-in starts (read 2026-12-19 in the leak and the shipped MOB_LA1)
		const string GymCallId = "mob_la1_sweetGymCallEnded";
		const string GymSceneId = "mob_la1_sweetGymCutsceneEnded";
		// Set as the gym call is taken, cleared once its scene has ended
		bool gymScenePending;

		public void AddSettings(SettingsTree tree)
		{
			tree.Add(PhoneCallsId, "Phone calls", false,
				"Splits as each call ends, once it was answered and played to the end or skipped.", OtherId);
			foreach ((string id, string label) in Groups)
				tree.Add(PhoneCallsId + "_" + id, label, false, null, PhoneCallsId);
			foreach (Call call in Calls)
			{
				tree.Add(call.Id, call.Label, false, call.Tooltip, call.Group);
				if (call.Id == GymCallId)
					tree.Add(GymSceneId, "Gym cutscene end", false,
						"After Sweet's gym call, as the short scene showing the gym ends and the game fades back to CJ, with control back.", call.Group);
			}
		}

		public void AddChecks(SplitEngine engine)
		{
			WatcherSet w = engine.Watchers;
			engine.OnReset(() => gymScenePending = false);
			// 1 while a call is answered and playing, 0 or 2 otherwise; set to 0 as the call ends
			w.AddScmGlobal(AnsweredName, 1414);
			// Every call's flag in one read, where the ASL watches each on its own
			w.AddBlock(FlagsName, GameAddresses.ScmGlobal(FirstFlag), (LastFlag - FirstFlag + 1) * 4);

			engine.AddCheck(() =>
			{
				// Not the ASL, which reads its calls with them off: nothing else reads these
				if (!engine.Settings.IsEnabled(PhoneCallsId))
					return null;

				// Both read every tick, so Old is always the previous tick's value
				IntWatcher answered = w.Get(AnsweredName);
				BlockWatcher flags = w.GetBlock(FlagsName);
				// The gym scene's end: the call's answered flag cleared after the gym call was taken
				if (gymScenePending && answered.Changed && answered.Current != 1)
				{
					gymScenePending = false;
					engine.TrySplit(GymSceneId);
				}
				if (!flags.Changed)
					return null;

				var taken = new List<Call>();
				bool heistReminder = false;
				foreach (Call call in Calls)
				{
					if (Read(flags, call.Global, old: true) == 0 && Read(flags, call.Global, old: false) == 1)
					{
						taken.Add(call);
						if (call.Flag == HeistReminderFlag)
							heistReminder = true;
					}
				}
				if (taken.Count == 0)
					return null;
				// The game ends the call in the frame it sets the flag (the gym call after its scene), so a call was
				// answered in the previous tick or still is. A flag set without one came with a loaded save.
				if (answered.Old != 1 && answered.Current != 1)
				{
					TraceLog.Write($"unmet condition: a call flag was set without a call, as when a save loads ({taken.Count}, first {taken[0].Flag})");
					return null;
				}
				foreach (Call call in taken)
				{
					if (heistReminder && call.Flag == KeycardCallFlag)
						continue;
					engine.TrySplit(call.Id);
					if (call.Id == GymCallId)
						gymScenePending = true;
				}
				return null;
			});
		}

		// The int at $n in the block, at the previous read or the last
		static int Read(BlockWatcher block, int n, bool old)
		{
			int at = (n - FirstFlag) * 4;
			int value = 0;
			for (int i = 3; i >= 0; i--)
				value = (value << 8) | (old ? block.Old(at + i) : block.Current(at + i));
			return value;
		}
	}
}
