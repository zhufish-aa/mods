using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using T = Terraria.Main;

namespace SoundingLab;

public sealed partial class Probe
{
    sealed partial class Trek
    {
        sealed partial class ReefScore
        {
            readonly Point[][] features = { Array.Empty<Point>(), Array.Empty<Point>(), Array.Empty<Point>() };
            Rectangle[] columns = Array.Empty<Rectangle>();
            Func<int, int, int> nativeBand;
            Func<int, int, bool> flowing;
            Func<Point, bool> pod;
            Func<Point, int, bool> intact;
            Func<bool> canPick;
            ReefNotes rider;
            MethodInfo prompt;
            int lastKind = -2, prompts, noteMask;
            readonly int[] checkedByKind = new int[6];

            void LoadChart()
            {
                var map = ProgramType("DeepReef");
                nativeBand = map.GetMethod("SurveyBand", LocalStatic).CreateDelegate<Func<int, int, int>>();
                flowing = map.GetMethod("Current", LocalStatic).CreateDelegate<Func<int, int, bool>>();
                intact = map.GetMethod("Survives", LocalStatic).CreateDelegate<Func<Point, int, bool>>();
                pod = map.GetMethod("HasPod", LocalStatic).CreateDelegate<Func<Point, bool>>();
                prompt = map.GetMethod("Prompt", LocalStatic);
                rider = new ReefNotes(player);
                var type = ProgramType("WhaleRider");
                var hand = typeof(Player).GetMethods().Single(m => m.Name == "GetModPlayer" &&
                    m.IsGenericMethodDefinition && m.GetParameters().Length == 0).MakeGenericMethod(type).Invoke(player, null);
                canPick = type.GetProperty("CanPick", Instance).GetMethod.CreateDelegate<Func<bool>>(hand);
                // A missing or inactive reader mustn't get a false beacon. These
                // detached negative controls are never put in a game slot.
                foreach (Player p in new Player[]{ null, new(){active=false},
                    new(){active=true,dead=true}, new(){active=true,ghost=true} })
                    Check(!lamp(p, out var blank, out int absent) && absent == -1 && blank == default,
                        "no field target for absent, inactive, dead or ghost reader");
                // Read only the actual server survey, not the private list being
                // searched by FieldTales. The serialized columns and features are
                // the independent inventory against which candidates are tested.
                using var m = new MemoryStream(JipBytes(sea.System.NetSend), false);
                using var r = new BinaryReader(m);
                Point Pair() => new(r.ReadInt16(), r.ReadInt16());
                Rectangle Box() => new(r.ReadInt16(), r.ReadInt16(), r.ReadInt16(), r.ReadInt16());
                Check(r.ReadBoolean() == sea.Present, "real survey availability");
                if (sea.Present)
                {
                    Check(Box() == sea.Bounds, "extent in the outgoing survey");
                    Box();
                    Check(Pair() == sea.Mouth && Pair() == sea.Middle && Pair() == sea.Spring &&
                        Pair() == sea.Heart && !r.ReadBoolean() && !r.ReadBoolean(), "fresh chart operands");
                    for (int band = 0; band < 3; band++)
                        features[band] = Enumerable.Range(0, r.ReadByte()).Select(_ => Pair()).ToArray();
                    columns = Enumerable.Range(0, r.ReadByte()).Select(_ => Box()).Where(w => w.Width == 3).ToArray();
                    Check(features.All(group => group.Length > 0) && columns.Length > 0, "physical landmark inventory");
                }
                Check(m.Position == m.Length, "no unaccounted chart bytes");
                run.Write($"TREK-REEF-LAMP-START counts={string.Join("/",features.Select(f=>f.Length))} " +
                    $"lifts={columns.Length} rejected=4 itemRequired=false");
            }

            (int kind, Vector2 at) ExpectedLamp(int native, Vector2 chart)
            {
                if (!sea.Present) return (-1, default);
                Vector2 here = player.Center;
                const float range = 48 * 16, currentRadius = 24 * 16;
                if (native >= 0)
                {
                    bool wet = player.wet && !player.honeyWet && !player.lavaWet && !player.shimmerWet;
                    if (wet && sea.Trail(here, 1, out var air) && Vector2.DistanceSquared(here, air) < range * range)
                        return (1, air);
                    if (native == 2 && NPC.downedMoonlord && sea.Up && !sea.Song &&
                        (uint)rider.Notes < 3 && intact(sea.Rib(rider.Notes), 2))
                        return (2, ReefPin(sea.Rib(rider.Notes)));
                    if (sea.Up)
                    {
                        Vector2 nearest = columns.Select(w =>
                            new Point(w.X + 1, Math.Clamp((int)(here.Y / 16), w.Y, w.Bottom - 1)))
                            .Where(p => flowing(p.X, p.Y)).Select(p => ReefPin(p))
                            .Where(p => Vector2.DistanceSquared(here,p) < currentRadius * currentRadius)
                            .OrderBy(p => Vector2.DistanceSquared(here,p)).FirstOrDefault();
                        if (nearest != default) return (3, nearest);
                    }
                    if (native == 0 && canPick())
                    {
                        Vector2 ripe = features[0].Where(f => pod(f)).Select(f => ReefPin(f) - new Vector2(0,66))
                            .Where(p => Vector2.DistanceSquared(here,p) < range * range)
                            .OrderBy(p => Vector2.DistanceSquared(here,p)).FirstOrDefault();
                        if (ripe != default) return (0, ripe);
                    }
                    if (native > 0 && sea.Trail(here, native, out var item) && Vector2.DistanceSquared(here,item) < range * range)
                        return (native, item);
                }
                return (chart == ReefPin(sea.Cap) ? 4 : 5, chart);
            }

