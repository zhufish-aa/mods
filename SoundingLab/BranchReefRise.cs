using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader.IO;
using T = Terraria.Main;

namespace SoundingLab;

public sealed partial class Probe
{
    sealed partial class Trek
    {
        // Optional longitudinal trial only. Read counters, never grant charges
        // or invoke a movement/discovery method. Every observed transition
        // comes from the normal PreUpdateMovement/PostUpdate of Player.Update.
        sealed class ReefNotes
        {
            const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            readonly object rider;
            readonly Type type;
            A Read<A>(string name)
            {
                var field = type.GetField(name, Instance);
                if (field == null || field.FieldType != typeof(A))
                    throw new MissingFieldException(type.FullName, name);
                return (A)field.GetValue(rider);
            }
            public ReefNotes(Player p)
            {
                type = ProgramType("WhaleRider") ?? throw new TypeLoadException("WhaleRider");
                rider = typeof(Player).GetMethods().Single(m => m.Name == "GetModPlayer" &&
                    m.IsGenericMethodDefinition && m.GetParameters().Length == 0).MakeGenericMethod(type).Invoke(p, null);
            }
            public int Held => Read<int>("Held");
            public int Drift => Read<int>("Drift");
            public int Attending => Read<int>("Attending");
            public int Notes => Read<int>("Notes");
            public int Transit => Read<int>("Transit");
            public bool Wind => Read<bool>("Wind");
            public bool Rising => Read<bool>("Rising");
            public bool Driven => Read<bool>("Driven");
        }

        ReefNotes rider;

        static void CheckReefState(DeepMap sea, byte[] natural, bool up, bool song)
        {
            Check(natural.Length >= 39 && natural[0] == 1 && natural[33] == 0 && natural[34] == 0,
                "pristine downsea.v1 header");
            byte[] expected = (byte[])natural.Clone();
            expected[33] = (byte)(up ? 1 : 0);
            expected[34] = (byte)(song ? 1 : 0);
            Check(sea.Present && sea.Up == up && sea.Song == song && expected.SequenceEqual(JipBytes(sea.System.NetSend)),
                $"survey changed beyond earned flags up={up}, song={song}");
            var save = new TagCompound();
            sea.System.SaveWorldData(save);
            using var data = new MemoryStream();
            TagIO.ToStream(save, data, true);
            data.Position = 0;
            Check(expected.SequenceEqual(TagIO.FromStream(data, true).GetByteArray("downsea.v1")),
                "achieved state must serialize identically for storage and incoming travellers");
        }

        void ReefRise(DeepMap sea, byte[] prior)
        {
            Check(ReefFixtureReady() && T.netMode == NetmodeID.Server && T.myPlayer == 255,
                "private non-persistent progression fixture only");
            bool oldHard = T.hardMode, oldMoon = NPC.downedMoonlord;
            var baseline = new TagCompound();
            sea.System.SaveWorldData(baseline);
            CheckReefState(sea, prior, false, false);
            Check(baseline.GetByteArray("downsea.v1").SequenceEqual(prior), "restore point retained");
            rider = new ReefNotes(actor);
            try
            {
                Write("TREK-REEF-GATES isolated hardmode and Moon Lord flags at the named stops only; " +
                    "not boss fights or a saved world. No changes to rider or earned flags; no socket or teleport.");
                WalkDownsea(sea, prior);
            }
            finally
            {
                NPC.downedMoonlord = oldMoon;
                T.hardMode = oldHard;
                sea.System.LoadWorldData(baseline);
                Check(T.netMode == NetmodeID.Server && T.myPlayer == 255 && ReefFixtureReady() &&
                    T.hardMode == oldHard && NPC.downedMoonlord == oldMoon, "fixture flags restored");
                CheckReefState(sea, prior, false, false);
                Write("TREK-REEF-RESTORE pre-hardmode, pre-Moon Lord and original survey restored in memory.");
            }
            Write($"TREK-REEF-RISE-PASS world={T.worldName} wind=1 up=1 notes=3 lift={freeRise:F1}px disconnectedReturn=blocked " +
                "return=manual nativeMovement=true simulatedGates=2 bossKills=0 sockets=0 diskSaves=0");
        }

