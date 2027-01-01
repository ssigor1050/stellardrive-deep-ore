using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using SDModKit.Game;
using Ships.Interface.Model.Parts;
using Ships.Interface.Model.Parts.StateTypes;
using Ships.Interface.Model.Placement;
using Ships.Interface.Model.State;
using Ships.Interface.Services;
using Ships.Interface.Settings;
using UnityEngine;

namespace DeepOre
{
    /// <summary>
    /// Puts everything the game has within reach, so testing a recipe does not start with an hour of mining.
    /// Only the host can use it, and it says plainly what it could not do instead of guessing.
    /// </summary>
    internal static class TestBench
    {
        /// <summary>How many chests one press may add, so a mistake cannot bury the ship.</summary>
        private const int MostChests = 40;

        public static string Report { get; private set; } = "not used yet";

        private static PropertyInfo _allItems;
        private static bool _triedItems;
        private static string _itemProblem;

        /// <summary>Every item the game has, by id. Read by name because the item type lives in another assembly.</summary>
        public static List<uint> Items()
        {
            var ids = new List<uint>();
            var seen = new HashSet<uint>();
            if (!_triedItems)
            {
                _triedItems = true;
                _allItems = typeof(ItemCatalog).GetProperty("All");
                if (_allItems == null) _itemProblem = "ItemCatalog.All is missing";
            }

            int listed = 0;
            try
            {
                var list = _allItems == null ? null : _allItems.GetValue(null) as IEnumerable;
                if (list != null) listed = Collect(list, ids, seen);
            }
            catch (Exception error)
            {
                _itemProblem = "the game's item list threw: " + error.Message;
            }

            if (ids.Count == 0)
            {
                Type itemType = ItemType();
                if (itemType == null)
                {
                    _itemProblem = _itemProblem ?? "the item type cannot be named";
                    return ids;
                }
                try { Collect(Resources.FindObjectsOfTypeAll(itemType), ids, seen); }
                catch (Exception error) { _itemProblem = "the game's items threw: " + error.Message; }
            }

            if (ids.Count == 0)
                _itemProblem = _itemProblem ?? ("the game listed " + listed + " items and none had a usable id");
            return ids;
        }

        private static int Collect(IEnumerable source, List<uint> ids, HashSet<uint> seen)
        {
            int count = 0;
            foreach (object settings in source)
            {
                count++;
                if (settings == null) continue;
                uint id = IdOf(settings);
                if (id != 0 && seen.Add(id)) ids.Add(id);
            }
            return count;
        }

        /// <summary>The id sits behind whichever member the game chose, and is not always the width we expect.</summary>
        private static uint IdOf(object settings)
        {
            return Number(settings, "id", "Id");
        }

        private static uint PartId(object part)
        {
            return Number(part, "Id", "id");
        }

        private static uint Number(object source, params string[] names)
        {
            if (source == null) return 0u;
            try
            {
                Type type = source.GetType();
                foreach (string name in names)
                {
                    PropertyInfo property = type.GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
                    if (property != null) return Convert.ToUInt32(property.GetValue(source));
                    FieldInfo field = type.GetField(name, BindingFlags.Public | BindingFlags.Instance);
                    if (field != null) return Convert.ToUInt32(field.GetValue(source));
                }
            }
            catch { }
            return 0u;
        }

        private static Type ItemType()
        {
            if (_allItems == null) return null;
            Type list = _allItems.PropertyType;
            return list.IsGenericType ? list.GetGenericArguments()[0] : null;
        }

        /// <summary>A chest per few items, each holding whole stacks of everything that fits.</summary>
        public static void Chests(int stacks)
        {
            Report = Build(stacks, false);
        }

        /// <summary>The same, but a ship that already carries test chests is left alone, so reloading a world does not bury it.</summary>
        public static void ChestsOnce(int stacks)
        {
            Report = Build(stacks, true);
        }

        /// <summary>Everything into the player's pockets, for a world with no ship to put chests on.</summary>
        public static void Pockets(int stacks)
        {
            Report = Give(stacks);
        }

        /// <summary>Marks this mod's research as done, so every machine can be built on the first day of a test world.</summary>
        public static void Unlock()
        {
            Report = UnlockInner();
        }

