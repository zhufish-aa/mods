using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using static System.MathF;
using static Aftertides.VFXEasing;
using static Aftertides.TideFX;

namespace Aftertides;

internal enum Fauna:byte { Glider, Mantis, Snail, Dart, Polyp, Cantor, Note }
internal readonly record struct EstuaryHit(Vector2 World,Vector2 Direction,Fauna Who,int Owner,float Weight,uint Frame);

// A renderer only. Geometry, spawn decisions and collision live in the
// species themselves; their flight functions are also the telegraph paths.
public sealed class EstuaryLight : ModSystem
{
    static readonly EstuaryHit[] marks=new EstuaryHit[28];
    static int cursor;
    internal static Spectrum Palette(Fauna f)=>f switch {
        Fauna.Glider=>new(new(52,33,50),new(255,153,83),new(255,246,196)),
        Fauna.Mantis=>new(new(57,23,46),new(248,75,85),new(255,244,169)),
        Fauna.Snail=>new(new(14,38,74),new(42,203,238),new(238,255,255)),
        Fauna.Dart=>new(new(27,33,81),new(119,117,255),new(243,255,255)),
        Fauna.Polyp=>new(new(30,34,69),new(70,230,206),new(255,249,209)),
        Fauna.Cantor=>new(new(41,22,52),new(205,90,193),new(255,242,206)),
        _=>new(new(49,17,54),new(255,75,157),new(255,252,232))
    };
    static readonly Spectrum Thread=new(new(18,47,58),new(47,204,189),new(237,255,244));
    static readonly Spectrum Gold=new(new(49,29,53),new(250,178,66),new(255,252,235));
    static readonly Spectrum Sail=new(new(49,18,67),new(255,99,60),new(255,246,193));
    static BranchLaw Tissue(Fauna f)=>f switch {
        Fauna.Glider=>BranchLaw.Pinion, Fauna.Mantis=>BranchLaw.Scythe,
        Fauna.Snail=>BranchLaw.Lung, Fauna.Dart=>BranchLaw.Spur,
        Fauna.Polyp=>BranchLaw.Petal,_=>BranchLaw.Voice
    };
    static void Spine(BranchLaw law,float effort,bool vertical,Sigil shape,Vector2 at,Vector2 extents,
        float turn,Spectrum color,float alpha,float age,float erosion=0,bool polar=false,bool flip=false)
        =>Branch(law,shape,at,extents,turn,color,alpha,age,erosion,polar,flip,effort,vertical);
    static Sigil Flake(Fauna f)=>f switch {
        Fauna.Glider=>Sigil.Feather,Fauna.Snail=>Sigil.Foam,Fauna.Polyp=>Sigil.Petal,
        Fauna.Cantor=>Sigil.Hoarfrost,Fauna.Dart=>Sigil.Crest,_=>Sigil.Shard
    };
    static Sigil Cut(Fauna f)=>f switch {
        Fauna.Glider=>Sigil.Feather,Fauna.Mantis=>Sigil.SlashArc,Fauna.Snail=>Sigil.Crest,
        Fauna.Dart=>Sigil.TideFish,Fauna.Polyp=>Sigil.Calyx,Fauna.Cantor=>Sigil.Fissure,_=>Sigil.Conch
    };
    internal static void Reset(){Array.Clear(marks);cursor=0;}
    // A verified hurt event reports an actor, not the point on the sprite.
    // Project its source to the actual player's boundary instead of hiding
    // the whole burst beneath the torso in the fore-to-back player pass.
    internal static void Wound(Player p,Vector2 from,Vector2 fallback,Fauna f,int owner)
    {
        if(Main.dedServ||p==null||!p.active)return;
        Vector2 n=(from-p.Center).SafeNormalize(fallback.SafeNormalize(-Vector2.UnitY));
        float reach=.5f/Max(Abs(n.X)/Max(1,p.width),Abs(n.Y)/Max(1,p.height));
        Hit(p.Center+n*(reach+2),n,f,owner,.86f);
    }
    internal static void Hit(Vector2 v,Vector2 direction,Fauna f,int owner,float size)
    {
        if(Main.gameMenu||Main.dedServ||!InRange(v-Main.screenPosition,94)||Atlas.Busy())return;
        uint now=Main.GameUpdateCount;
        for(int i=0;i<marks.Length;i++)
        {
            ref var old=ref marks[i];
            if(old.Weight<=0 || old.Owner!=owner || unchecked(now-old.Frame)>5)continue;
            if(old.Weight>=size)return;
            old=default;
        }
        marks[cursor]=new(v,direction.SafeNormalize(-Vector2.UnitY),f,owner,size,now);
        cursor=(cursor+1)%marks.Length;
    }
    public override void PostDrawTiles()
    {
        if(Main.dedServ||Main.gameMenu)return;
        Submit(Main.screenPosition);
    }
    internal static void Submit(Vector2 camera)
    {
        bool started=false;
        for(int i=0;i<marks.Length;i++)
        {
            ref var m=ref marks[i];
            if(m.Weight<=0)continue;
            if(!started){
                if(Atlas.Busy()){Reset();return;}
                started=true;
            }
            uint age=unchecked(Main.GameUpdateCount-m.Frame);
            if(age>=22){m=default;continue;}
            Bloom(m.World-camera,m.Direction,m.Who,0x446c0000+m.Owner,(int)age,m.Weight);
        }
    }
    // L1 dark anchor -> L2 asymmetric signature -> L3 0..2 white crest ->
    // L4 delayed cocked return wave -> L5 two physically distinct ejecta.
    static void Bloom(Vector2 at,Vector2 d,Fauna f,int key,int age,float size)
    {
        if((uint)age>=22||!InRange(at,120))return;
        var hue=Palette(f);
        float a=d.ToRotation(),flow=age*.043f;
        float open=EaseOutExpo(age/17f),back=EaseOutBack(age/21f);
        float leave=Unit((age-2)/20f);
        float fade=leave*leave*(3-2*leave),gain=Glass.Flash*(1-.82f*EaseInOutQuint(leave));
        bool light=f is Fauna.Snail or Fauna.Polyp;
        bool longStroke=f is Fauna.Dart or Fauna.Mantis;
        Vector2 sink=at+d*size*(longStroke?9:4)*open;
        Spine(Tissue(f),open,false,Sigil.SmokePuff,sink,new Vector2(62,43)*size*(.53f+.62f*open),a-.14f,hue,
            .75f*gain,flow,fade);
        Spine(Tissue(f),open,false,Cut(f),sink,new Vector2(longStroke?69:49,light?50:31)*size*(.41f+.69f*back),
            a+.48f*open,hue,.73f*gain,-flow,fade);
        if(age<=2)
        {
            Flash(at,49*size,hue,age,.94f);
            CustomParticleSystem.Ambient(key,at,2.2f*d,Flake(f),hue,9,3.1f,19,8*size,light?-.066f:.071f);
            if(!Glass.Quiet)CustomParticleSystem.Ambient(key^0x00010000,at,-.82f*d,Sigil.SharpSpark,
                light?Gold:hue,4,2.2f,11,6*size,-.028f);
        }
        if(age<2)return;
        float second=EaseOutExpo((age-2)/19f);
        float turn=light?-1:1;
        Spine(Tissue(f),1-second,true,Sigil.TornRing,at+d*open*4,new Vector2(79+11*open,43+19*second)*size*(.26f+.81f*second),
            a-.27f+turn*.63f*back,hue,.59f*gain,flow,fade,true);
        if(!Glass.Quiet)Spine(Tissue(f),back,false,longStroke?Sigil.SlashArc:Sigil.Crest,sink-d*7,
            new Vector2(69,39)*size*(.27f+.64f*back),a+1.2f-turn*second,hue,
            .44f*gain,-flow,fade,false,true);
    }
    static void Wake(Vector2 core,Vector2[] old,Vector2 halfSize,Vector2 cam,Fauna f,float width,float gain,float flow,int age=0)
    {
        Span<Vector2> points=stackalloc Vector2[15];
        int n=1;points[0]=core;
        for(int i=0;i<old.Length&&n<points.Length;i++)
        {
            Vector2 pos=old[i]+halfSize-cam;
            if(old[i]==Vector2.Zero||Vector2.DistanceSquared(pos,points[n-1])>40*40)break;
            if(Vector2.DistanceSquared(pos,points[n-1])<.08f)continue;
            points[n++]=pos;
        }
        if(n<2)return;
        Spectrum hue=Palette(f);
        float clearance=f switch {Fauna.Mantis=>16,Fauna.Dart=>21,Fauna.Polyp=>6,Fauna.Glider=>9,_=>0};
        if(clearance>0)n=WakeShoulder(points[..n],clearance,ref width,ref gain);
        if(n<2)return;
        float slack=Unit(age/9f);
        float ash=slack*slack*(3-2*slack);
        width*=1-.51f*ash;
        gain*=1-EaseInOutQuint(slack);
        Trail(points[..n],width,hue,.68f*gain,flow,ash);
        if(Glass.Quiet)return;
        bool water=f is Fauna.Snail or Fauna.Dart;
        if(water)
        {
            for(int i=1;i<n-1;i++)
            {
                Vector2 side=(points[i+1]-points[i-1]).SafeNormalize(Vector2.UnitY);
                float bend=Sin(MathF.PI*i/(n-1));
                points[i]+=new Vector2(-side.Y,side.X)*Sin(.59f*i+2.8f*flow)*width*(.29f*bend);
            }
        }
        Trail(points[..n],width*(water?.44f:.37f),water?Thread:hue,.56f*gain,-1.27f*flow,ash);
    }

