using System.Collections.Generic;
using SDModKit.Content;
using SDModKit.Game;
using UnityEngine;

namespace DeepOre
{
    /// <summary>Looks at the rocks around the ship and says what they hold.</summary>
    public sealed class Prospector : PartBehaviour
    {
        public const float Range = 80f;
        private const float Refresh = 2f;

        private static List<MinableHit> _rocks = new List<MinableHit>();
        private static float _nextScan;
        private static int _shown;

        public override string ConfigTitle(ContentPart part) => "Prospector";

        public override string Status(ContentPart part)
        {
            List<MinableHit> rocks = Rocks();
            return rocks.Count == 0 ? "No rocks in range" : rocks.Count + " rocks in range";
        }

        public override void DescribeConfig(ContentPart part, List<ConfigRow> rows)
        {
            List<MinableHit> rocks = Rocks();
            rows.Add(new ConfigRow
            {
                Section = "Prospector",
                Label = "Rocks within " + Mathf.RoundToInt(Range) + " m",
                Value = rocks.Count.ToString()
            });
            if (rocks.Count == 0)
            {
                rows.Add(new ConfigRow { Section = "Prospector", Label = "Nothing found", Value = "Fly closer to rocks" });
                return;
            }
            for (int i = 0; i < rocks.Count && i < 14; i++)
            {
                MinableHit rock = rocks[i];
                string amount = rock.AmountMin == rock.AmountMax ? rock.AmountMin.ToString() : rock.AmountMin + "-" + rock.AmountMax;
                rows.Add(new ConfigRow
                {
                    Section = "Nearby",
                    Label = rock.Label,
                    Value = amount + " " + rock.ItemName + ", " + Mathf.RoundToInt(rock.Distance) + " m",
                    Highlight = rock.AmountMax >= 4
                });
            }
        }

        private static List<MinableHit> Rocks()
        {
            if (Time.unscaledTime < _nextScan) return _rocks;
            _nextScan = Time.unscaledTime + Refresh;
            try
            {
                _rocks = WorldQuery.ScanMinables(Range, null) ?? new List<MinableHit>();
                _shown = _rocks.Count;
            }
            catch
            {
                _rocks = new List<MinableHit>();
            }
            return _rocks;
        }

        public static int Seen => _shown;
    }
}
