using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

public abstract partial class TideLord
{
    // World-space attachment points. Both the live beam and the stone tower
    // use the same lens, including on stairs, in a turn and at recoil.
    (Vector2 body,float pitch,float fold,float spread,float lift,float brace,Vector2 tower,float cant) OssuaryPose()
    {
        var (fold,spread,_,_)=OssuaryIKWeights();
        float t=Tick*.035f;
        float walk=Grounded?Unit(Abs(NPC.velocity.X)*.4f):0;
        float stride=odometer*Tau/143f;
        float breath=Sin(t);
        float hit=GroundAge;
        float brace=hit is >=0 and <28 ? Sin(PI*Unit((hit+2)/29f))*Exp(-hit*.072f)*1.8f:0;
        float lift=0f;
        float rising=Grounded?0:Unit(-NPC.velocity.Y/12);
        float dive=Grounded?0:Unit(NPC.velocity.Y/10);
        float pitch=zAxis.X*(.20f*fold+.20f*brace+.26f*dive-.17f*rising-.23f*spread
            +walk*.054f*Sin(stride)+.022f*breath);
        var body=NPC.Bottom+X(zAxis.X*(14*brace-10*fold-14*spread),
            -109+42*fold+28*brace-20*spread+3.2f*breath+walk*5.8f*Cos(2*stride));
        float rebound=hit is >=0 and <35 ? Sin((hit-2)*.20f)*Exp(-hit*.082f)*.53f:0;
        float cant=zAxis.X*(rebound-.105f*fold+.11f*dive)+.016f*breath+walk*.037f*Sin(stride-.9f);
        // Keep the stone lighthouse tower solidly anchored onto the leviathan's spine across all 3 acts!
        var tower=body+X(-zAxis.X*17,-34).RotatedBy(pitch);
        return (body,pitch,fold,spread,lift,brace,tower,cant);
    }

    internal Vector2 BeaconPin()
    {
        var pose=OssuaryPose();
        return pose.tower+X(0,-107).RotatedBy(pose.cant);
    }

