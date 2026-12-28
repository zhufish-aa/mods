using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using static System.MathF;

namespace Aftertides;

public sealed partial class LanternMoray
{
    // The pose clock advances once per NPC update. Drawing and collision
    // query the same curve and sockets. Turns propagate down the animal.
    float clock,fromAngle;
    bool reversing;
    float TargetAngle {
        get {
            if(Move==Act.Lunge)return (end-origin).ToRotation();
            if(Move==Act.Dive)return (anchor-end).ToRotation();
            float tilt=Move switch{
                Act.Roar=>-.08f-.25f*Sin(Progress*PI),
                Act.Stun=>.23f,
                Act.Storm or Act.Broadside=>upper?.13f:-.13f,
                Act.Cascade=>.36f,
                _=>Math.Clamp((anchor.Y-end.Y)*.0023f,-.52f,.52f)
            };
            return Face>0?tilt:PI-tilt;
        }
    }
    float Angle(float d){
        float travel=Smooth((Age-d*(reversing?.063f:.021f))/(reversing?38f:18f));
        float delta=MathHelper.WrapAngle(TargetAngle-fromAngle);
        float heading=fromAngle+delta*travel;
        // The head levels off after the breach. Carry that turn down the
        // spine and finish at the tail before the next move takes over.
        if(Move==Act.Dive){
            float rest=Face>0?-.42f:PI+.42f;
            heading+=MathHelper.WrapAngle(rest-TargetAngle)*Smooth((Age-72-d*.023f)/15f);
        }
        return heading;
    }
    Vector2 Heading=>Angle(0).ToRotationVector2();
    float Jaw=>Move switch{
        Act.Hunt=>Smooth(Age/36f)*(.58f+.35f*Sin(Age*.24f)),
        Act.Salvo=>Smooth(Age/35f),
        Act.Lunge=>1-Smooth((Progress-.32f)*6),
        Act.Roar=>Sin(Progress*PI),
        Act.Feast=>Smooth((Age-32)/40f)*(1-Smooth((Age-150)/20f)),
        Act.Fork=>.68f,
        Act.Guillotine=>.58f+.36f*Recoil,
        Act.Dive=>Sin(Progress*PI),
        _=>.10f+.07f*Sin(clock*.1f)
    };
    Vector2 Socket(float x,float y){
        var d=Heading;
        return NPC.Center+d*x+new Vector2(-d.Y,d.X)*y*(d.X>0?1:-1);
    }
    Vector2 Mouth=>Socket(58,6+10*Jaw);
    Vector2 Lure=>Socket(50+12*Sin(clock*.092f),-53+7*Cos(clock*.11f)+(Luring?45:0)*Sin((Age-44)*PI/71));
    // Integrate the tangent instead of interpolating between two shapes.
    // A strip keeps its length even during a whip or a vertical turn.
    Vector2 Point(float d){
        Vector2 result=NPC.Center;
        for(float x=0;x<d;x+=10){
            float span=Min(10,d-x),u=x+span*.5f;
            float sway=Stunned?.12f:Attack?.27f:.48f;
            float wave=Sin(u*.0155f-clock*.09f)*sway;
            if(Move is Act.Broadside or Act.Storm)
                wave+=.35f*Smooth((u-150)/210)*Sin(u*.014f-Age*.118f);
            float angle=Angle(u)+wave*Smooth((u-32)/126);
            result-=angle.ToRotationVector2()*span;
        }
        return result;
    }
    public override bool PreDraw(SpriteBatch b,Vector2 screen,Color color){
        var skin=Ink.Art("Whalesong/Moray");
        if(NPC.IsABestiaryIconDummy){
            b.Draw(skin,NPC.Center-screen,null,Color.White,0,new Vector2(113,54),.65f,SpriteEffects.None,0);
            b.Draw(Ink.Art("Whalesong/Jaw"),NPC.Center-screen,null,Color.White,0,new Vector2(113,-7),.65f,SpriteEffects.None,0);
            return false;
        }
        var pos=NPC.Center-screen;
        var hue=Stage==0?new Color(255,190,52):Stage==1?new Color(82,223,255):new Color(233,134,255);
        var tone=Stunned?new Color(172,164,190):Color.White;
        const int step=5;
        for(int x=540;x>=130;x-=step){
            int width=Math.Min(step,543-x);
            var a=Point(x-60)-screen;
            var z=Point(x-60+width)-screen;
            var vec=z-a;
            var flip=vec.X<0?SpriteEffects.FlipVertically:SpriteEffects.None;
            var src=new Rectangle(x,0,width,86);
            b.Draw(skin,a,src,tone,vec.ToRotation(),new Vector2(0,flip==SpriteEffects.None?55:31),
                new Vector2((vec.Length()+1.3f)/width,1),flip,0);
        }
        var front=-Heading;
        float rot=front.ToRotation();
        bool reverse=front.X<0;
        var facing=reverse?SpriteEffects.FlipVertically:SpriteEffects.None;
        b.Draw(Ink.Art("Whalesong/Jaw"),Socket(-13,10)-screen,null,tone,rot+(reverse?1:-1)*Jaw*.56f,
            new Vector2(73,reverse?18:4),1,facing,0);
        b.Draw(skin,pos,new Rectangle(0,0,132,86),tone,rot,new Vector2(60,reverse?31:55),1,facing,0);
        var bulb=Lure-screen;
        var start=Socket(4,-15)-screen;
        var prev=start;
        for(int k=1;k<=10;k++){
            float u=k/10f;
            var p=Vector2.Lerp(start,bulb,u)-Vector2.UnitY*Sin(PI*u)*23;
            Ink.Line(b,prev,p,4,new Color(20,21,53));Ink.Line(b,prev,p,1.8f,new Color(114,143,231));prev=p;
        }
        float light=Stunned?.15f:Luring?1:.65f+.14f*Sin(clock*.22f);
        Ink.Haze(b,bulb,hue,light*.72f*Glass.Flash,Luring?80:44);
        b.Draw(Ink.Art("Whalesong/Lantern"),bulb,null,tone,.22f*Sin(clock*.091f),new Vector2(12,22),Luring?1:.74f,SpriteEffects.None,0);
        Ink.Cross(b,bulb+new Vector2(0,4),new Color(255,236,138),Luring?43:17,light*.74f,.12f);
        if(Stunned)return false;
        for(int i=1;i<=Joints;i++){
            int delay=Move==Act.Storm?7:9;
            float pulse=Move is Act.Broadside or Act.Storm?
                Math.Max(0,1-Abs((Age-49-i*delay)/20f)):.1f*Stage;
            var pt=Spine(i)-screen;
            Ink.Haze(b,pt,hue,pulse*.67f*Glass.Flash,55);
            if(pulse>.3f)Ink.Cross(b,pt,hue,21*pulse,pulse,.36f);
        }
        if(Attack||Jaw>.72f)Ink.Haze(b,Mouth-screen,hue,Jaw*.65f*Glass.Flash,34);
        return false;
    }
}