        private static string UnlockInner()
        {
            if (!GameRefs.IsServer) return "only the host can unlock research";

            Type type = FindType("Research.Interface.Model.ResearchNetworkedState") ?? FindType("ResearchNetworkedState");
            if (type == null) return "the game's research state is not reachable";

            object state = null;
            try { state = UnityEngine.Object.FindFirstObjectByType(type); }
            catch { state = null; }
            if (state == null) return "no world is loaded yet";

            MethodInfo done = type.GetMethod("ServerMarkResearchAsDone");
            MethodInfo known = type.GetMethod("IsResearched");
            if (done == null || known == null) return "the research state has no unlock method";

            ushort[] nodes =
            {
                Ids.GeologyResearch, Ids.CrushingResearch, Ids.SmeltingResearch, Ids.ConcentrationResearch,
                Ids.ExtractionResearch, Ids.FluxResearch, Ids.SlagResearch, Ids.ProspectingResearch
            };

            int opened = 0, already = 0;
            foreach (ushort node in nodes)
            {
                try
                {
                    if ((bool)known.Invoke(state, new object[] { node })) { already++; continue; }
                    done.Invoke(state, new object[] { node });
                    opened++;
                }
                catch (Exception error)
                {
                    return "unlocking research failed: " + (error.InnerException ?? error).Message;
                }
            }
            return "opened " + opened + " research nodes" + (already > 0 ? ", " + already + " were already open" : string.Empty);
        }

        private static string Give(int stacks)
        {
            if (!GameRefs.IsServer) return "only the host can hand out items";
            if (stacks <= 0) stacks = 1;
            List<uint> items = Items();
            if (items.Count == 0) return "could not read the item list: " + (_itemProblem ?? "unknown reason");

            int given = 0;
            string first = null;
            foreach (uint item in items)
            {
                int count = stacks * Mathf.Max(1, ItemMove.MaxStack(item));
                if (PlayerAccess.TryGive(item, count, out string error)) given++;
                else if (first == null) first = ItemCatalog.NameOf(item) + ": " + error;
            }
            return "put " + given + " of " + items.Count + " items in your pockets"
                   + (first == null ? string.Empty : ", first refusal was " + first);
        }

        private static string Build(int stacks, bool onlyIfEmpty)
        {
            if (!GameRefs.IsServer) return "only the host can build the test chests";
            if (stacks <= 0) stacks = 1;

            List<uint> items = Items();
            if (items.Count == 0) return "could not read the item list: " + (_itemProblem ?? "unknown reason");

            PartSettings chest = Chest();
            if (chest == null) return "the game has no storage part to copy; " + Give(stacks);

            IShipStateWrite ship = NearestShip(out Vector3 fromShip, out string why);
            if (ship == null) return why;

            if (onlyIfEmpty)
            {
                int stocked = 0;
                try { foreach (StatefulPart part in ship.GetAllStatefulParts<IStoragePart>()) stocked++; }
                catch { stocked = 0; }
                if (stocked >= 6) return "this ship already has " + stocked + " chests, so nothing was built";
            }

            Vector3 player = Quaternion.Inverse(ship.Rotation) * fromShip;
            Vector3 forward = InFront(ship);
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            if (right.sqrMagnitude < 0.01f) right = Vector3.right;
            right.Normalize();

            var left = new Queue<uint>(items);
            int made = 0, placed = 0;
            string problem = null;
            while (left.Count > 0 && made < MostChests)
            {
                Vector3 at = player + forward * (1.8f + (made / 4) * 1.2f) + right * ((made % 4 - 1.5f) * 1.2f);
                HashSet<uint> before = Stocked(ship);
                ushort id = Spawn(ship, chest, at, out problem);
                if (id == 0) id = Appeared(ship, before);
                if (id == 0)
                {
                    problem = problem ?? "the game made no part";
                    break;
                }
                made++;
                placed += Fill(ship, id, left, stacks);
            }

            if (made == 0)
                return "no chest could be placed (" + (problem ?? "unknown reason") + "); " + Give(stacks);

            int leftOver = left.Count;
            string report = "built " + made + " chest" + (made == 1 ? string.Empty : "s") + " in front of you, "
                            + placed + " items in them";
            if (leftOver > 0) report += ", " + leftOver + " items did not fit in " + MostChests + " chests";
            return report;
        }

        /// <summary>The game's own chest, or any part that holds items when a demo build leaves the chest out.</summary>
        private static PartSettings Chest()
        {
            PartSettings named = PartLookup.ByAssetName("StorageChest");
            if (named != null) return named;

            try
            {
                foreach (PartSettings settings in Resources.FindObjectsOfTypeAll<PartSettings>())
                {
                    if (settings == null) continue;
                    try
                    {
                        if (PartStateFactory.BuildDefaultState(settings) is IStoragePart storage && storage.SlotCount > 0)
                            return settings;
                    }
                    catch { }
                }
            }
            catch { }
            return null;
        }

