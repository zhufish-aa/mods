using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;
using Beat=Aftertides.WhaleCable.Beat;
using static Aftertides.WhaleCable;

namespace Aftertides;

internal static class WhalePaint
{
    internal static readonly Spectrum Wake=new(new Color(10,26,56),new Color(35,217,210),new Color(235,255,247));
    internal static readonly Spectrum Gold=new(new Color(49,29,46),new Color(255,194,73),new Color(255,255,223));
    internal static readonly Spectrum Ember=new(new Color(54,17,40),new Color(255,98,59),new Color(255,243,214));

    internal static void Foretell(WhaleCable rope,Vector2 camera)
    {
        if(rope.Still)Haul(rope,camera);
        if(!rope.IsTell)return;
        // Only the moving mouth and working gills point the next stroke.
        // No projected charge lane, dash beam or cursor on the future path.
        float time=rope.Frame/60f;
        float charge=EaseInCubic(rope.UnitAge);
        float breath=Sin(PI*rope.UnitAge);
        var origin=(rope.Reverse?rope.Tip:rope.Head)-camera;
        var axis=rope.Prow;
        float angle=axis.ToRotation();
        var p=origin+axis*(37+5*breath);
        int key=unchecked(0x6f29013+rope.Sequence*39+(int)rope.Move*433);
        TideFX.Stamp(Sigil.SmokePuff,p,new(96-13*charge,69),angle,
            Ember,.55f,time*.13f);
        TideFX.Stamp(Sigil.SoftGlow,p,new(83+29*charge,57+14*charge),angle,Ember,.42f+.52f*charge);
        // Air and salt spiral into the open jaw before the pressure reverses.
        // Each droplet has its own radius, depth and time of arrival.
        if(!Glass.Quiet)
        {
            for(int i=0;i<37;i++)
            {
                float f=(i*.618034f+rope.Age*(.024f+.002f*(i%7)))%1;
                float spin=2.4f*i+4.7f*f;
                float radius=(1-f)*(94+23*Sin(i*1.51f));
                var offset=axis*(radius*(1.22f+.47f*Cos(spin)))+Across(axis)*(radius*Sin(spin));
                float size=3+(i%5)+(1-f)*5;
                TideFX.Stamp(i%3==0?Sigil.Foam:Sigil.SoftGlow,p+offset,new(size,size),
                    spin,Wake,Sin(f*PI)*(.53f+.37f*breath));
            }
        }
        var n=Across(axis);
        for(int hand=-1;hand<=1;hand+=2)
        {
            float sweep=Sin(time*7+hand*.51f);
            var cuff=origin-axis*(31+8*sweep)+n*(hand*(21+7*breath-4*charge));
            float a=angle+hand*(.36f+.21f*breath+.09f*sweep);
            TideFX.Branch(BranchLaw.Fin,Sigil.WhaleShed,cuff,new(56+13*breath,24+7*charge),
                a+PI,Ember,.36f+.31f*charge,time*.42f,load:charge);
            if(!Glass.Quiet && rope.Frame%5==0)
                TideFX.Spray(key+13*rope.Frame+hand,cuff,-axis*2+n*hand,Sigil.Foam,Wake,
                    3,1.82f,18,9,-.04f);
        }
        if(rope.ToGo<3)
        {
            TideFX.Flash(p,54,Ember,2-rope.ToGo,.74f);
            TideFX.Spray(key,p,axis*4,Sigil.Foam,Wake,19,6,21,15,.12f);
        }
        if(rope.Reverse)
        {
            // Wake one vertebra at a time as control passes to the tail.
            float lead=Links*Unit(rope.UnitAge*1.12f);
            for(int k=1;k<Links;k++)
            {
                float shine=Unit(1-Abs(lead-k)/4);
                if(shine==0)continue;
                var pin=rope.Pin[k]-camera;
                TideFX.Stamp(Sigil.SoftGlow,pin,new(63,45),rope.Tangent(k).ToRotation(),Wake,shine);
            }
        }
    }

    static void Haul(WhaleCable rope,Vector2 camera)
    {
        var axis=rope.Exit;
        var side=Across(axis);
        var mouth=rope.Mouth-camera;
        float time=rope.Frame/60f;
        float push=rope.Move==Beat.Haul?1:EaseInCubic(1-rope.ToGo/46f);
        // Both fins mark the actual crossing width. Foam flows out through
        // the opening, away from the body. No projected collision ring.
        for(int hand=-1;hand<=1;hand+=2)
        {
            float wave=Sin(time*7+hand*.62f);
            var bank=side*hand;
            var p=mouth+bank*(rope.Radius-49);
            float a=axis.ToRotation()+hand*(.68f+.11f*wave);
            TideFX.Stamp(Sigil.SmokePuff,p,new(85,54),a,Wake,.76f,time*.22f);
            TideFX.Infuse(Sigil.WhaleSleeve,p,new(61+7*push,44),a,Wake,.98f,rope.Frame,
                flipX:hand<0,motion:Current.Vein);
            TideFX.Stamp(Sigil.SharpSpark,p+axis*17,new(23,11),a,Wake,.84f);
            if(Glass.Quiet)continue;
            for(int i=0;i<3;i++)
            {
                float f=(time*1.65f+i/3f)%1;
                var q=p+axis*(142*f-52)+bank*(12*Sin(f*PI)+4*wave);
                TideFX.Stamp(Sigil.Foam,q,new(27,16),axis.ToRotation(),Wake,
                    (.58f+.3f*push)*Sin(f*PI),f,f*.51f);
            }
            if(rope.Frame%3==0)
            {
                int key=0xb1212^rope.Frame*21+hand;
                TideFX.Spray(key,p,axis*(7+5*push),Sigil.Foam,Wake,6,3,24,18,.05f);
                TideFX.Spray(key+74,p,axis*8,Sigil.SoftGlow,Wake,8,3.5f,18,6);
            }
        }
    }

