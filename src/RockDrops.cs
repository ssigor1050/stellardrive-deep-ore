using System;
using System.Collections.Generic;
using System.Reflection;
using SDModKit.Game;
using UnityEngine;

namespace DeepOre
{
    /// <summary>
    /// Makes rocks give ore instead of finished metal, and decides how much each rock holds.
    /// The game's rock type lives in an assembly mods are not built against, so every field here is reached by name.
    /// Anything unexpected leaves the rock exactly as it was.
    /// </summary>
    internal static class RockDrops
    {
        private const string TypeName = "Planets.Objects.MinablePlanetObject";

        private static bool _tried;
        private static bool _ready;
        private static string _problem;

        private static Type _rock;
        private static FieldInfo _dropRate;
        private static FieldInfo _item;
        private static FieldInfo _amountMin;
        private static FieldInfo _amountMax;
        private static PropertyInfo _label;
        private static MethodInfo _findAll;
        private static PropertyInfo _settingsId;
        private static MethodInfo _itemById;
        private static readonly HashSet<int> Done = new HashSet<int>();
        private static readonly Dictionary<string, int> _seen = new Dictionary<string, int>();

        public static string Problem => _problem;
        public static int Changed { get; private set; }
        public static int Skipped { get; private set; }

        public static IReadOnlyDictionary<string, int> Seen => _seen;

        public static bool Ready
        {
            get
            {
                Ensure();
                return _ready;
            }
        }

        public static void Forget()
        {
            Done.Clear();
            Changed = 0;
            Skipped = 0;
        }

        private static bool Ensure()
        {
            if (_tried) return _ready;
            _tried = true;
            try
            {
                _rock = FindType(TypeName);
                if (_rock == null) { _problem = TypeName + " not found"; return false; }

                _dropRate = _rock.GetField("dropRate", BindingFlags.Public | BindingFlags.Instance);
                if (_dropRate == null) { _problem = "no dropRate field"; return false; }
                Type rate = _dropRate.FieldType;
                _item = rate.GetField("item", BindingFlags.Public | BindingFlags.Instance);
                _amountMin = rate.GetField("amountMin", BindingFlags.Public | BindingFlags.Instance);
                _amountMax = rate.GetField("amountMax", BindingFlags.Public | BindingFlags.Instance);
                if (_item == null || _amountMin == null || _amountMax == null)
                {
                    _problem = rate.Name + " has no item, amountMin and amountMax";
                    return false;
                }
                _settingsId = _item.FieldType.GetProperty("id", BindingFlags.Public | BindingFlags.Instance);
                if (_settingsId == null) { _problem = "item settings have no id"; return false; }

                _label = _rock.GetProperty("Label", BindingFlags.Public | BindingFlags.Instance);
                _findAll = typeof(UnityEngine.Object).GetMethod("FindObjectsByType",
                    new[] { typeof(Type), typeof(FindObjectsSortMode) });
                if (_findAll == null) { _problem = "FindObjectsByType(Type, ...) not found"; return false; }

                _itemById = typeof(ItemCatalog).GetMethod("ById", new[] { typeof(uint) });
                if (_itemById == null) { _problem = "ItemCatalog.ById not found"; return false; }

                _ready = true;
            }
            catch (Exception error)
            {
                _problem = error.GetType().Name + ": " + error.Message;
            }
            return _ready;
        }

        private static Type FindType(string name)
        {
            Type type = Type.GetType(name);
            if (type != null) return type;
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                type = assembly.GetType(name);
                if (type != null) return type;
            }
            return null;
        }

        /// <summary>Rewrites the rocks that have not been seen yet. Returns how many rocks now hold ore.</summary>
        public static int Apply()
        {
            if (!Ensure()) return Changed;
            Array rocks;
            try
            {
                rocks = (Array)_findAll.Invoke(null, new object[] { _rock, FindObjectsSortMode.None });
            }
            catch (Exception error)
            {
                _problem = "cannot list rocks: " + error.Message;
                return Changed;
            }
            if (rocks == null) return Changed;

            foreach (object rock in rocks)
            {
                if (rock == null) continue;
                int id = 0;
                try { id = ((Component)rock).GetInstanceID(); } catch { }
                if (id != 0 && Done.Contains(id)) continue;
                bool changed = false;
                try { changed = Rewrite(rock); }
                catch (Exception error) { _problem = error.GetType().Name + ": " + error.Message; }
                if (id != 0) Done.Add(id);
                if (changed) Changed++; else Skipped++;
            }
            return Changed;
        }

        private static bool Rewrite(object rock)
        {
            object rate = _dropRate.GetValue(rock);
            if (rate == null) return false;
            object settings = _item.GetValue(rate);
            if (settings == null) return false;

            uint material = (uint)_settingsId.GetValue(settings);
            string name = ItemCatalog.NameOf(material) ?? string.Empty;
            OreFamily family = OreCatalog.ForMaterial(material) ?? OreCatalog.ForMaterialName(name);
            if (family == null)
            {
                Note("kept " + name);
                return false;
            }

            object ore = _itemById.Invoke(null, new object[] { family.Ore });
            if (ore == null)
            {
                Note("missing " + family.OreName);
                return false;
            }

            int reserve = Richness.Reserve(Richness.OfId(Key(rock)));
            _item.SetValue(rate, ore);
            _amountMin.SetValue(rate, reserve);
            _amountMax.SetValue(rate, reserve);
            _dropRate.SetValue(rock, rate);
            Note(family.OreName);
            return true;
        }

        private static string Key(object rock)
        {
            string label = string.Empty;
            Vector3 at = Vector3.zero;
            try
            {
                label = (_label == null ? string.Empty : (string)_label.GetValue(rock)) ?? string.Empty;
                at = ((Component)rock).transform.position;
            }
            catch { }
            return label + "@" + Mathf.RoundToInt(at.x) + "," + Mathf.RoundToInt(at.y) + "," + Mathf.RoundToInt(at.z);
        }

        private static void Note(string what)
        {
            int count;
            _seen.TryGetValue(what, out count);
            _seen[what] = count + 1;
        }
    }
}
