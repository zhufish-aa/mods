using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using static System.MathF;
using Aftertides.Effects;

namespace Aftertides;

public sealed partial class LanternMoray
{
    float Recoil=>Move switch {
        Act.Fork=>Kick(72)+Kick(100)+Kick(128),
        Act.Guillotine=>Kick(66)+Kick(111),
        _=>0
    };
    float Kick(int t)=>Smooth((Age-t)/5f)*(1-Smooth((Age-t-6)/17f));
    internal static bool Flash(string key,Vector2 at,Vector2 line,float size){
        if(Main.dedServ||!EffectManager.CanRun)return false;
        var h=EffectManager.Play("Whalesong/"+key,at,EffectRenderLayer.FrontProjectiles,7,unchecked((int)Main.GameUpdateCount));
        if(Glass.Flash<1)h.SetColor(new Color(197,209,225,185));
        Vector3 scale=key=="Voltaic"?new Vector3(line.Length()/900f,size,1):new Vector3(size);
        return h.SetRotation(line.ToRotation()).SetScale(scale).IsAlive();
    }
    void Chord(Vector2 from,Vector2 towards,int delay,float reach=1060){
        Vector2 v=towards.SafeNormalize(Vector2.UnitX*Face);
        AbyssCast.Fire(NPC,from,v*reach,Shot.Arc,delay);
    }
    void Fan(Vector2 from,Vector2 direction,int count,float step,float speed,Shot type=Shot.Dart){
        var axis=direction.SafeNormalize(new Vector2(Face,0));
        for(int i=0;i<count;i++)
            AbyssCast.Fire(NPC,from,axis.RotatedBy(step*(i-(count-1)*.5f))*speed,type);
    }
    void Burst(Vector2 at,Vector2 axis,string sound,float scale=1){
        Flash("BreakerPulse",at,axis,scale);DeckSound.Play(sound,at,.79f);
    }
    void Cast(){
        int t=Age;
        Vector2 mouth=Mouth, forward=Heading;
        switch(Move){
            case Act.Arrive:
                if(t==4)DeckSound.Play("Sounder",NPC.Center,.86f);
                break;
            case Act.Hunt:
                // Two staggered throat volleys bracket a clear lane before the bite.
                if(t is 51 or 75){
                    Fan(mouth,anchor-mouth,6,.31f,9+t*.023f);
                    Foredeck.Play("Vent",mouth,forward,1.04f);
                    DeckSound.Play("Spout",mouth,.68f);
                }
                if(t==88)DeckSound.Play("Rake",mouth,.86f);
                break;
            case Act.Lunge:
                if(t==2)Foredeck.Play("Ram",mouth,forward,1.18f);
                if(t==duration/2){
                    Burst(mouth,forward,"Bite",1.04f);
                    if(Stage==2)for(int j=1;j<=3;j++)
                        AbyssCast.Fire(NPC,Spine(2*j),Vector2.Zero,Shot.Mine,15*j);
                }
                break;
            case Act.Broadside:
            case Act.Storm:
                // A travelling impulse. The projectiles emerge at physical
                // photophores on the moving animal, never along a screen edge.
                bool storm=Move==Act.Storm;
                int beat=storm?7:9;
                if(t==25)DeckSound.Play("Induction",NPC.Center,.85f);
                if(t>=54&&(t-54)%beat==0&&(t-54)/beat<=Joints){
                    int i=(t-54)/beat;
                    Vector2 from=Spine(i), axis=new(.18f*Face,(upper?1:-1));
                    if(storm){
                        Chord(from,new Vector2((i%2==0?.24f:-.24f)*Face,axis.Y),32,824);
                        if(i%3==0)DeckSound.Play("ArcCrack",from,.58f);
                    }else{
                        Fan(from,axis,3,.29f,8+i*.57f);
                        Foredeck.Play("Spindrift",from,axis,.85f);
                        DeckSound.Play("Dart",from,.41f);
                    }
                    if(i==Joints){
                        Burst(from,axis,"Shear",1.26f);
                        Fan(from,anchor-from,storm?11:7,.29f,13,Shot.Gold);
                    }
                }
                break;
            case Act.Brood:
                if(t is 44 or 79 or 113){
                    Fan(Lure,anchor-Lure,3,.83f,16,Shot.Mine);
                    DeckSound.Play("Valve",Lure,.72f);
                    Foredeck.Play("Gill",Lure,forward,1);
                }
                break;
            case Act.Roar:
                if(t==4)DeckSound.Play("Sounder",mouth,.88f);
                if(t==38){
                    Burst(mouth,forward,"ArcCrack",1.42f);
                    for(int i=0;i<18;i++)
                        AbyssCast.Fire(NPC,mouth,forward.RotatedBy(i*Tau/18)*9,Shot.Gold);
                }
                break;
            case Act.Fork:
                if(t is 39 or 67 or 95){
                    float slope=t==39?-.48f:t==67?.44f:0;
                    var axis=(anchor-mouth).RotatedBy(slope*Face);
                    mouth-=forward*13;
                    Chord(mouth,axis,33,1320);
                    if(t==95)foreach(int s in new[]{-1,1})Chord(mouth,axis.RotatedBy(.58*s),33,1320);
                    DeckSound.Play("Charge",mouth,.53f);
                }
                if(t is 72 or 100 or 128)DeckSound.Play("ArcCrack",mouth,.91f);
                if(t==146)Fan(mouth,anchor-mouth,9,.25f,13);
                break;
            case Act.Cascade:
                if(t==41)DeckSound.Play("Induction",Lure,.86f);
                // Each buoy drifts, stalls, then discharges upward in a pair.
                if(t>=50&&t<=110&&(t-50)%6==0){
                    int j=(t-50)/6;
                    var at=anchor+new Vector2((j-5)*119*Face,319);
                    AbyssCast.Fire(NPC,at,-Vector2.UnitY*4,Shot.Buoy);
                    if(j%3==0)DeckSound.Play("Depth",at,.66f);
                }
                break;
            case Act.Feast:
                if(t==38)DeckSound.Play("Sounder",Lure,.81f);
                if(t is 44 or 75 or 101)Foredeck.Play("Nacre",Lure,forward,1.27f);
                if(t==115){
                    for(int j=-2;j<=2;j++){
                        var source=anchor+new Vector2(j*192,-304);
                        // The last phase sweeps from the tail side to the jaw.
                        int delay=Stage==2?28+(2+j*Face)*5:35;
                        Chord(source,new Vector2(j%2==0?.37f:-.37f,1),delay,807);
                    }
                    DeckSound.Play("Induction",Lure,.91f);
                }
                if(Stage==2&&t is 143 or 153)DeckSound.Play("ArcCrack",Lure,.58f);
                if(t==(Stage==2?163:150)){
                    Burst(Lure,-Vector2.UnitY,"ArcCrack",1.32f);
                    Fan(mouth,anchor-mouth,9,.29f,11);
                }
                break;
            case Act.Dive:
                if(t==16)DeckSound.Play("Tension",mouth,.72f);
                if(t==39)Foredeck.Play("Ram",mouth,forward,1.26f);
                if(t>=44&&t<72&&t%4==0){
                    var v=new Vector2(-forward.Y,forward.X);
                    foreach(int s in new[]{-1,1})AbyssCast.Fire(NPC,NPC.Center,v*s*(9+(t%12)*.25f),Shot.Gold);
                }
                if(t==60)Burst(mouth,forward,"Bite");
                break;
            case Act.Guillotine:
                // Paired jaws close diagonally, then the other diagonal cuts.
                if(t is 29 or 74){
                    DeckSound.Play("Induction",mouth,.76f);
                    for(int s=-1;s<=1;s+=2){
                        var delta=new Vector2(519*s,319*s*(t==29?1:-1));
                        // Meeting tips stop short of one another. The next
                        // blow goes all the way through this temporary pocket.
                        Chord(anchor-delta,delta,37,t==29?535:1140);
                    }
                }
                if(t is 66 or 111)DeckSound.Play("ArcCrack",anchor,.92f);
                if(t==124){Burst(mouth,forward,"Bombard");Fan(mouth,anchor-mouth,12,.185f,16);}
                break;
            case Act.Salvo:
                if(t>=39&&t<=99&&(t-39)%10==0){
                    int i=(t-39)/10;
                    Fan(mouth,(anchor-mouth).RotatedBy((i-3)*.22*Face),3,.225f,12+i,Shot.Gold);
                    Foredeck.Play("Vent",mouth,forward,.79f);DeckSound.Play("Cast",mouth,.51f);
                }
                if(t==111)DeckSound.Play("Rake",mouth,.88f);
                break;
        }
    }
}