    internal static void Body(EstuaryBody specimen,Vector2 camera)
    {
        var n=specimen.NPC;
        var f=specimen.Kind;Vector2 c=n.Center-camera;
        float t=(Main.GameUpdateCount%65536u+n.whoAmI*11)*.016f;
        int key=0x446a0000+n.whoAmI*64;
        if(!InRange(c,340))return;
        float opacity=specimen.Opacity;
        float gain=opacity*Glass.Flash;
        Vector2 half=new(n.width/2,n.height/2);
        var hue=Palette(f);
        var floor=c+Vector2.UnitY*(n.height*.55f);
        if(specimen is EstuaryGuest g)
        {
            Vector2 home=g.Home-camera;
            if(g.Band==2)floor=home+Vector2.UnitY*16;
            Stamp(Sigil.SmokePuff,floor,new Vector2(g.Band==2?62:44,17),.02f,hue,
                .52f*opacity,t*.72f,.06f);
            if(g.State==1)
            {
                float charge=EaseInCubic(g.Age/(float)g.Invitation);
                Spine(Tissue(f),charge,true,Flake(f),c-new Vector2(g.Face*9,-3),new Vector2(29,34)*(1.54f-charge),
                    .47f-charge,hue,(.12f+.36f*charge)*gain,t);
            }
            if(g.State==2)
            {
                var source=g.Band==1?g.End-camera:home;
                Bloom(source,new Vector2(g.Face,g.Band==1?-1:.25f).SafeNormalize(Vector2.UnitX),
                    f,key+1,g.Age,.59f);
            }
            if(g.State==3)
            {
                Vector2 tip=g switch {
                    SpindleGlider glider=>glider.Serve-camera,
                    Airlung air=>air.Bubble-camera,
                    _=>g.End-camera
                };
                Bloom(tip,new Vector2(g.Face,-.61f).SafeNormalize(-Vector2.UnitY),f,key+2,g.Age,.73f);
            }
            if(g.State==4)Bloom(g.Delivered-camera,-Vector2.UnitY,f,key+3,g.Age,.96f);
            if(g.Flying && n.velocity.LengthSquared()>.16f)
                Wake(c,n.oldPos,half,camera,f,g.Band==1?12:9,gain,t);
            if(g.Band==0)
            {
                var tail=c-new Vector2(14*g.Face,5);
                Spine(BranchLaw.Pinion,g.Breath,false,Sigil.Feather,tail,new Vector2(21,13),g.Face*.43f,hue,(.24f+.13f*g.Breath)*gain,
                    t,.13f,false,g.Face==1);
                if(g.State==2 && g.Age%12<2)
                    CustomParticleSystem.Ambient(key+7,tail,-n.velocity*.43f,Sigil.Feather,hue,2,1.23f,17,6,.05f);
                if(g is SpindleGlider wind && g.State is 2 or 3)
                {
                    Vector2 tuft=wind.Tuft-camera;
                    Vector2 down=wind.Return-camera;
                    float bank=wind.Return.X<wind.Serve.X?-1:1;
                    float lifted=EaseInCubic(g.Breath);
                    Spine(BranchLaw.Silk,lifted,false,Sigil.Feather,tuft,new Vector2(39,27),bank*(.21f+.16f*Sin(t*7)),
                        Gold,(.3f+.29f*lifted)*gain,t,.13f,false,bank>0);
                    Stamp(Sigil.SmokePuff,g.End-camera+new Vector2(0,17),new Vector2(59,22),.11f*bank,
                        Thread,.52f*gain,t,.08f);
                    Spine(BranchLaw.Silk,g.State==3?1:.47f,false,Sigil.Crest,g.End-camera+new Vector2(0,14),new Vector2(56,21),-.16f*bank,
                        Gold,(g.State==3?.78f:.58f)*gain,t*1.26f,.08f,false,bank>0);
                    if(!Glass.Quiet && down.X!=home.X)
                    {
                        Span<Vector2> breeze=stackalloc Vector2[13];
                        for(int i=0;i<breeze.Length;i++)
                        {
                            float u=i/12f;
                            breeze[i]=Vector2.Lerp(down,wind.Serve-camera,u)
                                -Vector2.UnitY*(15+2.1f*Sin(u*7+t*3))*Sin(MathF.PI*u);
                        }
                        Trail(breeze,6.9f,hue,(g.State==2?.34f:.49f)*gain,-1.42f*t);
                    }
                }
            }
            else if(g.Band==1)
            {
                var throat=c+new Vector2(13*g.Face,6);
                float breathe=EaseInCubic(g.Breath);
                Stamp(Sigil.SoftGlow,throat,new Vector2(22,18)*(.8f+.48f*breathe),.11f,hue,
                    (.42f+.29f*breathe)*gain,t);
                if((int)n.localAI[1]%29<2)
                    CustomParticleSystem.Ambient(key+5,throat,new Vector2(0,-1.41f),Sigil.Foam,hue,3,1.2f,25,6,-.052f);
                if(g is Airlung snail && g.State is 2 or 3)
                {
                    var pearl=snail.Bubble-camera;
                    float open=EaseOutExpo(g.Beat/16f);
                    if(!snail.ShowFree)open*=.14f+.77f*(1-EaseOutExpo((g.Age+1)/23f));
                    float outflow=EaseInOutQuint((g.Beat-84)/12f);
                    Spine(BranchLaw.Lung,breathe,true,Sigil.SmokePuff,pearl+new Vector2(2,0),new Vector2(38,38),-.12f,
                        hue,.57f*gain*open,t,outflow);
                    Spine(BranchLaw.Lung,breathe,true,Sigil.Crest,pearl+new Vector2(0,9),new Vector2(41,29),.17f*Sin(2.3f*t),
                        Thread,(.53f+.18f*breathe)*gain*open,-t,outflow);
                    if(snail.ShowFree&&g.Beat is >4 and <87 && g.Beat%13==5)
                        CustomParticleSystem.Ambient(key+12,pearl+new Vector2(0,11),new Vector2(0,-1.15f),Sigil.Foam,
                            Thread,3,.97f,18,6,-.057f);
                    foreach(byte slot in snail.Marked)
                    {
                        var p=Main.player[slot];if(!EstuaryMap.Awake(p))continue;
                        var pocket=snail.AirPocket(p)-camera;
                        Spine(BranchLaw.Lung,breathe,true,Sigil.Foam,pocket,new Vector2(31,26),-.18f,Gold,.71f*gain,t,.13f);
                        if(!Glass.Quiet && g.Beat%13==3)
                            CustomParticleSystem.Ambient(key+13,pocket,new(.34f,-1.37f),Sigil.Foam,Thread,2,1.18f,24,5,-.067f);
                    }
                }
                if(g.State==3)
                {
                    var surface=home-new Vector2(0,8);
                    Spine(BranchLaw.Fin,breathe,false,Sigil.Crest,surface,new Vector2(64,19),.14f*Sin(t),hue,.38f*gain,t,.22f);
                    if(!Glass.Quiet)Spine(BranchLaw.Fin,breathe,false,Sigil.Foam,surface-new Vector2(6,2),new Vector2(33,12),
                        -.19f,hue,.34f*gain,-1.18f*t,.13f);
                }
            }
            else
            {
                Vector2 orb=home-new Vector2(0,g.Open?12:22);
                Stamp(Sigil.SoftGlow,orb,new Vector2(32,31)*(.84f+.28f*g.Breath),-.11f,
                    Gold,.55f*gain,t);
                if(g.Open)
                {
                    float swell=EaseOutExpo(g.State==1?g.Age/20f:1);
                    float size=g.Ward*(.51f+.49f*swell);
                    // The sanctuary is centred on the living anemone, not
                    // on the fry. Two etched shoulders leave sightlines clear.
                    Spine(BranchLaw.Voice,swell,true,Sigil.RuneCircle,home,new Vector2(size*2.04f,size*1.98f),.32f*t,
                        hue,.25f*gain,t*.23f,.17f,true);
                    Spine(BranchLaw.Voice,swell,true,Sigil.TornRing,home,new Vector2(size*1.96f,size*2.05f),-.41f*t,
                        hue,.19f*gain,t,.23f,true);
                    if(DeepReef.Chorus)
                    {
                        Spine(BranchLaw.Petal,g.Breath,true,Sigil.Calyx,orb,new Vector2(71,82),.23f*Sin(t*1.7f),
                            Gold,.36f*gain,t,.12f);
                        if((int)n.localAI[1]%11<2)
                            CustomParticleSystem.Ambient(key+6,orb,new(0,-1.8f),Sigil.Petal,Gold,2,1.43f,29,8,-.047f);
                    }
                    if(g is LamplitPolyp arriving && g.State==2)
                    {
                        // The amber listening window can sit on a warm,
                        // brightly lit whale rib. Lay ink under it BEFORE
                        // the first petal opens. It is not a new cue.
                        float landing=EaseInCubic(1-Vector2.Distance(g.End,n.Center)/34f);
                        if(landing>0)
                        {
                            Vector2 well=arriving.Fry.At-camera;
                            Spine(BranchLaw.Voice,g.Breath,true,Sigil.SmokePuff,well-new Vector2(4,0),
                                new Vector2(86,75),-.71f,Thread,.95f*opacity*landing,-t*.56f);
                            Spine(BranchLaw.Voice,1-g.Breath,false,Sigil.SmokePuff,well+new Vector2(9,-5),
                                new Vector2(74,72),.52f,hue,.72f*opacity*landing,t*.41f);
                        }
                    }
                    if(g is LamplitPolyp lamp && lamp.Listening)
                    {
                        int tone=lamp.Audible;
                        bool ready=lamp.InTune;
                        Spectrum note=ready?Gold:tone>LamplitPolyp.LastNote?Sail:hue;
                        float opening=EaseInCubic(tone/(float)LamplitPolyp.Yellow);
                        float singing=EaseOutExpo((tone-LamplitPolyp.Yellow)/11f);
                        var bud=lamp.Fry.At-camera-new Vector2(0,2);
                        float gather=EaseOutExpo((lamp.ListeningTicks+1)/24f);
                        float folded=1.42f-.64f*opening+.77f*singing;
                        Spine(BranchLaw.Petal,opening,true,Sigil.SmokePuff,bud,new Vector2(68,56)*(.87f+.27f*opening),.16f,
                            note,.91f*gain*gather,t,.05f);
                        Spine(BranchLaw.Petal,opening,true,Sigil.Calyx,bud,new Vector2(49,47)*(folded*(.39f+.61f*gather)),
                            .24f*Sin(2.2f*t),note,(.47f+.31f*opening)*gain*gather,t,.11f);
                        if(ready)
                        {
                            if(tone<=LamplitPolyp.Yellow+2)
                                Flash(bud,34,Gold,tone-LamplitPolyp.Yellow,.81f);
                            if(tone%8==0)CustomParticleSystem.Ambient(key+17,bud,new(.55f*g.Face,-1.19f),Sigil.Petal,
                                Gold,3,1.46f,22,7,-.06f);
                            if(!Glass.Quiet)Spine(BranchLaw.Petal,singing,true,Sigil.Petal,bud+new Vector2(0,-14),new Vector2(42,36),
                                -.66f*Sin(2*t),Gold,.49f*gain,-t,.18f);
                        }
                    }
                    if(g.State==3&&g.Age<10)
                    {
                        float tail=Unit((g.Age+1)/11f);
                        float erode=tail*tail*(3-2*tail);
                        var end=g.End-camera-Vector2.UnitY*4;
                        Spine(BranchLaw.Petal,1-erode,true,Sigil.Calyx,end,new Vector2(62,57)*(1-.34f*erode),
                            .24f*Sin(2.2f*t)+.34f*erode,Gold,.48f*gain*(1-erode),t,erode);
                    }
                    if(g.Flying)Spine(BranchLaw.Petal,g.Breath,true,Sigil.Ghostlight,c+new Vector2(6*g.Face,-6),
                        new Vector2(21,27),-.14f,Gold,.52f*gain,-t);
                }
            }
            return;
        }
        var pred=(EstuaryHunter)specimen;
        var body=pred.NPC;
        int state=pred.State,age=pred.Age;
        float wave=state==1?EaseInCubic(age/(float)Math.Max(1,pred.Span)):0;
        Stamp(Sigil.SmokePuff,floor,new Vector2(58,23),-.11f,hue,.49f*opacity,t,.15f);
        if(pred is HookMantis mantis && mantis.Focus!=default && state!=3)
        {
            var anchor=mantis.Focus-camera;
            Spine(BranchLaw.Flint,wave,false,Sigil.Fissure,anchor,new Vector2(35,22),-.12f,Thread,(.42f+.33f*wave)*gain,t);
            Span<Vector2> silk=stackalloc Vector2[11];
            var leg=c+new Vector2(-6*pred.Face,state==0?-17:-8);
            for(int i=0;i<silk.Length;i++)
            {
                float u=i/10f;
                silk[i]=Vector2.Lerp(anchor,leg,u)+Vector2.UnitX*
                    (2.74f+1.5f*Sin(t*4+u*5))*Sin(u*3.141593f)*(1-wave);
            }
            Trail(silk,5+3.8f*wave,Thread,.71f*gain,t);
            if(state==2 && age is >=1 and <=5)
                Spine(BranchLaw.Scythe,EaseOutExpo(age*.17f),false,Sigil.SlashArc,c+Vector2.UnitX*pred.Face*17,new Vector2(69,46),
                    pred.Face*.76f,hue,.61f*gain,t,.11f,false,pred.Face==1);
        }
        else if(pred is HushDart)
        {
            Spine(BranchLaw.Fin,wave,false,Sigil.Crest,c+new Vector2(-4*pred.Face,state==2?-6:-14),new Vector2(26,19),
                .43f*pred.Face,Sail,(.24f+.38f*wave)*gain,t);
        }
        else if(pred is RibCantor cantor)
        {
            Vector2 mouth=cantor.Jaw-camera;
            Spine(BranchLaw.Voice,wave,true,Sigil.Conch,mouth-pred.Face*Vector2.UnitX*16,new Vector2(25+wave*10,28),
                -.12f*pred.Face,hue,(.28f+.34f*wave)*gain,-t,.21f,false,pred.Face==1);
            if(state==2 && cantor.Replies)
            {
                if(age<16)Forecast(pred,camera,t,key+11,-1,age,16);
                else Bloom(pred.Origin-camera,pred.Axis,f,key+9,age-16,.73f);
            }
        }
        if(pred.Unwinding)
            Wake(c,body.oldPos,half,camera,f,17,gain,t*2.4f,age+1);
        else if(state==3&&f==Fauna.Dart&&pred.Span==33&&age<13)
        {
            // Quiet water undoes a held strike. The fin rolls back into
            // the unlit eddy; there must be no false release or white core.
            float undo=EaseOutExpo((age+1)/19f);
            float grain=Unit(age/13f);
            var eddy=c-pred.Axis*9*undo;
            Spine(BranchLaw.Fin,1-undo,false,Sigil.Crest,eddy,new Vector2(22+21*undo,13+16*undo),
                pred.Face*(.23f-.97f*undo),Thread,.51f*gain*(1-grain*grain),-t,grain*grain);
            if(age<2)CustomParticleSystem.Ambient(key+26,eddy,-pred.Axis*1.2f,Sigil.Foam,Thread,4,1.45f,14,6,-.032f);
        }
        // A body has one final held tick at phase 2 / age 0. Cantor
        // instead creates a live projectile on that very transition.
        int first=pred.Band==2?0:1;
        if(state==1)Forecast(pred,camera,t,key+15,1,age,pred.Span+first);
        if(state==2&&age<first)Forecast(pred,camera,t,key+15,1,1,2);
        if(state==2&&age>=first)
        {
            Vector2 fire=f==Fauna.Mantis?(pred.Axis-pred.Origin).SafeNormalize(Vector2.UnitY):pred.Axis;
            Bloom(pred.Origin-camera,fire,f,key+18,age-first,.9f);
            if(f!=Fauna.Cantor)
            {
                Wake(c,body.oldPos,half,camera,f,17,gain,t*2.4f);
                if(age%6<2)CustomParticleSystem.Ambient(key+23,c,-body.velocity*.32f,Flake(f),hue,3,1.85f,14,6,.032f);
            }
        }
    }

