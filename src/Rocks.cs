using System;
using System.Collections.Generic;
using System.Reflection;
using SDModKit.Game;
using UnityEngine;

namespace DeepOre
{
    /// <summary>
    /// The game's rocks, reached by name because their assembly is not one mods are built against.
    /// Everything here answers false instead of throwing, so a missing field leaves the world as it was.
    /// </summary>
    internal static class Rocks
    {
        private const string TypeName = "Planets.Objects.MinablePlanetObject";

        /// <summary>One rock, as much as the mod needs to know about it.</summary>
        internal struct Rock
        {
            public object Object;
            public Vector3 Position;
            public uint ItemId;
            public string Label;
            public int Amount;
            public float Distance;
        }

        private static bool _tried;
        private static bool _ready;
        private static string _problem;
        private static string _removeProblem;

        internal static Type RockType;
        internal static FieldInfo DropRate;
        internal static FieldInfo Item;
        internal static FieldInfo AmountMin;
        internal static FieldInfo AmountMax;
        internal static MemberInfo SettingsId;

        private static MethodInfo _findAll;
        private static MethodInfo _itemById;
        private static PropertyInfo _label;

        public static string Problem => _problem ?? _removeProblem;

        public static bool Ready
        {
            get
            {
                Ensure();
                return _ready;
            }
        }

        public static bool Ensure()
        {
            if (_tried) return _ready;
            _tried = true;
            try
            {
                RockType = FindType(TypeName);
                if (RockType == null) { _problem = TypeName + " not found"; return false; }

                DropRate = RockType.GetField("dropRate", BindingFlags.Public | BindingFlags.Instance);
                if (DropRate == null) { _problem = "no dropRate field"; return false; }
                Type rate = DropRate.FieldType;
                Item = rate.GetField("item", BindingFlags.Public | BindingFlags.Instance);
                AmountMin = rate.GetField("amountMin", BindingFlags.Public | BindingFlags.Instance);
                AmountMax = rate.GetField("amountMax", BindingFlags.Public | BindingFlags.Instance);
                if (Item == null || AmountMin == null || AmountMax == null)
                {
                    _problem = rate.Name + " has no item, amountMin and amountMax";
                    return false;
                }
                SettingsId = (MemberInfo)Item.FieldType.GetProperty("id", BindingFlags.Public | BindingFlags.Instance)
                             ?? Item.FieldType.GetField("id", BindingFlags.Public | BindingFlags.Instance);
                if (SettingsId == null) { _problem = "item settings have no id"; return false; }

                _label = RockType.GetProperty("Label", BindingFlags.Public | BindingFlags.Instance);
                _findAll = typeof(UnityEngine.Object).GetMethod("FindObjectsByType",
                    new[] { typeof(Type), typeof(FindObjectsSortMode) });
                if (_findAll == null) { _problem = "FindObjectsByType(Type, ...) not found"; return false; }

                _ready = true;
            }
            catch (Exception error)
            {
                _problem = error.GetType().Name + ": " + error.Message;
            }
            return _ready;
        }

        public static Type FindType(string name)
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

