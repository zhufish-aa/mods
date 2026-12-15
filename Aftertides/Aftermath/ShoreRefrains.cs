using Microsoft.Xna.Framework;
using Terraria;
using System;
using static System.MathF;
namespace Aftertides;

internal readonly partial struct ShoreInk
{
    // The second breath of a walk comes from its particular motion, not a
    // differently coloured copy of the flash. Ribbons take samples in
    // reverse time (head first) over the recorded or solved trajectory.
    // No new particles or overexposed cards are emitted here.
    void Pass(Vector2 start,Vector2 end,float sag,float u,Spectrum c,float gain,float loss,float width=9)
    {
        if(u<=0||gain<.01f||!ShoreWalk.Close(start,end,1220))return;
        Span<Vector2> path=stackalloc Vector2[18];
        for(int k=0;k<path.Length;k++){
            float f=Max(0,u-k*(.62f/17));
            path[k]=Vector2.Lerp(start,end,f)+Y(4*f*(1-f)*sag);
        }
        TideFX.Trail(path,width,c,alpha*gain*Glass.Flash,t*.62f,loss);
    }

    void Refrain(ShoreHand h,Vector2 camera,Vector2 at,Vector2 flare,int age,float size)
    {
        if(quiet||age<=3||age>=38)return;
        float loss=Quint((age-12)/26f);
        float gain=VFXEasing.EaseInCubic(Unit((age-3)/5f))*(1-loss);
        if(gain<.007f)return;
        var w=h.Record;
        float u=Unit((age-3)/33f);
        float flight=Quint((age-3)/23f);
        float burst=Rise(u*.78f);
        float drift=Quint((age-6)/24f);
        bool signed=h.SplashFinal;
        float dir=h.SplashDirection;
        var a=w.A-camera;var b=w.B-camera;var c=w.C-camera;
        float d=burst*size;
        switch(h.SplashPage){
            case 0:{ // Separated crests under the two claws.
                var l=at+new Vector2(-.46f*d,8-5*Sin(PI*u));
                var r=at+new Vector2(.54f*d,10-9*Sin(PI*u));
                Wash(Sigil.Foam,l,.60f*d,16,.15f,Sea,gain*.82f,t*.36f,loss);
                Wash(Sigil.Foam,r,.71f*d,18,-.21f,Honey,gain*.66f,-t*.44f,loss);
                break;
            }
            case 1:{ // Trace the two actual slacks; later banks light last.
                if(signed){
                    a=Loft(a,age,1);b=Loft(b,age,0);c=Loft(c,age,2);
                }
                if(w.Step>1)Pass(a,b,12,Quint((age-3)/16f),Honey,.88f*gain,loss,10);
                if(signed)Pass(b,c,12,Quint((age-10)/16f),Sea,.86f*gain,loss,10);
                else Wash(Sigil.Crest,at-Y(5),.64f*d,d,-.09f,Coral,.53f*gain,t*.33f,loss);
                break;
            }
            case 2:{ // A paper streamer lifts into the downwind shear.
                float side=-dir;
                var tip=flare+new Vector2(side*size*.84f,-size*.52f);
                Pass(flare,tip,-13,flight,Cold,gain*.72f,loss,14);
                var wing=Vector2.Lerp(flare,tip,flight)-Y(52*flight*(1-flight));
                Wash(Sigil.Feather,wing,18,30,side*(.45f+u),Honey,gain*.81f,-t*.48f,loss);
                break;
            }
            case 3:{ // Crazing opens outwards, a cold glaze flows back in.
                Wash(Sigil.Fissure,at+Y(5),.91f*d,.52f*d,.53f-.27f*burst,Honey,.68f*gain,t*.31f,loss);
                Wash(Sigil.SlashArc,at-Y(8),size*(1.44f-.65f*drift),size*.69f,
                    -.57f-u*1.23f,Cold,.64f*gain,-t*.75f,loss);
                break;
            }
            case 4:{ // Water outruns the two rising columns of steam.
                var q=at-Y(14*burst+19*drift);
                Wash(Sigil.SmokePuff,q-X(9*burst),d*.54f,d*.73f,-u*.51f,Cold,.55f*gain,t*.49f,loss);
                Wash(Sigil.Crest,q+X(12*drift),d*.32f,d*.74f,u*.66f,Sea,.60f*gain,-t*.47f,loss);
                Wash(Sigil.Foam,at+Y(5),d*1.42f,16,.05f,Sea,.78f*gain,t*.82f,loss);
                break;
            }
            case 5:{ // Two halves fall to either side of the scarf.
                float drop=33*drift-18*burst;
                var left=at+new Vector2(-19*burst,drop);
                var right=at+new Vector2(23*burst,drop-6);
                Wash(Sigil.Petal,left,15,23,-u*2.6f,Cold,.85f*gain,t*.31f,loss);
                Wash(Sigil.Shard,right,17,19,u*3.25f,Sea,.78f*gain,-t*.41f,loss);
                break;
            }
            case 6:{ // The chime overtakes the flag, then the return echo.
                float side=w.Step==1?dir:Math.Sign(w.B.X-w.A.X)*(signed?-1:1);
                var centre=at+X(side*13*burst);
                Wash(Sigil.TornRing,centre,d*1.85f,d*.89f,.21f*side,Honey,.63f*gain,t*.52f,loss,true);
                if(age>8)Wash(Sigil.Crest,at-X(7*side),d*.62f,d*1.10f,-.36f*side,Cold,.55f*gain,-t*.77f,loss);
                break;
            }
            case 7:{ // Opposing pollination currents end in the real bed.
                if(signed){
                    Pass(a-Y(9),c,-36,flight,Green,.84f*gain,loss,11);
                    Pass(b-Y(9),c,-48,Quint((age-6)/20f),Honey,.79f*gain,loss,10);
                }
                var leaf=at+new Vector2(.23f*d*dir,-.31f*d);
                Wash(Sigil.Petal,leaf,19,27,dir*(.6f+u*1.43f),Green,.87f*gain,t*.52f,loss);
                break;
            }
            case 8:{ // Copper film halves close around the last print.
                float x=24*(1-drift);
                Wash(Sigil.SlashArc,flare-X(x),d,.79f*d,PI*.5f-u*.54f,Honey,.75f*gain,t*.36f,loss);
                Wash(Sigil.SlashArc,flare+X(x),d*.84f,d,-PI*.5f+u*.43f,Coral,.83f*gain,-t*.44f,loss);
                break;
            }
            case 9:{ // Both airfoils track the last real glide tangent.
                var tangent=signed?w.Plane-w.PlaneAt(w.Age-3):new Vector2(dir,0);
                var axis=tangent.SafeNormalize(new Vector2(dir,0));
                var side=new Vector2(-axis.Y,axis.X);
                var p=at-axis*size*.79f;
                Pass(p+side*11,at+side*24+axis*14,-12,flight,Sea,gain*.68f,loss,9);
                Pass(p-side*11,at-side*24+axis*14,7,flight,Cold,gain*.77f,loss,12);
                Wash(Sigil.Feather,flare+side*16,16,28,Atan2(axis.Y,axis.X),Cold,gain*.64f,t*.41f,loss);
                break;
            }
            case 10:{ // The membrane climbs before its waterline breaks.
                var crest=flare+new Vector2(6*Sin(Tau*u),-29*drift);
                Wash(Sigil.Foam,crest,d*.60f,d*.89f,.31f-u*.64f,Sea,.78f*gain,t*.57f,loss,true);
                Wash(Sigil.TornRing,at+Y(6),d*1.45f,d*.37f,-.08f,Cold,.71f*gain,-t*.29f,loss,true);
                break;
            }
            case 11:{ // A forked, buoyant wick. Never revisit NPC slots here.
                var lamp=flare-Y(6);
                Pass(lamp,lamp+new Vector2(-23,-37),-12,flight,Coral,gain*.73f,loss,12);
                Pass(lamp,lamp+new Vector2(18,-40),9,flight,Honey,gain*.8f,loss,10);
                Wash(Sigil.SmokePuff,lamp-Y(d*.42f),25,d,.32f*Sin(Tau*u),Coral,gain*.54f,-t*.22f,loss);
                break;
            }
            case 12:{ // Sweep the final few steps. Error delays the countertrace.
                var axis=w.Step>1?(w.B-w.A).SafeNormalize(Vector2.UnitX):new Vector2(dir,0);
                var baseMark=at+Y(14);
                Pass(baseMark-axis*76,baseMark+axis*32,-8,flight,Sea,gain*.85f,loss,13);
                float reply=Quint((age-5-w.Other/9f)/17f);
                Pass(baseMark-axis*69,baseMark+axis*23,-16,reply,Honey,gain*.63f,loss,7);
                break;
            }
            case 13:{ // Each pitch reflects at its own height.
                int key=w.Key(Math.Clamp(w.Count-1,0,4));
                var note=at+Y((1-key)*10);
                var height=16+key*13;
                Wash(Sigil.Crest,note,d*1.72f,height,.32f*(key-1),Cold,gain*.64f,t*.66f,loss);
                if(signed){
                    for(int j=0;j<5;j++){
                        float echo=Quint((age-3-(4-j)*3)/12f);
                        var loc=a+new Vector2((j-2)*32,-79+(1-w.Key(j))*10);
                        Wash(Sigil.Feather,loc-Y(echo*17),14,23,(j-2)*.39f,j%2==0?Honey:Cold,
                            gain*.74f*Sin(PI*echo),t*.56f,loss);
                    }
                }
                break;
            }
            case 14:{ // Tangled petals carry windings in opposite directions.
                float handed=w.Step==1?1:-1;
                float spin=handed*(.51f+2.35f*flight);
                var leaf=at+D(spin)*(.57f*d);
                Wash(Sigil.Petal,leaf,21,33,spin+PI*.5f,Coral,gain*.84f,t*.41f,loss);
                Wash(Sigil.SlashArc,at,d*1.29f,d*.98f,-spin,Sea,gain*.60f,-t*.62f,loss);
                break;
            }
            case 15:{ // A firefly sways free above its split leaf-case.
                var light=flare+new Vector2(14*Sin(Tau*u),-16*burst-11*drift);
                Wash(Sigil.Petal,flare-X(15*burst),17,27,-2.4f*u,Green,.69f*gain,t*.29f,loss);
                Wash(Sigil.SlashArc,flare+X(12*burst),24,d*.64f,2.37f*u,Green,.6f*gain,-t*.25f,loss);
                Lamp(light,Honey,18,.69f*gain);
                break;
            }
            case 16:{ // Only public station vectors. Do not consult Secret.
                if(signed){
                    Pass(a,at,5,flight,Honey,gain*.77f,loss,12);
                    Pass(b,at,-9,flight,Sea,gain*.77f,loss,12);
                    if(w.Step==3)Pass(c,at,9,flight,Cold,gain*.67f,loss,9);
                }
                Wash(Sigil.RuneCircle,flare,d*.82f,d*.64f,-u*1.47f,Cold,gain*.57f,t*.36f,loss,true);
                break;
            }
            case 17:{ // Projected beam strikes the actual water plane.
                Wash(Sigil.Foam,at+Y(6),d*1.82f,d*.36f,.046f,Honey,gain*.69f,t*.45f,loss);
                Wash(Sigil.Foam,at+new Vector2(-d*.33f,-d*.16f),d*.68f,d*.39f,.85f,Sea,gain*.78f,t*.52f,loss);
                Wash(Sigil.Crest,at+new Vector2(d*.31f,-d*.18f),d*.38f,d*.62f,.44f,Cold,gain*.68f,-t*.31f,loss);
                break;
            }
            case 18:{ // The two original hubs fold onto the central spindle.
                var hub=a-Y(86);
                var l=hub-X(51*(signed?1-drift:1));
                var r=hub+X(51*(signed?1-drift:1));
                Wash(Sigil.SlashArc,l,d,d*.89f,u*2.96f,Honey,.72f*gain,t*.65f,loss);
                Wash(Sigil.SlashArc,r,d*.93f,d,-u*3.19f,Cold,.72f*gain,-t*.54f,loss);
                if(signed)Lamp(hub,Sea,19,.82f*gain*drift);
                break;
            }
            case 19:{ // The two actual stamps are the palette of the letter.
                static Spectrum InkOf(int bit)=>bit switch{1=>Sea,2=>Green,4=>Honey,_=>Cold};
                int first=w.Bits&-w.Bits;
                var l=InkOf(first);var r=InkOf(w.Bits^first);
                var guide=signed?a-Y(47):flare;
                Pass(guide,guide+new Vector2(-89,-29),-26,flight,l,.79f*gain,loss,13);
                Pass(guide,guide+new Vector2(89,-29),-26,flight,r,.79f*gain,loss,13);
                Wash(Sigil.Crest,guide,d*.63f,d*.73f,.28f*Sin(Tau*u),Sea,.63f*gain,t*.41f,loss);
                break;
            }
        }
    }
}
