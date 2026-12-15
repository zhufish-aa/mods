using System;
using System.Linq;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Aftertides;
using T = Terraria.Main;

namespace SoundingLab;

public sealed partial class Probe
{
    // Batch names are 1-based like the in-game chart. No batch simulates
    // defeating the story bosses; these tests start AFTER each named boss.
    static int[] PortList(string input)
    {
        if (input.Length == 6 && input.StartsWith("port", StringComparison.Ordinal)
            && int.TryParse(input.AsSpan(4), out int n) && n is >= 1 and <= 20
            && input == "port" + n.ToString("00"))
            return new[] { n };
        return input switch
        {
            "terminals" => new[] { 10, 20 },
            "backspin" => new[] { 10 },
            "waxhold" => new[] { 20 },
            "allports" or "joinall" => Enumerable.Range(1, 20).ToArray(),
            "joins" or "wirecheck" or "relief" => new[] { 1, 8, 10, 20 },
            "firstseven" => Enumerable.Range(1, 7).ToArray(),
            "grovewarm" or "grovecool" or "orchard0" or "orchard1" or "orchard2" or "orchard3" or "orchard4" => new[] { 8 },
            "orchardbare" => new[] { 7 },
            "current18" => Enumerable.Range(1, 19).Where(id => id != 10).ToArray(),
            "current17" => Enumerable.Range(1, 19).Where(id => id != 8 && id != 10).ToArray(),
            "summits" => new[] { 9, 13, 15, 16 },
            "depths" => new[] { 11, 14, 17, 19 },
            "guards" => new[] { 5, 12, 18 },
            "inlets" => new[] { 1, 2, 3, 4, 6, 7, 8 },
            _ => null
        };
    }

    bool RunPortSet(string mode)
    {
        var list = PortList(mode);
        if (list == null)
            return false;
        Check(list.SequenceEqual(list.Distinct().OrderBy(n => n)), "ordered unique port set");
        uint earned = 0;
        var issues = new List<string>();
        Check(Landfall.Passport == 0 && Crossing.Completed == 0, "blank passport required");
        int[] ranks = new int[20], times = new int[20];
        Write($"TREK-SUITE {mode} planned={string.Join(',', list)}. New character per leg, natural world shared. Boss flags and supplies only are fixtures. No random encounters.");
        int owner = T.myPlayer, net = T.netMode, mx = T.mouseX, my = T.mouseY;
        var camera = T.screenPosition;
        try
        {
            foreach (int n in list)
            {
                if (n != list[0])
                    NewTraveller();
                var traveller = new Trek(this, mode);
                traveller.Field(n - 1);
                if (mode == "relief")
                    traveller.Handover(n - 1);
                issues.AddRange(traveller.ContractFailures.Select(name => $"#{n:00} {name}"));
                if (n == 20 && mode is ("allports" or "joinall"))
                    traveller.RoundTrip();
                earned |= 1u << (n - 1);
                ranks[n - 1] = (int)C("Stars", n - 1);
                times[n - 1] = ((int[])GetPass("record"))[n - 1];
                Check(Landfall.Passport == earned && Crossing.Completed == Landfall.Stamps, "no unsolicited port seals");
                for (int j = 0; j < 20; j++)
                {
                    bool completed = (earned & (1u << j)) != 0;
                    Check(((int[])GetPass("record"))[j] == times[j] && (int)C("Stars", j) == ranks[j] && (ranks[j] > 0) == completed &&
                        (int)C("Total", j) == (completed ? 1 : 0), "no replay, lost record, or collateral award at #" + (j + 1));
                }

                Check((T.myPlayer, T.netMode) == (owner, net) && PassageWitness.Live == null, "authority restored after leg " + n);
            }

            Check(Landfall.Stamps == list.Length, "one stamp per listed route");
            if (mode is "allports" or "joinall")
                Check(earned == 0xfffffu && Voyage.Completed == earned && Crossing.Completed == 20,
                    "complete real field passport on the declared story fixtures");
            PortLedger(earned, ranks, times);
            if (mode.StartsWith("orchard", StringComparison.Ordinal))
                OrchardTrial(mode);
            Check(issues.Count == 0, $"{issues.Count} voyage contract checks failed: {string.Join("; ", issues.Take(8))}");
            Write($"TREK-SUITE-PASS {mode} verified={list.Length} earned=0x{earned:X5} total={Landfall.Stamps}");
            return true;
        }
        finally
        {
            T.myPlayer = owner;
            T.netMode = net;
            T.mouseX = mx;
            T.mouseY = my;
            T.screenPosition = camera;
        }
    }

