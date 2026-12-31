using System;

namespace DeepOre
{
    /// <summary>How fast an extractor digs and what it is allowed to bite into.</summary>
    public enum ExtractorTier
    {
        One = 1,
        Two = 2,
        Three = 3
    }

    public static class Extraction
    {
        /// <summary>How far an extractor reaches, in metres.</summary>
        public const float Reach = 8f;

        public static ExtractorTier TierOf(string asset)
        {
            if (string.IsNullOrEmpty(asset)) return ExtractorTier.One;
            if (asset.EndsWith("III", StringComparison.Ordinal)) return ExtractorTier.Three;
            if (asset.EndsWith("II", StringComparison.Ordinal)) return ExtractorTier.Two;
            return ExtractorTier.One;
        }

        public static string NameOf(ExtractorTier tier)
        {
            if (tier == ExtractorTier.Three) return "MK III";
            if (tier == ExtractorTier.Two) return "MK II";
            return "MK I";
        }

        /// <summary>Seconds of drilling for one ore.</summary>
        public static float SecondsPerOre(ExtractorTier tier)
        {
            if (tier == ExtractorTier.Three) return 1.5f;
            if (tier == ExtractorTier.Two) return 2.5f;
            return 4f;
        }

        /// <summary>Ore taken from the rock at each step.</summary>
        public static int OrePerTick(ExtractorTier tier) => tier == ExtractorTier.Three ? 2 : 1;

        /// <summary>Soft rock first, hard rock only with better bits.</summary>
        public static bool CanMine(ExtractorTier tier, uint ore)
        {
            if (ore == Ids.IronOre || ore == Ids.CopperOre) return true;
            if (ore == Ids.Bauxite) return tier >= ExtractorTier.Two;
            if (ore == Ids.Quartz) return tier >= ExtractorTier.Three;
            return false;
        }

        /// <summary>The ore a tier cannot bite yet, for the machine's own page.</summary>
        public static string Refusal(ExtractorTier tier, uint ore)
        {
            if (ore == Ids.Bauxite) return "needs MK II";
            if (ore == Ids.Quartz) return "needs MK III";
            return "not ore";
        }
    }
}
