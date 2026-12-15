using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;
namespace Aftertides;

internal static partial class Surge
{
    static Sigil TinesCore(int id)=>id switch{
        5=>Sigil.Tine,6=>Sigil.Skipper,7=>Sigil.Plumule,
        8=>Sigil.Heirloom,_=>Sigil.Breakwater
    };

    // No generic Lance cap. The current and immediately preceding samples
    // also define the actual 14-pixel dangerous head; the fin, pollen and
    // wet engraving are all behind or around it and remain intangible.
    internal static void HighHead(Projectile shot,int id,HighPitch h,int step,int warning)
    {
        var p=shot.Center-Main.screenPosition;
        if(!Near(p,237))return;
        int key=NoteKey(shot,162);
        var c=Voices[id];
        int age=step-1;
        Vector2 d=(h.At(step)-h.At(step-1)).SafeNormalize(Vector2.UnitX);
        Vector2 n=N(d);
        float angle=d.ToRotation();
        float phase=R(key)*Tau;
        float gain=Room(p,67);
        float open=EaseOutExpo(step/12f);
        float drift=.055f*step+R(key);
        float breath=Sin(phase+step*.29f);
        bool light=Glass.Quiet;

        var mouth=h.Home-Main.screenPosition;
        bool sprig=h.FromBranch(warning);
        if(age<15&&!sprig){
            float u=EaseOutExpo(step/12f),ash=EaseInOutQuint(age/15f);
            var source=mouth-d*6;
            TideFX.Stamp(Sigil.SmokePuff,source,X(50+u*18,35+u*21),angle,c,.49f*Room(source),drift,ash);
            var relay=Scar(id);
            TideFX.Stamp(relay,source,X(28+u*28,18+u*24),angle-.48f*u,c,.86f*Room(source),-drift,ash);
            if(!light)
                TideFX.Stamp(Chips(id),source-n*12*u,X(21+u*22,23),angle+.63f*u,c,.75f*Room(source),drift,ash);
            Peak(mouth,age,c,45,.83f);
            if(age==0)TideFX.Spray(key+98,mouth,d*1.78f,Chips(id),c,light?3:6,3.78f,19,8.7f,FallOf(id));
        }

        if(sprig){
            var socket=mouth+d*12;
            Peak(socket,age,c,28,.7f*Room(socket));
            if(age==0)TideFX.Spray(key+98,socket,d*1.43f,Sigil.Petal,c,light?1:3,3.1f,17,7,FallOf(id));
        }

        // The Silk's fine strand sits on the exact old centres. Etching is
        // warped along the same arclength, not along a straight velocity ray.
        Span<Vector2> points=stackalloc Vector2[17];
        int count=h.Engrave(points,step,id switch{5=>12,6=>10,7=>h.Leaf?12:15,8=>14,_=>17},Main.screenPosition);
        var history=points[..count];
        float breadth=(id==8?30:id==7?26:id==9?28:22)*(.73f+.32f*open);
        if(count>=2)TideFX.Trail(history,breadth,c,(.66f+.06f*breath)*gain*EaseOutExpo((count-1)/6f),drift);
        if(!light&&count>=4){
            TideFX.Warp(Scrollwork(id),history,breadth*(1.15f+.07f*breath),c,.53f*gain,
                -drift*.83f,.066f,reversed:true,flipX:id is 5 or 8,
                refuge:HighRefuge,radius:64,landscape:true,glint:Fract(drift),flex:.13f);
            if(age%11==4)
                TideFX.Spray(key+149,p-d*8,-d*.87f+n*breath*1.51f,Chips(id),c,2,2.36f,13,6,FallOf(id));
        }

        // Negative spaces survive shrinking: ice tines point up the path,
        // ratchets turn about the moving spindle, leaves breathe, the wing
        // opens sunward and the fluke rolls back against the falling water.
        bool tendril=id==7&&!h.Bud&&!h.Leaf;
        var shape=tendril?Sigil.Mangrove:TinesCore(id);
        float size=(id switch{5=>37,6=>37,7=>h.Bud?42:h.Leaf?39:35,8=>41,_=>38})*(.74f+.26f*open);
        float turn=id switch{
            5=>angle+.66f+.10f*breath,
            6=>phase+(h.Cut==Figure.Recoil?1:-1)*(.17f*step+.17f*Sin(step*.35f)),
            7=>tendril?angle+PI*.5f+.14f*breath:angle+PI+.42f*breath,
            8=>angle+.17f*breath,
            _=>angle+.12f*breath
        };
        Vector2 cap=id switch{
            5=>p+d*5.4f,
            6=>p,
            7=>p-d*(tendril?7:3),
            8=>p-d*4.7f,
            _=>p-d*2.3f
        };
        float alpha=.67f+.33f*gain;
        TideFX.Stamp(Sigil.SmokePuff,p,X(size*1.34f,size*1.14f),angle,c,.76f*alpha,-drift);
        var sizeXY=X(size*(1+.047f*breath),size*(1-.09f*breath));
        if(tendril)sizeXY*=X(.86f,1.28f);
        if(id==6)TideFX.Stamp(shape,cap,sizeXY,turn,c,alpha,drift*.75f,.027f);
        else TideFX.Infuse(shape,cap,sizeXY,turn,c,alpha,step+R(key)*7,.019f,false,
            id==9?.82f:tendril?.78f:.35f,id==9?Current.Breaker:tendril?Current.Fall:Current.Vein);
        TideFX.Stamp(Sigil.SoftGlow,p,X(16,16),angle,c,.59f*alpha,drift);
        TideFX.Stamp(Sigil.SharpSpark,p,X(19,13),angle,c,.99f,drift);
        if(id==7&&h.Bud&&h.Span-step<19){
            // Only the last 18 live updates of a genuine bud own the bloom.
            int flower=18+step-h.Span;
            float blossom=EaseOutBack((flower+1)/19f);
            float radius=29+39*blossom;
            TideFX.Infuse(Sigil.Stamen,p,X(radius,radius*(.8f+.15f*blossom)),.58f*blossom,
                c,.77f*gain,step,.1f,false,.32f,Current.Vein);
            Peak(p,flower-16,c,50,.8f);
        }
    }

