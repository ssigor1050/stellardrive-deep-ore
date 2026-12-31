namespace DeepOre
{
    /// <summary>Numbers this mod gives its own items, parts and research, and the game's own materials.</summary>
    public static class Ids
    {
        // Materials that come out of the ground in the game itself.
        public const uint Iron = 101, Glass = 102, Shard = 103, Aluminum = 104, Ice = 109, Wood = 110, Copper = 112, Coal = 9400;

        // Ores. Rocks give these instead of finished metal.
        public const uint IronOre = 27200, CopperOre = 27201, Bauxite = 27202, Quartz = 27203;

        // Crushed ore, from the crusher.
        public const uint CrushedIron = 27210, CrushedCopper = 27211, CrushedBauxite = 27212, CrushedQuartz = 27213;

        // Concentrate, from the concentrator.
        public const uint IronConcentrate = 27220, CopperConcentrate = 27221, Alumina = 27222, Silica = 27223;

        // What is left over at every washing and smelting step.
        public const uint Slag = 27230;

        public const ushort CrusherPart = 27250, ConcentratorPart = 27251, FurnacePart = 27252, ProspectorPart = 27253;
        public const ushort ExtractorPartI = 27254, ExtractorPartII = 27255, ExtractorPartIII = 27256;

        public const ushort GeologyResearch = 27260, CrushingResearch = 27261, ConcentrationResearch = 27262,
                            SmeltingResearch = 27263, FluxResearch = 27264, SlagResearch = 27265, ProspectingResearch = 27266,
                            ExtractionResearch = 27267;
    }
}
