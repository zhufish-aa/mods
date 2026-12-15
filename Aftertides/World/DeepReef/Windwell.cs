using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.WorldBuilding;

namespace Aftertides;

public sealed partial class DeepReef
{
    // The first five-wide shaft, if present, descends from open sky. The
    // three-wide updrafts carved in older surveys have a different footprint.
    // This extends the original v1 well list without changing its wire schema.
    public static Point Cap
    {
        get
        {
            if (!Present || Wells.Count==0) return Mouth;
            var w = Wells[0];
            return w.Width==5 && w.X+2==Mouth.X && w.Bottom==Mouth.Y+1 ?
                new Point(Mouth.X,w.Y) : Mouth;
        }
    }

    sealed class SkyCut
    {
        readonly Dictionary<int,(int floor,int blocked)> line = new();
        readonly bool[] geology;
        readonly Point corner;
        readonly int radius;
        internal int ClearColumns { get; private set; }
        internal int Tested => line.Count;
        internal SkyCut(bool[] types,int left,int top,bool slim)
        {
            geology=types; corner=new Point(left,top); radius=slim?1:2;
        }
        bool Natural(int i,int j)
        {
            var t = Main.tile[i,j];
            // Keep every liquid, ruin, living tree, wire and other mod out of
            // this well. Free-falling sand next to a lip is not a safe roof.
            return t.LiquidAmount==0 && KarstWorld.BankAccepts(t,geology) &&
                (!t.HasTile || t.TileType is not (TileID.Sand or TileID.Silt));
        }
        static bool StableSide(int x,int y)
        {
            var t=Main.tile[x,y];
            return t.LiquidAmount==0 && (!t.HasTile || t.TileType is not (TileID.Sand or TileID.Silt));
        }
        bool ClearAir(int x,int y)
        {
            for (int a=x-radius;a<=x+radius;a++)
                for (int b=y-8;b<y;b++)
                {
                    if(!Natural(a,b))return false;
                    if(Open(a,b))continue;
                    // A one-step hillside is not a cave roof. Rest the cap
                    // at the higher shoulder, without shaving off a hill,
                    // cutting a tree or touching the airspace above either.
                    if(radius!=1 || a==x || b!=y-1 ||
                        Main.tile[a,b].TileType is not (TileID.Grass or TileID.Dirt or TileID.Stone))
                        return false;
                }
            return true;
        }
        (int,int) Scan(int x)
        {
            int first=Math.Max(86,(int)(Main.worldSurface*.45)), last=corner.Y+6;
            for (int y=first;y<=last;y++)
            {
                if (Open(x,y) || !ClearAir(x,y)) continue;
                // The sky above the lip must be truly open, not the eight dry
                // tiles of an air pocket underneath a mountain. Shelves and
                // floating islands overhead also divert the candidate.
                for(int j=42;j<y-8;j++) if(!Open(x,j)) return (0,0);
                int lip=radius==1 && (!Open(x-1,y-1) || !Open(x+1,y-1)) ? y-1 : y;
                int feet=0;
                for (int i=x-radius;i<=x+radius;i++)
                    if (!Open(i,y) && Natural(i,y)) feet++;
                if (feet<(radius==1 ? 2 : 3) || Open(x-1,y+1) || Open(x+1,y+1)) continue;
                // Forest cap, not a sky island. Fourteen cells of normal
                // subsurface below it distinguish a real cliff from a boulder.
                int covered=0;
                for (int j=y+1; j<=y+16; j++) if (!Open(x,j)) covered++;
                if (covered<8) continue;
                bool possible=true;
                int limit=corner.Y+156;
                for (int j=lip; j<limit; j++)
                {
                    // A second-pass fissure may use the natural shoulders instead
                    // of replacing them. Never open a side seep or leave a sand
                    // overhang on an exposed wall; retain both ore and props.
                    if(radius==1 && (!StableSide(x-2,j) || !StableSide(x+2,j))) { limit=j; break; }
                    for (int i=x-radius; i<=x+radius; i++)
                        if (!Natural(i,j)) { possible=false; break; }
                    if (!possible) { limit=j; break; }
                }
                if (limit>corner.Y+7 && GenVars.structures.CanPlace(new Rectangle(x-radius,lip-3,radius*2+1,corner.Y-lip+9),geology,0))
                    { ClearColumns++; return(lip,limit); }
            }
            return(0,0);
        }
        internal int Head(int u,int v)
        {
            int x=corner.X+u, y=corner.Y+v;
            if (!line.TryGetValue(x,out var k)) line[x]=k=Scan(x);
            if (k.floor<80 || k.blocked<=y+1 || y-k.floor<13 || y-k.floor>275 ||
                !GenVars.structures.CanPlace(new Rectangle(x-radius,corner.Y+6,radius*2+1,Math.Max(1,v-3)),geology,0))
                return int.MinValue;
            return k.floor-corner.Y-1;
        }
    }

    static void OpenCrown(Point corner,Thalweg plan)
    {
        int x=Mouth.X, roof=corner.Y+plan.Head+1;
        int rim=plan.Fissure ? 1 : 2;
        int span=Mouth.Y-roof;
        var shape = new Rectangle(x-2,roof-1,5,span+2);
        int ledge=roof;
        // Seal each natural mineral band in situ rather than removing, cloning
        // or downgrading an ore. A loose stone in the middle of a drop makes
        // a poor landing: every mineral row receives shoulders on both sides.
        for (int y=roof;y<=Mouth.Y;y++)
        {
            bool band=y==ledge;
            for (int i=x-1;i<=x+1;i++)
            {
                var t=Main.tile[i,y];
                if (t.HasTile && KarstWorld.Valuable(t.TileType)) band=true;
            }
            if (y==ledge)
            {
                ledge+=10+((x+y*3)&3);
                if (ledge>Mouth.Y-6) ledge=Mouth.Y+5;
            }
            for (int i=x-rim;i<=x+rim;i++)
            {
                // Near the chamber only clear the vertical interior. Leave
                // the two side exits into the natural grove and its own vine.
                if (y>=Mouth.Y-6 && Math.Abs(x-i)==2) continue;
                var t=Main.tile[i,y];
                bool ore=t.HasTile && KarstWorld.Valuable(t.TileType);
                if (!ore)
                {
                    t.ClearEverything();
                    if (band || Math.Abs(x-i)==2) t.ResetToType((ushort)Stone(0));
                }
                t.WallType=(ushort)Veil(0);
            }
        }
        for (int i=x-rim;i<=x+rim;i++)
            for (int y=roof;y<=Mouth.Y;y++)
            {
                if (Main.tile[i,y].HasTile) WorldGen.TileFrame(i,y,true,true);
                WorldGen.SquareWallFrame(i,y);
            }
        Extent=Rectangle.Union(Extent,shape);
        Wells.Insert(0,shape);
        // Persist the five-wide registration envelope so v1 saves and
        // third-party readers need no new flags. Only the tested footprint is cut.
        GenVars.structures.AddProtectedStructure(new Rectangle(x-rim,roof-1,rim*2+1,span+2));
    }
}
