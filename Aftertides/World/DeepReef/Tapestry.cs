using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace Aftertides;

// Every image on these walls is cut by the wall grid. A hammer removes the
// corresponding patch, a painted tile uses native paint, and excavating a
// plant's actual supporting stone eliminates the entire plant above it.
public abstract partial class SeaVeil
{
    static readonly string[] Back = {"DeepReef/Relief0","DeepReef/Relief1","DeepReef/Relief2"};
    public override bool PreDraw(int i,int j,SpriteBatch batch)
    {
        Tile t = Main.tile[i,j];
        if (t.IsWallInvisible || t.WallColor != 0 || !DeepReef.Extent.Contains(i,j)) return true;
        if (t.HasUnactuatedTile && Main.tileBlockLight[t.TileType] && t.Slope == 0 && !t.IsHalfBlock &&
            !t.IsTileInvisible) return false;
        var where = GalleryWall.DrawAt(i,j);
        Color light = t.IsWallFullbright ? Color.White : Lighting.GetColor(i,j);
        int u = i & 63, v = j & 63;
        // A seamless square of real layered slate. It stays behind foreground stone even at 200% camera zoom.
        batch.Draw(Ink.Art(Back[Shelf]),where,new Rectangle(u*8,v*8,8,8),light,
            0,Vector2.Zero,2f,SpriteEffects.None,0);
        DeepReef.ReliefAt(i,j,where,batch,light);
        return false;
    }

    public override void ModifyLight(int i,int j,ref float r,ref float g,ref float b)
    {
        if (!DeepReef.Extent.Contains(i,j)) return;
        Tile t=Main.tile[i,j];
        if(t.IsWallInvisible || t.WallColor != 0 || t.HasUnactuatedTile && Main.tileBlockLight[t.TileType]) return;
        // Sparse bioluminescence sources. Lighting, not a hand-applied screen
        // tint, decides whether a traveller sees through an unmined wall.
        bool glow = false;
        if (Shelf == 1 && t.LiquidAmount > 96 && (i*17+j*41)%31 == 0)
        {
            glow = true; r=.045f; g=.23f; b=.29f;
        }
        if (Shelf == 2 && DeepReef.Whale.Contains(i,j) && (i*13 + j*31)%61 == 0)
        {
            float power = DeepReef.Chorus ? .85f : .46f;
            glow = true; r=.62f*power; g=.72f*power; b=power;
        }
        if (!glow && (i % 2 == 0 || j % 2 == 0)) return;
        var points = DeepReef.Signs(Shelf);
        for(int m=0;m<points.Count;m++)
        {
            var anchor = points[m];
            if (Math.Abs(anchor.X-i)>1 || Math.Abs(anchor.Y-j-2)>1 ||
                !DeepReef.Survives(anchor,Shelf)) continue;
            if (Shelf==0) { r=.65f; g=.37f; b=.15f; }
            if (Shelf==1) { r=.14f; g=.61f; b=.74f; }
            if (Shelf==2) { r=.47f; g=.55f; b=.84f; }
            return;
        }
    }
}

public sealed partial class DeepReef
{
    static readonly string[] Detail = {
        "DeepReef/Sprig0","DeepReef/Sprig1","DeepReef/Sprig2","DeepReef/Sprig3",
        "DeepReef/Hollow","DeepReef/Cistern","DeepReef/Nacre","DeepReef/Fan",
        "DeepReef/Crown","DeepReef/Bells","DeepReef/Fountain","DeepReef/Tuning"
    };
    readonly record struct Plant(Rectangle Area, Point Bed, int Band, int Type, bool Mirror, bool Key);
    static readonly Dictionary<Point,Plant> Garden = new();
    static Rectangle viewed;
    static Point bedMarker;
    static ulong gardenTick;
    static void ForgetGarden() { Garden.Clear(); viewed = default; bedMarker = default; gardenTick = 0; }

    static int Mix(int a,int b)
    {
        unchecked
        {
            uint i = (uint)(a*1836311903 + b*558731);
            i ^= i << 13; i ^= i >> 17;
            return (int)((i ^ i << 5)&0x7fffffff);
        }
    }

