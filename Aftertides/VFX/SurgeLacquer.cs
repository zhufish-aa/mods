using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

internal static partial class Surge
{
    // A hard hinge uses a different registration from a living membrane:
    // the hinge itself never follows the glint.  The return value is also
    // used for late flakes and never substitutes for the projectile centre.
    static Vector2 Hinge(Sigil shape,Vector2 root,Vector2 pivot,Vector2 nib,Vector2 size,
        float roll,bool mirror,Spectrum color,float alpha,float age,float melt,float glint)
    {
        var basis=U(roll);
        var sx=basis*((mirror?-1:1)*size.X/166.4f);
        var sy=N(basis)*(size.Y/166.4f);
        var center=root+sx*(128-pivot.X)+sy*(128-pivot.Y);
        Inlay(shape,center,size,roll,mirror,color,alpha,age,melt,glint);
        return root+sx*(nib.X-pivot.X)+sy*(nib.Y-pivot.Y);
    }

    // Reedlight: the brake opens at the launch position, then a shorter
    // after-swing reclaims the skirt. Nothing is left at an absent lamp.
    static void LitWick(Projectile shot,Vector2 origin,Vector2 d,float heading,int spent,Spectrum hue)
    {
        if((uint)spent>=25)return;
        int key=NoteKey(shot,241);
        float sign=S(key)<0?-1:1;
        float toss=EaseOutExpo((spent+1)/11f);
        float lag=EaseOutBack((spent-2)/13f);
        float fall=EaseInOutQuint((spent-8)/17f);
        float lean=(lag-toss)*.44f+Sin(.24f*spent+1.93f)*.16f;
        float opacity=Room(origin)*(.94f-.72f*fall);
        var stem=origin-d*(8+21*toss);
        var body=X(59+26*toss,23+24*toss+15*lag-26*fall);
        var tip=Ply(Sigil.Wick,stem,X(128,51),X(127,207),body,
            heading-.5f*PI+sign*lean,sign<0,Tint(hue,Brass,.24f),opacity,
            spent+R(key)*53,.79f,.91f*fall,Current.Fall);
        if(spent is >=6 and <9&&!Glass.Quiet)
            TideFX.Spray(key,tip,d*1.27f+N(d)*sign*1.5f,Sigil.SharpSpark,Brass,4,2.27f,18,6,.092f);
    }

    readonly partial struct Rig
    {
        void Pendulum(Vector2 bulb)
        {
            // The canopy takes the impulse first. Flame and skirt keep
            // travelling, then overrun the new resting angle together.
            if((uint)epoch>=24)return;
            float sway=EaseOutExpo((epoch+1)/10f)-EaseOutBack((epoch-2)/14f);
            float burn=EaseInOutQuint((epoch-8)/16f);
            var tip=Ply(Sigil.Wick,bulb,X(128,51),X(127,207),X(59+37*open,28+39*open-14*burn),
                tilt+face*(.5f*sway-.15f*Sin(beat*2)),face<0,Brass,o*(.86f-.44f*burn),
                t,.77f,burn,Current.Fall);
            Scatter(735,tip,Local(-1.26f,2.17f),Sigil.SharpSpark,Brass,5,2.73f,20,7,.083f,epoch-6);
        }

        void Pinion(Vector2 axle,int k,int wingAge,bool diving)
        {
            int duration=diving?33:19;
            if((uint)wingAge>=duration)return;
            float s=k==0?-1:1;
            float flare=EaseOutExpo((wingAge+1)/(diving?12f:8f));
            float recoil=EaseOutBack((wingAge-2)/14f);
            float fall=EaseInOutQuint((wingAge-(duration-11))/11f);
            float lift=diving?Sin((wingAge+3*k)*.21f):.16f;
            float scale=r*(k==0?1.09f:.93f)*(diving?1:.70f);
            var size=X(.49f+flare*.65f+.15f*lift,.81f+.40f*recoil-.32f*fall)*scale;
            var drift=dash?actor.velocity.SafeNormalize(Vector2.UnitX):Local(-1,0).SafeNormalize(-Vector2.UnitX);
            float slide=diving?MathHelper.WrapAngle((-drift).ToRotation()-(face<0?PI:0)-tilt):0;
            float roll=tilt+slide*flare*.68f+face*(s*.35f+.41f*(flare-recoil)+.11f*lift);
            var nib=Ply(Sigil.Scythe,axle,X(65,150),X(209,72),size,roll,face<0,
                c,(diving?.86f:.66f)*o*(1-.56f*fall),t+3*k,.84f,fall,Current.Spill);
            if(diving){
                var tangent=(nib-axle).SafeNormalize(-drift);
                Scatter(743+k,nib,tangent*3.2f-drift*2.4f,Sigil.Feather,c,6,4.1f,25,13,.11f,wingAge-4);
                if(!quiet&&wingAge is >=5 and <=24)
                    Shed(1743+k,nib,-drift*3.22f,Sigil.SharpSpark,Brass,3,2.78f,16,6,.061f,10);
            }
        }

        void Enamel(Vector2 axle,int k,bool throwing)
        {
            int e=epoch-k*2;
            if((uint)e>=21)return;
            float s=k==0?-1:1;
            float coat=EaseOutExpo((e+1)/12f);
            float peel=EaseInOutQuint((e-8)/13f);
            float glint=1.16f-1.34f*Unit(e/14f);
            var scale=X(.73f+.42f*coat,.67f+.64f*coat-.13f*peel)*(r*(throwing?.86f:1.16f));
            float angle=tilt+face*s*(.27f+.43f*coat-.52f*peel);
            var tip=Hinge(Sigil.Crazing,axle,X(118,206),X(151,50),scale,angle,face*s<0,
                Tint(c,Brass,.22f),.89f*o*(1-.47f*peel),t,peel,glint);
            Scatter(759+k,tip,Local(s*3.61f,-3.27f),Sigil.Shard,Brass,5,3.72f,23,10,.23f,e-10);
        }

        // The weapon clock is discrete, not a continuous swept angle. Each
        // tongue gets four updates to turn inside out and one to die away.
        void Bellows(int flame,int pulse)
        {
            int start=flame-pulse;
            if(start<0||start>80)return;
            float angle=new BellowsPitch(261+start,phase,Main.expertMode).Angle;
            var axis=U(angle);
            float swell=EaseOutExpo((pulse+1)/4f);
            float die=EaseInCubic((pulse+1)/5f);
            float size=21+18*swell-11*die;
            var lip=Ply(Sigil.Furnace,p-axis*6,X(63,142),X(209,91),
                X(size,31+9*swell),angle+.34f-.19f*die,false,c,o*(1-.69f*die),
                t,.75f,.78f*die,Current.Spill);
            Peak(p+axis*9,pulse,Brass,26,o*.61f,2);
            Scatter(788,lip,axis*5.26f,Sigil.SharpSpark,Brass,4,3.43f,14,7,-.088f,pulse);
            if(phase>0&&start%10==0&&pulse>=2){
                var lower=U(new BellowsPitch(263+start,phase,Main.expertMode).Angle);
                var nib=Ply(Sigil.Furnace,p-lower*3,X(63,142),X(209,91),
                    X(27,26),lower.ToRotation()+.34f,false,Tint(c,Brass,.33f),
                    .73f*o,t,.77f,.73f*die,Current.Spill);
                Scatter(789,nib,lower*3.93f,Sigil.Shard,c,3,2.74f,17,8,.16f,pulse-2);
            }
        }
    }
}