        void Windseed(DeepMap sea)
        {
            Check(sea.Trail(actor.Center, 0, out var pod) && pod == ReefPin(sea.Mouth),
                "nearest living wind pod at mouth");
            int start = tick;
            bool collectedOnEntry = rider.Wind;
            var takeoff = actor.Center;
            float apex = takeoff.Y;
            for (int k = 0; k < 100; k++)
            {
                Pulse(jump:k < 14);
                apex = Math.Min(apex, actor.Center.Y);
                if (k >= 14 && actor.velocity.Y > 3 && actor.releaseJump)
                    break;
            }
            observedJump = takeoff.Y - apex;
            Write($"TREK-REEF-POD t={tick} mouth={sea.Mouth} onEntry={collectedOnEntry} " +
                $"wind={rider.Wind} at={actor.Center / 16} v={actor.velocity} ascent={takeoff.Y - apex:F1}px");
            Check(rider.Wind && actor.velocity.Y > 3 && !actor.controlJump && !actor.wet &&
                actor.Bottom.Y < DeepMap.Feet(sea.Mouth).Y - 4, "collected seed before the second jump");
            float before = actor.velocity.Y;
            Pulse(jump:true);
            float slowed = actor.velocity.Y;
            Check(!rider.Wind && rider.Drift > 0 && slowed > 0 && slowed <= 1.47f && slowed < before,
                "windseed actually brakes a fall on a new jump press");
            ReefFrame("windseed");
            int gliding = 1;
            for (int k = 0; k < 6 && actor.velocity.Y > 0; k++)
            {
                Pulse(jump:true);
                if (actor.velocity.Y > 0)
                {
                    Check(rider.Drift > 0 && actor.velocity.Y <= 1.47f, "wind glide continues while held");
                    gliding++;
                }
            }
            Pulse();
            Check(rider.Drift == 0 && !rider.Wind, "glide released with no free refill");
            Land(DeepMap.Stand(sea.Mouth), 6);
            Check(!rider.Wind && !sea.Up && !sea.Song, "pod cooldown and pre-hardmode remain intact");
            Write($"TREK-REEF-GLIDE t={tick} descentSpeed={before:F2}>{slowed:F2} activeTicks={gliding} " +
                $"duration={tick - start} spent=true landed=true");
        }

        void ObserveDormantSpring(DeepMap sea)
        {
            int t0 = tick;
            Rest(30);
            var delta = actor.Center - ReefPin(sea.Vent);
            Check(!T.hardMode && !NPC.downedMoonlord && !sea.Up && !sea.Song &&
                underRun >= 30 && rider.Held == 0 && !rider.Rising && Math.Abs(delta.X) <= 31 &&
                delta.Y >= -8 && delta.Y <= 83, $"quiet pre-hardmode dive cannot activate the spring gap={delta}");
            Write($"TREK-REEF-DORMANT t={tick} elapsed={tick - t0} gap={delta} submerged={underRun} activation=false");
        }

