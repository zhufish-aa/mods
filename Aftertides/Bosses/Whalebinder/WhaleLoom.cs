using System;
using System.IO;
using Microsoft.Xna.Framework;
using static System.MathF;
using static Aftertides.VFXEasing;
using static Aftertides.WhaleCable;

namespace Aftertides;

// Six eighths to a bar. A phrase is scheduled according to the present
// action, not world time. No following parts are queued after a counter.
internal enum LoomPart : byte
{
    Shuttle, ReturnShuttle, NarrowEye,
    Baleen, Backwash, Following, Refrain,
    Recto, Verso, ForeEdge, Flyleaf,
    KnotRain, KnotEcho, KnotWing, TwinRise, TwinFall, TwinVoice
}

internal readonly partial record struct WhaleLoom(LoomPart Part,int Index,int Number,int Hand,
    Vector2 Focus,Vector2 Along,Vector2 Across,Vector2 Root,byte Course=0)
{
    internal bool Eye=>Part<=LoomPart.NarrowEye;
    internal bool Leaf=>Part is >=LoomPart.Recto and <=LoomPart.Flyleaf;
    internal bool Overture=>Part>=LoomPart.KnotRain;
    internal bool Twin=>Part>=LoomPart.TwinRise;
    internal bool Margin=>Index==0 || Index+1==Number;
    internal bool Leader=>Index==0 && Hand==1 && Course!=1;
    internal bool Guide=>Leader && (Part is LoomPart.Shuttle or LoomPart.Recto or LoomPart.KnotRain or LoomPart.TwinRise);
    // A leading edge travels along each bank before the opposite bank
    // answers. Every note still gets its full telegraph after first sight.
    internal int Offset=>Index*(Leaf||Offshore?8:6)/(Number-1)+(Hand<0?3:0);
    internal int Tell=>Offshore?Part switch {
        LoomPart.Recto=>38,LoomPart.Flyleaf=>25,_=>31
    }:Part switch {
        LoomPart.Shuttle=>50,
        LoomPart.ReturnShuttle or LoomPart.ForeEdge=>44,
        LoomPart.Recto=>63,
        LoomPart.Verso=>56,
        >=LoomPart.KnotRain=>31,
        LoomPart.Baleen or LoomPart.Refrain or LoomPart.Flyleaf=>25,
        LoomPart.Backwash=>31,
        _=>38
    };
    internal int Flight=>Offshore?Part switch {
        LoomPart.NarrowEye or LoomPart.Flyleaf or LoomPart.ForeEdge or LoomPart.Following or LoomPart.Refrain=>63,
        >=LoomPart.KnotRain=>63,
        _=>75
    }:Part switch {
        LoomPart.Recto or LoomPart.Baleen=>75,
        LoomPart.Following or LoomPart.Refrain or LoomPart.NarrowEye=>50,
        _=>63
    };
    internal float Radius=>Part==LoomPart.Following?8.5f:Eye?9f:10f;
    internal int Interval=>Part switch {
        LoomPart.ReturnShuttle or LoomPart.Backwash or LoomPart.Verso or LoomPart.KnotEcho or LoomPart.TwinFall=>3,
        LoomPart.NarrowEye or LoomPart.Following or LoomPart.ForeEdge or LoomPart.KnotWing or LoomPart.TwinVoice=>7,
        LoomPart.Refrain or LoomPart.Flyleaf=>12,
        _=>0
    };

    static int Near(WhaleCable cable,out LoomPart part)
    {
        int p=cable.Phase;
        if(cable.Opening)
        {
            int front=cable.Move switch
            {
                Beat.Hoist=>cable.Hold+1+cable.ToGo,
                Beat.Hush=>cable.ToGo,
                _=>-cable.Age-1
            };
            int rank=front==30?0:front==17?1:front==5?2:-1;
            int first=(int)(p==1?LoomPart.KnotRain:LoomPart.TwinRise);
            part=(LoomPart)(first+Math.Max(0,rank));
            return rank<0?0:(p==1?4:5)-rank;
        }
        (LoomPart,int) pair=(cable.Move,cable.Age) switch
        {
            (Beat.BiteSign,1)=>(LoomPart.Shuttle,3+p),
            (Beat.BiteSign,14)=>(LoomPart.ReturnShuttle,2+p),
            (Beat.BiteSign,26) when p>0=>(LoomPart.NarrowEye,3),
            (Beat.Hitch,1)=>(LoomPart.Baleen,4+p),
            (Beat.Hitch,14) when p>0=>(LoomPart.Backwash,3+p),
            (Beat.Hitch,26) when p>0=>(LoomPart.Following,3),
            (Beat.Hitch,39) when p==2=>(LoomPart.Refrain,3),
            (Beat.TailSign,1)=>(LoomPart.Recto,4+p),
            (Beat.TailSign,14)=>(LoomPart.Verso,3+p),
            (Beat.TailSign,26)=>(LoomPart.ForeEdge,3),
            (Beat.TailSign,39) when p==2=>(LoomPart.Flyleaf,3),
            _=>(LoomPart.Shuttle,0)
        };
        part=pair.Item1;
        return pair.Item2;
    }
    internal static int Score(WhaleCable rope,out LoomPart part)
    {
        int near=Near(rope,out part);
        if(near>0)return near+Rank(part,rope.Phase);
        if(rope.Move==Beat.LoopSign && rope.Age==1 ||
            rope.Move==Beat.Wind && rope.Phase>0 && rope.Age==51)
        {
            part=LoomPart.Baleen;
            return Rank(part,rope.Phase);
        }
        return 0;
    }
    internal static WhaleLoom Compose(WhaleCable rope,LoomPart part,int index,int count,int hand)
    {
        int outer=Rank(part,rope.Phase),near=count-outer;
        bool broad=index>=near;
        if(broad){index-=near;count=outer;}else count=near;
        bool early=rope.Move is Beat.LoopSign or Beat.Wind;
        byte band=(byte)(early?(rope.Move==Beat.Wind?3:2):broad?1:0);
        var axis=rope.Forward;
        bool comb=!early && part is >=LoomPart.Baleen and <=LoomPart.Refrain;
        Vector2 center=comb?rope.Mouth:rope.Sight;
        Vector2 root=rope.Head;
        if(part>=LoomPart.TwinRise)
            axis=new Vector2(.9284767f,-.3713907f)*rope.Side;
        if(comb)
        {
            axis=rope.Exit;
            int k=(broad?6:3)+(int)Round((Links/2-9)*index/(float)(count-1));
            // The open coil runs from the front lip all the way around to
            // the tail. Anchor the harp on actual rib joints, not the old
            // head position at the time the coil began to form.
            root=rope.Pin[hand>0?Links-k:k];
        }
        return new(part,index,count,hand,center,axis,WhaleCable.Across(axis)*rope.Side,root,band);
    }

    internal Vector2 Point(float along,float across)=>Focus+Along*along+Across*across;
    internal Vector2 At(float fraction)
    {
        // Positive acceleration only. Every trajectory, including a harmless
        // warning or an actual swept test, is the same fixed line segment.
        float f=Unit(fraction);
        float t=f*(.74f+.26f*f);
        if(Offshore)return Horizon(t);
        float u=(Index+.5f)/Number;
        float s=2*u-1,a=PI*(u-.5f);
        float x,y;
        switch(Part)
        {
            case LoomPart.Shuttle:
                x=Hand*(38+15*Cos(a)+(571+96*Cos(2*a))*t);
                y=s*(47+95*t);
                break;
            case LoomPart.ReturnShuttle:
                x=s*(208+633*t);
                y=Hand*(316+29*Cos(a)+(138+433*Cos(a))*t);
                break;
            case LoomPart.NarrowEye:
                x=Hand*(92+566*t);
                y=s*(76+64*t);
                break;
            case LoomPart.Baleen:
            {
                // The sockets sit on the actual open animal.
                // Spread away from each rib; the real lips remain empty.
                Vector2 n=Towards(Root-Focus,-Along);
                return Root+n*((626+57*Cos(3*a))*t);
            }
            case LoomPart.Backwash:
                x=s*(140+680*t);
                y=Hand*(136+44*Cos(a)+(144+363*Cos(a))*t);
                break;
            case LoomPart.Following:
                // At the rear of the mouth the late visitors are pressed
                // off the old mark. Never cross back through either lip.
                x=-79-13*u-(271+293*u)*t;
                y=Hand*(54+117*u+(Index<2?13:136*u)*t);
                break;
            case LoomPart.Refrain:
                x=s*(224+633*t);
                y=Hand*(96+36*Cos(a)+(105+357*Cos(a))*t);
                break;
            case LoomPart.Recto:
                x=Hand*(47+u*154+(172+528*u)*t);
                y=-38-43*Cos(a)-(89+475*(1-u))*t;
                break;
            case LoomPart.Verso:
                x=Hand*(29+186*(1-u)+(552+113*Cos(a))*t);
                y=s*(54+112*t);
                break;
            case LoomPart.ForeEdge:
                x=Hand*(47+120*u+(126+572*u)*t);
                y=378+37*Cos(a)+(463-327*u)*t;
                break;
            case LoomPart.Flyleaf:
                x=Hand*(33+158*u+(556+87*Cos(2*a))*t);
                y=-25-51*u-(49+475*u)*t;
                break;
            case LoomPart.KnotRain:
            case LoomPart.KnotEcho:
            case LoomPart.KnotWing:
                x=Hand*(96+48*Cos(a)+(122+460*Cos(a))*t);
                y=s*(103+648*t);
                break;
            default:
                x=s*(83+655*t);
                y=Hand*(122+51*Cos(a)+(91+457*Cos(a))*t);
                break;
        }
        return Point(x,y);
    }
    // Exactly the same evaluator drives telegraph, swept hit and actual tail.
    internal Vector2 AtAge(float age)=>At((age-Tell)/Flight);
    internal void Write(BinaryWriter w)
    {
        w.Write((byte)Part);w.Write((byte)Index);w.Write((byte)Number);w.Write((sbyte)Hand);
        void Put(Vector2 v){w.Write(v.X);w.Write(v.Y);}
        Put(Focus);Put(Along);Put(Across);Put(Root);w.Write(Course);
    }
    internal static WhaleLoom Read(BinaryReader r)
    {
        var part=(LoomPart)r.ReadByte();
        int index=r.ReadByte(),number=r.ReadByte(),hand=r.ReadSByte();
        Vector2 Get()=>new(r.ReadSingle(),r.ReadSingle());
        return new(part,index,number,hand,Get(),Get(),Get(),Get(),r.ReadByte());
    }
}
