using System;
using Microsoft.Xna.Framework;
using static System.MathF;
using static Aftertides.BreakwaterDyes;
using static Aftertides.VFXEasing;

namespace Aftertides;

internal static class ImpactInk
{
    internal static Spectrum Dye(Backwash source,int coat=0)=>source switch
    {
        Backwash.Keeper=>Coat(coat),Backwash.Rare=>Gilt,
        Backwash.Dart or Backwash.Ball=>Iron,Backwash.Thorn or Backwash.Boulder=>Stone,
        Backwash.Jet or Backwash.Lava=>Melt,_=>Brine
    };

    static void Fragments(Bruise b,Vector2 p,int key,Spectrum s)
    {
        float q=b.Size;
        var direction=b.Out;
        switch(b.Source){
            case Backwash.Keeper:
                CustomParticleSystem.Ambient(key,p,direction*q*(b.Fatal?1:2),Cut(b.Coat),s,b.Fatal?14:5,
                    q*(b.Fatal?5:3),b.Fatal?26:15,11*q,b.Coat==1?-.038f:.075f);
                CustomParticleSystem.Ambient(key+1,p,-direction*.53f,Sigil.SharpSpark,b.Coat==3?Lure:s,b.Fatal?8:3,4*q,11,6*q,.049f);
                break;
            case Backwash.Common:
                CustomParticleSystem.Ambient(key,p,direction*1.74f,Sigil.Foam,s,6,2.4f,12,8*q,.094f);
                break;
            case Backwash.Rare:
                CustomParticleSystem.Ambient(key,p,direction*2.16f,Sigil.Shard,s,7,3.7f,17,8*q,.12f);
                CustomParticleSystem.Ambient(key+1,p,direction*1.21f,Sigil.SharpSpark,Hook,4,3.2f,13,6*q);
                break;
            case Backwash.Lava:
            case Backwash.Jet:
                CustomParticleSystem.Ambient(key,p,new(0,-3.1f),Sigil.Foam,s,9,2.8f,16,9*q,.127f);
                CustomParticleSystem.Ambient(key+1,p,new(0,-2.37f),Sigil.SharpSpark,Gilt,5,3.5f,14,5*q,-.046f);
                break;
            case Backwash.Thorn:
            case Backwash.Boulder:
                CustomParticleSystem.Ambient(key,p,direction*1.14f-new Vector2(0,1.74f),Sigil.Shard,s,8,3.5f,17,9*q,.19f);
                CustomParticleSystem.Ambient(key+1,p,new(0,-.81f),Sigil.SmokePuff,s,4,1.89f,14,15*q,.01f);
                break;
            default:
                CustomParticleSystem.Ambient(key,p,direction*2.04f,Sigil.SharpSpark,s,8,3.69f,13,6*q,.06f);
                CustomParticleSystem.Ambient(key+1,p,direction*1.2f,Sigil.Shard,Brine,3,3.24f,15,7*q,.14f);
                break;
        }
    }

    // Broken shell, shedding feathers, a sinking glass hook or an angler's
    // last light. Only the first three frames share an overexposed impact.
    static void Shed(Bruise b,Vector2 at,int age,int key,Spectrum dye)
    {
        float q=b.Size,t=age*.052f;
        float open=EaseOutExpo((age+1)/16f);
        float loose=Unit((age-3)/20f),drift=EaseOutExpo(loose);
        float wear=Unit((age-1)/23f);
        wear=wear*wear*(3-2*wear);
        float ember=1-EaseInOutQuint((age-7)/17f);
        Vector2 axis=b.Out,down=Vector2.UnitY;
        float side=axis.X>=0?1:-1;
        switch(b.Coat){
            case 0:
                // The shell shears on a broad diagonal. The loose plate
                // rolls down and away before the pale underlayer goes out.
                Joint(BranchLaw.Flint,open,true,Sigil.Fissure,at,(18+23*open)*q,(19+58*open)*q,
                    -.61f*side,dye,.75f*ember,-t,wear);
                if(age>=4)
                {
                    Vector2 flake=at+axis*(21*drift)+down*(23*loose*loose);
                    Joint(BranchLaw.Clasp,drift,true,Sigil.Shard,flake,(11+6*open)*q,37*q,
                        side*(.6f-2.34f*loose),Hook,.68f*ember,t,.74f*wear);
                }
                break;
            case 1:
                // An offset upstroke outlives the rest of the plumage.
                Joint(BranchLaw.Pinion,open,true,Sigil.Feather,at-axis*11*open-down*5*open,
                    (9+23*open)*q,(24+32*open)*q,side*(.22f+open*.81f),Wing,.78f*ember,t,wear);
                if(age>=4)
                {
                    Vector2 plume=at+axis*(17*drift+5*Sin(t*6))-down*(26*drift-12*loose*loose);
                    Joint(BranchLaw.Pinion,loose,true,Sigil.Feather,plume,18*q,41*q,
                        side*(.86f-.54f*Sin(t*5.2f)),Brine,.79f*ember,-t*.57f,.71f*wear,false,side<0);
                }
                break;
            case 2:
            case 4:
                // The lit skirt folds back toward its own crown; fragments
                // continue to fall even after the soft tissue has collapsed.
                Joint(BranchLaw.Bell,open,true,Sigil.Calyx,at-down*9*open,
                    (18+36*open-16*drift)*q,(16+23*open)*q,.15f*side,
                    Bell,.81f*ember,-t,wear,true);
                if(age>=4)
                    Joint(BranchLaw.Flint,1-loose,true,Sigil.Shard,at+down*(11*drift+23*loose*loose)-axis*8,
                        17*q,(19+16*drift)*q,side*(.32f-.72f*loose),Hook,.84f*ember,t,.69f*wear);
                break;
            default:
                Joint(BranchLaw.Fin,open,false,Sigil.Crest,at-axis*14*open,
                    (19+43*open)*q,(15+12*open)*q,side*.32f,Fin,.72f*ember,t,wear,false,side>0);
                if(age>=4)
                {
                    Vector2 bulb=at+axis*(26*drift)-down*(10*Sin(loose*PI));
                    Joint(BranchLaw.Jaw,loose,true,Sigil.Ghostlight,bulb,21*q,32*q,
                        side*(.79f-1.6f*loose),Lure,.84f*ember,-t,.64f*wear);
                }
                break;
        }
        if(age is >=4 and <7)CustomParticleSystem.Ambient(key+2,at,Vector2.Zero,Sigil.SmokePuff,dye,5,1.81f,18,20,.03f);
    }