        /// <summary>A type by its short name, for the ones whose namespace is not known here.</summary>
        public static Type FindSimple(string name)
        {
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] types;
                try { types = assembly.GetTypes(); }
                catch { continue; }
                foreach (Type type in types)
                    if (type.Name == name) return type;
            }
            return null;
        }

        /// <summary>Every rock in the world, whether mined out or not.</summary>
        public static List<object> All()
        {
            var found = new List<object>();
            if (!Ensure()) return found;
            Array rocks;
            try
            {
                rocks = (Array)_findAll.Invoke(null, new object[] { RockType, FindObjectsSortMode.None });
            }
            catch (Exception error)
            {
                _problem = "cannot list rocks: " + error.Message;
                return found;
            }
            if (rocks == null) return found;
            foreach (object rock in rocks)
                if (rock != null) found.Add(rock);
            return found;
        }

        /// <summary>Rocks near a place, nearest first, with what they still hold.</summary>
        public static List<Rock> Near(Vector3 at, float range)
        {
            var near = new List<Rock>();
            foreach (object rock in All())
            {
                Component component = rock as Component;
                if (component == null) continue;
                float distance = Vector3.Distance(at, component.transform.position);
                if (distance > range) continue;
                int amount = AmountOf(rock);
                if (amount <= 0) continue;
                near.Add(new Rock
                {
                    Object = rock,
                    Position = component.transform.position,
                    ItemId = ItemOf(rock),
                    Label = LabelText(rock, component),
                    Amount = amount,
                    Distance = distance
                });
            }
            near.Sort((a, b) => a.Distance.CompareTo(b.Distance));
            return near;
        }

        public static uint ItemOf(object rock)
        {
            if (!Ensure() || rock == null) return 0;
            try
            {
                object rate = DropRate.GetValue(rock);
                object settings = rate == null ? null : Item.GetValue(rate);
                if (settings == null) return 0;
                object value = SettingsId is PropertyInfo property
                    ? property.GetValue(settings)
                    : ((FieldInfo)SettingsId).GetValue(settings);
                return value == null ? 0 : Convert.ToUInt32(value);
            }
            catch { return 0; }
        }

        public static int AmountOf(object rock)
        {
            if (!Ensure() || rock == null) return 0;
            try
            {
                object rate = DropRate.GetValue(rock);
                if (rate == null) return 0;
                int min = (int)AmountMin.GetValue(rate);
                int max = (int)AmountMax.GetValue(rate);
                return Mathf.Max(min, max);
            }
            catch { return 0; }
        }

        /// <summary>An item's settings by id. Reached by name because their type lives in an assembly mods do not build against.</summary>
        public static object SettingsOf(uint id)
        {
            if (!Ensure()) return null;
            if (_itemById == null)
                _itemById = typeof(ItemCatalog).GetMethod("ById", new[] { typeof(uint) });
            if (_itemById == null) { _problem = "ItemCatalog.ById not found"; return null; }
            try { return _itemById.Invoke(null, new object[] { id }); }
            catch (Exception error) { _problem = "no item " + id + ": " + error.Message; return null; }
        }

        /// <summary>Makes the rock give a different item, in the amount it holds.</summary>
        public static bool SetDrop(object rock, object settings, int amount)
        {
            if (!Ensure() || rock == null || settings == null) return false;
            try
            {
                object rate = DropRate.GetValue(rock);
                if (rate == null) return false;
                int left = Mathf.Max(0, amount);
                Item.SetValue(rate, settings);
                AmountMin.SetValue(rate, left);
                AmountMax.SetValue(rate, left);
                DropRate.SetValue(rock, rate);
                return true;
            }
            catch (Exception error)
            {
                _problem = "cannot set the drop: " + error.Message;
                return false;
            }
        }

        /// <summary>A name for one rock that stays the same between sessions, so its grade never changes.</summary>
        public static string Key(object rock)
        {
            if (rock == null) return string.Empty;
            Component component = rock as Component;
            if (component == null) return string.Empty;
            Vector3 at = component.transform.position;
            return LabelText(rock, component) + "@" + Mathf.RoundToInt(at.x) + "," + Mathf.RoundToInt(at.y) + "," + Mathf.RoundToInt(at.z);
        }

        /// <summary>Leaves the rock holding this much, so a player who mines it by hand gets the rest.</summary>
        public static bool SetAmount(object rock, int amount)
        {
            if (!Ensure() || rock == null) return false;
            try
            {
                object rate = DropRate.GetValue(rock);
                if (rate == null) return false;
                int left = Mathf.Max(0, amount);
                AmountMin.SetValue(rate, left);
                AmountMax.SetValue(rate, left);
                DropRate.SetValue(rock, rate);
                return true;
            }
            catch (Exception error)
            {
                _problem = "cannot set the amount: " + error.Message;
                return false;
            }
        }

        /// <summary>
        /// Takes the rock out of the world the way the game does when a player finishes mining it.
        /// The server removes it; every client then switches off its copy. False when that is not possible here.
        /// </summary>
        public static bool TryRemove(object rock)
        {
            if (!Ensure() || rock == null) return false;
            Component component = rock as Component;
            if (component == null) return false;
            try
            {
                Type reference = FindSimple("PlanetObjectReference");
                if (reference == null) { _removeProblem = "PlanetObjectReference not found"; return false; }
                Component marker = component.GetComponent(reference);
                if (marker == null) { _removeProblem = "rock has no reference"; return false; }
                PropertyInfo idProperty = reference.GetProperty("Id");
                object id = idProperty == null ? null : idProperty.GetValue(marker);
                if (id == null) { _removeProblem = "rock has no id"; return false; }

                if (Destroy(id))
                {
                    ((Behaviour)component).enabled = false;
                    return true;
                }
                return false;
            }
            catch (Exception error)
            {
                _removeProblem = "cannot remove a rock: " + error.Message;
                return false;
            }
        }

        private static bool Destroy(object id)
        {
            Type trackerType = FindSimple("PlanetsServerTracker");
            if (trackerType == null) { _removeProblem = "PlanetsServerTracker not found"; return false; }
            MethodInfo service = null;
            foreach (MethodInfo method in typeof(GameRefs).GetMethods(BindingFlags.Public | BindingFlags.Static))
                if (method.Name == "Service" && method.IsGenericMethodDefinition && method.GetParameters().Length == 0) { service = method; break; }
            if (service == null) { _removeProblem = "GameRefs.Service not found"; return false; }

            object tracker = service.MakeGenericMethod(trackerType).Invoke(null, null);
            if (tracker == null) { _removeProblem = "no planet tracker"; return false; }

            PropertyInfo planetOf = id.GetType().GetProperty("PlanetId");
            if (planetOf == null) { _removeProblem = "id has no PlanetId"; return false; }
            object planetId = planetOf.GetValue(id);

            MethodInfo getPlanet = trackerType.GetMethod("GetPlanetServer");
            if (getPlanet == null) { _removeProblem = "no GetPlanetServer"; return false; }
            object planet = getPlanet.Invoke(tracker, new[] { planetId });
            if (planet == null) { _removeProblem = "planet not found"; return false; }

            string kind = id.GetType().Name;
            string name;
            string field;
            switch (kind)
            {
                case "DenseObjectId": name = "MineDenseObject"; field = "PlacedObjectId"; break;
                case "HotspotObjectId": name = "DestroyHotspotObject"; field = "PlacedObjectId"; break;
                case "StaticObjectId": name = "DestroyStaticObject"; field = "Index"; break;
                case "AsteroidResourcePlanetObjectId": name = "DestroyAsteroidResource"; field = "ResourceId"; break;
                default: _removeProblem = "unknown rock kind " + kind; return false;
            }
            MethodInfo call = planet.GetType().GetMethod(name);
            PropertyInfo argument = id.GetType().GetProperty(field);
            if (call == null || argument == null) { _removeProblem = name + " or " + field + " not found"; return false; }
            call.Invoke(planet, new[] { argument.GetValue(id) });
            return true;
        }

        private static string LabelText(object rock, Component component)
        {
            string label = string.Empty;
            try { label = _label == null ? string.Empty : (string)_label.GetValue(rock) ?? string.Empty; }
            catch { }
            return label.Length > 0 ? label : component.name;
        }
    }
}
