using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;
using static Aftertides.WhaleCable;
using static Aftertides.WhalePaint;

namespace Aftertides;

// The singer is never a scripted movie or a projectile. Its birth point,
// direction and partner are consequences of *how* the player opened the knot.
// A broad gold body belongs to the mother; the calf answers in turquoise.
internal static class WhaleSong
{
    static readonly Spectrum Pearl=new(new Color(19,33,64),new Color(58,226,219),new Color(242,255,246));
    static readonly Spectrum Ochre=new(new Color(46,24,48),new Color(251,174,70),new Color(255,252,212));
    internal static void Submit(WhaleCable rope,Vector2 camera)
    {
        WhaleBreaker.Rescue(rope,camera);
        bool adult=rope.Move==Beat.Broken;
        if(adult)Fray(rope,camera);
        if(rope.Duet)Swim(rope,camera,!adult,true);
        Swim(rope,camera,adult,false);
    }

    static void Fray(WhaleCable rope,Vector2 camera)
    {
        int age=rope.Age;
        float clock=age/60f,t=rope.UnitAge;
        float close=EaseInOutQuint((t-.65f)/.35f);
        int key=unchecked(0x57d3129^rope.Sequence*33);
        for(int side=-1;side<=1;side+=2)
        {
            int j=rope.Gap+4*side;
            var end=rope.Pin[j]-camera;
            var axis=rope.Tangent(j)*side;
            var y=Across(axis);
            float a=axis.ToRotation();
            // The actual ends withdraw and unravel, but the middle of the
            // severed passage is never visually laced back together.
            TideFX.Stamp(Sigil.SmokePuff,end+axis*15,new(96,76),a,Gold,.68f*(1-close),-clock*.3f,close);
            TideFX.Infuse(Sigil.WhaleShed,end+axis*18,new(64,46),a,Gold,.71f*(1-close),
                age,close,flipX:side<0,motion:Current.Vein);
            if(age<3)
            {
                TideFX.Flash(end,49,Gold,age,.52f);
                TideFX.Spray(key+side,end,axis*3,Sigil.WhaleShed,Gold,8,5.7f,29,22,.13f);
            }
            if(age%6==0 && age<50 && !Glass.Quiet)
                TideFX.Spray(key+side*60+age,end+axis*27,y*1.5f,Sigil.SharpSpark,Gold,3,2.2f,16,7,.12f);
        }
    }

    // The fluke pivots about the wrist independently of the body.
    readonly record struct Pose(Vector2 At,Vector2 Axis,Vector2 Down,Vector2 Wrist,float Roll,float Size);
    static Pose At(WhaleCable rope,Vector2 camera,float age,bool adult,bool other)
    {
        float u=Unit(age/(other?62:75));
        float f=u-.31f*Sin(2*PI*u)/(2*PI);
        float span=rope.Move==Beat.Freed?573:507;
        float height=adult?171:115;
        float orient=rope.Drift.X>=0?1:-1;
        var down=Across(rope.Drift)*orient;
        float delay=other?-.65f:0;
        float launch=rope.Move==Beat.Broken?(other?33:-28):(other?142:82);
        var center=rope.Release-camera+rope.Drift*(span*f-launch)+
            down*((other?82:-25)-height*Sin(f*PI)+Sin(f*PI*2+delay)*12);
        float pulse=age*(2*PI/37.5f);
        float tilt=Atan2(-height*PI*Cos(f*PI)+24*PI*Cos(f*PI*2+delay),span);
        float angle=Atan2(rope.Drift.Y,rope.Drift.X)+orient*(tilt*.68f+.14f+.092f*Sin(pulse-.45f));
        var travel=Heading(angle);
        down=Across(travel)*orient;
        float size=(adult?241:145)*(other?.86f:1);
        var wrist=center-travel*(size*.455f)+down*(size*.111f);
        return new Pose(center,travel,down,wrist,angle-(orient<0?PI:0),size);
    }

