using Microsoft.Xna.Framework;
using System;
using Aftertides.Effects;
using Terraria;
using static System.MathF;
using static Aftertides.RootOracleArt;
namespace Aftertides;
internal sealed partial class Heartwood
{
    Vector2 hold;
    EffectInstance sleeve;
    protected override void Release()
    {
        sleeve?.Stop();
        sleeve=null;
    }
    Vector2 Joint(float x,float y)=>Local(x,y).RotatedBy(Tilt*Face);
    Vector2 Shoulder(bool near)=>Joint(near?-34:34,-17);
    Vector2 HandOffset(bool near)
    {
        var shoulder=Shoulder(near);
        int side=near?-1:1;
        float sway=Gait+(near?0:1.45f);
        var relax=Joint(side*53+13+6*Sin(sway),37+6*Cos(sway*.8f));
        if(Age<=0 || Returning)return relax;
        Vector2 pos=relax;
        switch(Act) {
            case Orchard:
                // Both fists rise outside the canopy before the seeds leave.
                pos=Mix(pos,Joint(85*side,-45),Gate(1,Seed-6,Seed,Seed+18));
                pos=Mix(pos,Joint(76*side,19),Gate(Seed,Seed+11,Spring-26,Spring));
                pos=Mix(pos,Joint(31*side,9),Gate(Spring-24,Spring+4,Throw-5,Throw+9));
                if(graft>0)
                    pos=Mix(pos,Joint(54*side,52),Gate(graft,graft+8,graft+39,graft+58));
                break;
            case Box:
                int go=Hit-8*flurry;
                if(near==(flurry==0)) {
                    pos=Mix(pos,Joint(-61+24*side,near?17:52),Ease(1,go-17));
                    var drive=Aim*86+shoulder;
                    pos=Mix(pos,drive,Gate(go-6,go+2,go+course+4,go+course+19));
                    if(Time>go+course+3)pos=Mix(pos,relax,Ease(go+course+3,go+course+17));
                } else {
                    pos=Mix(pos,Joint(40,36),Gate(0,go-15,go,go+11));
                    pos=Mix(pos,Joint(side*54-36,24),Gate(go-4,go+5,go+course,go+course+13));
                }
                break;
            case Rattle:
                int at=pulse==0?Hurl:33;
                if(near==(pulse==0)) {
                    pos=Mix(pos,Joint(near?-62:71,-63),Gate(0,at-17,at,at+10));
                    if(Time>=at-18)
                        pos=Mix(pos,shoulder+Aim*(84-wind*2.4f),Gate(at-17,at-6,at+5,at+17));
                } else pos=Mix(pos,Joint(17,30),Gate(0,at-16,at,at+16));
                break;
            case Fell:
                // Hands meet above the crown. The slam ends with the near
                // hand planted over the actual point of ground contact.
                pos=Mix(pos,Joint(14+side*20,-105),Gate(2,Drop-19,Drop,Drop+12));
                var land=Time<Drop+course ? Local(34+side*15,65) : Mark-C+Local(side*15,-11);
                if(Time<Drop || Time>Drop+course+25)land=Local(34+side*15,65);
                pos=Mix(pos,land,Gate(Drop-4,Drop+6,Drop+course+9,Drop+course+25));
                break;
        }
        return pos;
    }
    Vector2 HandPoint(bool near)=>C+HandOffset(near);
    protected override void Advance()
    {
        Gait=(Gait+.068f+.002f*Speed.Length())%Tau;
        lastFist=knuckle;
        if(Act==Fell)knuckle=C+Speed+Local(34,65);
        else knuckle=C+Speed+HandOffset(flurry==0);
        if(Time<1)lastFist=knuckle;
        if(sleeve!=null) {
            if(Act!=Box || Returning || !sleeve.IsAlive()) Release();
            else if(Time>=Hit-8*flurry && Time<=Hit-8*flurry+course)
                sleeve.SetPosition(knuckle).SetRotation(Aim.ToRotation());
        }
        // The hanging roots lag behind the trunk during a stop.
        hold=Mix(hold,-UnitVector(Speed)*Min(17,Speed.Length())*1.39f,.18f);
    }
    internal override bool Limb(int part,out Vector2 a,out Vector2 b,out float r)
    {
        a=lastFist;b=knuckle;r=14;
        if(part==3) {
            r=27;
            if(Time>=Drop+course-1)b=Mark-X(0,11);
            return Act==Fell;
        }
        if(Time>=Hit-flurry*8+course+1)a=knuckle-Aim*17;
        return Act==Box;
    }
    void Forearm(StormPen brush,bool near)
    {
        var shoulder=C+Shoulder(near);
        var wrist=HandPoint(near);
        int bend=near?Face:-Face;
        var elbow=StormMath.Elbow(shoulder,wrist,41,50,bend);
        Color tint=near?Color.White:new Color(191,195,214);
        float width=near?1.18f:1.07f;
        brush.Bone(RootOracleArt.Beam,shoulder,elbow,tint:tint,thickness:width);
        brush.Bone(Knuckle,elbow,wrist,tint:tint,thickness:width);
        bool hot=Act switch{Box=>near==(flurry==0), Rattle=>near==(pulse==0),_=>true};
        if(!hot || Charge<=0)return;
        var p=wrist-brush.Camera;
        if(Act==Orchard && Time<Seed)
            brush.Part(Bud,wrist-X(0,6),0,.84f*Charge);
        if(Act==Rattle) StormCue.DrawIn(brush.Batch,p,Aim,32,Resin,Charge);
        else StormCue.Incandesce(brush.Batch,p,Resin,Charge*.92f,24);
    }
    protected override void Paint(StormPen pen)
    {
        float drop=Act==Fell?Gate(Drop-3,Drop+7,Drop+course+9,Drop+course+35):0;
        float wilt=Act==Orchard && graft>0?Gate(graft,graft+11,graft+35,graft+57):0;
        float bowed=.19f*drop+.26f*wilt;
        float effort=Act==Fell?.27f*Charge:Act==Orchard?.15f*Charge:.08f*Charge;
        float nod=(Sin(Gait)*.041f+Tilt*.55f+bowed-effort)*Face;
        var chin=C+Joint(10+5*drop,-21+Sin(Gait)*2+11*wilt+5*drop);
        if(Act==Fell && Time>=Drop-24 && Time<Drop+course) {
            float q=Rise(Drop-24,Drop+6);
            StormCue.Settle(pen.Batch,Mark-pen.Camera,45,Resin,q);
        }
        Forearm(pen,false);
        for(int i=0;i<4;i++) {
            int side=(i%2==0?-1:1);
            float dx=(i>=2?25:8)*side;
            float a=Gait*.91f+i*1.64f;
            var root=C+Joint(dx,26);
            var down=Joint(side*(13+7*Sin(a)+18*drop),42+5*Cos(a)-18*drop);
            var end=root+down+hold;
            pen.Bone(Stilt,root,end,Face*side,tint:i<2?new Color(142,156,173):Color.White);
        }
        pen.Part(Bole,C,Tilt*Face);
        // Shallow ball joints cover the hollow shoulder sockets even
        // at full overhead extension. Each follows its own upper arm.
        for(int side=0;side<2;side++) {
            bool near=side==0;
            var pivot=Shoulder(near);
            var d=HandOffset(near)-pivot;
            pen.Part(RootOracleArt.Knot,C+pivot,UnitVector(d).X*.36f,.97f,
                tint:near?Color.White:new Color(185,181,194));
        }
        pen.Part(Mask,chin,nod);
        var resin=Chest-pen.Camera;
        float inside=.38f+.083f*Sin(Gait*1.52f)+.29f*Charge;
        StormCue.Incandesce(pen.Batch,resin,wilt>.5f?LiveSap:Resin,inside,22+8*wilt);
        if(Act==Orchard && graft==0 && Time>=Spring+2 && Time<Throw)
            StormCue.DrawIn(pen.Batch,resin,Aim,48,Resin,Charge);
        Forearm(pen,true);
    }
}
