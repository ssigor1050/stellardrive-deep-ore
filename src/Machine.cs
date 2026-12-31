using System;
using System.Collections.Generic;
using SDModKit.Content;
using SDModKit.Game;
using Ships.Interface.Model.State;
using UnityEngine;

namespace DeepOre
{
    /// <summary>
    /// A machine that takes ingredients from the chests standing next to it, works on them for a while,
    /// and hands the result back to those chests.
    /// </summary>
    public abstract class Machine : PartBehaviour
    {
        public abstract MachineKind Kind { get; }
        public abstract string Title { get; }

        private const int Budget = 40;
        private const float PullEvery = 0.5f;

        public override void ServerTick(ContentPart part, float deltaTime)
        {
            if (!part.Valid || part.Ship == null) return;
            if (Slots.Storage(part.Ship, part.PartId) == null) return;

            // Finished goods leave first, so the machine never jams on its own output.
            Neighbours.Push(part, id => !IsInput(id), Budget);

            string running = part.Config.GetString("recipe", string.Empty);
            if (running.Length == 0)
            {
                Recipe recipe = RecipeBook.Best(Slots.Contents(part.Ship, part.PartId), Kind);
                if (recipe == null)
                {
                    if (Time.time > NextPull(part))
                    {
                        Neighbours.Pull(part, IsInput, Budget);
                        MarkPull(part);
                    }
                    part.Config.Set("progress", 0f);
                    return;
                }
                if (!TakeInputs(part, recipe)) return;
                running = recipe.Name;
                part.Config.Set("recipe", running);
                part.Config.Set("seconds", recipe.Seconds);
                part.Config.Set("progress", 0f);
            }

            float seconds = part.Config.GetFloat("seconds", 1f);
            float progress = part.Config.GetFloat("progress", 0f) + deltaTime;
            if (progress < seconds)
            {
                part.Config.Set("progress", progress);
                return;
            }

            Recipe done = Find(running);
            if (done != null)
            {
                foreach (Ingredient output in done.Outputs)
                    Slots.Add(part.Ship, part.PartId, output.Id, output.Count);
            }
            part.Config.Set("recipe", string.Empty);
            part.Config.Set("progress", 0f);
            Neighbours.Push(part, id => !IsInput(id), Budget);
        }

        public override string Status(ContentPart part)
        {
            string running = part.Config.GetString("recipe", string.Empty);
            if (running.Length == 0) return "Waiting for materials";
            float seconds = part.Config.GetFloat("seconds", 1f);
            float progress = part.Config.GetFloat("progress", 0f);
            int percent = Mathf.Clamp(Mathf.RoundToInt(seconds <= 0f ? 0f : progress / seconds * 100f), 0, 100);
            return running + " " + percent + "%";
        }

        public override string ConfigTitle(ContentPart part) => Title;

        public override void DescribeConfig(ContentPart part, List<ConfigRow> rows)
        {
            rows.Add(new ConfigRow { Section = "Machine", Label = "Doing", Value = Status(part) });
            Dictionary<uint, int> contents = Slots.Contents(part.Ship, part.PartId);
            if (contents.Count == 0)
            {
                rows.Add(new ConfigRow { Section = "Holds", Label = "Nothing", Value = "Put a chest next to it" });
            }
            else
            {
                foreach (KeyValuePair<uint, int> pair in contents)
                    rows.Add(new ConfigRow { Section = "Holds", Label = Names.Of(pair.Key), Value = pair.Value.ToString() });
            }
            foreach (Recipe recipe in RecipeBook.For(Kind))
                rows.Add(new ConfigRow { Section = "Can make", Label = recipe.Name, Value = recipe.Seconds + " s" });
        }

        private static Recipe Find(string name)
        {
            foreach (Recipe recipe in RecipeBook.All) if (recipe.Name == name) return recipe;
            return null;
        }

        private bool IsInput(uint id)
        {
            foreach (Recipe recipe in RecipeBook.All)
            {
                if (recipe.Kind != Kind) continue;
                if (recipe.Uses(id)) return true;
            }
            return false;
        }

        private static bool TakeInputs(ContentPart part, Recipe recipe)
        {
            foreach (Ingredient input in recipe.Inputs)
                if (Slots.Count(part.Ship, part.PartId, input.Id) < input.Count) return false;
            foreach (Ingredient input in recipe.Inputs)
            {
                int taken = Slots.Take(part.Ship, part.PartId, input.Id, input.Count);
                if (taken < input.Count)
                {
                    if (taken > 0) Slots.Add(part.Ship, part.PartId, input.Id, taken);
                    return false;
                }
            }
            return true;
        }

        private static readonly Dictionary<uint, float> PullTimes = new Dictionary<uint, float>();

        private static float NextPull(ContentPart part)
        {
            float at;
            return PullTimes.TryGetValue(Key(part), out at) ? at : 0f;
        }

        private static void MarkPull(ContentPart part) => PullTimes[Key(part)] = Time.time + PullEvery;

        private static uint Key(ContentPart part) => part.ShipId * 100000u + part.PartId;

        public static void Forget()
        {
            PullTimes.Clear();
        }
    }

    public sealed class Crusher : Machine
    {
        public override MachineKind Kind => MachineKind.Crusher;
        public override string Title => "Crusher";
    }

    public sealed class Concentrator : Machine
    {
        public override MachineKind Kind => MachineKind.Concentrator;
        public override string Title => "Concentrator";
    }

    public sealed class Furnace : Machine
    {
        public override MachineKind Kind => MachineKind.Furnace;
        public override string Title => "Furnace";
    }
}
