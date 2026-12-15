using System;
using Microsoft.Xna.Framework;
using static System.MathF;
using static Aftertides.ShorePrint;

namespace Aftertides;

internal readonly partial struct ShoreInk
{
    void Seam(Vector2 root,Vector2 edge,Vector2 bend,Spectrum c,float amount=1,float width=9)
    {
        var along=edge-root;float length=along.Length();
        if(length<3||length>590||amount<.01f)return;
        var rim=new Vector2(-along.Y,along.X)/length;
        Span<Vector2> path=stackalloc Vector2[23];
        for(int i=0;i<path.Length;i++){
            float u=1-i/22f;
            float pressure=Min(length*.039f,5.1f)*Sin(t*3.4f-u*7.9f+root.Y*.057f);
            path[i]=root+along*u+4*u*(1-u)*(bend+rim*pressure);
        }
        TideFX.Trail(path,width,c,.78f*alpha*amount*Glass.Flash,t*.64f);
    }
    void Loom(Vector2 at,float power,Spectrum c)
    {
        Cel(North,at,.79f+.42f*power,.24f*Sin(2.7f*t),.54f+.46f*power);
        Lamp(at,c,18+8*power,.47f+.34f*power);
    }
    // The four map coordinates remain exact while drawing; only the
    // interior of the fin and the taper of the tail move.
    void Trace(Vector2 nose,Vector2 tail,Vector2 tip,float opacity=1)
    {
        var side=tip.X>nose.X?1:-1;
        var shoulder=Vector2.Lerp(nose,tail,.35f);
        var root=Vector2.Lerp(nose,tail,.58f);
        float fin=Min(1,Abs(tip.X-shoulder.X)/89);
        float breath=t*3.4f+side*.48f;
        var arc=new Vector2(side*11,-18+2.4f*Sin(breath))*fin;
        var web=new Vector2(-side*7,12+2.6f*Sin(breath-.83f))*fin;
        Seam(nose,tip,arc,Cold,opacity,15);
        Seam(tip,root,web,Sea,opacity*.78f,12);
        if(!quiet){
            var v=tip-shoulder;
            float k=Atan2(v.Y,Abs(v.X));
            Seam(tip,nose,arc+Y(6+3*Sin(breath)),Sea,opacity*.47f,18);
            var cheek=Vector2.Lerp(shoulder,tip,.45f);
            float breadth=Min(147,v.Length()*1.04f);
            // Offset the lower membrane from the white leading ridge. The
            // membrane bows inwards after the ridge has finished its stroke.
            Tissue(BranchLaw.Fin,Sigil.Pleura,cheek,breadth,26+29*fin,k*side,Sea,
                .72f*opacity,.42f+.39f*Sin(breath-.77f),.055f,side<0);
            Tissue(BranchLaw.Fin,Sigil.Feather,cheek+Y(3+2*Cos(breath)),breadth*.84f,20+20*fin,
                (k+.09f)*side,Cold,.36f*opacity,.43f+.35f*Sin(breath-1.4f),.17f,side<0);
        }
        Loom(tip,opacity,Honey);
    }
    void CastWell(ShoreWalk w,in ShoreView v,Vector2 camera)
    {
        var p=v.P-camera;var a=w.A-camera;var tail=w.B-camera;
        Eddy(a,t*.5f,Sea);
        Loom(a,.61f,Cold);
        if(w.Step==1){
            var q=a+Y(80);
            Seam(q-X(24),q+X(24),Y(3),Honey,.64f,10);
            for(int side=-1;side<=1;side+=2){
                var foot=q+X(24*side);
                Post(foot,side*PI*.5f,Honey);
                if(!quiet)Tissue(BranchLaw.Fin,Sigil.Pleura,foot+new Vector2(side*9,-8),
                    31,23,-.18f*side,Cold,.56f,.42f+.29f*Sin(t*4+side*.5f),.13f,side<0);
            }
            Seam(a,q,X(5*Sin(t*1.8f)),Sea,.59f,12);
            Lamp(q,Cold,18);
            if(w.CanTail(v.P)&&v.Submerged){
                Seam(a,p,X(9),Sea);
                Lamp(p+X(v.Face*18),Honey,22);
            }
            return;
        }
        Seam(a,tail,X(14*Sin(t*1.3f)),Cold,.86f,14);
        if(!quiet)Seam(tail,a,X(12*Sin(t*1.3f-.38f)),Sea,.42f,17);
        Loom(tail,.72f,Honey);
        if(w.Step>=3)Trace(a,tail,w.C-camera);
        if(w.Step==4){
            Trace(a,tail,w.LastWing-camera);Bearing(p,a,Honey);
            var ray=w.Drawing;
            float rise=ShoreWalk.Ease(w.Age/27f);
            RayBody(a+ray.Emergence(t,w.Age),.65f+.38f*rise,ray,.52f+.48f*rise);
            return;
        }
        for(int sign=-1;sign<=1;sign+=2){
            if(w.Step==3&&(w.C.X-w.A.X)*sign>0)continue;
            float high=a.Y+24,low=tail.Y-16;
            // A suggestion, not a narrowing gate. The whole broad stroke
            // is live, and either bank may become the first wing.
            if(low<high)continue;
            float y=Math.Clamp(p.Y,high,low);
            var near=new Vector2(a.X+sign*48,y);
            var far=new Vector2(a.X+sign*160,y);
            Seam(near,far,Y(5*sign),Sea,.60f,12);
            if(!quiet)Tissue(BranchLaw.Fin,Sigil.Feather,Vector2.Lerp(near,far,.53f),82,19,.06f*sign,
                Sea,.44f,.45f+.39f*Sin(t*3.4f),.14f,sign<0);
            Cel(Notch,near,1.18f,sign*1.57f);
            Cel(Notch,far,1.18f,-sign*1.57f);
            if((p.X-a.X)*sign<=0)continue;
            if(w.CanWing(v.P)&&v.Submerged){
                Trace(a,tail,p,.65f);
                Lamp(p+X(v.Face*17),Honey,19);
            }
        }
    }
    void RayBody(Vector2 at,float k,in WellRay ray,float power=1)
    {
        var l=ray.Left;var r=ray.Right;
        float breadth=Math.Clamp((r.X-l.X)/Max(ray.Tail.Y,80),.41f,2.4f);
        float inclination=.43f*Atan2(r.Y-l.Y,Max(r.X-l.X,96));
        float flap=t*3.73f;
        int cell=Cell(9.5f,16);
        var turn=inclination+.075f*Sin(flap-.5f);
        var span=.77f+.20f*breadth;
        Life(13+(cell>>3),cell,at,k,turn,power,pivot:23,widen:span);
        Lamp(at,Honey,16*k,.55f*power);
        if(quiet)return;
        for(int side=-1;side<=1;side+=2){
            var under=at+(D(turn)*17*side*span+D(turn+PI*.5f)*(5+2.9f*Sin(flap-1.4f)))*k;
            Tissue(BranchLaw.Fin,Sigil.Pleura,under,21*k*span,14*k,turn-.34f*side,Sea,
                power*.53f,.42f+.35f*Sin(flap),.17f,side<0);
        }
    }
    void Constellation(Vector2 surface,in WellRay ray,float salute,int age=90,int sealAge=27)
    {
        var pose=ray.Unfold(surface,age,t,salute);
        var nose=pose.Nose;var tail=pose.Tail;
        float rise=pose.Phase;
        float ink=salute*(.52f+.27f*Sin(t*1.71f))+.18f;
        if(ink>.11f){
            float phase=.38f*Sin(t*1.77f);
            // Do not replace the original drawing with a shrunken copy on
            // the receipt tick. Even the texture pressure joins in place.
            var bend=X(MathHelper.Lerp(14*Sin(t*1.3f),6*phase,rise));
            Seam(nose,tail,bend,Cold,MathHelper.Lerp(.86f,ink,rise),14-7*rise);
            if(!quiet&&rise<1)
                Seam(tail,nose,X(12*Sin(t*1.3f-.38f)),Sea,.42f*(1-rise),17);
            Trace(nose,tail,pose.First,MathHelper.Lerp(1,ink*(.84f+phase*.5f),rise));
            Trace(nose,tail,pose.Second,MathHelper.Lerp(1,ink*(.84f-phase*.5f),rise));
            var dye=new Spectrum(Color.Lerp(Honey.Edge,Sea.Edge,rise),Color.Lerp(Honey.Body,Sea.Body,rise),
                                 Color.Lerp(Honey.Core,Sea.Core,rise));
            Loom(tail,MathHelper.Lerp(.72f,ink,rise),dye);
        }
        float reach=ShoreWalk.Ease(sealAge/27f);
        var here=ray.Ascend(surface,rise,t,sealAge,salute);
        RayBody(here,MathHelper.Lerp(.65f+.38f*reach,.72f+.39f*salute,rise),
            ray,MathHelper.Lerp(.52f+.48f*reach,1,rise));
    }

    void Cradle(Vector2 p,float open=1,float front=0)
    {
        int pose=(int)Round(Unit(open)*7);
        if(front<=.001f)Life(12,pose,p);
        else if(open>0)Life(15,Cell(7),p,opacity:front*ShoreWalk.Ease(open*1.6f));
    }
    void Lodge(ShoreHand h,ShoreWalk w,in ShoreView v,Vector2 camera)
    {
        var lamp=w.C-camera;
        var wall=w.B-camera;
        var hand=v.P-camera+new Vector2(h.Reach*23,-26-18*(1-h.Reach*h.Reach));
        if(w.Step==1){
            var leaf=w.A-camera;
            float landing=ShoreWalk.Ease(w.Age/34f);
            var pos=Vector2.Lerp(leaf,hand,landing)-Y(22*Sin(PI*landing));
            Life(6,Cell(6),hand+Y(9),.37f);
            Mote(pos,.93f-.25f*landing,h.Reach>0);
            return;
        }
        Bearing(v.P-camera,lamp,Honey);
        Lamp(lamp,Honey,22);
        if(w.Step==2){
            var q=v.Near-camera;
            if(!w.LampSpan(v.Near)) {
                for(int s=-1;s<=1;s+=2){
                    var nearest=lamp+X(80*s);
                    Cel(Notch,nearest,1.4f,s*PI*.5f);
                    Lamp(nearest,Green,15);
                }
            }else if(v.Backed){
                var place=q-Y(33);
                Cradle(place,0);
                Signal(q,v.Glare==0?Green:Coral);
                if(v.Glare==0)Beam(lamp,q,Honey,.44f);
            }
            var nesting=lamp+new Vector2(Cos(2*t)*23,-23+6*Sin(4*t));
            float release=ShoreWalk.Ease(w.Age/26f);
            var pos=Vector2.Lerp(hand,nesting,release)-Y(16*Sin(PI*release));
            Mote(pos,.68f+.18f*release,nesting.X>hand.X);
            return;
        }
        bool cut=w.CastShade(v,false,out float stop);
        var contact=Vector2.Lerp(lamp,wall,stop);
        if(stop>.03f)Beam(lamp,contact,Honey,.66f);
        if(cut)Lamp(contact,Honey,15);
        float open=ShoreWalk.Ease(h.Gap);
        Cradle(wall,open);
        if(w.Step==3&&!w.InShade(v)){
            var mid=Vector2.Lerp(lamp,wall,.5f);
            Signal(mid,Green);
        }
        if(open>.03f)Tissue(BranchLaw.Petal,Sigil.Calyx,wall,55,41,.1f,Green,.51f*open,open);
        float sign=wall.X>lamp.X?1:-1;
        var fly=wall+new Vector2(-sign*(31+4*Cos(t*3)),-23-9*Sin(t*2));
        if(w.Step==3){
            var leave=lamp+new Vector2(Cos(2*t)*23,-23+6*Sin(4*t));
            float seek=ShoreWalk.Ease(w.Age/37f);
            fly=Vector2.Lerp(leave,fly,seek)-Y(27*Sin(PI*seek));
        }
        Mote(fly,.9f,sign>0);
    }
}