    sealed partial class Trek
    {
        void PrepareField(int i)
        {
            Check(!Landfall.Has(i) && !(bool)GetPass("Running") && (int)C("Total", i) == 0 && (int)C("Stars", i) == 0, "no seeded passage " + (i + 1));
            Check(actor.inventory.Count(t => !t.IsAir) == 1 && actor.HasItem(ModContent.ItemType<TideAtlas>()) &&
                  actor.Bottom == new Vector2(T.spawnTileX * 16 + 8, T.spawnTileY * 16), "new pilot with a starter book");
            if (i >= 1)
                NPC.downedBoss1 = true;
            if (i >= 3)
                NPC.downedBoss2 = true;
            if (i >= 4)
                NPC.downedBoss3 = true;
            if (i >= 5)
                T.hardMode = true;
            if (i >= 6)
                NPC.downedMechBossAny = true;
            if (i >= 8)
                NPC.downedPlantBoss = true;
            if (i >= 9)
                NPC.downedGolemBoss = true;
            if (i >= 10)
                NPC.downedMoonlord = true;
            for (int j = 0; j <= i; j++)
                if (!Voyage.Cleared(j))
                {
                    Check(Why(j) == "", "prior story order " + (j + 1));
                    Voyage.Record(j);
                }

            Check(Voyage.Completed == ((1u << (i + 1)) - 1), "explicit through-boss checkpoint");
            mid = i >= 5;
            actor.ConsumedLifeCrystals = i == 0 ? 0 : i < 3 ? 5 : i < 5 ? 10 : 15;
            actor.ConsumedLifeFruit = i >= 8 ? 20 : 0;
            actor.statLife = actor.statLifeMax = actor.statLifeMax2 = 100 + actor.ConsumedLifeCrystals * 20 + actor.ConsumedLifeFruit * 5;
            actor.armor[3] = new Item(mid ? ItemID.LightningBoots : ItemID.HermesBoots);
            actor.armor[4] = new Item(i < 5 ? ItemID.CloudinaBottle : i < 10 ? ItemID.FairyWings : ItemID.WingsSolar);
            actor.inventory[1] = new Item(ItemID.GravitationPotion);
            actor.inventory[2] = new Item(ItemID.SwiftnessPotion);
            IssueKit(i);
            duration = actor.inventory[1].buffTime;
            initial = Landfall.Stamps;
            Write($"TREK-FIXTURE #{i + 1:00} through=0x{Voyage.Completed:X5} hp={actor.statLife} gear={string.Join('/', actor.armor.Where(a => !a.IsAir).Select(a => a.Name))} 1xGravity 1xSprint");
        }

        void FindPort(int i)
        {
            Vector2 Floor(int x, int y) => new(x * 16 + 8, y * 16 - 21);
            var home = Site(i);
            switch (i)
            {
                case 0:
                case 4:
                case 7:
                case 13:
                case 19:
                    Karst();
                    if (i == 0)
                        break;
                    if (i == 7)
                    {
                        Land(home);
                        break;
                    }

                    Land(Floor(4075, 358));
                    for (int k = 0; k < 170 && actor.Bottom.Y < 390 * 16; k++)
                        Pulse(Steer(4079 * 16 + 8), false, false, true);
                    Pulse(-1, actor.pulley);
                    Land(Floor(4070, 396));
                    if (i == 13)
                    {
                        Land(home);
                        break;
                    }

                    Land(Floor(4013, 398));
                    if (i == 4)
                    {
                        for (int k = 0; k < 90; k++)
                            Pulse(Steer(home.X), k < 13 || k >= 19 && k < 30);
                        Land(home);
                        break;
                    }

                    Land(Floor(4020, 398));
                    for (int k = 0; k < 210 && actor.Bottom.Y < 426 * 16; k++)
                        Pulse(Steer(4022 * 16 + 8), false, false, true);
                    Pulse(-1, actor.pulley);
                    Land(Floor(4017, 434));
                    Land(home);
                    break;
                case 10:
                    // The well is below an intact roof. Use the west upflow,
                    // holding Down through the wooden shelves, exactly as in River.
                    Berth(6);
                    Owner(() => actor.ClearBuff(BuffID.Gravitation));
                    Rest(8);
                    Land(Floor(1665, 88));
                    Land(Floor(1665, 141), 11, true);
                    Land(home);
                    break;
                case 14:
                    // The city hides this terrace from a vertical sky approach.
                    // Run below its underside; enter left of the capstone.
                    Drift(actor.Center.X, 179 * 16);
                    Drift(1785 * 16 + 8, 179 * 16);
                    Land(Floor(1785, 212));
                    Land(home);
                    break;
                default:
                    Berth(i);
                    break;
            }

            if (actor.HasBuff(BuffID.Gravitation))
                Owner(() => actor.ClearBuff(BuffID.Gravitation));
            Rest(10);
            Check(actor.gravDir == 1 && !actor.pulley && Landfall.At(i, actor.Center) && !Landfall.Has(i) &&
                  !actor.HasBuff(BuffID.Gravitation), "arrived naturally before booking");
            Write($"TREK-PORT #{i + 1:00} at={actor.Center / 16} via={distance / 16:F1}tiles t={tick} gravityFlips={lifts} before={initial}");
        }

        public void Field(int i)
        {
            if (i is 9 or 19)
            {
                var kinds = Enum.GetNames(ProgramType("TaskKind"));
                Check(i == 9 ? kinds.Contains("Vane") : kinds.Contains("Seal") && kinds.Contains("Register"),
                    "terminal route mechanics awaiting integration");
            }
            PrepareField(i);
            Rest(50);
            Pin(i);
            Unbottle();
            FindPort(i);
            if (i is 7 or 9 or 19)
                Keepsake(i, false);
            uint story = Voyage.Completed, pass = Landfall.Passport;
            int before = Crossing.Completed;
            if (witness == null)
                Passage(i);
            else
                GuardedPassage(i);
            Check(Voyage.Completed == story && Landfall.Passport == (pass | (1u << i)) &&
                  Crossing.Completed == before + 1 && Landfall.Stamps == initial + 1 && Count(Heritage.Seal(i)) == 1 &&
                  Count(ItemID.GravitationPotion) == 0 && Count(ItemID.SwiftnessPotion) == 0, "only the earned seal");
            if (i is 7 or 9 or 19)
                Keepsake(i, true);
            if (!mid)
                FootfallReport();
            Write($"TREK-FIELD-PASS #{i + 1:00} t={tick} distance={distance / 16:F1} peak={peakStep:F1} hp={actor.statLife} stars={C("Stars", i)} seals={Count(Heritage.Seal(i))} book=0x{Landfall.Passport:X5}");
        }
    }
}
