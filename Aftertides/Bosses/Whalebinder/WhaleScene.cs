using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;
using static Aftertides.WhalePaint;
using static Aftertides.WhaleCable;

namespace Aftertides;

internal static class WhaleScene
{
    internal static void Curtain(WhaleCable r,Vector2 camera)
    {
        int age=r.Age,hold=19,climax=51,rest=132;
        Vector2 focus=r.Head;
        switch(r.Move)
        {
            case Beat.Hoist:
                if(r.ToGo<60)House17.Submit(20,r.Sight,camera,-1-r.ToGo,0,20,60,120,r.Phase);
                return;
            case Beat.Hush:
            case Beat.Declare:
                hold=r.Hold;
                climax=hold+1;
                focus=r.Sight;
                if(r.Move==Beat.Declare)age+=climax;
                rest=climax+101;
                break;
            case Beat.TailSign:
            case Beat.Return:
                hold=25;
                focus=r.Move==Beat.TailSign?r.Tip:r.Head;
                climax=64;rest=152;
                if(r.Move==Beat.Return)age+=climax;
                break;
            case Beat.BiteSign:
            case Beat.Bite:
                if(r.Move==Beat.Bite)age+=climax;
                break;
            case Beat.LoopSign:
            case Beat.Wind:
                if(r.Move==Beat.Wind)age+=climax;
                rest=climax+101+r.BoundTicks+64;
                break;
            case Beat.Hitch:
            case Beat.Haul:
                climax=r.BoundTicks;
                focus=r.Pin[Links/2];rest=climax+64;
                if(r.Move==Beat.Haul)age+=climax;
                break;
            default:return;
        }
        House17.Submit(20,focus,camera,age,climax,hold,rest,rest+r.Turnaround,r.Phase);
    }

    internal static void Score(WhaleCable rope,Vector2 camera)
    {
        float clock=rope.Frame/60f;
        if(rope.Opening)
        {
            Declaration(rope,camera,clock);
            return;
        }
        if(rope.Blank && rope.Age<26 && rope.Move is Beat.Reach or Beat.SetStage && rope.Duration>=38)
        {
            // Harmless, once-only shedding. Start a split plume on the two
            // real ends and leave the body in range for a full counter.
            float u=rope.Age/26f,wash=EaseInCubic(u),open=EaseOutExpo(u);
            for(int j=0;j<=Links;j+=8)
            {
                var ax=rope.Tangent(j);
                var p=rope.Pin[j]-camera;
                float q=35+43*open;
                TideFX.Branch(BranchLaw.Fin,Sigil.WhaleShed,p,new(q,q*.57f),
                    ax.ToRotation()+.29f*open,WhalePaint.Wake,.54f*(1-wash),clock*.68f,wash,load:1-u);
                if(rope.Age<3)
                    TideFX.Spray(0x18232^(rope.Sequence*83+j),p,-ax*2.77f,Sigil.Foam,
                        WhalePaint.Wake,7,4,27,13,.08f);
            }
        }
        if(rope.Move==Beat.DrawOff)Unlace(rope,camera,clock);
    }

    static void Unlace(WhaleCable r,Vector2 camera,float clock)
    {
        if(!r.Unwinding)return;
        // The border follows the actual jaw-to-tail loss of tension. The
        // blue fin ends at the most recently cooled vertebra. A separate
        // engraved barb identifies the first remaining hot scale, even
        // when only one is left and there is no room to draw a ribbon.
        int first=r.FirstRed;
        var wake=r.Pin[first-1]-camera;
        var active=r.Pin[first]-camera;
        var along=r.Tangent(first);
        var n=WhaleCable.Across(along);
        float angle=along.ToRotation();
        float fan=EaseOutExpo((r.Age+1)/7f);
        float dim=EaseInCubic(r.Unlace);
        TideFX.Stamp(Sigil.SmokePuff,active,new(72,60),angle,Ember,.56f,clock*.5f);
        TideFX.Branch(BranchLaw.Fin,Sigil.WhaleShed,active,new(53,41),angle+PI,Ember,
            .84f,clock*.37f,load:.89f);
        for(int side=-1;side<=1;side+=2)
        {
            var p=wake+n*(side*(16+9*fan));
            float flutter=Sin(clock*8+side*.65f);
            TideFX.Stamp(Sigil.SmokePuff,p,new(60,43),angle,WhalePaint.Wake,.52f,-clock*.26f,dim*.5f);
            TideFX.Branch(BranchLaw.Fin,Sigil.WhaleShed,p,new(47+16*fan,29+6*flutter),
                angle+side*(.29f+.09f*flutter),WhalePaint.Wake,.75f,clock*.36f,dim*.3f,load:1-dim);
            if(Glass.Quiet)continue;
            if(r.Age%4==0)
                TideFX.Spray(0x431529^(r.Frame*61+side),p,along*1.8f+n*(side*1.4f),Sigil.Foam,
                    WhalePaint.Wake,3,2.7f,16,8,.05f);
        }
    }

    static void Declaration(WhaleCable rope,Vector2 camera,float clock)
    {
        float age=rope.Age;
        bool raising=rope.Move==Beat.Hoist,hush=rope.Move==Beat.Hush;
        float tension=raising?.11f:hush?EaseInCubic(rope.UnitAge):1-EaseOutExpo(rope.UnitAge*2);
        float bloom=raising||hush?0:EaseOutExpo(age/24f);
        float fade=raising||hush?0:EaseInCubic(rope.UnitAge);
        int key=0x41223+rope.Phase*73;
        var hue=WhalePaint.Wake;
        var focus=rope.Sight-camera;
        // The current builds at the gills. No outline previews the path.
        for(int hand=-1;hand<=1;hand+=2)
        {
            int j=hand<0?0:Links;
            var p=rope.Pin[j]-camera;
            var axis=Towards(focus-p,rope.Forward);
            float a=axis.ToRotation();
            float breath=Sin(2*PI*age/37.5f+hand*.57f);
            float r=104+36*breath-41*tension+52*bloom;
            float power=raising?.43f+.31f*rope.UnitAge:.72f-.41f*bloom;
            TideFX.Stamp(Sigil.SmokePuff,p,new(r*1.68f,r),a,hue,.58f*(1-fade),clock*.11f,fade);
            var fan=Across(axis)*hand;
            float beat=Sin(age*.16f+hand);
            var spur=p-axis*(48+14*beat)+fan*(26+11*breath);
            TideFX.Infuse(Sigil.Spindrift,spur,new(r*1.21f,r*.78f),a+.27f*hand,
                hue,power,rope.Frame,fade,hand<0,motion:Current.Breaker);
            if(hush && rope.ToGo<3)
            {
                var origin=p+axis*19;
                TideFX.Flash(origin,72,Gold,2-rope.ToGo,.82f);
                TideFX.Spray(key+hand*3,origin,axis*2.4f,Sigil.SharpSpark,Gold,8,4.2f,18,8,.03f);
            }
            if(!Glass.Quiet && rope.Frame%6==0 && fade<.71f)
                TideFX.Spray(key+hand*9+rope.Frame,p-axis*27,-axis*2,Sigil.Foam,hue,4,3.4f,23,9,-.042f);
        }
    }
}
