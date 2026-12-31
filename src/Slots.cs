using System;
using System.Collections.Generic;
using System.Reflection;
using SDModKit.Game;
using Ships.Interface.Model.Parts;
using Ships.Interface.Model.Parts.State;
using Ships.Interface.Model.State;
using Ships.Interface.Model.Parts.StateTypes;

namespace DeepOre
{
    /// <summary>
    /// Item slots of a part, reached without naming the game's slot type at compile time.
    /// The mod is built against the assemblies every mod ships with, so the slot type is taken from the interface.
    /// </summary>
    internal static class Slots
    {
        private static bool _tried;
        private static bool _ready;
        private static string _problem;

        private static Type _slotType;
        private static PropertyInfo _hasItem;
        private static PropertyInfo _itemId;
        private static PropertyInfo _quantity;
        private static MethodInfo _getSlot;
        private static MethodInfo _withSlot;

        public static string Problem => _problem;
        public static bool Ready => Ensure();

        private static bool Ensure()
        {
            if (_tried) return _ready;
            _tried = true;
            try
            {
                _withSlot = typeof(IStoragePart).GetMethod("WithUpdatedSlot");
                _getSlot = typeof(IStoragePart).GetMethod("GetSlot");
                if (_withSlot == null || _getSlot == null)
                {
                    _problem = "the game's storage interface has no slot methods";
                    return false;
                }
                ParameterInfo[] parameters = _withSlot.GetParameters();
                if (parameters.Length != 2)
                {
                    _problem = "WithUpdatedSlot takes " + parameters.Length + " arguments, not 2";
                    return false;
                }
                _slotType = parameters[1].ParameterType;
                _hasItem = _slotType.GetProperty("HasItem");
                _itemId = _slotType.GetProperty("ItemId");
                _quantity = _slotType.GetProperty("Quantity");
                if (_hasItem == null || _itemId == null || _quantity == null)
                {
                    _problem = "a slot of " + _slotType.Name + " has no HasItem, ItemId and Quantity";
                    return false;
                }
                _ready = true;
            }
            catch (Exception error)
            {
                _problem = error.GetType().Name + ": " + error.Message;
            }
            return _ready;
        }

        public static int Count(IShipStateWrite ship, ushort partId, uint itemId)
        {
            IStoragePart storage = Storage(ship, partId);
            return storage == null ? 0 : ItemMove.Count(storage, itemId);
        }

        public static Dictionary<uint, int> Contents(IShipStateWrite ship, ushort partId)
        {
            IStoragePart storage = Storage(ship, partId);
            return storage == null ? new Dictionary<uint, int>() : ItemMove.Contents(storage);
        }

        public static IStoragePart Storage(IShipStateWrite ship, ushort partId)
        {
            StatefulPart part;
            if (ship == null || !ship.TryGetStatefulPart(partId, out part) || part == null) return null;
            return part.State as IStoragePart;
        }

        /// <summary>Puts items in. Returns how many went in.</summary>
        public static int Add(IShipStateWrite ship, ushort partId, uint itemId, int count)
        {
            if (!Ensure() || count <= 0) return 0;
            IStoragePart storage = Storage(ship, partId);
            if (storage == null) return 0;
            int max = ItemMove.MaxStack(itemId);
            if (max <= 0) return 0;
            int left = count;
            for (byte slot = 0; slot < storage.SlotCount && left > 0; slot++)
            {
                object current = _getSlot.Invoke(storage, new object[] { slot });
                bool has = (bool)_hasItem.GetValue(current);
                uint held = (uint)_itemId.GetValue(current);
                int quantity = (int)(byte)_quantity.GetValue(current);
                if (has && held != itemId) continue;
                int space = max - (has ? quantity : 0);
                if (space <= 0) continue;
                int moved = Math.Min(space, left);
                object updated = Activator.CreateInstance(_slotType);
                _hasItem.SetValue(updated, true);
                _itemId.SetValue(updated, itemId);
                _quantity.SetValue(updated, (byte)(quantity + moved));
                storage = (IStoragePart)_withSlot.Invoke(storage, new object[] { slot, updated });
                left -= moved;
            }
            if (left == count) return 0;
            ship.UpdatePartState(partId, storage);
            return count - left;
        }

        /// <summary>Takes items out. Returns how many came out.</summary>
        public static int Take(IShipStateWrite ship, ushort partId, uint itemId, int count)
        {
            if (count <= 0) return 0;
            IStoragePart storage = Storage(ship, partId);
            if (storage == null) return 0;
            IStoragePart sink = new StorageState();
            int moved = ItemMove.Move(ref storage, ref sink, count, id => id == itemId);
            if (moved > 0) ship.UpdatePartState(partId, storage);
            return moved;
        }
    }
}
