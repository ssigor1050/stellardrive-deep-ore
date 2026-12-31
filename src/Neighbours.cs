using System;
using System.Collections.Generic;
using SDModKit.Content;
using SDModKit.Game;
using Ships.Interface.Model.Parts;
using Ships.Interface.Model.Parts.StateTypes;
using Ships.Interface.Model.State;
using UnityEngine;

namespace DeepOre
{
    /// <summary>
    /// The chests and silos standing next to a machine. Items come in from them and finished goods go back out,
    /// so a machine needs no pipes of its own and cannot shuffle items with another machine.
    /// </summary>
    internal static class Neighbours
    {
        public const float Reach = 2.5f;

        public static List<ushort> Around(ContentPart part)
        {
            List<ushort> found = new List<ushort>();
            if (part.Ship == null) return found;
            Vector3 mine = part.LocalPosition;
            foreach (StatefulPart other in part.Ship.StatefulParts)
            {
                if (other == null || other.Id == part.PartId) continue;
                if (!(other.State is IStoragePart)) continue;
                if (ContentRegistry.PartDef(other.Id) != null) continue;
                Vector3 at = other.LocalPosition;
                float dx = at.x - mine.x, dy = at.y - mine.y, dz = at.z - mine.z;
                if (dx * dx + dy * dy + dz * dz > Reach * Reach) continue;
                found.Add(other.Id);
            }
            return found;
        }

        /// <summary>Takes matching items from the chests next door.</summary>
        public static int Pull(ContentPart part, Func<uint, bool> allowed, int budget)
        {
            int moved = 0;
            foreach (ushort id in Around(part))
            {
                if (moved >= budget) break;
                moved += ItemMove.Transfer(part.Ship, id, part.PartId, budget - moved, allowed);
            }
            return moved;
        }

        /// <summary>Hands matching items to the chests next door. Returns how many left the machine.</summary>
        public static int Push(ContentPart part, Func<uint, bool> allowed, int budget)
        {
            int moved = 0;
            foreach (ushort id in Around(part))
            {
                if (moved >= budget) break;
                moved += ItemMove.Transfer(part.Ship, part.PartId, id, budget - moved, allowed);
            }
            return moved;
        }
    }
}