    static void Replant(int i,int j)
    {
        const int spread=27;
        var view = new Rectangle((int)Main.screenPosition.X/16,(int)Main.screenPosition.Y/16,
            Main.screenWidth/16+2,Main.screenHeight/16+2);
        view.Inflate(spread,spread);
        view = Rectangle.Intersect(view,Extent);
        if (viewed == view && Main.GameUpdateCount == gardenTick && bedMarker == Mouth) return;
        int dx = view.Left-viewed.Left, dy = view.Top-viewed.Top;
        if (bedMarker == Mouth && viewed.Contains(i,j) && Math.Abs(dx)<12 && Math.Abs(dy)<12 &&
            Main.GameUpdateCount >= gardenTick && Main.GameUpdateCount-gardenTick < 42) return;
        Garden.Clear(); viewed=view; bedMarker=Mouth; gardenTick=Main.GameUpdateCount;
        var nearby = view; nearby.Inflate(20,20);

        void PlantAt(int x,int y,int band,int type,int width,int height,bool hanging,bool key=false)
        {
            if (!nearby.Contains(x,y) || StoneBand(Main.tile[x,y]) != band) return;
            int seed = Mix(x,y);
            var area = new Rectangle(x-width/2,hanging ? y+1 : y-height,width,height);
            if (!view.Intersects(area) || !key && Whale.Intersects(area)) return;
            if (!key)
            {
                int cells=0;
                for (int u=area.Left;u<area.Right;u+=2)
                    for (int v=area.Top;v<area.Bottom;v+=2)
                    {
                        if (Garden.ContainsKey(new Point(u,v))) return;
                        if (Open(u,v) && WallBand(u,v) == band) cells++;
                    }
                if (cells < width*height*.12f) return;
            }
            var plant = new Plant(area,new Point(x,y),band,type,(seed&1)!=0,key);
            for (int u=area.Left;u<area.Right;u++)
                for (int v=area.Top;v<area.Bottom;v++)
                    Garden.TryAdd(new Point(u,v),plant);
        }

        for(int k=0;k<3;k++)
        {
            var p=Rib(k);
            if (!nearby.Contains(p) || !Survives(p,2)) continue;
            PlantAt(p.X,p.Y+1,2,k==0 ? 7 : k==1 ? 3 : 11,4+k,4+k,false,true);
        }
        foreach (Point p in Tracks[0])
        {
            if (!nearby.Contains(p) || !Survives(p,0)) continue;
            if (p==Mouth && Cap!=Mouth)
            {
                int arm=StoneBand(Main.tile[p.X+2,p.Y-7])==0 ? 2 : -2;
                PlantAt(p.X+arm,p.Y-7,0,0,7,7,true,true);
                continue;
            }
            for (int h=4;h<=24 && h<p.Y;h++)
            {
                if (Open(p.X,p.Y-h)) continue;
                int size = Math.Min(h-1,14);
                PlantAt(p.X,p.Y-h,0,4,size+1,size,true,true);
                break;
            }
        }
        foreach (Point p in Tracks[1])
        {
            if (!nearby.Contains(p) || !Survives(p,1)) continue;
            for (int h=3;h<=12;h++)
            {
                if (Open(p.X,p.Y-h)) continue;
                bool reef=Mix(p.X,p.Y)%3==0;
                PlantAt(p.X,p.Y-h,1,reef?9:5,Math.Min(h-1,reef?5:6),Math.Min(h,reef ? 6:8),true,true);
                break;
            }
            for (int h=1;h<=19;h++)
            {
                if (Open(p.X,p.Y+h)) continue;
                if (p.X == Vent.X && p.Y == Source.Y) PlantAt(p.X,p.Y+h,1,Upwelling?10:6,11,14,false,true);
                else
                {
                    int choice=Mix(p.Y,p.X)%4;
                    PlantAt(p.X,p.Y+h,1,choice==2 ? 2:1,choice+4,choice+5,false,true);
                }
                break;
            }
        }

        // A fixed world lattice is only a lookup accelerator. The bough lands
        // at an actual irregular roof or floor, never at the lattice position.
        for (int a = nearby.Left/17; a<=nearby.Right/17; a++)
        for (int b = nearby.Top/13; b<=nearby.Bottom/13; b++)
        {
            int seed = Mix(a,b), x = a*17+2+seed%13;
            int p = b*13 + 1 + (seed>>4)%8;
            for (int d=0;d<12;d++)
            {
                int y = p+d;
                if (!Extent.Contains(x,y)) continue;
                int band = StoneBand(Main.tile[x,y]);
                if (band < 0) continue;
                int size=4+(seed>>12)%4;
                if (band==0 && Open(x,y+1))
                    PlantAt(x,y,0,(seed%5==0)?4:0,size+1,size,true);
                else if (band==1 && Open(x,y-1))
                    PlantAt(x,y,1,Main.tile[x,y-1].LiquidAmount>0 ? 2 : 1,size,size+1,false);
                else if (band==2 && Open(x,y-1))
                    PlantAt(x,y,2,(seed%3==0)?7:3,size,size+1,false);
                else continue;
                break;
            }
        }
    }

    static Rectangle Patch(int i,int j,Rectangle target,Rectangle source,bool reverse)
    {
        int u = reverse ? target.Right - i - 1 : i - target.X, v = j - target.Y;
        int x0 = u*source.Width/target.Width, y0 = v*source.Height/target.Height;
        return new Rectangle(source.X+x0,source.Y+y0,
            (u+1)*source.Width/target.Width-x0,(v+1)*source.Height/target.Height-y0);
    }

