using System;
using Microsoft.Xna.Framework;
using static System.MathF;
using static Aftertides.VFXEasing;
using static Aftertides.WhaleCable;
using static Aftertides.WhalePaint;

namespace Aftertides;

// The launch crest is tied to the ACTUAL sockets, never a
// full-screen overlay or a prediction of the snake's dash. Neither the blue
// water between the notes nor its spray enters any damage calculation.
internal static class WhaleBreaker
{
    internal static void Front(WhaleLoom lead,int clock,Vector2 camera,int seed)
    {
        if(lead.Course==3 || lead.Part is not (LoomPart.Shuttle or LoomPart.Recto or LoomPart.Baleen))return;
        int beat=clock-lead.Tell;
        if(beat>=18)return;
        var middle=lead with { Index=lead.Number/2 };
        var dir=Towards(middle.At(1)-middle.At(0),lead.Along);
        var along=Across(dir)*lead.Hand;
        var root=middle.At(0)-camera;
        float load=Unit(clock/(float)lead.Tell);
        float rise=EaseOutExpo(clock/12f);
        float release=EaseOutExpo(beat/18f);
        float power=rise*(1-EaseInCubic(beat/18f));
        // A breaking lip rolls past the launch point. The smaller crest
        // follows a few ticks behind and falls away on its own.
        for(int k=0;k<(Glass.Quiet?1:2);k++)
        {
            float age=clock-k*7;
            if(age<0)continue;
            float roll=age/lead.Tell;
            var p=root+along*(104*roll-29-k*52)+dir*(release*81-32*Sin(load*PI)-k*26);
            float size=(k==0?113:67)*rise;
            Curl(p,along,dir,size,roll*4.7f,WhalePaint.Wake,power*(k==0?.92f:.66f),.5f*release);
            if(!Glass.Quiet && clock%3==k)
            {
                var tip=p+dir*(size*.41f);
                var gust=along*(3+roll*2)+dir*(1+5*load);
                TideFX.Spray(seed+clock,tip,gust,Sigil.Foam,WhalePaint.Wake,5,5.7f,24,14,.21f);
                TideFX.Spray(seed+clock+77,tip,gust*1.34f,Sigil.SoftGlow,WhalePaint.Wake,10,7,32,10,.24f);
            }
        }
        if(beat is >=0 and <3)
        {
            TideFX.Flash(root,54,Ember,beat,.61f);
            TideFX.Spray(seed+306,root,dir*7,Sigil.Foam,WhalePaint.Wake,21,6.8f,28,21,.21f);
        }
    }

    // The foot drifts with the current. At the lip the tangent reverses,
    // throwing foam forward as the inner curl collapses.
    static void Curl(Vector2 at,Vector2 tangent,Vector2 lift,float size,float phase,
        Spectrum hue,float energy,float dissolve)
    {
        Span<Vector2> arc=stackalloc Vector2[26];
        float crest=.46f+.12f*Sin(phase);
        float breakAngle=-1.15f+.97f*Sin(phase-1);
        for(int j=0;j<arc.Length;j++)
        {
            float u=j/(float)(arc.Length-1);
            float angle=breakAngle+(4.35f-breakAngle)*u;
            float radius=crest*(.27f+.73f*u)+.025f*Sin(phase*2-17*u);
            float x=radius*Cos(angle)-1.2f*u*u*u;
            float y=crest+radius*Sin(angle)+.032f*Sin(phase*1.4f-22*u);
            arc[j]=at+size*(tangent*x+lift*y);
        }
        // Skin the face of the breaker to a sloping water column. The
        // crest travels ahead of the base, then folds back into the trough.
        Span<Vector2> column=stackalloc Vector2[10];
        for(int i=0;i<column.Length;i++)
        {
            float u=i/(float)(column.Length-1);
            float fold=Sin(phase-2.3f*u)*.17f+.19f*(1-u)*(1-u);
            column[i]=at+size*(lift*(crest+.65f-u*1.16f)+tangent*(fold-.58f));
        }
        bool flip=Vector2.Dot(Across(tangent),lift)>0;
        TideFX.Surfing(Sigil.Spindrift,column,size*1.91f,hue,energy,phase*8,dissolve,
            flipX:flip,motion:Current.Breaker);
        for(int j=0;j<arc.Length-3;j+=4)
        {
            var lip=arc[j]-arc[j+3];
            float scale=(.26f+.09f*Cos(phase*2-j*.43f))*size;
            TideFX.Stamp(Sigil.Foam,arc[j],new(scale,scale*.79f),Atan2(lip.Y,lip.X),
                hue,energy*.83f,phase*.14f,dissolve);
        }
        if(Glass.Quiet)return;
        for(int k=0;k<3;k++)
        {
            float fly=(1+phase*.35f+k*.33f)%1;
            var p=arc[k*3]+size*(tangent*(fly*.54f)+lift*(fly*(.94f-fly*1.12f)));
            float r=size*(.24f+.057f*k);
            TideFX.Stamp(Sigil.Foam,p,new(r,r*.71f),Atan2(tangent.Y,tangent.X)+fly*2,
                hue,energy*(1-fly),phase*.17f,fly*fly);
        }
    }

    internal static void Rescue(WhaleCable rope,Vector2 camera)
    {
        int age=rope.Age;
        if(age>37)return;
        float u=age/38f;
        float energy=EaseOutExpo(age/6f)*(1-EaseInCubic(u));
        var source=rope.Release-camera;
        var side=Across(rope.Drift);
        var hue=rope.Move==Beat.Broken?Gold:WhalePaint.Wake;
        for(int hand=-1;hand<=1;hand+=2)
        {
            var outward=side*hand;
            var p=source+outward*(32+195*u*(2-u))+rope.Drift*(96*u*u);
            float space=EaseInOutQuint((Vector2.Distance(p,rope.Head-camera)-68)/105);
            if(space<.03f)continue;
            Curl(p,outward,rope.Drift,96-41*u,age*.19f+hand*.44f,hue,.74f*energy*space,u*u);
            if(!Glass.Quiet && age%2==1)
            {
                var speed=outward*(10-7*u)+rope.Drift*3;
                TideFX.Spray(rope.Frame*19+hand,p,speed,Sigil.Foam,WhalePaint.Wake,9,4.7f,26,20,.17f);
                TideFX.Spray(rope.Frame*19+hand+8,p,speed*1.16f,Sigil.SoftGlow,hue,14,6.6f,34,9,.22f);
            }
        }
    }
}
