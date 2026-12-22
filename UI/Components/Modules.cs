using System.Collections.Generic;

namespace LiveSplit.UI.Components.SplitSpammer
{
	/// <summary>
	/// A part of the auto splitter that brings its own settings and checks: the timer control, and one module per mission
	/// with its settings and its split check kept together, as the ASL's regions do. The settings go in the tree when it
	/// is built; the checks and their watchers go in the engine.
	/// </summary>
	public interface IModule
	{
		/// <summary>Adds the module's settings. Its parents must already exist.</summary>
		void AddSettings(SettingsTree tree);

		/// <summary>
		/// Adds the module's watchers and checks. Register every watcher the checks read, shared ones too: an address that
		/// is already watched gives the same watcher.
		/// </summary>
		void AddChecks(SplitEngine engine);
	}

	public static class Modules
	{
		/// <summary>Every module: the timer control first, then the missions in the ASL's story order, then the side missions, the collectibles and the other splits, and last the split skipping, which turns what they queued into skips. Adding a mission is one line here.</summary>
		public static IEnumerable<IModule> All()
		{
			yield return new TimerControl();
			yield return new InTheBeginning();
			yield return new BigSmoke();
			yield return new Ryder();
			yield return new TaggingUpTurf();
			yield return new CleaningTheHood();
			yield return new DriveThru();
			yield return new NinesAndAKs();
			yield return new DriveBy();
			yield return new SweetsGirl();
			yield return new CesarVialpando();
			yield return new Doberman();
			yield return new LosSepulcros();
			yield return new OgLoc();
			yield return new RunningDog();
			yield return new WrongSideOfTheTracks();
			yield return new JustBusiness();
			yield return new LifesABeach();
			yield return new MaddDoggsRhymes();
			yield return new ManagementIssues();
			yield return new HouseParty();
			yield return new BurningDesire();
			yield return new GrayImports();
			yield return new HomeInvasion();
			yield return new Catalyst();
			yield return new RobbingUncleSam();
			yield return new HighStakesLowRider();
			yield return new Courier();
			yield return new Firefighter();
			yield return new Races();
			yield return new Properties();
			yield return new Tags();
			yield return new Oysters();
			yield return new PhoneCalls();
			yield return new Saving();
			yield return new GangTerritories();
			yield return new SplitSkipping();
		}
	}
}
