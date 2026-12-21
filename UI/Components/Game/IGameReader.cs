namespace LiveSplit.UI.Components.SplitSpammer
{
	public enum GameStatus
	{
		/// <summary>No game process, or it can't be read yet.</summary>
		Waiting,
		/// <summary>GTA SA PC 1.0 is running and readable.</summary>
		Found,
		/// <summary>A GTA SA process is running, but it is not PC 1.0.</summary>
		Unsupported,
	}

	/// <summary>
	/// What the split logic reads the game through. All offsets are relative to the game's main module
	/// (PC 1.0 addresses). A read never throws: it returns false when the game is gone or the read fails.
	/// </summary>
	public interface IGameReader
	{
		GameStatus Status { get; }

		/// <summary>The absolute address of the main module, to turn the game's own pointers into offsets; 0 when not attached.</summary>
		long ModuleBase { get; }

		/// <summary>Attaches to the game if it isn't attached, checks the version, and drops a game that has exited.</summary>
		void Refresh();

		bool TryReadInt(int moduleOffset, out int value);

		/// <summary>Fills the buffer from a module offset; false unless every byte was read.</summary>
		bool TryReadBytes(int moduleOffset, byte[] buffer);

		/// <summary>Fills the buffer from an absolute address in the game, such as a pointer's target; false unless every byte was read.</summary>
		bool TryReadAbsoluteBytes(long address, byte[] buffer);
	}

	public static class GameAddresses
	{
		const int ScmGlobalBase = 0x649960;
		const int ScmMissionLocalBase = 0x648960;

		/// <summary>The int that points at the first record in the game's idle list (CTheScripts::pIdleScripts), just before the active one.</summary>
		public const int IdleScripts = 0x68B428;
		/// <summary>The int that points at the first script in the game's active list (CTheScripts::pActiveScripts), just before the array.</summary>
		public const int ActiveScripts = 0x68B42C;
		/// <summary>Where a script's name is in its record: 8 characters after the two list links (next at 0, prev at 4).</summary>
		public const int ScriptName = 0x8;
		/// <summary>CTheScripts::ScriptsArray: every script record, running or idle, is one of these.</summary>
		public const int ScriptsArray = 0x68B430;
		public const int ScriptRecordSize = 0xE0;
		public const int ScriptCount = 96;
		/// <summary>The yellow mission name shown when a mission marker is entered.</summary>
		public const int MissionStartText = 0x7AAD40;
		/// <summary>The same for odd jobs (Trucking).</summary>
		public const int OddMissionStartText = 0x7AAEC0;

		/// <summary>
		/// The int that points at the vehicle CJ is in, 0 while he is in none. Seen on the running game 2026-11-19: it is
		/// cleared once he is out, about a second after he starts getting out. The ped's own vehicle pointer (+0x58C in the
		/// ped) keeps the last vehicle, so it can't tell.
		/// </summary>
		public const int PlayerVehicle = 0x7A18FC;
		/// <summary>Where an entity's model id is, a short (in a vehicle: 566 Tahoma, 420 Taxi, seen 2026-11-19).</summary>
		public const int ModelIndex = 0x22;

		// The ped pool and a ped's vehicle state, seen on the running game 2026-12-19 with a probe during OG Loc's drive to
		// Burger Shot: $134's handle found OG Loc beside CJ, and the flag followed each of them
		// getting in and out.
		/// <summary>
		/// The int that points at the ped pool (CPools::ms_pPedPool): the peds (+0), the byte map (+4, one byte a slot: the
		/// slot's id, bit 7 set while free) and the number of slots (+8). A script's ped handle is slot × 256 + id.
		/// </summary>
		public const int PedPool = 0x774490;
		/// <summary>The size of a ped in the pool (sizeof(CPed)).</summary>
		public const int PedSize = 0x7C4;
		/// <summary>Where a ped's first flags are (CPed::m_nPedFlags), an int; <see cref="PedInVehicleFlag"/> is among them.</summary>
		public const int PedFlags = 0x46C;
		/// <summary>
		/// bInVehicle, set while the ped is in a vehicle: bit 8. Seen 2026-12-19: CJ's set and cleared with the
		/// <see cref="PlayerVehicle"/> pointer, and OG Loc's as he got in and out.
		/// </summary>
		public const uint PedInVehicleFlag = 0x100;
		/// <summary>Where a ped's vehicle pointer is (CPed::m_pVehicle); it keeps the last vehicle after the ped gets out.</summary>
		public const int PedVehicle = 0x58C;

		/// <summary>The int that points at the player ped (CWorld::Players[0].m_pPed); 0 in the main menu.</summary>
		public const int PlayerPed = 0x77CD98;
		/// <summary>Where an entity's position is while it has no matrix: the first 12 bytes of its placement.</summary>
		public const int EntityPlacement = 0x4;
		/// <summary>Where an entity's matrix pointer is.</summary>
		public const int EntityMatrix = 0x14;
		/// <summary>Where the position (x, y, z floats) is in a matrix.</summary>
		public const int MatrixPosition = 0x30;

		/// <summary>The number of zones in the zone array, a short (379, seen 2026-11-19).</summary>
		public const int ZoneCount = 0x7A3794;
		/// <summary>The zone array (CTheZones::NavigationZoneArray), right after the count.</summary>
		public const int ZoneArray = 0x7A3798;
		public const int ZoneRecordSize = 0x20;

		/// <summary>
		/// The int stat of road vehicles the player destroyed (stat 122; the int stats are at +0x779000 + (id - 120) * 4). Seen
		/// 2026-12-11: 1 more for each vehicle CJ blew up, with the cost of property damaged (stat 125) rising by thousands
		/// in the same poll; 0 until a save is loaded, then the saved count.
		/// </summary>
		public const int RoadVehiclesDestroyed = 0x779008;

		/// <summary>
		/// A byte set while a game loads: for a frame or two of every save load (from the pause menu or the main menu) and of
		/// a new game. Seen on the running game with a probe, 2026-12-20: set in the frame a save load zeroes playing time,
		/// cleared once the save's values are in. The recent-update ASL's loadingAddr.
		/// </summary>
		public const int GameLoading = 0x7A67A5;

		/// <summary>
		/// The replay mode, a byte (CReplay::Mode): 1 while a replay plays back, 0 otherwise. Seen on the running game with a
		/// probe, 2026-12-20: 1 for 15 to 31 ms at each replay trick, playing time showing 1865952 from the next frame and put
		/// back in the frame the byte returned to 0; a save load left it 0.
		/// </summary>
		public const int ReplayMode = 0x643088;

		/// <summary>
		/// A byte, 1 while the front-end menu shows (the pause menu, or a save icon's save menu), 0 in the game. Seen on the
		/// running game with a probe, 2026-12-20, changing as the menu opened and closed.
		/// </summary>
		public const int MenuActive = 0x7A67A4;

		/// <summary>
		/// The front-end menu's current page, a byte. Seen on the running game with a probe, 2026-12-20: a save icon opens
		/// the slot list (16), choosing a used slot asks to overwrite it (17), saving shows 18 for a frame and
		/// then <see cref="MenuPageSaveDone"/>. The pause menu used pages 0 to 6, 9, 10, 28, 33, 35 to 39, 41 and 42, never
		/// 16 to 19. The page stays as it was once the menu closes, so a page shows only while <see cref="MenuActive"/> is 1.
		/// </summary>
		public const int MenuPage = 0x7A68A5;

		/// <summary>The save menu's "save successful" page, shown once the save is written, until the menu closes.</summary>
		public const int MenuPageSaveDone = 19;

		/// <summary>
		/// The game clock's hours, a byte (0 to 23). Seen on the running game with a probe, 2026-12-21: both bytes followed
		/// the in-game clock, one game minute a second; each save added exactly 6 hours while the save menu showed page 18,
		/// before <see cref="MenuPageSaveDone"/>, so the clock holds the time after the save by the time the menu closes.
		/// </summary>
		public const int GameClockHours = 0x770153;
		/// <summary>The game clock's minutes, a byte (0 to 59), just before <see cref="GameClockHours"/>.</summary>
		public const int GameClockMinutes = 0x770152;

		/// <summary>The wanted level, an int: the number of stars. The ASL's address (its wantedLevel, read by Against All Odds); seen on the running game 2026-12-19, rising as stars appeared after Drive-By.</summary>
		public const int WantedLevel = 0x7AA420;

		/// <summary>
		/// The number of tags sprayed, a byte, as the stats show it (CTagManager::ms_numTagged in gta-reversed). From the ASL;
		/// seen on the running game 2026-12-19: 3 in a save with Tagging up Turf's first three tags sprayed.
		/// </summary>
		public const int TagsSprayed = 0x69AD74;
		/// <summary>
		/// The number of oysters collected, a byte, the stat OYSTERS_COLLECTED. From the ASL; seen on the running game 2026-12-19, rising by 1 for each oyster.
		/// </summary>
		public const int OystersCollected = 0x7791EC;
		/// <summary>
		/// The number of gang territories held, an int, as the stats show it. From the ASL, which reads one byte; seen on the
		/// running game 2026-12-21: 11 before Doberman, 12 about 1.6 s after Glen Park's second wave was cleared (when Grove
		/// first had the largest share), with the upper bytes 0.
		/// </summary>
		public const int TerritoriesHeld = 0x7791D0;
		/// <summary>
		/// The zone-info records (CTheZones::ZoneInfoArray), one per territory, in the order of info.zon; the zone records
		/// give each zone's record (a short at 0x1C). Record 0 is SAN_AND, the whole map, and records 1 to 377 the
		/// territories: 379 zones share 378 records, since both MONINT zones have record 338 (seen on the running game
		/// 2026-12-21; the ASL counts two, so from ROBINT on its table is one record off). The ASL reads from record 1.
		/// </summary>
		public const int ZoneInfo = 0x7A1DF0;
		public const int ZoneInfoRecordSize = 17;
		public const int ZoneInfoCount = 378;
		/// <summary>
		/// Where a zone-info record holds the share of each gang, a byte each from 0 (Ballas, Grove, Vagos; the ASL's notes).
		/// Seen 2026-12-21 in Glen Park's war: Ballas 40, Grove 0 before; 28 and 12 after the first wave; 19 and 21 after
		/// the second; 0 and 40 after the third, the territory taken.
		/// </summary>
		public const int ZoneInfoBallas = 0;
		public const int ZoneInfoGrove = 1;
		public const int ZoneInfoVagos = 2;
		/// <summary>
		/// Where a zone-info record holds the map flags, a byte: bits 0x60 are how the zone shows on the radar (0x20 shown,
		/// 0x40 flashing, as in a gang war), 0x80 no police. Seen 2026-12-21: Glen Park 0x27, 0x47 as its war started (the
		/// zone turning red) and 0x27 once taken; every other Los Santos zone lost 0x20 while Doberman ran; GAN1 0xA7.
		/// </summary>
		public const int ZoneInfoRadar = 15;
		public const int ZoneInfoRadarMode = 0x60;
		public const int ZoneInfoRadarFlashing = 0x40;
		/// <summary>
		/// The 100 tag records, in the game's order, which isn't the ehgames.com map's (CTagManager::ms_tagDesc). From the ASL;
		/// seen on the running game 2026-12-19: the int before the total holds 100, the count of tags.
		/// </summary>
		public const int TagRecords = 0x69A8C0;
		public const int TagRecordSize = 8;
		public const int TagCount = 100;
		/// <summary>
		/// Where a tag's paint is in its record, a byte: 0 unsprayed, 255 fully sprayed, 229 or more counts as sprayed (the
		/// ASL's notes). The record's first 4 bytes point at the tag's building, which gives its position (seen 2026-12-19:
		/// slots 37 to 39, sprayed, are by Grove Street, where Tagging up Turf starts).
		/// </summary>
		public const int TagAlpha = 4;

		/// <summary>
		/// The pickups just collected (CPickups::aPickUpsCollected): 20 handles in a ring, which the script's "picked up" test
		/// searches and clears an entry of. Seen on the running game with a probe, 2026-12-20: a collection writes its handle
		/// at <see cref="CollectedPickupIndex"/> and moves the index on, wrapping at 20. A safehouse's pickup was written as
		/// ACTION was pressed in it, in the poll its price was taken, and cleared 16 ms later as the property script saw it;
		/// a save pickup was cleared within 31 to 62 ms; an SMG lying in the street stayed in the list. Two save loads each
		/// cleared the list and wrote the save's list and index back, while the loading byte was set and playing time jumped.
		/// </summary>
		public const int CollectedPickups = 0x578628;
		public const int CollectedPickupCount = 20;
		/// <summary>The slot the next collection is written at, a short just before the list (seen 2026-12-20: 18, 19, 0, 1).</summary>
		public const int CollectedPickupIndex = 0x578624;
		/// <summary>
		/// The pickup records (CPickups::aPickUps), 620 of 0x20 bytes. A handle is the slot in its low 16 bits and the record's
		/// reference count in its high 16. Seen 2026-12-20: the record of each property's pickup in reach lay within 0.1 m of
		/// the script's coordinates.
		/// </summary>
		public const int Pickups = 0x5788C0;
		public const int PickupRecordSize = 0x20;
		public const int PickupCount = 620;
		/// <summary>Where a pickup's position is in its record: three shorts, each the coordinate times 8.</summary>
		public const int PickupPosition = 0x10;
		/// <summary>Where a pickup's model is in its record, a short.</summary>
		public const int PickupModel = 0x18;
		/// <summary>
		/// A save icon's model. Seen with a probe 2026-12-20: each of three save icons collected at CJ's house went into the
		/// collected list with this model, a fifth of a second before the save menu opened.
		/// </summary>
		public const int SavePickupModel = 1277;

		/// <summary>Module offset of SCM global variable $n.</summary>
		public static int ScmGlobal(int n) => ScmGlobalBase + n * 4;

		/// <summary>Module offset of mission local variable n@. All missions share this block.</summary>
		public static int ScmMissionLocal(int n) => ScmMissionLocalBase + n * 4;
	}
}
