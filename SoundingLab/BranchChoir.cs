using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Aftertides;
using T = Terraria.Main;

namespace SoundingLab;

public sealed partial class Probe
{
    sealed partial class Trek
    {
        // Distinct pre-boss route: even the first story flag is absent.
        // Run the ambient singer's own spawn cadence from the first movement
        // frame, then study the visitor physically, not by setting its score.
        bool heardSinger;
        int contactFrames;

        void TickSingers()
        {
            foreach (var visitor in T.ActiveNPCs)
            {
                if (visitor.ModNPC is not Chorister species)
                    continue;
                Check(species.Voice == 0, "only the first song is unlocked");
                if (!heardSinger)
                {
                    Check((bool)Call(typeof(ReefWorld), "InRange", actor.Center) &&
                        (int)visitor.ai[1] == 0, "natural initial encounter");
                    heardSinger = true;
                    Write($"TREK-SINGER spawn t={tick} singer={visitor.Center / 16} pilot={actor.Center / 16}");
                }
                float old = visitor.ai[1];
                float separation = Vector2.Distance(actor.Center, visitor.Center);
                visitor.UpdateNPC(visitor.whoAmI);
                if (visitor.ai[1] > old)
                {
                    Check(separation < 83 && visitor.ai[1] == old + 1, "credit inside the visible halo only");
                    contactFrames++;
                }
            }
            ModContent.GetInstance<ReefWorld>().PostUpdateNPCs();
        }

        public void FirstVoice()
        {
            int alloy = ModContent.ItemType<SaltAzurite>();
            int shard = ModContent.ItemType<HarmonicShard>();
            int Heard() => (int)typeof(ReefWorld).GetProperty("Voices", LocalStatic)!.GetValue(null);
            Check(!T.hardMode && !NPC.downedBoss1 && Voyage.Progress == 0 && Heard() == 0 &&
                actor.inventory.Count(i => !i.IsAir) == 1 && actor.statLife == 100 && actor.armor.All(it => it.IsAir),
                "no progression, equipment, materials or choir records");
            Write("TREK-BEGIN chorus, no boss clears. 100 hp and Atlas, supply one gravity and one swiftness potion.");
            actor.inventory[1] = new Item(ItemID.GravitationPotion);
            actor.inventory[2] = new Item(ItemID.SwiftnessPotion);
            duration = actor.inventory[1].buffTime;
            Rest(50);
            host.BranchPanel(0, false, reef: true);
            var reef = (Point)Call(typeof(ReefWorld), "Nearest", actor.Center);
            Check(reef == new Point(3032, 82) && !(bool)Call(typeof(ReefWorld), "InRange", actor.Center),
                "actual bearing from spawn");
            Unbottle();

            // Approach the west shoulder at room height instead of skimming
            // past the colony high above its reach.
            float approach = (reef.X - 105) * 16;
            Above(approach);
            Drift(approach, (reef.Y - 10) * 16);
            float beacon = (reef.X - 7) * 16 + 8;
            for (int n = 0; n < 1600 && Heard() == 0; n++)
            {
                var singer = T.npc.FirstOrDefault(npc => npc.active && npc.ModNPC is Chorister);
                Vector2 cue = singer?.Center ?? new Vector2(beacon, (reef.Y - 10) * 16);
                FloatTo(cue.X, Math.Min(cue.Y, (reef.Y - 8) * 16));
            }
            Check(heardSinger && Heard() == 1 && contactFrames >= 66, "follow the wild shell to the end");
            Haul();
            Check(Count(alloy) is >= 2 and <= 4 && Count(shard) is 1 or 2, "actual singer rewards");
            Write($"TREK-HEARD contacts={contactFrames} ore={Count(alloy)} shards={Count(shard)} voices={Heard()}");

            var tower = host.Tower(reef);
            Vector2 arrival = new(tower.X * 16 + 8, (tower.Y + 1) * 16 - 21);
            Drift(actor.Center.X, arrival.Y - 12 * 16);
            Drift(arrival.X, arrival.Y - 12 * 16);
            Land(arrival);
            Check(actor.HasBuff(BuffID.Gravitation) && tick - drank < duration, "reach the real tower within one dose");
            Owner(() => actor.ClearBuff(BuffID.Gravitation));
            Rest(8);
            TouchLamp(tower);

            Check(Voyage.Completed == 0 && Landfall.Passport == 0 && Crossing.Completed == 0 &&
                Heard() == 1 && actor.statLife == 100 && actor.wings == 0 &&
                Count(ItemID.GravitationPotion) == 0 && Count(ItemID.SwiftnessPotion) == 0,
                "no accidental story, ferry or crossing credit");
            FootfallReport();
            Write($"TREK-PASS chorus at={actor.Center / 16} ticks={tick} travel={distance / 16:F1} " +
                $"gravityFlips={lifts} lastFlip={lastGravity}/{duration}t. No boss, mining, wing, bridge or ferry.");
        }

        void TouchLamp(Point at)
        {
            int buff = ModContent.BuffType<Waylight>();
            int owner = T.myPlayer, net = T.netMode, x = Player.tileTargetX, y = Player.tileTargetY;
            int mx = T.mouseX, my = T.mouseY;
            bool used = actor.controlUseTile, released = actor.releaseUseTile;
            bool tried = actor.tileInteractAttempted, happened = actor.tileInteractionHappened;
            float jumpBefore = actor.jumpSpeedBoost;
            Check(!actor.noFallDmg && !actor.HasBuff(buff) &&
                T.tile[at.X, at.Y].TileType == ModContent.TileType<TideLoft>(),
                "no free light before clicking");
            try
            {
                T.netMode = NetmodeID.SinglePlayer;
                T.myPlayer = actor.whoAmI;
                Player.tileTargetX = at.X;
                Player.tileTargetY = at.Y;
                T.mouseX = (int)(at.X * 16 + 8 - T.screenPosition.X);
                T.mouseY = (int)(at.Y * 16 + 8 - T.screenPosition.Y);
                // Dedicated FNA has no client UI root. Check reach explicitly
                // then ask the engine to dispatch an ordinary use-tile input.
                Check(actor.IsInTileInteractionRange(at.X, at.Y, TileReachCheckSettings.Simple),
                    "inside ordinary tile interaction range");
                actor.controlUseTile = actor.releaseUseTile = actor.tileInteractAttempted = true;
                actor.tileInteractionHappened = false;
                actor.TileInteractionsCheck(at.X, at.Y);
                int slot = actor.FindBuffIndex(buff);
                Check(slot >= 0 && actor.buffTime[slot] == 18000, "five-minute light on player");
            }
            finally
            {
                T.netMode = net;
                T.myPlayer = owner;
                Player.tileTargetX = x;
                Player.tileTargetY = y;
                T.mouseX = mx;
                T.mouseY = my;
                actor.controlUseTile = used;
                actor.releaseUseTile = released;
                actor.tileInteractAttempted = tried;
                actor.tileInteractionHappened = happened;
            }
            Rest(2);
            Check(actor.noFallDmg && actor.jumpSpeedBoost > jumpBefore + 1, "native light movement effects");
            Write($"TREK-LIGHT {at} noFall={actor.noFallDmg} jump={jumpBefore}->{actor.jumpSpeedBoost} ticks=18000");
        }
    }
}
