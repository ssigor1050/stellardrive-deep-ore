using System;
using System.Collections.Generic;
using System.Linq;

namespace DeepOre.Tests
{
    /// <summary>The rules of the chain, checked without the game. Run with dotnet run --project tests.</summary>
    internal static class Tests
    {
        private static int _passed;
        private static readonly List<string> Failed = new List<string>();

        private static void Check(string what, bool ok)
        {
            if (ok) { _passed++; return; }
            Failed.Add(what);
        }

        private static int Main()
        {
            CheckIds();
            CheckNames();
            CheckRecipes();
            CheckYields();
            CheckRichness();
            Report();
            return Failed.Count == 0 ? 0 : 1;
        }

        private static void CheckIds()
        {
            var all = new HashSet<uint>();
            foreach (OreFamily family in OreCatalog.All)
            {
                Check(family.OreName + " ore id is ours", all.Add(family.Ore));
                Check(family.CrushedName + " crushed id is ours", all.Add(family.Crushed));
                Check(family.ConcentrateName + " concentrate id is ours", all.Add(family.Concentrate));
                Check(family.OreName + " ore differs from its metal", family.Ore != family.Material);
                Check(family.OreName + " keeps its material", OreCatalog.ForMaterial(family.Material) == family);
            }
            Check("slag id is ours", all.Add(Ids.Slag));
            Check("ore ids stay above the game's own", all.All(id => id >= 27200));
            Check("ore ids stay below the next mod's block", all.All(id => id < 27300));
            Check("no ore id is a vanilla material", !all.Overlaps(new uint[] { Ids.Iron, Ids.Glass, Ids.Shard, Ids.Aluminum, Ids.Ice, Ids.Wood, Ids.Copper }));
        }

        private static void CheckNames()
        {
            foreach (OreFamily family in OreCatalog.All)
            {
                Check(family.OreName + " has a name", Names.Of(family.Ore) == family.OreName);
                Check(family.CrushedName + " has a name", Names.Of(family.Crushed) == family.CrushedName);
                Check(family.ConcentrateName + " has a name", Names.Of(family.Concentrate) == family.ConcentrateName);
                Check(family.MaterialName + " has a name", Names.Of(family.Material) == family.MaterialName);
            }
            Check("slag has a name", Names.Of(Ids.Slag) == "Slag");
            Check("unknown items are still named", Names.Of(999) == "Item 999");
            Check("materials found by name", OreCatalog.ForMaterialName("Iron Ore") == OreCatalog.Iron);
            Check("copper found by name", OreCatalog.ForMaterialName("copper") == OreCatalog.Copper);
            Check("aluminium found by name", OreCatalog.ForMaterialName("Aluminium") == OreCatalog.Aluminum);
            Check("glass found by name", OreCatalog.ForMaterialName("Glass") == OreCatalog.Silica);
            Check("ice is left alone", OreCatalog.ForMaterialName("Ice") == null);
            Check("wood is left alone", OreCatalog.ForMaterialName("Wood") == null);
            Check("shard is left alone", OreCatalog.ForMaterialName("Shard") == null);
        }

        private static void CheckRecipes()
        {
            var names = new HashSet<string>();
            foreach (Recipe recipe in RecipeBook.All)
            {
                Check(recipe.Name + " has a unique name", names.Add(recipe.Name));
                Check(recipe.Name + " takes something", recipe.Inputs.Length > 0);
                Check(recipe.Name + " makes something", recipe.Outputs.Length > 0);
                Check(recipe.Name + " takes time", recipe.Seconds > 0f);
                foreach (Ingredient input in recipe.Inputs)
                    Check(recipe.Name + " does not make its own input " + input.Id, !recipe.Makes(input.Id));
                foreach (Ingredient output in recipe.Outputs)
                    Check(recipe.Name + " does not consume its own output " + output.Id, !recipe.Uses(output.Id));
            }
            foreach (OreFamily family in OreCatalog.All)
            {
                Check(family.OreName + " can be crushed", RecipeBook.For(MachineKind.Crusher).Any(r => r.Uses(family.Ore) && r.Makes(family.Crushed)));
                Check(family.CrushedName + " can be washed", RecipeBook.For(MachineKind.Concentrator).Any(r => r.Uses(family.Crushed) && r.Makes(family.Concentrate)));
                Check(family.ConcentrateName + " can be smelted", RecipeBook.For(MachineKind.Furnace).Any(r => r.Uses(family.Concentrate) && r.Makes(family.Material)));
                foreach (Recipe recipe in RecipeBook.For(MachineKind.Concentrator).Where(r => r.Uses(family.Crushed)))
                    Check(family.CrushedName + " is not washed with another ore", recipe.Inputs.All(i => i.Id == family.Crushed || i.Id == Ids.Ice));
            }
            Check("slag can be melted", RecipeBook.For(MachineKind.Furnace).Any(r => r.Uses(Ids.Slag) && r.Makes(Ids.Glass)));
        }