    static void Forecast(EstuaryHunter pred,Vector2 cam,float t,int key,int voice,int age,int duration)
    {
        if(duration<2||age>=duration)return;
        float charge=EaseInCubic(age/(float)duration);
        float flow=t*1.46f;
        var f=pred.Kind;var hue=Palette(f);
        Vector2 root=pred.Origin-cam;
        Span<Vector2> path=stackalloc Vector2[79];
        int last=0;path[0]=root;
        switch(pred)
        {
            case HookMantis m:
                last=m.Unblocked();
                for(int i=1;i<=last;i++)path[i]=m.SwingAt(i)-cam;
                break;
            case HushDart d:
                last=d.Lane();
                for(int i=1;i<=last;i++)path[i]=d.RushAt(i)-cam;
                break;
            case RibCantor:
                if(!EstuaryMap.Clear(pred.Origin,14,14))return;
                for(int i=1;i<=RibEcho.Song;i++)
                {
                    var next=pred.Origin+RibEcho.At(pred.Axis,voice,i);
                    if(!EstuaryMap.Clear(next,14,14)||RibEcho.Shielded(next)||DeepReef.ZoneAt(next)!=2)break;
                    path[i]=next-cam;last=i;
                }
                break;
        }
        float gain=.69f+.31f*Glass.Flash;
        float width=f==Fauna.Mantis?25:f==Fauna.Dart?20:14;
        Vector2 heading=last>0?(path[1]-path[0]).SafeNormalize(Vector2.UnitY):Vector2.UnitY;
        if(last>1)
        {
            Trail(path[..(last+1)],width*(1.13f-.4f*charge),hue,(.39f+.35f*charge)*gain,flow);
            if(!Glass.Quiet)
            {
                Span<Vector2> companion=stackalloc Vector2[79];
                companion[0]=path[0];companion[last]=path[last];
                for(int i=1;i<last;i++)
                {
                    float u=i/(float)last;
                    Vector2 d=(path[i+1]-path[i-1]).SafeNormalize(heading);
                    float pulse=f switch {
                        Fauna.Mantis=>.26f*(1-charge)*Sin(3.14f*u-(age*.147f)),
                        Fauna.Dart=>.19f*(1-2*EaseInOutQuint(u))*Cos(age*.18f),
                        _=>.28f*Sin(3*PI*u)*Cos(age*.19f)*voice
                    };
                    companion[i]=path[i]+new Vector2(-d.Y,d.X)*(pulse*width*Sin(u*PI));
                }
                Trail(companion[..(last+1)],width*(.35f-.13f*charge),f==Fauna.Dart?Sail:hue,
                    (.28f+.32f*charge)*gain,-flow*.78f);
            }
            Spine(Tissue(f),charge,false,f==Fauna.Cantor?Sigil.Conch:Sigil.Crest,path[last],new Vector2(width*1.34f,width*.81f),
                (path[last]-path[last-1]).ToRotation(),hue,(.38f+.36f*charge)*gain,flow,.12f);
        }
        Spine(Tissue(f),charge,false,Cut(f),root,new Vector2(53,36)*(1.07f-.5f*charge),heading.ToRotation()+.5f*charge,
            hue,(.21f+.47f*charge)*gain,flow,.12f);
        if(age>=duration-2)
        {
            Flash(root,33,hue,age-(duration-2),.71f);
            CustomParticleSystem.Ambient(key,root,-heading,Flake(f),hue,4,2.13f,15,6,.032f);
        }
    }

    internal static void Echo(RibEcho note,Vector2 camera)
    {
        var p=note.Projectile;
        Vector2 c=p.Center-camera;
        float t=note.Age*.053f;
        var hue=Palette(Fauna.Note);
        float gain=.68f+.32f*Glass.Flash;
        var dissolve=EaseInOutQuint((note.Age-(RibEcho.Song-9))/9f);
        Wake(c,p.oldPos,new Vector2(p.width/2,p.height/2),camera,Fauna.Note,14,gain*(1-dissolve),t);
        Spine(BranchLaw.Voice,1-dissolve,false,Sigil.Conch,c,new Vector2(32,25),p.rotation+.33f*Sin(t*3),hue,.54f*gain,t,dissolve);
        Spine(BranchLaw.Spur,1-dissolve,false,Sigil.SharpSpark,c,new Vector2(22,8),p.rotation,hue,.83f*gain,-t,dissolve);
        if(note.Age%8==2)
            CustomParticleSystem.Ambient(0x446b0000+p.whoAmI,c,-p.velocity*.22f,Sigil.Shard,hue,2,1.07f,13,5,.04f);
    }
}
