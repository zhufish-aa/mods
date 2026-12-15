using System;
using System.Linq;
using Terraria;
using Terraria.ModLoader;
using Aftertides;
using T = Terraria.Main;

namespace SoundingLab;

public sealed partial class Probe
{
    sealed partial class Trek
    {
        // Independent receipt for a first passage or its harder rematch.
        // No launch or completion helper awards rank, materials or passage credit.
        sealed class VoyageReceipt
        {
            readonly Trek trek;
            readonly int index, mat, seal, shard;
            readonly int bagMat, bagSeal, bagShard;
            readonly int best, tier, trips, completed, gold;
            readonly uint passport, story;
            readonly bool gale, local;
            readonly int[] branches;
            int limit;

            int Record => ((int[])GetPass("record"))[index];
            int Patterns() => T.recipe.Take(Recipe.numRecipes).Count(recipe =>
                branches.Contains(recipe.createItem.type) &&
                recipe.requiredItem.Any(item => item.type == seal) &&
                recipe.Conditions.All(condition => condition.IsMet()));

            public VoyageReceipt(Trek trek, int index, bool gale)
            {
                this.trek = trek;
                this.index = index;
                this.gale = gale;
                seal = Heritage.Seal(index);
                mat = (int)Call(ProgramType("Soundings"), "Spool", index / 5);
                shard = ModContent.ItemType<HarmonicShard>();
                branches = Enumerable.Range(0, 4)
                    .Select(c => (int)Call(ProgramType("WakeBook"), "For", index, c)).ToArray();
                bagMat = trek.Count(mat);
                bagSeal = trek.Count(seal);
                bagShard = trek.Count(shard);
                best = Record;
                tier = (int)C("Stars", index);
                trips = (int)C("Total", index);
                local = trek.mode == "rehearsal08" && trips != 1;
                completed = Crossing.Completed;
                gold = Crossing.Gold;
                passport = Landfall.Passport;
                story = Voyage.Completed;
            }

            public void Launch()
            {
                Check(Landfall.At(index, trek.actor.Center) && Voyage.Cleared(index) && !(bool)GetPass("Running"),
                    "arrive at the selected landmark");
                if (trek.mode == "rehearsal08")
                {
                    bool stamped = trips == 2;
                    Check(index == 7 && !gale && trips is >= 0 and <= 2 && Landfall.Has(index) == stamped &&
                        Patterns() == (stamped ? 3 : 0) && bagSeal == (stamped ? 1 : 0) &&
                        (trips == 0 ? best == 0 && tier == 0 : best > 0 && tier == 2),
                        "distinguish practice records from actual field rewards");
                }
                else
                    Check(gale
                        ? Landfall.Has(index) && Patterns() == 3 && bagSeal == 1 && trips == 1 && best > 0 && tier == 2
                        : !Landfall.Has(index) && Patterns() == 0 && bagSeal == 0 && trips == 0 && best == 0 && tier == 0,
                        "matching passage, pattern and award history");
                if (trek.mode == "headwind")
                {
                    if (!gale)
                    {
                        Check(ActiveStat("lockout") == 0 &&
                            !Crossing.StartFrom(trek.actor, index, true, true) && !(bool)GetPass("Running"),
                            "gale rejected at the real berth before a fair passage");
                    }
                    // Try the actual toggle in both states, including while disabled.
                    trek.host.BranchPanel(index, false, attemptGale: gale);
                    trek.Write($"TREK-WEATHER #{index + 1:00} chart toggle eligible={gale} rankBefore={tier}");
                }
                else
                {
                    trek.ClickWaypoint(index, local ? -1 : 1);
                }
                Check((bool)GetPass("Offshore") == !local && (bool)GetPass("Storm") == gale && ActiveStat("Route") == index &&
                    ActiveStat("Age") == 0, "selected route starts at tick zero");
                limit = ActiveStat("Cap");
            }

            public int Settle(int ticks)
            {
                int errors = ActiveStat("Errors");
                int medal = gale ? (errors <= 2 ? 3 : 2) : (errors <= 1 && ticks * 4 <= limit * 3 ? 2 : 1);
                int materialGain = trek.Count(mat) - bagMat;
                int sealGain = trek.Count(seal) - bagSeal;
                int shardGain = trek.Count(shard) - bagShard;
                int refits = Patterns();
                int count = (int)C("Total", index);
                int rank = (int)C("Stars", index);
                trek.Write($"TREK-{(local ? "PRACTICE" : "STAMP")} #{index + 1:00} ticks={ticks} misses={errors} stars={rank} seals={sealGain} " +
                    $"chapterMaterial={materialGain} refits={refits} stamps={Landfall.Stamps} " +
                    $"gale={gale} shards={shardGain} trips={count} best={Record} cap={limit}");
                Check(ticks > 0 && ticks < Math.Min(limit, 8500) && ticks == ActiveStat("Age") &&
                    !(bool)GetPass("Running") && rank == Math.Max(tier, medal) && count == trips + 1 &&
                    Record == (best == 0 ? ticks : Math.Min(best, ticks)), "actual time, rank and voyage total");
                Check(Voyage.Completed == story && Landfall.Passport == (local ? passport : passport | (1u << index)) &&
                    Crossing.Completed == completed + (trips == 0 ? 1 : 0) &&
                    Crossing.Gold == gold + (tier < 3 && medal == 3 ? 1 : 0),
                    "exactly one entry per earned landmark");
                Check(refits == (Landfall.Has(index) ? 3 : 0) && materialGain == 3 + medal + (gale ? 2 : 0) &&
                    sealGain == (local ? 0 : gale ? 2 : 1) && shardGain == (medal == 3 ? 1 : 0),
                    "exact local or field reward for this attempt");
                return rank;
            }
        }

        void Headwind()
        {
            void ReturnToChart(int index)
            {
                Passage(index);
                Rest(110); // Respect the actual 100-tick post-voyage cooldown.
                Passage(index, gale: true);
                Check((int)C("Stars", index) == 3 && (int)C("Total", index) == 2 &&
                    Count(Heritage.Seal(index)) == 3, "silver to gold at the same port");
            }

            Berth(2);
            Bell(2);
            ReturnToChart(2);
            Pin(0);
            Karst();
            ReturnToChart(0);
            DockTransit(0, 2);
            Check(Voyage.Completed == 5u && Landfall.Passport == 5u && Crossing.Completed == 2 &&
                Crossing.Gold == 2 && Count(ModContent.ItemType<SoundingSilk>()) == 27 &&
                Count(ModContent.ItemType<HarmonicShard>()) == 2, "two repeated routes with matching cargo");
            FootfallReport();
            Write($"TREK-PASS headwind #03 and #01 silver then gold. 2 ports, 4 journeys, 6 warrants, 27 silk, 2 shards. " +
                $"t={tick} distance={distance / 16:F1} gravityFlips={lifts} lastFlip={lastGravity}/{duration}t.");
        }
    }
}