        private static void CheckYields()
        {
            // A normal rock holds two ore. Crush both, wash them, smelt the concentrate.
            OreFamily iron = OreCatalog.Iron;
            var store = new Dictionary<uint, int> { [iron.Ore] = 2 };
            Run(store, MachineKind.Crusher, 200);
            Check("two ore become four crushed", store[iron.Crushed] == 4 && !store.ContainsKey(iron.Ore));

            Run(store, MachineKind.Concentrator, 200);
            Check("four crushed become two concentrate", store[iron.Concentrate] == 2);
            Check("washing leaves two slag", store[Ids.Slag] == 2);

            store[Ids.Wood] = 2;
            Run(store, MachineKind.Furnace, 200);
            Check("two concentrate become two iron", store[iron.Material] == 2);
            Check("smelting leaves two more slag", store[Ids.Slag] == 4);
            Check("a normal rock still beats vanilla", store[iron.Material] >= 2);

            // Ice doubles the concentrate.
            var wet = new Dictionary<uint, int> { [iron.Crushed] = 2, [Ids.Ice] = 1 };
            Run(wet, MachineKind.Concentrator, 200);
            Check("ice doubles the concentrate", wet[iron.Concentrate] == 2 && !wet.ContainsKey(Ids.Ice));

            // A shard doubles the metal.
            var flux = new Dictionary<uint, int> { [iron.Concentrate] = 1, [Ids.Shard] = 1 };
            Run(flux, MachineKind.Furnace, 200);
            Check("a shard doubles the metal", flux[iron.Material] == 2 && !flux.ContainsKey(Ids.Shard));

            // Slag pays for itself in glass.
            var slag = new Dictionary<uint, int> { [Ids.Slag] = 4, [Ids.Wood] = 2 };
            Run(slag, MachineKind.Furnace, 200);
            Check("four slag become two glass", slag[Ids.Glass] == 2);
        }

        /// <summary>Runs the machine over and over, the way it does in play, and stops when nothing can run.</summary>
        private static void Run(Dictionary<uint, int> store, MachineKind kind, int limit)
        {
            for (int i = 0; i < limit; i++)
            {
                Recipe recipe = RecipeBook.Best(store, kind);
                if (recipe == null) return;
                foreach (Ingredient input in recipe.Inputs)
                {
                    store[input.Id] -= input.Count;
                    if (store[input.Id] <= 0) store.Remove(input.Id);
                }
                foreach (Ingredient output in recipe.Outputs)
                {
                    int have;
                    store.TryGetValue(output.Id, out have);
                    store[output.Id] = have + output.Count;
                }
            }
        }

        private static void CheckRichness()
        {
            Check("a poor rock holds one", Richness.Reserve(Vein.Poor) == 1);
            Check("a normal rock holds two", Richness.Reserve(Vein.Normal) == 2);
            Check("a rich rock holds four", Richness.Reserve(Vein.Rich) == 4);
            Check("a seam holds six", Richness.Reserve(Vein.Seam) == 6);

            Check("the same rock is always the same", Richness.OfId("rock-17") == Richness.OfId("rock-17"));
            Check("the hash is stable", Richness.Hash("rock-17") == Richness.Hash("rock-17"));
            Check("empty text still hashes", Richness.Hash(null) == Richness.Hash(string.Empty));

            var counts = new Dictionary<Vein, int>();
            foreach (Vein vein in Enum.GetValues(typeof(Vein))) counts[vein] = 0;
            const int samples = 20000;
            for (int i = 0; i < samples; i++) counts[Richness.OfId("rock-" + i)]++;
            foreach (Vein vein in Enum.GetValues(typeof(Vein)))
                Check("vein " + vein + " shows up", counts[vein] > 0);

            double poor = counts[Vein.Poor] * 100.0 / samples;
            double normal = counts[Vein.Normal] * 100.0 / samples;
            double rich = counts[Vein.Rich] * 100.0 / samples;
            double seam = counts[Vein.Seam] * 100.0 / samples;
            Check("about half the rocks are poor (" + poor.ToString("F1") + "%)", poor > 45 && poor < 55);
            Check("about a third are normal (" + normal.ToString("F1") + "%)", normal > 30 && normal < 40);
            Check("about an eighth are rich (" + rich.ToString("F1") + "%)", rich > 8 && rich < 16);
            Check("seams are rare (" + seam.ToString("F1") + "%)", seam > 1 && seam < 6);
        }

        private static void Report()
        {
            Console.WriteLine(_passed + " passed, " + Failed.Count + " failed");
            foreach (string failure in Failed) Console.WriteLine("fail  " + failure);
        }
    }
}