    void DrawOssuary(SpriteBatch b,Vector2 camera)
    {
        var atlas=Ink.Art("Boss/OssuaryParts");
        var (_,_,slam,reach)=OssuaryIKWeights();
        var (body,pitch,fold,spread,lift,brace,tower,cant)=OssuaryPose();
        body-=camera;
        tower-=camera;
        var lamp=tower+X(0,-107).RotatedBy(cant);
        var floor=NPC.Bottom-camera;
        float facing=zAxis.X;
        int s=facing<0?-1:1;
        float t=Tick*.035f;
        float speed=Unit(Abs(NPC.velocity.X)/4f);
        float turn=1-Abs(facing);
        float depth=1-.28f*turn;
        float free=Grounded?0:1;
        float dive=free*Unit((NPC.velocity.Y-1)/10f);
        float tuck=free*(1-dive)*Unit((NPC.velocity.Y+14.5f)/8f);
        float stop=brace;
        float op=NPC.Opacity;
        Color white=Color.White*op;
        Color back=Color.Lerp(D.Depth,Color.White,.42f)*op;
        Color bronze=Aureole.Summer.Body;
        Color soul=Aureole.Winter.Body;
        Vector2 Torso(float x,float y)=>body+X(x*facing,y).RotatedBy(pitch);

        // Atlas pivots are measured in source pixels, independent of NPC size.
        void Part(Rectangle rect,Vector2 pivot,Vector2 at,Vector2 scale,float angle,Color color,int face)
        {
            pivot-=rect.TopLeft();
            if(face<0)pivot.X=rect.Width-pivot.X;
            b.Draw(atlas,at,rect,color,angle,pivot,scale,face<0?SpriteEffects.FlipHorizontally:SpriteEffects.None,0);
        }
        void Bone(Vector2 from,Vector2 to,bool upper,float thick,Color color)
        {
            var joint=to-from;
            float len=joint.Length();
            Vector2 scale=X(thick,len/(upper?304:336));
            var pivot=upper?X(240,478):X(628,452);
            var cut=upper?new Rectangle(109,419,211,405):new Rectangle(555,418,126,406);
            float angle=joint.ToRotation()-PI*.5f;
            if(upper)angle-=Atan2(32*thick,len)*s;
            Part(cut,pivot,from,scale,angle,color,s);
        }
        void Limb(bool front,bool near)
        {
            float layer=near?1:-1;
            Color tone=near?white:back;
            var root=front?Torso(53+8*layer,-17+6*layer):Torso(-61+6*layer,0);
            // The planted part of the cycle subtracts the entire travelled
            // distance. Only the unloaded claw travels through the air.
            float step=odometer/143f+(near?0:.5f)+(front?0:.32f);
            step-=Floor(step);
            float swing=Unit((step-.60f)/.40f);
            float stride=143*(step<.60f?.30f-step:.60f*(MathHelper.SmoothStep(0,1,swing)-.5f));
            float height=Sin(PI*swing)*(front?29:21);
            float stand=front?90:-105;
            float plant=(1-free)*(1-Max(fold,Max(stop,front?reach:0)))*(1-spread*.77f);
            var heel=floor+X(facing*(stand+layer*14)+plant*stride,0);
            if(Grounded)heel=ShoreFloor(heel+camera)-camera;
            heel.Y-=height*plant*speed;
            if(front){
                heel+=X(facing*(dive*47-tuck*52+stop*36+spread*20),-49*tuck);
                if(near){
                    var point=ShoreFloor(NPC.Bottom+X(s*114,0))-camera;
                    heel=Vector2.Lerp(heel,point,reach)+X(-s*32*slam,-81*slam);
                }else heel+=X(-s*21*spread,-40*spread);
            }else heel+=X(-s*48*tuck,-22*tuck);
            var wrist=heel-X(s*(front?20:16),front?35:24);
            // Two-bone solve. The elbows fold backwards, the knees forwards.
            var delta=wrist-root;
            var normal=To(X(-delta.Y,delta.X));
            float length=front?71:56;
            float bend=Sqrt(Max(0,length*length-delta.LengthSquared()*.25f));
            var joint=(wrist+root)*.5f+normal*(bend*s*(front?1:-1));
            float thick=(front?.217f:.158f)*(near?1:.89f);
            Bone(root,joint,true,thick,tone);
            Bone(joint,wrist,false,thick*1.06f,tone);
            float angle=s*(.48f*tuck-.27f*dive-.64f*slam-.14f*Sin(PI*swing)*plant);
            if(front)Part(new(835,478,407,298),X(914,547),wrist,X(.189f,.17f),angle,tone,s);
            else Part(new(860,946,366,203),X(919,979),wrist,X(.164f,.171f),angle,tone,s);
        }

        Limb(false,false);
        Limb(true,false);
        // The trailing pennants follow the masonry, not the claw cycle.
        for(int j=0;j<2;j++){
            var hook=tower+X(-s*15,-83+j*35).RotatedBy(cant);
            Part(new(418,938,405,240),X(791,966),hook,X(.31f-.046f*j,.27f),
                s*(.11f*Sin(2.6f*t+j)-.23f+.22f*speed-.37f*dive),j==0?white:back,s);
        }
        if(lift is >0 and <1){
            for(int dir=-1;dir<=1;dir+=2){
                var chain=Torso(dir*56,-16);
                for(int i=1;i<=8;i++){
                    float u=i/8f;
                    var next=Vector2.Lerp(Torso(dir*56,-16),tower+X(20*dir,-8),u);
                    next.Y+=Sin(PI*u)*21*(1-lift);
                    Ink.Line(b,chain,next,i%2==0?3:2,Aureole.Pearl.Body*((1-lift)*op));
                    chain=next;
                }
            }
        }
        float light=ossuaryDeath>=0?1-EaseInOutQuint(Unit((ossuaryDeath-36)/24f)):1;
        Part(new(946,0,200,406),X(1044,390),tower,X(.383f,.371f),cant,white,s);
        Part(new(415,68,433,286),X(631,209),body,X(.435f*depth,.399f+.015f*Sin(t)),pitch,white,s);
        // Dark inner chamber, hinged ribs and the lights between them.
        float open=spread*.79f+(Phase>0?.21f:0);
        for(int j=0;j<5;j++){
            float aperture=Unit((open+.08f*Sin(t+j*.45f)-j*.045f)*1.24f);
            var socket=Torso(-50+22*j,-24-5*j);
            Part(new(105,842,175,401),X(229,884),socket,X(.18f,.204f+j*.012f),
                pitch+s*(.14f-(j-2)*(.09f+.48f*aperture)-.04f*Sin(t)),white,s);
        }
        Limb(false,true);
        float neck=facing+(ossuaryDeath>=0?0:Math.Sign(Direction-facing)*turn*.28f);
        float profile=depth-.39f*turn*turn;
        var head=body+X(65*neck,-29+fold*43+14*dive-40*spread-15*slam).RotatedBy(pitch);
        float nod=pitch+s*(.31f*fold+.17f*dive-.27f*spread+.048f*Sin(t-1)-.21f*tuck);
        Bone(Torso(50,-19),head+X(12*s,-3),false,.28f,back);
        Part(new(7,123,403,181),X(50,232),head,X(.371f*profile,.394f),nod,white,s);
        var eye=head+X(162*s*.371f*profile,-42*.394f).RotatedBy(nod);
        float life=ossuaryDeath>=0?1-EaseInCubic(Unit((ossuaryDeath-44)/26f)):1;
        Ink.Haze(b,eye,Phase==0?bronze:soul,.77f*life*op,15);
        Ink.Cross(b,eye,Aureole.Pearl.Core,8,life*op,.1f);
        Limb(true,true);
        var fire=Phase==0?bronze:Color.Lerp(bronze,soul,.48f*open);
        Ink.Haze(b,lamp,fire,.59f*light*op,48);
        Ink.Cross(b,lamp,fire,18+3*Sin(4*t),light*op,.05f);
        SurgeFragments.Wounds(NPC.whoAmI,Index,camera);
    }
}
