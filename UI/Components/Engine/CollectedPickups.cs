using System;
using System.Collections.Generic;

namespace LiveSplit.UI.Components.SplitSpammer
{
	/// <summary>A pickup collected in this tick: its handle, its slot in the pickup records, where it is and its model.</summary>
	public readonly struct CollectedPickup
	{
		public int Handle { get; }
		public int Slot => Handle & 0xFFFF;
		/// <summary>False when its record couldn't be read.</summary>
		public bool HasPosition { get; }
		public Position Position { get; }
		/// <summary>Its model, such as <see cref="GameAddresses.SavePickupModel"/>; 0 when its record couldn't be read.</summary>
		public int Model { get; }

		public CollectedPickup(int handle, bool hasPosition, Position position, int model)
		{
			Handle = handle;
			HasPosition = hasPosition;
			Position = position;
			Model = model;
		}
	}

	/// <summary>
	/// The pickups the game collected since the last read, from its ring of collected pickups (see
	/// <see cref="GameAddresses.CollectedPickups"/>). A script's "picked up" test clears its entry, sometimes within the
	/// same frame or two, so <see cref="Count"/> comes from the index moving on, and <see cref="New"/> holds only the entries
	/// still there. Used from the poll thread only.
	/// </summary>
	public class CollectedPickups
	{
		// The index (a short and two bytes of padding), then the handles
		const int ListOffset = GameAddresses.CollectedPickups - GameAddresses.CollectedPickupIndex;
		readonly byte[] block = new byte[ListOffset + GameAddresses.CollectedPickupCount * 4];
		// A record from its position to its model
		readonly byte[] recordBytes = new byte[GameAddresses.PickupModel + 2 - GameAddresses.PickupPosition];
		readonly int[] entries = new int[GameAddresses.CollectedPickupCount];
		readonly List<CollectedPickup> newOnes = new List<CollectedPickup>();
		int index;
		bool hasValue;

		/// <summary>How many pickups were collected since the last read: 0 after a failed or untrusted read, and on the first.</summary>
		public int Count { get; private set; }

		/// <summary>The pickups collected since the last read whose entries are still in the list.</summary>
		public IReadOnlyList<CollectedPickup> New => newOnes;

		/// <summary>The next read only takes the list in, as after the game was lost.</summary>
		public void Forget() => hasValue = false;

		/// <summary>
		/// Reads the list. Untrusted (just after a save load, which brings the save's list) takes it in without counting
		/// anything. False when it could not be read or did not hold together; then nothing changes.
		/// </summary>
		public bool Update(IGameReader reader, bool trusted)
		{
			Count = 0;
			newOnes.Clear();
			if (!reader.TryReadBytes(GameAddresses.CollectedPickupIndex, block))
				return false;
			int newIndex = BitConverter.ToUInt16(block, 0);
			if (newIndex >= GameAddresses.CollectedPickupCount)
				return false;

			bool count = hasValue && trusted;
			if (count)
				Count = (newIndex - index + GameAddresses.CollectedPickupCount) % GameAddresses.CollectedPickupCount;
			for (int i = 0; i < entries.Length; i++)
			{
				int handle = BitConverter.ToInt32(block, ListOffset + i * 4);
				if (count && Count > 0 && handle != 0 && handle != entries[i])
					newOnes.Add(Read(reader, handle));
				entries[i] = handle;
			}
			index = newIndex;
			hasValue = true;
			return true;
		}

		CollectedPickup Read(IGameReader reader, int handle)
		{
			int slot = handle & 0xFFFF;
			if (slot >= GameAddresses.PickupCount
				|| !reader.TryReadBytes(GameAddresses.Pickups + slot * GameAddresses.PickupRecordSize + GameAddresses.PickupPosition, recordBytes))
				return new CollectedPickup(handle, false, default, 0);
			return new CollectedPickup(handle, true, new Position(
				BitConverter.ToInt16(recordBytes, 0) / 8f, BitConverter.ToInt16(recordBytes, 2) / 8f, BitConverter.ToInt16(recordBytes, 4) / 8f),
				BitConverter.ToInt16(recordBytes, GameAddresses.PickupModel - GameAddresses.PickupPosition));
		}
	}
}