        void WakeSpring(DeepMap sea, byte[] prior)
        {
            Check(!T.hardMode && !NPC.downedMoonlord && !sea.Up && !sea.Song && !actor.wet &&
                ReefFixtureReady(), "hardmode gate after returning to shore");
            T.hardMode = true;
            Rest(5);
            score?.PointAt("spring-gate");
            Check(!sea.Up && !sea.Song && sea.Guide(actor, out var next) && next == ReefPin(sea.Spring) &&
                (bool)Call(ProgramType("DeepReef"), "LiveSpring"), "hardmode prompts a dive, not an automatic unlock");
            int start = tick;
            var target = ReefPin(sea.Vent);
            Vector2 delta = actor.Center - target;
            for (int k = 0; k < 440; k++)
            {
                // The lip itself can be a vine. Leave it horizontally,
                // then press down only inside the pool and away from ropes.
                Pulse(Steer(target.X, 3), down:actor.wet && actor.Center.X > ReefPin(sea.Spring).X + 52);
                Check(!actor.pulley, $"caught a vine during the hardmode dive at {actor.Center / 16}");
                delta = actor.Center - target;
                if (underRun > 0 && Math.Abs(delta.X) <= 9 && Math.Abs(actor.velocity.X) < .25f &&
                    delta.Y >= -8 && delta.Y <= 83)
                    break;
            }
            Write($"TREK-REEF-VENT t={tick} duration={tick-start} at={actor.Center / 16} gap={delta} " +
                $"wet={actor.wet} pulley={actor.pulley} held={rider.Held} rising={rider.Rising}");
            Check(actor.wet && underRun > 0 && Math.Abs(delta.X) <= 9 && delta.Y >= -8 && delta.Y <= 83 &&
                rider.Held == 0 && !rider.Rising && !sea.Up, "dive with controls held cannot start the rise");
            Rest(12);
            Check(rider.Held == 12 && !rider.Rising && !sea.Up, $"first uninterrupted interval held={rider.Held}");
            Pulse(down:true);
            Check(rider.Held == 0 && !rider.Rising && !sea.Up, "one direction input cancels the charge");
            Rest(15);
            Check(rider.Held == 15 && !rider.Rising && !sea.Up, "one tick before the spring responds");
            Pulse();
            Check(rider.Held == 16 && rider.Rising && !sea.Up, "the spring answers at 16, without granting progress yet");
            int charged = tick;
            float depth = actor.Center.Y;
            for (int k = 0; k < 180 && !sea.Up; k++)
            {
                Pulse();
                if (!sea.Up)
                    Check(rider.Rising && rider.Held == 16 + tick - charged,
                        $"unexpected interruption during free ascent t={tick} held={rider.Held} at={actor.Center / 16}");
                if (depth - actor.Center.Y > 56)
                    ReefFrame("upwell");
            }
            float lift = depth - actor.Center.Y;
            Write($"TREK-REEF-UPWELL t={tick} charge=12+cancel+15+1 riseTicks={tick - charged} " +
                $"lift={lift:F1}px at={actor.Center / 16} activated={sea.Up} held={rider.Held} rising={rider.Rising}");
            Check(sea.Up && !sea.Song && tick - charged >= 10 && tick - charged <= 180 && lift >= 112 &&
                !rider.Rising && rider.Held == 0 && actor.Center.Y <= target.Y - 120 &&
                sea.Guide(actor, out next) && next == ReefPin(sea.Heart),
                "ascent unlocks only upwelling and changes the guide to the whale heart");
            CheckReefState(sea, prior, true, false);
            ReturnToBank(sea);
            Check(!actor.wet && rider.Held == 0 && !rider.Rising, "bank after the current has answered");
        }

        void HearHeart(DeepMap sea)
        {
            Check(T.hardMode && !NPC.downedMoonlord && sea.Up && !sea.Song && ReefFixtureReady(),
                "Moon Lord gate at first whale rib");
            Rest(42);
            Check(rider.Attending == 0 && rider.Notes == 0 && !sea.Song, "no melody before the Moon Lord gate");
            NPC.downedMoonlord = true;
            Rest(11);
            Check(sea.Guide(actor, out var next) && next == ReefPin(sea.Heart) &&
                rider.Attending == 11 && rider.Notes == 0 && !sea.Song,
                "after Moon Lord, the guide names the first unplayed rib");
            Pulse(jump:true);
            Check(actor.velocity.Y < 0 && rider.Attending == 0 && rider.Notes == 0 && !sea.Song,
                "leaving the floor cancels the unplayed part of the first note");
            Land(DeepMap.Stand(sea.Heart), 6);
            AttendRib(sea, 0);
        }

        void AttendRib(DeepMap sea, int index)
        {
            int threshold = 24 + 8 * index;
            int count = rider.Attending;
            var spot = sea.Rib(index);
            Check(Vector2.Distance(actor.Bottom, DeepMap.Feet(spot)) <= 10 &&
                sea.Trail(actor.Center, 2, out var bone) && bone == ReefPin(spot) &&
                actor.velocity.Y == 0 && Math.Abs(actor.velocity.X) < 1f && !actor.pulley && !actor.wet &&
                rider.Notes == index && count >= 0 && count < threshold && sea.Up && !sea.Song,
                $"live bone {index + 1} start={count} notes={rider.Notes} position={actor.Bottom / 16}");
            Rest(threshold - 1 - count);
            score?.PointAt("before-note-" + (index + 1));
            Check(rider.Attending == threshold - 1 && rider.Notes == index && !sea.Song,
                "last quiet tick before note " + (index + 1));
            Pulse();
            Write($"TREK-REEF-RIB t={tick} index={index + 1} where={spot} prior={count} quiet={threshold} " +
                $"notes={rider.Notes} chorus={sea.Song} v={actor.velocity}");
            Check(rider.Notes == index + 1 && rider.Attending == 0 && sea.Up && sea.Song == (index == 2),
                "exact note length and ordered completion at rib " + (index + 1));
            if (index == 2)
                ReefFrame("chorus");
        }