        /// <summary>Puts as much of the queue into one chest as fits, and leaves the rest for the next one.</summary>
        private static int Fill(IShipStateWrite ship, ushort chest, Queue<uint> left, int stacks)
        {
            int placed = 0;
            int rounds = left.Count;
            for (int i = 0; i < rounds; i++)
            {
                uint item = left.Dequeue();
                int want = stacks * Mathf.Max(1, ItemMove.MaxStack(item));
                if (want <= 0) continue;
                int added = Slots.Add(ship, chest, item, want);
                placed += added;
                if (added < want) left.Enqueue(item);
            }
            return placed;
        }

        private static ushort Spawn(IShipStateWrite ship, PartSettings settings, Vector3 coord, out string problem)
        {
            problem = null;
            MethodInfo add = ship.GetType().GetMethod("AddStatefulPart",
                new[] { typeof(PartSettings), typeof(IPartPlacement) });
            if (add == null)
            {
                problem = "the game does not let mods place parts (" + ship.GetType().Name + " has no AddStatefulPart)";
                return 0;
            }
            try
            {
                var placement = new FloatingPartPlacement(coord, PartOrientation.Forward, PartOrientation.Up);
                return (ushort)add.Invoke(ship, new object[] { settings, placement });
            }
            catch (Exception error)
            {
                problem = "placing a chest failed: " + (error.InnerException ?? error).Message;
                return 0;
            }
        }

        /// <summary>The ids of the chests the ship already has, so a part that appears afterwards can be found.</summary>
        private static HashSet<uint> Stocked(IShipStateWrite ship)
        {
            var ids = new HashSet<uint>();
            try
            {
                foreach (object part in ship.GetAllStatefulParts<IStoragePart>())
                {
                    uint id = PartId(part);
                    if (id != 0) ids.Add(id);
                }
            }
            catch { }
            return ids;
        }

        /// <summary>The chest that was not there a moment ago. The game sometimes places a part but reports no id.</summary>
        private static ushort Appeared(IShipStateWrite ship, HashSet<uint> before)
        {
            ushort found = 0;
            try
            {
                foreach (object part in ship.GetAllStatefulParts<IStoragePart>())
                {
                    uint id = PartId(part);
                    if (id != 0 && !before.Contains(id)) found = (ushort)id;
                }
            }
            catch { }
            return found;
        }

        /// <summary>The ship closest to the player, which is the one the chests are built on.</summary>
        private static IShipStateWrite NearestShip(out Vector3 fromShip, out string why)
        {
            fromShip = Vector3.zero;
            why = null;
            if (!PlayerAccess.TryGetLocalSpace(out uint spaceId, out Vector3 player))
            {
                why = "the player is not in a place with ships";
                return null;
            }

            IShipsServerProvider provider = Provider();
            if (provider == null)
            {
                why = "the game's ship list is not reachable";
                return null;
            }

            IShipStateWrite best = null;
            float nearest = float.MaxValue;
            try
            {
                foreach (IShipStateWrite ship in provider.GetAllShipsWriteInSpace(spaceId))
                {
                    if (ship == null) continue;
                    float distance = (ship.Position - player).sqrMagnitude;
                    if (distance >= nearest) continue;
                    nearest = distance;
                    best = ship;
                }
            }
            catch (Exception error)
            {
                why = "could not list the ships: " + error.Message;
                return null;
            }

            if (best == null)
            {
                why = "no ship is in this place, so there is nothing to build chests on";
                return null;
            }
            if (nearest > 100f * 100f)
            {
                why = "the nearest ship is " + Mathf.RoundToInt(Mathf.Sqrt(nearest)) + " m away, too far to build next to you";
                return null;
            }

            fromShip = player - best.Position;
            return best;
        }

        private static IShipsServerProvider Provider()
        {
            IShipsServerProvider direct = GameRefs.Service<IShipsServerProvider>();
            if (direct != null) return direct;

            Type type = FindType("Ships.ShipsServerTracker");
            if (type == null) return null;
            try { return UnityEngine.Object.FindFirstObjectByType(type) as IShipsServerProvider; }
            catch { return null; }
        }

        private static Type FindType(string name)
        {
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type type = assembly.GetType(name, false);
                if (type != null) return type;
            }
            return null;
        }

        /// <summary>Which way to lay the row, so the chests stand in front of the player rather than behind them.</summary>
        private static Vector3 InFront(IShipStateWrite ship)
        {
            Camera camera = GameRefs.PlayerCamera;
            if (camera == null) return Vector3.forward;
            Vector3 look = Quaternion.Inverse(ship.Rotation) * camera.transform.forward;
            look.y = 0f;
            return look.sqrMagnitude < 0.01f ? Vector3.forward : look.normalized;
        }
    }
}
