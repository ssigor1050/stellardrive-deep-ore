using System.Collections.Generic;

namespace DeepOre
{
    public enum MachineKind
    {
        Crusher = 0,
        Concentrator = 1,
        Furnace = 2
    }

    public readonly struct Ingredient
    {
        public readonly uint Id;
        public readonly int Count;

        public Ingredient(uint id, int count)
        {
            Id = id;
            Count = count;
        }
    }

    public sealed class Recipe
    {
        public string Name;
        public MachineKind Kind;
        public Ingredient[] Inputs;
        public Ingredient[] Outputs;
        public float Seconds;

        public bool CanRun(IReadOnlyDictionary<uint, int> contents)
        {
            foreach (Ingredient input in Inputs)
            {
                int have;
                if (!contents.TryGetValue(input.Id, out have) || have < input.Count) return false;
            }
            return true;
        }

        public bool Uses(uint id)
        {
            foreach (Ingredient input in Inputs) if (input.Id == id) return true;
            return false;
        }

        public bool Makes(uint id)
        {
            foreach (Ingredient output in Outputs) if (output.Id == id) return true;
            return false;
        }

        /// <summary>What one run turns into what, for the menus and the documents.</summary>
        public override string ToString()
        {
            List<string> parts = new List<string>();
            foreach (Ingredient input in Inputs) parts.Add(input.Count + " " + Names.Of(input.Id));
            string from = string.Join(" + ", parts);
            parts.Clear();
            foreach (Ingredient output in Outputs) parts.Add(output.Count + " " + Names.Of(output.Id));
            return from + " -> " + string.Join(" + ", parts);
        }
    }

    /// <summary>Every recipe in the mod. The variants that need extra materials come first, so a machine picks them when it can.</summary>
    public static class RecipeBook
    {
        public static readonly Recipe[] All = Build();

        public static List<Recipe> For(MachineKind kind)
        {
            List<Recipe> list = new List<Recipe>();
            foreach (Recipe recipe in All) if (recipe.Kind == kind) list.Add(recipe);
            return list;
        }

        /// <summary>The best recipe this machine can run with what it holds, or null.</summary>
        public static Recipe Best(IReadOnlyDictionary<uint, int> contents, MachineKind kind)
        {
            foreach (Recipe recipe in All)
            {
                if (recipe.Kind != kind) continue;
                if (recipe.CanRun(contents)) return recipe;
            }
            return null;
        }

        private static Recipe[] Build()
        {
            List<Recipe> all = new List<Recipe>();

            foreach (OreFamily family in OreCatalog.All)
            {
                all.Add(new Recipe
                {
                    Name = "Crush " + family.OreName,
                    Kind = MachineKind.Crusher,
                    Inputs = new[] { new Ingredient(family.Ore, 1) },
                    Outputs = new[] { new Ingredient(family.Crushed, 2) },
                    Seconds = 2f
                });
            }

            // Wet concentration doubles the concentrate for one ice. It comes first, so it wins whenever ice is at hand.
            foreach (OreFamily family in OreCatalog.All)
            {
                all.Add(new Recipe
                {
                    Name = "Wash " + family.CrushedName,
                    Kind = MachineKind.Concentrator,
                    Inputs = new[] { new Ingredient(family.Crushed, 2), new Ingredient(Ids.Ice, 1) },
                    Outputs = new[] { new Ingredient(family.Concentrate, 2), new Ingredient(Ids.Slag, 1) },
                    Seconds = 4f
                });
            }

            foreach (OreFamily family in OreCatalog.All)
            {
                all.Add(new Recipe
                {
                    Name = "Concentrate " + family.CrushedName,
                    Kind = MachineKind.Concentrator,
                    Inputs = new[] { new Ingredient(family.Crushed, 2) },
                    Outputs = new[] { new Ingredient(family.Concentrate, 1), new Ingredient(Ids.Slag, 1) },
                    Seconds = 4f
                });
            }

            // A shard is the flux: it doubles the metal from the same concentrate.
            foreach (OreFamily family in OreCatalog.All)
            {
                all.Add(new Recipe
                {
                    Name = "Smelt " + family.ConcentrateName + " with flux",
                    Kind = MachineKind.Furnace,
                    Inputs = new[] { new Ingredient(family.Concentrate, 1), new Ingredient(Ids.Shard, 1) },
                    Outputs = new[] { new Ingredient(family.Material, 2), new Ingredient(Ids.Slag, 1) },
                    Seconds = 6f
                });
            }

            foreach (OreFamily family in OreCatalog.All)
            {
                all.Add(new Recipe
                {
                    Name = "Smelt " + family.ConcentrateName,
                    Kind = MachineKind.Furnace,
                    Inputs = new[] { new Ingredient(family.Concentrate, 1), new Ingredient(Ids.Wood, 1) },
                    Outputs = new[] { new Ingredient(family.Material, 1), new Ingredient(Ids.Slag, 1) },
                    Seconds = 5f
                });
            }

            all.Add(new Recipe
            {
                Name = "Melt slag into glass",
                Kind = MachineKind.Furnace,
                Inputs = new[] { new Ingredient(Ids.Slag, 2), new Ingredient(Ids.Wood, 1) },
                Outputs = new[] { new Ingredient(Ids.Glass, 1) },
                Seconds = 6f
            });

            return all.ToArray();
        }
    }

    /// <summary>Names of everything the chain touches, for status lines and documents.</summary>
    public static class Names
    {
        public static string Of(uint id)
        {
            foreach (OreFamily family in OreCatalog.All)
            {
                if (id == family.Ore) return family.OreName;
                if (id == family.Crushed) return family.CrushedName;
                if (id == family.Concentrate) return family.ConcentrateName;
                if (id == family.Material) return family.MaterialName;
            }
            if (id == Ids.Slag) return "Slag";
            if (id == Ids.Ice) return "Ice";
            if (id == Ids.Wood) return "Wood";
            if (id == Ids.Shard) return "Shard";
            if (id == Ids.Glass) return "Glass";
            return "Item " + id;
        }
    }
}