        // The first free jump at the mouth is a per-run baseline. A
        // movement fixture can show that a return shaft really carries a
        // traveller farther than that jump, not just that a bit was saved.
        float observedJump, freeRise;

        void RideCurrent(ReefPath.Goal go)
        {
            if (freeRise != 0 || !actor.pulley || actor.Bottom.Y - go.Bottom.Y < 21 * 16)
                return;
            int x = (int)(actor.Center.X / 16), y = (int)(actor.Center.Y / 16);
            var code = ProgramType("DeepReef");
            // Avoid trying to demonstrate a long continuous ride across a
            // junction, a short decorative rope or a gap in the source.
            for (int h = 0; h <= 14; h++)
                if (!(bool)Call(code, "Current", x, y - h))
                    return;
            Rest(3);
            Check(actor.pulley && actor.releaseJump && !actor.wet && !rider.Driven &&
                travellingReef.Up && travellingReef.Song, "real return ascent begins on the living vine");
            int start = tick, freeTicks = 0, carried = 0;
            var before = actor.Center;
            float paidGrip = upVine;
            for (int n = 0; n < 75; n++)
            {
                Pulse(jump:true);
                if (!actor.pulley)
                {
                    freeTicks++;
                    Check(!actor.wet && !actor.mount.Active && !actor.HasBuff(BuffID.Gravitation) &&
                        actor.gravDir == 1 && actor.wings == 0 && !rider.Rising && rider.Drift == 0,
                        "the current alone carries this dry jump");
                    if (rider.Driven && actor.velocity.Y < -2f && (bool)Call(code, "Current", (int)(actor.Center.X / 16),
                        (int)(actor.Center.Y / 16))) carried++;
                }
                if (before.Y - actor.Center.Y >= 12 * 16) break;
            }
            freeRise = before.Y - actor.Center.Y;
            Write($"TREK-REEF-LIFT t={tick} from={before / 16} to={actor.Center / 16} free={freeTicks} " +
                $"active={carried} nativeJump={observedJump:F1}px lift={freeRise:F1}px held={actor.pulley} v={actor.velocity} driven={rider.Driven}");
            Check(!actor.pulley && rider.Driven && upVine - paidGrip < 2 && freeTicks >= 20 && carried >= 16 &&
                observedJump > 0 && freeRise >= 12 * 16 && freeRise > observedJump + 5 * 16 &&
                actor.velocity.Y < -2 && Math.Abs(actor.Center.X - before.X) < 9,
                "unassisted shaft lift must exceed normal jumping without climbing the rope");
            ledges++;
            ReefFrame("current");
            for (int n = 0; n < 50 && !actor.pulley; n++)
                Pulse(Steer(go.Bottom.X, 2), up:true);
            Check(actor.pulley && !rider.Driven && Math.Abs(actor.Center.X - go.Bottom.X) < 12 &&
                actor.Bottom.Y > go.Bottom.Y + 16, "return to a real grip above the free lift");
            grips++;
            Write($"TREK-REEF-CURRENT dt={tick - start} regrip={actor.Center / 16} freeRise={freeRise:F1}px noWarp=true driven={rider.Driven}");
        }

        void DisconnectedSail(DeepMap sea, byte[] prior)
        {
            CheckReefState(sea, prior, true, true);
            Check(sea.Guide(actor, out var next) && next == ReefPin(sea.Mouth) &&
                T.netMode == NetmodeID.Server && ReefFixtureReady(),
                "completed chorus points back to the mouth in an isolated world");
            var start = actor.Center;
            for (int k = 0; k < 25; k++) Pulse(down:true);
            Check(rider.Transit == 25, "partial return charge");
            Pulse();
            Check(rider.Transit == 0, "return stops when released");
            for (int k = 0; k < 59; k++) Pulse(down:true);
            Check(rider.Transit == 59 && Vector2.DistanceSquared(actor.Center, start) <= 1,
                "one tick before the return request");
            for (int k = 0; k < 8; k++)
            {
                Pulse(down:true);
                Check(rider.Transit == 0 && Vector2.DistanceSquared(actor.Center, start) <= 1,
                    "no teleport and no repeat request while held in an unconnected server slot");
            }
            Pulse();
            Write($"TREK-REEF-RETURN t={tick} charge=25+cancel+59+1 noClient=true " +
                $"delta={Vector2.Distance(actor.Center, start):F1}px onlineTeleport=untested");
        }
    }
}
