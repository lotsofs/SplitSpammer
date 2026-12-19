using System;

namespace LiveSplit.UI.Components.SplitSpammer
{
	/// <summary>
	/// Whether a ped is in a vehicle, as the game's script command IS_CHAR_IN_ANY_CAR (0x00DF) tests it: the ped's in-vehicle
	/// flag set (seen following CJ and OG Loc in and out, 2026-12-19) and its vehicle pointer not null. The ped is CJ, or a script character
	/// whose handle is in an SCM global, looked up in the ped pool. Current is 1 in a vehicle, 0 not, and -1 while there is
	/// no such ped (no handle, a freed slot, the main menu). The first read and a read after a gap count as unchanged; a
	/// failed read leaves the values alone.
	/// </summary>
	public class PedInVehicleWatcher : Watcher
	{
		const int NoPed = -1;

		// Null for CJ; otherwise the module offset of the SCM global that holds the ped's handle
		readonly int? handleOffset;
		readonly byte[] four = new byte[4];
		bool hasValue;

		public int Old { get; private set; }
		public int Current { get; private set; }

		/// <param name="handleOffset">Null for CJ; otherwise where the handle is</param>
		internal PedInVehicleWatcher(int? handleOffset)
		{
			this.handleOffset = handleOffset;
		}

		internal override void Update(IGameReader reader, bool afterGap)
		{
			Old = Current;
			if (!TryRead(reader, out int value))
			{
				Changed = false;
				return;
			}
			Current = value;
			if (!hasValue || afterGap)
				Old = Current;
			Changed = Old != Current;
			hasValue = true;
		}

		bool TryRead(IGameReader reader, out int value)
		{
			value = NoPed;
			uint ped;
			if (handleOffset == null)
			{
				if (!reader.TryReadInt(GameAddresses.PlayerPed, out int player))
					return false;
				ped = (uint)player;
			}
			else
			{
				if (!reader.TryReadInt(handleOffset.Value, out int handle))
					return false;
				bool? found = TryFindPed(reader, handle, out ped);
				if (found == null)
					return false;
				if (found == false)
					return true;
			}
			if (ped == 0)
				return true;
			if (!reader.TryReadAbsoluteBytes(ped + (long)GameAddresses.PedFlags, four))
				return false;
			bool flag = (BitConverter.ToUInt32(four, 0) & GameAddresses.PedInVehicleFlag) != 0;
			if (!reader.TryReadAbsoluteBytes(ped + (long)GameAddresses.PedVehicle, four))
				return false;
			value = flag && BitConverter.ToUInt32(four, 0) != 0 ? 1 : 0;
			return true;
		}

		// CPool::GetAt: the slot is the handle shifted right 8, in use by this ped while its byte in the byte map equals the
		// handle's low byte. False when there is no such ped, null when a read failed.
		static bool? TryFindPed(IGameReader reader, int handle, out uint ped)
		{
			ped = 0;
			if (handle <= 0)
				return false;
			if (!reader.TryReadInt(GameAddresses.PedPool, out int pool) || pool == 0)
				return pool == 0 ? (bool?)false : null;
			var header = new byte[12];
			if (!reader.TryReadAbsoluteBytes((uint)pool, header))
				return null;
			uint objects = BitConverter.ToUInt32(header, 0);
			uint byteMap = BitConverter.ToUInt32(header, 4);
			int size = BitConverter.ToInt32(header, 8);
			int slot = handle >> 8;
			if (slot >= size)
				return false;
			var id = new byte[1];
			if (!reader.TryReadAbsoluteBytes(byteMap + (long)slot, id))
				return null;
			if (id[0] != (handle & 0xFF))
				return false;
			ped = objects + (uint)(slot * GameAddresses.PedSize);
			return true;
		}
	}
}