    readonly record struct LaidOut(HighPitch Curve,int Left,int Warning);
    readonly partial struct Rig
    {
        // Children of a single bud share one calyx, not four additive
        // copies. The early and late mouths look in the directions of
        // currently pending seeds; the last departing petal takes it away.
        void OnTheBough(ReadOnlySpan<LaidOut> tips)
        {
            var ink=Forecast(c);
            for(int i=0;i<tips.Length;i++){
                var soon=tips[i];
                var origin=soon.Curve.Home;
                bool settled=false;
                int last=soon.Left;
                for(int j=0;j<tips.Length;j++){
                    var q=tips[j];
                    if(q.Curve.Home!=origin)continue;
                    if(j<i){settled=true;break;}
                    if(q.Left<soon.Left)soon=q;
                    last=Math.Max(last,q.Left);
                }
                if(settled)continue;
                Vector2 mouth=origin-camera;
                if(!Near(mouth,132))continue;
                int age=soon.Warning-soon.Left+1;
                float opening=EaseOutBack(Unit(age/15f));
                float shedding=EaseInOutQuint(1-last/12f);
                float turn=.58f+.54f*opening+.15f*Sin(age*.11f);
                float pulse=.5f+.5f*Sin(age*.31f);
                float span=67+18*opening+6*pulse;
                float gain=Room(mouth,71)*o;
                var sepals=X(span,span*(.93f+.06f*pulse));
                TideFX.Stamp(Sigil.SmokePuff,mouth,sepals*1.29f,turn,c,.7f*gain,age*.043f,shedding);
                TideFX.Infuse(Sigil.Stamen,mouth,sepals,turn,ink,.85f*gain,19+age,shedding,false,.74f,Current.Vein);
                var direction=(soon.Curve.At(1)-origin).SafeNormalize(Vector2.UnitY);
                float speak=EaseInCubic(1-soon.Left/13f);
                var lip=mouth+direction*(14+8*speak);
                TideFX.Stamp(Sigil.Sepal,lip,X(13+8*speak,18+13*speak),direction.ToRotation()+1,
                    ink,(.38f+.59f*speak)*gain,-age*.043f,.03f+.20f*shedding);
            }
        }

        // The architecture exists only over real scheduled sockets. Gaps
        // in a gear, crown or street are never filled by an art-only bridge.
        // A single bounded scan per boss instead of one world scan per shot.
        void UpperGallery()
        {
            if(id is not (6 or 7 or 8 or 9))return;
            Span<LaidOut> bank=stackalloc LaidOut[52];
            int used=0;
            foreach(var shot in Main.ActiveProjectiles){
                if(shot.ModProjectile is not Echo e||!e.Projected(actor.whoAmI,out var h,out int left,out int warning))continue;
                if(h.FromBranch(warning)||h.Wheel||h.Cut is Figure.EastWing or Figure.WestWing||
                    (h.Cut is Figure.Rain or Figure.Foam)&&h.Delta.Y>0){
                    bank[used++]=new(h,left,warning);
                    if(used==bank.Length)break;
                }
            }
            if(id==7){OnTheBough(bank[..used]);return;}
            if(used<2)return;
            var ink=Forecast(c);
            Span<Vector2> bridge=stackalloc Vector2[10];
            for(int j=0;j<used;j++){
                var first=bank[j];
                var start=first.Curve;
                Vector2 a=start.Home-camera;
                float nearest=140*140;
                int paired=-1;
                for(int k=0;k<used;k++){
                    if(j==k)continue;
                    var other=bank[k];
                    if(Math.Abs(other.Left-first.Left)>3)continue;
                    var end=other.Curve;
                    var delta=end.Home-start.Home;
                    if(id==6){
                        if(!end.Wheel||Vector2.DistanceSquared(start.Home-start.Delta,end.Home-end.Delta)>9)continue;
                        if(start.Delta.X*end.Delta.Y-start.Delta.Y*end.Delta.X<=0)continue;
                    }else if(id==8){
                        if(start.Cut!=end.Cut||delta.Y<30||delta.Y>65)continue;
                    }else if(start.Cut!=end.Cut||delta.X<49||delta.X>78||Abs(delta.Y)>47)continue;
                    float len=delta.LengthSquared();
                    if(len<nearest){paired=k;nearest=len;}
                }
                if(paired<0)continue;
                var next=bank[paired];
                var b=next.Curve.Home-camera;
                if(!Direct(a,b))continue;
                int left=Math.Min(first.Left,next.Left);
                float stress=EaseInCubic(1-left/43f);
                var spring=id==6?start.Delta.SafeNormalize(Vector2.UnitX)*13:
                    id==8?X(Math.Sign(start.Delta.X)*-14,0):X(0,-27);
                for(int k=0;k<bridge.Length;k++){
                    float w=k/(float)(bridge.Length-1);
                    float arch=Sin(w*PI)*(1-.29f*stress);
                    bridge[k]=Vector2.Lerp(a,b,w)+spring*arch;
                }
                var grade=Unit(.8f+.14f*Sin(-left*.25f));
                float dissolve=EaseInCubic(1-left/9f)*.63f;
                float opacity=o*grade*(.66f+.21f*stress);
                TideFX.Warp(Scrollwork(id),bridge,id==9?35:24,ink,opacity,
                    -left*.041f,dissolve,refuge:HighRefuge,radius:72,landscape:true,
                    glint:Fract(1-left*.043f),flex:.19f);
                if(id==9){
                    var cap=bridge[4]+X(0,-9);
                    TideFX.Stamp(Sigil.ChoirBeacon,cap,X(17,26+8*stress),0,c,
                        opacity*Room(cap),left*.067f,dissolve);
                }
                if(!quiet)TideFX.Trail(bridge,10,ink,opacity*.54f,left*.032f,dissolve,false,HighRefuge,63);
            }
        }
    }
}