    internal static void ReliefAt(int i,int j,Vector2 where,SpriteBatch batch,Color light)
    {
        Rectangle dest = new((int)where.X,(int)where.Y,16,16);
        if (Whale.Contains(i,j))
        {
            var fossil = Patch(i,j,Whale,new Rectangle(131,2,762,252),false);
            var boneTint = Chorus ? new Color(206,237,255) : new Color(204,194,188);
            var shade = new Color(light.ToVector3()*boneTint.ToVector3());
            batch.Draw(Ink.Art("DeepReef/Ribs"),dest,fossil,shade);
        }
        if (!viewed.Contains(i,j) || bedMarker != Mouth || Main.GameUpdateCount-gardenTick>=42) Replant(i,j);
        if (!Garden.TryGetValue(new Point(i,j),out var plant) ||
            StoneBand(Main.tile[plant.Bed.X,plant.Bed.Y]) != plant.Band) return;
        int kind = plant.Type;
        if (kind==6 && Upwelling) kind=10;
        float tint = plant.Key ? .94f : (plant.Type==4||plant.Type==7 ? .72f : .79f);
        var painted = Color.Lerp(Color.Black,light,tint);
        if(kind==10 && Main.myPlayer<Main.maxPlayers)
        {
            var hand=Main.LocalPlayer.GetModPlayer<WhaleRider>();
            if(hand.FlashAge<34 && hand.Tone==1 && Vector2.DistanceSquared(hand.Echo,World(Vent))<230*230)
            {
                float reveal=VFXEasing.EaseInOutQuint(hand.FlashAge/26f);
                if(reveal<1)Deploy(batch,i,j,plant,6,dest,painted*(1-reveal));
                painted*=reveal;
            }
        }
        Deploy(batch,i,j,plant,kind,dest,painted);
    }
    // The zero of every strip is in plant space, not tile space. A damaged
    // wall can remove individual tiles and a removed root can fell a whole
    // plant, without leaving an uncut sprite hovering in the foreground.
    static void Deploy(SpriteBatch b,int i,int j,Plant plant,int kind,Rectangle tile,Color pigment)
    {
        var tex=Ink.Art(Detail[kind]);
        bool reverse=plant.Mirror;
        var mirror=reverse?SpriteEffects.FlipHorizontally:SpriteEffects.None;
        var area=plant.Area;
        if(Glass.Quiet || kind==7)
        {
            b.Draw(tex,tile,Patch(i,j,area,tex.Bounds,reverse),pigment,0,Vector2.Zero,mirror,0);
            return;
        }
        bool hanging=plant.Bed.Y<area.Top;
        int w=area.Width*16, h=area.Height*16;
        int low=(j-area.Top)*16, left=(i-area.Left)*16;
        float clock=FieldTime,seed=(Mix(plant.Bed.X,plant.Bed.Y)&127)*.41f;
        bool water=plant.Band==1;
        float tempo=water?1.34f:plant.Band==0?2.42f:1.91f;
        float lag=clock*tempo+seed;
        float size=kind switch {6=>1.8f,10=>6.4f,11=>3f,4=>2.2f,0=>5.2f,_=>3.8f};
        float Bend(float section)
        {
            float arm=hanging?section:1-section;
            if(kind==6)
            {
                // The upper valve breathes against a fixed hinge and foot.
                float valve=Math.Clamp((.63f-section)*4f,0,1);
                return size*valve*MathF.Sin(lag)*MathF.Sin(arm*2.53f);
            }
            // Fronds follow a wave; rootlets trail a gust from their crown.
            // A chime is not kelp: ring as a pendulum around the suspension.
            if(kind==11)
                return arm*size*(MathF.Sin(lag*1.36f)+.24f*MathF.Sin(lag*2.71f+section));
            float phase=water?lag-arm*3.1f:lag-arm*1.28f;
            float bow=MathF.Sin(phase)+.27f*MathF.Sin(phase*2.11f+seed);
            if(kind==10)bow+=.43f*MathF.Sin(5.3f*arm-clock*3.93f);
            return arm*(.54f+.46f*arm)*size*bow;
        }
        // Point-sampled four-pixel bands retain a crisp pixel silhouette.
        // Both neighbouring tiles use exactly the same quantised endpoints.
        for(int strip=0;strip<16;strip+=4)
        {
            int offset=(int)MathF.Round(Bend((low+strip+2f)/h));
            int u=Math.Max(0,left-offset),end=Math.Min(w,left+16-offset);
            if(u>=end)continue;
            int x0=(reverse?w-end:u)*tex.Width/w;
            int x1=(reverse?w-u:end)*tex.Width/w;
            int y0=(low+strip)*tex.Height/h, y1=(low+strip+4)*tex.Height/h;
            if(x1<=x0 || y1<=y0)continue;
            var piece=new Rectangle(tile.X+u-left+offset,tile.Y+strip,end-u,4);
            b.Draw(tex,piece,new Rectangle(x0,y0,x1-x0,y1-y0),pigment,0,Vector2.Zero,mirror,0);
        }
    }
}
