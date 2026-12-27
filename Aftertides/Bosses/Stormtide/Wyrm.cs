using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using static Aftertides.CalderaArt;

namespace Aftertides;

internal sealed partial class BlackGlass
{
    // Absolute link angles. Turning the head changes the shoulders first,
    // then a travelling bend brings the back and tail round. No flipping
    // the entire dragon, and no stretching its body along its velocity.
    const int Links=13;
    readonly float[] spine=new float[Links];
    readonly Vector2[] bone=new Vector2[Links+1];
    float bow;
    void Settle()
    {
        bow=0;
        for(int i=0;i<Links;i++)spine[i]=Heading(.94f*Cos(.56f*i));
        Skeleton();
    }
    float Heading(float angle)=>Face>0 ? PI-angle : angle;
    void Skeleton()
    {
        bone[0]=-JawAxis*17+X(0,2);
        for(int i=0;i<Links;i++)
            bone[i+1]=bone[i]+Axis(spine[i])*(i>=10?14.4f:18.5f);
    }
    void WriteSpine(BinaryWriter w)
    {
        w.Write(bow);
        for(int i=0;i<Links;i++)w.Write(spine[i]);
    }
    void ReadSpine(BinaryReader r)
    {
        bow=r.ReadSingle();
        for(int i=0;i<Links;i++)spine[i]=r.ReadSingle();
        Skeleton();
    }
    protected override void Advance()
    {
        float speed=Speed.Length();
        Gait+=.075f+.041f*Unit(speed/10);
        float toward=Math.Clamp(Atan2(D.Y,Abs(D.X)+.1f),-.64f,.63f);
        float angle=toward*.64f, opening=.083f+.042f*Cos(Gait);
        float reach=0,curl=0,climb=0,weight=0;
        if(Age<=0 || Returning) {
            if(!Returning) {
                float roar=Gate(-45,-35,-29,-14);
                angle-=roar*.68f; opening+=roar*.77f;
            }
        } else if(Act==Smelt) {
            var heave=Gate(Throw-21,Throw-6,Throw-2,Throw+11);
            var inhale=Gate(Wind-9,Lock-12,Lock-6,Fire-3);
            var exhale=Gate(Lock-6,Fire-5,Fire+25,Fire+46);
            curl=Max(heave,inhale);
            angle-=heave*.42f+.58f*inhale;
            if(Time>=Lock)angle+=(Atan2(Aim.Y,Abs(Aim.X))-angle)*exhale;
            opening+=.47f*heave+.41f*inhale+.90f*exhale;
            if(Phase>0 && !sheltered && !detached && Time>Fire+28) {
                var spit=Gate(Fire+30,Fire+46,Fire+50,Fire+60);
                opening+=.49f*spit;
                angle+=(Atan2(Aim.Y,Abs(Aim.X))-angle)*spit;
                curl+=.55f*spit;
            }
            reach=.41f*exhale;
            if(ruin>0) {
                float spasm=Unit((ruin-45)/17f);
                angle=.55f-1.31f*spasm+.055f*Cos(ruin*.98f);
                opening=.27f+.57f*spasm;
                reach=.02f;curl=-.8f;
            }
        } else if(Act is Bite or Overtake) {
            float h=Gate(Teeth-34,Teeth-19,Teeth-8,Teeth+1);
            float rush=Gate(Teeth-7,Teeth+4,Teeth+Sweep-2,Teeth+Sweep+15);
            curl=h;
            if(Time>=Teeth-21)angle+=(Atan2(Aim.Y,Abs(Aim.X))-angle)*Gate(Teeth-22,Teeth-15,Teeth+Sweep,Teeth+Sweep+16);
            angle-=.21f*h;
            opening+=Gate(Teeth-10,Teeth-1,Teeth+4,Teeth+9)*.78f+rush*.09f;
            reach=rush;
            weight=h*.58f-.31f*rush;
        } else if(Act==Mortar) {
            for(int i=0;i<Volleys;i++){
                int t=43+i*Space;
                float cock=Gate(t-26,t-11,t-4,t+11);
                angle+=(-.43f-angle)*cock;
                opening+=.62f*cock;
                curl+=cock*.55f;
            }
        } else if(Act==Quarry) {
            float lift=Gate(8,Rip-23,Rip-6,Rip+9);
            float plunge=Gate(Rip-4,Rip+9,Rip+27,Rip+45);
            angle+=(.52f-angle)*lift+(.47f-angle)*plunge;
            weight=lift+plunge*1.41f;
            curl=lift*.8f;
            reach=plunge*.73f;
            climb=.92f*plunge;
            opening=.23f-.16f*lift-.18f*plunge;
        }
        pant+=(angle-pant)*(Act==Smelt && Time>=Lock?.415f:.295f);
        chin+=(opening-chin)*.33f;
        stretch+=(reach-stretch)*.28f;
        arch+=(curl-arch)*.223f;
        rake+=(weight-rake)*.28f;
        bow+=(climb-bow)*.24f;
        Tilt=pant;
        float level=StormMath.FloorAt(C.X,C.Y,12,130);
        float shallow=float.IsFinite(level)?Unit((119+C.Y-level)/73f):0;
        for(int i=0;i<Links;i++) {
            // The shoulder tucks beneath the chin. The caudal fin follows
            // the preceding links with a longer delay than the front feet.
            float u=(float)i/(Links-1);
            float sway=Sin(Gait-.51f*i)*(.27f+u*.57f);
            float rest=Cos(i*.59f-.81f)*(.91f+.47f*arch)+sway;
            float dive=-pant*1.09f+(.10f+.24f*u)*Sin(Gait-.61f*i);
            float flex=rest+(dive-rest)*Min(1,stretch+speed*.009f);
            flex-=Min(1,shallow+bow)*(.58f*Cos(i*.61f-.93f)+.47f*(1-u));
            if(i<3)flex-=.19f*pant;
            float target=Heading(flex);
            float gap=MathHelper.WrapAngle(target-spine[i]);
            // Prevent a pair of neighbours from turning through opposite
            // half-planes when the head doubles back on a horizontal lane.
            if(i>0) {
                float rel=MathHelper.WrapAngle(spine[i]-spine[i-1]);
                gap-=.72f*rel;
            }
            float v=(.289f-.124f*u+.11f*stretch)*gap;
            float next=spine[i]+Math.Clamp(v,-.29f,.29f);
            if(i>0)next=spine[i-1]+Math.Clamp(MathHelper.WrapAngle(next-spine[i-1]),-.644f,.644f);
            spine[i]=MathHelper.WrapAngle(next);
        }
        Skeleton();
    }
    Vector2 JawAxis=>Local(Cos(pant),Sin(pant));
    Vector2 JawPoint(Vector2 c,float pitch)=>c+Local(43*Cos(pitch),43*Sin(pitch)+3);
    float Cock=>Act==Quarry ? Gate(10,Rip-19,Rip-1,Rip+11):0;
    Vector2 Shoulder=>C+bone[2]+Local(4+Cock*13,3-Cock*13);
    Vector2 Claw {
        get {
            var normal=Shoulder+Local(28+14*rake-41*stretch,37+7*Cos(Gait-.91f)-14*stretch);
            if(Act!=Quarry)return normal;
            var high=Mix(normal,Shoulder+Local(52,-55),Gate(10,Rip-19,Rip-1,Rip+11));
            return Mix(high,C+Local(37,36),Gate(Rip-2,Rip+11,Rip+29,Rip+47));
        }
    }
    void Foot(StormPen p,int link,bool back, bool far)
    {
        var hinge=C+bone[link]+Local(far?-4:4,far?-1:3);
        var fingertip=back ? hinge+Local(-5-15*stretch+5*Sin(Gait-2),26+7*Cos(Gait)) :
            far ? Claw+Local(-24,3-11*Sin(Gait)):Claw;
        var d=fingertip-hinge;
        float a=(Atan2(d.Y,d.X*Face)-(back?1.23f:.77f))*Face;
        float scale=back?1:Math.Clamp(d.Length()/52,.78f,1.31f);
        p.Part(back?Spur:Rake,hinge,a,scale*(far?.86f:1),-Face,far?new Color(155,134,144):Color.White);
    }
    protected override void Paint(StormPen p)
    {
        Foot(p,2,false,true);
        Foot(p,8,true,true);
        bool folded=Cos(spine[^1])>0;
        float rot=MathHelper.WrapAngle(spine[^1]-(folded?0:PI));
        p.Part(Fin,C+bone[^1],rot+.08f*Sin(Gait-.34f),.86f,folded?1:-1,new Color(217,174,169));
        for(int i=Links-1;i>=0;i--) {
            float u=(float)i/(Links-1);
            var at=C+bone[i];
            float a=spine[i];
            bool mirror=Cos(a)>0;
            float turn=MathHelper.WrapAngle(a-(mirror?0:PI));
            bool vest=i is 2 or 8;
            float width=1.08f+.089f*Cos(u*5.7f-1.25f)-.41f*u*u-.21f*Pow(u,6);
            float inflate=Max(0,1-Abs(i-1-Charge*2)*.33f)*Charge;
            width+=inflate*.13f;
            var tint=Color.Lerp(Color.White,new Color(184,149,174),u*.72f);
            p.Part(vest?Mantle:Plate,at,turn,width,mirror?1:-1,tint);
            if(i==8)Foot(p,i,true,false);
            if(inflate>.35f)p.Shine(at+X(0,7),Heat,inflate*.33f,23);
        }
        if(Cock<.15f)Foot(p,2,false,false);
        float tremor=Sin(Age*1.443f)*recoil*.0023f;
        var jaw=C+X(0,3);
        var lip=JawPoint(C,pant);
        p.Part(Jaw,jaw,Face*(pant+.093f+.61f*chin+tremor),1,-Face);
        if(Charge>.07f && Act is Smelt or Mortar) {
            StormCue.Incandesce(p.Batch,lip-JawAxis*17-p.Camera,Heat,Charge,24);
            if(Act==Smelt && Time is >=Wind and <=Fire)
                StormCue.DrawIn(p.Batch,lip-p.Camera,JawAxis,35,Heat,Math.Clamp((Time-Wind)/48f,0,1));
        }
        p.Part(Brow,C,Face*(pant-.38f*chin+tremor),1,-Face);
        if(Cock>=.15f)Foot(p,2,false,false);
        if(Act is Bite or Overtake && Charge>.05f)
            p.Shine(C+Local(12,-12).RotatedBy(pant*Face),Heat,Charge*.89f,24);
        if(ruin>0)p.Shine(C-X(0,5),new Color(255,202,108),.44f*Unit(ruin*.084f),46);
        if(rake>.38f && Act==Quarry)p.Shine(Claw,Heat,.56f*Charge,30);
    }
}
