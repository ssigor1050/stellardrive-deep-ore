using System.Collections.Generic;
using SDModKit.Content;
using SDModKit.Game;
using UnityEngine;

namespace DeepOre
{
    /// <summary>
    /// Digs ore out of the rocks around it, one bite at a time, and hands it to the chests next to it.
    /// Every bite leaves the rock holding less, so a player who switches the machine off and mines by hand
    /// still gets what is left.
    /// </summary>
    public sealed class Extractor : PartBehaviour
    {
        private const string Next = "next", Rock = "rock", Left = "left", Full = "full";

        public override void ServerTick(ContentPart part, float deltaTime)
        {
            if (!part.Valid || part.Ship == null) return;
            if (!Rocks.Ready) return;
            if (Slots.Storage(part.Ship, part.PartId) == null) return;
            if (Time.time < part.Config.GetFloat(Next, 0f)) return;

            ExtractorTier tier = Extraction.TierOf(part.Def.Asset);
            Rocks.Rock? found = Find(part, tier);
            if (found == null)
            {
                part.Config.Set(Rock, string.Empty);
                part.Config.Set(Next, Time.time + 1f);
                return;
            }

            Rocks.Rock rock = found.Value;
            int bite = Mathf.Min(Extraction.OrePerTick(tier), rock.Amount);
            int added = Slots.Add(part.Ship, part.PartId, rock.ItemId, bite);
            if (added <= 0)
            {
                part.Config.Set(Rock, Full);
                part.Config.Set(Next, Time.time + 1f);
                return;
            }

            int left = rock.Amount - added;
            Rocks.SetAmount(rock.Object, left);
            if (left <= 0) Rocks.TryRemove(rock.Object);

            Neighbours.Push(part, id => true, 40);
            part.Config.Set(Rock, ItemCatalog.NameOf(rock.ItemId) ?? rock.Label);
            part.Config.Set(Left, left);
            part.Config.Set(Next, Time.time + Extraction.SecondsPerOre(tier));
        }

        private static Rocks.Rock? Find(ContentPart part, ExtractorTier tier)
        {
            List<Rocks.Rock> near;
            try { near = Rocks.Near(part.Ship.Position, Extraction.Reach); }
            catch { return null; }
            foreach (Rocks.Rock rock in near)
                if (rock.ItemId != 0 && Extraction.CanMine(tier, rock.ItemId)) return rock;
            return null;
        }

        public override string ConfigTitle(ContentPart part) => "Extractor " + Extraction.NameOf(Extraction.TierOf(part.Def.Asset));

        public override string Status(ContentPart part)
        {
            string rock = part.Config.GetString(Rock, string.Empty);
            if (rock.Length == 0) return "No rocks in reach";
            if (rock == Full) return "No room for ore";
            int left = part.Config.GetInt(Left, 0);
            return left > 0 ? "Digging " + rock + ", " + left + " left" : "Digging " + rock;
        }

        public override void DescribeConfig(ContentPart part, List<ConfigRow> rows)
        {
            ExtractorTier tier = Extraction.TierOf(part.Def.Asset);
            rows.Add(new ConfigRow { Section = "Extractor", Label = "Doing", Value = Status(part) });
            rows.Add(new ConfigRow { Section = "Extractor", Label = "Reach", Value = Mathf.RoundToInt(Extraction.Reach) + " m" });
            rows.Add(new ConfigRow { Section = "Extractor", Label = "Speed", Value = "1 ore every " + Extraction.SecondsPerOre(tier).ToString("0.#") + " s" });
            rows.Add(new ConfigRow
            {
                Section = "Bits",
                Label = "Iron and copper",
                Value = "yes",
                Highlight = true
            });
            rows.Add(new ConfigRow { Section = "Bits", Label = "Bauxite", Value = Extraction.CanMine(tier, Ids.Bauxite) ? "yes" : "needs MK II" });
            rows.Add(new ConfigRow { Section = "Bits", Label = "Quartz", Value = Extraction.CanMine(tier, Ids.Quartz) ? "yes" : "needs MK III" });
            if (!Rocks.Ready)
                rows.Add(new ConfigRow { Section = "Rocks", Label = "Cannot see the rocks", Value = Rocks.Problem ?? "unknown reason" });
        }
    }
}