    static void Swim(WhaleCable rope,Vector2 camera,bool adult,bool other)
    {
        int age=rope.Age-(other?13:0);
        if(age<0)return;
        int key=0x72ad1^rope.Sequence*1453^(other?0x1321:0);
        float t=Unit(age/(other?62f:75f)),clock=age/60f;
        float rise=EaseOutExpo(age/17f);
        float dissolve=EaseInCubic((t-.40f)/.60f);
        float gain=rise*(1-EaseInOutQuint((t-.59f)/.41f))*(other?.49f:.74f);
        var fish=At(rope,camera,age,adult,other);
        // Give the counterattack priority whenever the whale crosses the jaw.
        float distance=Vector2.Distance(fish.At,rope.Head-camera);
        gain*=.12f+.88f*EaseInOutQuint((distance-55)/(fish.Size*.79f));
        if(gain<.008f || !TideFX.InRange(fish.At,300))return;
        float phase=age*(2*PI/37.5f);
        var at=fish.At;
        float r=fish.Size,a=fish.Roll;
        var u=fish.Axis;
        var y=fish.Down;
        var hue=adult?Ochre:Pearl;
        bool flip=rope.Drift.X<0;
        float sign=flip?-1:1;
        var wrist=fish.Wrist;
        float flap=Sin(phase-.95f);
        float caudal=a+sign*(.38f*flap-.06f);
        var finAxis=Heading(caudal)*sign;
        var tail=wrist-finAxis*(r*.189f);

        // Tight local shadow. Never tint the screen outside the animal.
        TideFX.Stamp(Sigil.SmokePuff,at+y*(r*.075f),new(r*1.68f,r*.75f),a,hue,
            .79f*gain,-clock*.31f,dissolve);
        // The four masks have black margins; anchors refer to their visible
        // boxes, not to 256px transparent corners. The wrist and pectoral fin
        // move against the roll of the ribcage on the second pulse.
        TideFX.Infuse(Sigil.WhalePaddle,tail,new(.47f*r,(.42f+.053f*flap)*r),caudal,hue,
            gain,age,dissolve,flipX:flip,force:.62f,motion:Current.Vein);
        TideFX.Infuse(Sigil.WhaleCalf,at,new(r,r),a,hue,
            gain,age,dissolve,flipX:flip,force:.29f);
        float blade=a+sign*(.34f*Sin(phase+.23f)+.11f);
        var root=at+u*(r*.138f)+y*(r*.087f);
        var arm=root-Heading(blade)*(sign*r*.119f)+Across(Heading(blade))*(r*.143f);
        TideFX.Infuse(Sigil.WhaleSleeve,arm,new(.34f*r,.39f*r),blade,hue,gain,
            age,dissolve,flipX:flip,force:.73f,motion:Current.Vein);
        TideFX.Stamp(Sigil.SharpSpark,at+u*(r*.231f)+y*(r*.017f),new(24,13),
            a,adult?Pearl:Gold,.83f*gain,clock*.63f,dissolve);
        if(!other && !Glass.Quiet && age>=20 && age<37 && age%2==0 && gain>.35f)
        {
            var blow=at+u*(r*.256f)-y*(r*.079f);
            float speed=3+5*Sin(PI*(age-20)/17);
            TideFX.Spray(key+age*41,blow,u*3-y*speed,Sigil.Foam,hue,5,2.3f,23,10,.22f);
        }
        if(!Glass.Quiet && age%4==0 && age<53)
        {
            var brine=tail-finAxis*(r*.147f)+y*(r*flap*.11f);
            TideFX.Spray(key+age*7,brine,-u*2.1f,Sigil.Foam,hue,3,3.1f,24,10,.075f);
            if(!other)TideFX.Spray(key+age*7+1,brine,-u*3,Sigil.SharpSpark,hue,3,4.8f,18,8,.043f);
        }
    }
}