    internal static void Show(Bruise b,Vector2 p,int age,int key)
    {
        Spectrum s=Dye(b.Source,b.Coat);
        BranchLaw motion=b.Source switch {
            Backwash.Keeper=>Tissue(b.Coat),
            Backwash.Common=>BranchLaw.Scythe,
            Backwash.Rare or Backwash.Ball=>BranchLaw.Ratchet,
            Backwash.Thorn or Backwash.Boulder=>BranchLaw.Flint,
            Backwash.Lava or Backwash.Jet=>BranchLaw.Cinder,
            _=>BranchLaw.Spur
        };
        float q=b.Size,flow=age*.067f;
        float lift=EaseOutExpo((age+1)/10f);
        float phase=Unit(age/(float)b.Life);
        float fade=phase*phase*(3-2*phase),power=1-EaseInOutQuint(phase);
        Vector2 d=b.Out,tangent=Normal(d);
        float a=Angle(d);
        bool lava=b.Source is Backwash.Lava or Backwash.Jet;
        bool heavy=b.Fatal||b.Source is Backwash.Boulder or Backwash.Rare;
        Vector2 mark=p+d*(q*lift*(b.Victim?6:3));
        float sweep=(.23f-.55f*lift)*(b.Coat==4?-1:1);
        if(lava){mark=p-new Vector2(0,lift*6*q);a=-1.570796f;}
        Joint(motion,lift,false,Sigil.SmokePuff,mark,(28+30*lift)*q,(23+24*lift)*q,a+sweep,s,.71f*power,flow*.43f,fade);

        float size=q*(15+(heavy?44:26)*lift);
        switch(b.Source){
            case Backwash.Keeper:
                Joint(motion,lift,false,Cut(b.Coat),mark,size,size*.84f,a+.83f+sweep,s,.78f*power,flow,fade);
                if(b.Fatal)Shed(b,mark,age,key,s);
                break;
            case Backwash.Common:
                Joint(motion,lift,true,Sigil.SlashArc,mark,size*.64f,size,a+sweep,s,.77f*power,flow,fade,true);
                break;
            case Backwash.Rare:
                Joint(motion,lift,true,Sigil.RuneCircle,mark+d*5*q,size*.66f,size,a+.33f*lift,s,.78f*power,-flow,fade,true);
                Joint(BranchLaw.Flint,power,true,Sigil.Shard,mark+tangent*8*q,size*.37f,size*.59f,a+.36f,Gilt,.8f*power,flow,fade);
                break;
            case Backwash.Thorn:
            case Backwash.Boulder:
                Joint(motion,lift,true,Sigil.Fissure,mark,size*.63f,size*1.4f,a+.28f-.23f*lift,s,.97f*power,flow,fade);
                break;
            case Backwash.Lava:
            case Backwash.Jet:
                Joint(motion,lift,true,Sigil.Crest,mark,size*.98f,size*1.24f,a+.66f*lift,s,.84f*power,flow,fade);
                Joint(BranchLaw.Cinder,power,true,Sigil.Foam,mark+new Vector2(-8,-8)*q,size*.53f,size*.88f,-.45f+.38f*lift,Gilt,.71f*power,-flow,fade);
                break;
            default:
                Joint(motion,lift,false,Sigil.SharpSpark,mark,size*1.14f,size*.39f,a,s,.86f*power,flow,fade);
                Joint(motion,power,true,Sigil.Fissure,mark,size*.62f,size*(b.Source==Backwash.Dart?.69f:1.13f),a+.78f*lift,Brine,.86f*power,-flow,fade);
                break;
        }

        if(age<3){
            TideFX.Flash(p,q*(heavy?70:47),s,age,b.Victim?.79f:.89f);
            Fragments(b,p,key,s);
        }
        if(age<2)return;
        float ring=EaseOutExpo((age-1)/(float)b.Life);
        float breadth=q*(12+(heavy?67:47)*ring);
        float spread=q*(11+(heavy?47:24)*ring);
        float twist=a-.26f+.57f*ring;
        Joint(motion,1-ring,true,Sigil.TornRing,p,spread,breadth,twist,s,.74f*power,flow*.53f,fade,true);
        Vector2 echo=p+d*(8*q*ring)+tangent*(6*q*ring);
        if(lava)echo=p-new Vector2(-6,9)*ring*q;
        var accent=b.Source switch {Backwash.Lava or Backwash.Jet=>Gilt,
            Backwash.Rare=>Hook,Backwash.Keeper when b.Coat==3=>Lure,_=>s};
        float residue=Unit((age-3f)/b.Life);
        var trailing=b.Fatal?Cut(b.Coat):heavy?Sigil.SlashArc:Sigil.Crest;
        Joint(motion,ring,false,trailing,echo,spread*.89f,breadth*.71f,
            a+2.62f-.61f*ring,accent,.56f*power,-flow*.84f,residue*residue*(3-2*residue),true);
    }
}