            void InspectLamp(int band, bool milestone, string label)
            {
                var cell = player.Center.ToTileCoordinates();
                var pos = player.position;
                var speed = player.velocity;
                int owner = T.myPlayer, life = player.statLife, notes = rider.Notes;
                bool wind = rider.Wind;
                var clock = lampCost.Start();
                bool found = lamp(player, out var at, out int kind);
                lampCost.Stop(clock);
                int native = nativeBand(cell.X, cell.Y);
                bool known = sea.Guide(player, out var chart);
                Check(known == sea.Present && (native < 0 || native == band), "chart and natural field consistency");
                var planned = ExpectedLamp(native, chart);
                Check(found == known && kind == planned.kind && at == planned.at &&
                    (!found || DeepMap.InWorld(at)), $"wrong field lamp {label} t={run.tick} at={player.Center/16} " +
                    $"zone={band}/{native} expected={planned.kind}@{planned.at/16} got={kind}@{at/16}");
                if (found)
                {
                    if (kind < 3)
                        Check(features[kind].Any(p => ReefPin(p) - (kind == 0 ? new Vector2(0, 66) : Vector2.Zero) == at &&
                            (kind == 0 ? pod(p) : intact(p, kind))), "beacon names a real surviving feature");
                    if (kind == 0) Check(!rider.Wind, "no second wind target while carrying a seed");
                    checkedByKind[kind]++;
                    lampMask |= 1 << kind;
                }
                int cue = -1;
                if (milestone)
                {
                    object c = prompt.Invoke(null, new object[] { player });
                    var ct = c.GetType();
                    cue = (int)ct.GetProperty("Code", Instance).GetValue(c);
                    if (cue > 0)
                    {
                        Check(!string.IsNullOrWhiteSpace((string)ct.GetProperty("Text", Instance).GetValue(c)) &&
                            !string.IsNullOrWhiteSpace((string)ct.GetProperty("Icon", Instance).GetValue(c)),
                            "field cue has text and icon");
                        prompts++;
                    }
                    if (label == "spawn" && sea.Present) Check(kind == 4, "outside: start at the actual well cap");
                    if (label == "crown" && sea.Cap != sea.Mouth)
                        Check(kind == 5 && chart == ReefPin(sea.Mouth) && cue == 1, "closed well directs us below");
                    if (label == "swim")
                        Check(kind == 1 && cue == 5 && Math.Abs(at.Y - ReefPin(sea.Spring).Y) < 24,
                            "submerged: actual nearest air above the vent");
                    if (label == "heart") Check(cue == 9, "no invitation to sing before Moon Lord");
                    if (label.StartsWith("before-note-", StringComparison.Ordinal))
                    {
                        Check((uint)notes < 3 && kind == 2 && at == ReefPin(sea.Rib(notes)) && cue == 11 + notes,
                            "the next intact rib takes precedence over nearby landmarks");
                        noteMask |= 1 << notes;
                    }
                }
                Check(player.position == pos && player.velocity == speed && player.statLife == life &&
                    T.myPlayer == owner && rider.Wind == wind && rider.Notes == notes,
                    "reading the field lamp must not move, award a seed or progress the song");
                bearings++;
                if (milestone || kind != lastKind)
                    run.Write($"TREK-REEF-LAMP label={label} t={run.tick} here={player.Center/16} zone={band} " +
                        $"native={native} kind={kind} spot={at/16} chart={chart/16} wet={player.wet} cue={cue}");
                lastKind = kind;
            }

            void ConfirmBearings(bool bed)
            {
                if (bed)
                    Check(lampMask == (sea.Present ? 16 : 0), "a remote bed is not part of a natural trail");
                else
                {
                    Check((lampMask & 54) == 54 && prompts >= 3, "real surface, chart, breath and rib readings");
                    if (run.mode == "reefrise")
                        Check(noteMask == 7 && checkedByKind[3] > 0, "three successive ribs and a working lift");
                    else Check(noteMask == 0 && checkedByKind[3] == 0, "no early lift or active song");
                }
                run.Write($"TREK-REEF-LAMP-END reads={bearings} counts={string.Join("/",checkedByKind)} " +
                    $"cues={prompts} notes={noteMask} world={T.worldName}");
            }
        }
    }
}
