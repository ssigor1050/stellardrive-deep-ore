using System;
using System.Collections.Generic;
using SDModKit.Game;
using UnityEngine;

namespace DeepOre
{
    /// <summary>
    /// Makes rocks give ore instead of finished metal, and decides how much each rock holds.
    /// Anything unexpected leaves the rock exactly as it was.
    /// </summary>
    internal static class RockDrops
    {
        private static readonly HashSet<int> Done = new HashSet<int>();
        private static readonly Dictionary<string, int> _seen = new Dictionary<string, int>();

        public static string Problem => Rocks.Problem;
        public static bool Ready => Rocks.Ready;
        public static int Changed { get; private set; }
        public static int Skipped { get; private set; }

        public static IReadOnlyDictionary<string, int> Seen => _seen;

        public static void Forget()
        {
            Done.Clear();
            Changed = 0;
            Skipped = 0;
        }

        /// <summary>Rewrites the rocks that have not been seen yet. Returns how many rocks now hold ore.</summary>
        public static int Apply()
        {
            if (!Rocks.Ready) return Changed;
            foreach (object rock in Rocks.All())
            {
                int id = 0;
                try { id = ((Component)rock).GetInstanceID(); } catch { }
                if (id != 0 && Done.Contains(id)) continue;
                bool changed = false;
                try { changed = Rewrite(rock); }
                catch (Exception error) { Plugin.Log.Error("Deep Ore left a rock alone: " + error.Message); }
                if (id != 0) Done.Add(id);
                if (changed) Changed++; else Skipped++;
            }
            return Changed;
        }

        private static bool Rewrite(object rock)
        {
            uint material = Rocks.ItemOf(rock);
            if (material == 0) return false;

            string name = ItemCatalog.NameOf(material) ?? string.Empty;
            OreFamily family = OreCatalog.ForMaterial(material) ?? OreCatalog.ForMaterialName(name);
            if (family == null)
            {
                Note("kept " + name);
                return false;
            }

            object ore = Rocks.SettingsOf(family.Ore);
            if (ore == null)
            {
                Note("missing " + family.OreName);
                return false;
            }

            int reserve = Richness.Reserve(Richness.OfId(Rocks.Key(rock)));
            if (!Rocks.SetDrop(rock, ore, reserve)) return false;
            Note(family.OreName);
            return true;
        }

        private static void Note(string what)
        {
            _seen.TryGetValue(what, out int count);
            _seen[what] = count + 1;
        }
    }
}