    internal static void Knot(WhaleCable rope,Vector2 camera,float loss)
    {
        int j=rope.Tie;
        var p=rope.Pin[j]-camera;
        if(!TideFX.InRange(p,180))return;
        float t=rope.Frame/60f;
        var axis=rope.Tangent(j);
        float angle=axis.ToRotation();
        float strain=Sin(t*4.2f+loss*5);
        // Dark separation and one closed gold knot. Each strand retracts
        // from the centre as hits break the binding.
        TideFX.Stamp(Sigil.SmokePuff,p,new(108,101),angle,Gold,.86f,t*.17f);
        TideFX.Stamp(Sigil.SoftGlow,p,new(99,86),angle,Gold,.62f+.24f*loss);
        TideFX.Branch(BranchLaw.Clasp,Sigil.WhaleKnot,p,new(79+6*strain,73-9*loss),
            angle-.17f*strain,Gold,.99f,t*.21f,.23f*loss,load:.46f+.54f*loss);
        for(int hand=-1;hand<=1;hand+=2)
        {
            var end=p+axis*(hand*(35+13*loss));
            TideFX.Stamp(Sigil.SharpSpark,end,new(22,9),angle,Gold,.77f,t*.26f);
            if(!Glass.Quiet && loss>.08f && rope.Frame%6==0)
                TideFX.Spray(rope.Frame*79+hand,end,axis*(hand*2),Sigil.Shard,Gold,2,2,16,6,.12f);
        }
        if(loss>.15f)
            TideFX.Stamp(Sigil.Fissure,p,new(55,49),angle+.52f,Ember,.28f+.63f*loss,t*.19f);
    }

    internal static void Waterline(WhaleCable rope,Vector2 camera)
    {
        // The red tide runs only on live scales. Keep gaps between the barbs
        // so bends and the open mouth cannot look like a tripwire.
        float t=rope.Frame/60f;
        for(int k=1;k<=Links;k++)
        {
            if(!rope.Dangerous(k) || rope.Lit(k))continue;
            var p=rope.Pin[k]-camera;
            if(!TideFX.InRange(p,70))continue;
            var v=rope.Tangent(k);
            var n=Across(v);
            float flow=.5f+.5f*Cos(t*8-k*.43f);
            float angle=v.ToRotation();
            TideFX.Stamp(Sigil.SoftGlow,p,new(54,42),angle,Ember,.42f+.19f*flow);
            for(int hand=-1;hand<=1;hand+=2)
            {
                var edge=p+n*(hand*(21-5*k/(float)Links));
                TideFX.Stamp(Sigil.WhaleShed,edge,new(36,14+7*flow),angle-hand*.25f,
                    Ember,.63f+.29f*flow,t*.49f);
            }
        }
        if(Glass.Quiet)return;
        if(rope.Still)
        {
            // Pressure vents from the back of the tightening coil. Keep the
            // mouth clear and let the travelling foam die away behind it.
            if(rope.Move==Beat.Haul && rope.Frame%2==0)
                for(int j=12;j<Links-11;j+=5)
                {
                    var outer=Towards(rope.Pin[j]-rope.Mouth,-rope.Exit);
                    var p=rope.Pin[j]+outer*24-camera;
                    TideFX.Spray(rope.Frame*137+j,p,outer*5,Sigil.Foam,Wake,5,3,26,21,.06f);
                }
            return;
        }
        if(!rope.Dangerous(0))return;
        var axis=rope.Turn;
        var jaw=rope.Head-camera;
        TideFX.Stamp(Sigil.SoftGlow,jaw+axis*17,new(98,66),axis.ToRotation(),Ember,.81f);
        var previous=rope.Tangent(3);
        float lean=Vector2.Dot(Across(axis),previous);
        float surge=rope.Move==Beat.Wind?.67f:rope.Move==Beat.Bite && rope.ToGo<=29?1.26f:1;
        for(int hand=-1;hand<=1;hand+=2)
        {
            var side=Across(axis)*hand;
            float pressure=surge*(1+hand*lean*.49f);
            var shoulder=jaw-axis*51+side*(42+4*Sin(t*14+hand));
            var jet=previous*3+side*(7.2f*pressure);
            int key=unchecked(rope.Frame*71+hand*17);
            TideFX.Infuse(Sigil.Spindrift,shoulder,new(135,68*pressure),axis.ToRotation()+hand*.38f,
                Wake,.72f,rope.Frame+hand*11,flipX:hand<0,motion:Current.Breaker);
            // Detached spray keeps its launch velocity in world space. Big
            // drops fall back quickly, fine mist hangs over the old course.
            TideFX.Spray(key,shoulder,jet,Sigil.Foam,Wake,5,5.3f,22,16,.20f);
            TideFX.Spray(key+1,shoulder,jet*1.5f,Sigil.SoftGlow,Wake,8,7.5f,31,12,.19f);
            if(rope.Frame%3!=0)continue;
            TideFX.Spray(key+2,shoulder,jet*.68f,Sigil.Spindrift,Wake,2,4.3f,23,37,.12f);
            TideFX.Spray(key+3,shoulder,jet*.46f,Sigil.SoftGlow,Wake,3,2.8f,38,16,-.054f);
            TideFX.Spray(key+4,shoulder,jet*.91f,Sigil.Shard,Wake,3,5.2f,18,8,.09f);
        }
    }
}
