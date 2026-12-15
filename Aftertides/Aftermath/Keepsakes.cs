using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader.IO;

namespace Aftertides;

// Each walk can leave ONE little scene at the actual site. No new tiles,
// tile entities, dropped items or player identifiers. Replaying relocates the
// scene rather than adding copies. Destroying its props hides it until repaired.
internal readonly record struct ShoreSite(uint Root,uint Other=0,uint Tail=0,byte Mood=0,ushort Watch=0)
{
    static uint Grid(Vector2 p) {
        int x=(int)(p.X/16),y=(int)(p.Y/16);
        return (uint)x<=65535&&(uint)y<=65535&&WorldGen.InWorld(x,y,4)?(uint)x|((uint)y<<16):0;
    }
    static Vector2 World(uint k)=>k==0?default:new((k&65535)*16+8,(k>>16)*16+8);
    internal Vector2 A=>World(Root);
    internal Vector2 B=>World(Other);
    internal Vector2 C=>World(Tail);
    internal ShoreSplit Splits=>ShoreSplit.Restore(Watch,Mood);
    static bool Pair(int i)=>i is 1 or 2 or 5 or 7 or 8 or 12 or 15 or 17;
    static bool Three(int i)=>i is 1 or 7;
    static bool Choice(int i)=>i is 12 or 13 or 19;
    internal bool Valid(int i)=>Root!=0 && Grid(A)==Root &&
        (i==10?Other==0||WellRay.Read(Other,out _):!Pair(i)?Other==0:Other!=0&&Grid(B)==Other) &&
        (!Three(i)?Tail==0:Tail!=0&&Grid(C)==Tail) &&
        (i switch {12=>Mood<=60,13=>Mood<8,19=>ShoreWalk.Ending(Mood)>=0,_=>Mood==0});
    internal static ShoreSite At(ShoreWalk w,Vector2 player)=>w.Page switch {
        1=>new(Grid(w.B),Grid(w.A),Grid(w.C)), // crown, two banks
        2=>new(Grid(w.A),Grid(player)),
        3 or 4=>new(Grid(w.B)),
        5=>new(Grid(w.A),Grid(w.C)),
        7=>new(Grid(w.C),Grid(w.A),Grid(w.B)), // bed, two trunks
        8=>new(Grid(w.B),Grid(player)),
        10=>new(Grid(w.A),w.Drawing.Ink()),
        12=>new(Grid(w.A),Grid(w.B),0,(byte)w.Other,new ShoreSplit(w.Count,w.Age).Pack()),
        13=>new(Grid(w.A),0,0,(byte)(w.Seed%8)),
        15=>new(Grid(w.C),Grid(w.B)),
        16=>new(Grid(w.Secret)),
        17=>new(Grid(w.B),Grid(w.A)),
        19=>new(Grid(w.A),0,0,(byte)w.Bits),
        _=>new(Grid(w.A))
    };
    internal void Write(BinaryWriter w,int i){
        w.Write(Root);
        if(Pair(i))w.Write(Other);
        if(Three(i))w.Write(Tail);
        if(Choice(i))w.Write(Mood);
    }
    internal static ShoreSite Read(BinaryReader r,int i)=>new(r.ReadUInt32(),
        Pair(i)?r.ReadUInt32():0,Three(i)?r.ReadUInt32():0,Choice(i)?r.ReadByte():(byte)0);
}

internal static partial class ShoreGround
{
    // A local fragment may not have streamed in yet. Missing tiles mean a
    // quiet drawing, never loss of progress or a change to the world record.
    static bool RailBelow(Vector2 pin){
        if(!InRange(pin))return false;
        int x=(int)(pin.X/16),y=(int)(pin.Y/16);
        // The saved position is a quantised rider centre. A sloping rail
        // can sit between zero and three cells below it, not a parallel
        // railway on the next column or at some other height in the world.
        for(int j=0;j<=3;j++){
            Tile t=Main.tile[x,y+j];
            if(t.HasUnactuatedTile&&!t.IsTileInvisible&&t.TileType==Terraria.ID.TileID.MinecartTrack)return true;
        }
        return false;
    }
    internal static bool Maintained(int i,in ShoreSite s){
        static bool Still(Thing t,Vector2 p)=>Has(t,(int)(p.X/16),(int)(p.Y/16));
        return i switch {
            0 or 4 or 10=>Still(Thing.Water,s.A),
            1=>Still(Thing.Candle,s.A)&&Still(Thing.Candle,s.B)&&Still(Thing.Candle,s.C),
            3=>Still(Thing.Kiln,s.A),
            5=>Still(Thing.Snow,s.B),
            6=>RailBelow(s.A),
            7=>Still(Thing.Trunk,s.B)&&Still(Thing.Trunk,s.C)&&Still(Thing.Soil,s.A),
            11=>Still(Thing.Hearth,s.A),
            15=>Room(s.A,s.B),
            17=>Still(Thing.Candle,s.B),
            19=>Still(Thing.Bench,s.A),
            _=>true
        };
    }
}

