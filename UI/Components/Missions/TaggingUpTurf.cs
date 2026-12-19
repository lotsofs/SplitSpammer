namespace LiveSplit.UI.Components.SplitSpammer
{
	/// <summary>
	/// Tagging up Turf (sweet1), the first mission of the Sweet chain: the intro, Sweet's tag, two groups of tags with a drive
	/// between them, the tag with the gang members, the drive back and the ending cutscene. The ASL's region "Tagging up
	/// Turf". The locals' meanings were read 2026-12-13 in the leak's SWEET1 block, where every one is used as the ASL's
	/// comments describe; not yet seen on the running game.
	/// </summary>
	public class TaggingUpTurf : IModule
	{
		static readonly StoryMission Mission = new StoryMission("sweet1", "Tagging up Turf", "sweet1", "LS_Sweet",
			// The ASL's tooltip gives the tags' memory slots (39, 38, 37, 63, 64, 62); these are their numbers on the map, as the
			// Specific tags settings show them
			tooltip: "Specific tags involved are 3, 2, 1, 27, 28 & 26");

		const string sweet1_introCutsceneEnded = "sweet1_introCutsceneEnded";
		const string sweet1_carEnteredAtGroveStreet = "sweet1_carEnteredAtGroveStreet";
		const string sweet1_sweetTagCutsceneEnded = "sweet1_sweetTagCutsceneEnded";
		const string sweet1_carEnteredAfterFirstTags = "sweet1_carEnteredAfterFirstTags";
		const string sweet1_carLeftBeforeSecondTags = "sweet1_carLeftBeforeSecondTags";
		const string sweet1_gangMembersCutsceneEnded = "sweet1_gangMembersCutsceneEnded";
		const string sweet1_carEnteredAfterSecondTags = "sweet1_carEnteredAfterSecondTags";
		const string sweet1_endingCutsceneStarted = "sweet1_endingCutsceneStarted";

		public void AddSettings(SettingsTree tree)
		{
			Mission.AddBasicSettings(tree);
			tree.Add(sweet1_introCutsceneEnded, "Intro cinematic end", false, null, Mission.Id);
			// Not in the ASL
			tree.Add(sweet1_carEnteredAtGroveStreet, "Entered Sweet's car at Grove Street", false,
				"As \"Drive with Sweet to Idlewood.\" shows", Mission.Id);
			tree.Add(sweet1_sweetTagCutsceneEnded, "Cutscene of Sweet spraying the first tag ended", false, null, Mission.Id);
			// The ASL's labels say "Entering", "Exiting" and "Approaching", but these split once it is done
			tree.Add(sweet1_carEnteredAfterFirstTags, "Entered the car after spraying the first group of tags", false, null, Mission.Id);
			tree.Add(sweet1_carLeftBeforeSecondTags, "Left the car before spraying the second group of tags", false, null, Mission.Id);
			tree.Add(sweet1_gangMembersCutsceneEnded, "Approached the tag with gang members", false,
				"When the short cutscene of the two Ballas at the flats ends, or as CJ gets near if they're already dead", Mission.Id);
			tree.Add(sweet1_carEnteredAfterSecondTags, "Entered the car after spraying the second group of tags", false, null, Mission.Id);
			tree.Add(sweet1_endingCutsceneStarted, "Ending cutscene start", false, null, Mission.Id);
			Mission.AddPassedSetting(tree);
		}

		public void AddChecks(SplitEngine engine)
		{
			WatcherSet w = engine.Watchers;
			Mission.Register(engine);

			// The Sweet chain's counter ($SWEET_TOTAL_PASSED_MISSIONS in the ASL): 1 once Tagging up Turf is passed
			w.AddScmGlobal("flag_sweet_mission_counter", 452);
			// The last index of the conversation loaded: 4 for the first ("Hey wait up.", loaded right after the intro cutscene),
			// 6 for the second ("Like riding a bike, ain't it, boy?", loaded after the fade-out on arriving back at Sweet's)
			w.AddScmMissionLocal("sweet1_cell_index_end", 48);
			// 0, then 1 as Sweet's "You go get 'em and I'll keep the engine running." plays: after the scene at the first hood in
			// which Sweet sprays his tag, CJ sprays the bridge tag and Sweet says "There's another two Balla tags in the hood.";
			// 2 once the line has finished and "Spray over the remaining tags in this area." is shown
			w.AddScmMissionLocal("played_last_line_of_audio", 65);
			// 0 at the mission start; 1 each time CJ gets in Sweet's car on one of the three drives (from Grove Street, after the
			// first group of tags, back to the hood), 0 when he gets out before the drive's end (read in the leak 2026-12-19)
			w.AddScmMissionLocal("sweet_car_blip_removed", 34);
			// The help shown while tagging: 1, then 2, at the spray help; 0 once CJ is in Sweet's car after the first group of
			// tags; 1 on the drive (after 3 s); 0 once he is out of the car at the second hood; 1 as "Find and spray over the
			// tags." is shown
			w.AddScmMissionLocal("help_for_tagging", 58);
			// The gang members at the flats: 1 when their short cutscene ends, or at once as CJ gets near if they are dead; then
			// 2, 3 as they speak, 4 once they are dead
			w.AddScmMissionLocal("gang_hassle", 46);
			// 1 as "Get us back to the hood, CJ!" plays, once CJ is in Sweet's car after the second group of tags
			w.AddScmMissionLocal("played_mission_audio_sweet1", 40);

			// The ASL's order of reads and early returns
			engine.AddCheck(() =>
			{
				if (!Mission.InProgress(engine, "flag_sweet_mission_counter", 0, 1))
					return null;

				// Dialogue block (the last line's index in the conversation loaded, so the only values the mission writes):
				// 0 - none loaded yet: the intro cutscene (if the game clears mission locals at a start, not seen)
				// 4 - Hey wait up. (five lines, loaded right after the intro cutscene)
				// 6 - Like riding a bike, ain't it, boy? (seven lines, loaded after the fade-out at Sweet's)
				IntWatcher dialogueBlock = w.Get("sweet1_cell_index_end");
				if (dialogueBlock.Changed)
				{
					if (dialogueBlock.Old == 0 && dialogueBlock.Current == 4)
						return sweet1_introCutsceneEnded;
					// The ASL notes $6548 also covers this (changes from 0 to 1)
					if (dialogueBlock.Old == 4 && dialogueBlock.Current == 6)
						return sweet1_endingCutsceneStarted;
				}
				// The ASL's failsafe for a restarted mission: nothing until the intro cutscene has ended. The engine's first read
				// in a new context already keeps a retry from comparing with the last attempt's values (the ASL repo's STL).
				if (dialogueBlock.Current == 0)
					return null;

				IntWatcher lastLine = w.Get("played_last_line_of_audio");
				if (lastLine.Changed && lastLine.Old == 0 && lastLine.Current == 1)
					return sweet1_sweetTagCutsceneEnded;
				// Not the ASL: the first drive is the only one before the scene at the first hood sets 65@. Queued, so the ASL's
				// reads below still happen in this tick; once done, getting out and in again on that drive isn't tried.
				if (lastLine.Current == 0 && !engine.IsDone(sweet1_carEnteredAtGroveStreet))
				{
					IntWatcher inSweetsCar = w.Get("sweet_car_blip_removed");
					if (inSweetsCar.Changed && inSweetsCar.Old == 0 && inSweetsCar.Current == 1)
						engine.TrySplit(sweet1_carEnteredAtGroveStreet);
				}

				IntWatcher helpForTagging = w.Get("help_for_tagging");
				if (helpForTagging.Changed)
				{
					if (helpForTagging.Old == 2 && helpForTagging.Current == 0)
						return sweet1_carEnteredAfterFirstTags;
					if (helpForTagging.Old == 1 && helpForTagging.Current == 0)
						return sweet1_carLeftBeforeSecondTags;
				}

				IntWatcher gangHassle = w.Get("gang_hassle");
				if (gangHassle.Changed && gangHassle.Old == 0 && gangHassle.Current == 1)
					return sweet1_gangMembersCutsceneEnded;

				IntWatcher backToTheHood = w.Get("played_mission_audio_sweet1");
				if (backToTheHood.Changed && backToTheHood.Old == 0 && backToTheHood.Current == 1)
					return sweet1_carEnteredAfterSecondTags;

				return null;
			});
		}
	}
}
