namespace DeepOre
{
    /// <summary>One metal, from the rock it comes in to the metal it ends up as.</summary>
    public sealed class OreFamily
    {
        public uint Material;
        public string MaterialName;
        public uint Ore;
        public string OreName;
        public uint Crushed;
        public string CrushedName;
        public uint Concentrate;
        public string ConcentrateName;

        public bool IsOre(uint id) => id == Ore;
        public bool IsCrushed(uint id) => id == Crushed;
        public bool IsConcentrate(uint id) => id == Concentrate;
    }

    public static class OreCatalog
    {
        public static readonly OreFamily Iron = new OreFamily
        {
            Material = Ids.Iron, MaterialName = "Iron",
            Ore = Ids.IronOre, OreName = "Iron Ore",
            Crushed = Ids.CrushedIron, CrushedName = "Crushed Iron Ore",
            Concentrate = Ids.IronConcentrate, ConcentrateName = "Iron Concentrate"
        };

        public static readonly OreFamily Copper = new OreFamily
        {
            Material = Ids.Copper, MaterialName = "Copper",
            Ore = Ids.CopperOre, OreName = "Copper Ore",
            Crushed = Ids.CrushedCopper, CrushedName = "Crushed Copper Ore",
            Concentrate = Ids.CopperConcentrate, ConcentrateName = "Copper Concentrate"
        };

        public static readonly OreFamily Aluminum = new OreFamily
        {
            Material = Ids.Aluminum, MaterialName = "Aluminum",
            Ore = Ids.Bauxite, OreName = "Bauxite",
            Crushed = Ids.CrushedBauxite, CrushedName = "Crushed Bauxite",
            Concentrate = Ids.Alumina, ConcentrateName = "Alumina"
        };

        public static readonly OreFamily Silica = new OreFamily
        {
            Material = Ids.Glass, MaterialName = "Glass",
            Ore = Ids.Quartz, OreName = "Quartz",
            Crushed = Ids.CrushedQuartz, CrushedName = "Crushed Quartz",
            Concentrate = Ids.Silica, ConcentrateName = "Silica"
        };

        public static readonly OreFamily[] All = { Iron, Copper, Aluminum, Silica };

        public static OreFamily ByOre(uint id)
        {
            foreach (OreFamily family in All) if (family.IsOre(id)) return family;
            return null;
        }

        public static OreFamily ByCrushed(uint id)
        {
            foreach (OreFamily family in All) if (family.IsCrushed(id)) return family;
            return null;
        }

        public static OreFamily ByConcentrate(uint id)
        {
            foreach (OreFamily family in All) if (family.IsConcentrate(id)) return family;
            return null;
        }

        /// <summary>The ore a rock of this material should give, or null when the rock keeps what it has.</summary>
        public static OreFamily ForMaterial(uint material)
        {
            foreach (OreFamily family in All) if (family.Material == material) return family;
            return null;
        }

        /// <summary>For materials this mod has never seen, such as one added by another mod.</summary>
        public static OreFamily ForMaterialName(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            string lower = name.Trim().ToLowerInvariant();
            if (lower.Contains("iron")) return Iron;
            if (lower.Contains("copper")) return Copper;
            if (lower.Contains("alumin") || lower.Contains("bauxite")) return Aluminum;
            if (lower.Contains("glass") || lower.Contains("quartz") || lower.Contains("silica")) return Silica;
            return null;
        }
    }
}