public sealed partial class ShoreBook
{
    const uint HasSites=0x80000000,HasRay=0x40000000,HasTime=0x20000000;
    static readonly ShoreSite[] sites=new ShoreSite[20];
    static uint Footprints {
        get{
            uint u=0;
            for(int i=0;i<sites.Length;i++)if(sites[i].Root!=0)u|=1u<<i;
            return u&leaves;
        }
    }
    static bool Remember(ShoreWalk walk,Vector2 p){
        int i=walk.Page;
        var s=ShoreSite.At(walk,p);
        if(!s.Valid(i)||sites[i]==s)return false;
        sites[i]=s;
        return true;
    }
    static void SaveSites(TagCompound tag){
        if(Footprints==0)return;
        var all=new TagCompound();
        for(int i=0;i<sites.Length;i++){
            var s=sites[i];
            if(!Done(i)||s.Root==0)continue;
            all[Atlas.Data[i].Key]=new int[]{unchecked((int)s.Root),unchecked((int)s.Other),unchecked((int)s.Tail),s.Mood};
        }
        if(all.Count>0)tag["places.1"]=all;
        // Keep every old row byte-for-byte readable by a four-column
        // reader. Never write a guessed lap time into a previous save.
        if(Done(12)&&sites[12].Watch!=0)tag["watch.1"]=(int)sites[12].Watch;
    }
    static void LoadSites(TagCompound tag){
        if(!tag.ContainsKey("places.1") || tag["places.1"] is not TagCompound all)return;
        for(int i=0;i<sites.Length;i++){
            if((leaves&(1u<<i))==0)continue;
            string key=Atlas.Data[i].Key;
            if(!all.ContainsKey(key) || all[key] is not int[] row)continue;
            if(row.Length!=4 || (uint)row[3]>255)continue;
            var s=new ShoreSite(unchecked((uint)row[0]),unchecked((uint)row[1]),unchecked((uint)row[2]),(byte)row[3]);
            if(s.Valid(i))sites[i]=s;
        }
        if(tag.ContainsKey("watch.1") && tag["watch.1"] is int stamp)ReadClock(stamp);
    }
    static void ReadClock(int stamp)
    {
        var site=sites[12];
        if(site.Root!=0){
            var lap=ShoreSplit.Restore(stamp,site.Mood);
            if(lap.Recorded)sites[12]=site with {Watch=lap.Pack()};
        }
    }
    public override void NetSend(BinaryWriter w){
        uint mask=Footprints;
        // Empty or legacy worlds retain the original five-byte format.
        bool ray=(mask&(1u<<10))!=0&&sites[10].Other!=0;
        bool watch=(mask&(1u<<12))!=0&&sites[12].Watch!=0;
        w.Write(leaves|(mask==0?0u:HasSites)|(ray?HasRay:0u)|(watch?HasTime:0u));w.Write(endings);
        if(mask==0)return;
        w.Write(mask);
        for(int i=0;i<20;i++)if((mask&(1u<<i))!=0)sites[i].Write(w,i);
        // Optional suffixes never shift a legacy site or a #11 drawing.
        if(ray)w.Write(sites[10].Other);
        if(watch)w.Write(sites[12].Watch);
    }
    public override void NetReceive(BinaryReader r){
        Array.Clear(sites);
        uint bits=r.ReadUInt32();
        leaves=bits&0xfffffu;endings=(byte)(r.ReadByte()&63);
        if((leaves&(1u<<19))==0)endings=0;
        if((bits&HasSites)==0)return;
        uint mask=r.ReadUInt32();
        for(int i=0;i<20;i++)if((mask&(1u<<i))!=0){
            var s=ShoreSite.Read(r,i);
            if((leaves&(1u<<i))!=0&&s.Valid(i))sites[i]=s;
        }
        if((bits&HasRay)!=0){
            uint drawing=r.ReadUInt32();
            if(sites[10].Root!=0&&WellRay.Read(drawing,out _))
                sites[10]=sites[10] with { Other=drawing };
        }
        if((bits&HasTime)!=0)ReadClock(r.ReadUInt16());
    }

    // Pick the closest. At a very small home, several walks can share a
    // workbench; let those scenes take turns rather than stacking sprites.
    // The viewer needn't have the atlas in their inventory.
    internal static int NearSite(Vector2 centre,float t,out float opacity)
    {
        int held=HeldSite(out opacity);
        if(held>=0)return held;
        int nearest=-1;float best=570*570;
        Span<int> nearby=stackalloc int[20];int n=0;
        for(int i=0;i<sites.Length;i++){
            var s=sites[i];
            if(s.Root==0||!Done(i))continue;
            float d=Vector2.DistanceSquared(s.A,centre);
            if(d>=570*570 || !ShoreGround.Maintained(i,s))continue;
            nearby[n++]=i;
            if(d<best){best=d;nearest=i;}
        }
        if(nearest<0)return -1;
        int count=0;
        for(int k=0;k<n;k++)
            if(ShoreWalk.Close(sites[nearby[k]].A,sites[nearest].A,106))nearby[count++]=nearby[k];
        int selected=nearby[(int)(t/8)%count];
        opacity=.90f*VFXEasing.EaseInOutQuint(Math.Clamp((570-Vector2.Distance(sites[selected].A,centre))/148,0,1));
        if(count>1)opacity*=VFXEasing.EaseInOutQuint(Math.Clamp(Math.Min(t%8,8-t%8)*2,0,1));
        return selected;
    }
    internal static void PaintSite(SpriteBatch b,Vector2 camera,Vector2 visitor,float t,int i,float opacity)
    {
        if((uint)i>=20||sites[i].Root==0||opacity<=0)return;
        var pen=new ShoreInk(b,i,t,opacity);
        pen.Visit(i,sites[i],camera,visitor);
    }
}
