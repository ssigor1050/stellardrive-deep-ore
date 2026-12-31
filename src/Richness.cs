namespace DeepOre
{
    /// <summary>How much ore a rock holds. The same rock always holds the same amount, for every player.</summary>
    public enum Vein
    {
        Poor = 0,
        Normal = 1,
        Rich = 2,
        Seam = 3
    }

    public static class Richness
    {
        /// <summary>Ore taken from a rock of this kind.</summary>
        public static int Reserve(Vein vein)
        {
            switch (vein)
            {
                case Vein.Poor: return 1;
                case Vein.Normal: return 2;
                case Vein.Rich: return 4;
                case Vein.Seam: return 6;
                default: return 2;
            }
        }

        /// <summary>Half the rocks are poor, a third normal, one in eight rich, one in thirty-three a seam.</summary>
        public static Vein Of(ulong hash)
        {
            uint roll = (uint)(hash % 100UL);
            if (roll < 50) return Vein.Poor;
            if (roll < 85) return Vein.Normal;
            if (roll < 97) return Vein.Rich;
            return Vein.Seam;
        }

        public static Vein OfId(string id) => Of(Hash(id));

        /// <summary>FNV-1a, so the same text gives the same number on every machine and every session.</summary>
        public static ulong Hash(string text)
        {
            ulong hash = 14695981039346656037UL;
            if (text == null) return hash;
            foreach (char c in text)
            {
                hash ^= c;
                hash *= 1099511628211UL;
            }
            return hash;
        }
    }
}
