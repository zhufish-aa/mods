using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace Aftertides;

public sealed partial class DeepReef
{
    internal static int HomeShelf(Point cell) => SurveyBand(cell.X,cell.Y);
    // A bearing is a clue about a surviving feature, not the ability to
    // teleport or route through stone. Ignore the large mouth and dry wells.
    internal static bool FindLift(Vector2 here,out Vector2 where)
    {
        where=default;
        if(!Upwelling) return false;
        float limit=24*24*256;
        foreach(var w in Wells)
        {
            if(w.Width!=3 || w.Height<2)continue;
            int i=w.X+1, j=Math.Clamp((int)(here.Y/16),w.Y,w.Bottom-1);
            if (!Current(i,j)) continue;
            Vector2 candidate=World(new Point(i,j));
            float d=Vector2.DistanceSquared(here,candidate);
            if (d>=limit)continue;
            limit=d; where=candidate;
        }
        return where!=default;
    }

    internal static bool RipePod(Vector2 here,out Vector2 tip)
    {
        tip=default;
        float dd=48*48*256;
        foreach(Point pod in Tracks[0])
        {
            Vector2 src=World(pod)-new Vector2(0,66);
            float d=Vector2.DistanceSquared(here,src);
            if (d<dd && HasPod(pod)) { dd=d; tip=src; }
        }
        return tip!=default;
    }
}

public static class FieldTales
{
    public static bool Bearing(Player p,out Vector2 spot,out int kind)
    {
        spot=default; kind=-1;
        if(p==null || !p.active || p.dead || p.ghost || !DeepReef.Present) return false;
        Vector2 here=p.Center;
        var key=here.ToTileCoordinates();
        int band=DeepReef.HomeShelf(key);
        if (band>=0)
        {
            var rider=p.GetModPlayer<WhaleRider>();
            if (p.wet && !p.honeyWet && !p.lavaWet && !p.shimmerWet &&
                DeepReef.Trail(here,1,out spot) && Vector2.DistanceSquared(spot,here)<48*48*256)
            { kind=1; return true; }
            if (band==2 && NPC.downedMoonlord && DeepReef.Upwelling && !DeepReef.Chorus &&
                rider.Notes>=0 && rider.Notes<3 && DeepReef.Survives(DeepReef.Rib(rider.Notes),2))
            {
                spot=DeepReef.World(DeepReef.Rib(rider.Notes)); kind=2; return true;
            }
            if(DeepReef.FindLift(here,out spot)) { kind=3; return true; }
            if (band==0 && rider.CanPick && DeepReef.RipePod(here,out spot))
            { kind=0; return true; }
            if (band>0 && DeepReef.Trail(here,band,out spot) && Vector2.DistanceSquared(spot,here)<48*48*256)
            { kind=band; return true; }
        }
        if(!DeepReef.TryGuide(p,out spot))return false;
        kind=spot==DeepReef.World(DeepReef.Cap) ? 4 : 5;
        return true;
    }
}
